using System;
using System.Runtime.Serialization;
using System.Windows;
using System.Windows.Threading;
using System.IO.MemoryMappedFiles;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Text;
using Newtonsoft.Json.Linq;
using Playnite.SDK.Models;

public sealed partial class LumaCollections {
    static int n;
    static void Check(bool value,string title){
        ++n;if(!value)throw new Exception("Return145 "+title);
    }
    [STAThread] public static void Main(){
        var app=new Application();
        var id=Guid.NewGuid();
        var game=new Game("Solsticio"){Id=id,GameId="1234",PluginId=SteamLibraryId,IsInstalled=true,IsRunning=true};
        Func<bool> accepts=()=>Return145.Match(game,id,SteamLibraryId,"1234",1,1);
        Check(accepts(),"same live session");
        Check(!Return145.Match(game,id,SteamLibraryId,"1234",1,0),"profile switched");
        Check(!Return145.Match(game,Guid.NewGuid(),SteamLibraryId,"1234",1,1),"different GUID");
        Check(!Return145.Match(game,id,XboxPlugin,"1234",1,1),"store changed");
        Check(!Return145.Match(game,id,SteamLibraryId,"123",1,1),"product changed");
        game.Hidden=true;Check(!accepts(),"hidden");game.Hidden=false;
        game.IsRunning=false;Check(!accepts(),"exited");game.IsRunning=true;
        game.IsUninstalling=true;Check(!accepts(),"removing");game.IsUninstalling=false;
        IntPtr patcher=new IntPtr(11),render=new IntPtr(12),other=new IntPtr(13);
        Func<IntPtr,bool> valid=h=>h==render;
        Check(Return145.ResolveWindow156(patcher,valid,()=>IntPtr.Zero)==IntPtr.Zero&&accepts(),
            "no focus while a patcher has gone away, same game session still current");
        Check(Return145.ResolveWindow156(patcher,valid,()=>render)==render,"bind replacement render window of pinned process");
        Check(Return145.ResolveWindow156(IntPtr.Zero,valid,()=>other)==IntPtr.Zero,"reject unrelated replacement");
        Check(Return145.ResolveWindow156(render,valid,()=>{throw new Exception("redundant query");})==render,
            "no replacement or process lookup while exact window is live");
        long ticks=DateTime.UtcNow.Ticks;
        var summary=new Game70{id=id.ToString("D"),name="Vía Láctea",platform="Windows",source="Steam",provider=SteamLibraryId,storeId="1234",
            seconds=4567,cover=@"\\server\cover.png"};
        var view=ActiveGame156.Data(summary,444,ticks,ticks+44,"<p>Luna &amp; Sol</p><script>bad()</script>Viaje","Uno<br>Dos");
        Check(view.description=="Luna & Sol\nViaje"&&view.notes=="Uno\nDos"&&view.cover==""&&view.started==ticks+44,"inert local text, no UNC cover");
        Check(view.guide=="https://steamcommunity.com/app/1234/guides/","verified guide link");
        const string official="https://store.steampowered.com/manual/1234/";
        const string manual="https://cdn.akamai.steamstatic.com/steam/apps/1234/manuals/Manual.EN.pdf";
        Check(ActiveGame156.Manual(summary,official)==official&&ActiveGame156.Manual(summary,official.TrimEnd('/'))==official&&
            ActiveGame156.Manual(summary,manual)==manual,"official manual for this game");
        foreach(string bad in new[]{manual+"?q",manual.Replace("1234","987"),manual.Replace("EN","../x"),
            official+"attack",official.Replace("https:","http:"),@"C:\Personal\Private.pdf",null})
            Check(ActiveGame156.Manual(summary,bad)=="","no other manual links or files");
        VerifyIcons156(summary,view,ticks);
        summary.storeId="1234/../../";
        Check(ActiveGame156.Data(summary,444,ticks,ticks,null,new string('x',6100)).guide==""&&ActiveGame156.Plain(new string('x',6100),6000).Length==6000,
            "untrusted links and bounded notes");
        var progress=new SteamProgress{Total=34,Unlocked=7};
        progress.Rows.Add(new AchievementRow{Name="Victoria",Unlocked=true});
        progress.Rows.Add(new AchievementRow{Name="Oculto",Description="Spoiler",Hidden=true});
        using(var output=new ActiveGame156(444,ticks))
        using(var input=MemoryMappedFile.OpenExisting(ActiveGame156.PageName(444,ticks),MemoryMappedFileRights.Read))
        using(var data=input.CreateViewAccessor(0,ActiveGame156.Limit,MemoryMappedFileAccess.Read)){
            output.Update(ActiveGame156.Encode(view,progress));
            int rev=data.ReadInt32(0);
            byte[] body=new byte[data.ReadInt32(4)];
            data.ReadArray(8,body,0,body.Length);
            var json=JObject.Parse(Encoding.UTF8.GetString(body));
            Check(rev==2&&data.ReadInt32(0)==rev&&(int)json["pid"]==444&&(long)json["born"]==ticks&&
                (string)json["id"]==summary.id&&(string)json["title"]==summary.name&&(string)json["notes"]==view.notes,"exact UTF8 page, timestamps and ID");
            Check((int)json["total"]==34&&(int)json["unlocked"]==7&&(bool)json["awards"][0]["unlocked"]&&
                (string)json["awards"][1]["name"]=="Logro secreto"&&(string)json["awards"][1]["description"]=="","preserve authoritative totals and secrets");
            progress.Unknown=true;
            output.Update(ActiveGame156.Encode(view,progress));
            Check(data.ReadInt32(0)==4&&view.total==34&&view.unlocked==-1&&view.awards.Count==0,"unknown progress is not zero");
            progress.Unknown=false;progress.Total=1000;
            for(int j=0;j<998;j++)progress.Rows.Add(new AchievementRow{Name="Galaxy",Description=new string('水',500)});
            var big=ActiveGame156.Encode(view,progress);
            Check(big.Length<=ActiveGame156.Limit-8&&view.total==1000&&view.awards.Count>30&&view.awards.Count<1000,"large Unicode catalog retains totals");
            output.Update(big);output.Dispose();
            Check(data.ReadInt32(0)==0&&data.ReadInt32(4)==0&&data.ReadByte(12)==0,"revoke page with active reader");
        }
        using(var marker=Return145.Presence155(444,ticks)){
            var name=@"Local\Luma.Playnite155.Game.444."+ticks;
            Check(marker!=null&&marker.WaitOne(0)&&IsSet154(name),"session-local marker for exact process lifetime");
            Check(!IsSet154(name+"0")&&Return145.Presence155(0,ticks)==null&&Return145.Presence155(444,ticks)==null,"no duplicate or reused PID");
            marker.Reset();Check(!IsSet154(name),"session revoke");
        }
        var state=new Return145.SleepCycle();
        Check(state.Resume()==0&&!state.Current(0),"wake without a game");
        state.Suspend(false);Check(state.Resume()==0,"unrelated foreground");
        state.Suspend(true);
        int first=state.Resume();
        Check(first!=0&&state.Current(first)&&state.Resume()==0,"resume only once");
        state.Suspend(true);Check(!state.Current(first),"off again during delay");
        int second=state.Resume();Check(second!=first&&state.Current(second),"new wake token");
        for(int i=0;i<32;i++){
            bool expected=i==23;
            bool result=Return145.MayWake((i&1)!=0,(i&2)!=0,(i&4)!=0,(i&8)!=0,(i&16)!=0);
            Check(result==expected,"focus gate "+i);
        }
        var plugin=(LumaCollections)FormatterServices.GetUninitializedObject(typeof(LumaCollections));
        plugin.dispatcher=Dispatcher.CurrentDispatcher;plugin.artActive=true;plugin.running=true;
        plugin.Track145(game,true);
        var ticket=plugin.active145;
        Check(ticket!=null&&ticket.IsGame(id)&&ticket.Current()==null&&!ticket.Focus(null),"unknown window is never activated");
        plugin.Track145(new Game("Other"),false);Check(plugin.active145==ticket,"other session");
        plugin.Track145(game,false);Check(plugin.active145==null&&ticket.Current()==null,"stop");
        game.Hidden=true;plugin.Track145(game,true);Check(plugin.active145==null,"hidden skipped");
        using(var target=new MenuTarget118(game,0))Check(!target.Pinned145(1)&&!target.Pinned145(0),"unverified pid");
        Console.WriteLine("PASS Resume145 · "+n+" isolated identity, lifecycle, sleep and focus checks");
    }
    static void VerifyIcons156(Game70 game,ActiveGame156.Card card,long ticks){
        const string source="https://shared.steamstatic.com/community_assets/images/apps/1234/award.jpg";
        var eligible=new SteamProgress{Total=17,Unlocked=1};
        eligible.Rows.Add(new AchievementRow{Name="Avance",Unlocked=true,Icon=source});
        for(int i=1;i<16;i++)eligible.Rows.Add(new AchievementRow{Name="Secreto",Hidden=true,Icon=source});
        eligible.Rows.Add(new AchievementRow{Name="Meta",Icon=source.Replace("award.jpg","meta.png")});
        var mark=BitmapSource.Create(24,24,96,96,PixelFormats.Pbgra32,null,new byte[24*24*4],96);
        mark.Freeze();
        int calls=0;
        string root=AppDomain.CurrentDomain.BaseDirectory;
        string dir=Path.Combine(root,"456."+ticks),prefix=@"Local\Luma.Playnite156.Awards.456."+ticks;
        using(var updated=new AutoResetEvent(false))
        using(var art=new Artwork156(456,ticks,()=>updated.Set(),()=>true,delegate(string url,CancellationToken token){
            Interlocked.Increment(ref calls);
            return Task.FromResult(mark);
        },root)){
            byte[] bytes=ActiveGame156.Encode(card,eligible,art);
            art.Publish(card);
            Check(calls==0&&!Encoding.UTF8.GetString(bytes).Contains("steamstatic")&&card.awards[1].source=="",
                "no automatic fetch, hidden badge address, or public icon URLs");
            Check(Signal154(prefix)&&updated.WaitOne(3500),"load visible badges on demand");
            Check(calls==1&&File.Exists(art.Lookup(source))&&Path.GetDirectoryName(art.Lookup(source))==dir,"one local PNG in the correct session");
            Check(Signal154(prefix+".1")&&updated.WaitOne(3500)&&calls==2,"second page requested independently");
            art.Publish(card);
            Check(card.awards[0].icon!=""&&card.awards[1].icon==""&&card.awards[16].icon!="","only public cached thumbnails");
            Check(!Signal154(prefix+".2"),"no events beyond the list");
        }
        Check(!Directory.Exists(dir)&&!Signal154(prefix),"session artwork and signals removed on close");
    }
}
