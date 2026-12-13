using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Threading;
using Playnite.SDK;

public sealed partial class LumaCollections {
    // Playnite 10.67 uses SDL2 (sdl2-compat). Never initialize SDL, open or
    // close a device, drain its events, write a mapping file or set SDL hints.
    internal static class ManbaMapping {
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
        static extern int SDL_GameControllerAddMapping(string mapping);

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
        static bool UsesLabels(IntPtr handle,int id){
            try{
                return GetModuleHandle("SDL3.dll")!=IntPtr.Zero&&SDL_GetGamepadFromID(id)==handle&&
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
        static string Read(IntPtr pad){
            IntPtr p=SDL_GameControllerMapping(pad);
            if(p==IntPtr.Zero)return null;
            try{return Marshal.PtrToStringAnsi(p);}finally{SDL_free(p);}
        }
        internal enum Result { Missing, Ready, Held, Incompatible, Applied, Failed }
        internal sealed class State { internal int Id,Buttons; internal bool Swapped; }
        // Acquire only handles already owned by this Playnite instance. Borrow
        // them under SDL's joystick lock; no pointer survives this call.
        internal static Result Inspect(string apply,string previous,out State pad){
            pad=null;
            try{
                if(GetModuleHandle(Dll)==IntPtr.Zero||SDL_WasInit(0x2000)==0)return Result.Missing;
                SDL_LockJoysticks();
                try{
                    string before=null;
                    IntPtr handle=IntPtr.Zero;
                    int count=SDL_NumJoysticks();
                    for(int i=0;i<count;i++){
                        if(SDL_JoystickGetDeviceVendor(i)!=0x057e||SDL_JoystickGetDeviceProduct(i)!=0x2009)continue;
                        int id=SDL_JoystickGetDeviceInstanceID(i);
                        if(id<0)continue;
                        var h=SDL_GameControllerFromInstanceID(id);
                        if(h==IntPtr.Zero)continue;
                        var raw=Read(h);
                        if(raw==null||!raw.StartsWith(SwitchGuid+",",StringComparison.Ordinal))continue;
                        bool labels=UsesLabels(h,id);
                        if(pad!=null||SetLayout(raw,Face)==null)return Result.Incompatible;
                        if(raw!=SetLayout(raw,Face)&&raw!=SetLayout(raw,ToPhysical(previous,labels)))return Result.Incompatible;
                        apply=ToPhysical(apply,labels);
                        handle=h;before=raw;pad=new State{Id=id,Swapped=raw==SetLayout(raw,"BAYX")};
                    }
                    if(pad==null)return Result.Missing;
                    for(int i=0;i<4;i++)if(SDL_GameControllerGetButton(handle,i)!=0)pad.Buttons|=1<<i;
                    if(apply==null)return Result.Ready;
                    if(pad.Buttons!=0)return Result.Held;
                    var target=SetLayout(before,apply);
                    if(before==target)return Result.Applied;
                    if(target==null||SDL_GameControllerAddMapping(target)<0)return Result.Failed;
                    var after=Read(handle);
                    if(after!=null&&after==SetLayout(after,apply))return Result.Applied;
                    SDL_GameControllerAddMapping(before);
                    return Result.Failed;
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
    string manbaStatus="";
    string ManbaTarget {get{return manbaExternal??(manbaSwap?"BAYX":ManbaMapping.Face);}}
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
        manbaPending=manbaSwap||manbaExternal!=null;
        manbaRetry=new DispatcherTimer(DispatcherPriority.Background,dispatcher){Interval=TimeSpan.FromMilliseconds(500)};
        manbaRetry.Tick+=ApplyManba;manbaRetry.Start();
        if(manbaPending)UpdateManba(true);
    }
    void StopManba(){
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
        bool changed=manbaExternal!=value;
        if(changed){
            manbaExternal=value;
            manbaPending=true;
            if(center!=null)center.InterruptManba();
        }
        if(manbaPending)UpdateManba(changed);
    }
    void UpdateManba(bool changed){
        string status=manbaStatus;
        ManbaMapping.State pad;
        var result=ManbaMapping.Inspect(ManbaTarget,manbaLast,out pad);
        manbaPending=result==ManbaMapping.Result.Missing||result==ManbaMapping.Result.Held;
        if(result==ManbaMapping.Result.Applied)manbaLast=ManbaTarget;
        manbaStatus=result==ManbaMapping.Result.Applied?"":
            result==ManbaMapping.Result.Missing?"Esperando al Manba en modo Switch.":
            result==ManbaMapping.Result.Held?"Suelta los botones para aplicar el cambio.":
            result==ManbaMapping.Result.Incompatible?"Comprueba que haya un solo Manba con el perfil original.":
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
                    owner.manbaExternal,()=>hint.Text="Cambia el perfil desde Luma → Mando.",Mint);
                return;
            }
            SocialItem("manba-check","\uE7FC","Calibrar el Manba","Pulsa A, B, X e Y en orden para comprobar la distribución.","Comprobar",BeginManbaCapture,Mint);
            SocialItem("manba-swap","\uE8AB","Intercambiar A / B y X / Y",
                owner.manbaStatus!=""?owner.manbaStatus:"Solo en Playnite para el Manba en modo Switch.",
                owner.manbaSwap?"Activado":"Desactivado",delegate{
                    if(owner.SetManba(!owner.manbaSwap)){
                        manbaIgnoreUntil=DateTime.UtcNow.AddMilliseconds(420);
                        RefreshManba("Suelta los botones para aplicar el cambio.");
                    }else hint.Text="No se pudo guardar la distribución del mando.";
                },owner.manbaSwap?Mint:Soft);
        }
        internal void RefreshManba(string message){
            if(closed||tab!=7||manbaTest!=null)return;
            string selected=cursor>=0&&cursor<socialKeys.Count?socialKeys[cursor]:"manba-check";
            FriendsPage();Select(Math.Max(0,socialKeys.IndexOf(selected)));
            hint.Text=message;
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
                hint.Text="Suelta los botones y espera un instante.";return;
            }
            if(ManbaMapping.Inspect(null,owner.manbaLast,out manbaInitial)!=ManbaMapping.Result.Ready){
                hint.Text="Conecta un solo Manba en modo Switch a Playnite.";return;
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
            hint.Text="Back    Cancelar      ·      Solo se leen los cuatro botones.";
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
            hint.Text=message;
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
