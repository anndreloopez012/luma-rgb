using System;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Map160=System.Collections.Generic.Dictionary<string,object>;

internal static partial class NativeCommunity160 {
    // Standalone version of Luma's SteamProgress reader. Steam builds a per-user
    // list of highlights separately from the local achievement bitsets.
    sealed class SteamNode : Dictionary<string,SteamNode> {
        internal string text;
        internal uint? bits;
        internal SteamNode Child(string key){SteamNode node;return TryGetValue(key,out node)?node:null;}
        internal string Value(string key){
            var n=Child(key);
            return n==null?null:n.text??(n.bits.HasValue?n.bits.Value.ToString(CultureInfo.InvariantCulture):null);
        }
        internal string Label(string key){
            var node=Child(key);
            return node==null?null:node.text??node.Value("spanish")??node.Value("latam")??node.Value("english");
        }
        static string Word(byte[] src,ref int i){
            int begin=i;
            while(i<src.Length&&src[i]!=0&&i-begin<=65536)i++;
            if(i>=src.Length||src[i]!=0)throw new InvalidDataException();
            return Encoding.UTF8.GetString(src,begin,i++-begin);
        }
        internal static SteamNode Parse(byte[] src){
            int i=0,left=180000;
            return Read(src,ref i,ref left,0);
        }
        static SteamNode Read(byte[] src,ref int i,ref int left,int depth){
            if(depth>17)throw new InvalidDataException();
            var nodes=new SteamNode();
            while(i<src.Length){
                byte type=src[i++];
                if(type==8)return nodes;
                if(--left<0)throw new InvalidDataException();
                string key=Word(src,ref i);
                var node=new SteamNode();
                switch(type){
                    case 0:node=Read(src,ref i,ref left,depth+1);break;
                    case 1:node.text=Word(src,ref i);break;
                    case 2:node.bits=BitConverter.ToUInt32(src,i);i+=4;break;
                    case 3:case 4:case 6:i+=4;break;
                    case 7:case 10:i+=8;break;
                    default:throw new InvalidDataException();
                }
                if(i>src.Length)throw new InvalidDataException();
                nodes[key]=node;
            }
            if(depth>0)throw new InvalidDataException();
            return nodes;
        }
    }
    static readonly DateTime Epoch=new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc);
    internal static Item Medal(string name,string description,bool? earned,bool secret,long when,string game,string url){
        bool won=earned==true;
        if(secret&&!won)return new Item{hidden=true,title="Logro oculto",detail="La descripción se revela al desbloquearlo."};
        bool date=won&&when>0&&when<4102444800L;
        string status=won?"Conseguido":earned.HasValue?"Pendiente":"Sin verificar";
        if(date)status+=" · "+Epoch.AddSeconds(when).ToLocalTime().ToString("dd MMM yyyy",CultureInfo.GetCultureInfo("es-ES"));
        var desc=Plain(description,310);
        return new Item{title=Plain(name,114),detail=status+(desc==""?"":"  ·  "+desc),
            icon=url??"",id=game,unlocked=won,date=date?when:0};
    }
    static Result Set(string store,List<Item> rows,int total,int unlocked){
        if(total<=0||total>15000||unlocked>total||unlocked< -1)return null;
        string summary=store+(unlocked<0?"  ·  "+total+" logros  ·  Progreso desconocido":"  ·  "+unlocked+" de "+total+"  ·  "+(unlocked*100/total)+" %");
        if(rows.Count<total)summary+="  ·  "+rows.Count+" en caché";
        return new Result{total=total,unlocked=unlocked,summary=summary,
            items=rows.OrderByDescending(x=>x.unlocked).ThenByDescending(x=>x.date).ThenBy(x=>x.hidden).ToArray()};
    }
    static T Prop<T>(Map160 map,string key,T missing){
        object value;
        return map!=null&&map.TryGetValue(key,out value)&&value is T?(T)value:missing;
    }
    internal static Result SummarySteam(string id,byte[] json){
        if(!SteamId(id)||json==null||json.Length>2097152)return null;
        try{
            var all=new JavaScriptSerializer{RecursionLimit=30}.DeserializeObject(Encoding.UTF8.GetString(json).TrimStart('\uFEFF')) as object[];
            if(all==null)return null;
            var record=all.OfType<object[]>().FirstOrDefault(n=>n.Length==2&&"achievements".Equals(n[0]));
            if(record==null)return null;
            var map=Prop<Map160>(record[1] as Map160,"data",null);
            var total=Prop(map,"nTotal",0);var earned=Prop(map,"nAchieved",-1);
            if(total<=0||total>15000||earned<0||earned>total)return null;
            var awards=new List<Item>();
            var seen=new HashSet<string>();
            foreach(string group in new[]{"vecHighlight","vecAchievedHidden","vecUnachieved"}){
                foreach(var entry in Prop<object[]>(map,group,new object[0]).OfType<Map160>()){
                    string key=Prop(entry,"strID",""),title=Prop(entry,"strName","");
                    if(key==""||String.IsNullOrWhiteSpace(title)||!seen.Add(key)||seen.Count>total)continue;
                    awards.Add(Medal(title,Prop(entry,"strDescription",""),Prop(entry,"bAchieved",false),Prop(entry,"bHidden",false),
                        Prop(entry,"rtUnlocked",0),id,SteamIcon(id,Prop(entry,"strImage",""))));
                }
            }
            // Highlights are often incomplete, but an impossible subset means
            // the summary and rows came from different updates.
            if(awards.Count(x=>x.unlocked)>earned||awards.Count(x=>!x.unlocked)>total-earned)return null;
            return Set("Steam",awards,total,earned);
        }catch{return null;}
    }
    internal static Result StatSteam(string id,byte[] schema,byte[] cache,Result partial){
        if(!SteamId(id)||schema==null||schema.Length>8388608||cache!=null&&cache.Length>1048576)return partial;
        try{
            var game=SteamNode.Parse(schema).Child(id);
            var stats=game==null?null:game.Child("stats");
            if(stats==null)return partial;
            var progress=cache==null?null:SteamNode.Parse(cache).Child("cache");
            var rows=new List<Item>();
            bool verified=false;
            int won=0;
            foreach(var group in stats){
                var defs=group.Value.Child("bits");
                if(defs==null)continue;
                var record=progress==null?null:progress.Child(group.Key);
                var bits=record==null?null:record.Child("data");
                var dates=record==null?null:record.Child("AchievementTimes");
                if(bits!=null&&bits.bits.HasValue)verified=true;
                foreach(var definition in defs){
                    var display=definition.Value.Child("display");
                    int index;
                    if(display==null||!int.TryParse(definition.Key,out index)||index<0||index>31||rows.Count>=15000)return partial;
                    var name=display.Label("name")??definition.Value.Value("name");
                    if(String.IsNullOrWhiteSpace(name))return partial;
                    var date=dates==null?null:dates.Child(definition.Key);
                    bool awarded=bits!=null&&bits.bits.HasValue&&(bits.bits.Value&(1u<<index))!=0;
                    bool hidden=display.Value("hidden")=="1"||definition.Value.Value("hidden")=="1";
                    var image=SteamIcon(id,display.Value(awarded?"icon":"icon_gray"));
                    if(image=="")image=SteamIcon(id,display.Value("icon"));
                    bool? status=progress==null&&(partial==null||partial.unlocked>0)?(bool?)null:awarded;
                    rows.Add(Medal(name,display.Label("desc"),status,hidden,date==null?0:date.bits??0,id,image));
                    if(awarded)won++;
                }
            }
            if(rows.Count==0||partial!=null&&(rows.Count!=partial.total||!verified&&partial.unlocked>0))return partial;
            if(!verified&&partial==null){
                // With no recorded status, never present a missing account as zero.
                foreach(var row in rows)if(!row.hidden&&row.detail.StartsWith("Pendiente",StringComparison.Ordinal))
                    row.detail="Sin verificar"+row.detail.Substring(9);
                won=-1;
            }
            return Set("Steam",rows,rows.Count,won);
        }catch{return partial;}
    }
    // Steam can atomically replace either cache while the game exits. Losing a
    // single file during that exchange should not discard the other source.
    static byte[] SteamRead(string path,int max,out DateTime stamp){
        stamp=DateTime.MinValue;
        try{
            if(!NativeLibrary159.LocalFile(path,max))return null;
            DateTime before=File.GetLastWriteTimeUtc(path);
            byte[] content=Bounded(path,max);
            if(content==null||File.GetLastWriteTimeUtc(path)!=before)return null;
            stamp=before;
            return content;
        }catch(IOException){return null;}
        catch(UnauthorizedAccessException){return null;}
    }
    internal static Result SteamCurrent(Result detailed,DateTime stateTime,Result highlights,DateTime summaryTime){
        if(detailed==null)return highlights;
        if(highlights==null||detailed==highlights||detailed.total!=highlights.total)return detailed;
        // The game statistics usually arrive first. Prefer the summary only if
        // it carries additional unlocks from a newer synchronization. Do not
        // splice achievements from two revisions of the store.
        if(summaryTime>stateTime&&highlights.unlocked>detailed.unlocked)return highlights;
        return detailed;
    }
    static Result SteamAwards(string id){
        uint user;
        string root=SteamFolder(out user);
        if(root==""||user==0||!SteamId(id))return null;
        string account=user.ToString(CultureInfo.InvariantCulture);
        var stats=Path.Combine(root,@"appcache\stats");
        var library=Path.Combine(root,"userdata",account,"config","librarycache");
        DateTime summaryTime,stateTime,schemaTime;
        var highlights=SummarySteam(id,SteamRead(Path.Combine(library,id+".json"),2097152,out summaryTime));
        var details=StatSteam(id,SteamRead(Path.Combine(stats,"UserGameStatsSchema_"+id+".bin"),8388608,out schemaTime),
            SteamRead(Path.Combine(stats,"UserGameStats_"+account+"_"+id+".bin"),1048576,out stateTime),highlights);
        var total=SteamCurrent(details,stateTime,highlights,summaryTime);
        uint current;
        return SteamFolder(out current)==root&&current==user?total:null;
    }
}
