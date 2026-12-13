using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using Microsoft.Win32;

public sealed partial class LumaCollections
{
    private InstallPointer installPointer;
    private bool ArmInstallPointer(Guid library)
    {
        StopInstallPointer();
        if(!running||!artActive||dispatcher==null||!dispatcher.CheckAccess())return false;
        try{
            var client=InstallPointer.Client(library);
            if(client=="")return false;
            installPointer=new InstallPointer(client,dispatcher);
            return true;
        }catch{return false;}
    }
    private void StopInstallPointer()
    {
        ++storeRequest;
        var old=installPointer;
        installPointer=null;
        if(old!=null)old.Close();
    }

    // Temporary, manually operated pointer. No button hooks, background window
    // activation, account data, controller remapping or automatic acceptance.
    internal sealed class InstallPointer
    {
        internal static string Client(Guid g){
            switch(g.ToString("D")){
                case "cb91dfc9-b977-43bf-8e70-55f46e410fab":return "Steam";
                case "00000002-dbd1-46c6-b5d0-b1ba559d10e4":return "Epic";
                case "aebe8b7c-6dc3-4a66-af31-e7375c6b5e9e":return "GOG";
                case "7e4fbb5e-2ae3-48d4-8ba0-6b30e7a4e287":return "Xbox";
                default:return "";
            }
        }
        internal static bool Caption(string client,string title){
            if(String.IsNullOrWhiteSpace(title)||title.Length>150)return false;
            string t=title.Trim().ToLowerInvariant();
            foreach(string bad in new[]{"login","log in","sign in","iniciar sesión","cuenta","account","guard",
                "auth","contraseña","password","verifica","seguridad","security","checkout","purchase","comprar","payment","pago","confirmar compra"})
                if(t.Contains(bad))return false;
            bool installer=t=="instalar"||t=="install"||t.StartsWith("instalar ")||t.StartsWith("install ")||
                t.StartsWith("instalación de ")||t.StartsWith("installation of ");
            switch(client){
                case "Steam":return installer;
                case "Epic":return installer||t=="epic games launcher"||t=="epic games";
                case "GOG":return installer||t=="gog galaxy"||t=="gog galaxy 2.0";
                case "Xbox":return installer||t=="xbox"||t=="xbox app";
                default:return false;
            }
        }

