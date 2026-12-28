using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Threading;
using Game=NativeLibrary159.Entry;
using Result=NativeCommunity160.Result;

// Local, read-only evidence. Never open a client, fetch an image, announce
// presence or read the friends list. Only print aggregate counts, no user IDs.
internal static partial class NativeCommunity160 {
    // Explicit, single public lookup in the private test desktop. No IDs,
    // display names, activity strings or page data are written to the report.
    internal static void LabFriends177(Action<bool,string> check){
        uint account;
        var root=SteamFolder(out account);
        if(root==""||account==0){Console.WriteLine("Friends: SKIP, no active account.");return;}
        Friend[] local=Contacts(root,account);
        check(local.Select(f=>f.id).Distinct().Count()==local.Length,"unique contacts");
        var result=Refresh(account);
        var online=result==""?PollSteam(account):null;
        if(ActiveSteam()!=account){Console.WriteLine("Friends: SKIP, account changed.");return;}
        var cards=Social().items.Where(i=>i.action=="steam.chat").ToArray();
        check(cards.Length==local.Length&&cards.All(c=>c.perform!=null),"local social cards");
        if(online==null){
            Console.WriteLine("Friends: local cards={0}, public states unavailable; no live status inferred. {1}",cards.Length,result);
            return;
        }
        var ids=new System.Collections.Generic.HashSet<string>(local.Select(f=>f.id));
        check(online.All(f=>ids.Contains(f.id)&&(!f.ingame||f.online)),"public contacts linked locally");
        check(online.Where(f=>f.state!="").All(f=>cards.Any(c=>c.id==NativeLibrary159.NativeHash("Steam chat/"+account.ToString(CultureInfo.InvariantCulture)+"/"+f.id)
            &&c.title==f.name&&c.detail.Contains(f.state)&&c.ingame==f.ingame&&c.online==f.online)),"state on matching card");
        Console.WriteLine("Friends: local={0}, public matches={1}, online={2}, in game={3}, local pictures={4}. No message or invite sent.",
            local.Length,online.Count(f=>f.state!=""),online.Count(f=>f.online),online.Count(f=>f.ingame),cards.Count(c=>c.image!=""));
    }
    internal static int LabGalaxyAwards(Action<bool,string> check,Action<Game,Result> apply){
        string user=GalaxyUser();
        var index=QuickGalaxy();
        if(index==null||index.Count==0)return 0;
        int titles=0,rows=0,earned=0,hidden=0,icons=0,dates=0;
        // Compare the rail's batch query against individual localized
        // achievement cards. Prefer games with progress on very large accounts.
        foreach(string id in index.Keys.OrderByDescending(k=>index[k].unlocked).ThenBy(k=>k).Take(512)){
            check(user==GalaxyUser(),"Galaxy profile before query");
            var game=new Game("gog_"+id,"Prueba","GOG","","",null){token=id};
            var data=GalaxyAwards(id);
            var counted=QuickProgress(game);
            check(data!=null&&counted!=null&&data.total==counted.total&&data.unlocked==counted.unlocked,"Galaxy counters");
            check(data.items.Length==counted.total&&data.items.Count(r=>r.unlocked)==counted.unlocked,"Galaxy card count");
            check(data.items.All(r=>!r.hidden||(!r.unlocked&&r.title=="Logro oculto"&&r.date==0&&r.icon=="")),"Galaxy secrets");
            check(data.items.All(r=>r.icon==""||GogIcon(r.icon)==r.icon),"Galaxy artwork");
            if(titles++==0)apply(game,data);
            rows+=data.total;earned+=data.unlocked;hidden+=data.items.Count(r=>r.hidden);
            icons+=data.items.Count(r=>r.icon!="");dates+=data.items.Count(r=>r.unlocked&&r.date>0);
        }
        check(user==GalaxyUser(),"Galaxy profile after query");
        Console.WriteLine("Local GOG: games={0}/{1}, rows={2}, earned={3}, dates={4}, hidden={5}, art URLs={6}",
            titles,index.Count,rows,earned,dates,hidden,icons);
        return titles;
    }
    internal static int LabSteamAwards(Action<bool,string> check,Action<Game,Result> apply){
        uint user;
        var root=SteamFolder(out user);
        if(root==""||user==0)return 0;
        string account=user.ToString(CultureInfo.InvariantCulture);
        string stats=Path.Combine(root,@"appcache\stats");
        string library=Path.Combine(root,"userdata",account,"config","librarycache");
        if(!NativeLibrary159.LocalFolder(stats)||!NativeLibrary159.LocalFolder(library))return 0;
        var ids=Directory.EnumerateFiles(stats,"UserGameStatsSchema_*.bin").Take(2048)
            .Select(f=>Path.GetFileNameWithoutExtension(f).Split('_').Last())
            .Concat(Directory.EnumerateFiles(library,"*.json").Take(2048).Select(Path.GetFileNameWithoutExtension))
            .Where(SteamId).Distinct().OrderBy(id=>id);
        int count=0,complete=0,verified=0,unlocked=0,hidden=0,rows=0,icons=0,conflicts=0;
        int stale=0,newer=0,unresolved=0,absent=0;
        foreach(string id in ids){
            string path=Path.Combine(stats,"UserGameStats_"+account+"_"+id+".bin");
            var summary=SummarySteam(id,Bounded(Path.Combine(library,id+".json"),2097152));
            if(summary==null&&!NativeLibrary159.LocalFile(path,1048576))continue;
            var game=new Game("steam_"+id,"Prueba","Steam","","",null){token=id};
            var data=Awards(game);
            if(data.total<1)continue;
            var actual=data.items.Where(i=>i.action=="").ToArray();
            var counted=QuickProgress(game);
            check(counted!=null&&counted.total==data.total&&counted.unlocked==data.unlocked,"Steam rail counters");
            int earned=actual.Count(i=>i.unlocked);
            check(data.unlocked>=-1&&data.unlocked<=data.total&&actual.Length<=data.total,"Steam totals");
            check(actual.All(r=>!r.hidden||(!r.unlocked&&r.title=="Logro oculto"&&r.date==0&&r.icon==""&&r.image=="")),"Steam secrets");
            check(actual.All(r=>r.icon==""||SteamIcon(id,r.icon)==r.icon),"Steam game-specific artwork");
            if(actual.Length==data.total){
                complete++;
                check(data.unlocked<0||earned==data.unlocked,"Steam unlock flags");
            }
            if(data.unlocked>=0){
                if(summary!=null&&(summary.unlocked!=data.unlocked||summary.total!=data.total)){
                    conflicts++;
                    DateTime updated=File.GetLastWriteTimeUtc(Path.Combine(library,id+".json"));
                    DateTime observed=File.GetLastWriteTimeUtc(path);
                    if(summary.total==data.total&&observed>updated&&earned==data.unlocked&&actual.Length==data.total)stale++;
                    else if(updated>observed)newer++;
                    else unresolved++;
                }
                if(verified++==0)apply(game,data);
                unlocked+=data.unlocked;
            }
            if(data.unlocked<0&&summary==null)absent++;
            count++;rows+=actual.Length;hidden+=actual.Count(r=>r.hidden);icons+=actual.Count(r=>r.icon!="");
        }
        uint current;
        check(root==SteamFolder(out current)&&current==user,"Steam profile changed during local audit");
        Console.WriteLine("Local Steam: games={0}, full lists={1}, verified totals={2}, rows={3}, earned={4}, hidden={5}, art URLs={6}, differing summaries={7}",
            count,complete,verified,rows,unlocked,hidden,icons,conflicts);
        Console.WriteLine("Steam summary audit: older than full list={0}, newer={1}, other={2}, unknown counts without a summary={3}",stale,newer,unresolved,absent);
        return verified;
    }
}

