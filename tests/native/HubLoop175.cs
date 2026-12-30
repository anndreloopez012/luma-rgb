#if LUMA_HUB_LOOP
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Net;
using System.Windows.Threading;
using System.Threading.Tasks;
using Game=NativeLibrary159.Entry;
using Catalog=ConsoleLibrary80.Catalog;
using Badge=NativeCommunity160.Result;
using Keys=System.Windows.Forms.Keys;

// An opt-in test binary. The desktop tray is never constructed. Playback,
// hardware, actual store clients, installed games and profiles stay outside.
partial class Luz {
    internal static string LoopPayload175(Catalog source,string active,string route,string key,Func<string,string,bool> request){
        var shelf=MergeCatalog152(new List<Shortcut>(),source);
        if(route=="library")return LibraryPayload175(shelf,source,active,"[]");
        if(route=="events")return ActivityPayload173(key=="games"?shelf:null,active,source,
            new{host="Winpollo",active=true,installed=true,probe188=key=="stream188"?"ready":""},new string[0]);
        if((route!="open"&&route!="review127")||active!="")return null;
        if(!HubSelection177(source,route,ref key))return HubServer.ChangedPlayer177;
        Shortcut item;
        bool review=route=="review127";
        if(!shelf.byId.TryGetValue(key,out item)||item.game==null||item.game.native160==null||
            item.downloading||review!=item.review127)return null;
        if(!request(review?"Review":"Play",item.game.native160.id))return null;
        return review?"{\"note\":\"Revisa la ficha en Luma\"}":"{}";
    }
}

