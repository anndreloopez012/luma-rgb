using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;
using System.Diagnostics;

// ViGEmClient 1.21.233 native ABI (MIT). Use the exact pinned x64 client
// distributed with this bridge, never an arbitrary PATH candidate.
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory | DllImportSearchPath.System32)]
public partial class Pad
{
    [StructLayout(LayoutKind.Sequential, Pack=1)]
    internal struct Xusb
    {
        public ushort keys;
        public byte l,r;
        public short lx,ly,rx,ry;
    }

    // DS4_REPORT_EX excludes the USB report ID. Touch count stays zero; a
    // physical Switch controller has no touch surface to report.
    [StructLayout(LayoutKind.Explicit, Size=63, Pack=1)]
    internal struct Ds4
    {
        [FieldOffset(0)] public byte lx;
        [FieldOffset(1)] public byte ly;
        [FieldOffset(2)] public byte rx;
        [FieldOffset(3)] public byte ry;
        [FieldOffset(4)] public ushort keys;
        [FieldOffset(6)] public byte special;
        [FieldOffset(7)] public byte lt;
        [FieldOffset(8)] public byte rt;
        [FieldOffset(9)] public ushort timestamp;
        [FieldOffset(11)] public byte battery;
        [FieldOffset(12)] public short gx;
        [FieldOffset(14)] public short gy;
        [FieldOffset(16)] public short gz;
        [FieldOffset(18)] public short ax;
        [FieldOffset(20)] public short ay;
        [FieldOffset(22)] public short az;
        [FieldOffset(29)] public byte power;
        [FieldOffset(32)] public byte touches;
    }

    internal struct InputFrame
    {
        public Output buttons;
        public double gx,gy,gz,ax,ay,az;
        public bool motion,accel,touch;
        public int battery;
    }

    internal static Xusb ToXbox(Output p)
    {
        return new Xusb{keys=(ushort)p.keys,l=p.l,r=p.r,lx=(short)p.lx,ly=(short)p.ly,rx=(short)p.rx,ry=(short)p.ry};
    }

    static int Hat(int keys)
    {
        switch(keys&15){
            case 1:return 0;
            case 9:return 1;
            case 8:return 2;
            case 10:return 3;
            case 2:return 4;
            case 6:return 5;
            case 4:return 6;
            case 5:return 7;
            default:return 8;
        }
    }

    static short Unit(double d)
    {
        if(Double.IsNaN(d)||Double.IsInfinity(d))return 0;
        return (short)Math.Round(Math.Min(32767,Math.Max(-32768,d)));
    }

    static byte Stick8(int value){return (byte)((Clamp(value,-32768,32767)+32768)>>8);}

    internal static Ds4 ToDs4(InputFrame frame,long microseconds,int sequence)
    {
        var p=frame.buttons;
        int k=p.keys;
        int keys=Hat(k)|(k&0x300);
        if((k&0x4000)!=0)keys|=0x10; // X / square
        if((k&0x1000)!=0)keys|=0x20; // A / cross
        if((k&0x2000)!=0)keys|=0x40; // B / circle
        if((k&0x8000)!=0)keys|=0x80; // Y / triangle
        if((k&0x20)!=0)keys|=0x1000; // share
        if((k&0x10)!=0)keys|=0x2000; // options
        if((k&0x40)!=0)keys|=0x4000;
        if((k&0x80)!=0)keys|=0x8000;
        if(p.l>0)keys|=0x0400;
        if(p.r>0)keys|=0x0800;
        int battery=Clamp(frame.battery,0,100);
        var report=new Ds4{lx=Stick8(p.lx),ly=Stick8(Invert(p.ly)),rx=Stick8(p.rx),ry=Stick8(Invert(p.ry)),
            keys=(ushort)keys,special=(byte)(((sequence&63)<<2)|(frame.touch?2:0)),lt=p.l,rt=p.r,
            timestamp=unchecked((ushort)(microseconds*3/16)),battery=(byte)(battery*255/100),
            power=(byte)(0x10|(battery+9)/10)};
        // SDL sensor units are radians/s and m/s². USB DS4 uses 16 units
        // per degree/s and 8192 units per g, on the same axes as SDL.
        if(frame.motion){
            const double factor=16*180/Math.PI;
            report.gx=Unit(frame.gx*factor);report.gy=Unit(frame.gy*factor);report.gz=Unit(frame.gz*factor);
        }
        if(frame.accel){
            const double factor=8192/9.80665;
            report.ax=Unit(frame.ax*factor);report.ay=Unit(frame.ay*factor);report.az=Unit(frame.az*factor);
        }
        return report;
    }

