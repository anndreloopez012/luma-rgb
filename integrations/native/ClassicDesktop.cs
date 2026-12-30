using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Forms.Integration;
using System.Windows.Interop;
using System.Windows.Media;
using Game=NativeLibrary159.Entry;
using Order=Luz.NativeOrder159;

// Same UI thread as the WinForms tray and overlays. No second launcher process,
// global keyboard hook or command channel accepting a program or URL.
partial class Luz {
    string profileAlias161="";
    int profilePower161=-1;
    internal static int FallbackPower161(int rule,int fallback,bool running){
        return rule>=0||!running||fallback<0||fallback>2?rule:fallback;
    }
    sealed partial class WpfLibrary161 {
        readonly Window window;
        readonly ClassicHost host;
        internal bool IsDisposed{get;private set;}
        internal bool Visible{get{return !IsDisposed&&window.IsVisible;}}
        internal IntPtr Handle{get{return IsDisposed?IntPtr.Zero:new WindowInteropHelper(window).Handle;}}
        internal WpfLibrary161(Luz shell){
            try{ClassicArchive.Load();}catch{shell.Hint154("Archivo de portadas ilegible. Se conserva la copia original.");}
            host=new ClassicHost(false){bridge=shell.GetPads62};
            host.overlayOwns179=()=>shell.sheet154!=null||shell.wide154!=null||shell.changing156;
            window=host.MakeWindow();
            ElementHost.EnableModelessKeyboardInterop(window);
            host.hubFeed=new HubFeed173(s=>nativeShelf160=s);
            host.onShelf=(games,order)=>{
                shell.nativeList159=games.Where(g=>g.start!=null).ToArray();
                host.hubFeed.Shelf(games,order,host.HubSeat);
            };
            host.onRunning=(game,pid,birth)=>{
                shell.profilePower161=pid>0?host.PowerMode(game):-1;
                shell.nativePid159=pid;shell.nativeBirth159=birth;
                shell.nativeGame159=pid>0?ConsoleLibrary80.Key(game.guid):"";
                shell.profileAlias161=pid>0?ConsoleLibrary80.Key(ClassicArchive.ProfileId(game)):"";
                shell.nativeRequest159="";shell.scan115=shell.next115=0;
            };
            host.openSaves=game=>{
                Guid id;Guid.TryParse(ClassicSaves.ConfigureId(game),out id);
                shell.BeginInvoke((Action)(()=>{if(!shell.stopSheet154)shell.RunModule110("Saves110",id);}));
            };
            host.openSide=right=>shell.BeginInvoke((Action)(()=>{if(!shell.stopSheet154)shell.Panel154(right);}));
            window.Closed+=delegate{IsDisposed=true;};
        }
        internal void Show(){window.Show();}
        internal void Close(){host.shuttingDown=true;window.Close();}
        internal void Go160(string name){host.FromHub(name,null);}
        internal bool Queue161(string id,bool install){return host.FromHub(install?"Review":"Play",id);}
        internal bool Stream161(Guid key){return host.FromHub("Stream",key.ToString("D"));}
        // The WPF session owns timing. Do not book a second copy on tray ticks.
        internal void Time160(bool end){host.UpdateElapsed(end);}
        internal void Played159(string id){host.Observed(id);}
    }
    internal static ConsoleLibrary80.Catalog SharedShelf(Game[] games,Order order){
        return Shelf160(games.Where(g=>(!ClassicArchive.Info(g)||ClassicHost.OfflineConsole189(g))&&!ClassicRemote.Streamed(g)),order);
    }
    static readonly string StreamEvent="Local\\Luma.Library161.Stream.";
    EventWaitHandle streamEvent161;
    RegisteredWaitHandle streamWait161;
    static bool StreamKey161(string[] args,out Guid key){
        key=Guid.Empty;
        return args.Length==2&&args[0]=="--stream-game"&&Guid.TryParseExact(args[1],"D",out key)&&key!=Guid.Empty;
    }
    static void SendStream161(Guid key){
        if(!ClassicRemote.Published(key))return;
        bool first;
        using(var receipt=new EventWaitHandle(false,EventResetMode.AutoReset,StreamEvent+key.ToString("N"),out first)){
            if(!first)return;
            for(int attempt=0;attempt<12;attempt++){
                if(SendPanel154(StreamEvent+"Review")){receipt.WaitOne(7000);return;}
                Thread.Sleep(200);
            }
        }
    }
    void ReceiveStream161(){
        if(stopSheet154||IsDisposed||nativePid159>0)return;
        var candidates=nativeList159;
        foreach(var game in candidates){
            Guid id;
            if(game.source=="Local"||ClassicRemote.Streamed(game)||!Guid.TryParseExact(game.guid,"D",out id))continue;
            EventWaitHandle ack;
            if(!EventWaitHandle.TryOpenExisting(StreamEvent+id.ToString("N"),System.Security.AccessControl.EventWaitHandleRights.Modify,out ack))continue;
            using(ack){
                if(!ClassicRemote.Published(id))continue;
                OpenNative159();
                if(HasNative159&&native159.Stream161(id))ack.Set();
            }
            return;
        }
    }
    void BeginStream161(Guid key){
        streamEvent161=new EventWaitHandle(false,EventResetMode.AutoReset,StreamEvent+"Review");
        streamWait161=ThreadPool.RegisterWaitForSingleObject(streamEvent161,delegate{
            try{BeginInvoke((Action)ReceiveStream161);}catch(InvalidOperationException){}
        },null,Timeout.Infinite,false);
        if(key!=Guid.Empty)BeginInvoke((Action)delegate{
            if(!stopSheet154&&ClassicRemote.Published(key)){OpenNative159();if(HasNative159)native159.Stream161(key);}
        });
    }
    void EndStream161(){
        if(streamWait161!=null)streamWait161.Unregister(null);
        if(streamEvent161!=null)streamEvent161.Dispose();
    }
}