internal sealed partial class ClassicHost {
    internal Func<string,string,string> MobileLoop175(){
        Require(test&&MemoryProfiles,"disposable WPF only");
        Func<string> block=delegate{throw new InvalidOperationException("No dispatch permitted");};
        var ready=new Game("steam_4000000050","Nebulosa","Steam","","",block){token="4000000050"};
        var available=new Game("steam_4000000051","Aurora","Steam","","",null){token="4000000051"};
        var privateTitle=new Game("steam_4000000052","Solsticio","Steam","","",null){token="4000000052"};
        var removed189=new Game("emu_switch_"+new string('d',24),"Horizonte","Nintendo Switch","","",null);
        removed189.guid=NativeLibrary159.EmulatorGuid159(removed189.id).ToString("D");
        var hidden=new Game("local_invisible","LocalPrivate","Local","","",block);
        string active="";
        Canvas();
        hubFeed=new Luz.HubFeed173(null);
        onShelf=(rows,profile)=>hubFeed.Shelf(rows.Where(g=>player==0||g!=privateTitle&&g!=removed189).ToArray(),profile,player);
        Bind(new[]{ready,available,hidden,privateTitle,removed189},"Instalados");
        // Feed the normal pad decoder without opening a device or injecting
        // Windows input. Two slots, a held edge, and a release per gesture.
        var controller=new ClassicController();
        Action<int> star=slot=>{
            Select(Array.IndexOf(visible,ready));
            Require(chosen==ready&&controller.Step(slot,0,0,0,0,0,0,0,0)==Keys.None,"idle slot");
            var up=controller.Step(slot,1,0,0,0,0,0,0,30);
            Require(up==Keys.Up&&controller.Step(slot,1,0,0,0,0,0,0,90)==Keys.None,"single up edge");
            Input(up);controller.Step(slot,0,0,0,0,0,0,0,110);
        };
        star(0);
        Action<int,bool> progress=(count,after)=>{
            var score=new Badge{unlocked=count,total=8};
            Require(ApplyProgress(ready,score),"visible counter updated");
            hubFeed.Update(ready,score,player,after);
        };
        progress(1,false);
        int session=0;
        Luz.GameData156 overlay=null;
        Context prepared=null;
        OverlayPlayer177(player);
        labPlay=game=>{
            Require(game==ready&&active=="","expected installed launch");
            active=ConsoleLibrary80.Key(game.guid);
            long birth=DateTime.UtcNow.AddMinutes(-1).Ticks;
            Observed(game.id);PrepareGame(game,90,birth);
            session=activity;
            var item=hubFeed.Current.items[active];
            overlay=Luz.GameData156.FromNative161(game,90,birth,false);
            overlay.Apply161(game,"Partida temporal",new Badge{unlocked=item.unlocked,total=item.total},90,12);
            prepared=new Context{id=game.id,guid=game.guid,process=90,birth=birth,sheet=overlay};
            Require(CommitOverlay179(game,overlay,null,prepared,session),"initial overlay");
        };
        onRunning=(game,pid,born)=>{if(game==null)active="";};
        return delegate(string route,string key){
            if(route=="fixture"){
                switch(key){
                    case "idle":
                        return !details.Active&&active==""&&timed==""?"ok":"fail";
                    case "disconnected":
                        if(!details.Active||target!=removed189||active!=""||lastAction!="details"||
                            ResolveIntent(all,removed189.id,"Play")!=null||ResolveIntent(all,removed189.guid,"Stream")!=null)return "fail";
                        Input(Keys.Escape);return details.Active?"fail":"ok";
                    case "reviewed":
                        if(!details.Active||target!=available||active!="")return "fail";
                        Input(Keys.Escape);return details.Active?"fail":"ok";
                    case "in-game":
                        if(active==""||timed!=ready.id||session!=activity||!observedSession)return "fail";
                        int prior=player;
                        SwitchPlayer((player+1)%8);
                        if(player!=prior||FromHub("Review",available.id)||FromHub("Play",ready.id))return "fail";
                        if(!FromHub("Library",null)||!grid.Active)return "fail";
                        Input(Keys.Escape);
                        var seen=Luz.GameData156.FromNative161(ready,90,overlay.born);
                        var foreign=Luz.GameData156.FromNative161(ready,90,overlay.born-1);
                        return !grid.Active&&seen.Revision==12&&seen.unlocked==overlay.unlocked&&seen.total==8&&
                            foreign.Revision==-1&&foreign.unlocked<0?"ok":"fail";
                    case "ended":
                        if(active==""||timed!=ready.id)return "fail";
                        EndContext();
                        var stale=new Context{id=ready.id,guid=ready.guid,process=90,birth=overlay.born,sheet=overlay};
                        if(CommitOverlay179(ready,overlay,null,stale,session)||ForProcess(ready,overlay)!=null||
                           prepared.Matches(ready,overlay)||Luz.GameData156.FromNative161(ready,90,overlay.born).Revision!=-1)return "fail";
                        if(!FromHub("Library",null)||!grid.Active)return "fail";
                        Input(Keys.Escape);
                        return active==""&&timed==""&&!grid.Active?"ok":"fail";
                    case "guest-return":
                        SwitchPlayer(1);OverlayPlayer177(player);Select(Array.IndexOf(visible,ready));
                        return player==1&&Award(ready)=="2 / 8"&&!order.favorites.Contains(ready.id)?"ok":"fail";
                    case "award":
                        if(timed!=""||player!=0)return "fail";
                        progress(3,true);
                        return "ok";
                    case "guest":
                        SwitchPlayer(1);Select(Array.IndexOf(visible,ready));
                        if(player!=1||Award(ready)!=""||(double)surface.Resources["LumaAchievementProgress"]!=0||
                           (string)surface.Resources["LumaAchievementSummary"]!=""||
                           ClassicCommunity.LocalProgress177(ready,order).unlocked!=-1)return "fail";
                        var born=DateTime.UtcNow.AddMinutes(-1).Ticks;
                        var playing=Luz.GameData156.FromNative161(ready,55,born,false);
                        OverlayPlayer177(0);
                        var context=new Context{id=ready.id,guid=ready.guid,process=55,birth=born};
                        if(!context.Matches(ready,playing))return "fail";
                        OverlayPlayer177(1);
                        if(context.Matches(ready,playing))return "fail";
                        // An owner's late result cannot overwrite a guest.
                        hubFeed.Update(ready,new Badge{unlocked=7,total=8},0,true);
                        return "ok";
                    case "guest-progress":
                        if(player!=1)return "fail";
                        order.history[ready.id]=new Luz.History159{wins=2,total=8};
                        var local=ClassicCommunity.LocalProgress177(ready,order);
                        if(local.unlocked!=2||local.total!=8||local.items.Length!=0)return "fail";
                        progress(2,false);
                        return Award(ready)=="2 / 8"&&(double)surface.Resources["LumaAchievementProgress"]==25?"ok":"fail";
                    case "owner":
                        SwitchPlayer(0);Select(Array.IndexOf(visible,ready));OverlayPlayer177(0);
                        return player==0&&Award(ready)=="3 / 8"&&(double)surface.Resources["LumaAchievementProgress"]==37&&
                            (string)surface.Resources["LumaAchievementSummary"]=="3 / 8 logros"?"ok":"fail";
                    case "unstar":star(1);return !order.favorites.Contains(ready.id)?"ok":"fail";
                    case "star":star(0);return order.favorites.Contains(ready.id)?"ok":"fail";
                }
                return "fail";
            }
            if(route=="open"||route=="review127"||route=="library"||route=="events")
                return Luz.LoopPayload175(hubFeed.Current,active,route,key,FromHub);
            return null;
        };
    }
}

