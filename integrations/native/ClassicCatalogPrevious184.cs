using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

// An opt-in, metadata-only rescue for a new native installation. The DPAPI
// index belongs to this Windows user. It is never a source of entitlements,
// credentials, game launch arguments, images, emulator entries or settings.
internal static partial class NativeStores160 {
    static readonly string rescued184=Path.Combine(home,"recovered184.dat");
    static readonly byte[] purpose184=Encoding.UTF8.GetBytes("Luma.Catalog.Recovered.184");
    internal sealed class Previous184 {
        internal Title[] cards=new Title[0];
        internal int prior,localCount,addedPrior,addedExport;
        internal bool exists,full;
        internal int Added{get{return addedPrior+addedExport;}}
    }

    static bool Valid184(Title t){
        return t!=null&&t.Key!=""&&!String.IsNullOrWhiteSpace(t.name)&&t.name==Clean(t.name)&&
            !t.name.Contains(@"\")&&!t.name.Contains("://")&&!System.Text.RegularExpressions.Regex.IsMatch(t.name,@"[A-Za-z]:/");
    }
    static Title[] Clean184(Title[] rows){
        if(rows==null||rows.Length>Limit||rows.Any(t=>!Valid184(t))||
           rows.Select(t=>t.Key).Distinct(StringComparer.Ordinal).Count()!=rows.Length)throw new InvalidDataException();
        return rows.Select(t=>new Title(t.source,t.token,t.name)).ToArray();
    }
    // An exact two-way mapping prevents adding a family next to its SKU or
    // vice versa. Avoid guesses based on localized titles or store banners.
    static Dictionary<string,string> Aliases184(IEnumerable<Title> records){
        var map=new Dictionary<string,string>(StringComparer.Ordinal);
        var ids=records.Where(t=>t.source=="Xbox"&&Match(t.token,"[A-Z0-9]{12}"))
            .Select(t=>t.token).Distinct().ToArray();
        if(ids.Length==0||!NativeLibrary159.LocalFile(XboxMetadata172,512L<<20))return map;
        using(var db=new XboxSnapshot172(XboxMetadata172,System.Diagnostics.Stopwatch.StartNew())){
            var rows=XboxClaims176(db.Catalog("product_summary",ids));
            var reverse=db.Catalog("product_altid_pfn",rows.Values.Select(g=>g.family));
            foreach(var pair in rows){
                var family=pair.Value.family;
                if(CacheProduct172(reverse,family)!=pair.Key)continue;
                var sku=KeyOf("Xbox",pair.Key);var pfn=KeyOf("Xbox",family);
                map[sku]=pfn;map[pfn]=sku;
            }
        }
        return map;
    }
    static bool Include184(HashSet<string> seen,Dictionary<string,string> aliases,string key){
        string alt;
        if(aliases.TryGetValue(key,out alt)&&seen.Contains(alt))return false;
        return seen.Add(key);
    }
    static Previous184 Plan184(Title[] previous,Title[] extra,HashSet<string> localKeys,Dictionary<string,string> aliases){
        var plan=new Previous184();
        var known=new HashSet<string>(StringComparer.Ordinal);
        var localIndex=new HashSet<string>(localKeys,StringComparer.Ordinal);
        var all=new List<Title>();
        var prior=Clean184(previous);
        foreach(var group in new[]{prior,Clean184(extra)}){
            foreach(var t in group){
                if(!Include184(known,aliases,t.Key))continue;
                if(!Include184(localIndex,aliases,t.Key))plan.localCount++;
                else if(ReferenceEquals(group,prior))plan.addedPrior++;
                else plan.addedExport++;
                all.Add(t);
            }
        }
        if(all.Count>Limit)throw new InvalidDataException();
        plan.prior=previous.Length;
        plan.cards=all.OrderBy(t=>t.source,StringComparer.Ordinal).ThenBy(t=>t.name,StringComparer.CurrentCultureIgnoreCase).ToArray();
        return plan;
    }
    internal static Previous184 ReviewPrevious184(){
        if(File.Exists(archive))return new Previous184{full=true};
        if(File.Exists(rescued184))return new Previous184{exists=true,cards=ReadPrevious184(rescued184)};
        var prior=ReadArchive(Path.Combine(local,@"LumaPC\Native159\Stores\library.dat"));
        var extra=new Title[0];
        if(NativeLibrary159.LocalFile(ConsoleLibrary80.FileName,MaxBytes)){
            var exported=ConsoleLibrary80.Read();
            if(exported.invalid)throw new InvalidDataException();
            extra=exported.items.Values.Where(r=>!r.downloading&&KeyOf(r.source,r.storeId)!="")
                .Select(r=>new Title(r.source,r.storeId,r.name)).ToArray();
        }
        var installed=NativeLibrary159.StoreGames172();
        var localGames=ReadCatalog160(installed,false,false,false,false);
        var known=WithXboxCodes(installed);known.UnionWith(localGames.Select(g=>g.id));
        return Plan184(prior,extra,known,Aliases184(prior.Concat(extra).Concat(localGames.Select(g=>new Title(g.source,g.token,g.name)))));
    }
    static Title[] ReadPrevious184(string file){
        if(!NativeLibrary159.LocalFile(file,MaxBytes))throw new InvalidDataException();
        var bytes=ProtectedData.Unprotect(File.ReadAllBytes(file),purpose184,DataProtectionScope.CurrentUser);
        var records=Clean184(Json().Deserialize<Title[]>(new UTF8Encoding(false,true).GetString(bytes)));
        if(records.Length==0)throw new InvalidDataException();
        return records;
    }
    internal static bool ConfirmPrevious184(Previous184 plan){
        lock(gate){
            if(plan==null||plan.full||plan.exists||plan.cards.Length==0||File.Exists(archive)||File.Exists(rescued184))return false;
            var cards=Clean184(plan.cards);
            if(!Ensure(Path.GetDirectoryName(home))||!Ensure(home))return false;
            var tmp=Path.Combine(home,Guid.NewGuid().ToString("N")+".tmp");
            try{
                var text=Json().Serialize(cards);
                var bytes=ProtectedData.Protect(Encoding.UTF8.GetBytes(text),purpose184,DataProtectionScope.CurrentUser);
                if(bytes.Length>MaxBytes)return false;
                using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){f.Write(bytes,0,bytes.Length);f.Flush(true);}
                if(Json().Serialize(ReadPrevious184(tmp))!=text||File.Exists(archive))return false;
                File.Move(tmp,rescued184);
                return true;
            }finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
    }
    static void AddPrevious184(Dictionary<string,Title> cards,HashSet<string> installed,string store){
        // A full migration always wins. Keep discovery and manual lists intact.
        if(File.Exists(archive)||!File.Exists(rescued184))return;
        try{
            var imported=ReadPrevious184(rescued184).Where(g=>store==null||g.source==store).ToArray();
            var seen=new HashSet<string>(installed,StringComparer.Ordinal);seen.UnionWith(cards.Keys);
            var aliases=Aliases184(imported.Concat(cards.Values));
            foreach(var game in imported)if(Include184(seen,aliases,game.Key))Add(cards,game);
        }catch{/* A damaged supplemental file cannot hide the active library. */}
    }
    internal static void PreviousChecks184(Action<bool,string> check){
        var a=new Title("Steam","81","Faro");
        var b=new Title("GOG","82","Faro");
        var family=new Title("Xbox","Microsoft.A_abcdefghijkl3","Paisaje");
        var xbox=new Title("Xbox","9ABCDEF12345","Paisaje");
        var map=new Dictionary<string,string>{{family.Key,xbox.Key},{xbox.Key,family.Key}};
        var review=Plan184(new[]{a,family},new[]{a,b,xbox},new HashSet<string>{xbox.Key},map);
        check(review.cards.Length==3&&review.localCount==1&&review.addedPrior==1&&review.addedExport==1,
            "distinct prior and export provenance, Xbox alias, shared name, one Steam ID");
        check(review.cards.All(t=>t.ns==""&&t.catalog==""&&t.posters.Length==0),"no additional launch data");
        int rejected=0;
        foreach(var invalid in new[]{new[]{a,a},new[]{new Title("Steam","012","Faro")},new[]{new Title("Steam","12",@"Z:\otro.exe")},
            new[]{new Title("Epic","Artifact","https://example.test/")},new[]{new Title("Local","id","Otro")}}){
            try{Clean184(invalid);}catch(InvalidDataException){rejected++;}
        }
        check(rejected==5,"reject duplicate, foreign, linked, nonproduct or invalid previous rows");
    }
    static void ReportPrevious184(Inventory183 report){
        try{
            var path=Path.Combine(local,@"LumaPC\Native159\Stores\library.dat");
            if(!NativeLibrary159.LocalFile(path,MaxBytes))return;
            var prior=Clean184(ReadArchive(path));
            var keys=new HashSet<string>(prior.Select(g=>g.Key),StringComparer.Ordinal);
            int matched=report.rows.Count(r=>!r.local&&!r.missing&&keys.Contains(r.card.Key));
            Console.WriteLine("Prior Luma index (not store discovery): records={0}, matches among archive-only products={1}/{2}, other products dependent on the full import={3}.",
                prior.Length,matched,report.Retained,report.Retained-matched);
        }catch{Console.WriteLine("Prior Luma index unavailable. No additional source assumed.");}
    }
}
