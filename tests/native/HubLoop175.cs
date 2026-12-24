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
        if(route=="events")return ActivityPayload173(key=="games"?shelf:null,active,source,null,new string[0]);
        if((route!="open"&&route!="review127")||active!="")return null;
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
        var hidden=new Game("local_invisible","LocalPrivate","Local","","",block);
        string active="";
        Canvas();
        hubFeed=new Luz.HubFeed173(null);
        onShelf=(rows,profile)=>hubFeed.Shelf(rows,profile,player);
        Bind(new[]{ready,available,hidden},"Instalados");
        Favorite(ready);
        hubFeed.Update(ready,new Badge{unlocked=1,total=8},player,false);
        labPlay=game=>{
            Require(game==ready&&active=="","expected installed launch");
            active=ConsoleLibrary80.Key(game.guid);
            Observed(game.id);PrepareGame(game,90,47);
        };
        onRunning=(game,pid,born)=>{if(game==null)active="";};
        return delegate(string route,string key){
            if(route=="fixture"){
                switch(key){
                    case "reviewed":
                        if(!details.Active||target!=available||active!="")return "fail";
                        Input(Keys.Escape);return details.Active?"fail":"ok";
                    case "ended":
                        if(active==""||timed!=ready.id)return "fail";
                        EndContext();return active==""&&timed==""?"ok":"fail";
                    case "award":
                        if(timed!=""||player!=0)return "fail";
                        hubFeed.Update(ready,new Badge{unlocked=3,total=8},player,true);
                        return "ok";
                    case "guest":SwitchPlayer(1);return player==1?"ok":"fail";
                    case "owner":SwitchPlayer(0);return player==0?"ok":"fail";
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
                var deadline=new DispatcherTimer{Interval=TimeSpan.FromSeconds(115)};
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