    internal interface IBus : IDisposable
    {
        bool Connect(bool sony);
        bool Send(InputFrame input);
        int Feedback();
        string Provider {get;}
        bool MotionSupported {get;}
    }
    static Func<IBus> makeBus=delegate{return new NativeBus();};
    static Func<Func<bool>,IBus> makeNintendo81=cancel=>new NintendoBus81(cancel);

    internal sealed class NativeBus : IBus
    {
        const string Lib="ViGEmClient.dll";
        const uint Ok=0x20000000;
        internal const string ClientHash="00303F99E1968D523FBD08A7C691D60D145B7335059EC593947841D124C10875";
        [DllImport("cfgmgr32.dll", CharSet=CharSet.Unicode)] static extern int CM_Get_Device_Interface_List_SizeW(out uint n,ref Guid guid,string instance,uint flags);
        [DllImport(Lib, CallingConvention=CallingConvention.Cdecl)] static extern IntPtr vigem_alloc();
        [DllImport(Lib, CallingConvention=CallingConvention.Cdecl)] static extern void vigem_free(IntPtr client);
        [DllImport(Lib, CallingConvention=CallingConvention.Cdecl)] static extern uint vigem_connect(IntPtr client);
        [DllImport(Lib, CallingConvention=CallingConvention.Cdecl)] static extern void vigem_disconnect(IntPtr client);
        [DllImport(Lib, CallingConvention=CallingConvention.Cdecl)] static extern IntPtr vigem_target_ds4_alloc();
        [DllImport(Lib, CallingConvention=CallingConvention.Cdecl)] static extern IntPtr vigem_target_x360_alloc();
        [DllImport(Lib, CallingConvention=CallingConvention.Cdecl)] static extern void vigem_target_free(IntPtr target);
        [DllImport(Lib, CallingConvention=CallingConvention.Cdecl)] static extern uint vigem_target_add(IntPtr client,IntPtr target);
        [DllImport(Lib, CallingConvention=CallingConvention.Cdecl)] static extern uint vigem_target_remove(IntPtr client,IntPtr target);
        [DllImport(Lib, CallingConvention=CallingConvention.Cdecl)] static extern uint vigem_target_ds4_update_ex(IntPtr client,IntPtr target,Ds4 report);
        [DllImport(Lib, CallingConvention=CallingConvention.Cdecl)] static extern uint vigem_target_x360_update(IntPtr client,IntPtr target,Xusb report);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        delegate void XFeedback(IntPtr client,IntPtr target,byte large,byte small,byte led,IntPtr context);
        [StructLayout(LayoutKind.Sequential,Pack=1)] struct Rgb { public byte red,green,blue; }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        delegate void PsFeedback(IntPtr client,IntPtr target,byte large,byte small,Rgb color,IntPtr context);
        [DllImport(Lib, CallingConvention=CallingConvention.Cdecl)] static extern uint vigem_target_x360_register_notification(IntPtr client,IntPtr target,XFeedback notify,IntPtr state);
        [DllImport(Lib, CallingConvention=CallingConvention.Cdecl)] static extern uint vigem_target_ds4_register_notification(IntPtr client,IntPtr target,PsFeedback notify,IntPtr state);
        [DllImport(Lib, CallingConvention=CallingConvention.Cdecl)] static extern void vigem_target_x360_unregister_notification(IntPtr target);
        [DllImport(Lib, CallingConvention=CallingConvention.Cdecl)] static extern void vigem_target_ds4_unregister_notification(IntPtr target);

