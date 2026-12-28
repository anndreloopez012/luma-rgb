using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Map=System.Collections.Generic.Dictionary<string,object>;
using Entry=NativeLibrary159.Entry;

// Local catalog facts only. A title is never a join key. Leave unknown values
// empty, particularly release date (installation time is not a release date).
internal sealed class ClassicMetadata {
    internal string description="",developer="",publisher="",genre="",year="",size="",rating="";
    internal string originalGenre="";
    static readonly Dictionary<string,ClassicMetadata> cache=new Dictionary<string,ClassicMetadata>();
    static readonly object gate=new object();
    readonly long created=Stopwatch.GetTimestamp();
    internal static string[] Header(Entry item){
        var data=Read(item);
        // The classic home displays the provider's IGDB label verbatim
        // (for example "Role-playing (RPG)"). Details stay localized.
        return new[]{data.originalGenre,data.year};
    }
    internal static ClassicMetadata Read(Entry game){
        var data=new ClassicMetadata();
        if(game==null||String.IsNullOrEmpty(game.id))return data;
        string key=game.id+"|"+game.source+"|"+game.token;
        lock(gate){
            ClassicMetadata known;
            if(cache.TryGetValue(key,out known)&&Stopwatch.GetTimestamp()-known.created<120L*Stopwatch.Frequency)return known;
        }
        bool steam=game.source=="Steam"&&NativeCommunity160.SteamId(game.token);
        if(steam){
            try{NativeCommunity160.ClassicSteam(game.token,data);}catch{}
            try{NativeLibrary159.ClassicSize(game,data);}catch{}
        }
        if(steam||game.source=="GOG"&&NativeCommunity160.SteamId(game.token)){
            try{NativeStores160.ClassicGalaxy(game,data);}catch{}
        }
        if(game.source=="Epic"){
            try{NativeStores160.ClassicEpic(game.token,data);}catch{}
        }
        CatalogTransfer181.Supplement187(game,data);
        lock(gate){
            if(cache.Count>=80)cache.Clear();
            cache[key]=data;
        }
        return data;
    }

    // Descriptions are shown as plain text in a TextBlock. Links, scripts,
    // embedded images and BBCode never become active WPF elements.
    internal static string Plain(string value,int limit=18000){
        if(String.IsNullOrEmpty(value))return "";
        string s=value.Substring(0,Math.Min(value.Length,65536));
        var timeout=TimeSpan.FromMilliseconds(130);
        s=Regex.Replace(s,@"(?i)\[(?:img|previewyoutube)\b[^\]]*\].*?\[/(?:img|previewyoutube)\]","",RegexOptions.Singleline,timeout);
        s=Regex.Replace(s,@"(?i)<(?:br|/p|/li|/h\d)\s*/?>|\[/h\d\]|[\r\n]+","\n",RegexOptions.None,timeout);
        s=Regex.Replace(s,@"<[^<>]{0,2048}>|\[/?(?:b|i|u|h\d|url|img|list|spoiler|quote|\*)(?:=[^\]]{0,260})?\]","",RegexOptions.IgnoreCase,timeout);
        s=new string(WebUtility.HtmlDecode(s).Where(c=>c=='\n'||!Char.IsControl(c)&&Char.GetUnicodeCategory(c)!=UnicodeCategory.Format).ToArray());
        s=Regex.Replace(Regex.Replace(s,@"[^\S\n]+"," "),@"\n(?: *\n)*","\n\n").Trim();
        if(s.Length<=limit)return s;
        return s.Substring(0,Char.IsHighSurrogate(s[limit-1])?limit-1:limit)+"…";
    }
    internal static string Genre(string value){
        switch((value??"").Trim().ToLowerInvariant()){
            case "action":return "Acción";
            case "adventure":return "Aventura";
            case "shooter":return "Disparos";
            case "strategy":return "Estrategia";
            case "racing":return "Carreras";
            case "platform":case "platformer":return "Plataformas";
            case "puzzle":return "Puzle";
            case "sports":case "sport":return "Deportes";
            case "fighting":return "Lucha";
            case "simulation":case "simulator":return "Simulación";
            case "role-playing (rpg)":case "role-playing":return "Rol";
            default:return Plain(value,60);
        }
    }
}

internal static partial class NativeLibrary159 {
    internal static void ClassicSize(Entry game,ClassicMetadata result){
        if(!LocalFolder(game.root)||!NativeCommunity160.SteamId(game.token))return;
        var parent=Directory.GetParent(game.root);
        if(parent==null||parent.Parent==null||!parent.Name.Equals("common",insensitive))return;
        var file=Path.Combine(parent.Parent.FullName,"appmanifest_"+game.token+".acf");
        if(!LocalFile(file,1<<20))return;
        string text=File.ReadAllText(file);
        if(Field(text,"appid")!=game.token||!String.Equals(Path.GetFileName(game.root),Field(text,"installdir"),insensitive))return;
        long bytes;
        if(long.TryParse(Field(text,"SizeOnDisk"),out bytes)&&bytes>0&&bytes<(1L<<44))
            result.size=(bytes/1073741824d).ToString("0.##",CultureInfo.GetCultureInfo("es-GT"))+" GiB";
    }
}