internal sealed partial class ClassicHost {
    void CheckGameProgress(Game game,Result real){
        all=visible=new[]{game};
        string expected=real.unlocked+" / "+real.total;
        var loop=new DispatcherFrame();
        Exception error=null;
        surface.Dispatcher.BeginInvoke(new Action(async ()=>{
            try{
                // No test process, launcher or profile write. Only a stale
                // in-memory chip is simulated. The real readers run each time.
                await WarmProgress(game);
                Require(game.start==null&&Award(game)==expected,"counter on uninstalled game");
                var before=new Result{unlocked=real.unlocked==0?1:0,total=real.total};
                Require(ApplyProgress(game,before),"stale counter");
                Require(!await RefreshProgress(game,awardTicket-1,player),"expired request");
                Require(!await RefreshProgress(game,awardTicket,player+1),"other player");
                Require(Award(game)!=expected,"stale requests did not publish");
                Require(await RefreshProgress(game,awardTicket,player),"live cache replacement");
            }catch(Exception ex){error=ex;}
            finally{loop.Continue=false;}
        }));
        Dispatcher.PushFrame(loop);
        if(error!=null)throw new InvalidOperationException("Achievement refresh",error);
        Require(Award(game)==expected&&(string)surface.Resources["LumaAchievementSummary"]==expected+" logros","rail and header match");
        Require((double)surface.Resources["LumaAchievementProgress"]==100*real.unlocked/real.total,"header percentage");
        Require(!ApplyProgress(game,real)&&!ApplyProgress(game,new Result())&&
            !ApplyProgress(game,new Result{total=real.total})&&Award(game)==expected,"retain last good counter");
    }
    static int CommunityLab(){
        Require(LabDesktop(),"private desktop for community test");
        using(var host=new ClassicHost(true)){
            if(Environment.GetEnvironmentVariable("LUMA_LAB_PUBLIC_FRIENDS")=="1")
                NativeCommunity160.LabFriends177(Require);
            if(Environment.GetEnvironmentVariable("LUMA_LAB_PUBLIC_FRIENDS")=="1"&&
                Environment.GetEnvironmentVariable("LUMA_LAB_SOCIAL_TIMER185")=="1")
                ClassicActivity.Watch185(Require);
            int verified=NativeCommunity160.LabSteamAwards(Require,host.CheckGameProgress);
            if(verified==0)Console.WriteLine("Local Steam: SKIP, no active profile with verified awards.");
            if(NativeCommunity160.LabGalaxyAwards(Require,host.CheckGameProgress)==0)
                Console.WriteLine("Local GOG: SKIP, no active profile with verified awards.");
        }
        Console.WriteLine("Community checks: "+checkedCases);
        return 0;
    }
}