        // Static callback roots outlive the driver's notification thread.
        // Nothing on the native callback stack can call SDL or the Windows UI.
        static readonly XFeedback xFeedback=delegate(IntPtr c,IntPtr p,byte l,byte s,byte led,IntPtr state){Motors(c,p,l,s);};
        static readonly PsFeedback psFeedback=delegate(IntPtr c,IntPtr p,byte l,byte s,Rgb led,IntPtr state){Motors(c,p,l,s);};
        static readonly System.Collections.Generic.Dictionary<IntPtr,NativeBus> receivers=
            new System.Collections.Generic.Dictionary<IntPtr,NativeBus>();
        static void Motors(IntPtr c,IntPtr p,byte low,byte high)
        {
            lock(receivers){
                NativeBus bus;
                if(receivers.TryGetValue(p,out bus)&&bus.client==c)
                    Interlocked.Exchange(ref bus.motor,low|(high<<8));
            }
        }
        int motor=-1;
        public int Feedback(){return Interlocked.Exchange(ref motor,-1);}
        XboxPad vhf;
        internal int player132;
        public string Provider{get{return vhf!=null?"vibeshine":attached?"vigem":"none";}}
        public bool MotionSupported{get{var output=vhf;return ps&&(output==null?attached:output.MotionSupported);}}
        IntPtr client,target;
        bool connected,attached,ps;
        volatile bool registered;
        int registrations;
        long retryNotifications;
        public bool FeedbackAvailable{
            get{var output=vhf;return output==null?registered:output.FeedbackSupported;}
        }
        int sequence;

        internal static bool Verified(string path)
        {
            try{
                var file=new FileInfo(path);
                if(!file.Exists||file.Length!=141312||(file.Attributes&FileAttributes.ReparsePoint)!=0)return false;
                using(var sha=SHA256.Create())using(var stream=file.OpenRead())
                    return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","")==ClientHash;
            }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
        }
        public static bool Available()
        {
            uint n;Guid g=new Guid("96e42b22-f5e9-42f8-b043-ed0f932f014f");
            return CM_Get_Device_Interface_List_SizeW(out n,ref g,null,0)==0&&n>1&&
                Verified(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,Lib));
        }

