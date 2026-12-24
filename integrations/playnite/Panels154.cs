using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Playnite.SDK;

// Session-local signals only. There are no paths, game IDs, commands or
// serialized input crossing the boundary between Luma and Playnite.
public sealed partial class LumaCollections {
    const string Panels154=@"Local\Luma.Panels154.";
    const string Playnite154=@"Local\Luma.Playnite154.";
    static readonly string[] Routes154={"Home","Library","Search","Friends","Store","Music","Profile","Native","Classic","Console","Orbit"};
    [DllImport("user32.dll",EntryPoint="AllowSetForegroundWindow")]
    static extern bool Foreground154(int pid);
    [DllImport("kernel32.dll",EntryPoint="OpenProcess")]
    static extern Microsoft.Win32.SafeHandles.SafeProcessHandle Open154(uint access,bool inherit,int pid);
    [DllImport("kernel32.dll",EntryPoint="QueryFullProcessImageNameW",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern bool Path154(Microsoft.Win32.SafeHandles.SafeProcessHandle process,uint flags,System.Text.StringBuilder name,ref int size);
    static void AllowLuma154(){
        // Only transfer the permission to activate a window to the installed
        // Luma binary in our own session. Never activate Playnite from here.
        string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string expected=Path.Combine(local,@"LumaPC\Luma.exe");
        int session;
        using(var current=Process.GetCurrentProcess())session=current.SessionId;
        foreach(var process in Process.GetProcessesByName("Luma"))using(process){
            try{
                if(process.SessionId!=session)continue;
                // Playnite is x86 but Luma may be x64. MainModule is unreliable across architectures.
                using(var handle=Open154(0x1000,false,process.Id)){
                    int size=2048;
                    var path=new System.Text.StringBuilder(size);
                    if(!handle.IsInvalid&&Path154(handle,0,path,ref size)&&
                        String.Equals(path.ToString(),expected,StringComparison.OrdinalIgnoreCase))Foreground154(process.Id);
                }
            }catch{}
        }
    }
    internal static bool Signal154(string name,bool foreground=false){
        try{
            EventWaitHandle signal;
            if(!EventWaitHandle.TryOpenExisting(name,EventWaitHandleRights.Modify,out signal))return false;
            using(signal){
                if(foreground)try{AllowLuma154();}catch{}
                return signal.Set();
            }
        }catch{return false;}
    }
    internal static bool IsSet154(string name){
        // Resolve the handle on demand. A cached copy would keep a stale
        // signaled object alive after a restart of the desktop app.
        try{
            EventWaitHandle visible;
            if(!EventWaitHandle.TryOpenExisting(name,EventWaitHandleRights.Synchronize,out visible))return false;
            using(visible)return visible.WaitOne(0);
        }catch{return false;}
    }
    sealed class Receiver154 : IDisposable {
        readonly List<EventWaitHandle> signals=new List<EventWaitHandle>();
        readonly List<RegisteredWaitHandle> waits=new List<RegisteredWaitHandle>();
        readonly EventWaitHandle playing;
        internal void Playing(bool active){
            if(Volatile.Read(ref disposed)!=0)return;
            try{if(active)playing.Set();else playing.Reset();}catch(ObjectDisposedException){}
        }
        int disposed;
        internal Receiver154(string prefix,Action<string> deliver){
            var security=new EventWaitHandleSecurity();
            using(var principal=WindowsIdentity.GetCurrent())
                security.AddAccessRule(new EventWaitHandleAccessRule(principal.User,EventWaitHandleRights.FullControl,AccessControlType.Allow));
            try{
                bool owns;
                playing=new EventWaitHandle(false,EventResetMode.ManualReset,prefix+"Playing",out owns,security);
                signals.Add(playing);
                if(!owns)throw new InvalidOperationException("Otra sesión ya mantiene el estado de partida.");
                foreach(string route in Routes154){
                    bool created;
                    var signal=new EventWaitHandle(false,EventResetMode.AutoReset,prefix+route,out created,security);
                    signals.Add(signal);
                    if(!created)throw new InvalidOperationException("Otra sesión de Luma ya recibe los accesos.");
                    waits.Add(ThreadPool.RegisterWaitForSingleObject(signal,delegate(object state,bool timedOut){
                        if(!timedOut&&Volatile.Read(ref disposed)==0)deliver((string)state);
                    },route,Timeout.Infinite,false));
                }
            }catch{Dispose();throw;}
        }
        public void Dispose(){
            if(Interlocked.Exchange(ref disposed,1)!=0)return;
            if(waits.Count==Routes154.Length)playing.Reset();
            foreach(var wait in waits)wait.Unregister(null);
            foreach(var signal in signals)signal.Dispose();
        }
    }
    Receiver154 receiver154;
    int serial154;
    readonly HashSet<Guid> running154=new HashSet<Guid>();
    DispatcherTimer verify154;
    static void MarkSession158(HashSet<Guid> games,Guid id,bool active,ref int serial){
        // A different game (or a relaunch) cancels any pending return. The
        // second notification for the same launch must not cancel it.
        if(!active)games.Remove(id);
        else if(games.Add(id))Interlocked.Increment(ref serial);
    }
    void Mark154(Guid id,bool active){
        var receiver=receiver154;
        if(receiver==null||id==Guid.Empty)return;
        MarkSession158(running154,id,active,ref serial154);
        receiver.Playing(running154.Count>0);
        if(verify154!=null)verify154.IsEnabled=running154.Count>0;
    }
    void Verify154(object sender,EventArgs args){
        // Some launchers cancel without a startup-cancelled callback. Recheck
        // only the IDs reported by Playnite, and stop when there are none.
        if(!running||receiver154==null){verify154.Stop();return;}
        try{
            if(!api.Database.IsOpen)return;
            foreach(var id in running154.ToArray()){
                var value=api.Database.Games.Get(id);
                if(value==null||!value.IsRunning&&!value.IsLaunching)Mark154(id,false);
            }
            if(active145!=null&&running154.Count!=0)active145.Update156();
        }catch{}
    }
    bool Paused154{get{return receiver154!=null&&IsSet154(Panels154+"Visible");}}
    void Hold154(object sender,PreProcessInputEventArgs e){
        // Applies to the native rail as well as the Luma overlay. Key.None
        // from Playnite's pad is a real input here, not a keyboard shortcut.
        var key=e.StagingItem.Input as KeyEventArgs;
        if(key!=null&&(key.RoutedEvent==Keyboard.PreviewKeyDownEvent||key.RoutedEvent==Keyboard.KeyDownEvent)&&Paused154){
            key.Handled=true;e.Cancel();
        }
    }
    void StartPanels154(){
        if(api.ApplicationInfo.Mode!=ApplicationMode.Fullscreen||!artActive||receiver154!=null)return;
        try{
            receiver154=new Receiver154(Playnite154,delegate(string route){
                int serial=Interlocked.Increment(ref serial154);
                try{
                    if(running&&!dispatcher.HasShutdownStarted)dispatcher.BeginInvoke(DispatcherPriority.Background,
                        new Action(()=>Deliver154(route,serial)));
                }catch(InvalidOperationException){}
            });
            InputManager.Current.PreProcessInput+=Hold154;
            verify154=new DispatcherTimer(DispatcherPriority.Background,dispatcher){Interval=TimeSpan.FromSeconds(4)};
            verify154.Tick+=Verify154;
            if(api.Database.IsOpen)
                foreach(var game in api.Database.Games.Where(g=>g.IsRunning||g.IsLaunching))Mark154(game.Id,true);
        }catch(Exception ex){logger.Warn("Luma · paneles "+ex.GetType().Name);}
    }
    void StopPanels154(){
        Interlocked.Increment(ref serial154);
        var receiver=Interlocked.Exchange(ref receiver154,null);
        if(receiver==null)return;
        receiver.Dispose();
        Action detach=delegate{
            InputManager.Current.PreProcessInput-=Hold154;
            if(verify154!=null){verify154.Stop();verify154.Tick-=Verify154;verify154=null;}
            running154.Clear();
        };
        if(dispatcher.CheckAccess())detach();
        else if(!dispatcher.HasShutdownStarted)dispatcher.BeginInvoke(detach);
    }
    static bool SafeInGame154(string route){
        return route=="Home"||route=="Library"||route=="Search"||route=="Friends"||route=="Store";
    }
    static bool WaitClassic158(string route,bool game,bool ticket,int sessions){
        return route=="Classic"&&(game||ticket||sessions!=0);
    }
    static UIElement FocusTarget158(System.Windows.Controls.ListBox list){
        var tile=list.SelectedIndex<0?null:list.ItemContainerGenerator.ContainerFromIndex(list.SelectedIndex) as UIElement;
        return tile!=null&&tile.IsVisible&&tile.IsEnabled?tile:list;
    }
    static bool FocusRail158(System.Windows.Controls.Grid root){
        if(!Surface154(root,null,false))return false;
        var window=Window.GetWindow(root);
        var list=FindElement(root,"PART_ListGameItems") as System.Windows.Controls.ListBox;
        if(window==null||!window.IsActive||!window.IsEnabled||list==null)return false;
        var target=FocusTarget158(list);
        if(!target.IsKeyboardFocusWithin&&!target.Focus())list.Focus();
        return list.IsKeyboardFocusWithin;
    }
    static bool Surface154(System.Windows.Controls.Grid root,FrameworkElement layer,bool playing){
        var gallery=FindElement(root,"LumaGallery131");
        if(gallery!=null&&gallery.IsVisible)return false;
        if(HomeSurface160(root,layer))return true;
        if(!playing||root==null||!root.IsVisible||!root.IsEnabled)return false;
        // Fullscreen keeps its GameStatus sibling on screen until the game
        // exits. Only that sibling may coexist with the library for this path.
        var children=root.Children.OfType<FrameworkElement>().Where(child=>child!=layer).ToList();
        var view=children.SingleOrDefault(c=>c.Name=="PART_ViewHost");
        var status=children.SingleOrDefault(c=>c.Name=="PART_ElemGameStatus");
        return view!=null&&status!=null&&status.IsVisible&&status.IsEnabled&&
            children.All(c=>c==view||c==status||!c.IsVisible)&&FindElement(view,"LumaFriends")!=null;
    }
    async void Deliver154(string route,int serial){
        try{
            // Let the panel dismiss and the owning window regain focus. A
            // newer request wins. Never steal focus or dismiss a modal.
            for(int i=0;i<(route=="Classic"?100:45);i++){
                if(!running||serial!=Volatile.Read(ref serial154)||!artActive||dispatcher.HasShutdownStarted)return;
                var root=ConsoleRoot();
                var window=root==null?null:Window.GetWindow(root);
                if(!Paused154&&window!=null&&window.IsActive&&window.IsEnabled&&api.Database.IsOpen&&
                    intro160==null&&banner==null){
                    if(center!=null&&!center.CanRoute154)return;
                    lock(sessions160)if(sessions160.Values.Any(s=>s.guest))return;
                    var games=api.Database.Games.Where(g=>g.IsRunning||g.IsLaunching).Take(2).ToList();
                    if(games.Count>1||games.Any(g=>g.IsLaunching||g.Hidden||g.IsInstalling||g.IsUninstalling))return;
                    var game=games.SingleOrDefault();
                    // A closed process can outpace the store, OnGameStopped
                    // and the native status view by several seconds. Classic
                    // only returns to a ready rail; it never resumes a game.
                    if(WaitClassic158(route,game!=null,active145!=null,running154.Count)){
                        await System.Threading.Tasks.Task.Delay(90);
                        continue;
                    }
                    if(game==null&&(active145!=null||running154.Count!=0))return;
                    if(game!=null&&(!SafeInGame154(route)||launchGame!=Guid.Empty&&launchGame!=game.Id))return;
                    if(center==null&&gallery131!=null&&FindElement(root,"LumaGallery131")!=null&&
                       FindElement(root,"LumaGallery131").IsVisible&&HomeSurface160(root)){
                        gallery131.Return155();
                    }
                    if(Surface154(root,center==null?null:center.Layer154,game!=null)){
                        skipHome160=true;
                        if(route=="Classic"){
                            if(center!=null){
                                center.SetPlaying154(Guid.Empty);
                                if(!center.Destination154(route))return;
                            }
                            if(gallery131!=null)gallery131.Return155();
                            if(FocusRail158(root)){
                                logger.Info("Luma · Biblioteca clásica | Classic");
                                return;
                            }
                            await System.Threading.Tasks.Task.Delay(90);
                            continue;
                        }
                        if(center==null&&route=="Home"){
                            if(game!=null&&active145!=null&&active145.Current()!=null)active145.Focus(window);
                            else if(gallery131!=null)gallery131.Return155();
                            logger.Info("Luma · Biblioteca clásica | "+route);
                            return;
                        }
                        if(center==null)ShowCenter(game,17);
                        if(center!=null){
                            center.SetPlaying154(game==null?Guid.Empty:game.Id);
                            if(game!=null&&route=="Store")center.StoreContext156(game);
                            if(center.Destination154(route))logger.Info("Luma · navegación lateral "+route);
                        }
                        return;
                    }
                }
                await System.Threading.Tasks.Task.Delay(90);
            }
        }catch(Exception ex){if(running)logger.Warn("Luma · enlace de panel "+ex.GetType().Name);}
    }
    internal sealed partial class GameCenter {
        Guid playing154;
        bool classic155,directOrbit155;
        bool InGame154{get{return playing154!=Guid.Empty;}}
        internal void SetPlaying154(Guid id){playing154=id;}
        internal void StoreContext156(Playnite.SDK.Models.Game active){
            if(active!=null&&active.Id==playing154){game=active;store=StoreFor(active,region);}
        }
        static bool SafeSection156(int next){
            // Catalog, community and the four public store tabs. Installation
            // and launch actions remain unavailable for the entire session.
            return next==14||next==1||next==7||next==8||next==2||next==3||next==4||next==9;
        }
        void ExitStore156(){
            if(InGame154&&ResumeGame154)ReturnGame154();else Close();
        }
        bool UpdatePlaying154(){
            if(!InGame154||owner.api==null||!owner.api.Database.IsOpen)return false;
            var current=owner.api.Database.Games.Get(playing154);
            if(current!=null&&(current.IsRunning||current.IsLaunching))return false;
            playing154=Guid.Empty;
            return true;
        }
        bool ResumeGame154{get{
            var ticket=owner.active145;
            return InGame154&&ticket!=null&&ticket.IsGame(playing154)&&ticket.Current()!=null;
        }}
        void ReturnGame154(){
            if(!InGame154)return;
            if(ResumeGame154){
                ReturnTo145(owner.active145);
                if(!closed){message160="Windows no pudo mostrar la ventana del juego.";Draw160(false);}
            }else Close(); // Return to Playnite's own game status.
        }
        internal FrameworkElement Layer154{get{return layer;}}
        internal bool CanRoute154{get{return !closed&&!inGuest160&&viewer==null&&!ManbaKeysBlocked()&&
            (salon160==null?tab!=6:scene160==SalonPage160.Browse||InCatalog161);}}
        internal bool Destination154(string route){
            if(!CanRoute154||!Routes154.Contains(route)||InGame154&&!SafeInGame154(route))return false;
            fallback154=-1;
            if(route=="Classic"){Close();return true;}
            if(classic155&&route=="Home"){
                if(InGame154&&ResumeGame154)ReturnGame154();else Close();
                return true;
            }
            if(classic155){
                resume161=false;returnRow160=-1;returnGame160=null;
                selected90=null;fromLibrary90=false;initialGame90=null;fromSmart145=false;
                EndSalon160();query161="";
                directOrbit155=route=="Orbit";
                switch(route){
                    case "Orbit":Load(7);break;
                    case "Library":case "Search":StartSalon160(true,false,true,route=="Search");break;
                    case "Console":Load(10);break;
                    case "Friends":Load(1);break;
                    case "Store":Load(2);break;
                    case "Music":Load(5);break;
                    case "Native":Menu161();break;
                    case "Profile":
                        Load(10);
                        if(displayed70!=null)Profiles120(Team120.active);
                        break;
                    default:return false;
                }
                return true;
            }
            if(salon160==null){
                resume161=false;selected90=null;fromLibrary90=false;initialGame90=null;fromSmart145=false;
                StartSalon160(true,false);
            }
            direct160=true;
            message160="";nav161=-1;scene160=SalonPage160.Browse;
            switch(route){
                case "Home":Draw160(true);break;
                case "Library":OpenLink161(0);break;
                case "Search":OpenLink161(1);break;
                case "Console":OpenLink161(2);break;
                case "Friends":OpenLink161(3);break;
                case "Store":OpenLink161(4);break;
                case "Music":OpenLink161(5);break;
                case "Native":Menu161();break;
                case "Profile":OpenLink161(7);break;
            }
            return true;
        }
    }
}
