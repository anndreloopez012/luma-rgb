using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Game=NativeLibrary159.Entry;
using Result=NativeCommunity160.Result;

internal static partial class NativeCommunity160 {
    static readonly object galaxyGate=new object();
    static string galaxyOwner="";
    static DateTime galaxyDeadline;
    static Dictionary<string,Result> galaxyProgress;
    static Dictionary<string,Result> QuickGalaxy(){
        lock(galaxyGate){
            string user=GalaxyUser();
            if(galaxyOwner!=user||DateTime.UtcNow>=galaxyDeadline){
                galaxyProgress=GalaxyData.Totals(GalaxyFile(),user);
                galaxyOwner=user;
                galaxyDeadline=DateTime.UtcNow.AddSeconds(galaxyProgress==null?5:30);
            }
            return user==GalaxyUser()?galaxyProgress:null;
        }
    }
    // Only the counters are needed to warm a cover. Avoid the per-badge image
    // cache, the localization queries and all remote providers on this path.
    internal static Result QuickProgress(Game game){
        try{
            if(SteamId(game.token)){
                if(game.source=="Steam")return SteamAwards(game.token);
                if(game.source=="GOG"){
                    Result hit;
                    var index=QuickGalaxy();
                    return index!=null&&index.TryGetValue(game.token,out hit)?hit:null;
                }
            }
        }catch{}
        return null;
    }
}

internal sealed partial class ClassicHost {
    int awardTicket;

    async Task WarmProgress(Game game){
        // There is a single store identity in this Windows session. Separate
        // local seats have no verified mapping to it. Never inherit its unlocks.
        if(player!=0||awards.ContainsKey(game.id))return;
        if(game.start==null&&game.source!="Steam"&&game.source!="GOG")return;
        int seat=player;
        bool nativeSource=false;
        var data=await Task.Run(()=>{
            var native=NativeCommunity160.QuickProgress(game);
            if((native!=null&&native.unlocked>=0)||game.start==null){nativeSource=true;return native;}
            return ClassicCommunity.Awards(game);
        });
        if(!disposed&&seat==player&&all.Contains(game)&&!awards.ContainsKey(game.id)){
            ApplyProgress(game,data,false);
            if(nativeSource&&hubFeed!=null)hubFeed.Update(game,data,seat,false);
        }
    }

    // Warm() also caches cover art. An already-loaded cover must not freeze the
    // achievement progress when returning from the game. Keep the last verified
    // count while the client is rotating its cache. Never publish an imported
    // snapshot as a new unlock.
    bool ApplyProgress(Game game,Result result,bool paint=true){
        if(disposed||game==null||result==null||result.total<1||result.total>15000||
           result.unlocked< -1||result.unlocked>result.total)return false;
        if(result.unlocked<0&&Award(game)!="")return false;
        string badge=(result.unlocked<0?"—":result.unlocked.ToString())+" / "+result.total,old;
        if(awards.TryGetValue(game.id,out old)&&old==badge)return false;
        awards[game.id]=badge;
        percents[game.id]=100*Math.Max(0,result.unlocked)/result.total;
        if(chosen==game){
            surface.Resources["LumaAchievementSummary"]=badge+" logros";
            surface.Resources["LumaAchievementProgress"]=(double)percents[game.id];
        }
        if(paint&&visible.Take(10).Contains(game))Cards();
        if(paint&&grid.Active)grid.Refresh();
        return true;
    }
    async Task<bool> RefreshProgress(Game game,int ticket,int seat){
        if(seat!=0||disposed||ticket!=awardTicket||player!=seat||timed!="")return false;
        var progress=await Task.Run(()=>NativeCommunity160.Awards(game));
        if(disposed||ticket!=awardTicket||player!=seat||timed!="")return false;
        var current=all.FirstOrDefault(g=>g.id==game.id&&g.source==game.source&&g.token==game.token);
        if(current==null)return false;
        ApplyProgress(current,progress);
        if(hubFeed!=null)hubFeed.Update(current,progress,seat,true);
        return true;
    }
    async void RefreshAfterPlay(string finished){
        if(player!=0)return;
        int ticket=++awardTicket,seat=player;
        var game=all.FirstOrDefault(g=>g.id==finished);
        if(game==null||(game.source!="Steam"&&game.source!="GOG"))return;
        // Clients can write stats before closing or several seconds afterwards.
        // A bounded retry avoids watching game folders or polling at idle.
        foreach(int delay in new[]{400,2400,8500}){
            await Task.Delay(delay);
            try{
                if(!await RefreshProgress(game,ticket,seat))return;
            }catch(Exception){System.Diagnostics.Trace.WriteLine("Luma: no se pudo actualizar el progreso local.");}
        }
    }
}
