using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using Game=NativeLibrary159.Entry;
using Catalog=ConsoleLibrary80.Catalog;
using Badge=NativeCommunity160.Result;
using Keys=System.Windows.Forms.Keys;

internal sealed partial class ClassicHost {
    void VerifyMobileHub(){
        Require(test&&MemoryProfiles,"disposable Hub profile only");
        Func<string> deny=delegate{throw new InvalidOperationException("Launch blocked");};
        var live=new Game("steam_4000000030","Sendero","Steam","","",deny){token="4000000030",file=@"Z:\Never\Sensitive.exe"};
        var other=new Game("steam_4000000031","Sendero","Steam","","",null){token="4000000031"};
        var personal=new Game("local_hidden","Private app","Local","","",deny);
        var stream=ClassicRemote.ProbeStream();
        var items=new[]{live,other,personal,stream};
        string active=ConsoleLibrary80.Key(live.guid),second=ConsoleLibrary80.Key(other.guid);
        Catalog current=null;
        hubFeed=new Luz.HubFeed173(s=>current=s);
        onShelf=(rows,profile)=>hubFeed.Shelf(rows,profile,player);
        Require(!FromHub("Unknown",null)&&nextPage=="","unrecognized command before catalogue");
        Bind(items,"Instalados");
        var first=current;
        Require(first.profile175.Length==32&&first.stamp>0,"opaque session for mobile polls");
        Require(first!=null&&first.items.Count==2&&first.items[active].installed&&!first.items[second].installed,
            "same-name editions, private programs and remote games filtered");
        Favorite(live);
        Require(current.items[active].favorite&&!current.items[second].favorite&&!first.items[active].favorite,"immutable mobile shelf on favorite");
        Require(FromHub("Library",null)&&grid.Active&&!FromHub("playnite://start",null)&&grid.Active,
            "unknown commands preserve the open gallery");
        Input(Keys.Escape);
        hubFeed.Started(personal,91,4,0);hubFeed.Started(other,91,4,0);hubFeed.Started(live,0,4,0);
        Require(current.events.Length==0,"no notice for a private item, uninstalled item or missing PID");
        var baseScore=new Badge{unlocked=2,total=19};
        hubFeed.Update(live,baseScore,0,false);
        Require(current.items[active].unlocked==2&&current.items[active].total==19&&current.events.Length==0,
            "warm progress without fictitious achievement");
        int clears=0;
        onRunning=(game,id,time)=>{if(game==null&&id==0&&time==0)clears++;};
        Observed(live.id);PrepareGame(live,91,10);PrepareGame(live,91,10);
        Require(current.items[active].last!=""&&current.events.Length==1&&current.events[0].kind=="play","one native session notice");
        var playing=current;
        Require(first.profile175==playing.profile175&&first.stamp<playing.stamp,"activity preserves profile and advances revision");
        Luz.VerifyMobilePayload173(Require,current,live,personal);
        UpdateElapsed(true);EndContext();EndContext();
        Require(clears==1&&timed==""&&elapsed==null,"tray exit before WPF exit clears presence exactly once");
        var score=new Badge{unlocked=4,total=19};
        hubFeed.Update(live,score,0,true);
        Require(current.items[active].unlocked==4&&current.events.Length==2&&current.events[0].kind=="achievement"&&
            current.events[0].title=="2 logros nuevos · Sendero"&&playing.items[active].unlocked==2&&playing.events.Length==1,
            "confirmed counter increase and immutable notice snapshot");
        var after=current;
        Require(playing.profile175==after.profile175&&after.stamp>playing.stamp,"late badge refreshes same profile");
        hubFeed.Update(live,score,0,true);hubFeed.Update(live,new Badge{unlocked=42,total=12},0,true);
        hubFeed.Update(live,baseScore,1,true);
        Require(current==after&&current.stamp>playing.stamp,"duplicates, invalid totals and late player ignored");
        var installed=new Game(other.id,other.name,"Steam","","",deny){token=other.token};
        Bind(new[]{live,installed},"Instalados");
        Require(current.events.Length==3&&current.events[0].kind=="install"&&current.items[active].unlocked==4,"confirmed installation preserves score");
        hubFeed.Update(other,score,0,true);
        Require(current.items[second].unlocked<0,"superseded edition object ignored");
        SwitchPlayer(1);
        string visitor=current.profile175;
        Require(visitor!=first.profile175,"player switch changes poll identity");
        Require(player==1&&current.events.Length==0&&!current.items[active].favorite&&current.items[active].unlocked<0,
            "new player receives no previous notifications or cached unlocks");
        hubFeed.Update(live,score,0,true);
        Require(current.items[active].unlocked<0,"player mismatch cannot write the Hub");
        for(int p=0;p<54;p++)hubFeed.Started(live,100+p,11+p,player);
        Require(current.events.Length==48&&current.events.Select(x=>x.id).Distinct().Count()==48,"bounded deduplicated event feed");
        SwitchPlayer(0);
        Require(current.profile175!=first.profile175&&current.profile175!=visitor,"return to owner starts fresh poll generation");
        Require(current.items[active].favorite&&current.items[active].unlocked==4&&current.events.Length==0,
            "restore first player and progress without guest activity");
        onShelf=null;hubFeed=null;onRunning=null;
    }
    static int HubLab(){
        Require(LabDesktop(),"private desktop for Hub test");
        using(var host=new ClassicHost(true)){
            var root=host.Canvas();
            host.VerifyDesktop(root);
        }
        using(var host=new ClassicHost(true)){host.Canvas();host.VerifyMobileHub();}
        Console.WriteLine("Hub WPF and mobile, no clients, network or hardware: "+checkedCases);
        return 0;
    }
}

