using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Threading;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Win32;
using Playnite.SDK.Models;

public sealed partial class LumaCollections {
    // A return ticket only lives while Playnite reports this game as running.
    // The ticket cannot start a process, unpause a game or load a save.
    internal sealed partial class Return145:IDisposable {
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out int pid);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll")] static extern bool IsWindowEnabled(IntPtr window);
        readonly LumaCollections owner;
        readonly MenuTarget118 process;
        readonly DispatcherTimer scan;
        readonly int player;
        readonly Guid id,provider;
        readonly string storeId;
        // Evidence tied to the exact window seen in the foreground. This
        // read-only presence marker is not a remote control or a kill command.
        EventWaitHandle verified;
        internal static EventWaitHandle Presence155(int pid,long start){
            if(pid<=0||start<=0)return null;
            string name=@"Local\Luma.Playnite155.Game."+pid+"."+start;
            var security=new EventWaitHandleSecurity();
            using(var identity=WindowsIdentity.GetCurrent())
                security.AddAccessRule(new EventWaitHandleAccessRule(identity.User,EventWaitHandleRights.FullControl,AccessControlType.Allow));
            bool owns;
            var marker=new EventWaitHandle(false,EventResetMode.ManualReset,name,out owns,security);
            if(!owns){marker.Dispose();return null;}
            marker.Set();return marker;
        }
        IntPtr window;
        int pid,attempts;
        bool listening,disposed;
        readonly SleepCycle sleep=new SleepCycle();
        internal sealed class SleepCycle {
            int cycle;
            bool asleep;
            internal void Suspend(bool inGame){++cycle;asleep=inGame;}
            internal int Resume(){
                if(!asleep)return 0;
                asleep=false;return cycle;
            }
            internal bool Current(int token){return token!=0&&!asleep&&token==cycle;}
        }
        internal Return145(LumaCollections owner,Game game,int startedId){
            this.owner=owner;
            id=game.Id;provider=game.PluginId;storeId=game.GameId;
            player=owner.roster120==null?0:owner.roster120.active;
            process=new MenuTarget118(game,startedId);
            scan=new DispatcherTimer(DispatcherPriority.Background,owner.dispatcher){Interval=TimeSpan.FromMilliseconds(950)};
            scan.Tick+=Sample;
            scan.Start();
        }
        int CurrentPlayer{get{return owner.roster120==null?0:owner.roster120.active;}}
        internal bool IsGame(Guid value){return id==value;}
        internal static bool Match(Game game,Guid id,Guid provider,string storeId,int player,int active){
            return game!=null&&game.Id==id&&id!=Guid.Empty&&game.PluginId==provider&&game.GameId==storeId&&player==active&&
                !game.Hidden&&game.IsRunning&&game.IsInstalled&&!game.IsInstalling&&!game.IsUninstalling;
        }
        internal static bool MayWake(bool wasPlaying,bool onConsole,bool sameWindow,bool menuVisible,bool current){
            return wasPlaying&&onConsole&&sameWindow&&!menuVisible&&current;
        }
        // Some games replace the launcher's HWND with a new render window
        // inside the same process. The pinned handle and birth time, not the
        // original window, identify the game. Only a focus operation needs a
        // visible window, and even then never substitute an unrelated PID.
        bool UsableWindow156(IntPtr handle){
            int current;
            return handle!=IntPtr.Zero&&GetWindowThreadProcessId(handle,out current)!=0&&
                current==pid&&IsWindowVisible(handle)&&IsWindowEnabled(handle);
        }
        internal static IntPtr ResolveWindow156(IntPtr prior,Func<IntPtr,bool> valid,Func<IntPtr> main){
            if(valid(prior))return prior;
            var next=main();
            return next!=IntPtr.Zero&&valid(next)?next:IntPtr.Zero;
        }
        IntPtr MainWindow156(){
            try{
                using(var same=System.Diagnostics.Process.GetProcessById(pid))return same.MainWindowHandle;
            }catch(ArgumentException){}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
            return IntPtr.Zero;
        }
        bool LiveWindow(){
            if(disposed||pid<=0||!process.Pinned145(pid))return false;
            window=ResolveWindow156(window,UsableWindow156,MainWindow156);
            return window!=IntPtr.Zero&&process.Pinned145(pid);
        }
        void Sample(object sender,EventArgs e){
            // Start-up only. No permanent timer or desktop polling while playing.
            try{
                if(disposed||!owner.running||owner.active145!=this||++attempts>150){scan.Stop();return;}
                var candidate=GetForegroundWindow();
                int foreground=process.ForegroundPid();
                if(foreground<=0||candidate==IntPtr.Zero||candidate!=GetForegroundWindow())return;
                pid=foreground;window=candidate;
                // First assignment still requires the actual window witnessed
                // in the foreground. Only later may its owner replace it.
                if(!process.Pinned145(pid)||!UsableWindow156(candidate)){window=IntPtr.Zero;pid=0;return;}
                scan.Stop();
                Update156(true);
                SystemEvents.PowerModeChanged+=PowerChanged;listening=true;
                owner.Queue70();
            }catch(Exception ex){
                scan.Stop();
                if(owner.logger!=null)owner.logger.Warn("Luma · regreso manual "+ex.GetType().Name);
            }
        }
        void PowerChanged(object sender,PowerModeChangedEventArgs args){
            if(!owner.running||owner.dispatcher.HasShutdownStarted||args.Mode==PowerModes.StatusChange)return;
            try{
                // Snapshot the foreground window before dispatch. The UI thread
                // may resume only after Windows has finished waking the monitor.
                var active=GetForegroundWindow();
                var mode=args.Mode;
                owner.dispatcher.BeginInvoke(DispatcherPriority.Send,new Action(delegate{
                    if(disposed||!owner.running||owner.active145!=this)return;
                    if(mode==PowerModes.Suspend)sleep.Suspend(active==window&&window!=IntPtr.Zero&&CurrentPlayer==player);
                    else if(mode==PowerModes.Resume){
                        int token=sleep.Resume();
                        if(token!=0)Wake(token);
                    }
                }));
            }catch(InvalidOperationException){}
        }
        async void Wake(int token){
            try{
                await Task.Delay(550);
                if(disposed||!owner.running||owner.active145!=this||!sleep.Current(token))return;
                var root=owner.ConsoleRoot();
                if(root==null)return;
                var shell=Window.GetWindow(root);
                if(!MayWake(sleep.Current(token),ConsoleActive(shell),LiveWindow(),owner.center!=null,Current()!=null))return;
                Focus(shell);
            }catch(Exception ex){if(owner.logger!=null)owner.logger.Warn("Luma · reanudación "+ex.GetType().Name);}
        }
        Game Session156(){
            try{
                if(disposed||owner.active145!=this||!owner.running||!owner.artActive||!process.Pinned145(pid))return null;
                var game=owner.api.Database.Games.Get(id);
                return Match(game,id,provider,storeId,player,CurrentPlayer)?game:null;
            }catch{return null;}
        }
        internal Game Current(){
            var game=Session156();
            return game!=null&&LiveWindow()?game:null;
        }
        static bool ConsoleActive(Window shell){
            return shell!=null&&shell.IsActive&&shell.IsVisible&&new WindowInteropHelper(shell).Handle==GetForegroundWindow();
        }
        internal bool Focus(Window shell){
            if(Current()==null||!ConsoleActive(shell))return false;
            if(IsIconic(window)&&!ShowWindowAsync(window,9))return false;
            return LiveWindow()&&(GetForegroundWindow()==window||SetForegroundWindow(window));
        }
        public void Dispose(){
            if(disposed)return;
            disposed=true;sleep.Suspend(false);
            try{Revoke156();}catch{}
            scan.Stop();scan.Tick-=Sample;
            try{if(listening)SystemEvents.PowerModeChanged-=PowerChanged;}
            finally{process.Dispose();}
        }
    }
    Return145 active145;
    void Track145(Game game,bool on,int pid=0){
        if(!running||!artActive||dispatcher==null||dispatcher.HasShutdownStarted||game==null)return;
        Action update=delegate{
            try{
                if(!running||!artActive)return;
                if(active145!=null&&(on||active145.IsGame(game.Id)))Stop145();
                if(on&&!game.Hidden&&game.IsInstalled&&game.Id!=Guid.Empty&&!Module110.Match(game,Module110.Stream))
                    active145=new Return145(this,game,pid);
            }catch(Exception ex){if(logger!=null)logger.Warn("Luma · seguimiento de partida "+ex.GetType().Name);}
        };
        if(dispatcher.CheckAccess())update();else dispatcher.BeginInvoke(update);
    }
    void Stop145(){
        var current=active145;active145=null;
        if(current!=null)current.Dispose();
    }
    internal sealed partial class GameCenter {
        int playerLinksStart145;
        bool ReturnItem145(Game70 row=null){
            var ticket=owner.active145;
            var current=ticket==null?null:ticket.Current();
            if(current==null||row!=null&&!Same90(row,current))return false;
            Item("\uE768","Volver al juego",Text70(current.Name,140),"En ejecución",()=>ReturnTo145(ticket),Mint);
            return true;
        }
        void ReturnTo145(Return145 ticket){
            if(ticket!=null&&ticket==owner.active145&&host!=null&&ticket.Focus(Window.GetWindow(host))){Close();return;}
            Hint62="La ventana ya no está disponible. Revisa la sesión antes de volver a abrir el juego.";
            owner.Queue70();
        }
    }
}
