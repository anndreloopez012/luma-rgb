using System;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;

// Every SDL operation, including hotplug and feedback, runs on the existing
// message thread. No raw paths, serial numbers or input traces go to disk.
public partial class Pad
{
    [DllImport(lib)] static extern IntPtr SDL_GetGamepadSerial(IntPtr p);
    [DllImport(lib)] static extern IntPtr SDL_GetGamepadPathForID(uint id);
    [DllImport(lib)] static extern Guid SDL_GetGamepadGUIDForID(uint id);
    [DllImport(lib)] static extern int SDL_GetGamepadTypeForID(uint id);
    [DllImport(lib)] static extern uint SDL_GetGamepadProperties(IntPtr p);
    [DllImport(lib)] static extern byte SDL_GetBooleanProperty(uint properties, string key, byte fallback);
    [DllImport(lib)] static extern byte SDL_GamepadHasAxis(IntPtr p, int axis);
    [DllImport(lib)] static extern byte SDL_GamepadHasButton(IntPtr p, int button);
    [DllImport("cfgmgr32.dll", CharSet=CharSet.Unicode)] static extern int CM_Locate_DevNodeW(out uint dev, string instance, uint flags);
    [DllImport("cfgmgr32.dll")] static extern int CM_Get_Parent(out uint parent, uint dev, uint flags);
    [DllImport("cfgmgr32.dll", CharSet=CharSet.Unicode)] static extern int CM_Get_Device_IDW(uint dev,StringBuilder value,uint length,uint flags);
    [DllImport("cfgmgr32.dll", CharSet=CharSet.Unicode)] static extern uint CM_Get_DevNode_Registry_PropertyW(
        uint dev,uint property,out uint kind,[Out]byte[] bytes,ref uint length,uint flags);

    static string Utf8(IntPtr p)
    {
        if(p==IntPtr.Zero)return "";
        int len=0;
        while(len<2048&&Marshal.ReadByte(p,len)!=0)len++;
        var bytes=new byte[len];
        Marshal.Copy(p,bytes,0,len);
        return Encoding.UTF8.GetString(bytes).Trim();
    }

    static string Family(int type)
    {
        if(type==2||type==3)return "xbox";
        if(type>=4&&type<=6)return "ps";
        // SDL 3.4 identifies GameCube separately at 11.
        if(type>=7&&type<=10)return "switch";
        return "generic";
    }

