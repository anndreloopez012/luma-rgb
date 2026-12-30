using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Map=System.Collections.Generic.Dictionary<string,object>;

internal static partial class NativeStores160 {
    // The public Xbox cache contains recommendations, console-only games and
    // expired offers too. It is ONLY an identifier bridge, never an entitlement.
    // Start at a licensed, visible, non-DLC Galaxy release that lists Windows.
    // Require the 32-bit Xbox title, PC family and Store ID to agree in both
    // directions. Never infer ownership from a title, a cover or a play session.
    const string GalaxyXboxQuery=
        "SELECT substr(r.releaseKey,9),g.value FROM LibraryReleases r "+
        "JOIN LicensedReleases l ON l.libraryId=r.id "+
        "JOIN ReleaseProperties p ON p.releaseKey=r.releaseKey "+
        "JOIN GamePieces g ON g.releaseKey=r.releaseKey "+
        "JOIN GamePieceTypes t ON t.id=g.gamePieceTypeId "+
        "WHERE l.isOwned=1 AND p.isDlc=0 AND p.isVisibleInLibrary=1 "+
        "AND t.type='osCompatibility' AND substr(r.releaseKey,1,8)='xboxone_' "+
        "AND length(r.releaseKey) BETWEEN 9 AND 18 AND length(g.value)<4096 LIMIT 1025";

    // Checkpoint only. Never attach the databases to one another or load any
    // account, access, device or profile data. Cap elapsed time and output.
    sealed class XboxSnapshot172 : IDisposable {
        readonly Stopwatch timer;
        readonly Progress stop;
        IntPtr db;
        int budget=8<<20;
        internal XboxSnapshot172(string file,Stopwatch timer){
            this.timer=timer;
            stop=p=>timer.ElapsedMilliseconds>1300?1:0;
            try{
                string uri=new Uri(file).AbsoluteUri+"?mode=ro&immutable=1";
                if(sqlite3_open_v2(Encoding.UTF8.GetBytes(uri+"\0"),out db,1|64|0x40000,IntPtr.Zero)!=0)
                    throw new InvalidDataException();
                sqlite3_progress_handler(db,3000,stop,IntPtr.Zero);
                Read("PRAGMA trusted_schema=OFF",0);
            }catch{Dispose();throw;}
        }
        public void Dispose(){
            if(db!=IntPtr.Zero){sqlite3_close(db);db=IntPtr.Zero;}
            GC.KeepAlive(stop);
        }
        internal Dictionary<string,string> Read(string query,int limit){
            var matches=new Dictionary<string,string>(StringComparer.Ordinal);
            var ambiguous=new HashSet<string>();
            IntPtr stmt=IntPtr.Zero;
            try{
                if(sqlite3_prepare_v2(db,Encoding.UTF8.GetBytes(query+"\0"),-1,out stmt,IntPtr.Zero)!=0)
                    throw new InvalidDataException();
                int code;
                while((code=sqlite3_step(stmt))==100){
                    if(--limit<0||timer.ElapsedMilliseconds>1300)throw new InvalidDataException();
                    string key=Marshal.PtrToStringUni(sqlite3_column_text16(stmt,0))??"";
                    string value=Marshal.PtrToStringUni(sqlite3_column_text16(stmt,1))??"";
                    budget-=key.Length+value.Length;
                    if(budget<0)throw new InvalidDataException();
                    if(matches.ContainsKey(key))ambiguous.Add(key);
                    else matches.Add(key,value);
                }
                if(code!=101)throw new InvalidDataException();
                foreach(var key in ambiguous)matches.Remove(key);
                return matches;
            }finally{if(stmt!=IntPtr.Zero)sqlite3_finalize(stmt);}
        }
        internal Dictionary<string,string> Catalog(string scope,IEnumerable<string> keys){
            // The three release identifiers have strict grammars that exclude
            // SQL punctuation. Recheck each one here, even after validation.
            var ids=keys.Distinct(StringComparer.Ordinal).ToArray();
            if(ids.Length==0)return new Dictionary<string,string>();
            if(ids.Length>1024||ids.Any(x=>!Match(x,@"[A-Za-z0-9._-]{1,64}"))||
               (scope!="product_altid_titleid"&&scope!="product_altid_pfn"&&scope!="product_summary"))
                throw new InvalidDataException();
            int bytes=scope=="product_summary"?65536:1024;
            return Read("SELECT key,value FROM AsyncCache WHERE scope='"+scope+"' AND key IN ('"+
                String.Join("','",ids)+"') AND length(value)<"+bytes+" LIMIT 2049",2048);
        }
    }

