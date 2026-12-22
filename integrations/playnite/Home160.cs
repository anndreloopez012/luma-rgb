using System;
using System.Linq;
using System.Collections.Generic;
using System.IO.MemoryMappedFiles;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Playnite.SDK;
using Playnite.SDK.Models;

public sealed partial class LumaCollections {
    bool LowPower160 {get{return roster120!=null&&roster120.Current.lean160;}}
    void Display160(){
        if(!artActive||!running)return;
        ApplySky120();
        UpdateLamp120();
        SchedulePreview120();
    }
    // A short original tick with a zero-amplitude envelope at each boundary.
    // Playback is opt-in, follows Playnite's mixer settings, and never records.
    internal static byte[] Tap160(double volume,bool select){
        if(!(volume>0&&volume<=1))return null;
        const int hz=22050;
        int n=select?2050:1160;
        using(var stream=new System.IO.MemoryStream())
        using(var w=new System.IO.BinaryWriter(stream)){
            w.Write(0x46464952);w.Write(36+n*2);w.Write(0x45564157);
            w.Write(0x20746D66);w.Write(16);w.Write((short)1);w.Write((short)1);
            w.Write(hz);w.Write(hz*2);w.Write((short)2);w.Write((short)16);
            w.Write(0x61746164);w.Write(n*2);
            for(int i=0;i<n;i++){
                double a=i/(double)(n-1),phase=2*Math.PI*i/hz*(select?659.25:493.88);
                double y=Math.Sin(phase)+.29*Math.Sin(phase*1.5);
                w.Write((short)(volume*4100*y*Math.Min(1,a*12)*(1-a)*(1-a)));
            }
            return stream.ToArray();
        }
    }
    internal sealed class Home160 {
        internal const string Default="01234567";
        internal static readonly string[] Titles={"Continuar jugando","Mis favoritos","Jugar juntos","Por descubrir",
            "Instalados recientemente","Logros pendientes","Mis consolas","En streaming"};
        internal static readonly string[] Hues={"#70FFDE","#FFCF86","#8BD9FF","#CAAEFF","#80EAA7","#FFC076","#FEABB9","#86C9FF"};
        internal readonly int key;
        internal readonly List<Game70> games;
        internal Home160(int key,IEnumerable<Game70> games){this.key=key;this.games=games.ToList();}
        internal static void Repair(Player120 p){
            if(p.shelf160==null||p.shelf160.Length!=8||!p.shelf160.OrderBy(c=>c).SequenceEqual(Default))p.shelf160=Default;
            if(p.hidden160<0||p.hidden160>=255)p.hidden160=0;
        }
        internal static bool Toggle(Player120 p,int key){
            if(key<0||key>7||(p.hidden160^(1<<key))==255)return false;
            p.hidden160^=1<<key;return true;
        }
        internal static bool Reorder(Player120 p,int at,int by){
            if(Math.Abs((long)by)!=1||at<0||at>=8||at+by<0||at+by>=8)return false;
            var cells=p.shelf160.ToCharArray();
            char swap=cells[at];cells[at]=cells[at+by];cells[at+by]=swap;
            p.shelf160=new string(cells);return true;
        }
        internal static bool Ready(Game70 r){
            return r.installed&&!r.downloading&&(String.IsNullOrEmpty(r.emulation)||r.emulatorReady);
        }
        internal static List<Home160> Groups(List<Game70> rows,Player120 p,int pads,bool guest,bool remote){
            var groups=new List<Home160>();
            if(!remote)rows=rows.Where(g=>!g.remote110).ToList();
            if(guest){
                // Only title, image and launch metadata survive projection.
                rows=rows.Where(g=>Ready(g)&&!g.remote110).Select(g=>{
                    var copy=g.Copy120();
                    copy.favorite=false;copy.unlocked=copy.total=-1;copy.last=copy.installedAt160="";
                    copy.seconds=copy.plays=0;copy.state145=Progress145.Auto;
                    return copy;
                }).ToList();
            }
            int seats=Math.Max(2,pads);
            foreach(char ch in guest?"23":p.shelf160){
                int key=ch-'0';
                if(!guest&&(p.hidden160&(1<<key))!=0)continue;
                IEnumerable<Game70> list;
                switch(key){
                    case 0:list=Roster120.Continue(rows,p);break;
                    case 1:list=rows.Where(g=>g.favorite).OrderByDescending(Ready).ThenBy(g=>g.name);break;
                    case 2:list=rows.Where(g=>Ready(g)&&!g.remote110&&(g.couch160>=seats||g.couch160==1||g.mode145==Mode145.Couch&&g.couch160==0))
                        .OrderByDescending(g=>g.couch160>=seats).ThenBy(g=>g.name);break;
                    case 3:list=rows.Where(g=>!g.remote110&&Metadata145.Pending(g)).OrderByDescending(Ready).ThenBy(g=>g.name);break;
                    case 4:list=rows.Where(g=>!g.remote110&&g.installed&&!String.IsNullOrEmpty(g.installedAt160)).OrderByDescending(g=>g.installedAt160,StringComparer.Ordinal);break;
                    case 5:list=rows.Where(g=>g.total>0&&g.unlocked>=0&&g.unlocked<g.total).OrderBy(g=>g.total-g.unlocked).ThenBy(g=>g.name);break;
                    case 6:list=rows.Where(g=>!String.IsNullOrEmpty(g.emulation)).OrderBy(g=>g.platform).ThenBy(g=>g.name);break;
                    default:list=remote?rows.Where(g=>g.remote110).OrderByDescending(g=>g.last,StringComparer.Ordinal).ThenBy(g=>g.name):Enumerable.Empty<Game70>();break;
                }
                var group=new Home160(key,list);
                if(group.games.Count!=0)groups.Add(group);
            }
            return groups;
        }
        internal static int Seats(byte[] bytes){
            if(bytes==null||bytes.Length<2||bytes.Length>32756)return -1;
            try{
                var snapshot=JsonConvert.DeserializeObject<JObject>(new UTF8Encoding(false,true).GetString(bytes),
                    new JsonSerializerSettings{MaxDepth=10,TypeNameHandling=TypeNameHandling.None});
                var pads=snapshot==null?null:snapshot["pads"] as JArray;
                if(pads==null||pads.Count>64)return -1;
                var slots=new HashSet<int>();
                foreach(var pad in pads){
                    var item=pad as JObject;
                    if(item==null)return -1;
                    int id=(int?)item["player132"]??0;
                    // Playnite can receive the physical device while the virtual
                    // output is deliberately neutral. Count detected seats, never
                    // claim that a particular game has accepted an output.
                    if(id>=1&&id<=16&&(bool?)item["sdl"]==true)slots.Add(id);
                }
                return slots.Count;
            }catch{return -1;}
        }
        internal static int LiveSeats(){
            try{
                using(var link=MemoryMappedFile.OpenExisting(@"Local\Luma.Pads62",MemoryMappedFileRights.Read))
                using(var r=link.CreateViewAccessor(0,32768,MemoryMappedFileAccess.Read)){
                    for(int i=0;i<3;i++){
                        long tick=r.ReadInt64(0),now=DateTime.UtcNow.Ticks;
                        if(tick==0)continue;
                        int n=r.ReadInt32(8);
                        if(tick>now+10000000||tick<now-25000000||n<2||n>32756)break;
                        var data=new byte[n];
                        if(r.ReadArray(12,data,0,n)==n&&r.ReadInt64(0)==tick)return Seats(data);
                    }
                }
            }catch{}
            return -1;
        }
    }

