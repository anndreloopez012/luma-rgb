using System;
using System.Management;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

// System identification only determines presentation. The installer selection,
// battery presence and saved JSON can NEVER authorize a hardware write.
internal static class Handheld159 {
    internal sealed class State {
        public string model="",note="";
        public bool handheld,supported,dc;
        // watts is the sustained SETPOINT of the active profile, not power draw.
        // Keep the inactive Custom slot too, to avoid replacing the user's preset.
        public int min,max,watts=-1,mode=-1,custom=-1;
    }
    const string Original="Legion Go 8APU1";
    const int Custom=255;
    static readonly object gate=new object();
    static string Clean(string s){
        return Regex.Replace((s??"").ToUpperInvariant(),"[^A-Z0-9]+"," ").Trim();
    }
    internal static string Model(string manufacturer,string product,string version,string family,string board){
        string make=Clean(manufacturer),code=Clean(product);
        string names=code+" "+Clean(version)+" "+Clean(family)+" "+Clean(board);
        if(make=="LENOVO"){
            if(Regex.IsMatch(code,@"^83(N0|N1)[A-Z0-9]*$")||Regex.IsMatch(names,@"\bLEGION GO (2|8ASP2|8AHP2)\b"))return "Legion Go 2";
            if(Regex.IsMatch(code,@"^83(L3|Q2|Q3|N6)[A-Z0-9]*$")||Regex.IsMatch(names,@"\bLEGION GO S\b"))return "Legion Go S";
            if(Regex.IsMatch(code,@"^83E1[A-Z0-9]*$")||code=="LEGION GO 8APU1"||Clean(version)=="LEGION GO 8APU1")
                return Original;
            if(Regex.IsMatch(names,@"\bLEGION GO\b"))return "Legion Go";
        }
        if((make.StartsWith("ASUSTEK ",StringComparison.Ordinal)||make=="ASUS"||make=="ASUSTEK")&&
            Regex.IsMatch(names,@"\b(ROG (XBOX )?ALLY|RC71L|RC72LA|RC73YA|RC73XA)\b"))return "ROG Ally";
        if((make=="VALVE"||make=="VALVE CORPORATION")&&Regex.IsMatch(names,@"\b(JUPITER|GALILEO|STEAM DECK)\b"))return "Steam Deck";
        if((make=="MSI"||make.StartsWith("MICRO STAR INTERNATIONAL",StringComparison.Ordinal))&&Regex.IsMatch(names,@"\bCLAW\b"))return "MSI Claw";
        if(make=="GPD"&&Regex.IsMatch(names,@"\b(G161[789] [0-9]{2}|WIN (MINI|MAX|[2345]))\b"))return "GPD Win";
        if((make.Contains("AYANEO")||make=="AYA NEO")&&Regex.IsMatch(names,@"\b(AIR|KUN|NEXT|SLIDE|FLIP|AYANEO (2|2S|3|2021))\b"))return "AYANEO";
        if((make.Contains("ONEXPLAYER")||make.Contains("ONE NETBOOK")||make.Contains("ONENETBOOK"))&&
            Regex.IsMatch(names,@"\b(ONEXPLAYER|ONE XPLAYER|ONEXFLY)\b"))return "OneXPlayer";
        if(make.Contains("ZOTAC")&&Regex.IsMatch(names,@"\b(GAMING )?ZONE\b"))return "Zotac Zone";
        return "";
    }
    static string Detect(){
        try{
            using(var key=Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\BIOS")){
                if(key==null)return "";
                Func<string,string> get=name=>key.GetValue(name) as string;
                return Model(get("SystemManufacturer"),get("SystemProductName"),get("SystemVersion"),get("SystemFamily"),get("BaseBoardProduct"));
            }
        }catch(System.Security.SecurityException){}catch(UnauthorizedAccessException){}catch(System.IO.IOException){}
        return "";
    }
    internal static bool IsHandheld(){return Detect()!="";}
    static State Fallback(string model,string note){
        return new State{handheld=model!="",model=model==""?"PC":model,note=note};
    }

