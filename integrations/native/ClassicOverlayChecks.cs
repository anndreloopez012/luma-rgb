using System;
using System.Linq;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Data=Luz.GameData156;
using Game=NativeLibrary159.Entry;
using Badge=NativeCommunity160.Item;
using Badges=NativeCommunity160.Result;

internal sealed partial class ClassicHost {
    // No process enumeration, store access, play sessions, requests or persistence.
    internal static void VerifyOverlay(){
        long birth=DateTime.UtcNow.AddMinutes(-1).Ticks;
        var game=new Game("steam_42","Órbita","Steam","","",()=>{throw new InvalidOperationException();}){token="42"};
        var other=new Game("steam_43","Órbita","Steam","","",()=>{throw new InvalidOperationException();}){token="43"};
        var cloud=ClassicRemote.ProbeStream();
        var opened=Data.FromNative161(game,222,birth);
        var streamed=Data.FromNative161(cloud,225,birth);
        Require(opened!=null&&opened.id==game.guid&&opened.pid==222&&opened.born==birth&&opened.cover!=""&&
            opened.background!=""&&opened.logo!=""&&opened.platform=="PC (Windows)"&&
            opened.guide=="https://steamcommunity.com/app/42/guides/","in-game native identity, artwork and guides");
        Require(streamed!=null&&streamed.id==cloud.guid&&streamed.store=="Moonlight"&&
            streamed.platform==ClassicRemote.Platform&&streamed.guide=="","stream session does not inherit local metadata");
        Require(Data.FromNative161(game,4,birth)==null&&Data.FromNative161(game,222,0)==null&&
            Data.FromNative161(new Game("steam_77","Offline","Steam","","",null),222,birth)==null,"no stale or uninstalled session");
        var current=new Context{id=game.id,guid=game.guid,process=222,birth=birth};
        Require(current.Matches(game,opened)&&!current.Matches(other,opened)&&!current.Matches(game,streamed)&&
            !current.Matches(game,Data.FromNative161(game,222,birth-1))&&
            !current.Matches(game,Data.FromNative161(game,223,birth)),"PID and birth, never title");
        var url=NativeCommunity160.SteamIcon("42","example.png");
        var badges=new Badges{unlocked=1,total=3,items=new[]{
            new Badge{title="Descubrir",detail="Encuentra una estrella",unlocked=true,icon=url,date=1600000000L},
            new Badge{title="Oculto",detail="Privado",hidden=true,icon=url},
            new Badge{title="Ajeno",detail="Otra entrega",icon=NativeCommunity160.SteamIcon("43","example.png")},
            new Badge{title="Control de tienda",action="steam.awards"}
        }};
        opened.Apply161(other,"ajeno",badges,100,7);
        Require(opened.Revision==-1&&opened.awards.Length==0,"no cross-title overlay");
        opened.Apply161(game,"Historia\nPartida",badges,137,8);
        Require(opened.Revision==8&&opened.seconds==137&&opened.description=="Historia\nPartida"&&opened.total==3&&
            opened.unlocked==1&&opened.awards.Length==3&&opened.RequestIcons(),"native progress and action filtering");
        Require(opened.awards[0].icon!=""&&opened.awards[0].icon==url&&opened.awards[0].date!="","trusted visible medal");
        var secret=opened.awards[1];
        Require(secret.hidden&&secret.icon==""&&secret.name=="Logro oculto"&&secret.description==""&&
            opened.Icon(secret)==null&&opened.awards[2].icon==""&&opened.Icon(new Data.Award156{icon=url})==null,
            "hidden, foreign and forged medals excluded");
        streamed.Apply161(cloud,"",new Badges{total=12,unlocked=-1},-1,9);
        Require(streamed.total==12&&streamed.unlocked==-1&&streamed.seconds==-1&&!streamed.RequestIcons(),"unknown is not zero");
        var pixels=Enumerable.Repeat((byte)255,64*32*4).ToArray();
        var bitmap=BitmapSource.Create(64,32,96,96,PixelFormats.Pbgra32,null,pixels,64*4);bitmap.Freeze();
        using(var image=Data.Detached161(bitmap,32,32))
            Require(image.Width==32&&image.Height==16&&image.GetPixel(1,1).A==255,"WPF cover to detached WinForms bitmap");
    }
}
