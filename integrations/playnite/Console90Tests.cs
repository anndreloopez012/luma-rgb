using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Newtonsoft.Json.Linq;
using Playnite.SDK.Models;

public sealed partial class LumaCollections {
    // Isolated fixtures. No SDK instance, client, account, device or network.
    static int checks90;
    static void Expect90(bool ok,string name){
        ++checks90;
        if(!ok)throw new Exception("Console 90 · "+name);
    }
    [STAThread] public static void Main(){
        var id=Guid.NewGuid();
        var game=new Game("Horizonte"){Id=id,GameId="128",PluginId=SteamLibraryId,IsInstalled=true};
        var a=new Game70{id=id.ToString("D"),provider=SteamLibraryId,storeId="128",name="Horizonte",favorite=true,installed=true,total=12,unlocked=4,last="2025-12-01T00:00:00Z"};
        var b=new Game70{name="Pasaje",installed=true,total=3,unlocked=2,last="2026-01-01T00:00:00Z",emulation="Emulador de prueba"};
        var c=new Game70{name="Aurora",total=8,unlocked=8};
        var d=new Game70{name="Islas",total=4,unlocked=-1};
        var list=new[]{a,b,c,d};
        var alternate=new Game70{name=" horizonte ",remote110=true,installed=true,source="Moonlight"};
        Expect90(GameCenter.Alternate127(list,alternate)==a&&GameCenter.Alternate127(list,a)==null,"review only exact remote alternate");
        Expect90(GameCenter.Alternate127(new[]{a,a},alternate)==null,"ambiguous alternate hidden");
        alternate.downloading=true;
        Expect90(GameCenter.Alternate127(new[]{alternate},a)==null,"do not show unfinished copy");
        Expect90(GameCenter.Filter90(list,0).SequenceEqual(new[]{b,a}),"installed");
        Expect90(GameCenter.Filter90(list,1).SequenceEqual(new[]{b,a}),"recent");
        Expect90(GameCenter.Filter90(list,2).Single()==a,"favorite");
        Expect90(GameCenter.Filter90(list,3).SequenceEqual(new[]{b,a}),"remaining, complete, unknown");
        Expect90(GameCenter.Filter90(list,4).Single()==b,"emulator");
        Expect90(GameCenter.Filter90(list,5).SequenceEqual(new[]{c,a,d,b}),"all");
        Expect90(GameCenter.CanStart90(a,game)&&!GameCenter.CanStart90(a,null),"play");
        game.Hidden=true;Expect90(!GameCenter.CanStart90(a,game),"hidden");game.Hidden=false;
        game.PluginId=XboxPlugin;Expect90(!GameCenter.CanStart90(a,game),"changed provider");game.PluginId=SteamLibraryId;
        game.GameId="129";Expect90(!GameCenter.CanStart90(a,game),"changed product");game.GameId="128";
        game.IsInstalling=true;Expect90(!GameCenter.CanStart90(a,game),"busy");game.IsInstalling=false;
        a.downloading=true;Expect90(!GameCenter.CanStart90(a,game),"transfer");a.downloading=false;
        a.emulation="Consola";a.emulatorReady=true;
        Expect90(!GameCenter.CanStart90(a,game),"missing emulator");
        game.GameActions=new System.Collections.ObjectModel.ObservableCollection<GameAction>{new GameAction{IsPlayAction=true,Type=GameActionType.Emulator,EmulatorId=Guid.NewGuid()}};
        Expect90(GameCenter.CanStart90(a,game),"emulator link");
        var people=new[]{new{state="ingame",game=" HORIZONTE "},new{state="offline",game="Horizonte"},new{state="ingame",game="Horizonte 2"}};
        Expect90(GameCenter.Together90(people,"Horizonte")==1&&GameCenter.Together90(null,"Horizonte")==0,"same game");
        Expect90(Stream70.Catalog("{'apps':[{'name':'Playnite · Luma'}]}"),"published app");
        Expect90(!Stream70.Catalog("{'apps':[{'name':'anotherPlaynite','cmd':'Playnite'}]}")&&!Stream70.Catalog("bad")&&!Stream70.Catalog(null),"no inferred app");
        const string pid="9NKX70BBCDRN",pfn="Demo.Game_8wekyb3d8bbwe";
        var reply=JObject.Parse(@"{'BigIds':['9NKX70BBCDRN'],'Products':[{'ProductKind':'Game','ProductId':'9NKX70BBCDRN','Properties':{'PackageFamilyName':'Demo.Game_8wekyb3d8bbwe'},'LocalizedProperties':[{'ProductTitle':'Demo'}],'MarketProperties':[{'Markets':['GT']}]}]}");
        var product=InstallBackend.MatchProduct(reply,pid,"GT");
        Expect90(product!=null&&product.Addresses(pfn)&&product.Addresses(pid.ToLowerInvariant())&&!product.Addresses("9NKX70BBCDRX"),"commercial ID and package");
        Expect90(InstallBackend.MatchProduct(reply,pfn,"GT")!=null&&InstallBackend.MatchProduct(reply,pid,"US")==null,"regional offer");
        Expect90(InstallBackend.MatchProduct(reply,"Other_8wekyb3d8bbwe","GT")==null,"foreign product");
        ((JArray)reply["Products"]).Add(reply["Products"][0].DeepClone());
        Expect90(InstallBackend.MatchProduct(reply,pid,"GT")==null,"ambiguous product");
        reply["Products"][1].Remove();reply["Products"][0]["Properties"]["PackageFamilyName"]="bad/";
        Expect90(InstallBackend.MatchProduct(reply,pid,"GT")==null,"bad package");
        var manifest=JObject.Parse(@"{'Data':{'PackageIdentifier':'9NKX70BBCDRN','Versions':[{'Installers':[{'InstallerType':'msstore','MSStoreProductIdentifier':'9NKX70BBCDRN','PackageFamilyName':'Demo.Game_8wekyb3d8bbwe'}]}]}}");
        Expect90(InstallBackend.Offered(product,manifest),"registered store only");
        var entry=manifest["Data"]["Versions"][0]["Installers"][0];
        entry["InstallerType"]="exe";
        Expect90(!InstallBackend.Offered(product,manifest),"foreign installer");
        entry["InstallerType"]="msstore";entry["MSStoreProductIdentifier"]="9NKX70BBCDRX";
        Expect90(!InstallBackend.Offered(product,manifest),"stale offer");
        string args=InstallBackend.Arguments(pid);
        Expect90(args.Contains("--no-upgrade")&&args.Contains("--source msstore")&&!args.Contains("accept")&&!args.Contains("force"),"no auto consent");
        IntPtr h=new IntPtr(123);
        Expect90(CanReturn90(h,h,"Instalar","Instalar","Steam"),"explicit return");
        Expect90(!CanReturn90(h,IntPtr.Zero,"Install","Install","Steam")&&!CanReturn90(h,h,"Install","Instalar","Steam"),"changed focus");
        Expect90(!CanReturn90(h,h,"Install billing","Install billing","GOG")&&!CanReturn90(h,h,"Xbox","Xbox","Xbox"),"account or launcher");
        var now=DateTime.UtcNow;var r=new Receipt90{game=id,provider=SteamLibraryId,key="128",source="Steam",started=now};
        Expect90(r.Current(game),"valid target");game.Hidden=true;Expect90(!r.Current(game),"no visibility");game.Hidden=false;
        r.Observe(false,false,false,null,now);Expect90(!r.done&&!r.download&&r.percent<0,"pending is not a transfer");
        r.Observe(false,true,false,null,now);Expect90(r.download&&r.percent<0,"SDK transfer");
        const string acf="\"AppState\"\n{\n\"appid\" \"128\"\n\"StateFlags\" \"1024\"\n\"BytesDownloaded\" \"24\"\n\"BytesToDownload\" \"100\"\n}";
        var state=InstallBackend.Manifest(acf,"128","D:");
        r.Observe(false,false,false,state,now);Expect90(r.download&&r.percent==24,"exact bytes");
        r.Observe(false,false,false,InstallBackend.Manifest(acf.Replace("1024","512"),"128","D:"),now);
        Expect90(r.stage==Stage90.Paused&&r.percent==24,"paused");
        r.Observe(false,false,false,InstallBackend.Manifest(acf,"127","D:"),now.AddMinutes(4));
        Expect90(!r.download&&r.stage==Stage90.Unknown,"unconfirmed");
        r.Observe(true,false,false,null,now);Expect90(r.stage==Stage90.Installed&&r.percent==100,"late SDK confirmation");
        r=new Receipt90{source="GOG",started=now};
        r.Observe(false,false,false,new InstallBackend.Status("En el disco",""),now);
        Expect90(!r.download&&!r.done&&r.stage==Stage90.Local,"disk evidence is not SDK");
        r.Observe(false,false,true,null,now);Expect90(r.stage==Stage90.Cancelled&&r.done,"cancelled");
        r=new Receipt90{started=now};r.Observe(false,true,false,state,now.AddHours(13));
        Expect90(r.stage==Stage90.Unknown,"bound tracking");
        var folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"covers-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        string cover=Path.Combine(folder,"demo.png");
        try{
            var png=new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(BitmapSource.Create(4,5,96,96,PixelFormats.Bgra32,null,new byte[80],16)));
            using(var f=File.Create(cover))png.Save(f);
            var loaded=GameCenter.Decode90(folder,cover);
            Expect90(loaded!=null&&loaded.IsFrozen,"valid local artwork");
            Expect90(GameCenter.Decode90(Path.Combine(folder,"sub"),cover)==null,"only inside approved root");
            File.WriteAllText(cover,"not an image");Expect90(GameCenter.Decode90(folder,cover)==null,"damaged artwork");
        }finally{if(File.Exists(cover))File.Delete(cover);Directory.Delete(folder);}
        Console.WriteLine("PASS Console 90 · "+checks90+" isolated checks");
    }
}
