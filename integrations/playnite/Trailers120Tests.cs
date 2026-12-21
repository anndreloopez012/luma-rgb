// Offline fixtures. No contact with Steam, account, browser, media device or game client.
using System;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Newtonsoft.Json.Linq;
using Playnite.SDK.Models;

public sealed partial class LumaCollections {
    static void Assert120(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
    static void FixtureFiles120(){
        var dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"Luma-PreviewTest-"+Guid.NewGuid().ToString("N")));
        var id=Guid.NewGuid();
        try{
            var videos=Path.Combine(dir.FullName,"Videos");
            var local=Directory.CreateDirectory(Path.Combine(videos,"Luma",id.ToString("D")));
            var plug=Directory.CreateDirectory(Path.Combine(dir.FullName,"ExtraMetadata","Games",id.ToString("D")));
            var one=Path.Combine(local.FullName,"Trailer.mp4");
            var two=Path.Combine(plug.FullName,"VideoTrailer.mp4");
            var token=CancellationToken.None;
            File.WriteAllText(one,"selection");
            File.WriteAllText(two,"");
            Assert120(LocalPreview120(id,dir.FullName,videos,token)==one,"local user video before network");
            File.WriteAllText(two,"fixture");
            Assert120(LocalPreview120(id,dir.FullName,videos,token)==two,"ExtraMetadata priority");
            Assert120(LocalPreview120(Guid.NewGuid(),dir.FullName,videos,token)==null,"different game");
            bool cancelled=false;
            try{LocalPreview120(id,dir.FullName,videos,new CancellationToken(true));}catch(OperationCanceledException){cancelled=true;}
            Assert120(cancelled,"cancelled scan");
        }finally{dir.Delete(true);}
    }
    static void FixtureSteam120(){
        Assert120(PreviewModeFrom120("unknown")==PreviewMode120.Local&&PreviewModeFrom120("off")==PreviewMode120.Off,"safe mode");
        string q=SteamPreviewQuery120(PreviewMode120.Steam,SteamLibraryId,"620","GT");
        Assert120(q!=null&&q.StartsWith("https://api.steampowered.com/")&&Uri.UnescapeDataString(q).Contains("\"appid\":620"),"scoped public ID");
        Assert120(SteamPreviewQuery120(PreviewMode120.Local,SteamLibraryId,"620","GT")==null&&
            SteamPreviewQuery120(PreviewMode120.Off,SteamLibraryId,"620","GT")==null&&
            SteamPreviewQuery120(PreviewMode120.Steam,Guid.NewGuid(),"620","GT")==null&&
            SteamPreviewQuery120(PreviewMode120.Steam,SteamLibraryId,"620&cc=xx","GT")==null&&
            SteamPreviewQuery120(PreviewMode120.Steam,SteamLibraryId,"620","!")==null,"consent, source, app and country guards");
        const string path="620/3746/0f4bee66d490b637707ac4fca3e850f2cc2d3b2a/1750108721/microtrailer.mp4";
        var file=new JObject{{"filename",path},{"type","video/mp4"}};
        var trailer=new JObject{{"all_ages",true},{"microtrailer",new JArray(file)}};
        var item=new JObject{{"id",620},{"appid",620},{"success",1},{"item_type",0},{"visible",true},
            {"trailers",new JObject{{"highlights",new JArray(trailer)}}}};
        var sample=new JObject{{"response",new JObject{{"store_items",new JArray(item)}}}};
        Assert120(SteamPreview120("620",sample)=="https://video.akamai.steamstatic.com/store_trailers/"+path,"official MP4");
        Assert120(SteamPreview120("600",sample)==null&&SteamPreview120("620",null)==null,"missing or wrong app");
        foreach(var invalid in new[]{"https://example.org/trailer.mp4","../"+path,path.Replace("620/","999/"),path+"?ref=1"}){
            file["filename"]=invalid;
            Assert120(SteamPreview120("620",sample)==null,"reject unsafe path");
        }
        file["filename"]=path;
        trailer["all_ages"]=false;
        Assert120(SteamPreview120("620",sample)==null,"no all-age asset");
        trailer["all_ages"]=true;
        item["visible"]=false;
        Assert120(SteamPreview120("620",sample)==null,"hidden game");
        var player=SilentPlayer120();
        Assert120(player.IsMuted&&player.Volume==0&&!player.Focusable&&!player.IsHitTestVisible,"silent and no input capture");
    }
    internal sealed partial class GameCenter {
        [STAThread] public static void Main(){
            var app=new Application();
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
            FixtureFiles120();FixtureSteam120();
            var friend=new {steamid="76561198000000001",state="online",name="Ana",game=""};
            var active=new {steamid="76561198000000002",state="ingame",name="Belén",game="Portal 2"};
            var list=new object[]{friend,active,active,new {steamid="76561198000000003",state="offline"},new {steamid="invalid",state="ingame"}};
            Assert120(Friends120(list,false).SequenceEqual(new object[]{active,friend}),"in-game priority and dedup");
            Assert120(Friends120(list,true).Single()==active&&Status120(active)=="Jugando a Portal 2","playing filter");
            var owner=(LumaCollections)FormatterServices.GetUninitializedObject(typeof(LumaCollections));
            owner.market="GT";owner.previewMode120=PreviewMode120.Local;
            owner.running=true;owner.artActive=true;owner.dispatcher=Dispatcher.CurrentDispatcher;
            owner.previewClock120=new DispatcherTimer();
            var mp4=new byte[32];mp4[4]=102;mp4[5]=116;mp4[6]=121;mp4[7]=112;
            Assert120(BufferPreview120(null,CancellationToken.None)==null&&BufferPreview120(new byte[32],CancellationToken.None)==null,"no missing clip or HTML");
            bool stopped=false;
            try{BufferPreview120(mp4,new CancellationToken(true));}catch(OperationCanceledException){stopped=true;}
            Assert120(stopped,"cancel before buffering");
            string clipFile=owner.previewFile120=BufferPreview120(mp4,CancellationToken.None);
            Assert120(File.ReadAllBytes(clipFile).SequenceEqual(mp4),"bounded temporary stream");
            owner.CancelPreview120();
            Assert120(owner.previewFile120==null&&!File.Exists(clipFile),"preview cleanup");
            Assert120(OfficialClip120("https://example.org/a.mp4",CancellationToken.None).Result==null,"trusted media only");
            var game=new Game("Fixture");
            owner.SelectTrailer120(game);
            Assert120(owner.previewClock120.IsEnabled&&owner.previewGame120==game,"preview scheduled");
            owner.previewPending120=new CancellationTokenSource();var before=owner.previewPending120.Token;
            owner.GalleryTrailer120(null,true);
            Assert120(before.IsCancellationRequested&&!owner.previewClock120.IsEnabled,"gallery cancels preview");
            owner.GalleryTrailer120(game,false);
            Assert120(owner.previewClock120.IsEnabled,"return to shelf");
            owner.StopTrailers120();
            Assert120(owner.previewClock120==null&&owner.previewGame120==null,"release");
            owner.running=false;owner.artActive=false;
            var ui=new GameCenter(owner,new Game("Fixture"));
            ui.Show(new Grid(),1);
            ui.FriendMeter120(0,1);ui.FriendMeter120(1,1);ui.FriendMeter120(2,4);
            Assert120(ui.socialKeys.Contains("invite")&&ui.socialView120=="","invite shortcut when unlinked");
            ui.Select(ui.socialKeys.IndexOf("invite"));ui.ExtraAction();
            Assert120(ui.socialView120=="invite"&&ui.socialKeys.Contains("xbox")&&ui.socialKeys.Contains("steam"),"Y opens invitation choices");
            ui.GoBack();Assert120(ui.socialView120==""&&ui.socialKeys[ui.cursor]=="invite","restore focus");
            ui.socialView120=active.steamid;ui.socialKeys.Clear();
            ui.SocialDetail120(null,new object[]{active},false);
            Assert120(ui.socialKeys.Contains("profile")&&!ui.socialKeys.Contains("chat"),"no fake chat");
            ui.socialKeys.Clear();ui.SocialDetail120(null,new object[0],true);
            Assert120(ui.socialKeys.SequenceEqual(new[]{"return"}),"disconnected friend");
            ui.Load(7);
            Assert120(ui.socialView120==""&&ui.socialKeys.Contains("trailers")&&ui.socialKeys.Contains("trailers-steam"),"settings");
            ui.Close();
            Console.WriteLine("OK: silent trailers, consent, game isolation, controller actions, activity and invitations.");
        }
    }
}
