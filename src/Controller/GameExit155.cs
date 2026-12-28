using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

// Shared by Luma and the controller host. The explicit menu command lives in
// Luma's visible overlay, not an IPC listener. There is no command accepting
// a PID, executable path or name to terminate.
internal sealed class GameExit155 {
    const uint QueryAndSync=0x101000;
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")] static extern IntPtr GetLastActivePopup(IntPtr hwnd);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd,out int pid);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool IsWindowEnabled(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hwnd);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr hwnd,int code);
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int Style(IntPtr hwnd,int code);
    [DllImport("kernel32.dll")] static extern SafeProcessHandle OpenProcess(uint rights,bool inherit,int pid);
    [DllImport("kernel32.dll")] static extern bool GetProcessTimes(SafeProcessHandle process,out long created,out long gone,out long kernel,out long user);
    [DllImport("kernel32.dll")] static extern bool IsProcessCritical(SafeProcessHandle process,out bool critical);
    [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(SafeProcessHandle process,uint timeout);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,EntryPoint="QueryFullProcessImageNameW",ExactSpelling=true)]
    static extern bool ImagePath(SafeProcessHandle process,int flags,StringBuilder image,ref int size);
    [DllImport("advapi32.dll")] static extern bool OpenProcessToken(SafeProcessHandle process,int rights,out IntPtr token);
    [DllImport("advapi32.dll")] static extern bool GetTokenInformation(IntPtr token,int kind,out int value,int size,out int returned);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
    [DllImport("kernel32.dll")] static extern bool TerminateProcess(SafeProcessHandle process,uint code);

    // Same exclusions as the long press. The left panel additionally requires
    // game-specific evidence. A fullscreen window alone is never evidence.
    internal static bool AllowedApp(string image){
        if(String.IsNullOrWhiteSpace(image)||!Path.IsPathRooted(image)||
            !image.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))return false;
        string windows=Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        if(windows==""||image.StartsWith(windows+@"\",StringComparison.OrdinalIgnoreCase))return false;
        string name=Path.GetFileNameWithoutExtension(image).ToLowerInvariant();
        if(name==""||name.StartsWith("luma")||name.StartsWith("playnite")||name.StartsWith("gamebar")||
           name.StartsWith("xbox")||name.StartsWith("manbaconsola")||name.StartsWith("shellexperiencehost")||
           name.StartsWith("startmenuexperiencehost"))return false;
        switch(name){
            case "explorer":case "applicationframehost":case "searchhost":case "searchapp":
            case "dwm":case "winlogon":case "logonui":case "systemsettings":case "taskmgr":
            case "credentialuibroker":case "textinputhost":case "conhost":case "runtimebroker":
            case "msedgewebview2":case "openrgb":case "sunshine":case "winpollo":
            case "steam":case "steamwebhelper":case "epicgameslauncher":case "epicwebhelper":
            case "galaxyclient":case "galaxyclient helper":case "gamingservices":return false;
        }
        return true;
    }
    internal static bool Eligible(string image){
        if(!AllowedApp(image)||image.Length<7||image[1]!=':'||image[2]!='\\'||image.IndexOf(':',2)>=0||
           !String.Equals(Path.GetFullPath(image),image,StringComparison.OrdinalIgnoreCase))return false;
        string leaf=Path.GetFileNameWithoutExtension(image);
        if(Regex.IsMatch(leaf,@"(?i)launcher|bootstrap|installer|unins|setup|updater|crash|anticheat|start_protected_game|browser|helper|webview|overlay|reporter|redist|prereq|^steam(service|client|link|vr)|^epicgames|^legendary|^goggalaxy|^galaxyclient|^ea(desktop|app|background)|^ubisoftconnect|^upc$|^battle\.net|^gamingapp|^winstore|^discord|^teams|^spotify|^chrome|^msedge|^firefox|^opera|^brave|^vivaldi|^explorer|^powershell|^pwsh|^cmd$|^rundll32|^mshta|^conhost|^runtimebroker|^applicationframehost|^windows|^wscript|^cscript|^svchost|^setup|^python|^node$|^javaw?$|^dotnet$|^codex|^code$|^obs(32|64)?$|^rtss"))return false;
        return !Regex.IsMatch(image,@"(?i)\\(wallpaper_engine|Steamworks Shared|_CommonRedist|Epic Games\\Launcher|GOG Galaxy\\Dependencies)\\");
    }

    static readonly string engineRoot=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"LumaPC\Modules\EmuData\Engines");
    static readonly string[] engines={@"eden\eden.exe",@"retro\RetroArch-Win64\retroarch.exe",@"pcsx\pcsx2-qt.exe",@"rpcs\rpcs3.exe",@"shad\shadPS4.exe"};
    internal static bool Emulator(string path){
        foreach(string engine in engines)
            if(String.Equals(Path.Combine(engineRoot,engine),path,StringComparison.OrdinalIgnoreCase))return true;
        return false;
    }
    static bool Playnite(int pid,long birth){
        EventWaitHandle flag;
        string name=String.Format(CultureInfo.InvariantCulture,@"Local\Luma.Playnite155.Game.{0}.{1}",pid,birth);
        if(!EventWaitHandle.TryOpenExisting(name,EventWaitHandleRights.Synchronize,out flag))return false;
        using(flag)return flag.WaitOne(0);
    }
    static string SteamFolder(string path){
        const string key=@"\steamapps\common\";
        int at=path.IndexOf(key,StringComparison.OrdinalIgnoreCase);
        if(at<2)return "";
        int first=at+key.Length,end=path.IndexOf('\\',first);
        return end<=first?"":path.Substring(first,end-first);
    }
    internal static bool MatchSteam(string path,string appid,string manifest){
        string folder=SteamFolder(path);
        if(folder==""||String.IsNullOrWhiteSpace(manifest)||!Regex.IsMatch(appid,@"^[1-9][0-9]{0,9}$"))return false;
        string id=Regex.Match(manifest,"(?im)^\\s*\"appid\"\\s+\"([0-9]+)\"").Groups[1].Value;
        string dir=Regex.Match(manifest,"(?im)^\\s*\"installdir\"\\s+\"([^\"\\\\/]+)\"").Groups[1].Value;
        return id==appid&&String.Equals(folder,dir,StringComparison.OrdinalIgnoreCase);
    }
    internal static bool Steam(string image){
        if(SteamFolder(image)=="")return false;
        using(var key=Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam")){
            if(key==null)return false;
            string id=Convert.ToString(key.GetValue("RunningAppID",0),CultureInfo.InvariantCulture);
            if(!Regex.IsMatch(id,@"^[1-9][0-9]{0,9}$"))return false;
            int at=image.IndexOf(@"\steamapps\common\",StringComparison.OrdinalIgnoreCase);
            var file=new FileInfo(Path.Combine(image.Substring(0,at+1),"steamapps","appmanifest_"+id+".acf"));
            return file.Exists&&file.Length<1024*1024&&(file.Attributes&FileAttributes.ReparsePoint)==0&&
                MatchSteam(image,id,File.ReadAllText(file.FullName));
        }
    }
    internal static Func<string,int,long,bool> NativeSession159=null;
    static bool Known(string image,int pid,long birth){
        var session=NativeSession159;
#if LUMA_PARITY
        return Eligible(image)&&(Emulator(image)||Steam(image)||(session!=null&&session(image,pid,birth)));
#else
        return Eligible(image)&&(Emulator(image)||Playnite(pid,birth)||Steam(image)||(session!=null&&session(image,pid,birth)));
#endif
    }

    static bool Trusted(SafeProcessHandle process){
        bool critical;
        if(process==null||process.IsInvalid||process.IsClosed||WaitForSingleObject(process,0)!=258||
           !IsProcessCritical(process,out critical)||critical)return false;
        IntPtr token;
        if(!OpenProcessToken(process,8,out token))return false;
        try{
            int elevated,size;
            if(!GetTokenInformation(token,20,out elevated,4,out size)||size!=4||elevated!=0)return false;
            using(var own=WindowsIdentity.GetCurrent())
            using(var other=new WindowsIdentity(token))
                return own.User!=null&&own.User.Equals(other.User);
        }finally{CloseHandle(token);}
    }
    static bool Window(IntPtr window){
        if(window==IntPtr.Zero||window==GetShellWindow()||!IsWindowEnabled(window)||!IsWindowVisible(window)||
            GetWindow(window,4)!=IntPtr.Zero||(Style(window,-20)&0x08000080)!=0)return false;
        IntPtr popup=GetLastActivePopup(window);
        return popup==IntPtr.Zero||popup==window||!IsWindowVisible(popup);
    }
    internal struct Stamp {
        internal IntPtr window;
        internal uint thread;
        internal int pid;
        internal long born;
        internal string image;
        internal bool Matches(Stamp other){
            return window!=IntPtr.Zero&&thread!=0&&pid>4&&born>0&&window==other.window&&thread==other.thread&&
                pid==other.pid&&born==other.born&&image!=null&&String.Equals(image,other.image,StringComparison.OrdinalIgnoreCase);
        }
    }
    static bool Observe(IntPtr window,int pid,SafeProcessHandle handle,out Stamp stamp){
        stamp=new Stamp();
        if(!Window(window)||!Trusted(handle))return false;
        stamp.window=window;
        stamp.thread=GetWindowThreadProcessId(window,out stamp.pid);
        if(stamp.thread==0||stamp.pid!=pid)return false;
        long born,gone,kernel,user;
        if(!GetProcessTimes(handle,out born,out gone,out kernel,out user))return false;
        stamp.born=DateTime.FromFileTimeUtc(born).Ticks;
        int size=32768;
        var image=new StringBuilder(size);
        if(!ImagePath(handle,0,image,ref size))return false;
        stamp.image=image.ToString();
        using(var self=Process.GetCurrentProcess())
        using(var game=Process.GetProcessById(pid)){
            if(self.Id==pid||self.SessionId==0||game.SessionId!=self.SessionId||game.MainWindowHandle!=window||
               game.StartTime.ToUniversalTime().Ticks!=stamp.born)return false;
        }
        return Known(stamp.image,pid,stamp.born);
    }

    readonly Stamp game;
    bool used;
    GameExit155(Stamp stamp){game=stamp;}
    internal string Name{get{return Path.GetFileNameWithoutExtension(game.image);}}
    internal static GameExit155 Capture(IntPtr previous){
        try{
            if(previous==IntPtr.Zero||previous!=GetForegroundWindow()||IsIconic(previous))return null;
            int pid;Stamp stamp;
            if(GetWindowThreadProcessId(previous,out pid)==0||pid<=4)return null;
            using(var handle=OpenProcess(QueryAndSync,false,pid)){
                if(!Observe(previous,pid,handle,out stamp)||GetForegroundWindow()!=previous)return null;
                return new GameExit155(stamp);
            }
        }catch{return null;}
    }
    internal bool Available{
        get{
            if(used)return false;
            try{
                Stamp current;
                using(var handle=OpenProcess(QueryAndSync,false,game.pid))
                    return Observe(game.window,game.pid,handle,out current)&&game.Matches(current);
            }catch{return false;}
        }
    }
    // A controller can navigate the overlay while Windows keeps the original
    // game in front. No third window, child process or similarly named game
    // can stand in for either endpoint. UI authorization expires with the tap.
    internal static bool FocusAllowed(IntPtr sheet,IntPtr gameWindow,IntPtr foreground,bool owned,bool pad){
        return owned&&sheet!=IntPtr.Zero&&gameWindow!=IntPtr.Zero&&sheet!=gameWindow&&
            (foreground==sheet||pad&&foreground==gameWindow);
    }
    bool OwnsPanel(IntPtr sheet,Func<IntPtr,bool> pad){
        int pid;
        if(sheet==IntPtr.Zero||!IsWindowVisible(sheet)||!IsWindowEnabled(sheet)||
            IsIconic(sheet)||GetWindowThreadProcessId(sheet,out pid)==0)return false;
        IntPtr foreground=GetForegroundWindow();
        bool retained=foreground==game.window&&!IsIconic(game.window)&&(Style(sheet,-20)&8)!=0&&
            pad!=null&&pad(foreground);
        using(var self=Process.GetCurrentProcess())
            return FocusAllowed(sheet,game.window,foreground,pid==self.Id,retained)&&GetForegroundWindow()==foreground;
    }
    internal static bool Authorize(Stamp target,Stamp observed,bool trusted,bool ownPanel){
        return ownPanel&&trusted&&target.Matches(observed)&&Eligible(observed.image);
    }
    internal bool Confirm(IntPtr sheet,Func<IntPtr,bool> pad){
        if(used||!OwnsPanel(sheet,pad))return false;
        used=true;
        try{
            // Revalidate identity on the very same kernel handle used for
            // shutdown. Never select a new window or a descendant by name.
            using(var handle=OpenProcess(QueryAndSync|1,false,game.pid)){
                Stamp observed;
                bool trusted=Observe(game.window,game.pid,handle,out observed);
                if(!Authorize(game,observed,trusted,OwnsPanel(sheet,pad)))return false;
                int pid;
                if(GetWindowThreadProcessId(game.window,out pid)!=game.thread||pid!=game.pid||!Window(game.window)||
                    WaitForSingleObject(handle,0)!=258||!OwnsPanel(sheet,pad))return false;
                // Windows finishes asynchronous teardown in the background.
                // Never dispatch again because a heavy game took over 250 ms.
                return TerminateProcess(handle,1);
            }
        }catch{return false;}
    }
}
