using System;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Threading;
using System.Management;
using System.Windows.Forms;

partial class Luz
{
    [DllImport("kernel32.dll")]
    static extern bool GetSystemTimes(out ulong idle, out ulong kernel, out ulong user);
    [DllImport("kernel32.dll")]
    static extern bool GlobalMemoryStatusEx([In, Out] ulong[] memory);
    [DllImport("xinput1_4.dll")]
    static extern int XInputGetBatteryInformation(int index, byte type, out ushort battery);
    [DllImport("xinput1_4.dll")]
    static extern int XInputSetState(int index, ref uint motors);
    [DllImport("nvml.dll")]
    static extern int nvmlInit_v2();
    [DllImport("nvml.dll")]
    static extern int nvmlDeviceGetHandleByIndex_v2(uint index, out IntPtr device);
    [DllImport("nvml.dll")]
    static extern int nvmlDeviceGetTemperature(IntPtr device, int sensor, out uint c);
    [DllImport("nvml.dll")]
    static extern int nvmlDeviceGetPowerUsage(IntPtr device, out uint mw);
    [DllImport("nvml.dll")]
    static extern int nvmlDeviceGetFanSpeed(IntPtr device, out uint speed);
    [DllImport("nvml.dll")]
    static extern int nvmlDeviceGetUtilizationRates(IntPtr device, out ulong rates);
    [DllImport("nvml.dll")]
    static extern int nvmlDeviceGetMemoryInfo(IntPtr device, [Out] ulong[] memory);
    static double Round(double val)
    {
        return Math.Round(val, 1);
    }

    internal static double Low(uint[] microseconds)
    {
        var samples = microseconds.Where(x => x > 0).OrderByDescending(x => x).ToArray();
        if (samples.Length < 100)
            return 0;
        return Round(1000000.0 / samples.Take((int)Math.Ceiling(samples.Length * .01)).Average(x => (double)x));
    }

    static void Frames(int pid, Dictionary<string, object> v)
    {
        if (pid == 0)
            return;
        try
        {
            using (var map = MemoryMappedFile.OpenExisting("RTSSSharedMemoryV2", MemoryMappedFileRights.Read))
            using (var r = map.CreateViewAccessor(0, 0, MemoryMappedFileAccess.Read))
                ReadFrames128(r,pid,unchecked((uint)Environment.TickCount),v);
        }
        catch
        {
        }
    }

    static void ReadFrames128(MemoryMappedViewAccessor r,int pid,uint now,Dictionary<string,object> values){
        if(r.Capacity<20||pid<=0||r.ReadUInt32(0)!=0x52545353)return;
        uint version=r.ReadUInt32(4);
        long size=r.ReadUInt32(8),offset=r.ReadUInt32(12);
        if(version>>16!=2||size<284||offset<20)return;
        for(int i=0;i<Math.Min(1024,r.ReadUInt32(16));i++){
            long pos=offset+i*size;
            if(pos+size>r.Capacity||r.ReadInt32(pos)!=pid)continue;
            uint start=r.ReadUInt32(pos+268),end=r.ReadUInt32(pos+272),elapsed=unchecked(end-start);
            if(start==0||elapsed==0||elapsed>60000||unchecked(now-end)>6000)return;
            var fps=Round(1000.0*r.ReadUInt32(pos+276)/elapsed);
            if(fps<=0||fps>10000)return;
            double low=-1;
            // RTSS v2.5+ has a DWORD sample count followed by the ring of
            // 1024 frame intervals in microseconds. The count is not a frame.
            if(version>=0x20005&&size>=5020){
                int count=(int)Math.Min(1024u,r.ReadUInt32(pos+920));
                if(count>=100){
                    var data=new uint[count];
                    if(r.ReadArray(pos+924,data,0,count)==count)low=Low(data);
                }
            }
            if(r.ReadInt32(pos)!=pid||r.ReadUInt32(pos+272)!=end)return;
            values["fps"]=fps;
            if(low>0&&low<=10000)values["low"]=low;
            return;
        }
    }

