using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Collections.Generic;
using System.Windows.Threading;
using Playnite.SDK;

public sealed partial class LumaCollections {
    // Playnite 10.67 uses SDL2 (sdl2-compat). Never initialize SDL, open or
    // close a device, drain its events, write a mapping file or set SDL hints.
    internal static partial class ManbaMapping {
        internal const string SwitchGuid="0300bb977e0500000920000000026803";
        internal const string Face="ABXY";
        const string Dll="SDL2.dll";
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);
        [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern uint SDL_WasInit(uint flags);
        [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern void SDL_LockJoysticks();
        [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern void SDL_UnlockJoysticks();
        [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int SDL_NumJoysticks();
        [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern ushort SDL_JoystickGetDeviceVendor(int i);
        [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern ushort SDL_JoystickGetDeviceProduct(int i);
        [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int SDL_JoystickGetDeviceInstanceID(int i);
        [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int SDL_GetHintBoolean(string hint,int fallback);
        [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern IntPtr SDL_GameControllerFromInstanceID(int id);
        [DllImport("SDL3.dll",CallingConvention=CallingConvention.Cdecl)] static extern IntPtr SDL_GetGamepadFromID(int id);
        [DllImport("SDL3.dll",CallingConvention=CallingConvention.Cdecl)] static extern int SDL_GetGamepadButtonLabel(IntPtr pad,int button);
        [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern IntPtr SDL_GameControllerMapping(IntPtr controller);
        [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern byte SDL_GameControllerGetButton(IntPtr controller,int button);
        [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern void SDL_free(IntPtr memory);
        [DllImport(Dll,CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Ansi,ExactSpelling=true)]
        static extern int SDL_GameControllerAddMapping([In] byte[] mapping);

        internal static bool Valid(string layout){
            if(layout==null||layout.Length!=4)return false;
            foreach(char c in Face)if(layout.IndexOf(c)<0)return false;
            return true;
        }
        // sdl2-compat may already exchange AB/XY when reading a Switch by
        // label. Convert both the input and output of an arbitrary permutation
        // between logical SDL2 buttons and physical SDL3 mapping positions.
        internal static string ToPhysical(string layout,bool byLabel){
            if(!Valid(layout))return null;
            if(!byLabel)return layout;
            var physical=new char[4];
            for(int i=0;i<4;i++)physical[i^1]=Face[Face.IndexOf(layout[i])^1];
            return new string(physical);
        }
        // The desktop calibration reads SDL3 directly, before SDL2's
        // compatibility swap. Only the OUTPUT must compensate for labels.
        internal static string FromBridge(string layout,bool byLabel){
            if(!Valid(layout))return null;
            if(!byLabel)return layout;
            var p=new char[4];
            for(int i=0;i<p.Length;i++)p[i]=Face[Face.IndexOf(layout[i])^1];
            return new string(p);
        }
        // SDL2 compatibility releases can expose zero-based instance IDs
        // where SDL3 uses one-based IDs. Match the borrowed handle itself.
        static int NativeId(IntPtr handle,int id){
            if(GetModuleHandle("SDL3.dll")==IntPtr.Zero||handle==IntPtr.Zero)return -1;
            if(id>0&&SDL_GetGamepadFromID(id)==handle)return id;
            if(id<Int32.MaxValue&&SDL_GetGamepadFromID(id+1)==handle)return id+1;
            return -1;
        }
        static bool UsesLabels(IntPtr handle,int id){
            try{
                return NativeId(handle,id)>0&&
                    SDL_GetHintBoolean("SDL_GAMECONTROLLER_USE_BUTTON_LABELS",1)!=0&&SDL_GetGamepadButtonLabel(handle,0)==2;
            }catch(EntryPointNotFoundException){return false;}
        }
        // Preserve every non-face field, including hats, sticks, triggers,
        // capture and guide. Reject partial mappings and unexpected bindings.
        internal static string SetLayout(string mapping,string layout){
            if(!Valid(layout)||string.IsNullOrEmpty(mapping)||mapping.Length>2048)return null;
            foreach(char ch in mapping)if(ch<' '||ch>'~')return null;
            var tokens=mapping.Split(',');
            if(tokens.Length<8||tokens[0]!=SwitchGuid||tokens[1]!="*")return null;
            int seen=0,assigned=0;bool crc=false,windows=false;
            for(int i=2;i<tokens.Length;i++){
                string token=tokens[i];
                if(token.StartsWith("crc:",StringComparison.Ordinal)){
                    if(crc||token!="crc:97bb")return null;
                    crc=true;
                }
                if(token.StartsWith("platform:",StringComparison.Ordinal)){
                    if(windows||token!="platform:Windows")return null;
                    windows=true;
                }
                if(token.Length<2||token[1]!=':')continue;
                int position="abxy".IndexOf(token[0]);
                if(position<0)continue;
                if((seen&(1<<position))!=0)return null;
                seen|=1<<position;
                if(token.Length!=4||token[2]!='b'||token[3]<'0'||token[3]>'3')return null;
                assigned|=1<<(token[3]-'0');
                tokens[i]=token[0]+":b"+layout.IndexOf(Face[position]);
            }
            return seen==15&&assigned==15&&crc&&windows?String.Join(",",tokens):null;
        }
        // Luma publishes exactly one SDL GUID. Serial numbers and Windows
        // hardware paths never cross this boundary. An empty selection is an
        // explicit request to release the old binding, never a wildcard.
        internal static bool ValidGuid(string guid){
            if(guid==null||guid.Length!=32||guid=="00000000000000000000000000000000")return false;
            foreach(char c in guid)if("0123456789abcdef".IndexOf(c)<0)return false;
            return true;
        }
        internal static string SelectedGuid(string line){
            if(String.IsNullOrEmpty(line)||line.Length>256)return "";
            string[] fields=line.Trim().Split(' ');
            if(fields.Length!=6||!ValidGuid(fields[5]))return "";
            for(int i=0;i<3;i++){
                if(fields[i].Length!=6)return "";
                foreach(char c in fields[i])if(!Uri.IsHexDigit(c))return "";
            }
            return fields[5];
        }

        // Generic devices often assign e.g. b1,b2,b0,b3, or b4,b5,b6,b7.
        // Permute the *original* bindings, never assume that b0 is South.
        // Leave analog, hat, shared or otherwise ambiguous face inputs alone.
        internal static string Rebind(string mapping,string guid,string layout){
            if(!ValidGuid(guid)||!Valid(layout)||String.IsNullOrEmpty(mapping)||mapping.Length>4096)return null;
            foreach(char c in mapping)if(Char.IsControl(c))return null;
            var tokens=mapping.Split(',');
            if(tokens.Length<7||tokens[0]!=guid||tokens[1].Length==0)return null;
            int[] positions={-1,-1,-1,-1};
            string[] buttons=new string[4];
            bool windows=false,crc=false;
            for(int i=2;i<tokens.Length;i++){
                string token=tokens[i];
                if(token.Length==0)continue;
                if(token.StartsWith("platform:",StringComparison.Ordinal)){
                    if(windows||token!="platform:Windows")return null;
                    windows=true;continue;
                }
                if(token.StartsWith("crc:",StringComparison.Ordinal)){
                    if(crc||!token.Equals("crc:"+guid.Substring(6,2)+guid.Substring(4,2),StringComparison.OrdinalIgnoreCase))return null;
                    crc=true;continue;
                }
                if(token.Length<2||token[1]!=':')continue;
                int p="abxy".IndexOf(token[0]);if(p<0)continue;
                byte number;
                if(positions[p]>=0||token.Length<4||token.Length>6||token[2]!='b'||
                    !Byte.TryParse(token.Substring(3),System.Globalization.NumberStyles.None,
                      System.Globalization.CultureInfo.InvariantCulture,out number)||token.Substring(3)!=number.ToString(System.Globalization.CultureInfo.InvariantCulture))return null;
                buttons[p]=token.Substring(2);positions[p]=i;
            }
            if(!windows)return null;
            for(int p=0;p<4;p++){
                if(positions[p]<0)return null;
                for(int j=2;j<tokens.Length;j++){
                    int colon=tokens[j].IndexOf(':');
                    if(j!=positions[p]&&colon>0&&tokens[j].Substring(colon+1)==buttons[p])return null;
                }
            }
            for(int p=0;p<4;p++)
                tokens[positions[p]]="abxy"[p]+":"+buttons[layout.IndexOf(Face[p])];
            return String.Join(",",tokens);
        }

        static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
        static string NativeString(IntPtr p){
            if(p==IntPtr.Zero)return "";
            int n=0;
            while(n<8192&&Marshal.ReadByte(p,n)!=0)n++;
            if(n>=8192)return "";
            byte[] bytes=new byte[n];Marshal.Copy(p,bytes,0,n);
            return Utf8.GetString(bytes);
        }
        static string Read(IntPtr pad){
            IntPtr p=SDL_GameControllerMapping(pad);
            if(p==IntPtr.Zero)return null;
            try{return NativeString(p);}finally{SDL_free(p);}
        }
        static bool Write(string mapping){
            return SDL_GameControllerAddMapping(Utf8.GetBytes(mapping+"\0"))>=0;
        }
        [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern Guid SDL_JoystickGetDeviceGUID(int index);
        [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int SDL_JoystickIsVirtual(int index);
        [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern IntPtr SDL_JoystickPathForIndex(int index);
        [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] static extern int CM_Locate_DevNodeW(out uint dev,string instance,uint flags);
        [DllImport("cfgmgr32.dll")] static extern int CM_Get_Parent(out uint parent,uint dev,uint flags);
        [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] static extern int CM_Get_Device_IDW(uint dev,StringBuilder text,uint length,uint flags);
        static bool IsVirtual(int index){
            if(SDL_JoystickIsVirtual(index)!=0)return true;
            string path=NativeString(SDL_JoystickPathForIndex(index));
            if(path.IndexOf("VIBESHINEVIRTUALGAMEPAD",StringComparison.OrdinalIgnoreCase)>=0)return true;
            if(!path.StartsWith(@"\\?\",StringComparison.Ordinal))return false;
            var parts=path.Substring(4).Split('#');
            if(parts.Length<4)return false;
            uint child;if(CM_Locate_DevNodeW(out child,String.Join(@"\",parts,0,3),0)!=0)return false;
            var text=new StringBuilder(512);
            for(int i=0;i<12;i++){
                uint parent;
                if(CM_Get_Parent(out parent,child,0)!=0||CM_Get_Device_IDW(parent,text,512,0)!=0)break;
                if(text.ToString().StartsWith(@"ROOT\VIBESHINEVIRTUALGAMEPAD\",StringComparison.OrdinalIgnoreCase)||
                   text.ToString().StartsWith(@"ROOT\VIGEMBUS\",StringComparison.OrdinalIgnoreCase))return true;
                child=parent;
            }
            return false;
        }
        static string DeviceGuid(int index){
            return BitConverter.ToString(SDL_JoystickGetDeviceGUID(index).ToByteArray()).Replace("-","").ToLowerInvariant();
        }
        // SDL2 shares mappings by GUID. Retain one original per model, even
        // when the model is connected twice. Never write any files to SDL.
        sealed class Lease {
            internal string Original,Installed;
            internal int Id;
        }
        static readonly Dictionary<string,Lease> leases=new Dictionary<string,Lease>();
        static int Held(IntPtr handle){
            int bits=0;
            for(int i=0;i<4;i++)if(SDL_GameControllerGetButton(handle,i)!=0)bits|=1<<i;
            return bits;
        }
        static Result ReleaseModel(string guid,bool force){
            Lease lease;
            if(!leases.TryGetValue(guid,out lease))return Result.Ready;
            var handle=SDL_GameControllerFromInstanceID(lease.Id);
            if(handle!=IntPtr.Zero){
                string live=Read(handle);
                if(!Equivalent(live,lease.Installed,guid)){leases.Remove(guid);return Result.Ready;}
                if(!force&&Held(handle)!=0)return Result.Held;
            }
            if(!Write(lease.Original))return Result.Failed;
            leases.Remove(guid);return Result.Ready;
        }
        static Result Release(bool force){
            var result=Result.Ready;
            foreach(string guid in new List<string>(leases.Keys)){
                var current=ReleaseModel(guid,force);
                if(current!=Result.Ready)result=current;
            }
            return result;
        }
        internal static void Stop(){
            if(leases.Count==0)return;
            try{
                if(GetModuleHandle(Dll)==IntPtr.Zero||SDL_WasInit(0x2000)==0){leases.Clear();return;}
                SDL_LockJoysticks();
                try{Release(true);}finally{SDL_UnlockJoysticks();}
            }catch(Exception){leases.Clear();}
        }
        internal enum Result { Missing, Ready, Held, Incompatible, Applied, Failed }
        internal sealed class State { internal int Id,Buttons; internal bool Swapped; }
        static Result Change(IntPtr handle,string guid,int id,string before,string target){
            if(target==null)return Result.Incompatible;
            if(target==before)return Result.Applied;
            if(!Write(target))return Result.Failed;
            string after=Read(handle);
            if(!Equivalent(target,after,guid)){
                Write(before);
                return Result.Failed;
            }
            Lease lease;
            if(!leases.TryGetValue(guid,out lease))lease=new Lease{Original=before};
            lease.Id=id;lease.Installed=after;
            if(Equivalent(lease.Original,after,guid))leases.Remove(guid);
            else leases[guid]=lease;
            return Result.Applied;
        }
        internal static Dictionary<string,string> ParseGroup(string data){
            var maps=new Dictionary<string,string>();
            if(data==null||data.Length>700)return maps;
            string[] lines=data.Replace("\r\n","\n").TrimEnd('\n').Split('\n');
            if(lines.Length>16)return maps;
            var conflicts=new HashSet<string>();
            foreach(string line in lines){
                if(line.Length!=37||line[32]!=' ')return new Dictionary<string,string>();
                string guid=line.Substring(0,32),map=line.Substring(33);
                if(!ValidGuid(guid)||!Valid(map))return new Dictionary<string,string>();
                string previous;
                if(maps.TryGetValue(guid,out previous)&&previous!=map)conflicts.Add(guid);
                maps[guid]=map;
            }
            foreach(string conflict in conflicts)maps.Remove(conflict);
            return maps;
        }
        sealed class Model {
            internal int Count,Buttons,Id;
            internal bool Blocked,Labels;
            internal IntPtr Handle;
            internal string Raw;
            internal void Collect(int id,IntPtr handle,bool virtualPad){
                Count++;
                if(virtualPad){Blocked=true;return;}
                if(handle==IntPtr.Zero)return;
                string raw=Read(handle);
                bool labels=UsesLabels(handle,id);
                if(Handle!=IntPtr.Zero&&(raw!=Raw||labels!=Labels)){Blocked=true;return;}
                Handle=handle;Id=id;Labels=labels;Raw=raw;
                Buttons|=Held(handle);
            }
        }
        static Result ApplyModel(string guid,Model model,string layout){
            Lease lease;
            leases.TryGetValue(guid,out lease);
            if(lease!=null&&model.Handle!=IntPtr.Zero){
                lease.Id=model.Id;
                if(!Equivalent(lease.Installed,model.Raw,guid)){
                    leases.Remove(guid);
                    return Result.Incompatible;
                }
            }
            if(model.Buttons!=0)return Result.Held;
            if(layout==null||model.Blocked||model.Handle==IntPtr.Zero){
                var result=ReleaseModel(guid,false);
                if(result!=Result.Ready)return result;
                return model.Blocked?Result.Incompatible:Result.Missing;
            }
            string basis=lease==null?model.Raw:lease.Original;
            string target=Rebind(basis,guid,FromBridge(layout,model.Labels));
            if(Equivalent(model.Raw,target,guid))return Result.Applied;
            return Change(model.Handle,guid,model.Id,model.Raw,target);
        }
        internal static Result Group(string data){
            var maps=ParseGroup(data);
            try{
                if(GetModuleHandle(Dll)==IntPtr.Zero||SDL_WasInit(0x2000)==0)return Result.Missing;
                SDL_LockJoysticks();
                try{
                    var models=new Dictionary<string,Model>();
                    foreach(string guid in leases.Keys)models[guid]=new Model();
                    foreach(string guid in maps.Keys)models[guid]=new Model();
                    int count=SDL_NumJoysticks();
                    for(int i=0;i<count;i++){
                        string guid=DeviceGuid(i);
                        Model model;
                        if(!models.TryGetValue(guid,out model))continue;
                        int id=SDL_JoystickGetDeviceInstanceID(i);
                        model.Collect(id,id<0?IntPtr.Zero:SDL_GameControllerFromInstanceID(id),IsVirtual(i));
                    }
                    bool applied=false,held=false,incompatible=false,failed=false;
                    foreach(var pair in models){
                        string layout;
                        maps.TryGetValue(pair.Key,out layout);
                        var result=ApplyModel(pair.Key,pair.Value,layout);
                        if(result==Result.Applied)applied=true;
                        if(result==Result.Held)held=true;
                        if(result==Result.Incompatible)incompatible=true;
                        if(result==Result.Failed)failed=true;
                    }
                    return failed?Result.Failed:held?Result.Held:incompatible?Result.Incompatible:applied?Result.Applied:Result.Missing;
                }finally{SDL_UnlockJoysticks();}
            }catch(Exception){return Result.Failed;}
        }
        // SDL can append a CRC or move platform metadata on round-trip.
        // Verify every binding and require valid metadata both times.
        internal static bool Equivalent(string left,string right,string guid){
            if(left==right)return left!=null;
            if(Rebind(left,guid,Face)==null||Rebind(right,guid,Face)==null)return false;
            Predicate<string> binding=t=>t!=""&&!t.StartsWith("platform:",StringComparison.Ordinal)&&!t.StartsWith("crc:",StringComparison.Ordinal);
            return String.Join(",",Array.FindAll(left.Split(','),binding))==String.Join(",",Array.FindAll(right.Split(','),binding));
        }
        // Acquire only existing Playnite handles under SDL's joystick lock.
        // Older installations without look62.txt keep the strict Manba rules.
        internal static Result Inspect(string apply,string previous,out State pad,string requested=null){
            pad=null;
            try{
                if(GetModuleHandle(Dll)==IntPtr.Zero||SDL_WasInit(0x2000)==0)return Result.Missing;
                SDL_LockJoysticks();
                try{
                    string guid=requested??SwitchGuid;
                    bool legacy=requested==null;
                    int matches=0,id=0,index=-1;
                    IntPtr handle=IntPtr.Zero;
                    int count=SDL_NumJoysticks();
                    if(!ValidGuid(guid))count=0;
                    for(int i=0;i<count;i++){
                        if(legacy&&(SDL_JoystickGetDeviceVendor(i)!=0x057e||SDL_JoystickGetDeviceProduct(i)!=0x2009))continue;
                        if(DeviceGuid(i)!=guid)continue;
                        matches++;index=i;
                        id=SDL_JoystickGetDeviceInstanceID(i);
                        if(id>=0)handle=SDL_GameControllerFromInstanceID(id);
                    }
                    Lease lease;
                    if(leases.Count!=0&&(matches!=1||leases.Count!=1||!leases.TryGetValue(guid,out lease)||lease.Id!=id||handle==IntPtr.Zero)){
                        var released=Release(matches>1);
                        if(released!=Result.Ready)return released;
                    }
                    if(matches>1)return Result.Incompatible;
                    if(handle==IntPtr.Zero)return Result.Missing;
                    if(IsVirtual(index))return Result.Incompatible;
                    string raw=Read(handle);
                    if(leases.TryGetValue(guid,out lease)&&lease.Installed!=raw){leases.Remove(guid);return Result.Incompatible;}
                    bool labels=UsesLabels(handle,id);
                    if(legacy){
                        if(SetLayout(raw,Face)==null)return Result.Incompatible;
                        if(raw!=SetLayout(raw,Face)&&raw!=SetLayout(raw,ToPhysical(previous,labels)))return Result.Incompatible;
                    }else if(Rebind(raw,guid,Face)==null)return Result.Incompatible;
                    pad=new State{Id=id,Swapped=raw==SetLayout(raw,"BAYX"),Buttons=Held(handle)};
                    if(apply==null)return Result.Ready;
                    string physical=legacy?ToPhysical(apply,labels):FromBridge(apply,labels);
                    var target=legacy?SetLayout(raw,physical):Rebind(lease==null?raw:lease.Original,guid,physical);
                    if(Equivalent(raw,target,guid))return Result.Applied;
                    if(pad.Buttons!=0)return Result.Held;
                    return Change(handle,guid,id,raw,target);
                }finally{SDL_UnlockJoysticks();}
            }catch(Exception){return Result.Failed;}
        }
        // The first release discards the activation press. Never infer a
        // mapping from a partial sequence, simultaneous presses or duplicates.
        internal sealed class Trial {
            int releases;
            internal string Observed="";
            internal bool Invalid;
            internal bool Sample(int mask){
                if(Invalid||Observed.Length==4)return false;
                if(mask==0){releases++;return false;}
                if(releases<2){releases=0;return false;}
                releases=0;
                int i=Array.IndexOf(new[]{1,2,4,8},mask);
                if(i<0||Observed.IndexOf(Face[i])>=0){Invalid=true;return false;}
                Observed+=Face[i];return true;
            }
            internal bool? Desired(bool before){
                if(Invalid)return null;
                if(Observed=="ABXY")return before;
                if(Observed=="BAYX")return !before;
                return null;
            }
        }
    }

    string ManbaFile {get{return Path.Combine(GetPluginUserDataPath(),"manba-swap.txt");}}
    bool manbaSwap,manbaPending;
    DispatcherTimer manbaRetry;
    string manbaExternal,manbaFilePath,manbaLast=ManbaMapping.Face;
    string manbaStatus="",manbaGuid,manbaGroup;
    string ReadManbaGroup(){
        try{
            var file=new FileInfo(Path.Combine(Path.GetDirectoryName(manbaFilePath),"mando64.grupo"));
            if(!file.Exists)return null;
            if(!LocalArtFolder(file.DirectoryName)||file.Length>700||(file.Attributes&FileAttributes.ReparsePoint)!=0)return "";
            return File.ReadAllText(file.FullName);
        }catch(IOException){return manbaGroup;}
        catch(Exception){return "";}
    }
    string ManbaTarget {get{return manbaExternal??(manbaSwap?"BAYX":ManbaMapping.Face);}}
    string ReadManbaGuid(){
        try{
            var file=new FileInfo(Path.Combine(Path.GetDirectoryName(manbaFilePath),"look62.txt"));
            if(!file.Exists)return null;
            if(!LocalArtFolder(file.DirectoryName)||file.Length>256||(file.Attributes&FileAttributes.ReparsePoint)!=0)return "";
            return ManbaMapping.SelectedGuid(File.ReadAllText(file.FullName));
        }catch(IOException){return manbaGuid;}
        catch(Exception){return "";}
    }
    string ReadManbaPreset(){
        try{
            if(!File.Exists(manbaFilePath))return null;
            var info=new FileInfo(manbaFilePath);
            if(!LocalArtFolder(info.DirectoryName)||info.Length>16||(info.Attributes&FileAttributes.ReparsePoint)!=0)return null;
            string value=File.ReadAllText(info.FullName).Trim();
            return ManbaMapping.Valid(value)?value:null;
        }catch(IOException){return manbaExternal;}
        catch(Exception){return null;}
    }
    void StartManba(){
        if(!running||api==null||api.ApplicationInfo.Mode!=ApplicationMode.Fullscreen)return;
        StopManba();
        manbaFilePath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LumaPC","mando61.activo");
        manbaSwap=false;
        try{
            var file=new FileInfo(ManbaFile);
            if(LocalArtFolder(file.DirectoryName)&&file.Exists&&file.Length<=16&&(file.Attributes&FileAttributes.ReparsePoint)==0){
                string value=File.ReadAllText(file.FullName).Trim();
                manbaSwap=value=="on"||value=="1";
            }
        }catch(Exception){ /* No opt-in means keep Playnite's own layout. */ }
        manbaExternal=ReadManbaPreset();
        manbaGuid=manbaExternal==null?null:ReadManbaGuid();
        manbaGroup=manbaExternal==null?null:ReadManbaGroup();
        manbaPending=manbaSwap||manbaExternal!=null;
        manbaRetry=new DispatcherTimer(DispatcherPriority.Background,dispatcher){Interval=TimeSpan.FromMilliseconds(500)};
        manbaRetry.Tick+=ApplyManba;manbaRetry.Start();
        if(manbaPending)UpdateManba(true);
    }
    void StopManba(){
        ManbaMapping.Stop();
        if(manbaRetry==null)return;
        manbaRetry.Stop();
        manbaRetry.Tick-=ApplyManba;
        manbaRetry=null;
    }
    bool SetManba(bool enabled){
        try{
            if(api==null||api.ApplicationInfo.Mode!=ApplicationMode.Fullscreen||!running||ReadManbaPreset()!=null)return false;
            var file=new FileInfo(ManbaFile);
            if(!LocalArtFolder(file.DirectoryName)||
                (file.Exists&&(file.Length>16||(file.Attributes&FileAttributes.ReparsePoint)!=0)))return false;
            File.WriteAllText(file.FullName,enabled?"on":"off",Encoding.ASCII);
            manbaSwap=enabled;
            manbaPending=true;
            manbaStatus="Suelta los botones para aplicar el cambio.";
            return true;
        }catch(Exception){return false;}
    }
    void ApplyManba(object sender,EventArgs args){
        if(sender!=manbaRetry)return;
        if(!running){StopManba();return;}
        string value=ReadManbaPreset();
        string guid=value==null?null:ReadManbaGuid();
        string group=value==null?null:ReadManbaGroup();
        bool changed=manbaExternal!=value||guid!=manbaGuid||group!=manbaGroup;
        if(changed){
            manbaExternal=value;
            manbaGuid=guid;manbaGroup=group;
            manbaPending=true;
            if(center!=null)center.InterruptManba();
        }
        // Watch hotplug and restore any model that leaves the managed group.
        if(manbaPending||manbaExternal!=null||manbaSwap)UpdateManba(changed);
    }
    void UpdateManba(bool changed){
        string status=manbaStatus;
        ManbaMapping.State pad;
        var result=manbaGroup!=null?ManbaMapping.Group(manbaGroup):
            ManbaMapping.Inspect(ManbaTarget,manbaLast,out pad,manbaGuid);
        manbaPending=result==ManbaMapping.Result.Missing||result==ManbaMapping.Result.Held;
        if(result==ManbaMapping.Result.Applied)manbaLast=ManbaTarget;
        manbaStatus=result==ManbaMapping.Result.Applied?"":
            result==ManbaMapping.Result.Missing?(manbaGroup!=null?"Esperando mandos compatibles en Playnite.":manbaGuid==null?"Esperando al Manba en modo Switch.":
                manbaGuid==""?"Elige un mando en Luma.":"Esperando al mando seleccionado en Playnite."):
            result==ManbaMapping.Result.Held?"Suelta los botones para aplicar el cambio.":
            result==ManbaMapping.Result.Incompatible?(manbaGroup!=null?"Un modelo tiene asignaciones incompatibles. Revisa su calibración.":"Se requiere un solo mando de ese modelo y cuatro botones frontales independientes."):
            "No se pudo aplicar el cambio. Revisa el mando.";
        if(center!=null&&(changed||status!=manbaStatus))center.RefreshManba(manbaStatus!=""?manbaStatus:
            manbaExternal!=null?"Perfil de Luma aplicado.":manbaSwap?"A / B y X / Y intercambiados en Playnite.":"Distribución original restaurada.");
    }

    internal sealed partial class GameCenter {
        DispatcherTimer manbaTimer;
        ManbaMapping.Trial manbaTest;
        ManbaMapping.State manbaInitial;
        DateTime manbaDeadline,manbaIgnoreUntil;
        void ManbaRow(){
            if(owner.manbaExternal!=null){
                SocialItem("manba-check","\uE7FC","Administrado por Luma · Mando",
                    owner.manbaStatus!=""?owner.manbaStatus:"La distribución de los cuatro botones se actualiza en vivo.",
                    owner.manbaExternal,()=>Hint62="Cambia el perfil desde Luma → Mando.",Mint);
                return;
            }
            SocialItem("manba-check","\uE7FC","Calibrar el Manba","Pulsa A, B, X e Y en orden para comprobar la distribución.","Comprobar",BeginManbaCapture,Mint);
            SocialItem("manba-swap","\uE8AB","Intercambiar A / B y X / Y",
                owner.manbaStatus!=""?owner.manbaStatus:"Solo en Playnite para el Manba en modo Switch.",
                owner.manbaSwap?"Activado":"Desactivado",delegate{
                    if(owner.SetManba(!owner.manbaSwap)){
                        manbaIgnoreUntil=DateTime.UtcNow.AddMilliseconds(420);
                        RefreshManba("Suelta los botones para aplicar el cambio.");
                    }else Hint62="No se pudo guardar la distribución del mando.";
                },owner.manbaSwap?Mint:Soft);
        }
        internal void RefreshManba(string message){
            if(closed||tab!=7||manbaTest!=null)return;
            string selected=cursor>=0&&cursor<socialKeys.Count?socialKeys[cursor]:"manba-check";
            FriendsPage();Select(Math.Max(0,socialKeys.IndexOf(selected)));
            Hint62=message;
        }
        bool ManbaKeysBlocked(){return manbaTest!=null||DateTime.UtcNow<manbaIgnoreUntil;}
        bool ManbaCapture(string input){
            if(!ManbaKeysBlocked())return false;
            if(manbaTest!=null&&input=="Back")FinishManbaCapture("Calibración cancelada.");
            return true;
        }
        void BeginManbaCapture(){
            if(closed||tab!=7||manbaTest!=null)return;
            if(owner.manbaExternal!=null||owner.manbaPending){
                Hint62="Suelta los botones y espera un instante.";return;
            }
            if(ManbaMapping.Inspect(null,owner.manbaLast,out manbaInitial)!=ManbaMapping.Result.Ready){
                Hint62="Conecta un solo Manba en modo Switch a Playnite.";return;
            }
            timer.Stop();
            manbaTest=new ManbaMapping.Trial();
            manbaDeadline=DateTime.UtcNow.AddSeconds(30);
            ClearList("Calibrar el Manba","Back    Cancelar");
            string[] places={"Abajo","Derecha","Izquierda","Arriba"};
            for(int i=0;i<4;i++)
                Item("\uE7FC","Botón "+ManbaMapping.Face[i],places[i],"",delegate{},Mint);
            Item("\uE711","Cancelar","Conservar la distribución actual.","Back",()=>FinishManbaCapture("Calibración cancelada."),Soft);
            manbaTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(35)};
            manbaTimer.Tick+=SampleManba;
            manbaTimer.Start();PromptManba();
        }
        void PromptManba(){
            int i=manbaTest.Observed.Length;
            Select(i);
            Info("MANBA    ·    "+(i+1)+" / 4","Pulsa "+ManbaMapping.Face[i],
                "Pulsa un solo botón y suéltalo. Espera a que cambie la letra antes de continuar.");
            Hint62="Back    Cancelar      ·      Solo se leen los cuatro botones.";
        }
        void EndManbaCapture(){
            if(manbaTimer!=null){manbaTimer.Stop();manbaTimer.Tick-=SampleManba;manbaTimer=null;}
            manbaTest=null;
        }
        internal void InterruptManba(){
            if(manbaTest!=null)FinishManbaCapture("El perfil de Luma ha cambiado.");
        }
        void FinishManbaCapture(string message){
            EndManbaCapture();
            manbaIgnoreUntil=DateTime.UtcNow.AddMilliseconds(500);
            if(closed||tab!=7)return;
            FriendsPage();Select(Math.Max(0,socialKeys.IndexOf("manba-check")));
            Hint62=message;
        }
        void SampleManba(object sender,EventArgs args){
            if(closed||tab!=7||manbaTest==null){EndManbaCapture();return;}
            ManbaMapping.State state;
            if(DateTime.UtcNow>=manbaDeadline||!layer.IsKeyboardFocusWithin||
                ManbaMapping.Inspect(null,owner.manbaLast,out state)!=ManbaMapping.Result.Ready||
                manbaInitial.Id!=state.Id||manbaInitial.Swapped!=state.Swapped){
                FinishManbaCapture("Prueba interrumpida. No se guardaron cambios.");return;
            }
            bool advance=manbaTest.Sample(state.Buttons);
            if(manbaTest.Invalid){FinishManbaCapture("Secuencia no reconocida. Repite la prueba.");return;}
            if(!advance)return;
            if(manbaTest.Observed.Length<4){PromptManba();return;}
            var desired=manbaTest.Desired(state.Swapped);
            if(!desired.HasValue){FinishManbaCapture("Secuencia no reconocida. Repite la prueba.");return;}
            if(desired.Value==owner.manbaSwap&&desired.Value==state.Swapped){
                FinishManbaCapture("Los cuatro botones ya coinciden.");return;
            }
            FinishManbaCapture(owner.SetManba(desired.Value)?"Suelta el botón para terminar.":"No se pudo guardar la calibración.");
        }
    }
}
