using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Playnite.SDK.Models;

public sealed partial class LumaCollections {
    // GameStatus also remains visible when returning to a running game.
    // Keep its art independent of the selection and of delayed Steam cache reads.
    Guid artSelection, launchGame;
    LaunchWatch launchWatch;

    void CopyLaunchArt() {
        var app=Application.Current;
        if(app==null||!app.Dispatcher.CheckAccess())return;
        var r=app.Resources;
        foreach(string suffix in new[]{"Hero","Logo"}){
            var src=launchGame!=Guid.Empty&&launchGame==artSelection ? r["Luma"+suffix] as ImageSource : null;
            if(src==null)r.Remove("LumaLaunch"+suffix);
            else r["LumaLaunch"+suffix]=src;
        }
    }
    void CancelWatch() {
        if(launchWatch!=null)launchWatch.Dispose();
        launchWatch=null;
    }
    void EndLaunch() {
        CancelWatch();
        launchGame=Guid.Empty;
        CopyLaunchArt();
    }
    void LaunchEvent(Game game,bool starting,bool runningGame) {
        var ui=dispatcher;
        if(game==null||!running||!artActive||ui==null||ui.HasShutdownStarted)return;
        var id=game.Id;
        var client=InstallPointer.Client(game.PluginId);
        string name=game.Name;
        Action update=delegate {
            if(!running||!artActive)return;
            try{
                Mark154(id,starting||runningGame);
                if(!starting) {
                    if(id!=launchGame)return;
                    CancelWatch();
                    if(!runningGame)EndLaunch();
                    return;
                }
                CancelWatch();
                launchGame=id;
                // An external game request can arrive while Inicio is already open.
                if(center!=null&&center.InHome160)center.Close();
                CopyLaunchArt();
                var w=Application.Current.MainWindow;
                if(w==null||!w.IsActive||!w.IsVisible||client==""||id!=artSelection)return;
                var settings=MusicDeck.Property(MusicDeck.Property(
                    Type.GetType("Playnite.PlayniteApplication, Playnite").GetProperty("Current").GetValue(null,null),
                    "AppSettings"),"Fullscreen");
                if(!Convert.ToString(MusicDeck.Property(settings,"Theme")).StartsWith("LumaDeck_",StringComparison.Ordinal))return;
                var h=new WindowInteropHelper(w).Handle;
                if(h==IntPtr.Zero||GetForegroundWindow()!=h)return;
                launchWatch=new LaunchWatch(h,client,name,delegate{
                    var current=api.Database.Games.Get(id);
                    return current!=null&&current.IsLaunching&&!current.IsRunning&&
                           LaunchWatch.InStatus(w.DataContext,id,artSelection);
                },delegate{logger.Info("Luma · cliente en segundo plano "+client);});
            }catch(Exception){CancelWatch();}
        };
        if(ui.CheckAccess())update();else ui.BeginInvoke(DispatcherPriority.Send,update);
    }