internal sealed partial class ClassicHost {
    internal Action<Game[],Order> onShelf;
    internal Action<Game,int,long> onRunning;
    internal Action<Game> openSaves;
    internal Action<bool> openSide;
    void Side(bool right){
        if(openSide!=null)openSide(right);
        else Tools(right?"quick":"menu");
    }
    internal bool shuttingDown;
    internal int HubSeat{get{return player;}}
    bool bound;
    string nextPage="",nextId;
    internal Window MakeWindow(){
        var win=new Window{Title="Luma · Biblioteca",WindowStyle=WindowStyle.None,WindowState=WindowState.Maximized,
            Background=Brushes.Black,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterScreen};
        win.Content=Canvas();Mount(win);return win;
    }
    void Publish(){
        if(!test&&!disposed&&bound)OverlayPlayer177(player);
        if(disposed||!bound||onShelf==null)return;
        onShelf(all,order);
    }
    void Ready(Playing179 resume=null){
        bound=true;Publish();
        // Claim a verified match before dispatching a queued mobile launch.
        if(resume!=null)Follow181(resume);
        if(nextPage=="")return;
        var page=nextPage;var id=nextId;
        nextPage="";nextId=null;FromHub(page,id);
    }
    internal bool FromHub(string page,string id){
        if(disposed||page==null)return false;
        bool request=page=="Play"||page=="Review"||page=="Stream";
        if(request&&(pending||timed!=""||String.IsNullOrEmpty(id)))return false;
        if(!request&&page!="Console"&&page!="Home"&&page!="Library"&&page!="Search"&&page!="Downloads"&&
            page!="Profile"&&page!="Music"&&page!="Orbit"&&page!="Store"&&page!="Friends")return false;
        if(!bound){
            // Never replay an old launch over another request.
            if(nextPage!="")return false;
            nextPage=page;nextId=id;return true;
        }
        if(request){
            Game game=ResolveIntent(all,id,page);
            if(game==null){Announce("La selección ha cambiado. Vuelve a elegir el título.");return false;}
            if(details.Active||anyPanel||launch.Active||grid.Typing){Announce("Cierra el panel abierto antes de continuar.");return false;}
            if(page=="Stream"&&!ClassicRemote.Published(Guid.Parse(game.guid)))return false;
            StopIntro();
            Pick(game,OfflineConsole189(game)?"details":page=="Review"?"install":"play");
            return true;
        }
        if(installs.Active||launch.Active)return false;
        StopIntro();
        HideTools();grid.Close();details.Close();store.Close();
        music.Close();
        target=null;
        switch(page){
            case "Console":Tools("menu");break;
            case "Home":Category(0);break;
            case "Library":case "Search":OpenGrid(Collection("Todos"),0,"Todos",page=="Search");break;
            case "Downloads":Tools("downloads");break;
            case "Profile":Tools("players");break;
            case "Music":Tools("music");break;
            case "Orbit":Tools("quick");MoveTool(sceneRow);break;
            case "Store":Tools("store");break;
            case "Friends":Pick(chosen,"friends");break;
            default:return false;
        }
        Motion();return true;
    }
    internal static Game ResolveIntent(Game[] games,string id,string action){
        if(String.IsNullOrEmpty(id)||action!="Play"&&action!="Review"&&action!="Stream")return null;
        var matches=games.Where(x=>x!=null&&(action=="Stream"?x.guid:x.id)==id).Take(2).ToArray();
        if(matches.Length!=1)return null;
        var g=matches[0];
        if(OfflineConsole189(g))return action=="Review"?g:null;
        return g.source=="Local"||ClassicRemote.Streamed(g)||ClassicArchive.Info(g)||(g.start==null)!=(action=="Review")?null:g;
    }
    internal static string CardFile(Game game){
        string file=ClassicArchive.Art(game);
        return !String.IsNullOrEmpty(file)&&NativeLibrary159.LocalFile(file,8<<20)?file:NativeStores160.ResolveImage(game.cover);
    }
    sealed class Context {
        internal string id,guid;
        internal int session179=Volatile.Read(ref activity);
        internal int seat=overlaySeat177;
        internal NativeCommunity160.Result local177;
        internal Luz.GameData156 sheet;
        internal long seconds,birth,updated;
        internal int process,revision;
        internal bool Matches(Game game,Luz.GameData156 data){
            return seat==overlaySeat177&&session179==Volatile.Read(ref activity)&&
                game!=null&&data!=null&&id==game.id&&guid==game.guid&&guid==data.id&&
                process>4&&process==data.pid&&birth>0&&birth==data.born;
        }
    }
    static volatile Context running,external;
    static volatile int overlaySeat177=-1;
    static void OverlayPlayer177(int seat){
        if(overlaySeat177==seat)return;
        Interlocked.Increment(ref activity);
        overlaySeat177=seat;external=running=null;
    }
    static int activity,overlayRevision;
    static Context LoadContext(Game game,int pid,long birth,long seconds,int seat,NativeCommunity160.Result local){
        var data=new Context{id=game.id,guid=game.guid,process=pid,birth=birth,seconds=seconds,
            seat=seat,local177=local,
            revision=Interlocked.Increment(ref overlayRevision),updated=Stopwatch.GetTimestamp()};
        // Local provider snapshots are independent. A missing client must
        // not hide the other parts of the game sheet.
        string description="";
        NativeCommunity160.Result badges=null;
        try{description=ClassicMetadata.Read(game).description;}catch{}
        try{badges=seat==0?ClassicCommunity.Awards(game):local;}catch{}
        data.sheet=Luz.GameData156.FromNative161(game,pid,birth,false);
        if(data.sheet!=null)data.sheet.Apply161(game,description,badges,seconds,data.revision);
        return data;
    }
    async void PrepareGame(Game game,int pid,long birth){
        int ticket=Interlocked.Increment(ref activity);
        external=null;
        if(hubFeed!=null)hubFeed.Started(game,pid,birth,player);
        if(test)return;
        try{
            long time;order.played160.TryGetValue(game.id,out time);
            Luz.History159 old;
            if(order.history.TryGetValue(game.id,out old))time+=old.seconds;
            int seat=player;
            var local=seat==0?null:ClassicCommunity.LocalProgress177(game,order);
            var pendingContext=new Context{id=game.id,guid=game.guid,process=pid,birth=birth,seconds=time,seat=seat,local177=local,
                updated=Stopwatch.GetTimestamp(),revision=Interlocked.Increment(ref overlayRevision)};
            running=pendingContext;
            var data=await Task.Run(()=>LoadContext(game,pid,birth,time,seat,local));
            if(ticket==activity&&!disposed&&running==pendingContext)running=data;
        }catch{}
    }
    static Context ForProcess(Game game,Luz.GameData156 data){
        var primary=running;
        var latest=external;
        if(primary!=null&&!primary.Matches(game,data))primary=null;
        return latest!=null&&latest.Matches(game,data)&&(primary==null||latest.updated>primary.updated)?latest:primary;
    }
    internal static void Decorate(Game game,Luz.GameData156 data){
        var ctx=ForProcess(game,data);
        if(ctx==null)return;
        if(ctx.sheet==null)data.Apply161(game,"",null,ctx.seconds,ctx.revision);
        else data.UseSheet161(ctx.sheet);
    }
    // Refresh from disk only when the overlay is visible. A controller
    // profile lookup alone never starts a background scan.
    static int refreshingOverlay;
    // Checking only the previous Context is insufficient if a background
    // refresh began before the first sheet and also finishes with no sheet.
    static bool CommitOverlay179(Game game,Luz.GameData156 data,Context prior,Context next,int session){
        if(session!=Volatile.Read(ref activity)||next==null||!next.Matches(game,data)||ForProcess(game,data)!=prior)return false;
        external=next;return true;
    }
    internal static void RefreshOverlay(Game game,Luz.GameData156 data){
        if(game==null||data==null||data.id!=game.guid)return;
        int session=Volatile.Read(ref activity);
        int seat=overlaySeat177;
        var prior=ForProcess(game,data);
        if(prior!=null&&Stopwatch.GetTimestamp()-prior.updated<15L*Stopwatch.Frequency)return;
        if(Interlocked.CompareExchange(ref refreshingOverlay,1,0)!=0)return;
        Task.Run(()=>{
            try{
                var latest=LoadContext(game,data.pid,data.born,prior==null?-1:prior.seconds,seat,prior==null?null:prior.local177);
                if(latest.sheet!=null&&prior!=null&&latest.sheet.SameSheet161(prior.sheet))latest.sheet=prior.sheet;
                // An asynchronous refresh cannot take ownership of a
                // session that has just ended or switched to another game.
                CommitOverlay179(game,data,prior,latest,session);
            }catch{}finally{Interlocked.Exchange(ref refreshingOverlay,0);}
        });
    }
    string timed="";
    Stopwatch elapsed;
    long credited;
    bool observedSession;
    internal void Observed(string id){
        if(timed==id||!all.Any(g=>g.id==id))return;
        observedSession=true;timed=id;elapsed=Stopwatch.StartNew();credited=0;order.Push(id);Save();Cards();
    }
    internal void UpdateElapsed(bool finish){
        if(elapsed==null)return;
        long now=(long)elapsed.Elapsed.TotalSeconds;
        if(now>credited&&(finish||now-credited>=60)){
            long prior;order.played160.TryGetValue(timed,out prior);
            order.played160[timed]=Math.Min(3155760000L,prior+(now-credited));
            credited=now;Save();
        }
        if(finish){
            // Both the native launcher and the tray can observe the exit first.
            string finished=timed;
            elapsed=null;timed="";
            if(!test&&!disposed)RefreshAfterPlay(finished);
        }
    }
    void EndContext(){
        Interlocked.Increment(ref activity);
        external=running=null;
        if(observedSession){
            // The tray may have already booked the last second. Presence and
            // the process alias still need to detach exactly once.
            observedSession=false;
            UpdateElapsed(true);
            if(hubFeed!=null)hubFeed.Stopped179(player);
            if(onRunning!=null)onRunning(null,0,0);
            if(!test)ClassicCommunity.Session("");
        }
    }
}
