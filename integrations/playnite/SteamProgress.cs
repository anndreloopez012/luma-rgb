using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using System.Globalization;
using System.Diagnostics;
using Microsoft.Win32;
using Newtonsoft.Json.Linq;

public sealed partial class LumaCollections {
    internal sealed class SteamProgress {
        internal int Unlocked, Total;
        internal bool FromSuccessStory, Unknown;
        internal List<AchievementRow> Rows=new List<AchievementRow>();
        // Used only while matching a local schema to the same game's summary.
        internal Dictionary<string,AchievementRow> ByKey=new Dictionary<string,AchievementRow>(StringComparer.Ordinal);
    }
    // Only local achievement files belonging to the active Steam client. Never
    // inspect sign-in data, change stats, or make network requests for a card.
    static byte[] LocalStatFile(string folder,string name,int limit){
        if(!LocalArtFolder(folder))return null;
        var file=new FileInfo(Path.Combine(folder,name));
        if(!file.Exists||file.Length<2||file.Length>limit||(file.Attributes&FileAttributes.ReparsePoint)!=0)return null;
        using(var s=new FileStream(file.FullName,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
        using(var r=new BinaryReader(s)){
            var bytes=r.ReadBytes((int)file.Length);
            return bytes.Length==file.Length?bytes:null;
        }
    }
    // Bounded read-only subset of Steam binary KeyValues. Unknown formats fail
    // closed, allowing the small library summary to remain available.
    sealed class StatNode : Dictionary<string,StatNode> {
        public string Text;
        public uint? Bits;
        public StatNode Child(string name){
            StatNode node;
            return TryGetValue(name,out node)?node:null;
        }
        public string Value(string name){
            var n=Child(name);
            return n==null?null:n.Text??(n.Bits.HasValue?n.Bits.Value.ToString(CultureInfo.InvariantCulture):null);
        }
        public string Local(string name){
            var n=Child(name);
            if(n==null)return null;
            return n.Text??n.Value("spanish")??n.Value("latam")??n.Value("english");
        }
        static string Word(byte[] src,ref int i){
            int off=i;
            while(i<src.Length&&src[i]!=0&&i-off<=65536)i++;
            if(i>=src.Length||src[i]!=0)throw new InvalidDataException();
            return Encoding.UTF8.GetString(src,off,i++-off);
        }
        internal static StatNode Parse(byte[] bytes){
            int i=0,limit=180000;
            return Read(bytes,ref i,ref limit,0);
        }
        static StatNode Read(byte[] src,ref int i,ref int limit,int depth){
            if(depth>17)throw new InvalidDataException();
            var result=new StatNode();
            while(i<src.Length){
                byte type=src[i++];
                if(type==8)return result;
                if(--limit<0)throw new InvalidDataException();
                string key=Word(src,ref i);
                var node=new StatNode();
                switch(type){
                    case 0:node=Read(src,ref i,ref limit,depth+1);break;
                    case 1:node.Text=Word(src,ref i);break;
                    case 2:node.Bits=BitConverter.ToUInt32(src,i);i+=4;break;
                    case 3:case 4:case 6:i+=4;break;
                    case 7:case 10:i+=8;break;
                    default:throw new InvalidDataException();
                }
                if(i>src.Length)throw new InvalidDataException();
                result[key]=node;
            }
            if(depth>0)throw new InvalidDataException();
            return result;
        }
    }
    static string AwardMoment(long unix){
        if(unix<=0||unix>4102444800L)return "";
        return new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc).AddSeconds(unix).ToString("yyyy-MM-dd'T'HH:mm:ss'Z'",CultureInfo.InvariantCulture);
    }
    static AchievementRow LocalMedal(string name,string description,bool unlocked,bool hidden,long stamp){
        string date=AwardMoment(stamp);
        return MapAchievement(new AchievementData{Name=name,Description=description,IsHidden=hidden,
            DateUnlocked=unlocked?(date==""?"1982-01-01":date):null});
    }
    internal static SteamProgress ParseStatCache(byte[] schema,byte[] state,string id,int knownZeroTotal=0,SteamProgress summary=null,bool includeDefinitions=false){
        if(schema==null||(state==null&&knownZeroTotal<=0)||!IsSteamApp(SteamLibraryId,id))return null;
        var root=StatNode.Parse(schema).Child(id);
        var cache=state==null?new StatNode():StatNode.Parse(state).Child("cache");
        if(root==null||cache==null||root.Child("stats")==null)return null;
        var result=new SteamProgress();
        bool hasRecord=false;
        foreach(var stat in root.Child("stats")){
            var defs=stat.Value.Child("bits");
            if(defs==null)continue;
            var record=cache.Child(stat.Key);
            var data=record==null?null:record.Child("data");
            if(data!=null&&data.Bits.HasValue)hasRecord=true;
            var dates=record==null?null:record.Child("AchievementTimes");
            foreach(var entry in defs){
                int bit;
                if(!int.TryParse(entry.Key,out bit)||bit<0||bit>31)return null;
                var display=entry.Value.Child("display");
                if(display==null)return null;
                string name=display.Local("name")??entry.Value.Value("name");
                if(String.IsNullOrWhiteSpace(name))return null;
                var dt=dates==null?null:dates.Child(entry.Key);
                bool earned=data!=null&&data.Bits.HasValue&&(data.Bits.Value&(1u<<bit))!=0;
                string apiName=entry.Value.Value("name");
                AchievementRow info=null;
                if(summary!=null&&apiName!=null)summary.ByKey.TryGetValue(apiName,out info);
                bool secret=display.Value("hidden")=="1"||entry.Value.Value("hidden")=="1"||(info!=null&&info.Hidden);
                var row=LocalMedal(name,display.Local("desc"),earned,secret,dt==null?0:dt.Bits??0);
                if(!row.Hidden){
                    string image=display.Value(earned?"icon":"icon_gray");
                    row.Icon=AwardArt.SteamIcon(id,image);
                    if(row.Icon=="")row.Icon=AwardArt.SteamIcon(id,display.Value("icon"));
                    if(info!=null){
                        row.GlobalPercent=info.GlobalPercent;
                        if(row.Icon==""&&info.Unlocked==earned)row.Icon=info.Icon;
                        if(row.Description=="")row.Description=info.Description;
                    }
                }
                result.Rows.Add(row);
                if(earned)result.Unlocked++;
                if(++result.Total>15000)return null;
            }
        }
        if(result.Total==0)return null;
        if(!hasRecord&&result.Total!=knownZeroTotal){
            if(!includeDefinitions)return null;
            result.Unknown=true; // No unlock record is not evidence of zero progress.
        }
        result.Rows=result.Rows.OrderByDescending(x=>x.Unlocked).ThenByDescending(x=>x.SortDate).ToList();
        return result;
    }
    internal static SteamProgress ParseLibraryAwards(byte[] bytes,string appId=null){
        if(bytes==null)return null;
        var array=JArray.Parse(Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF'));
        var meta=array.OfType<JArray>().FirstOrDefault(x=>x.Count==2&&(string)x[0]=="achievements");
        var value=meta==null?null:meta[1]["data"] as JObject;
        if(value==null)return null;
        int total=(int?)value["nTotal"]??0, earned=(int?)value["nAchieved"]??-1;
        if(total<=0||total>15000||earned<0||earned>total)return null;
        var result=new SteamProgress{Total=total,Unlocked=earned};
        var seen=new HashSet<string>();
        foreach(string group in new[]{"vecHighlight","vecAchievedHidden","vecUnachieved"}){
            var list=value[group] as JArray;
            if(list==null)continue;
            foreach(var row in list.OfType<JObject>()){
                string id=(string)row["strID"],name=(string)row["strName"];
                if(String.IsNullOrWhiteSpace(id)||String.IsNullOrWhiteSpace(name)||!seen.Add(id)||seen.Count>total)continue;
                var medal=LocalMedal(name,(string)row["strDescription"],(bool?)row["bAchieved"]??false,
                    (bool?)row["bHidden"]??false,(long?)row["rtUnlocked"]??0);
                if(!medal.Hidden){
                    if(appId!=null)medal.Icon=AwardArt.Canonical((string)row["strImage"],appId);
                    double percent=(double?)row["flAchieved"]??0;
                    if(percent>0&&percent<=100)medal.GlobalPercent=percent;
                }
                result.ByKey[id]=medal;
                result.Rows.Add(medal);
            }
        }
        result.Rows=result.Rows.OrderByDescending(x=>x.Unlocked).ThenByDescending(x=>x.SortDate).ToList();
        return result;
    }
    static SteamProgress ReadLocalSteam(Guid pluginId,string gameId){
        if(!IsSteamApp(pluginId,gameId))return null;
        SteamProgress summary=null;
        try{
            const string key=@"HKEY_CURRENT_USER\Software\Valve\Steam";
            uint user=unchecked((uint)(int)Registry.GetValue(key+@"\ActiveProcess","ActiveUser",0));
            var dir=Registry.GetValue(key,"SteamPath",null) as string;
            if(user==0||String.IsNullOrWhiteSpace(dir)||!LocalArtFolder(dir))return null;
            string account=user.ToString(CultureInfo.InvariantCulture);
            try{
                string library=Path.Combine(dir,"userdata",account,"config","librarycache");
                summary=ParseLibraryAwards(LocalStatFile(library,gameId+".json",2*1024*1024),gameId);
            }catch(Exception){ }
            string folder=Path.Combine(dir,"appcache","stats");
            var stats=LocalStatFile(folder,"UserGameStats_"+account+"_"+gameId+".bin",1024*1024);
            if(stats==null&&(summary==null||summary.Unlocked!=0))return summary;
            var schema=LocalStatFile(folder,"UserGameStatsSchema_"+gameId+".bin",8*1024*1024);
            var full=ParseStatCache(schema,stats,gameId,summary!=null&&summary.Unlocked==0?summary.Total:0,summary,summary==null);
            // A stale highlights file must not replace a complete active-user
            // bitset. Keep the summary when the schema itself is out of date.
            if(full!=null&&(summary==null||summary.Total==full.Total))return full;
        }catch(Exception){ }
        if(summary!=null)summary.ByKey.Clear();
        return summary;
    }
    internal sealed partial class GameCenter {
        void OpenSteamAchievements(){
            if(game==null||!IsSteamApp(game.PluginId,game.GameId))return;
            string url="https://steamcommunity.com/my/stats/"+game.GameId+"/achievements/";
            Process.Start(new ProcessStartInfo("steam://openurl/"+url){UseShellExecute=true});
        }
    }
}