        public bool Connect(bool sony)
        {
            ps=sony;
            if(!Available()){
                // Winpollo's inbox VHF driver presents an Xbox Series
                // (XInput) or a DS4. It cannot expose an XUSB 360 pad.
                if(!XboxPad.Available())return false;
                vhf=new XboxPad();vhf.Connect(sony,player132);
                return vhf.Connected;
            }
            client=vigem_alloc();
            if(client==IntPtr.Zero||vigem_connect(client)!=Ok)return false;
            connected=true;
            target=ps?vigem_target_ds4_alloc():vigem_target_x360_alloc();
            if(target==IntPtr.Zero||vigem_target_add(client,target)!=Ok)return false;
            attached=true;
            lock(receivers)receivers.Add(target,this);
            RegisterFeedback81();
            return true;
        }
        void RegisterFeedback81()
        {
            // Register only from this target's worker. A failure in the
            // return channel must not unplug a working controller.
            if(registered||registrations>=3||clock.ElapsedMilliseconds<retryNotifications)return;
            registrations++;
            try{
                registered=ps?vigem_target_ds4_register_notification(client,target,psFeedback,IntPtr.Zero)==Ok:
                    vigem_target_x360_register_notification(client,target,xFeedback,IntPtr.Zero)==Ok;
            }catch(EntryPointNotFoundException){registrations=3;}
            retryNotifications=clock.ElapsedMilliseconds+1500;
        }
        public bool Send(InputFrame input)
        {
            if(vhf!=null){
                var p=input.buttons;
                if(ps&&vhf.MotionSupported){
                    vhf.Sensor(true,input.motion?input.gx:0,input.motion?input.gy:0,input.motion?input.gz:0);
                    if(input.accel)vhf.Sensor(false,input.ax,input.ay,input.az);
                }
                bool ok=vhf.Send(p.keys|(ps&&input.touch?0x100000:0),p.lx,p.ly,p.rx,p.ry,p.l,p.r);
                ushort low,high;
                if(ok&&vhf.Rumble(out low,out high))Interlocked.Exchange(ref motor,(low>>8)|(high&0xff00));
                return ok;
            }
            if(!attached)return false;
            if(!registered)RegisterFeedback81();
            long micros=(long)(clock.ElapsedTicks*(1000000.0/Stopwatch.Frequency));
            return ps?vigem_target_ds4_update_ex(client,target,ToDs4(input,micros,sequence++))==Ok:
                vigem_target_x360_update(client,target,ToXbox(input.buttons))==Ok;
        }
        public void Dispose()
        {
            registrations=3;
            if(vhf!=null){vhf.Dispose();vhf=null;}
            if(attached)lock(receivers)receivers.Remove(target);
            if(registered){
                if(ps)vigem_target_ds4_unregister_notification(target);
                else vigem_target_x360_unregister_notification(target);
                registered=false;
            }
            if(attached){
                Send(new InputFrame());
                vigem_target_remove(client,target);
                attached=false;
            }
            if(target!=IntPtr.Zero){vigem_target_free(target);target=IntPtr.Zero;}
            if(connected){vigem_disconnect(client);connected=false;}
            if(client!=IntPtr.Zero){vigem_free(client);client=IntPtr.Zero;}
        }
    }

    // Device creation can block while Windows enumerates the controller.
    // Serialize attach, reports, neutralization and detach on one worker.
    // Never overlap two targets for one physical device.
    sealed class VirtualWorker
    {
        readonly object gate=new object();
        readonly AutoResetEvent wake=new AutoResetEvent(false);
        readonly Thread thread;
        readonly IBus bus;
        public readonly string kind,key;
        public readonly long session81=Interlocked.Increment(ref sessions81);
        public volatile int sentEdges81;
        bool sentDown81;
        public volatile bool ready,done,failed;
        volatile bool stop;
        public bool stopping{get{return stop;}}
        InputFrame frame;
        long last;
        public VirtualWorker(string kind,string key,int player)
        {
            this.kind=kind;this.key=key;
            bus=kind=="ns2pro"?makeNintendo81(()=>stop):makeBus();
            var native=bus as NativeBus;
            if(native!=null)native.player132=player;
            thread=new Thread(Run){IsBackground=true,Name="Luma gamepad output"};
            thread.Start();
        }
        public void RequestStop(){stop=true;wake.Set();}
        public void Close(){RequestStop();if(thread.Join(1300))wake.Dispose();}
        public void Submit(InputFrame value,long now)
        {
            lock(gate){frame=value;last=now;}
            wake.Set();
        }
        public int Feedback(){return bus.Feedback();}
        public bool FeedbackAvailable{
            get{var native=bus as NativeBus;return native==null||native.FeedbackAvailable;}
        }
        public string Provider{get{return bus.Provider;}}
        public bool MotionSupported{get{return bus.MotionSupported;}}
        void Run()
        {
            try{
                using(bus){
                    if(!bus.Connect(kind=="ps")||!bus.Send(new InputFrame())){failed=true;return;}
                    ready=true;
                    while(!stop){
                        wake.WaitOne(160);
                        if(stop)break;
                        InputFrame next;
                        lock(gate){next=clock.ElapsedMilliseconds-last>300?new InputFrame():frame;}
                        if(!bus.Send(next)){failed=true;break;}
                        // Count reports accepted by the bus, never just queued
                        // submissions. Held buttons can generate many reports.
                        bool down=(next.buttons.keys&2)!=0;
                        if(down&&!sentDown81)sentEdges81++;
                        sentDown81=down;
                    }
                }
            }catch(Exception){failed=true;}
            finally{ready=false;done=true;}
        }
    }

    VirtualWorker worker;
    long retryVirtual;
    bool isNeutral=true;
    // Never forward a held press twice across the physical -> virtual handoff.
    // A target is visible first with an empty report, then the out-of-process
    // verifier acknowledges this specific HID collection. Timeouts latch a
    // physical fallback until the route changes or the controller reconnects.
    string guardedRoute68="";
    long verificationStarted68=-1;
    bool fallback68,armed68;
    const int VerifyTimeout68=4200;
    string currentOutput="none",currentStatus="waiting",buttonMap="ABXY";
    bool Live{get{return worker!=null&&!worker.stopping&&worker.ready&&!worker.done;}}
    string Provider{get{return Live?worker.Provider:"none";}}
    bool MotionRequested{get{return worker!=null&&!worker.stopping&&(worker.kind=="ps"||worker.kind=="ns2pro");}}
    static bool vigemAvailable,xboxForced,overlay,playnite;

    // The selected player is the legacy single-player view of the same state.
    static VirtualWorker virtualWorker{get{return selected==null?null:selected.worker;}}
    static bool VirtualLive{get{return selected!=null&&selected.Live;}}
    static string activeOutput{get{return selected==null?"none":selected.currentOutput;}}
    static string outputStatus{get{return selected==null?"disconnected":selected.currentStatus;}}
    static bool outputNeutral{get{return selected==null||selected.isNeutral;}}

    // Defer joining detached workers. SDL must continue polling other players
    // while Windows retires a target. A reconnect cannot reuse the key early.
    static readonly System.Collections.Generic.List<VirtualWorker> retiring=
        new System.Collections.Generic.List<VirtualWorker>();
    static bool AnyVirtual()
    {
        if(retiring.Count!=0)return true;
        foreach(var p in pads.Values)if(p.worker!=null)return true;
        return false;
    }
    void ReleaseTarget()
    {
        HaltMotor81(clock.ElapsedMilliseconds);
        guardedRoute68="";armed68=fallback68=false;verificationStarted68=-1;
        if(worker==null)return;
        worker.RequestStop();
        retiring.Add(worker);
        worker=null;
    }
    static void CloseVirtual()
    {
        foreach(var p in pads.Values)p.ReleaseTarget();
        foreach(var w in retiring)w.Close();
        retiring.Clear();
    }
    static void CollectTargets(long now)
    {
        for(int i=retiring.Count-1;i>=0;i--){
            var target=retiring[i];
            if(!target.done)continue;
            target.Close();
            retiring.RemoveAt(i);
            outputCooldown=now+2400;
        }
    }

    [DllImport(lib)] static extern int SDL_GetGamepadPowerInfo(IntPtr device,out int percent);
    bool accelerometer;
    readonly float[] accel=new float[3];
    int battery;
    long nextPower,sensorSampleAt=-500;
    void SetAccelerometer(bool use)
    {
        if(use==accelerometer)return;
        if(use&&SDL_GamepadHasSensor(dev,1)==0)return;
        if(SDL_SetGamepadSensorEnabled(dev,1,(byte)(use?1:0))!=0)accelerometer=use;
    }
    InputFrame VirtualFrame(bool sony,long now)
    {
        var tuning=TuningFor();
        var f=new InputFrame{buttons=Report(ButtonState(),buttonMap)};
        if(!sony)return f;
        if(now>=nextPower){
            SDL_GetGamepadPowerInfo(dev,out battery);
            nextPower=now+5000;
        }
        f.battery=battery;
        f.touch=SDL_GetGamepadButton(dev,20)!=0;
        if(sensor&&now-sensorSampleAt<=80&&gyro!=null&&gyro.Checked&&(tuning.useGyro??manba)&&tuning.gyro>0&&pendingCenter==0){
            double scale=tuning.gyro/100.0;
            f.gx=(data[0]-bx)*scale*(tuning.invertY?-1:1);
            f.gy=(data[1]-by)*scale*(tuning.invertX?-1:1);
            f.gz=(data[2]-bz)*scale;
            f.motion=true;
        }
        if(accelerometer&&SDL_GetGamepadSensorData(dev,1,accel,3)!=0){
            f.ax=accel[0];f.ay=accel[1];f.az=accel[2];f.accel=true;
        }
        return f;
    }

    static string DesiredOutput(Tuning t,bool force,bool physicalXbox,bool profile)
    {
        if(force)return physicalXbox?"switch":"xbox";
        if(profile&&t.output=="auto")return "xbox";
        return t.output;
    }

    // The service owns the filter and its recovery journal. Submit a single
    // group snapshot, never one replacement list per player. Its worker can
    // confirm a request later, so the request itself is not proof of isolation.
    static Action<string[]> submitFilter65=ids=>Hide65.Submit(ids);
    static Func<string,bool> filterHidden65=id=>Hide65.Hidden(id);
    static Func<string> filterStatus65=()=>Hide65.Status;
    static Func<bool> filterPlaynite65=()=>Hide65.PlayniteAllowed;
    static Func<bool> lumaActive65=()=>Hide65.LumaActive;
    static Action closeFilter65=()=>Hide65.Close();
    static readonly System.Collections.Generic.List<string> requested65=
        new System.Collections.Generic.List<string>(16);
    static string[] submitted65;
    static long renew65;
    static void UpdateFilter65(long now)
    {
        requested65.Clear();
        foreach(var p in pads.Values){
            // A worker is ready only after Connect and the first neutral
            // report both succeed. A retiring or failed target never qualifies.
            if(p.collection65==""||!p.Live||p.currentOutput!=p.worker.kind)continue;
            if(!requested65.Contains(p.collection65))requested65.Add(p.collection65);
        }
        requested65.Sort(StringComparer.Ordinal);
        bool change=submitted65==null||submitted65.Length!=requested65.Count;
        if(!change)for(int i=0;i<submitted65.Length;i++){
            if(submitted65[i]!=requested65[i]){change=true;break;}
        }
        if(!change&&now<renew65)return;
        if(change)submitted65=requested65.ToArray();
        submitFilter65(submitted65);
        renew65=now+500;
    }
    static void CloseFilter65()
    {
        try{submitFilter65(new string[0]);}
        finally{closeFilter65();submitted65=null;renew65=0;}
    }
    static bool Neutral65(bool hidden,bool canReadPlaynite)
    {
        return !hidden||(!overlay&&playnite&&canReadPlaynite);
    }

    bool SafeCollection68()
    {
        if(String.IsNullOrWhiteSpace(collection65))return false;
        foreach(var p in pads.Values)
            if(p!=this&&String.Equals(collection65,p.collection65,StringComparison.OrdinalIgnoreCase))return false;
        return true;
    }

    // XInput has four user indices. Count native Xbox devices first. In a
    // mixed SDL game a fifth Switch can use HID with the same button map.
    // Keep that route for this session if another player goes to sleep.
    // Xbox and explicit emulator overrides retain their requested family.
    static readonly Pad[] lineup132=new Pad[MaxPlayers132];
    bool extraHid132,gameProfile132;
    string requested132;
    static void PlanPlayers132(bool profile,bool active)
    {
        Array.Clear(lineup132,0,lineup132.Length);
        int remaining=4;
        bool mixed=active&&settings.exclusive&&!xboxForced&&emulator112=="";
        foreach(var p in pads.Values){
            lineup132[p.player132-1]=p;
            var tuning=p.TuningFor();
            p.gameProfile132=profile&&tuning!=defaults&&tuning.output=="auto";
            string desired=active?DesiredOutput(tuning,xboxForced,p.family=="xbox",p.gameProfile132):"switch";
            p.requested132=EmulatedFamily112(emulator112,p.family,desired,active,xboxForced,settings.exclusive);
            if(p.family=="xbox"&&p.requested132!="ps"&&p.requested132!="ns2pro")remaining--;
        }
        foreach(var p in lineup132){
            if(p==null)continue;
            if(!mixed||p.requested132!="xbox"||p.family=="xbox"||!p.SafeCollection68()){
                p.extraHid132=false;
                continue;
            }
            if(!p.extraHid132&&remaining>0){remaining--;continue;}
            p.extraHid132=true;
            p.requested132="ps";
        }
    }

    // Selection controls editing and the desktop mouse, never player order.
    static void OutputTick(long now)
    {
        PollEmulator112(now);
        CollectTargets(now);
        bool profile=xboxWindow&&autoXbox!=null&&autoXbox.Checked;
        bool active=lumaActive65();
        PlanPlayers132(profile,active);
        foreach(var p in lineup132)if(p!=null)p.Route(now,active);
        UpdateFilter65(now);
        xboxState=activeOutput=="xbox"?"Activo":outputStatus=="unavailable"?"Reconectando":"En espera";
    }
    void Route(long now,bool active)
    {
        RouteOutput81(now,active);
        bool live=Live;
        int signal=live?worker.Feedback():-1;
        RouteMotor81(now,live?worker.session81:0,signal,live&&worker.FeedbackAvailable,
            live&&!isNeutral&&hidden65&&currentStatus=="ready",TuningFor().rumble);
    }
    void RouteOutput81(long now,bool active)
    {
        var t=TuningFor();
        hidden65=collection65!=""&&filterHidden65(collection65);
        string desired=requested132;
        // Switch and Joy-Con stay native. "switch" always means passthrough
        // in legacy files. Only an explicit "ns2pro" can start the client.
        if(desired=="ns2pro"&&family=="switch")desired="switch";
        bool nintendo=desired=="ns2pro";
        // A physical member of the requested family already satisfies the
        // route. Never clone it when promoting an automatic Xbox profile.
        bool native=desired==family&&(family=="xbox"||family=="ps");
        bool emulate=!native&&(desired=="xbox"||desired=="ps"||nintendo);
        if(desired!=guardedRoute68){
            guardedRoute68=desired;armed68=fallback68=false;verificationStarted68=-1;
        }
        if(emulate&&!SafeCollection68())fallback68=true;
        if(nintendo&&!settings.exclusive)fallback68=true;
        bool permitted=settings.exclusive||settings.allowShared||xboxForced||gameProfile132;
        // Use the team layout for every seat, including new receivers not yet
        // in the desktop snapshot. An explicit calibrated row takes priority.
        if(bits==0)buttonMap=t.map!=""?t.map:faceMap;
        bool motion=emulate&&!fallback68&&permitted&&(desired=="ps"||nintendo);
        SetAccelerometer(motion||this==probing81);
        if(this!=selected){
            SetGyro(motion||this==probing81);
            if(sensor)ReadMotion(now);
        }
        isNeutral=true;currentOutput="none";
        if(worker!=null&&worker.done){
            if(nintendo&&worker.failed&&worker.kind==desired)fallback68=true;
            retryVirtual=worker.failed&&worker.kind==desired?now+3000:0;
            worker.Close();worker=null;outputCooldown=now+2400;
        }
        if(worker!=null&&(worker.stopping||!emulate||!permitted||worker.kind!=desired||fallback68)){
            armed68=false;verificationStarted68=-1;
            worker.RequestStop();
            currentStatus="waiting";return;
        }
        if(fallback68){
            currentOutput="switch";
            currentStatus=hidden65?"waiting":"fallback";
            isNeutral=hidden65;return;
        }
        if(!emulate){
            currentOutput=native?desired:desired=="switch"?(active&&xboxForced?"xbox":"switch"):"none";
            currentStatus=hidden65?"waiting":"ready";isNeutral=false;return;
        }
        if(!permitted){currentStatus="hide-required";return;}
        if(!nintendo&&!vigemAvailable&&!busPresent){currentStatus="driver";return;}
        if(worker==null){
            if(now<retryVirtual){currentStatus="unavailable";return;}
            foreach(var old in retiring)if(old.key==key){currentStatus="waiting";return;}
            armed68=false;verificationStarted68=-1;
            worker=new VirtualWorker(desired,key,player132);
        }
        if(!Live){currentStatus="waiting";return;}
        currentOutput=desired;
        if(!hidden65){
            armed68=false;currentStatus="waiting";
            worker.Submit(new InputFrame(),now);
            if(verificationStarted68<0)verificationStarted68=now;
            if(now-verificationStarted68>=VerifyTimeout68){
                fallback68=true;currentOutput="none";worker.RequestStop();
            }
            return;
        }
        verificationStarted68=-1;
        bool panel=panels154.Muted(now);
        bool muted=panel||MutedBar133(now)||Neutral65(hidden65,playnite&&filterPlaynite65());
        bool stickReady=StickReady154(panel);
        if(muted)armed68=false;
        else if(!armed68&&stickReady&&ButtonState()==0&&ltOut<30&&rtOut<30)armed68=true;
        isNeutral=muted||!armed68;
        // Drop feedback as well as input during the transition.
        var frame=isNeutral?new InputFrame():VirtualFrame(desired=="ps"||nintendo,now);
        if(isNeutral&&!panel&&barActive133&&manba&&now<pulseUntil133&&desired=="xbox"&&
           pending133==BarCommand.None&&dialog133==null&&BarOpen())
            frame.buttons.keys=pulse133;
        worker.Submit(frame,now);
        currentStatus=!muted&&!armed68?"release":"ready";
    }

    // Each physical connection owns its state, including a new independent
    // return channel on a mode change. The callback never invokes SDL.
    static Func<IntPtr,ushort,ushort,uint,byte> sendMotor81=SDL_RumbleGamepad;
    int feedback81,motor81,motorStops81,motorErrors81;
    string rumbleLink81="waiting";
    int requestedMotor81,appliedMotor81,appliedGain81;
    long motorSession81,motorExpires81,motorRefresh81,motorRetry81;
    const int MotorLimit81=4000,MotorDuration81=460,MotorRefresh81=180;
    void HaltMotor81(long now)
    {
        requestedMotor81=0;motorExpires81=motorRefresh81=motorRetry81=0;
        // A direct diagnostic pulse replaces the game's last SDL effect.
        // Its own duration and stop belong to the diagnostics code.
        if(appliedMotor81!=0&&now>=pulseUntil){
            if(sendMotor81(dev,0,0,0)!=0)motorStops81++;
            else motorErrors81++;
        }
        appliedMotor81=0;
    }
    void RouteMotor81(long now,long session,int signal,bool available,bool forward,int gain)
    {
        if(motorSession81!=session){HaltMotor81(now);motorSession81=session;}
        if(signal>0)feedback81++;
        if(!rumble||session==0||!available||!forward||gain<=0){
            HaltMotor81(now);
            rumbleLink81=!rumble?"unsupported":session==0?(currentStatus=="ready"||currentStatus=="fallback"?"native":"waiting"):
                !available?"unavailable":!forward?"paused":"muted";
            return;
        }
        // -1 means that nothing changed. A zero is an explicit stop and
        // cancels any effect awaiting the end of a manual test.
        if(signal>=0){
            requestedMotor81=signal;
            motorExpires81=signal==0?0:now+MotorLimit81;
        }
        if(now<pulseUntil){
            appliedMotor81=0;rumbleLink81="paused";return;
        }
        if(requestedMotor81==0||now>=motorExpires81){
            int old=motorErrors81;
            HaltMotor81(now);
            rumbleLink81=motorErrors81==old?"ready":"error";return;
        }
        if(now<motorRetry81){rumbleLink81="error";return;}
        if(appliedMotor81!=requestedMotor81||appliedGain81!=gain||now>=motorRefresh81){
            // Some games send a state once and only send its stop later.
            // Renew a bounded SDL effect, never leave a motor latched on.
            ushort low=(ushort)((requestedMotor81&255)*257*gain/100);
            ushort high=(ushort)(((requestedMotor81>>8)&255)*257*gain/100);
            uint duration=(uint)Math.Min(MotorDuration81,motorExpires81-now);
            if(sendMotor81(dev,low,high,duration)==0){
                motorErrors81++;motorRetry81=now+250;rumbleLink81="error";return;
            }
            motor81++;appliedMotor81=requestedMotor81;appliedGain81=gain;motorRefresh81=now+MotorRefresh81;
        }
        rumbleLink81="active";
    }
}
