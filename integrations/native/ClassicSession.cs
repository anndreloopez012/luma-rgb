using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Game=NativeLibrary159.Entry;
using Power=System.Windows.Forms.SystemInformation;
using W=System.Windows;

internal sealed partial class ClassicHost {
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int process);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd,System.Text.StringBuilder name,int size);
    static bool IsDesktop(IntPtr window){
        var type=new System.Text.StringBuilder(128);
        return GetClassName(window,type,type.Capacity)>0&&
            new[]{"Progman","WorkerW","Shell_TrayWnd","Shell_SecondaryTrayWnd"}.Contains(type.ToString());
    }
    static string SchemeFile(Game g){return Path.Combine(Home,"power-"+NativeLibrary159.NativeHash(g.id)+".txt");}
    internal int PowerMode(Game g){
        if(test)return -1;
        int mode;string f=SchemeFile(g);
        try{if(NativeLibrary159.LocalFile(f,8)&&Int32.TryParse(File.ReadAllText(f),out mode)&&mode>=0&&mode<=2)return mode;}catch{}
        return -1;
    }
    void PowerMode(Game g,int mode){
        if(test||mode< -1||mode>2)return;
        try{Smart115.Atomic(SchemeFile(g),mode.ToString());Announce("Perfil guardado. Se aplicará al detectar la partida.");}
        catch{Announce("No se pudo guardar el perfil.");}
    }
    sealed class GamePower:IDisposable{
        bool dc,changed;
        int saved,mode;
        internal GamePower(int requested){
            if(requested<0)return;
            var line=Power.PowerStatus.PowerLineStatus;
            if(line==System.Windows.Forms.PowerLineStatus.Unknown)return;
            dc=line==System.Windows.Forms.PowerLineStatus.Offline;
            saved=Power110.Read(dc);mode=requested;
            if(saved>=0&&saved!=mode)changed=Power110.Select(dc,saved,mode);
        }
        public void Dispose(){if(changed){changed=false;Power110.Select(dc,mode,saved);}}
    }
    GamePower lease;
    async void AddLocal(){
        if(test||pending)return;
        var picker=new Microsoft.Win32.OpenFileDialog{Title="Añadir un juego instalado",Filter="Juego de Windows|*.exe",CheckFileExists=true,Multiselect=false};
        if(picker.ShowDialog(W.Window.GetWindow(surface))!=true)return;
        var file=picker.FileName;
        try{
            var error=await Task.Run(()=>NativeLibrary159.AddLocal(file));
            if(disposed)return;
            if(String.IsNullOrEmpty(error))Refresh();else Announce(error);
        }catch{Announce("No se pudo añadir el juego.");}
    }
    static Process Match(Game g,IntPtr w){
        int pid;
        if(w==IntPtr.Zero||GetWindowThreadProcessId(w,out pid)==0||pid<=4)return null;
        Process p=null;
        try{
            p=Process.GetProcessById(pid);
            var same=ClassicRemote.Active(p.MainModule.FileName,pid,p.StartTime.ToUniversalTime().Ticks);
            if(same!=null&&same.id==g.id)return p;
        }catch{}
        if(p!=null)p.Dispose();return null;
    }
    void Notice(string text){
        Part<System.Windows.Controls.Button>("Notifications").Tag=true;
        log.Add(text);if(log.Count>40)log.RemoveAt(0);
        Announce(text);
    }
    async void LoadSplash(Game g,int ticket){
        try{
            var art=await Task.Run(()=>new{photo=ClassicArt.Get(g,"background"),logo=ClassicArt.Get(g,"logo"),box=ClassicArt.Get(g,"cover")});
            if(!disposed)launch.Art(ticket,art.box,art.logo,art.photo);
        }catch{}
    }
    internal static bool ReturnAllowed(long absent,string name,bool desktop){
        if(absent<0||absent>3900)return false;
        return desktop||new[]{"steam","steamwebhelper","galaxyclient","epicgameslauncher","gamingapp"}.Contains(name);
    }
    internal static bool ShouldRestore(long absent,IntPtr foreground){
        if(foreground==IntPtr.Zero)return ReturnAllowed(absent,"",true);
        int pid;
        if(GetWindowThreadProcessId(foreground,out pid)==0||pid<=0)return false;
        using(var owner=Process.GetProcessById(pid)){
            string name=owner.ProcessName.ToLowerInvariant();
            return ReturnAllowed(absent,name,name=="explorer"&&IsDesktop(foreground));
        }
    }
    int restoreGeneration189;
    async void RestoreAfterGame(long absent){
        int generation=++restoreGeneration189;
        try{
            var window=W.Window.GetWindow(surface);
            if(window==null||disposed||!window.IsVisible)return;
            var handle=new System.Windows.Interop.WindowInteropHelper(window).Handle;
            await Luz.FollowLibrary189(handle,absent,Luz.InputStamp189(),
                ()=>!disposed&&!shuttingDown&&window.IsVisible&&generation==restoreGeneration189&&
                    playing179==null&&!launch.Active&&(overlayOwns179==null||!overlayOwns179()),
                ()=>{
                    if(window.WindowState==W.WindowState.Minimized)window.WindowState=W.WindowState.Maximized;
                    window.Activate();
                });
        }catch{}
    }
    async void Dispatch(Game g,string action){
        if(test||disposed||g==null||!all.Contains(g))return;
        if(action=="xbox-confirmed"||action=="install-confirmed"){
            installs.Confirmed(g,action=="xbox-confirmed");Motion();return;
        }
        if(action!="play"||g.start==null||pending){Return();return;}
        await RunSession(g,()=>ClassicRemote.Launch(g),GetForegroundWindow,RestoreAfterGame);
    }
    async Task RunSession(Game g,Func<string> start,Func<IntPtr> foreground,Action<long> restore){
        ++restoreGeneration189;
        pending=true;music.SetActive(false);sky.SetActive(false);
        int ticket=launch.Show(g,Cover(g));
        if(!test)LoadSplash(g,ticket);
        try{
            Notice("Abriendo "+g.name);
            ClassicSaves.Session saves=null;
            string protection=test?"":await Task.Run(()=>ClassicSaves.Prepare(g,out saves));
            if(disposed)return;
            if(!String.IsNullOrEmpty(protection)){Notice(protection);launch.Fail(ticket,protection);return;}
            string reason=await Task.Run(start);
            if(disposed)return;
            if(!String.IsNullOrEmpty(reason)){Notice(reason);launch.Fail(ticket,reason);return;}
            var wait=Stopwatch.StartNew();long backgroundAt=1800;
            while(!disposed&&wait.Elapsed.TotalSeconds<(test?12:180)){
                await Task.Delay(430);if(disposed)return;
                var actual=foreground();
                var matched=await Task.Run(()=>Match(g,actual));
                bool direct=matched!=null;
                // A title may start behind the store or already minimized.
                // Avoid polling every process at controller frame frequency.
                if(!disposed&&!direct&&wait.ElapsedMilliseconds>=backgroundAt){
                    backgroundAt=wait.ElapsedMilliseconds+3000;
                    var background=await Task.Run(()=>FindSession181(new[]{g}));
                    if(!disposed&&background!=null&&background.Matches()){
                        actual=background.window;
                        matched=Match(g,actual);
                    }
                }
                using(var p=matched){
                    if(disposed)return;
                    if(p==null){
                        string failed=ClassicRemote.Failure(g);
                        if(failed!=""){Notice(failed);launch.Fail(ticket,failed);return;}
                        continue;
                    }
                    var session=new Playing179(g,actual,p.Id,p.StartTime.ToUniversalTime().Ticks);
                    launch.Success(ticket);
                    await Track181(session,p,foreground,restore,direct);
                    if(disposed)return;
                    if(saves!=null&&p.HasExited){
                        var result=await Task.Run(()=>saves.Finish());
                        if(!disposed&&!String.IsNullOrEmpty(result))Notice(result);
                    }
                    return;
                }
            }
            if(!disposed){
                string message="No se confirmó el proceso del juego. Se conservó el historial.";
                launch.Fail(ticket,message);Notice(message);
            }
        }catch{if(!disposed){launch.Fail(ticket,"Comprueba el juego y su tienda.");Notice("Comprueba el juego y su tienda.");}}
        finally{Detach179();EndContext();pending=false;if(!disposed)Return();}
    }
    async Task Track181(Playing179 session,Process p,Func<IntPtr> foreground,Action<long> restore,bool seenInFront){
        var g=session.game;
        var wait=Stopwatch.StartNew();
        long lastGameFocus=seenInFront||foreground()==session.window?0:-1;
        long recentClose=-1;
        playing179=session;ActiveButton179();Observed(g.id);
        if(onRunning!=null)onRunning(g,p.Id,session.born);
        PrepareGame(g,p.Id,session.born);
        if(!test)ClassicCommunity.Session(g.name);
        if(onRunning==null)lease=new GamePower(PowerMode(g));
        try{
            while(!disposed&&!p.HasExited){
                await Task.Delay(580);
                if(disposed)break;
                UpdateElapsed(false);
                int front;
                var handle=foreground();
                if(GetWindowThreadProcessId(handle,out front)!=0&&front==p.Id){
                    lastGameFocus=wait.ElapsedMilliseconds;
                    if(playing179!=null&&playing179.window!=handle&&!playing179.Matches()){
                        var candidate=new Playing179(g,handle,p.Id,session.born);
                        if(candidate.Matches()){Detach179();playing179=candidate;ActiveButton179();}
                    }
                }
            }
            if(playing179!=null)recentClose=playing179.SinceClose181;
        }finally{Detach179();if(lease!=null)lease.Dispose();lease=null;EndContext();}
        if(disposed)return;
        if(groups[group]=="Recientes")Category(group);
        long absence=lastGameFocus<0?-1:wait.ElapsedMilliseconds-lastGameFocus;
        if(recentClose>=0&&(absence<0||recentClose<absence))absence=recentClose;
        restore(absence);
    }
}
