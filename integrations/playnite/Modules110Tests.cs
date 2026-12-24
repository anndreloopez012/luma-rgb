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
    static async Task CheckDatabase110(string folder){
        var platforms=new List<Platform>{new Platform("Nintendo Switch")};
        var user=new Game("Mi juego"){Favorite=true,IsInstalled=true};
        var games=new List<Game>{user};
        var sources=new List<GameSource>();
        var presets=new List<FilterPreset>();
        int copies=0;
        var data=new Proxy110<IGameDatabaseAPI>((method,args)=>{
            switch(method){
                case "get_IsOpen":return true;
                case "get_Platforms":return Collection110(platforms);
                case "get_Games":return Collection110(games);
                case "get_Sources":return Collection110(sources);
                case "get_FilterPresets":return Collection110(presets);
                case "BufferedUpdate":return new Buffer110();
                case "GetFileStoragePath":return folder;
                case "GetFullFilePath":return Path.Combine(folder,(string)args[0]);
                case "AddFile":
                    var name="copied-"+(++copies)+".png";
                    File.Copy((string)args[0],Path.Combine(folder,name));
                    return name;
                default:throw new Exception("Unhandled SDK operation "+method);
            }
        }).Value;
        var api=new Proxy110<IPlayniteAPI>((method,args)=>{if(method=="get_Database")return data;throw new Exception(method);}).Value;
        var owner=(LumaCollections)FormatterServices.GetUninitializedObject(typeof(LumaCollections));
        typeof(LumaCollections).GetField("api",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(owner,api);
        owner.dispatcher=Dispatcher.CurrentDispatcher;owner.running=true;
        var copy=new Game("Mi juego"){Id=user.Id,Favorite=true};
        owner.ToggleFavorite118(copy);
        Assert110(!user.Favorite&&!copy.Favorite&&games.Count==1,"remove favorite by ID");
        owner.ToggleFavorite118(user);
        Assert110(user.Favorite&&user.IsInstalled,"restore favorite without other changes");
        var absent=new Game("Removed"){Id=Guid.NewGuid()};
        owner.ToggleFavorite118(absent);
        Assert110(!absent.Favorite&&games.Count==1,"removed game ignored");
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
        Assert110(sorted.Take(6).SequenceEqual(new[]{"Instalados","Recientes","Favorites","Steam","Xbox Game Pass",Module110.Remote})&&sorted.Count(p=>p=="Instalados")==1,"filter order");
        Assert110(Module110.Systems.All(p=>sorted.Count(t=>t==p)==1)&&!Plan(games,platforms,links,presets).Any(),"14 platform tabs, idempotent");
        // Start from an existing library without an import history (1.15.0).
        owner.metadata111=Path.Combine(folder,"test-ledger.json");
        var poster=Path.Combine(folder,"placeholder.png");
        var official=Path.Combine(folder,"art.png");
        File.WriteAllBytes(poster,new byte[]{1,2});
        File.WriteAllBytes(official,new byte[]{3,4});
        var old=emu.Select(r=>games.Single(g=>g.Id==Module110.ManagedKey(Module110.Emu,r.id))).ToArray();
        old[0].Name="Mi edición";old[0].CoverImage="foto.jpg";
        old[4].Favorite=true;old[4].Playtime=188;
        for(int i=0;i<emu.Count;i++){
            emu[i].previousName=emu[i].name;emu[i].name="Nombre "+i;
            emu[i].cover=poster;emu[i].generated=true;
        }
        Assert110(await owner.Apply110(Module110.Emu,emu,folder)&&File.Exists(owner.metadata111),"migrate and store ownership");
        Assert110(old[0].Name=="Mi edición"&&old[0].CoverImage=="foto.jpg","preserve manual metadata");
        Assert110(old[4].Name==emu[4].name&&old[4].Favorite&&old[4].Playtime==188,"migrate without resetting history");
        Assert110(copies==emu.Count-1&&old.Skip(1).All(g=>File.Exists(Path.Combine(folder,g.CoverImage))),"attach generated covers once");
        string edited=old[2].CoverImage,original=old[4].CoverImage;
        old[1].Name="Elegido";old[1].CoverImage="manual.jpg";
        File.WriteAllBytes(Path.Combine(folder,edited),new byte[]{5,6});
        foreach(var r in emu){r.name+=" corregido";r.cover=official;r.generated=false;}
        Assert110(await owner.Apply110(Module110.Emu,emu,folder),"next refresh reads ownership from disk");
        Assert110(old[1].Name=="Elegido"&&old[1].CoverImage=="manual.jpg"&&old[2].CoverImage==edited,"manual and in-place edits protected");
        Assert110(old[4].Name==emu[4].name&&old[4].CoverImage!=original&&
            File.ReadAllBytes(Path.Combine(folder,old[4].CoverImage)).SequenceEqual(File.ReadAllBytes(official)),"upgrade poster to real art");
        Assert110(await owner.Apply110(Module110.Emu,emu,folder)&&copies==2*emu.Count-4,"no duplicate art");
        emu[4].cover=poster;emu[4].generated=true;
        Assert110(await owner.Apply110(Module110.Emu,emu,folder)&&copies==2*emu.Count-4,"never downgrade artwork");
        var newRow=new Module110.Row{id="new1",name="New",platform="Nintendo Switch",cover=official};
        int previousCopies=copies;
        emu.Add(newRow);
        Assert110(await owner.Apply110(Module110.Emu,emu,folder)&&copies==previousCopies+1,"initial real cover");
        newRow.name="Newer";
        Assert110(await owner.Apply110(Module110.Emu,emu,folder)&&games.Single(g=>g.Id==Module110.ManagedKey(Module110.Emu,newRow.id)).Name=="Newer","fresh import follows updates");
        owner.modules110=new Module110.Options("desktop","stream");
        owner.UpdateModuleTabs110();
        Assert110(!presets.Single(p=>p.Name==Module110.Remote).ShowInFullscreeQuickSelection,"desktop stream filter hidden");
        owner.running=false;
    }
    [STAThread] public static void Main(){
        var config=new Module110.Options("desktop","stream,emulators");
        Assert110(!config.Imports(Module110.Stream)&&config.Imports(Module110.Emu),"desktop imports");
        var client=new Module110.Options("handheld","stream,controllers");
        var now127=DateTime.UtcNow;
        Assert110(ShouldSync127(client,false,true,now127,now127),"configured client reconnect");
        Assert110(!ShouldSync127(client,false,false,now127,now127)&&!ShouldSync127(config,false,true,now127,now127)&&
            !ShouldSync127(client,true,true,now127,now127)&&!ShouldSync127(client,false,true,now127,now127.AddMinutes(1)),"no background sync in game, without profile, on host or during cooldown");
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
            var review=Path.Combine(folder,"review127.txt");
            var id127=Guid.NewGuid();
            File.WriteAllText(review,id127.ToString("D"));
            Assert110(ConsumeReview127(folder,DateTime.UtcNow)==id127&&ConsumeReview127(folder,DateTime.UtcNow)==Guid.Empty,"review once by id");
            File.WriteAllText(review,id127.ToString("D"));
            Assert110(ConsumeReview127(folder,DateTime.UtcNow.AddSeconds(100))==Guid.Empty,"expired review");
            File.WriteAllText(review,"other.exe /start");
            Assert110(ConsumeReview127(folder,DateTime.UtcNow)==Guid.Empty,"no command in review");
            string json="{\"games\":[{\"id\":\"switch_abc\",\"name\":\"Prueba {Name} -Path bad\",\"platform\":\"Nintendo Switch\",\"path\":\"bad.exe\",\"cover\":\"https://invalid/cover\"}]}";
            var row=Module110.Parse(Module110.Emu,json,folder).Single();
            Assert110(row.cover=="","no external artwork");
            var tagged=Module110.Parse(Module110.Emu,json.Replace("[{","[{\"previousName\":\"  A\\rB  \",\"generated\":true,"),folder).Single();
            Assert110(tagged.generated&&tagged.previousName=="AB"&&!row.generated&&row.previousName=="","legacy and current artwork contracts");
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
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
            var frame=new DispatcherFrame();
            var task=CheckDatabase110(folder);
            task.ContinueWith(t=>frame.Continue=false,TaskScheduler.FromCurrentSynchronizationContext());
            Dispatcher.PushFrame(frame);
            task.GetAwaiter().GetResult();
        }finally{
            foreach(var file in Directory.GetFiles(folder))File.Delete(file);
            Directory.Delete(folder);
        }
        Console.WriteLine("PASS Luma modules · "+assertions+" SDK checks, 14 platforms, Moonlight, duplicate prevention, save routing and recovery");
    }
}
