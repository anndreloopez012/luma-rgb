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
    static string SchemeFile(Game g){return Path.Combine(Home,"power-"+NativeLibrary159.NativeHash(g.id)+".txt");}
    int PowerMode(Game g){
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
    static Process Match(Game g){
        int pid;var w=GetForegroundWindow();
        if(w==IntPtr.Zero||GetWindowThreadProcessId(w,out pid)==0||pid<=4)return null;
        Process p=null;
        try{
            p=Process.GetProcessById(pid);
            var same=NativeLibrary159.Active(p.MainModule.FileName,pid,p.StartTime.ToUniversalTime().Ticks);
            if(same!=null&&same.id==g.id)return p;
        }catch{}
        if(p!=null)p.Dispose();return null;
    }
    void Notice(string text){
        log.Add(text);if(log.Count>40)log.RemoveAt(0);
        Announce(text);
    }
    async void LoadSplash(Game g,int ticket){
        try{
            var art=await Task.Run(()=>new{photo=ClassicArt.Get(g,"background"),logo=ClassicArt.Get(g,"logo"),box=ClassicArt.Get(g,"cover")});
            if(!disposed)launch.Art(ticket,art.box,art.logo,art.photo);
        }catch{}
    }
    readonly System.Collections.Generic.HashSet<string> installing=new System.Collections.Generic.HashSet<string>();
    async void Dispatch(Game g,string action){
        if(test||disposed||g==null||!all.Contains(g))return;
        if(action=="xbox-confirmed"||action=="install-confirmed"){
            if(!installing.Add(g.id)){Notice("Hay una solicitud en curso para "+g.name);Return();return;}
            try{
                Notice("Solicitud de instalación · "+g.name);
                string status=await Task.Run(()=>action=="xbox-confirmed"?NativeStores160.DownloadXbox(g):NativeStores160.Install(g));
                if(disposed)return;
                Notice(!String.IsNullOrEmpty(status)?status:"Solicitud enviada a "+g.source);
                if(String.IsNullOrEmpty(status)){
                    for(int n=0;n<30&&!disposed;n++){
                        await Task.Delay(n==0?3000:30000);
                        if(disposed)return;
                        bool ready=await Task.Run(()=>NativeLibrary159.Read().Any(v=>v.id==g.id));
                        if(!disposed&&ready){Refresh();break;}
                    }
                }
            }catch{if(!disposed)Notice("No se pudo confirmar la instalación.");}
            finally{installing.Remove(g.id);if(!disposed)Return();}
            return;
        }
        if(action!="play"||g.start==null||pending){Return();return;}
        pending=true;music.SetActive(false);sky.SetActive(false);
        int ticket=launch.Show(g,Cover(g));
        LoadSplash(g,ticket);
        try{
            Notice("Abriendo "+g.name);
            string reason=await Task.Run(()=>NativeLibrary159.Launch(g));
            if(disposed)return;
            if(!String.IsNullOrEmpty(reason)){Notice(reason);launch.Fail(ticket,reason);return;}
            var wait=Stopwatch.StartNew();
            while(!disposed&&wait.Elapsed.TotalMinutes<3){
                await Task.Delay(430);if(disposed)return;
                using(var p=await Task.Run(()=>Match(g))){
                    if(disposed)return;
                    if(p==null)continue;
                    launch.Success(ticket);order.Push(g.id);Save();Cards();
                    var watch=Stopwatch.StartNew();
                    lease=new GamePower(PowerMode(g));
                    try{
                        while(!disposed&&!p.HasExited)await Task.Delay(580);
                        long seconds;order.played160.TryGetValue(g.id,out seconds);
                        order.played160[g.id]=seconds+(long)watch.Elapsed.TotalSeconds;Save();
                    }finally{lease.Dispose();lease=null;}
                    if(disposed)return;
                    if(groups[group]=="Recientes")Category(group);
                    int current;
                    GetWindowThreadProcessId(GetForegroundWindow(),out current);
                    string name="";
                    try{using(var fg=Process.GetProcessById(current))name=fg.ProcessName.ToLowerInvariant();}catch{}
                    if(current==0||new[]{"steam","steamwebhelper","galaxyclient","epicgameslauncher","gamingapp"}.Contains(name))
                        W.Window.GetWindow(surface).Activate();
                    return;
                }
            }
            if(!disposed){
                string message="No se confirmó el proceso del juego. Se conservó el historial.";
                launch.Fail(ticket,message);Notice(message);
            }
        }catch{if(!disposed){launch.Fail(ticket,"Comprueba el juego y su tienda.");Notice("Comprueba el juego y su tienda.");}}
        finally{pending=false;if(!disposed)Return();}
    }
}