    static Map CacheDocument172(string text){
        if(string.IsNullOrEmpty(text)||text.Length>65536)return null;
        try{return Json().Deserialize<Map>(text);}
        catch(ArgumentException){return null;}
        catch(InvalidOperationException){return null;}
    }
    static string CacheProduct172(Dictionary<string,string> data,string key){
        string item;
        if(!data.TryGetValue(key,out item))return "";
        string product=Value(CacheDocument172(item),"data");
        return Match(product,"[A-Z0-9]{12}")?product:"";
    }
    internal static bool XboxTitleId172(string key){
        uint value;
        return Match(key,"[1-9][0-9]{0,9}")&&UInt32.TryParse(key,out value);
    }
    static bool WindowsRelease172(string key,string text){
        return XboxTitleId172(key)&&
            Rows(CacheDocument172(text),"supported").Any(x=>Value(x,"slug")=="windows");
    }
    sealed class XboxCandidate172 {
        internal string family;
        internal Title game;
    }
    static string CatalogFamily172(string code,Map row){
        if(!Match(code,"[A-Z0-9]{12}")||Value(row,"StoreId")!=code||Value(row,"productKind")!="GAME"||
           !Contains(row,"availablePlatforms","PC"))return "";
        var alternate=Field(row,"alternateIds")as System.Collections.IList;
        if(alternate==null||alternate.Count>64||alternate.Cast<object>().Any(v=>!(v is Map)))return "";
        var families=Rows(row,"alternateIds").Where(x=>Value(x,"idType")=="PACKAGEFAMILYNAME").Select(x=>Value(x,"id")).ToArray();
        return families.Length==1&&WindowsId(families[0])?families[0]:"";
    }
    static XboxCandidate172 XboxSummary172(string title,string code,string text){
        if(!XboxTitleId172(title))return null;
        var row=Field(CacheDocument172(text),"data")as Map;
        string family=CatalogFamily172(code,row);
        // Play Anywhere describes cross-platform licensing, not PC support.
        // The caller already requires an owned Windows release or an explicit
        // opt-in subscription review. Require a real downloadable PC SKU and
        // both ID round trips even when the product does not offer XPA.
        if(family==""||!Object.Equals(Field(row,"isDownloadable"),true)||!(Field(row,"isXPA") is bool))return null;
        var numbers=Rows(row,"alternateIds").Where(x=>Value(x,"idType")=="XBOXTITLEID").Select(x=>Value(x,"id")).ToArray();
        if(numbers.Length!=1||numbers[0]!=title)return null;
        var card=new Title("Xbox",code,Value(row,"title")){catalog=title};
        if(String.IsNullOrWhiteSpace(card.name))return null;
        return new XboxCandidate172{family=family,game=card};
    }

    // Installing outside Luma leaves no receipt. Suppress the matching
    // pending card only if both product mappings identify the installed PFN.
    static void MapInstalled172(HashSet<string> present,Dictionary<string,string> families,Dictionary<string,string> summaries){
        foreach(var pair in summaries){
            var row=Field(CacheDocument172(pair.Value),"data")as Map;
            var family=CatalogFamily172(pair.Key,row);
            if(family!=""&&present.Contains(KeyOf("Xbox",family))&&CacheProduct172(families,family)==pair.Key)
                present.Add(KeyOf("Xbox",pair.Key));
        }
    }
    static string XboxMetadata172{
        get{return Path.Combine(listLabRoot178??local,@"Packages\Microsoft.GamingApp_8wekyb3d8bbwe\LocalState\AsyncCache.db");}
    }
    static void DiscoverInstalled172(HashSet<string> present,IEnumerable<NativeLibrary159.Entry> games){
        var ids=games.Select(XboxInstalledFamily).Where(s=>s!="").Distinct(Ignore).ToArray();
        if(ids.Length==0||!NativeLibrary159.LocalFile(XboxMetadata172,512L<<20))return;
        using(var db=new XboxSnapshot172(XboxMetadata172,Stopwatch.StartNew())){
            var families=db.Catalog("product_altid_pfn",ids);
            var codes=ids.Select(k=>CacheProduct172(families,k)).Where(k=>k!="");
            MapInstalled172(present,families,db.Catalog("product_summary",codes));
        }
    }