    // A summary is scoped to a visible session, its profile and this process.
    // No new store query. Detached windows never request foreground or enter input.
    internal sealed class Result160 {
        internal Guid id;
        internal int player,initial=-1;
        internal ulong seconds;
        internal bool guest;
        internal int NewAwards(Game70 row){
            if(row==null||initial<0||row.unlocked<initial||row.total<row.unlocked)return -1;
            return row.unlocked-initial;
        }
    }
    readonly Dictionary<Guid,Result160> sessions160=new Dictionary<Guid,Result160>();
    Result160 result160;
    Guid guest160;
    int guestTick160;
    void GuestRequest160(Guid id){
        lock(sessions160){guest160=id;guestTick160=Environment.TickCount;}
    }
    void GuestCancel160(Game g){
        if(g!=null)lock(sessions160)if(g.Id==guest160)guest160=Guid.Empty;
    }
    int delivery160;
    volatile bool skipHome160;
    bool requestedHome160;
    internal static bool HomeRoute160(ApplicationMode mode,IEnumerable<string> args){
        if(mode!=ApplicationMode.Fullscreen)return false;
        // Both LumaInicio entry points use --startfullscreen --hidesplashscreen.
        // Playnite's URL handler, safe mode and explicit actions own their launch.
        foreach(var item in args){
            string option=(item??"").Trim().ToLowerInvariant();
            if(option.Contains("playnite:")||option.StartsWith("--exec")||option.StartsWith("--safestartup")||
                option.StartsWith("--start")&&option!="--startfullscreen"||option.StartsWith("--shutdown"))return false;
        }
        return true;
    }
    internal static bool HomeSurface160(System.Windows.Controls.Grid root,FrameworkElement intro=null){
        if(root==null||!root.IsVisible||!root.IsEnabled)return false;
        var view=root.Children.OfType<FrameworkElement>().FirstOrDefault(c=>c.Name=="PART_ViewHost");
        if(view==null||!view.IsVisible||!view.IsEnabled)return false;
        if(root.Children.OfType<FrameworkElement>().Any(c=>c!=view&&c!=intro&&c.IsVisible))return false;
        var library=FindElement(view,"PART_ListGameItems");
        return library!=null&&library.IsVisible&&library.IsEnabled&&FindElement(view,"LumaFriends")!=null;
    }
    bool IsHome160(bool allowInactive=false,bool startup=false){
        if(!running||!artActive||center!=null||banner!=null||launchGame!=Guid.Empty||active145!=null)return false;
        var root=ConsoleRoot();
        var window=root==null?null:Window.GetWindow(root);
        return window!=null&&(window.IsActive||allowInactive)&&window.IsEnabled&&(startup||intro160==null)&&
            HomeSurface160(root,intro160==null?null:intro160.layer)&&
            api.Database.IsOpen&&!api.Database.Games.Any(g=>g.IsRunning||g.IsLaunching);
    }
    internal static bool BackgroundHome162(bool enabled,bool otherDialog){
        // Never activate Playnite. The system shell may cover it for the whole
        // startup interval, including task view on Xbox full screen.
        return enabled&&!otherDialog;
    }
    internal static bool NavigationKey163(System.Windows.Input.Key key,string pad){
        // Playnite also routes Key.None for idle axes and focus restoration.
        // Only commands that can actually navigate the library are meaningful.
        if(key!=System.Windows.Input.Key.None)switch(key.ToString()){
            case "Up":case "Down":case "Left":case "Right":case "Enter":case "Return":
            case "Escape":case "Space":case "Back":case "PageUp":case "PageDown":
            case "Prior":case "Next":case "Tab":case "Home":case "End":case "X":case "Y":return true;
            default:return false;
        }
        switch(pad){
            case "A":case "B":case "X":case "Y":case "Start":case "Back":
            case "LeftStick":case "RightStick":case "LeftShoulder":case "RightShoulder":
            case "TriggerLeft":case "TriggerRight":
            case "DPadLeft":case "DPadRight":case "DPadUp":case "DPadDown":
            case "LeftStickLeft":case "LeftStickRight":case "LeftStickUp":case "LeftStickDown":
            case "RightStickLeft":case "RightStickRight":case "RightStickUp":case "RightStickDown":return true;
            default:return false;
        }
    }
    internal static bool CanCancelHome163(bool active,bool ready,bool intro,long elapsed){
        return active&&ready&&!intro&&elapsed>=650;
    }
    async void HomeOnStart160(){
        if(logger!=null)logger.Info("Luma · Inicio comprobando | perfil="+(roster120!=null)+
            " | automático="+(roster120!=null&&roster120.Current.start160)+" | omitido="+skipHome160);
        if(requestedHome160||skipHome160||roster120==null||!roster120.Current.start160||!artActive)return;
        requestedHome160=true;
        int player=roster120.active;
        Window observed=null;
        bool entered=false,opened=false;
        var age=System.Diagnostics.Stopwatch.StartNew();
        Func<bool> navigating=()=>CanCancelHome163(observed!=null&&observed.IsActive&&observed.IsEnabled,
            HomeSurface160(rootGrid),intro160!=null||SkippingIntro163,age.ElapsedMilliseconds);
        KeyEventHandler key=(s,e)=>{if(NavigationKey163(e.Key,Pad(e))&&navigating())entered=true;};
        MouseButtonEventHandler click=(s,e)=>{if(navigating())entered=true;};
        MouseWheelEventHandler wheel=(s,e)=>{if(e.Delta!=0&&navigating())entered=true;};
        Action detach=delegate{
            if(observed==null)return;
            observed.RemoveHandler(Keyboard.KeyDownEvent,key);
            observed.RemoveHandler(Mouse.MouseDownEvent,click);
            observed.RemoveHandler(Mouse.MouseWheelEvent,wheel);
        };
        long nextLog=2500;
        try{
            // The splash can be MainWindow, and an empty library has no focused
            // tile. Build home beneath the intro as soon as the surface exists.
            while(running&&artActive&&!entered&&!skipHome160&&age.ElapsedMilliseconds<20000){
                if(center!=null||launchGame!=Guid.Empty||active145!=null||roster120==null||
                    roster120.active!=player||!roster120.Current.start160||dispatcher.HasShutdownStarted)return;
                var root=ConsoleRoot();
                var current=root==null?null:Window.GetWindow(root);
                if(current!=observed){
                    detach();observed=current;
                    if(observed!=null){
                        observed.AddHandler(Keyboard.KeyDownEvent,key,true);
                        observed.AddHandler(Mouse.MouseDownEvent,click,true);
                        observed.AddHandler(Mouse.MouseWheelEvent,wheel,true);
                    }
                }
                bool background=observed!=null&&!observed.IsActive&&BackgroundHome162(
                    observed.IsEnabled,Application.Current.Windows.OfType<Window>().Any(w=>w!=observed&&w.IsActive));
                if(observed!=null&&(observed.IsActive||background)&&IsHome160(background,true)&&!skipHome160&&!entered){
                    // Check and show in the same dispatcher turn. A late import
                    // updates the open shelf without launching a second one.
                    skipHome160=true;
                    ShowCenter(null,15);
                    opened=center!=null;
                    if(opened&&logger!=null)logger.Info("Luma · Inicio automático | fondo="+background);
                    return;
                }
                if(age.ElapsedMilliseconds>=nextLog&&logger!=null){
                    nextLog+=7500;
                    logger.Info("Luma · Inicio esperando | ventana="+(observed!=null)+" | activa="+(observed!=null&&observed.IsActive)+
                        " | habilitada="+(observed!=null&&observed.IsEnabled)+" | intro="+(intro160!=null)+" | vista="+HomeSurface160(root,intro160==null?null:intro160.layer)+
                        " | paneles="+(root==null?"":String.Join(",",root.Children.OfType<FrameworkElement>().Where(c=>c.IsVisible).Select(c=>c.Name)))+
                        " | aviso="+(banner!=null)+" | base="+api.Database.IsOpen);
                }
                await Task.Delay(125);
            }
        }catch(Exception ex){if(logger!=null)logger.Warn("Luma · inicio "+ex.GetType().Name);}
        finally{
            detach();
            if(!opened&&logger!=null)logger.Info("Luma · Inicio omitido | interacción="+entered+" | otra solicitud="+skipHome160+
                " | juego="+(launchGame!=Guid.Empty||active145!=null)+" | ms="+age.ElapsedMilliseconds);
        }
    }
    void SessionStart160(Game g){
        if(!running||!artActive||g==null||g.Hidden||roster120==null||g.Id==Guid.Empty)return;
        lock(sessions160){
            delivery160++;
            bool guest=g.Id==guest160&&unchecked((uint)(Environment.TickCount-guestTick160))<180000;
            if(g.Id==guest160)guest160=Guid.Empty;
            if(!guest&&!roster120.Current.summary160)return;
            var shelf=shelf70;
            var row=shelf==null?null:shelf.games.FirstOrDefault(r=>r.id==g.Id.ToString("D"));
            sessions160[g.Id]=new Result160{id=g.Id,player=roster120.active,guest=guest,initial=row==null?-1:row.unlocked};
        }
    }
    void SessionEnd160(Game g,ulong elapsed){
        if(g==null||!running||!artActive||dispatcher==null||dispatcher.HasShutdownStarted)return;
        Result160 report;int ticket;
        lock(sessions160){
            if(!sessions160.TryGetValue(g.Id,out report))return;
            sessions160.Remove(g.Id);
            report.seconds=elapsed;
            ticket=++delivery160;
        }
        try{dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>Report160(report,ticket)));}
        catch(InvalidOperationException){/* Dispatcher shut down after the stop event. */}
    }
    async void Report160(Result160 report,int ticket){
        try{
            for(int i=0;i<12;i++){
                await Task.Delay(500);
                if(!running||ticket!=delivery160||center!=null||roster120==null||roster120.active!=report.player)return;
                if(!IsHome160())continue;
                var current=api.Database.Games.Get(report.id);
                if(current==null||current.Hidden)return;
                result160=report;
                OpenCenter(current,16);
                return;
            }
        }catch(Exception ex){if(logger!=null)logger.Warn("Luma · resumen "+ex.GetType().Name);}
    }
}
