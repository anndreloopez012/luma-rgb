using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using Game=NativeLibrary159.Entry;
using Handoff189=Luz.LibraryFocus189;
using Keys=System.Windows.Forms.Keys;

internal sealed partial class ClassicHost {
    // Inspect a sibling built here. Do not enter Luz.Main or acquire its instance mutex.
    static int IntegratedCheck(){
        var path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Luma.exe");
        if(!NativeLibrary159.LocalFile(path,128<<20))throw new InvalidDataException();
        AppDomain.CurrentDomain.ReflectionOnlyAssemblyResolve+=(o,e)=>Assembly.ReflectionOnlyLoad(e.Name);
        var app=Assembly.ReflectionOnlyLoadFrom(path);
        Require(app.EntryPoint.DeclaringType.FullName=="Luz","desktop entry");
        var pad=Assembly.ReflectionOnlyLoadFrom(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ManbaConsola.exe"));
        Require(pad.EntryPoint.DeclaringType.Name=="Pad","controller entry");
        Require(pad.GetType("Pad").GetMethod("ReadLibrary161",BindingFlags.NonPublic|BindingFlags.Instance)!=null,"controller feed");
        Require(app.GetType("Luz+WpfLibrary161")!=null&&app.GetType("ClassicHost")!=null,"desktop + library");
        Require(!app.GetReferencedAssemblies().Any(a=>a.Name.StartsWith("Playnite",StringComparison.OrdinalIgnoreCase)),"no Playnite reference");
        var assets=app.GetManifestResourceNames();
        foreach(var name in new[]{"ClassicRail.xaml","ClassicHome.xaml","ClassicSky.xaml","ClassicDock.xaml","Luma.Cosmos.png",
            "Hub.hub.js","Hub.hub.css","Hub.app.webmanifest","Hub.jsQR.js","Hub.jsQR-license.txt","OpenRGB120.sha256"})
            Require(assets.Contains(name),"desktop asset "+name);
        Console.WriteLine("Integrated desktop manifest passed: "+checkedCases+" (entry not executed)");
        return 0;
    }
    void VerifyDesktop(FrameworkElement view){
        if(!test)throw new InvalidOperationException();
        Luz.VerifyHealth179(Require);
        Func<string> refuse=()=>{throw new InvalidOperationException("Real dispatch disabled");};
        var games=Enumerable.Range(1,299).Select(i=>new Game("steam_"+(1000+i),"Páramo "+i.ToString("D3"),
            "Steam","","",refuse){token=(1000+i).ToString()}).ToArray();
        foreach(int count in new[]{0,1,10,11,299}){
            positions.Clear();
            Bind(games.Take(count).ToArray(),"Instalados");
            for(int i=0;i<10;i++)Input(Keys.Right);
            Require(more==(count>10),"extended shelf "+count);
            Require(count==0?chosen==null:count>10||chosen!=null,"safe focus "+count);
            if(count>10){
                Input(Keys.Enter);
                Require(grid.Active&&grid.VisibleEntries.Count()==Math.Min(count,24),"grid page size "+count);
                Input(Keys.Escape);
                Require(more,"return to More "+count);
            }
        }
        var game=games[0];
        var review=new Game("steam_101","Páramo","Steam","","",null){token="101"};
        var local=new Game("local_x","Páramo","Local","","",refuse);
        var extra=new Game("utility_77","Páramo","Steam","","",null);
        var remote=ClassicRemote.ProbeStream();
        var id189="emu_switch_"+new string('b',24);
        var detached189=new Game(id189,"Cielo","Nintendo Switch","","",null);
        var ready189=new Game(id189,"Cielo","Nintendo Switch","","",refuse);
        var feed189=new Luz.HubFeed173(null);
        var order189=new Luz.NativeOrder159();
        order189.Star(id189);
        feed189.Shelf(new[]{detached189,extra},order189,0);
        var mobile189=feed189.Current.items.Values.Single();
        Require(mobile189.favorite&&!mobile189.installed&&mobile189.native160==detached189&&
            ResolveIntent(new[]{detached189},id189,"Review")==detached189&&
            ResolveIntent(new[]{detached189},id189,"Play")==null,"offline mobile console");
        feed189.Shelf(new[]{ready189},order189,0);
        Require(feed189.Current.items.Values.Single().installed&&feed189.Current.events.Single().kind=="available"&&
            ResolveIntent(new[]{ready189},id189,"Review")==null,"reconnect console without stale review or install notice");
        var second189="emu_switch_"+new string('c',24);
        feed189.Shelf(new[]{detached189,new Game(second189,"Horizonte","Nintendo Switch","","",null)},order189,1);
        feed189.Shelf(new[]{ready189,new Game(second189,"Horizonte","Nintendo Switch","","",refuse)},order189,1);
        Require(feed189.Current.events.Single().title=="2 juegos disponibles de nuevo","one notification per reconnected volume scan");
        var set=new[]{game,review,local,extra,remote};
        Require(ResolveIntent(set,game.id,"Play")==game&&ResolveIntent(set,review.id,"Review")==review,"resolve by opaque ID");
        Require(ResolveIntent(set,game.guid,"Stream")==game&&ResolveIntent(set,game.id,"Stream")==null,"stream by guid only");
        Require(ResolveIntent(set,game.id,"Review")==null&&ResolveIntent(set,review.id,"Play")==null,"stale requests");
        Require(ResolveIntent(set,game.id,"Install")==null&&ResolveIntent(set,"","Play")==null,"invalid requests");
        Require(ResolveIntent(set.Concat(new[]{game}).ToArray(),game.id,"Play")==null,"ambiguous requests");
        foreach(var entry in new[]{local,extra,remote})
            Require(ResolveIntent(set,entry.id,entry.start==null?"Review":"Play")==null,"private item "+entry.source);
        Require(ReturnAllowed(3900,"",true)&&ReturnAllowed(500,"steamwebhelper",false),"return on exit");
        Require(!ReturnAllowed(3901,"steam",true)&&!ReturnAllowed(120,"explorer",false)&&!ReturnAllowed(15,"editor",false),"respect other foreground");
        var retry189=new Handoff189(450,101);
        Require(retry189.Next(0,101,true,false,true)==Handoff189.Step.Restore,"foreground handoff after exit");
        Require(retry189.Next(35,101,true,false,true)==Handoff189.Step.Wait,"do not repeat activation every frame");
        Require(retry189.Next(160,101,true,true,false)==Handoff189.Step.Wait,"observe initial foreground");
        Require(retry189.Next(580,101,true,false,true)==Handoff189.Step.Restore,"late store after game teardown");
        Require(retry189.Next(650,101,true,true,false)==Handoff189.Step.Wait&&
                retry189.Next(1900,101,true,true,false)==Handoff189.Step.Stop,"stable native library stops retries");
        Require(new Handoff189(120,101).Next(250,102,true,false,true)==Handoff189.Step.Stop,"new input cancels return");
        Require(new Handoff189(120,101).Next(250,101,true,false,false)==Handoff189.Step.Stop,"unrelated app cancels return");
        Require(new Handoff189(120,101).Next(250,101,false,false,true)==Handoff189.Step.Stop,"new route, overlay or modal cancels return");
        Require(new Handoff189(-1,101).Next(0,101,true,false,true)==Handoff189.Step.Stop,"background game without focus");
        Require(new Handoff189(3800,101).Next(110,101,true,false,true)==Handoff189.Step.Stop,"game focus already expired");
        var denied189=new Handoff189(0,101);
        foreach(int ms in new[]{0,400,800,1200})
            Require(denied189.Next(ms,101,true,false,true)==Handoff189.Step.Restore,"bounded activation retry "+ms);
        Require(denied189.Next(1600,101,true,false,true)==Handoff189.Step.Stop,"stop if activation denied");
        ConsoleLibrary80.Catalog latest=null;
        onShelf=(entries,profile)=>latest=Luz.SharedShelf(entries,profile);
        order=new Luz.NativeOrder159();
        positions.Clear();Bind(set,"Instalados");
        var key=ConsoleLibrary80.Key(game.guid);
        Require(latest!=null&&latest.items.Count==2&&latest.items.ContainsKey(key),"paired shelf");
        var stamp=latest.stamp;
        Favorite(game);
        Require(latest.items[key].favorite&&latest.stamp>stamp,"publish favorites");
        Observed("unknown");Require(timed=="","ignore unrecognized game");
        Observed(game.id);Observed(game.id);
        Require(latest.items[key].last!=""&&order.recent.SequenceEqual(new[]{game.id}),"single recent session");
        EndContext();Require(timed==""&&elapsed==null,"clear session");
        SwitchPlayer(2);Require(!latest.items[key].favorite,"guest shelf");
        SwitchPlayer(0);Require(latest.items[key].favorite,"restore shelf");
        int opens=0;
        openSide=right=>opens+=right?1:10;
        Input(Keys.Escape);Input(Keys.F12);
        Require(opens==11&&!toolOpen,"integrated sides");
        foreach(var id in new[]{"LumaRailHome","LumaRailQuick","Menu"})Part<Button>(id).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Require(opens==32&&!toolOpen,"header opens same integrated panels");
        openSide=null;
        FromHub("Library",null);Require(grid.Active&&grid.Scope=="Todos"&&!grid.Typing,"hub library");
        FromHub("Search",null);Require(grid.Typing,"hub global keyboard");
        FromHub("Home",null);Require(!grid.Active&&groups[group]=="Instalados","hub home");
        FromHub("Review",review.id);Require(details.Active&&target==review&&lastAction=="install","hub review");
        Input(Keys.Escape);
        FromHub("Play",game.id);Require(!pending&&lastAction=="play","hub dispatch fixture");
        FromHub("Profile",null);Require(toolOpen&&menu=="players","hub players");
        FromHub("Console",null);Require(toolOpen&&menu=="menu","hub console");
        FromHub("Store",null);Require(store.Active,"hub store");Capture(view,"store",1280,720);
        FromHub("Music",null);Require(music.Active,"hub music");
        FromHub("Friends",null);Require(details.Active&&lastAction=="friends","hub friends");
        FromHub("Downloads",null);Require(installs.Active,"hub downloads");Capture(view,"downloads",1280,720);
        Input(Keys.Down);Input(Keys.Down);Input(Keys.Enter);Require(installs.Active,"review local lists");
        Capture(view,"recovery",1280,720);
        Input(Keys.Escape);Require(installs.Active,"back to downloads");
        Input(Keys.Escape);
        Require(!installs.Active&&!anyPanel&&!details.Active,"hub back");
        pending=true;
        Require(FromHub("Friends",null)&&details.Active,"in-game friends");
        Require(!FromHub("Play",game.id)&&!FromHub("Review",review.id),"no double launch in game");
        Require(FromHub("Library",null)&&grid.Active&&FromHub("Store",null)&&store.Active,"browse while playing");
        pending=false;
        Require(!FromHub("Review",review.id),"open panel refuses request");
        FromHub("Home",null);bound=false;
        Require(FromHub("Review",review.id)&&!FromHub("Play",game.id),"one launch queued during load");
        Ready();Require(details.Active&&target==review&&nextPage=="","queued review reaches exact game");
        Input(Keys.Escape);
        Require(Luz.FallbackPower161(-1,1,true)==1&&Luz.FallbackPower161(2,1,true)==2&&
            Luz.FallbackPower161(-1,1,false)==-1&&Luz.FallbackPower161(-1,4,true)==-1,"one power owner");
        var padApp=Assembly.GetExecutingAssembly();
        Require(padApp.GetType("Luz+WpfLibrary161")!=null,"shared desktop session");
        onShelf=null;
    }
}
