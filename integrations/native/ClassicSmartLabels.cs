using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Script.Serialization;
using Game=NativeLibrary159.Entry;
using Map=System.Collections.Generic.Dictionary<string,object>;

// Reuse the Smart145 vocabulary from Luma's original plugin. Cache schemas can
// vary by client. Only explicit labels count, never titles or free descriptions.
internal static partial class NativeStores160 {
    static int SmartLabel(string raw){
        if(String.IsNullOrWhiteSpace(raw)||raw.Length>175)return 0;
        var text=new StringBuilder();bool space=false;
        foreach(char c in raw.Normalize(NormalizationForm.FormD)){
            if(CharUnicodeInfo.GetUnicodeCategory(c)==UnicodeCategory.NonSpacingMark)continue;
            if(!Char.IsLetterOrDigit(c)){space=text.Length>0;continue;}
            if(space)text.Append(' ');
            text.Append(Char.ToLowerInvariant(c));space=false;
        }
        switch(text.ToString()){
            case "local co op":case "local coop":case "local cooperative":case "couch co op":case "couch coop":
            case "co op local":case "coop local":case "cooperativo local":case "cooperativo en local":
            case "cooperativo a pantalla compartida o dividida":case "cooperativo a pantalla dividida":
            case "shared split screen co op":case "shared screen co op":case "split screen co op":
            case "cooperativo con pantalla compartida dividida":case "cooperativo a pantalla compartida dividida":
                return 3;
            case "multijugador":case "multiplayer":case "multi player":case "multijugador en linea":
            case "online multiplayer":case "local multiplayer":case "multijugador local":case "multijugador online":
            case "co op":case "coop":case "cooperative":case "cooperativo":case "online co op":
            case "cooperativo en linea":case "cooperativo online":case "cooperativo en lan":case "lan co op":
            case "pvp":case "online pvp":case "shared split screen pvp":case "lan pvp":case "jvj en linea":
            case "split screen":case "pantalla dividida":case "shared split screen":case "mmo":
            case "massively multiplayer":case "multijugador masivo":case "massively multiplayer online":
                return 2;
            default:return 0;
        }
    }
    internal static int SmartMetadata(Map source){
        int mode=0;
        foreach(var name in new[]{"gameModes","features","tags","categories"}){
            var values=Field(source,name) as System.Collections.IList;
            if(values==null)continue;
            foreach(object item in values.Cast<object>().Take(128)){
                string label=item as string;
                if(label==null){
                    var obj=item as Map;
                    label=Value(obj,"name");
                    if(label=="")label=Value(obj,"label");
                    if(label==""&&name=="categories")label=Value(obj,"path");
                }
                mode=Math.Max(mode,SmartLabel(label));
            }
        }
        return mode;
    }
    internal static Dictionary<string,int> SmartIndex(Game[] games){
        var tags=NativeCommunity160.SmartTags(games);
        var ids=new HashSet<string>(games.Where(g=>g.id==KeyOf(g.source,g.token)&&g.id!="").Select(g=>g.id));
        if(games.Any(g=>g.source=="Epic")){
            try{
                var file=Path.Combine(EpicDir(),@"cache\prod\catalog-cache.json");
                if(NativeLibrary159.LocalFile(file,24<<20)){
                    var json=File.ReadAllText(file);
                    foreach(var item in SmartEpic(json,ids))tags[item.Key]=item.Value;
                }
            }catch{ /* Optional, never recover labels via the network. */ }
        }
        if(games.Any(g=>g.source=="GOG"||g.source=="Steam")){
            try{
                var db=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),@"GOG.com\Galaxy\storage\galaxy-2.0.db");
                if(NativeLibrary159.LocalFile(db,1L<<30))
                    foreach(var item in SmartGalaxy(db,ids))if(!tags.ContainsKey(item.Key))tags.Add(item.Key,item.Value);
            }catch{ /* Missing database or incompatible schema. */ }
        }
        // The standalone GOG release verified during physical couch play.
        // Never apply a tag by comparing names or to a different storefront.
        IncludeVerifiedCouch175(ids,tags);
        return tags;
    }
    internal static void IncludeVerifiedCouch175(HashSet<string> ids,Dictionary<string,int> tags){
        const string key="gog_1297999995";
        if(ids.Contains(key))tags[key]=3;
    }
    internal static Dictionary<string,int> SmartEpic(string json,HashSet<string> ids){
        var result=new Dictionary<string,int>();
        var catalog=EpicIndex(json);
        if(catalog.Count==0)return result;
        var parser=new JavaScriptSerializer{RecursionLimit=32,MaxJsonLength=24<<20};
        var items=Field(parser.Deserialize<Map>(json),"items") as Map;
        if(items==null)return result;
        foreach(var entry in catalog){
            if(!ids.Contains(entry.Key))continue;
            var row=Field(Field(items,entry.Value.catalog) as Map,"item") as Map;
            int mode=SmartMetadata(row);
            if(mode>0)result[entry.Key]=mode;
        }
        return result;
    }
    // Same immutable read path as ClassicMetadata. Restrict the projection to
    // known game IDs and the metadata records. No login state or account rows.
    static Dictionary<string,int> SmartGalaxy(string path,HashSet<string> ids){
        var empty=new Dictionary<string,int>();
        var found=new Dictionary<string,int>();
        const string query="SELECT g.releaseKey,g.value FROM GamePieces g JOIN GamePieceTypes t ON t.id=g.gamePieceTypeId "+
            "WHERE t.type='meta' AND length(g.value)<65536 AND length(g.releaseKey)<40 "+
            "AND (g.releaseKey GLOB 'gog_*' OR g.releaseKey GLOB 'steam_*') LIMIT 20000";
        IntPtr db=IntPtr.Zero,stmt=IntPtr.Zero;
        var clock=Stopwatch.StartNew();
        Progress stop=p=>clock.ElapsedMilliseconds>1400?1:0;
        try{
            if(sqlite3_open_v2(Encoding.UTF8.GetBytes(new Uri(path).AbsoluteUri+"?mode=ro&immutable=1\0"),out db,1|64|0x40000,IntPtr.Zero)!=0)return empty;
            sqlite3_progress_handler(db,5000,stop,IntPtr.Zero);
            if(sqlite3_prepare_v2(db,Encoding.UTF8.GetBytes("PRAGMA trusted_schema=OFF\0"),-1,out stmt,IntPtr.Zero)!=0||sqlite3_step(stmt)!=101)return empty;
            sqlite3_finalize(stmt);stmt=IntPtr.Zero;
            if(sqlite3_prepare_v2(db,Encoding.UTF8.GetBytes(query+"\0"),-1,out stmt,IntPtr.Zero)!=0)return empty;
            int code;var parser=Json();
            while((code=sqlite3_step(stmt))==100){
                string key=Marshal.PtrToStringUni(sqlite3_column_text16(stmt,0));
                if(!ids.Contains(key))continue;
                string json=Marshal.PtrToStringUni(sqlite3_column_text16(stmt,1));
                if(String.IsNullOrEmpty(json)||json.Length>65536)continue;
                try{
                    int mode=SmartMetadata(parser.Deserialize<Map>(json));
                    if(mode>0)found[key]=mode;
                }catch(ArgumentException){}
            }
            return code==101?found:empty;
        }finally{
            if(stmt!=IntPtr.Zero)sqlite3_finalize(stmt);
            if(db!=IntPtr.Zero)sqlite3_close(db);
            GC.KeepAlive(stop);
        }
    }
}