    IntPtr nv;
    bool nvChecked;
    ulong prevTotal, prevIdle;
    long rx, tx;
    DateTime lastSample, slowSample;
    readonly Dictionary<string, object> optional = new Dictionary<string, object>();
    volatile string report = "{}", gameTitle = "";
    volatile bool padLow;
    volatile int heat = -1, progress = -1;
    DateTime sessionStart, lastGame;
    string session = "";
    int samples;
    double fpsSum, peak;
    static readonly string DataDir = Path.Combine(HubIdentity.Folder, "Local");
    readonly Performance128 performance128=new Performance128(DataDir);
    [StructLayout(LayoutKind.Sequential)]
    struct Battery128 {
        public byte ac,flags,percent,saver;
        public uint remaining,total;
    }
    [DllImport("kernel32.dll")]
    static extern bool GetSystemPowerStatus(out Battery128 state);
    static void BatterySample128(Dictionary<string,object> values,Battery128 state){
        if(state.ac<=1)values["acPc"]=state.ac==1;
        if(state.flags==255||(state.flags&128)!=0)return;
        if(state.percent<=100)values["batteryPc"]=(int)state.percent;
        if(state.ac==0&&state.remaining<=604800)values["minutesPc"]=(int)(state.remaining/60);
    }
    static bool GameWindow128(int pid,string name){
        if(pid<=0||String.IsNullOrEmpty(name))return false;
        try{using(var p=Process.GetProcessById(pid))
            return String.Equals(p.ProcessName,name,StringComparison.OrdinalIgnoreCase);
        }catch{return false;}
    }
    void Record128(Dictionary<string,object> values,string foreground){
        Battery128 state;
        if(GetSystemPowerStatus(out state))BatterySample128(values,state);
        var point=Performance128.Point.Read(Utc60(),values);
        if(point.frame>0)values["frameMs"]=point.frame;
        string id=scope128,path=sessionPath128,title=PadName61(path);
        ConsoleLibrary80.Entry entry;
        if(id.StartsWith("pn")&&ConsoleLibrary80.Read().items.TryGetValue(id,out entry))title=entry.name;
        if(id!=""&&title!="")values["gameLabel"]=title;
        bool active=foreground!=""&&String.Equals(foreground,PadName61(path),StringComparison.OrdinalIgnoreCase);
        if(active&&title=="")title=foreground;
        performance128.Add(point,id,title,active);
        if(fps151.on && metricMask155!=0) trace155=performance128.Trace145();
        PublishWidget129(point);
    }
    readonly List<string> history = new List<string>();
    bool historyRead;
    internal static volatile int Mic60=-1,Sound60=-1;
    static void AudioSample60(){
        try{Mic60=Mic(false)?1:0;}catch{Mic60=-1;}
        try{using(var a=new NAudio.CoreAudioApi.MMDeviceEnumerator())
            using(var e=a.GetDefaultAudioEndpoint(NAudio.CoreAudioApi.DataFlow.Render,NAudio.CoreAudioApi.Role.Multimedia))
                Sound60=e.AudioEndpointVolume.Mute?1:0;
        }catch{Sound60=-1;}
    }
    void Measure()
    {
        var now = DateTime.UtcNow;
        var v = new Dictionary<string, object>();
        heat = -1;
        ulong idle, k, u;
        if (GetSystemTimes(out idle, out k, out u))
        {
            ulong total = k + u;
            if (prevTotal != 0 && total > prevTotal)
                v["cpu"] = Round(100.0 * (1 - (double)(idle - prevIdle) / (total - prevTotal)));
            prevTotal = total;
            prevIdle = idle;
        }

        var ram = new ulong[8];
        ram[0] = 64;
        if (GlobalMemoryStatusEx(ram))
        {
            v["ram"] = Round((ram[1] - ram[2]) / 1073741824.0);
            v["ramMax"] = Round(ram[1] / 1073741824.0);
        }

        try
        {
            if (!nvChecked)
            {
                nvChecked = true;
                if (nvmlInit_v2() == 0)
                    nvmlDeviceGetHandleByIndex_v2(0, out nv);
            }

            if (nv != IntPtr.Zero)
            {
                uint c, mw, fan;
                ulong rates;
                if (nvmlDeviceGetTemperature(nv, 0, out c) == 0)
                {
                    heat = (int)c;
                    v["gpuTemp"] = c;
                }

                if (nvmlDeviceGetPowerUsage(nv, out mw) == 0)
                    v["watts"] = Round(mw / 1000.0);
                if (nvmlDeviceGetUtilizationRates(nv, out rates) == 0)
                    v["gpu"] = (uint)rates;
                var mem = new ulong[3];
                if (nvmlDeviceGetMemoryInfo(nv, mem) == 0)
                {
                    v["vram"] = Round(mem[2] / 1073741824.0);
                    v["vramMax"] = Round(mem[0] / 1073741824.0);
                }

                if (nvmlDeviceGetFanSpeed(nv, out fan) == 0)
                    v["fan"] = fan;
            }
        }
        catch
        {
        }

        if(!v.ContainsKey("gpu")&&now>=gpuRetry100){
            var usage=Compatibility100.WindowsGpu();
            if(usage.HasValue){v["gpu"]=usage.Value;v["gpuSource"]="Windows";}
            else gpuRetry100=now.AddMinutes(2);
        }
        long down = 0, up = 0;
        foreach (var n in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (n.OperationalStatus != OperationalStatus.Up || n.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                continue;
            var io = n.GetIPv4Statistics();
            down += io.BytesReceived;
            up += io.BytesSent;
        }

        double seconds = (now - lastSample).TotalSeconds;
        if (seconds > 0 && seconds < 10)
        {
            v["down"] = Round(Math.Max(0, down - rx) * .000008 / seconds);
            v["up"] = Round(Math.Max(0, up - tx) * .000008 / seconds);
        }

        rx = down;
        tx = up;
        lastSample = now;
        padLow = PadMetrics102(v);
        if (now >= slowSample)
        {
            slowSample = now.AddSeconds(8);
            optional.Clear();
            try
            {
                if (Process.GetProcessesByName("LibreHardwareMonitor").Length > 0)
                    using (var q = new ManagementObjectSearcher(@"root\LibreHardwareMonitor", "SELECT * FROM Sensor"))
                    using (var result = q.Get())
                    {
                        foreach (ManagementObject sensor in result)
                            using (sensor)
                            {
                                string title = (string)sensor["Name"], kind = (string)sensor["SensorType"];
                                if (sensor["Value"] == null)
                                    continue;
                                if (kind == "Temperature" && title.Contains("CPU Package"))
                                    optional["cpuTemp"] = Round(Convert.ToDouble(sensor["Value"]));
                                if (kind == "Fan")
                                    optional[title.ToLowerInvariant().Contains("pump") ? "pump" : "rpm"] = Convert.ToInt32(sensor["Value"]);
                                if (kind == "Power" && title.Contains("CPU Package"))
                                    optional["cpuPower"] = Round(Convert.ToDouble(sensor["Value"]));
                            }
                    }
            }
            catch
            {
            }

            SteamProgress();
        }

        foreach (var item in optional)
            v[item.Key] = item.Value;
        if (progress >= 0)
            v["download"] = progress;
        var h = GetForegroundWindow();
        int pid;
        GetWindowThreadProcessId(h, out pid);
        string name = gameTitle;
        if (!GameWindow128(pid,name)) name="";
        if (name.Length > 0)
            Frames(pid, v);
        Plugin(v, name);
        // A windowed game may run outside the automatic library. Keep its
        // matching RTSS sample local to the counter instead of creating a session.
        var counterSample=v;
        if(fps151.on&&name==""&&pid>0){
            counterSample=new Dictionary<string,object>();
            Frames(pid,counterSample);
        }
        RememberFps151(h,pid,counterSample.ContainsKey("fps")?Convert.ToDouble(counterSample["fps"]):-1);
        Record128(v,name);
        string file = Path.Combine(DataDir, "sessions.txt");
        if (!historyRead)
        {
            historyRead = true;
            if (File.Exists(file))
                history.AddRange(File.ReadAllLines(file).Take(20));
        }

        if (session != "" && (name != "" && session != name || (now - lastGame).TotalSeconds > 20))
        {
            history.Insert(0, session + " · " + sessionStart.ToLocalTime().ToString("dd/MM HH:mm") + " · " + (lastGame - sessionStart).ToString(@"hh\:mm\:ss") + (samples > 0 ? " · " + Round(fpsSum / samples) + " FPS medios" : "") + (peak > 0 ? " · GPU máx. " + peak + " °C" : ""));
            if (history.Count > 20)
                history.RemoveAt(20);
            session = "";
            samples = 0;
            peak = fpsSum = 0;
            Directory.CreateDirectory(DataDir);
            File.WriteAllLines(file, history);
        }

        if (name != "")
        {
            if (session == "")
            {
                session = name;
                sessionStart = now;
            }

            lastGame = now;
            if (v.ContainsKey("fps"))
            {
                fpsSum += Convert.ToDouble(v["fps"]);
                samples++;
            }

            if (heat > 0)
                peak = Math.Max(heat, peak);
        }

        v["title"] = name;
        v["time"] = name == "" ? "" : (now - sessionStart).ToString(@"hh\:mm\:ss");
        v["history"] = history.ToArray();
        v["smart"] = smart;
        v["profile"] = preset;
        v["timer"] = shutdownAt == DateTime.MinValue ? 0 : Math.Max(0, (int)(shutdownAt - now).TotalSeconds);
        AudioSample60();v["sampleUtc"]=Utc60();
        report = Json4(v);
    }

    internal static long Utc60(){return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();}
    internal static string Stats60(string data){
        return data=="{}"?data:data.Substring(0,data.Length-1)+",\"serverUtc\":"+Utc60()+"}";
    }
    int measuring;
    DateTime nextMeasure;
    void MetricsTick()
    {
        var now = DateTime.UtcNow;
        if (now < nextMeasure || !fps151.on && hub == null && pcPanel == null && smart == "off" && scope128=="" && !performance128.Pending && session=="" && !(Visible && (desktopTab==1||Current57==2||Current57==128)) && !WidgetWants129())
            return;
        nextMeasure = now.AddSeconds(fps151.on&&gameTitle!=""?1:2);
        if (Interlocked.CompareExchange(ref measuring, 1, 0) != 0)
            return;
        ThreadPool.QueueUserWorkItem(delegate
        {
            try
            {
                Measure();
            }
            catch
            {
            }
            finally
            {
                Interlocked.Exchange(ref measuring, 0);
            }
        });
    }
}
