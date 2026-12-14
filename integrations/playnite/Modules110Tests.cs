using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Remoting.Messaging;
using System.Runtime.Remoting.Proxies;
using System.Runtime.Serialization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using Playnite.SDK;
using Playnite.SDK.Models;

public sealed partial class LumaCollections {
    static int assertions;
    static void Assert110(bool b,string message){assertions++;if(!b)throw new Exception("Modules110 · "+message);}
    static void Reject110(Action f,string message){
        bool rejected=false;
        try{f();}catch(ArgumentException){rejected=true;}catch(InvalidDataException){rejected=true;}catch(Newtonsoft.Json.JsonException){rejected=true;}
        Assert110(rejected,message);
    }
    // Only the small SDK surface used by catalog reconciliation is emulated.
    // The game, action, platform, preset and source objects are real SDK models.
    sealed class Proxy110<T>:RealProxy{
        readonly Func<string,object[],object> next;
        internal Proxy110(Func<string,object[],object> callback):base(typeof(T)){next=callback;}
        public override IMessage Invoke(IMessage message){
            var call=(IMethodCallMessage)message;
            try{return new ReturnMessage(next(call.MethodName,call.Args),null,0,call.LogicalCallContext,call);}
            catch(Exception ex){return new ReturnMessage(ex,call);}
        }
        internal T Value{get{return (T)GetTransparentProxy();}}
    }
    static IItemCollection<T> Collection110<T>(List<T> items) where T:DatabaseObject,new(){
        return new Proxy110<IItemCollection<T>>(delegate(string method,object[] args){
            switch(method){
                case "GetEnumerator":return items.GetEnumerator();
                case "Get":return items.SingleOrDefault(x=>x.Id==(Guid)args[0]);
                case "Add":
                    var item=(T)args[0];if(items.Any(x=>x.Id==item.Id))throw new Exception("Duplicate add");
                    items.Add(item);return null;
                case "Update":return null;
                default:throw new Exception("Unhandled collection operation "+method);
            }
        }).Value;
    }
    sealed class Buffer110:IDisposable{public void Dispose(){}}
    static async Task CheckDatabase110(){
        var platforms=new List<Platform>{new Platform("Nintendo Switch")};
        var user=new Game("Mi juego"){Favorite=true,IsInstalled=true};
        var games=new List<Game>{user};
        var sources=new List<GameSource>();
        var presets=new List<FilterPreset>();
        var data=new Proxy110<IGameDatabaseAPI>((method,args)=>{
            switch(method){
                case "get_IsOpen":return true;
                case "get_Platforms":return Collection110(platforms);
                case "get_Games":return Collection110(games);
                case "get_Sources":return Collection110(sources);
                case "get_FilterPresets":return Collection110(presets);
                case "BufferedUpdate":return new Buffer110();
                default:throw new Exception("Unhandled SDK operation "+method);
            }
        }).Value;
        var api=new Proxy110<IPlayniteAPI>((method,args)=>{if(method=="get_Database")return data;throw new Exception(method);}).Value;
        var owner=(LumaCollections)FormatterServices.GetUninitializedObject(typeof(LumaCollections));
        typeof(LumaCollections).GetField("api",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(owner,api);
        owner.dispatcher=Dispatcher.CurrentDispatcher;owner.running=true;
        owner.modules110=new Module110.Options("handheld","playnite,emulators,stream");
        var remote=Enumerable.Range(0,40).Select(i=>new Module110.Row{id="game_"+i,name="Demo "+i,platform="Streaming"}).ToList();
        var emu=Module110.Systems.Select((p,i)=>new Module110.Row{id="game_"+i,name="Demo "+i,platform=p}).ToList();
        for(int run=0;run<2;run++){
            Assert110(await owner.Apply110(Module110.Stream,remote),"import batch");
            Assert110(await owner.Apply110(Module110.Emu,emu),"import emulators");
            Assert110(games.Count==55&&platforms.Count==15&&sources.Count==15,"reconcile counts");
        }
        Assert110(games.Single(x=>x.Id==Module110.ManagedKey(Module110.Emu,"game_4")).PlatformIds.Single()==platforms[0].Id,"existing platform");
        var record=games.Single(g=>g.Id==Module110.ManagedKey(Module110.Stream,"game_12"));
        record.Favorite=true;record.Playtime=1234;record.Name="Nombre personalizado";
        var hidden=games.Single(g=>g.Id==Module110.ManagedKey(Module110.Stream,"game_24"));hidden.Hidden=true;
        var busy=games.Single(g=>g.Id==Module110.ManagedKey(Module110.Stream,"game_3"));busy.IsRunning=true;
        var empty=new List<Module110.Row>();
        Assert110(!await owner.Apply110(Module110.Stream,empty)&&!busy.Hidden,"active game postpones cleanup");
        busy.IsRunning=false;
        Assert110(await owner.Apply110(Module110.Stream,empty)&&record.Hidden&&!record.IsInstalled,"unpublished");
        Assert110(await owner.Apply110(Module110.Stream,remote)&&record.IsInstalled&&!record.Hidden&&hidden.Hidden,"restore flags");
        Assert110(record.Name=="Nombre personalizado"&&record.Favorite&&record.Playtime==1234&&!user.Hidden,"preserve edits");
        var links=new Dictionary<Guid,string>{{SteamLibraryId,"Steam"},{XboxPlugin,"Xbox Game Pass"}};
        foreach(var entry in links)games.Add(new Game(entry.Value){PluginId=entry.Key});
        presets.Add(new FilterPreset{Name="Favorites"});presets.Add(new FilterPreset{Name="Recientes"});
        presets.AddRange(Plan(games,platforms,links,presets));
        var edits=new List<FilterPreset>();
        var sorted=Arrange(presets,platforms,edits).Select(id=>presets.Single(p=>p.Id==id).Name).ToList();
        Assert110(sorted.Take(6).SequenceEqual(new[]{"Instalados","Recientes","Favorites","Steam","Xbox Game Pass",Module110.Remote}),"filter order");
        Assert110(Module110.Systems.All(p=>sorted.Count(t=>t==p)==1)&&!Plan(games,platforms,links,presets).Any(),"14 platform tabs, idempotent");
        owner.modules110=new Module110.Options("desktop","stream");
        owner.UpdateModuleTabs110();
        Assert110(!presets.Single(p=>p.Name==Module110.Remote).ShowInFullscreeQuickSelection,"desktop stream filter hidden");
        owner.running=false;
    }
    [STAThread] public static void Main(){
        var config=new Module110.Options("desktop","stream,emulators");
        Assert110(!config.Imports(Module110.Stream)&&config.Imports(Module110.Emu),"desktop imports");
        var client=new Module110.Options("handheld","stream,controllers");
        Assert110(client.Imports(Module110.Stream)&&!client.Imports(Module110.Emu),"handheld choices");
        Assert110(!new Module110.Options("handheld",null).Imports(Module110.Stream),"module not enabled");
        Assert110(!new Module110.Options(null,null).Imports(Module110.Emu),"standalone installation");
        foreach(string bad in new[]{"","../command","a;b","c\na","-Force","a++",new string('x',81),"a\"b"})
            Reject110(()=>Module110.Args(Module110.Stream,true,"Launch",bad),"identifier");
        Reject110(()=>Module110.Args("not-a-module",true,"Configure",null),"script allowlist");
        Reject110(()=>Module110.Args(Module110.Stream,false,"Launch","abc"),"wrong role");
        Assert110(Module110.IsSaveStore(Guid.Parse(StoreKeys[1]))&&Module110.IsSaveStore(Guid.Parse(StoreKeys[2]))&&
            !Module110.IsSaveStore(SteamLibraryId)&&!Module110.IsSaveStore(XboxPlugin),"portable saves only Epic and GOG");
        Assert110(Module110.Supported(Module110.Saves,"Before",Guid.NewGuid().ToString("D"))&&
            Module110.Supported(Module110.Saves,"After",Guid.NewGuid().ToString("D"))&&!Module110.Supported(Module110.Saves,"Before","-Path"),"save actions");
        Assert110(!client.saves&&new Module110.Options("desktop","saves,playnite").saves&&new Module110.Options(null,null).saves,"save module choices");
        Assert110(Module110.Args(Module110.Saves,false,"Configure",Guid.NewGuid().ToString("D")).Contains("-Action Configure -Id "),"configure keyed game");
        var folder=Path.Combine(Path.GetTempPath(),"Luma110_"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try{
            string json="{\"games\":[{\"id\":\"switch_abc\",\"name\":\"Prueba {Name} -Path bad\",\"platform\":\"Nintendo Switch\",\"path\":\"bad.exe\",\"cover\":\"https://invalid/cover\"}]}";
            var row=Module110.Parse(Module110.Emu,json,folder).Single();
            Assert110(row.cover=="","no external artwork");
            foreach(var malformed in new[]{"[]","{","{}","{\"games\":null}",json.Replace("Nintendo Switch","GameGuru"),json.Replace("switch_abc","../x"),json.Replace("[{","[{\"id\":\"switch_ABC\",\"name\":\"duplicate\",\"platform\":\"Nintendo Switch\"},{")})
                Reject110(()=>Module110.Parse(Module110.Emu,malformed,folder),"invalid catalog");
            var file=Path.Combine(folder,"cover.png");File.WriteAllBytes(file,new byte[]{1});
            Assert110(Module110.Cover(file,folder)==file&&Module110.Cover(file,folder+"2")==""&&Module110.Cover(@"\\external\test.png",folder)=="","local artwork only");
            var platform=new Platform("Nintendo Switch");
            var game=Module110.Make(Module110.Emu,row,platform.Id,Guid.NewGuid());
            var action=game.GameActions.Single();
            Assert110(action.IsPlayAction&&action.Type==GameActionType.File&&action.TrackingMode==TrackingMode.OriginalProcess&&
                File.Exists(action.Path)&&action.Arguments.Contains("-Id switch_abc")&&!action.Arguments.Contains("bad"),"trusted action");
            var map=new Dictionary<Guid,string>{{platform.Id,platform.Name}};
            var summary=Summary70(game,map,new Dictionary<Guid,string>());
            Assert110(summary.source=="Nintendo Switch"&&summary.emulatorReady&&GameCenter.CanStart90(summary,game),"emulator summary");
            var stream=Module110.Make(Module110.Stream,new Module110.Row{name="Demo",platform="Streaming",id="stream1"},Guid.NewGuid(),Guid.NewGuid());
            var remote=Summary70(stream,map,new Dictionary<Guid,string>());
            Assert110(stream.GameActions[0].Arguments.Contains("-Edition handheld")&&remote.source=="Moonlight"&&remote.remote110&&GameCenter.CanStart90(remote,stream),"Moonlight action");
            Assert110(GameCenter.Filter90(new[]{remote,summary},6).Single()==remote&&GameCenter.Filter90(new[]{remote,summary},0).Single()==summary,"remote filter");
            action.Path="other.exe";
            Assert110(!Module110.Match(game,Module110.Emu)&&!GameCenter.CanStart90(summary,game),"modified actions");
            File.Delete(file);
        }finally{Directory.Delete(folder);}
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
        var frame=new DispatcherFrame();
        var task=CheckDatabase110();
        task.ContinueWith(t=>frame.Continue=false,TaskScheduler.FromCurrentSynchronizationContext());
        Dispatcher.PushFrame(frame);
        task.GetAwaiter().GetResult();
        Console.WriteLine("PASS Luma modules · "+assertions+" SDK checks, 14 platforms, Moonlight, duplicate prevention, save routing and recovery");
    }
}