    static void MergeXbox172(Dictionary<string,Title> cards,HashSet<string> installed,
        IEnumerable<XboxCandidate172> candidates,Dictionary<string,string> families){
        foreach(var group in candidates.GroupBy(c=>c.family,Ignore)){
            if(group.Count()!=1)continue;
            var entry=group.First();
            var game=entry.game;
            if(CacheProduct172(families,entry.family)!=game.token)continue;
            string alias=KeyOf("Xbox",entry.family);
            if(installed.Contains(alias)||installed.Contains(game.Key)){
                installed.Add(alias);
                installed.Add(game.Key);
                continue;
            }
            // Keep the historical identity and artwork when a prior import used
            // the package family instead of the store product identifier.
            Title existing;
            if(cards.TryGetValue(alias,out existing))cards.Remove(game.Key);
            else if(!cards.TryGetValue(game.Key,out existing)){Add(cards,game);continue;}
            existing.catalog=game.catalog; // Verified Galaxy artwork ID, never a launch target.
        }
    }

    static void IncludeXbox172(Dictionary<string,Title> cards,HashSet<string> installed){
        try{
            string xbox=XboxMetadata172;
            string galaxy=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                @"GOG.com\Galaxy\storage\galaxy-2.0.db");
            if(!NativeLibrary159.LocalFile(xbox,512L<<20)||!NativeLibrary159.LocalFile(galaxy,1L<<30))return;
            var timer=Stopwatch.StartNew();
            string[] ids;
            using(var db=new XboxSnapshot172(galaxy,timer))
                ids=db.Read(GalaxyXboxQuery,1024).Where(p=>WindowsRelease172(p.Key,p.Value)).Select(p=>p.Key).ToArray();
            if(ids.Length==0)return;
            using(var db=new XboxSnapshot172(xbox,timer)){
                var titles=db.Catalog("product_altid_titleid",ids);
                var products=ids.ToDictionary(id=>id,id=>CacheProduct172(titles,id));
                var summaries=db.Catalog("product_summary",products.Values.Where(s=>s!=""));
                var verified=new List<XboxCandidate172>();
                foreach(var pair in products){
                    string data;
                    if(!summaries.TryGetValue(pair.Value,out data))continue;
                    var row=XboxSummary172(pair.Key,pair.Value,data);
                    if(row!=null)verified.Add(row);
                }
                var families=db.Catalog("product_altid_pfn",verified.Select(r=>r.family));
                MergeXbox172(cards,installed,verified,families);
            }
        }catch{ /* Unsupported or busy caches are optional. Do not fetch a replacement. */ }
    }
}

internal static partial class NativeLibrary159 {
    // The same Galaxy cache can hold art for other providers. Resolve only
    // exact release IDs. Never look up an alternative edition by name.
    internal static void GalleryFallback172(string[] caches,NativeStores160.Title row,ref string cover,ref string bg){
        if(row==null||row.Key==""||caches.Length==0||(!String.IsNullOrEmpty(cover)&&!String.IsNullOrEmpty(bg)))return;
        string folder,id=row.token;
        if(row.source=="Xbox"){
            folder="xboxone";
            id=row.catalog;
            if(!NativeStores160.XboxTitleId172(id))return;
        }else if(row.source=="Steam")folder="steam";
        else if(row.source=="Epic"){
            folder="epic";
            if(!SafeProduct(id)||System.Text.RegularExpressions.Regex.IsMatch(id,@"\A(?i:CON|PRN|AUX|NUL|COM[0-9]|LPT[0-9])\z"))return;
        }else return;
        var paths=caches.Select(dir=>Path.Combine(dir,folder,id)).Where(LocalFolder).ToArray();
        if(String.IsNullOrEmpty(cover))cover=FirstImage(paths.SelectMany(p=>Files(p,"*_glx_vertical_cover.webp",12)));
        if(String.IsNullOrEmpty(bg))bg=FirstImage(paths.SelectMany(p=>Files(p,"*_glx_bg_top_padding_*.webp",12)));
    }
}