internal static partial class NativeCommunity160 {
    internal static void ClassicSteam(string id,ClassicMetadata result){
        uint user;string root=SteamFolder(out user);
        if(user==0||root==""||!SteamId(id))return;
        var file=Path.Combine(root,"userdata",user.ToString(CultureInfo.InvariantCulture),"config","librarycache",id+".json");
        var bytes=Bounded(file,2097152);
        if(bytes==null)return;
        var rows=new JavaScriptSerializer{RecursionLimit=32}.DeserializeObject(Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF')) as object[];
        if(rows==null)return;
        foreach(var pair in rows.OfType<object[]>().Where(x=>x.Length==2)){
            var data=Prop<Map>(pair[1] as Map,"data",null);
            if("descriptions".Equals(pair[0])){
                result.description=ClassicMetadata.Plain(Prop(data,"strFullDescription",""));
                if(result.description=="")result.description=ClassicMetadata.Plain(Prop(data,"strSnippet",""));
            }else if("associations".Equals(pair[0])){
                result.developer=ClassicStudio(data,"rgDevelopers");
                result.publisher=ClassicStudio(data,"rgPublishers");
            }
        }
    }
    static string ClassicStudio(Map data,string key){
        return String.Join(", ",Prop(data,key,new object[0]).OfType<Map>()
            .Select(x=>Plain(Prop(x,"strName",""),99)).Where(x=>x!="").Distinct().Take(3));
    }
}

internal static partial class NativeStores160 {
    internal static void ClassicEpic(string token,ClassicMetadata info){
        if(!NativeLibrary159.SafeProduct(token))return;
        string file=Path.Combine(EpicDir(),@"cache\prod\catalog-cache.json");
        if(!NativeLibrary159.LocalFile(file,24<<20))return;
        var json=new JavaScriptSerializer{RecursionLimit=32,MaxJsonLength=24<<20};
        var items=Field(json.Deserialize<Map>(File.ReadAllText(file)),"items") as Map;
        if(items==null)return;
        var rows=items.Values.Take(Limit).Select(x=>Field(x as Map,"item") as Map)
            .Where(r=>r!=null&&Field(r,"mainGameItem")==null&&Rows(r,"releaseInfo").Any(i=>Value(i,"appId")==token)).Take(2).ToArray();
        if(rows.Length!=1)return;
        info.developer=ClassicMetadata.Plain(Value(rows[0],"developer"),144);
        info.description=ClassicMetadata.Plain(Value(rows[0],"longDescription"));
        if(info.description=="")info.description=ClassicMetadata.Plain(Value(rows[0],"description"));
    }
    static string StudioList(Map row,string key){
        return String.Join(", ",(Field(row,key) as object[]??new object[0]).OfType<string>().Take(3).Select(s=>ClassicMetadata.Plain(s,100)));
    }
    // Same immutable SQLite snapshot as NativeStores160Local. Restrict the
    // read to two product metadata rows for an exact numeric store id.
    internal static void ClassicGalaxy(Entry game,ClassicMetadata info){
        if(!NativeCommunity160.SteamId(game.token)||(game.source!="Steam"&&game.source!="GOG"))return;
        string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            @"GOG.com\Galaxy\storage\galaxy-2.0.db");
        if(!NativeLibrary159.LocalFile(file,1L<<30))return;
        string key=game.source=="Steam"?"steam_"+game.token:"gog_"+game.token;
        string query="SELECT g.value FROM GamePieces g JOIN GamePieceTypes t ON t.id=g.gamePieceTypeId "+
            "WHERE g.releaseKey='"+key+"' AND t.type IN ('meta','summary') AND length(g.value)<65536 LIMIT 2";
        IntPtr db=IntPtr.Zero,stmt=IntPtr.Zero;
        var clock=Stopwatch.StartNew();
        Progress stop=p=>clock.ElapsedMilliseconds>250?1:0;
        try{
            if(sqlite3_open_v2(Encoding.UTF8.GetBytes(new Uri(file).AbsoluteUri+"?mode=ro&immutable=1\0"),out db,1|64|0x40000,IntPtr.Zero)!=0)return;
            sqlite3_progress_handler(db,5000,stop,IntPtr.Zero);
            if(sqlite3_prepare_v2(db,Encoding.UTF8.GetBytes("PRAGMA trusted_schema=OFF\0"),-1,out stmt,IntPtr.Zero)!=0||sqlite3_step(stmt)!=101)return;
            sqlite3_finalize(stmt);stmt=IntPtr.Zero;
            if(sqlite3_prepare_v2(db,Encoding.UTF8.GetBytes(query+"\0"),-1,out stmt,IntPtr.Zero)!=0)return;
            while(sqlite3_step(stmt)==100){
                string json=Marshal.PtrToStringUni(sqlite3_column_text16(stmt,0));
                if(String.IsNullOrEmpty(json)||json.Length>65536)continue;
                var row=Json().DeserializeObject(json) as Map;
                if(info.description=="")info.description=ClassicMetadata.Plain(Value(row,"summary"));
                if(info.developer=="")info.developer=StudioList(row,"developers");
                if(info.publisher=="")info.publisher=StudioList(row,"publishers");
                var genres=Field(row,"genres") as object[];
                if(genres!=null){
                    info.originalGenre=ClassicMetadata.Plain(genres.OfType<string>().FirstOrDefault(),60);
                    info.genre=ClassicMetadata.Genre(info.originalGenre);
                }
                long date;int score;
                if(long.TryParse(Convert.ToString(Field(row,"releaseDate")),out date)&&date>0&&date<4102444800L)
                    info.year=new DateTime(1970,1,1).AddSeconds(date).Year.ToString(CultureInfo.InvariantCulture);
                if(int.TryParse(Convert.ToString(Field(row,"criticsScore")),out score)&&score>0&&score<=100)
                    info.rating=score+" / 100";
            }
        }finally{
            if(stmt!=IntPtr.Zero)sqlite3_finalize(stmt);
            if(db!=IntPtr.Zero)sqlite3_close(db);
            GC.KeepAlive(stop);
        }
    }
}
