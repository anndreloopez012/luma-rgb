using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

// Windows CCD, the same topology choices as Win+P. Only an explicit user
// selection calls SDC_APPLY. No command strings, custom resolutions or drivers.
internal static class Projection159 {
    internal sealed class State {
        internal int connected,active,mode=-1;
        internal bool[] available=new bool[4];
        internal string summary="Pantallas no disponibles";
    }
    static readonly string[] Names={"Solo PC","Duplicar","Extender","Solo segunda pantalla"};
    const uint All=1,Active=2,Database=4,Supplied=32,Validate=64,Apply=128,Save=512;
    const int Duration=15;
    // LUID has 4-byte alignment even on x64. Preserve the 48-byte mode union
    // byte for byte to restore the original refresh, dimensions and position.
    [StructLayout(LayoutKind.Sequential,Pack=4)]
    internal struct Path {
        internal long adapter;
        internal uint source,sourceMode,sourceStatus;
        internal long gpu;
        internal uint target,targetMode,technology,rotation,scaling,numerator,denominator,scan,available,status,flags;
        internal bool Internal {get{return technology==6||technology==11||technology==13||technology==0x80000000;}}
    }
    [StructLayout(LayoutKind.Sequential,Pack=4)]
    internal struct Mode {
        internal uint type,id;
        internal long adapter,data0,data1,data2,data3,data4,data5;
    }
    internal sealed class Config {
        internal Path[] paths;
        internal Mode[] modes;
        internal Config saved;
        internal int topology;
        internal bool SameTargets(Config other){
            return other!=null&&paths.Length==other.paths.Length&&paths.All(a=>other.paths.Any(b=>a.gpu==b.gpu&&a.target==b.target));
        }
        internal bool Same(Config other){
            if(!SameTargets(other))return false;
            foreach(var a in paths){
                var b=other.paths.First(k=>k.gpu==a.gpu&&k.target==a.target);
                if(a.adapter!=b.adapter||a.source!=b.source||a.rotation!=b.rotation||a.scaling!=b.scaling||
                    (ulong)a.numerator*b.denominator!=(ulong)b.numerator*a.denominator||
                    a.sourceMode>=modes.Length||b.sourceMode>=other.modes.Length||
                    !SameSource(modes[a.sourceMode],other.modes[b.sourceMode]))return false;
            }
            return true;
        }
        static bool SameSource(Mode a,Mode b){
            // DISPLAYCONFIG_SOURCE_MODE is smaller than its union. Unused
            // tail bytes are not meaningful and can vary with a driver.
            return a.type==b.type&&a.data0==b.data0&&a.data1==b.data1&&(uint)a.data2==(uint)b.data2;
        }
    }
    [DllImport("user32.dll")]static extern int GetDisplayConfigBufferSizes(uint flags,out uint paths,out uint modes);
    [DllImport("user32.dll")]static extern int QueryDisplayConfig(uint flags,ref uint count,[Out] Path[] paths,
        ref uint size,[Out] Mode[] modes,IntPtr topology);
    [DllImport("user32.dll",EntryPoint="QueryDisplayConfig")]static extern int QuerySaved(uint flags,ref uint count,
        [Out] Path[] paths,ref uint size,[Out] Mode[] modes,out int topology);
    [DllImport("user32.dll")]static extern int SetDisplayConfig(int count,[In] Path[] paths,int size,[In] Mode[] modes,uint flags);
    static Config Query(uint flags){
        for(int attempt=0;attempt<4;attempt++){
            uint count,size;
            if(GetDisplayConfigBufferSizes(flags,out count,out size)!=0||count==0||count>8192||size>16384)return null;
            var paths=new Path[count];
            var modes=new Mode[Math.Max(1u,size)];
            int topology=0;
            int error=flags==Database?QuerySaved(flags,ref count,paths,ref size,modes,out topology):
                QueryDisplayConfig(flags,ref count,paths,ref size,modes,IntPtr.Zero);
            if(error==122)continue; // Hot-plug between sizing and retrieval.
            if(error!=0||count==0||count>paths.Length||size>modes.Length)return null;
            Array.Resize(ref paths,(int)count);
            Array.Resize(ref modes,(int)size);
            return new Config{paths=paths,modes=modes,topology=topology};
        }
        return null;
    }
    static int ModeIndex(int topology){
        return topology==1?0:topology==2?1:topology==4?2:topology==8?3:-1;
    }
    internal static State Describe(Config current,Config all,Config saved,Func<int,bool> supported){
        var result=new State();
        if(current==null||all==null||current.paths.Length==0||current.paths.Any(p=>p.available==0))return result;
        var targets=all.paths.Where(p=>p.available!=0).GroupBy(p=>new {p.gpu,p.target}).Select(g=>g.First()).ToArray();
        if(current.paths.Any(a=>!targets.Any(b=>a.gpu==b.gpu&&a.target==b.target)))return result;
        result.connected=targets.Length;
        result.active=current.paths.Length;
        var sources=current.paths.GroupBy(p=>new {p.adapter,p.source}).Count();
        if(result.active>1)result.mode=sources==1?1:sources==result.active?2:-1;
        else if(result.connected==1||current.paths[0].Internal)result.mode=0;
        else if(targets.Any(p=>p.Internal))result.mode=3;
        else if(current.SameTargets(saved)){
            int mode=ModeIndex(saved.topology);
            if(mode==0||mode==3)result.mode=mode;
        }
        result.summary=result.connected==1?"1 pantalla conectada":
            (result.mode<0?result.active+" activas":Names[result.mode])+" · "+result.connected+" pantallas";
        if(result.connected>=2){
            for(int i=0;i<4;i++)result.available[i]=i==result.mode||supported(i);
        }
        return result;
    }
    static bool Submit(Config c,uint flags){
        return c!=null&&c.paths.Length>0&&c.modes.Length>0&&
            SetDisplayConfig(c.paths.Length,c.paths,c.modes.Length,c.modes,Supplied|flags)==0;
    }
    static State Inspect(Config current){
        var all=Query(All);
        var saved=Query(Database);
        if(current!=null)current.saved=saved;
        bool reversible=Submit(current,Validate);
        return Describe(current,all,saved,i=>reversible&&SetDisplayConfig(0,null,0,null,Validate|(1u<<i))==0);
    }
    static bool Restore(Config original){
        // A game can run in a temporary resolution. Do not persist that
        // temporary mode when the user dismisses the projection preview.
        if(original.saved!=null){
            var now=Query(Database);
            if(now!=null&&!original.saved.Same(now)&&Submit(original.saved,Validate))
                Submit(original.saved,Apply|Save);
        }
        return Submit(original,Apply);
    }
    internal static State Read(){
        try{return Inspect(Query(Active));}catch{return new State();}
    }
    // A watchdog independent of the UI thread covers lost focus, unplugging
    // the controller, or a sheet that never manages to show its confirmation.
    internal sealed class Session {
        readonly object gate=new object();
        readonly Func<Config> read;
        readonly Func<Config,State> inspect;
        readonly Func<int,bool> apply;
        readonly Func<Config,bool> restore,save;
        readonly Func<long> millis;
        readonly bool auto;
        sealed class PendingChange {
            internal Config before,after;
            internal long deadline;
            internal Timer timer;
        }
        volatile PendingChange pending;
        internal volatile string Last="";
        internal Session(Func<Config> read,Func<Config,State> inspect,Func<int,bool> apply,
            Func<Config,bool> restore,Func<Config,bool> save,Func<long> millis,bool auto){
            this.read=read;this.inspect=inspect;this.apply=apply;
            this.restore=restore;this.save=save;this.millis=millis;this.auto=auto;
        }
        internal bool Pending {get{return pending!=null;}}
        internal int Seconds {get{
            var p=pending;
            return p==null?0:(int)Math.Max(0,(p.deadline-millis()+999)/1000);
        }}
        internal string Begin(int mode){
            lock(gate){
                if(Pending)return "Confirma el cambio pendiente.";
                if(mode<0||mode>=4)return Last="Modo no disponible.";
                try{
                    var before=read();
                    var state=inspect(before);
                    if(before==null||state.connected==0)return Last="No se pudo consultar Windows.";
                    if(state.connected<2)return Last="Conecta otra pantalla.";
                    if(state.mode==mode)return Last="Ya está activo.";
                    if(!state.available[mode])return Last="Modo no compatible.";
                    var latest=read();
                    if(!before.Same(latest))return Last="Cambió la pantalla. Actualiza.";
                    if(!apply(mode))return Last="Windows rechazó el cambio.";
                    var change=new PendingChange{before=before,deadline=millis()+Duration*1000};
                    pending=change;
                    if(auto)change.timer=new Timer(o=>Timeout(change),null,Duration*1000,System.Threading.Timeout.Infinite);
                    var after=read();
                    if(after==null||before.Same(after)||inspect(after).mode!=mode)return Finish(false);
                    change.after=after;
                    return Last="¿Conservar este modo?";
                }catch{return Pending?Finish(false):Last="No se pudo cambiar de pantalla.";}
            }
        }
        void Timeout(PendingChange expected){
            lock(gate){if(expected==pending)Finish(false);}
        }
        internal string Finish(bool keep){
            lock(gate){
                var change=pending;
                if(change==null)return Last;
                try{
                    Config current=null;
                    try{current=read();}catch{}
                    if(current!=null&&change.after!=null&&!change.after.Same(current))
                        return Last="Windows cambió las pantallas.";
                    if(keep&&current!=null&&change.after!=null&&millis()<change.deadline){
                        try{if(save(current)&&current.Same(read()))return Last="Modo guardado.";}catch{}
                    }
                    if(restore(change.before)&&change.before.Same(read()))return Last="Modo anterior restaurado.";
                }catch{}
                finally{
                    if(change.timer!=null)change.timer.Dispose();
                    pending=null;
                }
                return Last="Revisa Pantalla en Windows.";
            }
        }
    }
    static readonly Session Screen=new Session(()=>Query(Active),Inspect,
        i=>SetDisplayConfig(0,null,0,null,Apply|(1u<<i))==0,
        Restore,c=>Submit(c,Apply|Save),
        ()=>(long)(Stopwatch.GetTimestamp()*(1000.0/Stopwatch.Frequency)),true);
    static Projection159(){
        AppDomain.CurrentDomain.ProcessExit+=delegate{if(Screen.Pending)Screen.Finish(false);};
    }
    internal static string Begin(int mode){return Screen.Begin(mode);}
    internal static string Confirm(){return Screen.Finish(true);}
    internal static string Cancel(){return Screen.Finish(false);}
    internal static bool Pending {get{return Screen.Pending;}}
    internal static int Seconds {get{return Screen.Seconds;}}
    internal static string Last {get{return Screen.Last;}}
    internal static string Cast(){
        if(Pending)return "Confirma el cambio pendiente.";
        try{
            using(Process.Start(new ProcessStartInfo("ms-settings-connectabledevices:devicediscovery"){UseShellExecute=true})){}
            return "Elige la pantalla en Windows.";
        }catch{
            try{
                using(Process.Start(new ProcessStartInfo("ms-settings:display"){UseShellExecute=true})){}
                return "Varias pantallas → Conectar";
            }catch{return "Abre Emitir con Windows + K.";}
        }
    }
}