static class HubLoop175 {
    [STAThread] static int Main(){
        if(!Console.IsInputRedirected||!Console.IsOutputRedirected)return 2;
        var root=new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
        if(root.Name!="hub-loop"||root.Parent==null||root.Parent.Name!="build"||
            !NativeLibrary159.LocalFolder(root.FullName.TrimEnd('\\')))return 2;
        var dir=Path.Combine(root.FullName,"transport-"+Guid.NewGuid().ToString("N"));
        if(Directory.Exists(dir)||File.Exists(dir))return 2;
        string state="{\"color\":2020228,\"brightness\":75,\"mode\":0,\"on\":true,\"leds\":0,\"game\":false,\"backend\":\"Lab\",\"consoleName\":\"Biblioteca\"}";
        try{
            var ui=Dispatcher.CurrentDispatcher;
            using(var host=new ClassicHost(true))
            using(var server=new HubServer(IPAddress.Loopback,dir,(key,value)=>key=="state"?state:"invalid",Luz.Resource)){
                var call=host.MobileLoop175();
                string owner=null;
                server.Extra=(phone,key,value,body)=>{
                    if(!server.Granted(phone,2)||key=="fixture")return null;
                    return (string)ui.Invoke(new Func<string>(()=>server.Granted(phone,2)?call(key,value):null));
                };
                server.Start();
                // The harness reads only this anonymous stdout pipe. No secret
                // goes to a process argument, persistent browser or report.
                Console.WriteLine(server.Origin+" "+Convert.ToBase64String(server.TestPublic175()));
                var deadline=new DispatcherTimer{Interval=TimeSpan.FromSeconds(155)};
                deadline.Tick+=delegate{ui.BeginInvokeShutdown(DispatcherPriority.Normal);};
                deadline.Start();
                Task.Run(delegate{
                    try{
                        for(string line;(line=Console.ReadLine())!=null;){
                            if(line=="exit")break;
                            string result="fail";
                            if(line=="pair")result=server.Pair().Split('#')[1];
                            else if(line=="approve"){
                                var phone=server.Pending;
                                if(owner==null&&phone!=null&&server.Approve(phone.Id,false,true)){
                                    owner=phone.Id;server.SetAccess(owner,2);result="ok";
                                }
                            }else if(line=="revoke"&&owner!=null){server.SetAccess(owner,0);result="ok";}
                            else result=(string)ui.Invoke(new Func<string>(()=>call("fixture",line)));
                            Console.WriteLine(result);
                        }
                    }finally{ui.BeginInvokeShutdown(DispatcherPriority.Normal);}
                });
                Dispatcher.Run();
                deadline.Stop();
                if(AppDomain.CurrentDomain.GetAssemblies().Any(x=>x.GetName().Name.StartsWith("Playnite",StringComparison.OrdinalIgnoreCase)))return 3;
            }
            return 0;
        }catch(Exception ex){Console.Error.WriteLine("Loopback test failed: "+ex.GetType().Name);return 1;}
        finally{
            if(Directory.Exists(dir)&&NativeLibrary159.LocalFolder(dir)){
                foreach(var name in new[]{"phones-127.0.0.1.json","phones-127.0.0.1.json.tmp","server-127.0.0.1.bin","Luma-127.0.0.1.crt"}){
                    string file=Path.Combine(dir,name);
                    if(NativeLibrary159.LocalFile(file,1<<20))File.Delete(file);
                }
                Directory.Delete(dir,false);
            }
        }
    }
}
#endif