    // A virtual Xbox controller can have exactly the same VID/PID as a physical
    // one. Inspect its parent bus where a HID path is available. When SDL exposes
    // only XInput indices, do not adopt newly arriving Xbox pads during output.
    static bool FromVirtualBus(string path)
    {
        if(path.IndexOf("VIBESHINEVIRTUALGAMEPAD",StringComparison.OrdinalIgnoreCase)>=0||
           path.IndexOf("VIGEMBUS",StringComparison.OrdinalIgnoreCase)>=0||
           path.IndexOf("USBIP_WIN2",StringComparison.OrdinalIgnoreCase)>=0)return true;
        if(!path.StartsWith(@"\\?\",StringComparison.Ordinal))return false;
        var parts=path.Substring(4).Split('#');
        if(parts.Length<4)return false;
        uint child;
        if(CM_Locate_DevNodeW(out child,String.Join(@"\",parts,0,3),0)!=0)return false;
        var sb=new StringBuilder(512);
        for(int i=0;i<12;i++){
            uint parent;
            if(CM_Get_Parent(out parent,child,0)!=0)break;
            if(CM_Get_Device_IDW(parent,sb,(uint)sb.Capacity,0)!=0)break;
            if(sb.ToString().StartsWith(@"ROOT\VIBESHINEVIRTUALGAMEPAD\",StringComparison.OrdinalIgnoreCase)||
               sb.ToString().StartsWith(@"ROOT\VIGEMBUS\",StringComparison.OrdinalIgnoreCase)||
               UsbIpRoot81(parent,sb.ToString()))return true;
            child=parent;
        }
        return false;
    }

    static bool HasPhysicalParent(string path)
    {
        if(!path.StartsWith(@"\\?\",StringComparison.Ordinal))return false;
        var parts=path.Substring(4).Split('#');
        uint child;
        if(parts.Length<4||CM_Locate_DevNodeW(out child,String.Join(@"\",parts,0,3),0)!=0)return false;
        var sb=new StringBuilder(512);
        for(int i=0;i<12;i++){
            uint parent;
            if(CM_Get_Parent(out parent,child,0)!=0||CM_Get_Device_IDW(parent,sb,(uint)sb.Capacity,0)!=0)break;
            string name=sb.ToString();
            if(name.StartsWith(@"USB\",StringComparison.OrdinalIgnoreCase)||
               name.StartsWith(@"BTHENUM\",StringComparison.OrdinalIgnoreCase)||
               name.StartsWith(@"BTHLEDEVICE\",StringComparison.OrdinalIgnoreCase))return true;
            child=parent;
        }
        return false;
    }

    // Resolve the exact HID top-level collection opened by SDL. Never infer
    // a device from a model, serial number, container or player number. Mixed
    // receivers may also expose an unrelated keyboard or mouse collection.
    static string Collection65(string source)
    {
        if(String.IsNullOrEmpty(source)||source.Length>=512||
           !source.StartsWith(@"\\?\HID#",StringComparison.OrdinalIgnoreCase))return "";
        var parts=source.Substring(4).ToUpperInvariant().Split('#');
        if(parts.Length!=4||parts[3]!="{4D1E55B2-F16F-11CF-88CB-001111000030}")return "";
        for(int i=1;i<=2;i++){
            if(parts[i].Length==0||parts[i].Any(c=>!(c>='A'&&c<='Z')&&!(c>='0'&&c<='9')&&
                "_&+-{}.".IndexOf(c)<0))return "";
        }
        return String.Join(@"\",parts,0,3);
    }

    static string[] IdList65(uint dev,uint property)
    {
        var bytes=new byte[4096];
        uint kind,length=(uint)bytes.Length;
        if(CM_Get_DevNode_Registry_PropertyW(dev,property,out kind,bytes,ref length,0)!=0||
           kind!=7||length<4||length>bytes.Length||(length&1)!=0)return new string[0];
        return Encoding.Unicode.GetString(bytes,0,(int)length).TrimEnd('\0').Split('\0');
    }

    static bool GameCollection65(IEnumerable<string> ids)
    {
        bool game=false;
        foreach(var value in ids){
            string id=value.ToUpperInvariant();
            if(id=="HID_DEVICE_SYSTEM_GAME"||id=="HID_DEVICE_UP:0001_U:0004"||
               id=="HID_DEVICE_UP:0001_U:0005")game=true;
            else if(id.StartsWith("HID_DEVICE_SYSTEM_",StringComparison.Ordinal)||
                    id.StartsWith("HID_DEVICE_UP:",StringComparison.Ordinal))return false;
        }
        return game;
    }

    static string PhysicalCollection65(string path)
    {
        string id=Collection65(path);
        if(id=="")return "";
        try{
            uint node;
            if(CM_Locate_DevNodeW(out node,id,0)!=0||FromVirtualBus(path)||!HasPhysicalParent(path))return "";
            var canonical=new StringBuilder(512);
            if(CM_Get_Device_IDW(node,canonical,(uint)canonical.Capacity,0)!=0||
               !String.Equals(canonical.ToString(),id,StringComparison.OrdinalIgnoreCase))return "";
            // CM_DRP_HARDWAREID and CM_DRP_COMPATIBLEIDS are REG_MULTI_SZ.
            return GameCollection65(IdList65(node,2).Concat(IdList65(node,3)))?id:"";
        }catch(DllNotFoundException){return "";}catch(EntryPointNotFoundException){return "";}
    }

    static string HashKey(string text)
    {
        using(var sha=SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text)),0,12).Replace("-","").ToLowerInvariant();
    }

    static bool UsableSerial(string value)
    {
        var letters=value.Where(Char.IsLetterOrDigit).Select(Char.ToUpperInvariant).ToArray();
        return letters.Length>=4&&letters.Distinct().Count()>1&&value!="0123456789";
    }

    static string DeviceKey(string model,string serial,string path,out bool reliable)
    {
        reliable=UsableSerial(serial);
        var seed=model+"|"+(reliable?"s:"+serial:"p:"+path);
        string key=HashKey(seed);
        int n=0;
        // Two receivers can advertise the same serial. Once a collision
        // is seen, keep the secondary receiver's alias on a reverse-order
        // reconnect instead of giving it the absent player's calibration.
        if(reliable&&path!=""){
            string alias=HashKey(seed+"|"+path+"|1");
            string owner;
            // Once a repeated serial has been observed, only the original
            // physical path can inherit its primary calibration.
            if(collisions132.Contains(alias)||owners152.TryGetValue(key,out owner)&&owner!=alias){
                key=alias;reliable=false;n=1;
            }else{
                var primary=pads.Values.FirstOrDefault(p=>p.key==key);
                if(primary!=null&&!String.IsNullOrEmpty(primary.path)&&primary.path!=path&&owners152.Count<128){
                    owners152[key]=HashKey(seed+"|"+primary.path+"|1");roomDirty152=true;
                }
            }
        }
        while(pads.Values.Any(p=>p.key==key)){
            reliable=false;
            key=HashKey(seed+"|"+path+"|"+(++n).ToString(System.Globalization.CultureInfo.InvariantCulture));
            if(n==1&&path!=""&&collisions132.Count<128&&collisions132.Add(key))roomDirty152=true;
        }
        return key;
    }
    static readonly HashSet<string> collisions132=new HashSet<string>();
    // Luma player numbers persist for identifiable controllers. XInput owns
    // its own user indices. Never change another player's number when a
    // controller sleeps, returns or becomes the one being edited.
    const int MaxPlayers132=16;
    static readonly string[] previousPlayers132=new string[MaxPlayers132];
    int player132;
    static int Player132(string key)
    {
        return Assign152(key,true);
    }

    static Pad OpenPad(uint index)
    {
        int type=SDL_GetGamepadTypeForID(index);
        ushort vid=SDL_GetGamepadVendorForID(index),pid=SDL_GetGamepadProductForID(index);
        string path=Utf8(SDL_GetGamepadPathForID(index));
        if(FromVirtualBus(path))return null;
        // Never adopt an anonymous reappearance of our Switch 2 target.
        if(vid==0x057e&&pid==0x2069&&!HasPhysicalParent(path)&&
           (AnyVirtual()||clock.ElapsedMilliseconds<outputCooldown))return null;
        bool suspect=(vid==0x045e&&(pid==0x028e||pid==0x02ea||pid==0x0b12))||
            (vid==0x054c&&(pid==0x05c4||pid==0x09cc))||
            (path==""&&(Family(type)=="xbox"||Family(type)=="ps"))||
            path.IndexOf("HID_DEVICE_SYSTEM_VHF",StringComparison.OrdinalIgnoreCase)>=0;
        // A HID path leading to a physical USB/Bluetooth devnode wins over VID/PID.
        // Keep ambiguous XInput-only identities out while our own pads are enumerating.
        if(suspect&&!HasPhysicalParent(path)&&(AnyVirtual()||clock.ElapsedMilliseconds<outputCooldown))return null;
        var dev=SDL_OpenGamepad(index);
        if(dev==IntPtr.Zero)return null;
        try{
            var pad=new Pad{dev=dev,id=index,manba=vid==0x057e&&pid==0x2009,path=path};
            pad.collection65=PhysicalCollection65(path);
            pad.guid=BitConverter.ToString(SDL_GetGamepadGUIDForID(index).ToByteArray()).Replace("-","").ToLowerInvariant();
            string model=vid.ToString("x4")+pid.ToString("x4");
            pad.hardware=vid.ToString("x4")+":"+pid.ToString("x4");
            if(vid==0&&pid==0)model+=pad.guid;
            pad.key=DeviceKey(model,Utf8(SDL_GetGamepadSerial(dev)),path,out pad.hasSerial);
            string name=Utf8(SDL_GetGamepadName(dev));
            pad.display=new string(name.Where(c=>!Char.IsControl(c)&&!Char.IsSurrogate(c)).Take(56).ToArray()).Trim();
            if(pad.display=="")pad.display="Mando";
            pad.family=pad.manba?"switch":Family(type);
            uint props=SDL_GetGamepadProperties(dev);
            pad.rumble=SDL_GetBooleanProperty(props,"SDL.joystick.cap.rumble",0)!=0;
            pad.hasSensor=SDL_GamepadHasSensor(dev,2)!=0;
            pad.left=SDL_GamepadHasAxis(dev,0)!=0&&SDL_GamepadHasAxis(dev,1)!=0;
            pad.right=SDL_GamepadHasAxis(dev,2)!=0&&SDL_GamepadHasAxis(dev,3)!=0;
            pad.hasLt=SDL_GamepadHasAxis(dev,4)!=0;
            pad.hasRt=SDL_GamepadHasAxis(dev,5)!=0;
            pad.hasFace=Enumerable.Range(0,4).All(i=>SDL_GamepadHasButton(dev,i)!=0);
            pad.hasDown81=SDL_GamepadHasButton(dev,12)!=0;
            pad.remember152=pad.hasSerial||Collection65(path)!=""||
                (!String.IsNullOrEmpty(path)&&HasPhysicalParent(path));
            pad.player132=pad.remember152?Player132(pad.key):Assign152(pad.key,false);
            return pad;
        }catch{SDL_CloseGamepad(dev);throw;}
    }

    internal sealed class Tuning
    {
        public string id="",game="",map="",output="auto";
        public bool allowShared=false,exclusive=false;
        public Tuning[] devices=null;
        public int left=100,right=100,deadL=0,deadR=0,triggerL=0,triggerR=0,maxL=100,maxR=100,rumble=100,gyro=100;
        public bool invertX=false,invertY=false;
        public bool? useGyro=null;
        public long test=0,center=0;

        internal static Tuning Parse(string content)
        {
            if(String.IsNullOrEmpty(content)||content.Length>32768||content.Contains("__type"))return null;
            try{
                var p=serializer.Deserialize<Tuning>(content);
                if(!Normalize(p))return null;
                if(p.devices!=null){
                    if(p.devices.Length>16)return null;
                    var seen=new HashSet<string>(StringComparer.Ordinal);
                    foreach(var entry in p.devices){
                        if(!Normalize(entry)||entry.id==""||entry.devices!=null||!seen.Add(entry.id))return null;
                        // Only the root can authorize a virtual device or a test pulse.
                        entry.allowShared=p.allowShared;entry.exclusive=p.exclusive;
                        entry.game=p.game;entry.test=entry.center=0;
                    }
                }
                return p;
            }catch(Exception){
                // Invalid or partial writes must not change live routing.
                return null;
            }
        }
        static bool Normalize(Tuning p)
        {
            if(p==null||p.id==null||p.game==null||p.map==null)return false;
            if(p.output=="native")p.output="switch";
            if(p.output!="auto"&&p.output!="ps"&&p.output!="xbox"&&p.output!="switch"&&p.output!="ns2pro")return false;
            if(p.id!=""&&(p.id.Length!=24||p.id.Any(c=>!Uri.IsHexDigit(c))))return false;
            if(p.map!=""&&(p.map.Length!=4||!"ABXY".All(c=>p.map.Contains(c))))return false;
            if(p.game.Length>240||p.game.IndexOfAny(Path.GetInvalidFileNameChars())>=0)return false;
            p.id=p.id.ToLowerInvariant();
            p.left=Clamp(p.left,25,200);p.right=Clamp(p.right,25,200);
            p.deadL=Clamp(p.deadL,0,45);p.deadR=Clamp(p.deadR,0,45);
            p.triggerL=Clamp(p.triggerL,0,90);p.triggerR=Clamp(p.triggerR,0,90);
            p.maxL=Clamp(p.maxL,p.triggerL+10,100);
            p.maxR=Clamp(p.maxR,p.triggerR+10,100);
            p.rumble=Clamp(p.rumble,0,100);p.gyro=Clamp(p.gyro,0,200);
            return true;
        }
    }

    static readonly JavaScriptSerializer serializer=new JavaScriptSerializer{MaxJsonLength=32768,RecursionLimit=8};
    static Tuning settings=new Tuning();
    static readonly Tuning defaults=new Tuning();
    static string lastConfig="";
    static long configAt,outputCooldown;
    static long lastWritten,checkBusAt;
    static bool busPresent;
    static Pad selected;
    bool manba,hasSerial,hasSensor,rumble,left,right,hasLt,hasRt,hasFace;
    string key,path,display,guid,family,hardware;
    string collection65="";
    bool hidden65;
    static long sessions81=DateTime.UtcNow.Ticks;
    readonly long session81=System.Threading.Interlocked.Increment(ref sessions81);
    bool hasDown81,down81;
    int downEdges81,motion81,gz81;
    long edgeAt81=-1;
    static long pulseAck81;
    static bool pulseAccepted81;
    static Pad probing81;
    int bits;
    int ax,ay,cx,cy,ltRaw,rtRaw;
    int axOut,ayOut,cxOut,cyOut,ltOut,rtOut;
    int rawGx,rawGy;
    long pulseUntil;

    static int Clamp(int v,int min,int max){return Math.Max(min,Math.Min(max,v));}

    // Radial dead zones maintain the angle. The gain is linear outside
    // the dead zone and the diagonal gate preserves full axis travel.
    internal static void Stick(int x,int y,int dead,int gain,out int ox,out int oy)
    {
        ox=x;oy=y;
        if(dead==0&&gain==100)return;
        double radius=Math.Sqrt((double)x*x+(double)y*y);
        double start=32767.0*dead/100;
        if(radius<=start){ox=oy=0;return;}
        double edge=32767.0*radius/Math.Max(Math.Abs(x),Math.Abs(y));
        double scale=(radius-start)/(edge-start)*edge/radius*gain/100;
        ox=Clamp((int)Math.Round(x*scale),-32768,32767);
        oy=Clamp((int)Math.Round(y*scale),-32768,32767);
    }

    internal static int Trigger62(int value,int threshold,int maximum)
    {
        int raw=Clamp(value,0,32767);
        int t=raw*100-32767*threshold;
        if(t<=0)return 0;
        int range=32767*(maximum-threshold);
        if(t>=range)return 255;
        return (t*255)/range;
    }

    internal struct Output
    {
        public int keys,lx,ly,rx,ry;
        public byte l,r;
    }
    Output Report(int buttons,string map)
    {
        return new Output{keys=ButtonMask(Map61(buttons,map)),lx=axOut,ly=Invert(ayOut),
            rx=cxOut,ry=Invert(cyOut),l=(byte)ltOut,r=(byte)rtOut};
    }

    void GyroStep(Tuning p,double x,double y,double dt,out int dx,out int dy)
    {
        double scale=dt*680*p.gyro/100.0;
        rx-=Trim(y-by)*scale*(p.invertX?-1:1);
        ry-=Trim(x-bx)*scale*(p.invertY?-1:1);
        dx=(int)rx;dy=(int)ry;rx-=dx;ry-=dy;
    }

    void Sample(Tuning p)
    {
        // Capture down edges on the SDL thread, including a quick tap that
        // starts and ends between two desktop telemetry frames.
        bool downNow=hasDown81&&SDL_GetGamepadButton(dev,12)!=0;
        if(downNow&&!down81){downEdges81++;edgeAt81=clock.ElapsedMilliseconds;}
        down81=downNow;
        bits=0;
        for(int i=0;i<4;i++)if(SDL_GetGamepadButton(dev,i)!=0)bits|=1<<i;
        ax=SDL_GetGamepadAxis(dev,0);ay=SDL_GetGamepadAxis(dev,1);
        cx=SDL_GetGamepadAxis(dev,2);cy=SDL_GetGamepadAxis(dev,3);
        ltRaw=Math.Max(0,(int)SDL_GetGamepadAxis(dev,4));
        rtRaw=Math.Max(0,(int)SDL_GetGamepadAxis(dev,5));
        Stick(ax,ay,p.deadL,p.left,out axOut,out ayOut);
        Stick(cx,cy,p.deadR,p.right,out cxOut,out cyOut);
        ltOut=Trigger62(ltRaw,p.triggerL,p.maxL);rtOut=Trigger62(rtRaw,p.triggerR,p.maxR);
        ReadRoom152(clock.ElapsedMilliseconds);
    }

    static void LoadTuning(long now)
    {
        if(now<configAt)return;
        configAt=now+180;
        try{
            var file=new FileInfo(Path.Combine(profileDir,"mando62.json"));
            if(!file.Exists){settings=defaults;lastConfig="";lastWritten=0;return;}
            if(file.Length<2||file.Length>32768||(file.Attributes&FileAttributes.ReparsePoint)!=0)return;
            long stamp=file.LastWriteTimeUtc.Ticks;
            if(stamp==lastWritten)return;
            var content=File.ReadAllText(file.FullName);
            if(content==lastConfig){lastWritten=stamp;return;}
            var incoming=Tuning.Parse(content);
            if(incoming!=null){
                settings=incoming;lastConfig=content;lastWritten=stamp;
                checkGame=contextAt=scanAt=0;
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }

    static Pad Choose(string id)
    {
        if(!String.IsNullOrEmpty(id))return pads.Values.FirstOrDefault(p=>p.key==id);
        Pad first=null;
        foreach(var p in pads.Values)
            if(first==null||(p.manba&&!first.manba)||(p.manba==first.manba&&p.id<first.id))first=p;
        return first;
    }

    // Settings not present in a legacy file apply only to the selected pad.
    // A disconnected selection must not stop the other players.
    Tuning TuningFor()
    {
        if(settings.devices!=null)
            foreach(var entry in settings.devices)if(entry.id==key)return entry;
        if(settings.id==key||(settings.id==""&&this==selected))return settings;
        return defaults;
    }

    void Deselect()
    {
        if(pendingCenter>0)FinishCenter(false);
        if(rumble&&pulseUntil>clock.ElapsedMilliseconds)SDL_RumbleGamepad(dev,0,0,0);
        second101=pulseUntil=0;rx=ry=0;
        ready=home=square=aim=false;
        gesture=new SquareGesture();
        if(owner==id)owner=0;
    }

    void SetGyro(bool use)
    {
        if(!hasSensor||use==sensor)return;
        if(SDL_SetGamepadSensorEnabled(dev,2,(byte)(use?1:0))!=0)sensor=use;
        sensorSampleAt=-500;
    }

    static void SelectDevice(Pad candidate)
    {
        if(candidate==selected)return;
        if(selected!=null){
            selected.Deselect();
            if(!selected.MotionRequested)selected.SetGyro(false);
        }
        selected=candidate;
        allowed=false;checkGame=0;contextAt=0;scanAt=0;
        lastBits=-1;nextTelemetry=0;
        if(selected!=null)selected.SetGyro(true);
    }

    static long tested,centered;
    static bool rumbleResult,centerResult;
    long pendingCenter,centerDeadline;
    double sumX,sumY,sumZ;
    int samples;

    void FinishCenter(bool ok)
    {
        if(ok&&samples>0){
            bx=sumX/samples;by=sumY/samples;bz=sumZ/samples;
            stable=samples;rx=ry=0;
        }
        centered=pendingCenter;centerResult=ok;pendingCenter=0;nextTelemetry=0;
    }

    static bool Fresh(long ticks,long prior,long utc)
    {
        return ticks>prior&&ticks>utc-TimeSpan.TicksPerSecond*6&&ticks<=utc+TimeSpan.TicksPerSecond;
    }

    static void Requests(long now)
    {
        VerifyDevice81(now);
        foreach(var player in pads.Values)player.ContinueProbe101(now);
        if(settings.test<=tested&&settings.center<=centered)return;
        if(selected!=null&&settings.id!=""&&settings.id!=selected.key){
            if(settings.test>tested){tested=settings.test;rumbleResult=false;}
            if(settings.center>centered){centered=settings.center;centerResult=false;}
            nextTelemetry=0;
            return;
        }
        long utc=DateTime.UtcNow.Ticks;
        if(settings.test>tested){
            bool recent=Fresh(settings.test,tested,utc);
            tested=settings.test;
            rumbleResult=false;
            if(recent&&selected!=null&&selected.rumble&&settings.rumble>0&&now>=selected.pulseUntil){
                ushort pulse=(ushort)(settings.rumble*65535/100);
                rumbleResult=SDL_RumbleGamepad(selected.dev,pulse,pulse,480)!=0;
                if(rumbleResult)selected.pulseUntil=now+530;
            }
            nextTelemetry=0;
        }
        if(selected!=null&&selected.pendingCenter!=0){
            if(now>=selected.centerDeadline)selected.FinishCenter(false);
            else if(selected.pendingCenter==settings.center)return;
        }
        if(settings.center>centered&&!Fresh(settings.center,centered,utc)){
            centered=settings.center;centerResult=false;nextTelemetry=0;
            return;
        }
        if(Fresh(settings.center,centered,utc)&&(selected==null||selected.pendingCenter!=settings.center)){
            if(selected==null||!selected.sensor){centered=settings.center;centerResult=false;nextTelemetry=0;return;}
            selected.samples=0;selected.sumX=selected.sumY=selected.sumZ=0;
            selected.pendingCenter=settings.center;selected.centerDeadline=now+4000;
        }
    }

    static void VerifyDevice81(long now)
    {
        var old=probing81;
        probing81=null;
        VerifyLease81(now);
        if(old!=null&&old!=probing81){old.accel101=-1;old.window101=0;old.second101=0;}
    }
    static void VerifyLease81(long now)
    {
        if(probeView81==null)return;
        long stamp=probeView81.ReadInt64(0);
        if(stamp==0)return;
        long utc=DateTime.UtcNow.Ticks;
        if(!Fresh(stamp,0,utc))return;
        long session=probeView81.ReadInt64(8),pulse=probeView81.ReadInt64(16);
        if(probeView81.ReadInt64(0)!=stamp)return;
        Pad target=null;
        foreach(var item in pads.Values)if(item.session81==session){target=item;break;}
        if(target==null)return;
        probing81=target;
        if(target!=selected)target.SetGyro(true);
        if(pulse<=pulseAck81||pulse!=stamp)return;
        // A stale test command must never fire after a reconnect or restart.
        bool current=Fresh(pulse,pulseAck81,utc)&&utc-pulse<TimeSpan.TicksPerSecond*2;
        pulseAck81=pulse;
        pulseAccepted81=current&&target.StartProbe101(now);
        nextTelemetry=0;
    }

    internal void Measure(double x,double y,double z)
    {
        double magnitude=Math.Abs(x)+Math.Abs(y)+Math.Abs(z);
        rawGx=Clamp((int)Math.Round((x-bx)*180/Math.PI),-100,100);
        rawGy=Clamp((int)Math.Round((y-by)*180/Math.PI),-100,100);
        gz81=Clamp((int)Math.Round((z-bz)*180/Math.PI),-100,100);
        motion81++;
        if(pendingCenter!=0){
            if(magnitude>=0.32){samples=0;sumX=sumY=sumZ=0;return;}
            sumX+=x;sumY+=y;sumZ+=z;
            if(++samples>=60)FinishCenter(true);
            return;
        }
        if(!aim&&magnitude<0.32){
            double alpha=1.0/Math.Min(++stable,180);
            bx+=alpha*(x-bx);by+=alpha*(y-by);bz+=alpha*(z-bz);
        }
    }

    static bool GyroGame(string foreground)
    {
        if(String.IsNullOrEmpty(foreground)||selected==null)return false;
        if(selected.manba&&games.Contains(foreground))return true;
        if(!selected.manba&&(settings.id!=selected.key||settings.useGyro!=true))return false;
        if(foreground=="explorer"||foreground=="applicationframehost"||foreground=="luma"||
           foreground=="gamebar"||foreground=="playnite.fullscreenapp")return false;
        return String.Equals(foreground,settings.game,StringComparison.OrdinalIgnoreCase);
    }

    static int Pct(int v){return Clamp((int)Math.Round(100.0*v/32767),-100,100);}
    object Snapshot()
    {
        return new{
#if LUMA_PARITY
            mask161,edge161,stamp161,
#endif
            accept152,menu152,press152,sequence152,battery152,remember152,preferred152=Preferred152,
            player132,session81,hasDown81,down81,downEdges81,edgeAt81,motion81,gz81,accel101,
            feedback81,motor81,motorStops81,motorErrors81,rumbleLink81,
            route81=Live?worker.session81:0,
            sentEdges81=Live?worker.sentEdges81:0,
            hidden=hidden65,compatibleHide=collection65!="",
            output=TuningFor().output,activeOutput=currentOutput,outputStatus=currentStatus,outputNeutral=isNeutral,
            provider=Provider,motionSupported=Live&&worker.MotionSupported,
            id=key,name=display,family=family,serial=hasSerial,guid=guid,sdl=true,
            hardware=hardware,
            gyro=hasSensor&&(this!=selected||sensor),rumble=rumble,leftStick=left,rightStick=right,
            lt=hasLt,rt=hasRt,face=hasFace,lx=Pct(ax),ly=Pct(ay),rx=Pct(cx),ry=Pct(cy),
            l=Pct(ltRaw),r=Pct(rtRaw),gx=rawGx,gy=rawGy,bits=bits,stable=stable>=30&&pendingCenter==0,
            virtualOn=Live,tx=Pct(axOut),ty=Pct(ayOut),ux=Pct(cxOut),uy=Pct(cyOut),
            tl=(int)Math.Round(ltOut*100.0/255),tr=(int)Math.Round(rtOut*100.0/255)
        };
    }

    static MemoryMappedFile stateMap;
    static MemoryMappedViewAccessor stateView;
    static MemoryMappedFile probeMap81;
    static MemoryMappedViewAccessor probeView81;
    static long nextTelemetry;
    static byte[] previousState;
    static long unchangedAt;

    static string StateJson()
    {
        var list=pads.Values.OrderBy(p=>p.player132).Take(MaxPlayers132)
            .Select(p=>p.Snapshot()).ToArray();
        return serializer.Serialize(new{emulator112,id=selected==null?"":selected.key,pads=list,virtualAvailable=busPresent||vigemAvailable,
            pulseAck81,pulseAccepted81,roomAck152,roomSaved152,roomOnline152=roomOnline152&&!roomReadOnly152,
            hideStatus=filterStatus65(),hidden=selected!=null&&selected.hidden65,compatibleHide=selected!=null&&selected.collection65!="",
            output=settings.output,activeOutput=activeOutput,outputStatus=outputStatus,
            outputNeutral=outputNeutral,vigemAvailable=vigemAvailable,ds4Available=vigemAvailable||busPresent,xboxForced=xboxForced,
            provider=selected==null?"none":selected.Provider,
            motionSupported=VirtualLive&&selected.worker.MotionSupported,
            virtualEnabled=autoXbox!=null&&autoXbox.Checked,gyroEnabled=gyro!=null&&gyro.Checked,
            test=tested,result=rumbleResult,center=centered,centerOk=centerResult});
    }

    static void Publish(long now)
    {
        if(now<nextTelemetry)return;
        nextTelemetry=now+(panels154.visible?28:selected!=null?65:430);
        try{
            if(autoXbox!=null&&now>=checkBusAt){
                busPresent=XboxPad.Available();
                vigemAvailable=NativeBus.Available();
                checkBusAt=now+10000;
            }
            if(stateView==null){
                stateMap=MemoryMappedFile.CreateOrOpen(@"Local\Luma.Pads62",32768);
                stateView=stateMap.CreateViewAccessor(0,32768);
                probeMap81=MemoryMappedFile.CreateOrOpen(@"Local\Luma.Probe81",24);
                probeView81=probeMap81.CreateViewAccessor(0,24);
            }
            byte[] data=Encoding.UTF8.GetBytes(StateJson());
            if(data.Length>32756)return;
            if(now<unchangedAt&&previousState!=null&&data.SequenceEqual(previousState))return;
            previousState=data;unchangedAt=now+400;
            stateView.Write(0,0L);
            System.Threading.Thread.MemoryBarrier();
            stateView.Write(8,data.Length);
            stateView.WriteArray(12,data,0,data.Length);
            System.Threading.Thread.MemoryBarrier();
            stateView.Write(0,DateTime.UtcNow.Ticks);
        }catch(Exception){nextTelemetry=now+2000;}
    }

    static void EndTelemetry()
    {
        CloseRoom152();
        if(stateView!=null){stateView.Write(0,0L);stateView.Dispose();}
        if(stateMap!=null)stateMap.Dispose();
        if(probeView81!=null)probeView81.Dispose();
        if(probeMap81!=null)probeMap81.Dispose();
    }
}
