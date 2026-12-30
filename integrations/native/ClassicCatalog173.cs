using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using Game=NativeLibrary159.Entry;

internal static partial class NativeStores160 {
    // A manually migrated library may exclude games, even with cached history.
    // Keep that choice. Local activity is a fallback for fresh installations.
    // Never persist associations, acquire a token or send IDs to Steam.
    static void AddSteamActivity173(Dictionary<string,Title> cards,HashSet<string> installed,bool migrated,string target=null){
        if(migrated)return;
        try{
            var skip=new HashSet<string>(installed,StringComparer.Ordinal);
            skip.UnionWith(cards.Keys);
            foreach(var game in NativeCommunity160.SteamActivity173(skip,target))Add(cards,game);
        }catch(IOException){}catch(InvalidDataException){}catch(UnauthorizedAccessException){}
    }
    // Synthetic released v42 descriptor. Ensure foreign app IDs, non-game
    // content, duplicate identity fields and unsupported OSes cannot add cards.
    internal static bool CatalogDataChecks173(){
        Func<uint,string,string,string,bool,string> parse=(inner,kind,os,extra,twice)=>{
            const string title="Órbita 3 · 星";
            var utf8=System.Text.Encoding.UTF8;
            var table=new[]{"appinfo","appid","common","name","type","oslist","parent","config","launch","0","executable"};
            var names=utf8.GetBytes(String.Join("\0",table)+"\0");
            using(var raw=new MemoryStream())
            using(var w=new BinaryWriter(raw)){
                Action<byte,int> k=(tag,index)=>{w.Write(tag);w.Write(index);};
                Action<int,string> text=(index,s)=>{k(1,index);w.Write(utf8.GetBytes(s));w.Write((byte)0);};
                k(0,0);k(2,1);w.Write(inner);k(0,2);text(3,title);text(4,kind);text(5,os);
                if(extra=="@parent"){k(2,6);w.Write(44);}else if(extra!="")text(6,extra);
                if(twice)text(3,title);
                w.Write((byte)8);
                if(os==""||os=="linux"){
                    k(0,7);k(0,8);k(0,9);text(10,"bin/example.exe");w.Write(new byte[]{8,8,8});
                }
                w.Write(new byte[]{8,8});
                var value=raw.ToArray();
                using(var file=new MemoryStream())
                using(var data=new BinaryWriter(file)){
                    int shard=NativeCommunity160.SmartShard(1);
                    data.Write(0x0756442A);data.Write(1);data.Write(shard);data.Write(256);
                    data.Write(1);data.Write(84);data.Write(table.Length);data.Write(names.Length);data.Write(20+value.Length);
                    data.Write(0L);data.Write(1);data.Write(0);data.Write(20+value.Length);data.Write(68);
                    data.Write(new byte[37]);data.Write(kind=="Demo"?8:kind=="Beta"?65536:1);data.Write(new byte[27]);
                    data.Write(names);data.Write(new byte[20]);data.Write(value);
                    var games=new Dictionary<uint,string>();file.Position=0;
                    NativeCommunity160.ReadSmartShard(file,new HashSet<uint>{1},shard,Stopwatch.StartNew(),games);
                    return games.ContainsKey(1)?games[1]:"";
                }
            }
        };
        return NativeCommunity160.PlayedChecks175()&&parse(1,"Game","macos,windows","",false)=="Órbita 3 · 星"&&
            parse(2,"Game","windows","",false)==""&&parse(1,"DLC","windows","",false)==""&&
            parse(1,"Game","linux,macos","",false)==""&&parse(1,"Game","windows","400",false)==""&&
            parse(1,"Game","windows","",true)==""&&parse(1,"Game","linux","",false)==""&&
            parse(1,"Game","","",false)!=""&&parse(1,"Demo","windows","@parent",false)!=""&&
            parse(1,"Demo","windows","1",false)==""&&parse(1,"Demo","windows","",false)==""&&
            parse(1,"Beta","windows","44",false)!=""&&parse(1,"Beta","windows","bad",false)=="";
    }
    // Compare the current launchable library with the same machine's optional
    // local migration. Never open the old launcher, print identifiers, compare
    // localized names, or use the archive to discover native entries.
    internal static int CompareLocalCatalog173(){
        var installed=NativeLibrary159.Read();
        var remote=ClassicRemote.Read();
        var direct=installed.Concat(ReadCatalog160(installed,false,false)).Concat(remote).ToArray();
        // Build the optional review independently, before loading the retained
        // reference. Missing IDs are never passed into the candidate lookup.
        Title[] reviewable=null;
        try{
            var seen=direct.Where(g=>g.source=="Steam").ToDictionary(g=>g.id,g=>new Title("Steam",g.token,g.name));
            reviewable=Verify176("Steam",ReviewSteamProducts188(),seen,WithXboxCodes(installed));
        }catch(IOException){}catch(InvalidDataException){}catch(UnauthorizedAccessException){}
        if(!NativeLibrary159.LocalFile(archive,MaxBytes)||Saved().Length==0){
            Console.WriteLine("PENDING: no local reference saved in Preview/Stores.");
            return 2;
        }
        ClassicArchive.Load();
        var reference=installed.Concat(ReadCatalog160(installed,false,true,false)).Concat(remote).Concat(ClassicArchive.Tools()).ToArray();
        bool retained=ClassicArchive.ReportRetained179(reference);
        var inventory=Reconcile183(Saved(),direct,reference,Families183(direct,WithXboxCodes(installed)));
        Console.WriteLine("Imported store cards only: total={0} local={1} (including Xbox aliases={2}) archive-only={3} absent={4}",
            inventory.rows.Length,inventory.rows.Count(x=>x.local&&!x.missing),inventory.Alias,inventory.Retained,inventory.Lost);
        ReportPrevious184(inventory);
        var live=new HashSet<string>(direct.Select(x=>x.id),StringComparer.Ordinal);
        var imported=new HashSet<string>(reference.Select(x=>x.id),StringComparer.Ordinal);
        if(live.Count!=direct.Length||imported.Count!=reference.Length)throw new InvalidDataException("Duplicate game IDs");
        var extra=direct.Where(c=>!imported.Contains(c.id)).ToArray();
        var missing=reference.Where(c=>!live.Contains(c.id)).ToArray();
        var aliases=new HashSet<string>(StringComparer.Ordinal);
        int xboxMap=-1,unmapped=-1;
        try{
            var families=missing.Where(x=>x.source=="Xbox"&&WindowsId(x.token)).Select(x=>x.token).ToArray();
            if(families.Length>0&&NativeLibrary159.LocalFile(XboxMetadata172,512L<<20)){
                using(var db=new XboxSnapshot172(XboxMetadata172,Stopwatch.StartNew())){
                    var map=db.Catalog("product_altid_pfn",families);
                    unmapped=families.Count(id=>CacheProduct172(map,id)=="");
                    var extras=new HashSet<string>(extra.Where(x=>x.source=="Xbox"&&!WindowsId(x.token)).Select(x=>x.token));
                    var requested=families.Select(id=>CacheProduct172(map,id)).Where(id=>id!=""&&!extras.Contains(id));
                    var products=db.Catalog("product_summary",extras.Concat(requested));
                    foreach(var pair in products){
                        if(!extras.Contains(pair.Key))continue;
                        var row=Field(CacheDocument172(pair.Value),"data") as Dictionary<string,object>;
                        string family=CatalogFamily172(pair.Key,row);
                        if(family!=""&&families.Contains(family,Ignore)&&CacheProduct172(map,family)==pair.Key)
                            aliases.Add(KeyOf("Xbox",family));
                    }
                    // Diagnostic only. Metadata never becomes an account list.
                    var offline=XboxClaims176(products);
                    xboxMap=offline.Values.Count(x=>!extras.Contains(x.game.token)&&families.Contains(x.family,Ignore)&&
                        CacheProduct172(map,x.family)==x.game.token);
                }
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
        Console.WriteLine("IDs only. Native={0} Reference={1} Exact={2} Verified Xbox aliases={3} Extra={4} Missing={5}",
            direct.Length,reference.Length,reference.Length-missing.Length,aliases.Count,extra.Length-aliases.Count,missing.Length-aliases.Count);
        foreach(var source in new[]{"Steam","Epic","GOG","Xbox"}){
            int alias=source=="Xbox"?aliases.Count:0;
            Console.WriteLine("{0}: native={1} reference={2} missing={3} extra={4}",source,
                direct.Count(x=>x.source==source),reference.Count(x=>x.source==source),
                missing.Count(x=>x.source==source)-alias,extra.Count(x=>x.source==source)-alias);
        }
        if(unmapped>=0)Console.WriteLine("Missing Xbox package families without a local product mapping: {0}.",unmapped);
        NativeCommunity160.Evidence179(extra.Where(x=>x.source=="Steam").Select(x=>x.token));
        var side=EpicShelf178();
        int separate=missing.Count(g=>g.source=="Epic"&&side.Any(e=>e.title.Key==g.id&&e.title.token==g.token&&e.title.name==g.name));
        Console.WriteLine("Separate Epic information sheets for missing IDs={0}/{1}. Excluded from playable totals.",separate,missing.Count(g=>g.source=="Epic"));
        var unresolved=missing.Where(g=>g.source=="Steam"&&!ClassicArchive.Info(g)).Select(g=>g.token).ToArray();
        int metadata=NativeCommunity160.WindowsMetadata175(unresolved);
        if(reviewable!=null){
            var ids=new HashSet<string>(unresolved);
            int overlap=reviewable.Count(g=>ids.Contains(g.token));
            Console.WriteLine("Optional Steam local review, unverified: matches={0}/{1}, candidates={2}, other IDs={3}. None added.",
                overlap,unresolved.Length,reviewable.Length,reviewable.Length-overlap);
        }
        if(xboxMap>=0)Console.WriteLine("Missing Xbox games with two-way Windows metadata only: {0}/{1}. Not added.",xboxMap,missing.Count(g=>g.source=="Xbox")-aliases.Count);
        if(metadata>=0)Console.WriteLine("Missing Steam games with public Windows metadata only: {0}/{1}. Not added.",metadata,unresolved.Length);
        Console.WriteLine("Non-store installed entries={0}, historical Steam utilities={1}",
            installed.Count(x=>!new[]{"Steam","Epic","GOG","Xbox"}.Contains(x.source)),missing.Count(g=>g.source=="Steam"&&ClassicArchive.Info(g)));
        if(!retained||inventory.Lost!=0||missing.Length!=aliases.Count||extra.Length!=aliases.Count){
            Console.WriteLine("DIFFERENCES: do not replace the installed launcher.");
            return 4;
        }
        return 0;
    }
}

internal static partial class NativeCommunity160 {
    // Diagnostics only. An achievement summary with no unlocks is weaker
    // evidence than actual play, but neither can grant a license. Do not dump
    // account IDs, titles, private counters, paths or per-game details.
    internal static void Evidence179(IEnumerable<string> ids){
        var apps=ids.Where(SteamId).Distinct().ToArray();
        if(apps.Length==0||apps.Length>4096)return;
        uint account;
        string root=SteamFolder(out account);
        if(root==""||account==0)return;
        var dir=Path.Combine(root,"userdata",account.ToString(CultureInfo.InvariantCulture),"config");
        var activity=SteamPlayed175(dir);
        int played=0,progress=0,empty=0;
        var watch=Stopwatch.StartNew();
        foreach(string app in apps){
            if(watch.ElapsedMilliseconds>2000)break;
            if(activity.Contains(UInt32.Parse(app,CultureInfo.InvariantCulture))){played++;continue;}
            try{
                DateTime stamp;
                var file=Path.Combine(dir,"librarycache",app+".json");
                var data=SummarySteam(app,SteamRead(file,2097152,out stamp))??SteamAwards(app);
                if(data==null||data.total<1||data.unlocked<0||data.unlocked>data.total)continue;
                if(data.unlocked==0)empty++;else progress++;
            }catch(IOException){}catch(InvalidDataException){}catch(UnauthorizedAccessException){}
        }
        uint current;
        if(SteamFolder(out current)!=root||current!=account)return;
        Console.WriteLine("Steam extras, local evidence only: played={0}, unlocks={1}, summary only={2}, unknown={3}.",
            played,progress,empty,apps.Length-played-progress-empty);
    }
    // Store metadata alone includes recommendations and games from other
    // Windows users. Only consider play history or complete achievement data
    // for Steam's active account. Require a second exact ID and a Windows game
    // in the public appinfo index. This is historical activity, not a license.
    internal static NativeStores160.Title[] SteamActivity173(HashSet<string> skip,string target){
        var none=new NativeStores160.Title[0];
        uint account;
        string root=SteamFolder(out account);
        string shards=Path.Combine(root,@"appcache\appinfo");
        if(root==""||account==0||!NativeLibrary159.LocalFolder(shards))return none;
        string user=account.ToString(CultureInfo.InvariantCulture);
        string prefix="UserGameStats_"+user+"_";
        string stats=Path.Combine(root,@"appcache\stats");
        string history=Path.Combine(root,"userdata",user,@"config\librarycache");
        var ids=new HashSet<uint>();
        var watch=Stopwatch.StartNew();
        Action<string,string,string> collect=(folder,pattern,begin)=>{
            if(!NativeLibrary159.LocalFolder(folder))return;
            foreach(string path in Directory.EnumerateFiles(folder,pattern).Take(5000)){
                if(watch.ElapsedMilliseconds>1200)break;
                string stem=Path.GetFileNameWithoutExtension(path);
                if(!stem.StartsWith(begin,StringComparison.Ordinal))continue;
                string id=stem.Substring(begin.Length);
                if(target!=null&&id!=target)continue;
                string key=NativeStores160.KeyOf("Steam",id);
                if(key!=""&&!skip.Contains(key)&&NativeLibrary159.LocalFile(path,2<<20))ids.Add(UInt32.Parse(id,CultureInfo.InvariantCulture));
            }
        };
        collect(stats,prefix+"*.bin",prefix);
        collect(history,"*.json","");
        var played=SteamPlayed175(Path.GetDirectoryName(history));
        foreach(uint value in played){
            string app=value.ToString(CultureInfo.InvariantCulture);
            if(target!=null&&target!=app)continue;
            string key=NativeStores160.KeyOf("Steam",app);
            if(key!=""&&!skip.Contains(key)&&ids.Count<4096)ids.Add(value);
        }
        if(ids.Count==0||ids.Count>4096)return none;
        var titles=new Dictionary<uint,string>();
        ReadSmartShards(shards,ids,titles);
        var result=new List<NativeStores160.Title>();
        foreach(var item in titles.OrderBy(p=>p.Key)){
            if(watch.ElapsedMilliseconds>2600)return none;
            string id=item.Key.ToString(CultureInfo.InvariantCulture);
            if(played.Contains(item.Key)){
                result.Add(new NativeStores160.Title("Steam",id,item.Value));
                continue;
            }
            try{
                DateTime stamp;
                var data=SummarySteam(id,SteamRead(Path.Combine(history,id+".json"),2097152,out stamp));
                if(data==null&&NativeLibrary159.LocalFile(Path.Combine(stats,prefix+id+".bin"),1048576))data=SteamAwards(id);
                if(data!=null&&data.total>0&&data.unlocked>=0&&data.unlocked<=data.total)
                    result.Add(new NativeStores160.Title("Steam",id,item.Value));
            }catch(IOException){}catch(InvalidDataException){}catch(UnauthorizedAccessException){}
        }
        uint current;
        return SteamFolder(out current)==root&&current==account?result.ToArray():none;
    }
}
