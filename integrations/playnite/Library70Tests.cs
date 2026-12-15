using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Playnite.SDK.Models;
using Newtonsoft.Json.Linq;

public sealed partial class LumaCollections {
    static int checks70;
    static void Test70(bool result,string reason){checks70++;if(!result)throw new Exception("Library 70: "+reason);}
    [STAThread]public static void Main(){
        var key=@"Local\Luma.Test115."+Guid.NewGuid();
        Test70(Intro129(0)==0&&Intro129(32)==1&&Intro129(64)==2&&Intro129(34)==2,"startup motion overrides");
        using(var events=new Games115(key)){
            Guid a=Guid.NewGuid(),b=Guid.NewGuid();
            events.Change(a,true);events.Change(b,true);
            using(var mem=System.IO.MemoryMappedFiles.MemoryMappedFile.OpenExisting(key))
            using(var v=mem.CreateViewAccessor()){
                var bytes=new byte[16];
                v.ReadArray(16,bytes,0,16);
                Test70(v.ReadInt32(4)==2&&new Guid(bytes)==b,"two games");
                events.Change(b,false);v.ReadArray(16,bytes,0,16);
                Test70(v.ReadInt32(4)==1&&new Guid(bytes)==a,"fallback");
                events.Change(a,false);Test70(v.ReadInt32(0)==0,"empty on exit");
            }
        }
        var root=Path.Combine(Path.GetTempPath(),"luma-catalog-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try{
            var folder=Path.Combine(root,"Console");
            string file=Path.Combine(folder,"library.json");
            var p=Guid.NewGuid();var emu=Guid.NewGuid();var id=Guid.NewGuid();
            var platforms=new Dictionary<Guid,string>{{p,"Consola 1"}};
            var emulators=new Dictionary<Guid,string>{{emu,"Prueba local"}};
            var game=new Game("Horizonte"){Id=id,PluginId=SteamLibraryId,GameId="128",Hidden=true,Favorite=true,Playtime=4567,PlayCount=21,LastActivity=new DateTime(2026,7,14,11,12,13,DateTimeKind.Utc),PlatformIds=new List<Guid>{p}};
            Test70(Summary70(game,platforms,emulators)==null,"hidden");
            game.Hidden=false;
            game.InstallDirectory=@"g:\private\games";game.IsInstalled=true;game.InstallSize=8796110112UL;
            var row=Summary70(game,platforms,emulators);
            Test70(row.drive=="G:"&&row.size==8796110112L,"local metadata without path");
            game.IsInstalled=false;game.InstallDirectory=@"\\remote\private";
            Test70(Summary70(game,platforms,emulators).drive=="","network paths are never shared");
            row.installed=false;row.drive="";
            Test70(row.source=="Steam"&&row.storeId=="128"&&row.favorite&&row.platform=="Consola 1","identity");
            Test70(row.seconds==4567&&row.plays==21&&row.last.EndsWith("Z"),"history");
            Test70(row.total==-1&&row.unlocked==-1,"unknown");
            Test70(GameCenter.PlayTime70(4567)=="1 h 16 min"&&GameCenter.PlayTime70(1)=="< 1 min","time");
            Test70(Stream70.WebPort("port = 47989")==47990&&Stream70.WebPort("name = 47989")==0&&Stream70.WebPort("port=65535")==0,"stream");
            var image=Path.Combine(root,"thumb.jpg");
            File.WriteAllText(image,"x");
            Test70(Cover70(root,"thumb.jpg")==image&&Cover70(root,image)==image,"local cover");
            Test70(Cover70(root,@"..\thumb.jpg")==""&&Cover70(root,@"\\host\secret\art.jpg")==""&&Cover70(root,@"https://site/art.png")==""&&Cover70(folder,image)=="","foreign cover");
            row.emulation="private";row.total=10;row.unlocked=2;
            var initial=new Shelf70();initial.games.Add(row);
            SaveShelf70(folder,initial);
            var json=File.ReadAllText(file);
            Test70(!json.Contains("private")&&!json.Contains("emulation")&&!json.Contains("provider"),"unpublished metadata");
            Test70(JObject.Parse(json)["games"][0].Children().Count()==16&&File.ReadAllBytes(file)[0]==123,"contract");
            var next=ReadShelf70(file);var changed=next.games.Single();
            changed.unlocked++;changed.installed=true;
            var played=EventFor70(changed.id,"play","En partida");
            var friend=EventFor70(null,"friend","Steam · Actividad de amigos");
            Reconcile70(initial,next,new[]{played,friend,played});
            Test70(next.events.Select(e=>e.kind).OrderBy(k=>k).SequenceEqual(new[]{"achievement","friend","install","play"}),"history");
            SaveShelf70(folder,next);
            Test70(ReadShelf70(file).events.Count==4&&Directory.GetFiles(folder).Length==1,"atomic replace");
            var clean=new Shelf70();
            Reconcile70(next,clean,new Event70[0]);
            Test70(clean.events.Count==1&&clean.events[0].kind=="friend","hidden records");
            Reconcile70(next,clean,Enumerable.Range(1,77).Select(i=>EventFor70(null,"friend","Steam")));
            Test70(clean.events.Count==48,"limit");
            File.WriteAllText(file,"{");
            Test70(ReadShelf70(file).games.Count==0,"interrupted");
            game.GameActions=new System.Collections.ObjectModel.ObservableCollection<GameAction>{new GameAction{IsPlayAction=true,Type=GameActionType.Emulator,EmulatorId=emu}};
            Test70(Summary70(game,platforms,emulators).emulatorReady,"emulator");
            emulators.Clear();
            Test70(!Summary70(game,platforms,emulators).emulatorReady,"unlinked");
            game.PluginId=Guid.Empty;game.GameId=@"D:\private.exe";
            Test70(Summary70(game,platforms,emulators).storeId=="","manual game");
            Console.WriteLine("PASS library 8.0 · "+checks70+" checks, activity, privacy, history, emulation, streaming and atomic export");
        }finally{
            var dir=Path.Combine(root,"Console");var lib=Path.Combine(dir,"library.json");
            if(File.Exists(lib))File.Delete(lib);
            if(Directory.Exists(dir))Directory.Delete(dir);
            File.Delete(Path.Combine(root,"thumb.jpg"));
            Directory.Delete(root);
        }
    }
}