partial class Luz {
    internal static void VerifyMobilePayload173(Action<bool,string> check,Catalog shelf,Game title,Game excluded){
        // The real serializer only sees the public Shortcut fields. No network
        // listener, window enumeration, application discovery or account access.
        var mobile=MergeCatalog152(new List<Shortcut>(),shelf);
        var parser=new JavaScriptSerializer();
        string activeKey=ConsoleLibrary80.Key(title.guid);
        string stable=StoreKey152(title.source,title.token);
        var rows=parser.Deserialize<Dictionary<string,object>[]>(mobile.json);
        var live=rows.Single(x=>x["id"].ToString()==stable);
        check(mobile.Aliases152()[activeKey]==stable&&mobile.byId[stable].game.native160==title,
            "canonical shortcut alias maps to the same session");
        check(rows.Length==2&&(int)live["total"]==19&&(int)live["unlocked"]==2&&(bool)live["favorite"]&&
            !(bool)live["review127"]&&rows.Single(x=>(bool)x["review127"])["session127"].ToString()!=activeKey,
            "public games JSON contains real flags and independent editions");
        string wire=ActivityPayload173(mobile,activeKey,shelf,null,new string[0]);
        var activity=parser.Deserialize<Dictionary<string,object>>(wire);
        check((string)activity["profile175"]==shelf.profile175&&Convert.ToInt64(activity["revision175"])==shelf.stamp,
            "mobile progress version in activity poll");
        check(Coherent175(mobile,shelf)&&!Coherent175(mobile,new Catalog())&&!Coherent175(mobile,null)&&!Coherent175(null,shelf),
            "unchanged catalog required to send library");
        var game=(Dictionary<string,object>)activity["game152"];
        check(game["id"].ToString()==stable&&game["name"].ToString()==title.name&&game["session127"].ToString()==activeKey&&
            activity["playing127"].ToString()==activeKey,"active game on mobile deck");
        check(!(mobile.json+wire).Contains("Sensitive.exe")&&!(mobile.json+wire).Contains(excluded.name)&&
            !(mobile.json+wire).Contains(title.token),"no process path, private item or raw store token in mobile JSON");
        foreach(string key in new[]{"",stable,ConsoleLibrary80.Key(excluded.guid),"pninvalid"}){
            var noGame=parser.Deserialize<Dictionary<string,object>>(ActivityPayload173(mobile,key,shelf,null,null));
            check(noGame["game152"]==null&&noGame["playing127"].ToString()=="","opaque active identity required");
        }
        var eventsOnly=parser.Deserialize<Dictionary<string,object>>(ActivityPayload173(null,activeKey,shelf,null,null));
        check(eventsOnly["game152"]==null&&eventsOnly["playing127"]==null&&eventsOnly["transfers"]==null,"event-only poll without game metadata");
        var swapped=parser.Deserialize<Dictionary<string,object>>(ActivityPayload173(mobile,activeKey,new Catalog(),null,new[]{"old"}));
        check(swapped["game152"]==null&&swapped["named152"]==null&&swapped["transfers"]==null,
            "stale Hub view after account switch is never reported");
        var start=parser.Deserialize<Dictionary<string,object>>(NativeCommunity160.Activity(title.name,45,"start"));
        var end=parser.Deserialize<Dictionary<string,object>>(NativeCommunity160.Activity("",45,"end"));
        var startArgs=(Dictionary<string,object>)start["args"];
        check(start["cmd"].ToString()=="SET_ACTIVITY"&&((Dictionary<string,object>)startArgs["activity"])["details"].ToString()==title.name&&
            ((Dictionary<string,object>)end["args"])["activity"]==null,"Discord RPC presence and clear payload, no publication");
    }
}