    // Single attempt for the game's own client. Never force foreground, change
    // topmost, send keys, touch the game's process or interact with a prompt.
    internal sealed class LaunchWatch:IDisposable {
        readonly IntPtr host;
        readonly string client,game;
        readonly Func<bool> launching;
        readonly Action applied;
        readonly DispatcherTimer timer;
        readonly Stopwatch elapsed=Stopwatch.StartNew();
        readonly uint initialInput;
        [StructLayout(LayoutKind.Sequential)] struct InputStamp {public uint size,tick;}
        [StructLayout(LayoutKind.Sequential)] struct Rect {public int left,top,right,bottom;}
        [DllImport("user32.dll")]static extern bool GetLastInputInfo(ref InputStamp value);
        [DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr window,uint cmd);
        [DllImport("user32.dll")]static extern IntPtr GetLastActivePopup(IntPtr window);
        [DllImport("user32.dll")]static extern bool IsWindowEnabled(IntPtr window);
        [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll")]static extern bool IsIconic(IntPtr window);
        [DllImport("user32.dll")]static extern bool GetClientRect(IntPtr w,out Rect rect);
        [DllImport("user32.dll")]static extern IntPtr MonitorFromWindow(IntPtr w,uint flag);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr w,StringBuilder s,int max);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr w,StringBuilder s,int max);
        [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr w,out uint pid);
        [DllImport("user32.dll",EntryPoint="GetWindowLongW")]static extern uint Style(IntPtr w,int index);
        [DllImport("user32.dll")]static extern bool ShowWindowAsync(IntPtr w,int cmd);
        static uint Stamp(){
            var stamp=new InputStamp{size=8};
            return GetLastInputInfo(ref stamp)?stamp.tick:0;
        }
        // Closing GameStatus with the controller need not change the Windows
        // input timestamp. The Playnite view model remains authoritative.
        internal static bool InStatus(object model,Guid id,Guid selection){
            return id!=Guid.Empty&&selection==id&&true.Equals(MusicDeck.Property(model,"GameStatusVisible"));
        }
        internal static bool Eligible(string client,string game,string title,string kind,int width,int height,bool resizable) {
            if(string.IsNullOrEmpty(title)||kind=="#32770"||string.IsNullOrEmpty(kind)||width<180||height<65)return false;
            // Exact titles only. A small generic "Steam" popup may ask for input.
            if(client=="Steam"&&!String.IsNullOrWhiteSpace(game)&&
               (title=="Iniciando "+game||title=="Launching "+game||
                title=="Iniciando "+game+"..."||title=="Launching "+game+"..."))return true;
            if(!resizable||width<720||height<400)return false;
            switch(client) {
                case "Steam": return title=="Steam";
                case "GOG": return title=="GOG GALAXY"||title=="GOG Galaxy";
                case "Epic": return title=="Epic Games Launcher";
                case "Xbox": return title=="Xbox";
                default:return false;
            }
        }
        internal LaunchWatch(IntPtr host,string client,string game,Func<bool> launching,Action applied) {
            this.host=host;this.client=client;this.game=game;this.launching=launching;this.applied=applied;
            initialInput=Stamp();
            timer=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(60)};
            timer.Tick+=Tick;
            if(initialInput!=0)timer.Start();
        }
        public void Dispose(){timer.Stop();timer.Tick-=Tick;}
        static bool Available(IntPtr w){
            return IsWindowVisible(w)&&IsWindowEnabled(w)&&!IsIconic(w)&&GetLastActivePopup(w)==w;
        }
        void Tick(object sender,EventArgs args){
            try{
                long age=elapsed.ElapsedMilliseconds;
                if(age>8000||!Available(host)){Dispose();return;}
                var active=GetForegroundWindow();
                if(active==host||active==IntPtr.Zero)return;
                Dispose();
                uint pid; Rect rect;
                if(!Available(active)||GetWindow(active,4)!=IntPtr.Zero||
                   MonitorFromWindow(host,0)!=MonitorFromWindow(active,0)||
                   (Style(active,-20)&0x08000089)!=0||!GetClientRect(active,out rect)||
                   GetWindowThreadProcessId(active,out pid)==0||!InstallPointer.IsClient(pid,client))return;
                var title=new StringBuilder(512);var kind=new StringBuilder(256);
                if(GetWindowText(active,title,512)<=0||GetClassName(active,kind,256)<=0)return;
                if(!Eligible(client,game,title.ToString(),kind.ToString(),rect.right,rect.bottom,
                              (Style(active,-16)&0x40000)!=0))return;
                // A manual window switch or a click after launch always wins.
                if(!launching()||Stamp()!=initialInput||GetForegroundWindow()!=active||!Available(active))return;
                if(ShowWindowAsync(active,7))applied(); // SW_SHOWMINNOACTIVE
            }catch(Exception){Dispose();}
        }
    }
}