        static string Root(string key,string name){
            try{
                string path=Registry.GetValue(key,name,"") as string;
                if(!String.IsNullOrEmpty(path)&&path.Length>3&&path[1]==':')return Path.GetFullPath(path);
            }catch{}
            return null;
        }
        static bool IsPath(string path,string dir,string file){
            return !String.IsNullOrEmpty(dir)&&String.Equals(path,Path.Combine(dir,file),StringComparison.OrdinalIgnoreCase);
        }
        internal static bool ClientPath(string client,string path){
            if(String.IsNullOrEmpty(path)||path.Length<4||path[1]!=':'||path.Contains(".."))return false;
            string pf=Environment.GetEnvironmentVariable("ProgramW6432")??Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string x86=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            if(client=="Steam"){
                string steam=Root(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath");
                foreach(string folder in new[]{steam,Path.Combine(x86,"Steam")})
                    if(IsPath(path,folder,@"bin\cef\cef.win64\steamwebhelper.exe")||
                       IsPath(path,folder,@"bin\cef\cef.win7x64\steamwebhelper.exe")||IsPath(path,folder,"steam.exe"))return true;
            }
            if(client=="GOG"){
                string gog=Root(@"HKEY_LOCAL_MACHINE\SOFTWARE\GOG.com\GalaxyClient\paths","client");
                return IsPath(path,gog,"GalaxyClient.exe")||IsPath(path,pf,@"GOG Galaxy\GalaxyClient.exe")||
                    IsPath(path,x86,@"GOG Galaxy\GalaxyClient.exe");
            }
            if(client=="Epic"){
                if(IsPath(path,Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Epic Games\Launcher\EpicGamesLauncher.exe"))return true;
                foreach(var dir in new[]{pf,x86})foreach(var arch in new[]{"Win64","Win32"})
                    if(IsPath(path,dir,@"Epic Games\Launcher\Portal\Binaries\"+arch+@"\EpicGamesLauncher.exe"))return true;
            }
            if(client=="Xbox"){
                if(!path.StartsWith(Path.Combine(pf,@"WindowsApps\Microsoft.GamingApp_"),StringComparison.OrdinalIgnoreCase)||
                    path.IndexOf(@"__8wekyb3d8bbwe\",StringComparison.OrdinalIgnoreCase)<0)return false;
                string file=Path.GetFileName(path).ToLowerInvariant();
                return file=="xboxpcapp.exe"||file=="xboxpcappft.exe"||file=="xboxpcappce.exe"||file=="xboxapp.exe";
            }
            return false;
        }

        [StructLayout(LayoutKind.Sequential)]struct Point {public int x,y;}
        [StructLayout(LayoutKind.Sequential)]struct Bounds {public int left,top,right,bottom;}
        [StructLayout(LayoutKind.Sequential)]struct XState { public uint packet; public ushort keys; public byte lt,rt; public short lx,ly,rx,ry;}
        // INPUT is 28 bytes in the x86 Playnite process. Never send individual
        // down events: one explicit trigger edge yields one down/up pair.
        [StructLayout(LayoutKind.Explicit,Size=28)]struct Input{
            [FieldOffset(0)]public uint type;
            [FieldOffset(4)]public ushort vk;
            [FieldOffset(8)]public uint keyFlags;
            [FieldOffset(12)]public int wheel;
            [FieldOffset(16)]public uint mouseFlags;
        }
        [DllImport("user32.dll")]static extern bool GetCursorPos(out Point point);
        [DllImport("user32.dll")]static extern bool SetCursorPos(int x,int y);
        [DllImport("user32.dll")]static extern IntPtr WindowFromPoint(Point p);
        [DllImport("user32.dll")]static extern IntPtr GetAncestor(IntPtr window,uint flags);
        [DllImport("user32.dll")]static extern bool GetClientRect(IntPtr window,out Bounds bounds);
        [DllImport("user32.dll")]static extern bool ClientToScreen(IntPtr window,ref Point point);
        [DllImport("user32.dll")]static extern uint SendInput(uint n,Input[] inputs,int size);
        [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr window,out uint pid);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr w,StringBuilder text,int capacity);
        [DllImport("user32.dll")]static extern bool IsWindowEnabled(IntPtr window);
        [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr window);
        [DllImport("kernel32.dll")]static extern IntPtr OpenProcess(uint mask,bool inherit,uint pid);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern bool QueryFullProcessImageName(IntPtr process,uint flags,StringBuilder result,ref int size);
        [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr handle);
        [DllImport("xinput1_4.dll")]static extern int XInputGetState(int player,out XState data);
        // SDL2-compat in Playnite 10.67 opens pads in SDL3. Borrow that handle,
        // leaving event queues, controller ownership and SDL settings untouched.
        [DllImport("SDL3.dll",CallingConvention=CallingConvention.Cdecl)]static extern IntPtr SDL_GetGamepads(out int count);
        [DllImport("SDL3.dll",CallingConvention=CallingConvention.Cdecl)]static extern IntPtr SDL_GetGamepadFromID(uint id);
        [DllImport("SDL3.dll",CallingConvention=CallingConvention.Cdecl)]static extern void SDL_free(IntPtr memory);
        [DllImport("SDL3.dll",CallingConvention=CallingConvention.Cdecl)]static extern byte SDL_GetGamepadButton(IntPtr pad,int index);
        [DllImport("SDL3.dll",CallingConvention=CallingConvention.Cdecl)]static extern short SDL_GetGamepadAxis(IntPtr pad,int index);

        internal struct PadSample{
            internal bool chord,lt,rt;
            internal int x,y,scroll;
        }
        internal enum Intent{None,Enabled,Disabled,Click,Back,ScrollUp,ScrollDown,Move}
        internal sealed class Controls{
            internal bool Active;
            bool held,neutral,wasLT,wasRT;
            long since=-1,scrollAfter;
            internal Intent Step(PadSample p,long now){
                if(p.chord){
                    neutral=false;
                    if(since<0)since=now;
                    if(!held&&now-since>=700){
                        held=true;Active=!Active;
                        return Active?Intent.Enabled:Intent.Disabled;
                    }
                    return Intent.None;
                }
                held=false;since=-1;
                if(!Active)return Intent.None;
                if(!neutral){neutral=!p.lt&&!p.rt&&Math.Abs(p.x)<8500&&Math.Abs(p.y)<8500&&Math.Abs(p.scroll)<12000;return Intent.None;}
                bool back=p.lt&&!wasLT,click=p.rt&&!wasRT;
                wasLT=p.lt;wasRT=p.rt;
                if(back||click){
                    if(p.rt&&p.lt)return Intent.None;
                    return back?Intent.Back:Intent.Click;
                }
                if(Math.Abs(p.scroll)>14500&&now>=scrollAfter){
                    scrollAfter=now+(Math.Abs(p.scroll)>26000?80:160);
                    return p.scroll<0?Intent.ScrollUp:Intent.ScrollDown;
                }
                return Math.Abs(p.x)>8500||Math.Abs(p.y)>8500?Intent.Move:Intent.None;
            }
        }
        internal static int Speed(int axis){
            if(Math.Abs(axis)<=8500)return 0;
            double ratio=(Math.Abs(axis)-8500)/24268d;
            return Math.Sign(axis)*(1+(int)(ratio*ratio*24));
        }
        static bool ReadX(int n,out PadSample result){
            result=new PadSample();
            try{
                XState state;
                if(XInputGetState(n,out state)!=0)return false;
                result=new PadSample{chord=(state.keys&0xC0)==0xC0,lt=state.lt>=150,rt=state.rt>=150,
                    x=state.lx,y=-(int)state.ly,scroll=-(int)state.ry};return true;
            }catch{return false;}
        }
        static bool ReadSDL(uint id,out PadSample result){
            result=new PadSample();
            var pad=SDL_GetGamepadFromID(id);
            if(pad==IntPtr.Zero)return false;
            result=new PadSample{chord=SDL_GetGamepadButton(pad,7)!=0&&SDL_GetGamepadButton(pad,8)!=0,
                lt=SDL_GetGamepadAxis(pad,4)>19000,rt=SDL_GetGamepadAxis(pad,5)>19000,
                x=SDL_GetGamepadAxis(pad,0),y=SDL_GetGamepadAxis(pad,1),scroll=SDL_GetGamepadAxis(pad,3)};
            return true;
        }
        long padID;
        bool noSDL;
        bool Read(out PadSample result){
            result=new PadSample();
            if(padID<0)return ReadX((int)-padID-1,out result);
            if(!noSDL)try{
                if(padID>0)return ReadSDL((uint)padID,out result);
                int count;
                IntPtr ids=SDL_GetGamepads(out count);
                if(ids!=IntPtr.Zero)try{
                    for(int i=0;i<Math.Min(count,16);i++){
                        uint id=unchecked((uint)Marshal.ReadInt32(ids,i*4));
                        if(id!=0&&ReadSDL(id,out result)&&result.chord){padID=id;return true;}
                    }
                }finally{SDL_free(ids);}
            }catch{noSDL=true;if(padID>0)return false;}
            for(int i=0;i<4;i++)if(ReadX(i,out result)&&result.chord){padID=-1-i;return true;}
            return false;
        }

        readonly string client;
        readonly DispatcherTimer timer;
        readonly Stopwatch elapsed=Stopwatch.StartNew();
        readonly Controls controls=new Controls();
        IntPtr window;
        uint pid;
        string caption;
        long last;
        bool moved;
        internal InstallPointer(string client,Dispatcher ui){
            this.client=client;
            if(IntPtr.Size!=4)throw new PlatformNotSupportedException();
            timer=new DispatcherTimer(DispatcherPriority.Background,ui){Interval=TimeSpan.FromMilliseconds(90)};
            timer.Tick+=Tick;timer.Start();
        }
        internal void Close(){timer.Stop();timer.Tick-=Tick;}
        internal static bool SteamFront(){
            var w=GetForegroundWindow();uint active;Bounds bounds;
            return w!=IntPtr.Zero&&IsWindowVisible(w)&&IsWindowEnabled(w)&&GetWindowThreadProcessId(w,out active)!=0&&
                GetClientRect(w,out bounds)&&bounds.right>=640&&bounds.bottom>=360&&IsClient(active,"Steam");
        }
        bool IsClient(uint active){return IsClient(active,client);}
        internal static bool IsClient(uint active,string client){
            var process=OpenProcess(0x1000,false,active);
            if(process==IntPtr.Zero)return false;
            try{
                int size=1024;
                var path=new StringBuilder(size);
                return QueryFullProcessImageName(process,0,path,ref size)&&ClientPath(client,path.ToString());
            }finally{CloseHandle(process);}
        }
        bool Target(){
            IntPtr current=GetForegroundWindow();
            if(current==IntPtr.Zero||!IsWindowVisible(current)||!IsWindowEnabled(current))return false;
            uint active;
            if(GetWindowThreadProcessId(current,out active)==0||active==0)return false;
            if(window!=IntPtr.Zero){
                if(current!=window||pid!=active)return false;
            }else if(!IsClient(active))return false;
            var name=new StringBuilder(160);
            if(GetWindowText(current,name,name.Capacity)<=0)return false;
            string title=name.ToString();
            if(window!=IntPtr.Zero)return current==window&&pid==active&&title==caption;
            if(!Caption(client,title))return false;
            window=current;pid=active;caption=title;
            return true;
        }
        bool Within(out Point origin,out Bounds b){
            origin=new Point();b=new Bounds();
            return Target()&&GetClientRect(window,out b)&&b.right>16&&b.bottom>16&&ClientToScreen(window,ref origin);
        }
        void Tick(object sender,EventArgs args){
            try{
                long now=elapsed.ElapsedMilliseconds;
                if(now>=300000||now-last>=90000){Close();return;}
                if(!Target()){
                    if(padID!=0)Close();
                    else window=IntPtr.Zero;
                    return;
                }
                PadSample pad;
                if(!Read(out pad)){
                    if(padID!=0)Close();
                    return;
                }
                Intent intent=controls.Step(pad,now);
                if(intent==Intent.None)return;
                last=now;
                if(intent==Intent.Disabled){Close();return;}
                if(intent==Intent.Enabled){timer.Interval=TimeSpan.FromMilliseconds(16);return;}
                Point pos,origin;Bounds b;
                if(!Within(out origin,out b)||!GetCursorPos(out pos)){Close();return;}
                if(intent==Intent.Move){
                    int x=Math.Max(origin.x,Math.Min(origin.x+b.right-1,pos.x+Speed(pad.x)));
                    int y=Math.Max(origin.y,Math.Min(origin.y+b.bottom-1,pos.y+Speed(pad.y)));
                    if(Target())moved=SetCursorPos(x,y);
                    return;
                }
                Input[] input;
                if(intent==Intent.Back){
                    input=new[]{new Input{type=1,vk=27},new Input{type=1,vk=27,keyFlags=2}};
                }else{
                    if(!moved||pos.x<origin.x||pos.y<origin.y||pos.x>=origin.x+b.right||pos.y>=origin.y+b.bottom||
                        GetAncestor(WindowFromPoint(pos),2)!=window)return;
                    input=intent==Intent.Click?new[]{new Input{mouseFlags=2},new Input{mouseFlags=4}}:
                        new[]{new Input{mouseFlags=0x0800,wheel=intent==Intent.ScrollUp?120:-120}};
                }
                if(!Target()||!IsClient(pid)||GetForegroundWindow()!=window||SendInput((uint)input.Length,input,28)!=input.Length){Close();return;}
                if(intent==Intent.Back)Close();
            }catch{Close();}
        }
    }
}
