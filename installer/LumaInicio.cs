using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32;

// Per-user, x64. No resident service, package registration, OEM overrides or credential changes.
internal static class LumaInicio
{
    const string XboxHome = "Microsoft.GamingApp_8wekyb3d8bbwe!Microsoft.Xbox.App";
    const string LumaHome = "Luma.Inicio_y2wv709yx9gvp!Inicio";
    const string Gaming = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\GamingConfiguration";
    const string Api = "api-ms-win-gaming-experience-l1-1-0";
    static readonly string Local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    static readonly string State = Path.Combine(Local, @"LumaConsole\Inicio");
    static readonly string Deck = Path.Combine(Local, @"Playnite\Playnite.FullscreenApp.exe");
    static readonly string App = System.Reflection.Assembly.GetExecutingAssembly().Location;
    static readonly int Session = Process.GetCurrentProcess().SessionId;

    [DllImport("api-ms-win-core-apiquery-l2-1-0.dll",ExactSpelling=true,CharSet=CharSet.Ansi)]
    static extern bool IsApiSetImplemented(string name);
    [DllImport(Api+".dll",ExactSpelling=true)] static extern bool IsGamingFullScreenExperienceSupported();
    [DllImport(Api+".dll",ExactSpelling=true)] static extern bool IsGamingFullScreenExperienceActive();
    [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr window,int mode);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out int process);
    [DllImport("user32.dll")] static extern uint SendInput(uint count,Input[] data,int size);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern int GetPackageFamilyName(IntPtr process,ref uint length,StringBuilder name);
    [StructLayout(LayoutKind.Explicit,Size=40)]
    struct Input {
        [FieldOffset(0)] public uint type;
        [FieldOffset(8)] public ushort key;
        [FieldOffset(12)] public uint flags;
        public Input(ushort code,bool up):this(){type=1;key=code;flags=up?2u:0u;}
    }
    static bool Same(string a,string b){return String.Equals(a,b,StringComparison.OrdinalIgnoreCase);}
    static string Home(){return Registry.GetValue(Gaming,"GamingHomeApp","") as string;}
    static bool? Xbox(){
        try{
            if(IsApiSetImplemented(Api) && IsGamingFullScreenExperienceSupported())
                return IsGamingFullScreenExperienceActive();
        }catch(EntryPointNotFoundException){}catch(DllNotFoundException){}
        return null;
    }
    internal static bool CanEnter(string home,bool? active,bool playing,bool ready,bool modifier){
        return (Same(home,LumaHome)||Same(home,XboxHome)) && active==false && !playing && ready && !modifier;
    }
    static bool Playing(){
        try{
            if(Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","RunningAppID",0))!=0)return true;
            if(Process.GetProcessesByName("Playnite.DesktopApp").Any(p=>p.SessionId==Session))return true;
            using(var map=System.IO.MemoryMappedFiles.MemoryMappedFile.OpenExisting(@"Local\Luma.Games115",System.IO.MemoryMappedFiles.MemoryMappedFileRights.Read))
            using(var view=map.CreateViewAccessor(0,8,System.IO.MemoryMappedFiles.MemoryMappedFileAccess.Read))
                return view.ReadInt32(4)>0;
        }catch(FileNotFoundException){return false;}catch{return true;}
    }
    static void Log(string message){
        try{
            Directory.CreateDirectory(State);
            File.WriteAllText(Path.Combine(State,"Inicio-Deck.txt"),DateTime.Now.ToString("s")+"  "+message+Environment.NewLine);
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }

    // Only manage a link in the current user's Startup folder. Preserve other launchers.
    static bool IsDeck(string target){
        var name=Path.GetFileName(target);
        return Same(name,"Playnite.FullscreenApp.exe")||Same(name,"Playnite.DesktopApp.exe")||Same(name,"LumaInicio.exe");
    }
    static bool ExistingRun(){
        foreach(var hive in new[]{Registry.CurrentUser,Registry.LocalMachine}){
            using(var run=hive.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")){
                if(run!=null)foreach(var name in run.GetValueNames()){
                    var value=(run.GetValue(name) as string)??"";
                    if(new[]{"Playnite.FullscreenApp.exe","Playnite.DesktopApp.exe","LumaInicio.exe"}
                        .Any(file=>value.IndexOf(file,StringComparison.OrdinalIgnoreCase)>=0))return true;
                }
            }
        }
        return false;
    }
    internal static int ManageLink(string startup,string common,string state,string exe,string deck,bool remove,bool conflict,bool supported){
        string path=Path.Combine(startup,"Luma Consola.lnk");
        string restore=Path.Combine(state,"inicio-previo.lnk");
        string legacy=Path.Combine(state,"Sesion.exe");
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        bool owned=false,old=false;
        if(File.Exists(path)){
            if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)return 11;
            dynamic link=shell.CreateShortcut(path);
            owned=Same((string)link.TargetPath,exe) && link.Arguments=="--inicio";
            old=Same((string)link.TargetPath,legacy) && link.Arguments=="--inicio";
            if(!owned&&!old)return 11;
        }
        if(remove){
            if(!owned)return 0;
            if(File.Exists(restore)&&File.Exists(legacy)){
                dynamic before=shell.CreateShortcut(restore);
                if(Same((string)before.TargetPath,legacy)&&before.Arguments=="--inicio"){
                    File.Replace(restore,path,null);
                    return 0;
                }
            }
            File.Delete(path);
            return 0;
        }
        if(!File.Exists(exe)||!File.Exists(deck))return 4;
        if(conflict)return 11;
        foreach(var dir in new[]{startup,common}){
            if(String.IsNullOrEmpty(dir)||!Directory.Exists(dir))continue;
            foreach(string other in Directory.EnumerateFiles(dir,"*.lnk")){
                if(Same(path,other))continue;
                dynamic entry=shell.CreateShortcut(other);
                var target=(string)entry.TargetPath;
                if(IsDeck(target)||Same(target,legacy))return 11;
            }
        }
        if(!owned){
            Directory.CreateDirectory(state);
            if(old && File.Exists(restore))return 11;
            var tmp=Path.Combine(state,"nuevo-"+Guid.NewGuid().ToString("N")+".lnk");
            try{
                dynamic next=shell.CreateShortcut(tmp);
                next.TargetPath=exe;
                next.Arguments="--inicio";
                next.WorkingDirectory=Path.GetDirectoryName(exe);
                next.Description="Luma Deck · Pantalla completa al iniciar sesión";
                next.Save();
                dynamic check=shell.CreateShortcut(tmp);
                if(!Same((string)check.TargetPath,exe)||check.Arguments!="--inicio")return 1;
                if(old)File.Replace(tmp,path,restore);
                else File.Move(tmp,path);
            }finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
        return supported?0:10;
    }
    static void PrepareMusic(){
        try{
            string root=Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);
            if(String.IsNullOrEmpty(root)||root.StartsWith(@"\\")||new DriveInfo(Path.GetPathRoot(root)).DriveType!=DriveType.Fixed)return;
            foreach(var part in new[]{"","Luma","Fondo"}){
                root=Path.Combine(root,part);
                if(!Directory.Exists(root))Directory.CreateDirectory(root);
                if((File.GetAttributes(root)&FileAttributes.ReparsePoint)!=0)return;
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    static int Configure(bool remove){
        string startup=Environment.GetFolderPath(Environment.SpecialFolder.Startup);
        if(String.IsNullOrEmpty(startup))return 1;
        if(!remove){
            PrepareMusic();
            var disabled=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder","Luma Consola.lnk",null) as byte[];
            if(disabled!=null&&disabled.Length!=0&&(disabled[0]==3||disabled[0]==7))return 11;
        }
        return ManageLink(startup,Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup),
            State,App,Deck,remove,!remove&&ExistingRun(),Xbox().HasValue&&(Same(Home(),LumaHome)||Same(Home(),XboxHome)));
    }

    static bool XboxInFront(){
        try{
            int id;GetWindowThreadProcessId(GetForegroundWindow(),out id);
            using(var proc=Process.GetProcessById(id)){
                uint n=256;var name=new StringBuilder((int)n);
                return GetPackageFamilyName(proc.Handle,ref n,name)==0 && Same(name.ToString(),"Microsoft.GamingApp_8wekyb3d8bbwe");
            }
        }catch{return false;}
    }
    static Process started140;
    internal static bool Crash140(int code,bool beforeDeadline,bool activeSession,bool alreadySafe){
        // Zero, Ctrl+C, task-manager termination (1) and normal application exits
        // do not prove an extension crashed. Only recover well-known fatal exits.
        uint n=unchecked((uint)code);
        return beforeDeadline&&!alreadySafe&&!activeSession&&
            (n==0xe0434352u||n==0x80131506u||n==0xc0000005u||n==0xc0000409u||n==0xc00000fdu);
    }
    static int Protect140(int result){
        using(var proc=started140){
            if(proc==null)return result;
            try{
                // Only the exact child that we just launched is observed. No
                // persistent watcher and no loop if Playnite itself is damaged.
                if(!proc.WaitForExit(55000))return result;
                if(!Crash140(proc.ExitCode,true,Playing(),false))return result;
                if(FocusDeck(false)!=3||Playing())return result;
                using(var fallback=Process.Start(new ProcessStartInfo(Deck,"--startfullscreen --safestartup --nolibupdate"){
                    UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(Deck)
                })){
                    Log("Inicio protegido · Playnite en modo seguro. Revisa las extensiones desde Mantenimiento.");
                    return fallback==null?4:0;
                }
            }catch(Exception e){Log("Recuperación · "+e.GetType().Name);return result;}
        }
    }
    static int FocusDeck(bool launch){
        foreach(var p in Process.GetProcessesByName("Playnite.FullscreenApp")){
            using(p){
                if(p.SessionId!=Session || !Same(p.MainModule.FileName,Deck))continue;
                IntPtr w=p.MainWindowHandle;
                if(w==IntPtr.Zero)return 2;
                if(IsIconic(w))ShowWindowAsync(w,9);
                if(GetForegroundWindow()!=w)SetForegroundWindow(w);
                return 0;
            }
        }
        if(!launch)return 3;
        if(!File.Exists(Deck))return 4;
        started140=Process.Start(new ProcessStartInfo(Deck,"--startfullscreen --hidesplashscreen"){
            UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(Deck)
        });return started140==null?4:2;
    }
    static bool RequestMode(){
        // Win+F11 is a toggle. Never retry it after a delayed switch or while a key is held.
        if(!CanEnter(Home(),Xbox(),Playing(),GetShellWindow()!=IntPtr.Zero,
            new[]{0x5b,0x5c,0x10,0x11,0x12,0x7a}.Any(k=>GetAsyncKeyState(k)<0)))return false;
        var keys=new[]{new Input(0x5b,false),new Input(0x7a,false),new Input(0x7a,true),new Input(0x5b,true)};
        uint n=SendInput(4,keys,Marshal.SizeOf(typeof(Input)));
        if(n>0&&n<4)SendInput(2,new[]{keys[2],keys[3]},Marshal.SizeOf(typeof(Input)));
        return n==4;
    }
    static int Login(){
        if(Playing())return 6;
        if(!File.Exists(Deck))return 4;
        bool sent=false;
        if(Xbox()==false){
            for(int i=0;i<60&&GetShellWindow()==IntPtr.Zero;i++)Thread.Sleep(250);
            // Give Explorer time to bind its hot keys on cold boots.
            var uptime=TimeSpan.FromMilliseconds((uint)Environment.TickCount);
            if(uptime.TotalSeconds<75)Thread.Sleep(4000);
            sent=RequestMode();
            for(int i=0;sent&&i<80&&Xbox()!=true;i++)Thread.Sleep(125);
            if(sent && Xbox()==true)Thread.Sleep(1250);
        }
        if(Playing())return 6;
        int result=FocusDeck(true);
        int attempts=0;
        for(int i=0;i<100&&result!=4;i++){
            if(Playing())break;
            if(result==2)result=FocusDeck(false);
            if(result==3 && i>10)break;
            if(result==0){
                if(!sent || i>40)break;
                // Reclaim focus only from the Microsoft launcher, never from a game or another app.
                if(XboxInFront() && attempts++<2){FocusDeck(false);Thread.Sleep(900);}
            }
            Thread.Sleep(200);
        }
        Log("Xbox="+(Xbox().ToString()==""?"N/D":Xbox().ToString())+" · Win+F11="+sent+" · Deck="+result);
        return result;
    }
    [STAThread]
    public static int Main(string[] args){
        try{
            if(args.Length!=1)return 1;
            if(args[0]=="--status")return Xbox()==true?0:Xbox()==false?10:12;
            using(var gate=new Mutex(false,@"Local\Luma.Sesion.Deck132")){
                try{
                    if(!gate.WaitOne(0)){
                        // A second click during the observation window may only
                        // focus an existing library, never start another copy.
                        return args[0]=="--biblioteca"&&!Playing()?FocusDeck(false):11;
                    }
                }catch(AbandonedMutexException){}
                try{
                    switch(args[0]){
                        case "--configure":return Configure(false);
                        case "--uninstall":return Configure(true);
                        case "--inicio":return Protect140(Login());
                        case "--biblioteca":return Playing()?6:Protect140(FocusDeck(true));
                        default:return 1;
                    }
                }finally{gate.ReleaseMutex();}
            }
        }catch(Exception ex){Log(ex.GetType().Name);return 1;}
    }
}
