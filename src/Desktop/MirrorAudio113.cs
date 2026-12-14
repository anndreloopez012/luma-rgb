using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using NAudio.CoreAudioApi;
using NAudio.Wave;

// Always open explicit render endpoints on the worker. Capturing a microphone
// or opening the primary endpoint as a sink would produce feedback.
internal sealed class MirrorAudio113 : IDisposable
{
    public sealed class Endpoint
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public bool Default { get; set; }
        public bool Console { get; set; }
        public bool Communications { get; set; }
    }

    static readonly StringComparer ById = StringComparer.OrdinalIgnoreCase;
    static string DefaultId(MMDeviceEnumerator devices, Role role)
    {
        try { using (var d = devices.GetDefaultAudioEndpoint(DataFlow.Render, role)) return d.ID; }
        catch (COMException) { return ""; }
    }

    public static Endpoint[] Enumerate()
    {
        var result = new List<Endpoint>();
        try
        {
            using (var devices = new MMDeviceEnumerator())
            {
                string main = DefaultId(devices, Role.Multimedia);
                string console = DefaultId(devices, Role.Console);
                string call = DefaultId(devices, Role.Communications);
                foreach (var device in devices.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
                {
                    using (device)
                    {
                        try
                        {
                            string id = device.ID;
                            result.Add(new Endpoint { Id = id, Name = device.FriendlyName,
                                Default = ById.Equals(id, main), Console = ById.Equals(id, console), Communications = ById.Equals(id, call) });
                        }
                        catch (COMException) { } // May be unplugged mid-enumeration.
                    }
                }
            }
        }
        catch (Exception ex) { Debug.WriteLine(ex.GetType().Name); }
        result.Sort(delegate(Endpoint a, Endpoint b) {
            int rank = b.Default.CompareTo(a.Default);
            return rank != 0 ? rank : StringComparer.CurrentCultureIgnoreCase.Compare(a.Name, b.Name);
        });
        return result.ToArray();
    }

    // Undocumented shell interface. Limit use to explicitly requested changes.
    // The preceding vtable slots are placeholders and must never be called.
    [ComImport, Guid("f8679f50-850a-41cf-9c72-430f290290c8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPolicyConfig
    {
        void GetMixFormat();
        void GetDeviceFormat();
        void ResetDeviceFormat();
        void SetDeviceFormat();
        void GetProcessingPeriod();
        void SetProcessingPeriod();
        void GetShareMode();
        void SetShareMode();
        void GetPropertyValue();
        void SetPropertyValue();
        [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, Role role);
    }
    static readonly object DefaultGate = new object();
    public static bool SetDefault(string id)
    {
        return RestoreDefault(id, id);
    }

    public static bool RestoreDefault(string multimedia, string console)
    {
        if (String.IsNullOrWhiteSpace(multimedia) || String.IsNullOrWhiteSpace(console)) return false;
        lock (DefaultGate)
        {
            object instance = null;
            try
            {
                var available = Enumerate();
                Endpoint media = Array.Find(available, d => ById.Equals(multimedia, d.Id));
                Endpoint home = Array.Find(available, d => ById.Equals(console, d.Id));
                if (media == null || home == null) return false;
                if (media.Default && home.Console) return true;
                using (var devices = new MMDeviceEnumerator())
                {
                    var type = Type.GetTypeFromCLSID(new Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9"), true);
                    instance = Activator.CreateInstance(type);
                    var policy = (IPolicyConfig)instance;
                    return AssignDefaults(media.Id, home.Id, r => DefaultId(devices, r),
                        policy.SetDefaultEndpoint, () => Thread.Sleep(20));
                }
            }
            catch (Exception ex) { Debug.WriteLine(ex.GetType().Name); return false; }
            finally { if (instance != null && Marshal.IsComObject(instance)) Marshal.ReleaseComObject(instance); }
        }
    }

    // Kept separate from the COM adapter so rollback can be tested without
    // changing the operator's devices. Never write the communications role.
    internal static bool AssignDefaults(string multimedia, string console, Func<Role,string> read,
        Func<string,Role,int> write, Action wait)
    {
        var roles = new[] { Role.Console, Role.Multimedia };
        var before = new[] { read(roles[0]), read(roles[1]) };
        var next = new[] { console, multimedia };
        bool verified = false;
        try
        {
            for (int i = 0; i < roles.Length; ++i)
                if (!ById.Equals(read(roles[i]), next[i]) && write(next[i], roles[i]) < 0) return false;
            for (int attempt = 0; attempt < 6; ++attempt)
            {
                if (ById.Equals(read(roles[0]), console) && ById.Equals(read(roles[1]), multimedia))
                    return verified = true;
                wait();
            }
            return false;
        }
        finally
        {
            // Best effort rollback on partial application. Do not overwrite
            // a concurrent change made in Windows.
            if (!verified) for (int i = 0; i < roles.Length; ++i)
                if (!String.IsNullOrEmpty(before[i]) && !ById.Equals(before[i], next[i]) &&
                    ById.Equals(read(roles[i]), next[i])) write(before[i], roles[i]);
        }
    }

    // Preserve the requested endpoint set across changes to Windows' default.
    // Resolve and remove the actual source *after* every topology change.
    internal static string[] Destinations(string primary, string[] ids)
    {
        var seen = new HashSet<string>(ById);
        var result = new List<string>();
        if (!String.IsNullOrEmpty(primary)) seen.Add(primary);
        if (ids != null) foreach (string id in ids)
            if (!String.IsNullOrWhiteSpace(id) && id.Length <= 1024 && id.IndexOf('\0') < 0 && seen.Add(id))
                result.Add(id);
        return result.ToArray();
    }

    sealed class Plan
    {
        public readonly string Source;
        public readonly string[] Targets;
        public Plan(string source, string[] ids)
        {
            Source = String.IsNullOrWhiteSpace(source) ? "" : source;
            Targets = Destinations(Source, ids);
        }
        public bool Same(Plan other)
        {
            if (other == null || !ById.Equals(Source, other.Source) || Targets.Length != other.Targets.Length) return false;
            for (int i = 0; i < Targets.Length; i++) if (!ById.Equals(Targets[i], other.Targets[i])) return false;
            return true;
        }
    }
    readonly object gate = new object();
    readonly AutoResetEvent changed = new AutoResetEvent(false);
    volatile Plan desired;
    volatile bool disposed;
    volatile string status = "Sin duplicar";
    volatile int count;
    Thread thread;
    public bool Running { get { return count > 0; } }
    public int ActiveCount { get { return count; } }
    public string Status { get { return status; } }

    public void Apply(string sourceId, string[] targetIds)
    {
        var next = new Plan(sourceId, targetIds);
        if (next.Targets.Length == 0) { Stop(); return; }
        lock (gate)
        {
            if (disposed) throw new ObjectDisposedException("MirrorAudio113");
            if (next.Same(desired)) return;
            desired = next;
            count = 0;
            status = "Conectando salidas…";
            if (thread == null)
            {
                thread = new Thread(Run);
                thread.Name = "Luma · Audio";
                thread.IsBackground = true;
                thread.SetApartmentState(ApartmentState.MTA);
                thread.Start();
            }
            else changed.Set();
        }
    }

    public void Stop()
    {
        lock (gate)
        {
            if (disposed) return;
            desired = null;
            count = 0;
            status = "Sin duplicar";
            changed.Set();
        }
    }

    public void Dispose()
    {
        Thread worker;
        lock (gate)
        {
            if (disposed) return;
            disposed = true;
            desired = null;
            count = 0;
            status = "Sin duplicar";
            worker = thread;
            if (worker == null) changed.Dispose();
            else changed.Set();
        }
        if (worker != null && Thread.CurrentThread != worker) worker.Join(1300);
    }

    void Publish(Plan plan, int active, string state)
    {
        lock (gate)
        {
            if (desired != plan || disposed) return;
            count = active;
            status = state;
        }
    }

    void Run()
    {
        try
        {
            while (!disposed)
            {
                var plan = desired;
                if (plan == null) { changed.WaitOne(); continue; }
                try
                {
                    using (var devices = new MMDeviceEnumerator())
                    {
                        var source = plan.Source == "" ? DefaultId(devices, Role.Multimedia) : plan.Source;
                        string[] targets = Destinations(source, plan.Targets);
                        if (String.IsNullOrEmpty(source))
                            Publish(plan, 0, "Conecta una salida principal");
                        else if (targets.Length == 0)
                            Publish(plan, 0, "Elige otra salida para duplicar");
                        else if (Play(plan, source, targets, devices))
                            continue;
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(ex.GetType().Name);
                    Publish(plan, 0, "Esperando la salida principal");
                }
                if (plan == desired) changed.WaitOne(1800);
            }
        }
        finally { lock (gate) changed.Dispose(); }
    }

    const long BufferDuration = 550000L; // 55 ms maximum requested, in 100 ns units.
    const int TopologyInterval = 1800;

    // No unbounded buffers between unrelated device clocks. Preserve the
    // newest packet on overflow and re-prime after a gap of digital silence.
    internal static int FramesToWrite(int rate, int capacity, int padding, int packet, out int prime)
    {
        prime = 0;
        if (rate <= 0 || padding < 0 || capacity <= padding || packet <= 0) return 0;
        int free = capacity - padding;
        int keep = Math.Min(packet, free);
        if (padding == 0)
            prime = Math.Min(rate / 100, free - keep); // 10 ms of jitter protection
        return keep;
    }

    sealed class Sink : IDisposable
    {
        readonly int capacity;
        readonly int rate;
        readonly int block;
        readonly AudioClient client;
        readonly AudioRenderClient writer;
        readonly MMDevice device;
        public readonly string Id;
        bool started;
        public Sink(MMDeviceEnumerator devices, string id, string source, WaveFormat format)
        {
            try
            {
                device = devices.GetDevice(id);
                Id = device.ID;
                if (!ById.Equals(Id, id) || ById.Equals(Id, source) || device.DataFlow != DataFlow.Render ||
                    device.State != DeviceState.Active) throw new InvalidOperationException();
                client = device.AudioClient;
                // WASAPI's shared engine matrixes channels and resamples from
                // the source format to each sink's own hardware mix format.
                const AudioClientStreamFlags convert =
                    (AudioClientStreamFlags)unchecked((int)0x88000000); // AUTOCONVERTPCM | SRC_DEFAULT_QUALITY
                client.Initialize(AudioClientShareMode.Shared, convert | AudioClientStreamFlags.NoPersist,
                    BufferDuration, 0, format, Guid.Empty);
                capacity = client.BufferSize;
                rate = format.SampleRate;
                block = format.BlockAlign;
                writer = client.AudioRenderClient;
            }
            catch { Dispose(); throw; }
        }

        public bool Available()
        {
            try { return device.State == DeviceState.Active && client.CurrentPadding >= 0; }
            catch (Exception) { return false; }
        }

        public void Write(byte[] packet, int frames, bool silent)
        {
            if (!started && silent) return;
            int prime;
            int size = FramesToWrite(rate, capacity, client.CurrentPadding, frames, out prime);
            if (size == 0) return;
            if (prime != 0)
            {
                writer.GetBuffer(prime);
                writer.ReleaseBuffer(prime, AudioClientBufferFlags.Silent);
            }
            var p = writer.GetBuffer(size);
            AudioClientBufferFlags flags = AudioClientBufferFlags.Silent;
            try
            {
                if (!silent)
                {
                    Marshal.Copy(packet, (frames - size) * block, p, size * block);
                    flags = AudioClientBufferFlags.None;
                }
            }
            finally { writer.ReleaseBuffer(size, flags); }
            if (!started)
            {
                client.Start();
                started = true;
            }
        }

        public void Dispose()
        {
            if (started) try { client.Stop(); } catch (Exception) { }
            if (client != null) try { client.Dispose(); } catch (Exception) { }
            if (device != null) try { device.Dispose(); } catch (Exception) { }
        }
    }

    static void RemoveAt(List<Sink> sinks, int index)
    {
        sinks[index].Dispose();
        sinks.RemoveAt(index);
    }

    void PublishOutputs(Plan plan, int active, int requested)
    {
        int missing = requested - active;
        string state = active == 0 ? "Esperando salidas compatibles" :
            (active + 1).ToString() + " salidas activas";
        if (active > 0 && missing > 0) state += " · " + missing + (missing == 1 ? " pendiente" : " pendientes");
        Publish(plan, active, state);
    }

    void Connect(Plan plan, string source, string[] targets, MMDeviceEnumerator devices,
        WaveFormat format, List<Sink> sinks)
    {
        for (int i = sinks.Count - 1; i >= 0; --i)
            if (!sinks[i].Available()) RemoveAt(sinks, i);
        foreach (var id in targets)
        {
            if (plan != desired) return;
            if (sinks.Exists(s => ById.Equals(s.Id, id))) continue;
            try { sinks.Add(new Sink(devices, id, source, format)); }
            catch (Exception ex) { Debug.WriteLine(ex.GetType().Name); }
        }
    }

    // True means that the requested set changed while playing. Reopen the
    // complete graph (disposing all previous outputs first) before listening
    // to a different primary. False means disconnected and requests a retry.
    bool Play(Plan plan, string source, string[] targets, MMDeviceEnumerator devices)
    {
        using (var device = devices.GetDevice(source))
        using (var ready = new AutoResetEvent(false))
        {
            if (device.DataFlow != DataFlow.Render || device.State != DeviceState.Active || !ById.Equals(source, device.ID))
                throw new InvalidOperationException();
            using (var client = device.AudioClient)
            {
                var format = client.MixFormat;
                if (format.Channels < 1 || format.BlockAlign <= 0 || format.SampleRate <= 0)
                    throw new InvalidOperationException();
                client.Initialize(AudioClientShareMode.Shared,
                    AudioClientStreamFlags.Loopback | AudioClientStreamFlags.EventCallback,
                    0, 0, format, Guid.Empty);
                client.SetEventHandle(ready.SafeWaitHandle.DangerousGetHandle());
                var reader = client.AudioCaptureClient;
                var waits = new WaitHandle[] { changed, ready };
                var sinks = new List<Sink>();
                var packet = new byte[checked(client.BufferSize * format.BlockAlign)];
                bool started = false;
                try
                {
                    Connect(plan, source, targets, devices, format, sinks);
                    if (desired != plan) return true;
                    if (sinks.Count == 0) { PublishOutputs(plan, 0, targets.Length); return false; }
                    client.Start();
                    started = true;
                    PublishOutputs(plan, sinks.Count, targets.Length);
                    var clock = Stopwatch.StartNew();
                    while (desired == plan)
                    {
                        int timeout = Math.Max(1, TopologyInterval - (int)clock.ElapsedMilliseconds);
                        int signal = WaitHandle.WaitAny(waits, timeout);
                        if (desired != plan) return true;
                        if (clock.ElapsedMilliseconds >= TopologyInterval)
                        {
                            if (plan.Source == "" && !ById.Equals(source, DefaultId(devices, Role.Multimedia)))
                            {
                                Publish(plan, 0, "Cambiando de salida…");
                                return true;
                            }
                            if (device.State != DeviceState.Active) throw new InvalidOperationException();
                            int prior = sinks.Count;
                            Connect(plan, source, targets, devices, format, sinks);
                            if (prior != sinks.Count) PublishOutputs(plan, sinks.Count, targets.Length);
                            if (sinks.Count == 0) return false;
                            clock.Restart();
                        }
                        if (signal != 1) continue;
                        // Bound the drain loop too. A slow or unplugged driver
                        // should never prevent a stop request from being handled.
                        for (int n = 0; n < 16 && desired == plan && reader.GetNextPacketSize() > 0; n++)
                        {
                            int frames;
                            AudioClientBufferFlags flags;
                            IntPtr data = reader.GetBuffer(out frames, out flags);
                            if (frames == 0) break;
                            bool silent = (flags & AudioClientBufferFlags.Silent) != 0;
                            int length = checked(frames * format.BlockAlign);
                            try
                            {
                                if (length > packet.Length) throw new InvalidOperationException();
                                if (!silent) Marshal.Copy(data, packet, 0, length);
                            }
                            finally { reader.ReleaseBuffer(frames); }
                            for (int i = sinks.Count - 1; i >= 0 && desired == plan; --i)
                            {
                                try { sinks[i].Write(packet, frames, silent); }
                                catch (Exception)
                                {
                                    RemoveAt(sinks, i);
                                    PublishOutputs(plan, sinks.Count, targets.Length);
                                }
                            }
                            if (!silent) Array.Clear(packet, 0, length);
                            if (sinks.Count == 0) return false;
                        }
                    }
                    return true;
                }
                finally
                {
                    Array.Clear(packet, 0, packet.Length);
                    if (started) try { client.Stop(); } catch (Exception) { }
                    foreach (var sink in sinks) sink.Dispose();
                }
            }
        }
    }
}