    // Legion Go 8APU1 only. No register access or third party driver.
    // Lenovo thermal presets and 5-30 W envelope
    // https://download.lenovo.com/pccbbs/pubs/legion_go_8apu1/user_guide/es/index.html
    // Firmware MOF and IDs for the original model
    // https://github.com/hhd-dev/hwinfo/blob/master/devices/legion_go/readme.md
    // https://docs.kernel.org/wmi/devices/lenovo-wmi-gamezone.html
    internal interface Board {
        bool Battery();
        int Mode();
        int Limit();
        int Steady(int mode);
        void SetMode(int mode);
        void SetCustom(int watts);
        void Pause();
    }
    sealed class Legion : Board,IDisposable {
        ManagementObject thermal,features;
        static ManagementObject Get(string name,string a,string b){
            using(var cls=new ManagementClass(@"root\WMI:"+name)){
                if(cls.Methods[a]==null||cls.Methods[b]==null)throw new InvalidOperationException();
                var options=new EnumerationOptions {Timeout=TimeSpan.FromSeconds(2),Rewindable=false};
                using(var objects=cls.GetInstances(options)){
                    ManagementObject selected=null;
                    try{
                        foreach(ManagementObject item in objects){
                            if(!true.Equals(item["Active"])){item.Dispose();continue;}
                            if(selected!=null){item.Dispose();throw new InvalidOperationException();}
                            selected=item;
                        }
                        if(selected!=null)return selected;
                    }catch{if(selected!=null)selected.Dispose();throw;}
                }
            }
            throw new InvalidOperationException();
        }
        internal Legion(){
            try{
                thermal=Get("LENOVO_GAMEZONE_DATA","GetSmartFanMode","SetSmartFanMode");
                features=Get("LENOVO_OTHER_METHOD","GetFeatureValue","SetFeatureValue");
            }catch{Dispose();throw;}
        }
        public void Dispose(){
            if(thermal!=null)thermal.Dispose();
            if(features!=null)features.Dispose();
        }
        static int Invoke(ManagementObject obj,string method,Action<ManagementBaseObject> set,string field){
            using(var input=set==null?null:obj.GetMethodParameters(method)){
                if(set!=null)set(input);
                using(var output=obj.InvokeMethod(method,input,new InvokeMethodOptions{Timeout=TimeSpan.FromSeconds(2)})){
                    if(field==null)return 0; // void setter, ALWAYS verify by reading back
                    if(output==null||!(output[field] is uint))throw new InvalidOperationException();
                    return checked((int)(uint)output[field]);
                }
            }
        }
        public bool Battery(){
            var line=SystemInformation.PowerStatus.PowerLineStatus;
            if(line==PowerLineStatus.Unknown)throw new InvalidOperationException();
            return line==PowerLineStatus.Offline;
        }
        public int Mode(){return Invoke(thermal,"GetSmartFanMode",null,"Data");}
        public void SetMode(int mode){
            if(!Known(mode))throw new InvalidOperationException();
            Invoke(thermal,"SetSmartFanMode",p=>p["Data"]=(uint)mode,null);
        }
        public int Limit(){return Invoke(features,"GetFeatureValue",p=>p["IDs"]=0x0106FF00u,"value");}
        public int Steady(int mode){
            if(!Known(mode))throw new InvalidOperationException();
            return Invoke(features,"GetFeatureValue",p=>p["IDs"]=0x01020000u|((uint)mode<<8),"value");
        }
        public void SetCustom(int watts){
            // Only the sustained limit. Never modify fan curves, voltage, boost
            // thresholds, thermal limits or the undocumented "extreme" mode.
            if(!InRange(watts,Cap(this,Battery()))||Mode()!=Custom)throw new InvalidOperationException();
            Invoke(features,"SetFeatureValue",p=>{p["IDs"]=0x0102FF00u;p["value"]=(uint)watts;},null);
        }
        public void Pause(){Thread.Sleep(85);}
    }
    static bool Known(int n){return n==1||n==2||n==3||n==Custom;}
    static bool InRange(int w,int limit){return w>=5&&w<=limit&&limit<=30;}
    static int Cap(Board b,bool dc){
        int limit=b.Limit();
        if(limit<5||limit>30)throw new InvalidOperationException();
        return Math.Min(dc?25:30,limit);
    }
    internal static State Snapshot(Board b){
        bool dc=b.Battery();
        int mode=b.Mode();
        if(!Known(mode))throw new InvalidOperationException();
        int max=Cap(b,dc),custom=b.Steady(Custom),current=mode==Custom?custom:b.Steady(mode);
        if(!InRange(current,30)||!InRange(custom,30)||b.Mode()!=mode||b.Battery()!=dc)throw new InvalidOperationException();
        return new State{model=Original,handheld=true,dc=dc,mode=mode,custom=custom,watts=current,min=5,max=max,
            supported=true,note=custom>max?"Revisa el límite en Legion Space.":"TDP sostenido · "+(dc?"Batería":"Corriente")};
    }
    internal static bool Valid(State state){
        return state!=null&&state.handheld&&state.supported&&state.model==Original&&Known(state.mode)&&
            state.min==5&&InRange(state.max,state.dc?25:30)&&InRange(state.custom,30)&&InRange(state.watts,30)&&
            (state.mode!=Custom||state.custom==state.watts);
    }
    static bool Same(State a,State b){
        return Valid(a)&&Valid(b)&&a.mode==b.mode&&a.custom==b.custom&&a.watts==b.watts;
    }
    static bool Unchanged(Board board,State expected){
        return board.Battery()==expected.dc&&board.Mode()==expected.mode&&
            board.Steady(Custom)==expected.custom&&Cap(board,expected.dc)==expected.max;
    }
    static State SetMode(Board board,State before,int next){
        if(!Unchanged(board,before))throw new InvalidOperationException();
        board.SetMode(next);
        for(int i=0;i<12;i++){
            board.Pause();
            int actual=board.Mode();
            if(actual==next)return Snapshot(board);
            if(actual!=before.mode)break;
        }
        throw new InvalidOperationException();
    }
    static State SetWatts(Board board,State before,int target){
        if(before.mode!=Custom||!InRange(target,before.max)||!Unchanged(board,before))throw new InvalidOperationException();
        if(before.custom==target)return before;
        board.SetCustom(target);
        for(int i=0;i<12;i++){
            board.Pause();
            int value=board.Steady(Custom);
            if(value==target)return Snapshot(board);
            if(value!=before.custom)break;
        }
        throw new InvalidOperationException();
    }
    // Recheck all conditions against the live board. The saved copy is never
    // the authority for hardware identity, allowed ranges or the active mode.
    internal static bool Change(Board b,State expected,int watts,State restore,out State after){
        after=Snapshot(b);
        if(!Same(expected,after)){
            after.note="El modo cambió. Actualiza el panel.";return false;
        }
        bool undo=restore!=null;
        if(undo){
            if(!Valid(restore)||expected.mode!=Custom||
               restore.mode!=Custom&&b.Steady(restore.mode)!=restore.watts){
                after.note="El perfil original ya no coincide.";return false;
            }
            watts=restore.custom;
        }else if(expected.dc!=after.dc||expected.max!=after.max){
            after.note="Cambió la alimentación. Revisa el límite.";return false;
        }
        // After unplugging, a previously owned custom setting may be above
        // the new cap. Allow lowering it but never write the old, higher value.
        if(!InRange(watts,after.max)||!undo&&after.mode!=Custom&&!InRange(after.custom,after.max)){
            after.note="Límite distinto. Revisa Legion Space.";return false;
        }
        var start=after;
        int entered=start.custom;
        try{
            if(after.mode!=Custom){
                after=SetMode(b,after,Custom);
                // Firmware can reset Custom to its own default on entry.
                // Never overwrite a concurrent edit with a stale command.
                if(after.mode!=Custom||start.dc!=after.dc||start.max!=after.max||
                   after.custom!=start.custom&&after.custom!=after.max)
                    throw new InvalidOperationException();
                entered=after.custom;
            }
            after=SetWatts(b,after,watts);
            if(after.mode!=Custom||after.custom!=watts||start.dc!=after.dc)throw new InvalidOperationException();
            if(undo&&restore.mode!=Custom)after=SetMode(b,after,restore.mode);
            if(undo&&!Same(restore,after))throw new InvalidOperationException();
            return true;
        }catch{
            // Never blindly replay on timeout or when a user has changed mode.
            after=Snapshot(b);
            // If entering Custom reset the inactive slot to its firmware default
            // and the watt write then failed, still return to the original mode.
            if(start.mode!=Custom&&after.mode==Custom&&(after.custom==start.custom||after.custom==entered))
                after=SetMode(b,after,start.mode);
            after.note="Lenovo no confirmó el cambio. Revisa Legion Space.";
            return false;
        }
    }
    static bool Run(State before,int watts,State restore,out State after){
        lock(gate){
            string model=Detect();
            if(model!=Original){
                after=Fallback(model,model==""?"Energía de Windows":"TDP gestionado por el fabricante");
                return false;
            }
            try{
                using(var board=new Legion()){
                    if(before==null){after=Snapshot(board);return true;}
                    return Change(board,before,watts,restore,out after);
                }
            }catch{
                after=Fallback(model,"Lenovo no ofrece acceso al TDP. Usa Legion Space.");
                return false;
            }
        }
    }
    internal static State Read(){State state;Run(null,0,null,out state);return state;}
    internal static bool TrySet(State before,int watts,out State after){
        if(before==null){after=Read();return false;}
        return Run(before,watts,null,out after);
    }
    internal static bool TryRestore(State applied,State original,out State after){
        if(applied==null||original==null){after=Read();return false;}
        return Run(applied,0,original,out after);
    }
}
