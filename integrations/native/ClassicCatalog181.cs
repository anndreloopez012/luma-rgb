using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Row181=ConsoleLibrary80.Entry;
using Lib181=NativeLibrary159;
using Order181=Luz.NativeOrder159;

internal static partial class NativeStores160 {
    // Called only by the short-lived staging process, with no store session.
    // Match the exact product in a client cache. The title, folders in the
    // imported row and any previously migrated images are never lookup keys.
    internal sealed class OfflinePosters183 {
        ImageIndex index;
        Dictionary<string,Title> epic;
        void Prepare(){
            string egl=EpicDir();
            try{epic=ReadEpic178(egl,true);}catch{epic=new Dictionary<string,Title>();}
            Lib181.EpicArt159 art=null;
            try{art=new Lib181.EpicArt159(egl);}catch{}
            foreach(var extra in extras178.Values)extra.art=art;
            index=new ImageIndex(SteamRoot(),Lib181.GalaxyCaches160(),egl,art,false);
        }
        internal byte[] Find(Row181 item,string key,long limit){
            if(item.source!="Epic"&&item.source!="Steam"&&item.source!="GOG")return null;
            bool old=Lib181.decodeInMemory183;
            try{
                Lib181.decodeInMemory183=true;
                string path;
                if(item.source=="Steam"&&key=="utility_"+item.storeId)
                    path=ClassicArchive.UtilityCover181(item.storeId);
                else{
                    var exact=new Title(item.source,item.storeId,"");
                    if(key==""||key!=exact.Key)return null;
                    if(index==null)Prepare();
                    Title known;
                    if(item.source=="Epic"&&epic.TryGetValue(key,out known)&&known.token==item.storeId)exact=known;
                    index.entries[key]=exact;
                    path=index.Get(Poster+key);
                }
                if(!Lib181.LocalFile(path,8<<20))return null;
                var art=ClassicArt.Read(path,"cover");
                if(art==null)return null;
                if(key.StartsWith("utility_",StringComparison.Ordinal))art=ClassicArt.UtilityPoster181(art);
                // Encode only the approved pixels, without the original file's metadata.
                using(var stream=new MemoryStream()){
                    var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();
                    encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(art,null,null,null));
                    encoder.Save(stream);
                    return stream.Length>limit?null:stream.ToArray();
                }
            }catch(OutOfMemoryException){throw;}catch{return null;}
            finally{Lib181.decodeInMemory183=old;}
        }
    }
}

// An explicit, one-time conversion. The upgrade invokes this library from a
// verified payload in a fresh directory. Never start Luma, a client or a game.
// The read-back only depends on the staged files and the current Windows user.
public static partial class CatalogTransfer181 {
    const int MB=1<<20;
    const string Proof="catalog-proof181.dat",Art=@"Art\catalog.dat",Stores=@"Stores\library.dat";
    static readonly string[] Tools={"431960","1628350","228980","1391110","1070560"};
    static readonly JavaScriptSerializer Json=new JavaScriptSerializer{MaxJsonLength=16*MB,RecursionLimit=14};
    sealed class Manifest {
        public int version=1;
        public Dictionary<string,string> hashes=new Dictionary<string,string>();
        public int facts187,walls187;
        public bool recovery189;
        public int rows,stores,history,recent,favorites,images,seats,missing,emulators,awardFiles,objectives,skipped,clientLists184;
    }
    static void Need(bool valid,string message){
        if(!valid)throw new InvalidDataException(message);
    }
    static string Hash(byte[] data){
        using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(data)).Replace("-","");
    }
    static byte[] Read(string path,int limit){
        Need(Lib181.LocalFile(path,limit),"File missing, linked or too large.");
        using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
            Need(f.Length>0&&f.Length<=limit,"Unexpected input size.");
            using(var reader=new BinaryReader(f)){
                var bytes=reader.ReadBytes((int)f.Length);
                Need(bytes.Length==f.Length,"Source changed.");
                return bytes;
            }
        }
    }
    static string Text(byte[] bytes){return new UTF8Encoding(false,true).GetString(bytes).TrimStart('\uFEFF');}
    static byte[] Seal(object value,string salt){
        return ProtectedData.Protect(Encoding.UTF8.GetBytes(Json.Serialize(value)),Encoding.UTF8.GetBytes(salt),DataProtectionScope.CurrentUser);
    }
    static T Open<T>(string path,string salt,int limit){
        return Json.Deserialize<T>(Text(ProtectedData.Unprotect(Read(path,limit),Encoding.UTF8.GetBytes(salt),DataProtectionScope.CurrentUser)));
    }
    static void Write(string dir,string relative,byte[] data,Manifest manifest,int limit){
        Need(data.Length>0&&data.Length<=limit,"Native format size exceeded.");
        string file=Path.Combine(dir,relative);
        Need(Lib181.LocalFolder(Path.GetDirectoryName(file)),"Output directory changed.");
        using(var stream=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
            stream.Write(data,0,data.Length);stream.Flush(true);
        }
        if(manifest!=null)manifest.hashes.Add(relative,Hash(data));
    }
    static Dictionary<string,string> Consoles(string source,Dictionary<string,string> art){
        var ids=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        string path=Path.Combine(source,@"Modules\emulators.json");
        if(!File.Exists(path))return ids;
        var doc=Json.Deserialize<Lib181.Emu.Index>(Text(Read(path,8*MB)));
        Need(doc!=null&&doc.games!=null&&doc.games.Length<=10000,"Invalid console catalogue.");
        foreach(var row in doc.games){
            Need(row!=null&&Lib181.Emu.Token(row.id),"Invalid emulator token.");
            string key="emu_"+row.id;
            ids.Add(Lib181.EmulatorGuid159(key).ToString("D"),key);
            // The label may refer to the installation that created a snapshot.
            // Accept only the canonical ID-specific cover under its module.
            // Prefer the offline copy in a staged migration when present.
            string approved=Lib181.Emu.CoverPath(row);
            if(String.IsNullOrEmpty(approved))continue;
            string staged=Path.Combine(source,@"Modules\EmuData\Covers",Path.GetFileName(approved));
            string file=File.Exists(staged)?staged:approved;
            if(Lib181.LocalFile(file,8*MB))art.Add(key,file);
        }
        return ids;
    }
    static bool HasPath(string text){
        return !String.IsNullOrEmpty(text)&&(text.Contains("\\")||text.Contains("://")||Regex.IsMatch(text,@"[A-Za-z]:/"));
    }
    static string Time(string date){
        DateTimeOffset parsed;
        if(String.IsNullOrWhiteSpace(date))return "";
        Need(DateTimeOffset.TryParse(date,CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal,out parsed)&&
             parsed.Year>=1970&&parsed.UtcDateTime<DateTime.UtcNow.AddDays(1),"Invalid last-played date.");
        return parsed.UtcDateTime.ToString("o",CultureInfo.InvariantCulture);
    }
    static void Credit(Order181 order,string key,long seconds,string date,int wins,int total,bool favorite){
        Need(seconds>=0&&seconds<=3155760000L,"Invalid play time.");
        if(favorite&&!order.favorites.Contains(key))order.favorites.Add(key);
        string stamp=Time(date),last;
        bool newer=stamp!=""&&(!order.last160.TryGetValue(key,out last)||String.CompareOrdinal(stamp,Time(last))>0);
        if(newer)order.last160[key]=stamp;
        if(seconds<=0&&total<=0)return;
        Luz.History159 prior;
        if(!order.history.TryGetValue(key,out prior))order.history.Add(key,prior=new Luz.History159());
        // Imports can overlap an existing Hub history. Never add both totals.
        prior.seconds=Math.Max(prior.seconds,seconds);
        if(total>0&&total<=100000&&wins>=0&&wins<=total&&(prior.total==0||newer||wins>=prior.wins)){
            prior.total=total;prior.wins=wins;
        }
    }
    static void OrderSafe(Order181 order){
        foreach(var key in order.history.Keys.Concat(order.favorites).Concat(order.recent)
            .Concat(order.last160.Keys).Concat(order.played160.Keys)){
            Need(!String.IsNullOrWhiteSpace(key)&&key.Length<=144&&!HasPath(key)&&!key.Any(Char.IsControl),"Invalid game identifier in player data.");
        }
        foreach(var date in order.last160.Values)Time(date);
        foreach(var row in order.history.Values)Need(row.seconds>=0&&row.seconds<=3155760000L&&row.total>=0&&row.total<=100000&&
            row.wins>=0&&row.wins<=row.total,"Invalid history.");
    }
    static void Profiles(string source,string target,Manifest proof,Dictionary<string,string> keys,Row181[] rows){
        string data=Path.Combine(source,"Hub","Local");
        string players=Path.Combine(source,"Console","players120.json");
        var roster=File.Exists(players)?Json.Deserialize<ClassicHost.SavedTeam>(Text(Read(players,2*MB))):
            new ClassicHost.SavedTeam{version=1,players=new[]{new ClassicHost.SavedPlayer()}};
        Need(roster!=null&&roster.version==1&&roster.players!=null&&roster.players.Length>0&&roster.players.Length<=8&&
            roster.active>=0&&roster.active<roster.players.Length,"Invalid roster.");
        var prefs=new ClassicHost.Options{seat=roster.active};
        string seat=Path.Combine(data,"jugador-activo160.txt");
        if(File.Exists(seat)){
            string raw=Text(Read(seat,12)).Trim();
            Need(Regex.IsMatch(raw,"^[0-3]$"),"Invalid active player.");
            prefs.seat=Int32.Parse(raw,CultureInfo.InvariantCulture);
        }
        for(int i=0;i<8;i++){
            string path=Path.Combine(data,i==0?"biblioteca-local159.json":"jugador-"+(i+1)+"-160.json");
            bool existing=i<4&&File.Exists(path);
            if(i>=roster.players.Length&&!existing&&i!=prefs.seat)continue;
            if(existing)Need(Lib181.LocalFile(path,MB),"Invalid player file.");
            var order=existing?Order181.Read(path):new Order181();
            OrderSafe(order);
            if(i==0){
                foreach(var row in rows){
                    string id=keys[row.id];
                    // Informational utilities retain their own historical time, but
                    // remain outside the installable product list.
                    Credit(order,id,row.seconds,row.last,row.unlocked,row.total,row.favorite);
                }
                order.migrated=true;order.catalog160=true;
            }
            if(i<roster.players.Length){
                var old=roster.players[i];
                Need(old!=null&&old.favorites!=null&&old.sessions!=null&&old.favorites.Length<=20000&&old.sessions.Count<=20000,
                    "Invalid player record.");
                prefs.avatars[i]=old.avatar;prefs.favoritesFirst[i]=old.favoritesFirst;prefs.localOnly[i]=old.localOnly;
                foreach(var id in old.favorites){
                    Need(id!=null&&keys.ContainsKey(id),"Unmapped favorite.");
                    if(!order.favorites.Contains(keys[id]))order.favorites.Add(keys[id]);
                }
                foreach(var pair in old.sessions){
                    Need(keys.ContainsKey(pair.Key)&&pair.Value!=null,"Unmapped session.");
                    Credit(order,keys[pair.Key],pair.Value.seconds,pair.Value.last,-1,-1,false);
                }
                var marks=new ClassicHost.SmartProfile{seat=i};
                Need(old.pending145!=null&&old.finished145!=null,"Missing collections.");
                foreach(string id in old.pending145)marks.progress.Add(keys[id],1);
                foreach(string id in old.finished145)marks.progress.Add(keys[id],2);
                if(marks.progress.Count!=0)Write(target,"collections-"+(i+1)+".json",
                    Encoding.UTF8.GetBytes(marks.Export(i)),proof,900000);
            }
            order.recent=order.last160.OrderByDescending(p=>Time(p.Value),StringComparer.Ordinal).Select(p=>p.Key)
                .Concat(order.recent).Distinct().Take(256).ToList();
            OrderSafe(order);
            Write(target,"player-"+(i+1)+".json",Encoding.UTF8.GetBytes(Json.Serialize(order)),proof,900000);
            proof.seats++;proof.history+=order.history.Count;proof.favorites+=order.favorites.Count;proof.recent+=order.recent.Count;
        }
        Need(prefs.Valid(),"Invalid preferences.");
        Write(target,"players.json",Encoding.UTF8.GetBytes(Json.Serialize(prefs)),proof,4096);
    }

    static string BadgePath(string key){return @"Community\awards-"+Lib181.NativeHash(key)+".dat";}
    static void Awards181(string root,string target,string key,string previous,string provider,string app,
        int total,int unlocked,Manifest manifest,ref long budget){
        Guid id;
        if(root==null||!Guid.TryParseExact(previous,"D",out id)||id==Guid.Empty)return;
        string src=Path.Combine(root,id.ToString("D")+".json");
        if(!File.Exists(src))return;
        ClassicCommunity.Snapshot[] data;
        try{
            var bytes=Read(src,8*MB);
            Need(bytes.Length<=budget,"Achievement budget exceeded.");
            budget-=bytes.Length;
            data=ClassicCommunity.Convert181(Text(bytes),id,provider,app,total,unlocked);
        }catch(InvalidDataException){manifest.skipped++;return;}
        catch(ArgumentException){manifest.skipped++;return;}
        catch(InvalidOperationException){manifest.skipped++;return;}
        if(data==null){manifest.skipped++;return;}
        var encoded=Seal(data,"Luma.Awards.161/"+key);
        Write(target,BadgePath(key),encoded,manifest,8*MB);
        manifest.awardFiles++;manifest.objectives+=data.Length;
    }
    static void Catalog(string source,string target){
        var input=Path.Combine(source,@"Console\library.json");
        byte[] snapshot=Read(input,16*MB);
        string raw=Text(snapshot);
        var exported=Json.Deserialize<ConsoleLibrary80.Document>(raw);
        var rows=ConsoleLibrary80.Parse(raw).items.Values.ToArray();
        Need(rows.Length>0&&rows.Length==exported.games.Count,"Missing or duplicate identity in source.");
        var totals=exported.games.Where(g=>g!=null&&g.total>0&&g.total<=100000)
            .ToDictionary(g=>g.id,g=>g.total,StringComparer.OrdinalIgnoreCase);
        var consoleArt=new Dictionary<string,string>(StringComparer.Ordinal);
        var consoles=Consoles(source,consoleArt);
        var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var keys=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        var covers=new List<ClassicArchive.Record>();
        var games=new List<NativeStores160.Title>();
        var manifest=new Manifest{rows=rows.Length,recovery189=true};
        string allowed=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),@"Playnite\library\files");
        Directory.CreateDirectory(Path.Combine(target,"Art"));
        Directory.CreateDirectory(Path.Combine(target,"Stores"));
        var awards=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),ClassicCommunity.Extension);
        // A library exported on another PC can carry the exact per-game
        // snapshots. Do not mix two accounts or fill missing IDs from a second directory.
        string adjacent=Path.Combine(source,@"Console\Achievements");
        if(Directory.Exists(adjacent)){
            Need(Lib181.LocalFolder(adjacent),"Unexpected achievements directory.");
            awards=adjacent;
        }
        if(!Lib181.LocalFolder(awards))awards=null;
        Directory.CreateDirectory(Path.Combine(target,"Community"));
        // The operator can supply an offline cache populated by Luma's explicit
        // Microsoft poster action. No network requests and no lookups by title.
        string posters=Environment.GetEnvironmentVariable("LUMA_STAGE_POSTERS182");
        if(!String.IsNullOrEmpty(posters))
            Need(Path.IsPathRooted(posters)&&Lib181.LocalFolder(posters),"Unexpected poster cache.");
        var localPosters=new NativeStores160.OfflinePosters183();
        var clients=Environment.GetEnvironmentVariable("LUMA_CLIENT_AWARDS184")=="1"?
            new ClassicCommunity.ClientImport184():null;
        long awardBudget=256L*MB;
        long remaining=1024L*MB;
        foreach(var row in rows){
            Need(!HasPath(row.name)&&!HasPath(row.source),"Unexpected path in game metadata.");
            string key=NativeStores160.KeyOf(row.source,row.storeId);
            bool product=key!="";
            if(product)games.Add(new NativeStores160.Title(row.source,row.storeId,row.name));
            else if(row.source=="Steam"&&Tools.Contains(row.storeId))key="utility_"+row.storeId;
            else if(consoles.TryGetValue(row.id,out key))manifest.emulators++;
            else throw new InvalidDataException("Unresolved product or emulator. Check the catalogue before removal.");
            Need(seen.Add(key),"Ambiguous product identity.");
            keys.Add(row.id,key);
            int known;
            if(!totals.TryGetValue(row.id,out known))known=row.total;
            covers.Add(new ClassicArchive.Record{id=key,previous=row.id,name=row.name,total=known,unlocked=row.unlocked,
                source189=product?row.source:key.StartsWith("emu_",StringComparison.Ordinal)?Lib181.Emu.Platform189(key.Substring(4)):null,
                token189=product?row.storeId:null});
            if(NativeStores160.KeyOf(row.source,row.storeId)!="")
                Awards181(awards,target,key,row.id,row.source,row.storeId,known,row.unlocked,manifest,ref awardBudget);
            if(clients!=null&&!manifest.hashes.ContainsKey(BadgePath(key))){
                var current=clients.Lookup(row.source,row.storeId,key,known,row.unlocked);
                if(current!=null){
                    var bytes=Seal(current,"Luma.Awards.161/"+key);
                    Need(bytes.Length<=awardBudget,"Client award budget exceeded.");
                    Write(target,BadgePath(key),bytes,manifest,8*MB);
                    awardBudget-=bytes.Length;
                    manifest.clientLists184++;manifest.awardFiles++;manifest.objectives+=current.Length;
                }
            }
            byte[] image=null;
            if(!String.IsNullOrWhiteSpace(row.cover)){
                Need(ConsoleLibrary80.Allowed(row.cover,allowed),"Artwork outside the previous media library or unavailable.");
                image=Read(row.cover,8*MB);
            }else if(!String.IsNullOrEmpty(posters)&&row.source=="Xbox"&&Regex.IsMatch(key,@"\Axbox_[a-f0-9]{32}\z")){
                var path=Path.Combine(posters,key+".jpg");
                if(File.Exists(path)){
                    var local=Read(path,4*MB);
                    Need(ClassicStoreData.PosterJpeg181(local)!=null,"Invalid Xbox poster in optional cache.");
                    image=local;
                }
            }
            string moduleImage;
            if(image==null&&consoleArt.TryGetValue(key,out moduleImage))image=Read(moduleImage,8*MB);
            if(image==null&&remaining>0)image=localPosters.Find(row,key,Math.Min(remaining,8*MB));
            if(image==null){manifest.missing++;continue;}
            Need(image.Length>=32&&image.Length<=remaining&&
                (image[0]==255&&image[1]==216&&image[2]==255||NativeStores160.EmbeddedPng160(image)),"Unsupported or oversized artwork.");
            string relative=@"Art\"+Lib181.NativeHash(key)+".image";
            Write(target,relative,image,manifest,8*MB);
            // Decode the copied file directly, without store artwork fallbacks.
            Need(ClassicArt.Read(Path.Combine(target,relative),"thumbnail")!=null,"Native renderer could not decode retained art.");
            remaining-=image.Length;manifest.images++;
        }
        if(clients!=null)clients.CheckCurrent();
        manifest.stores=games.Count;
        Write(target,Art,Seal(covers,"Luma.Classic.Art.1"),manifest,8*MB);
        // Keep IDs for installed titles too. The live scanner removes already
        // installed products before showing the remaining installation cards.
        Write(target,Stores,Seal(games,"Luma.Stores.160"),manifest,16*MB);
        Capture187(target,keys,manifest);
        Profiles(source,target,manifest,keys,rows);
        Need(Hash(snapshot)==Hash(Read(input,16*MB)),"Source catalogue changed during transfer.");
        Write(target,Proof,Seal(manifest,"Luma.CatalogProof.181"),null,8*MB);
    }
    static string Verify(string dir){
        var manifest=Open<Manifest>(Path.Combine(dir,Proof),"Luma.CatalogProof.181",8*MB);
        Need(manifest!=null&&manifest.version==1&&manifest.hashes!=null&&manifest.rows>0&&manifest.rows<=20000,"Invalid proof.");
        var names=new HashSet<string>(StringComparer.Ordinal);
        foreach(var pair in manifest.hashes){
            string key=pair.Key;
            Need(key==Art||key==Stores||key=="players.json"||
                Regex.IsMatch(key,@"\A(Art\\(?:facts187\.dat|[a-f0-9]{32}\.(?:image|wall))|Community\\awards-[a-f0-9]{32}\.dat|(player|collections)-[1-8]\.json)\z"),"Unexpected file.");
            Need(names.Add(key)&&Hash(Read(Path.Combine(dir,key),16*MB))==pair.Value,"Incomplete or altered transfer.");
        }
        Need(names.Contains(Art)&&names.Contains(Stores)&&names.Contains("players.json")&&names.Contains("player-1.json"),"Missing index.");
        var rows=Open<ClassicArchive.Record[]>(Path.Combine(dir,Art),"Luma.Classic.Art.1",8*MB);
        var games=Open<NativeStores160.Title[]>(Path.Combine(dir,Stores),"Luma.Stores.160",16*MB);
        if(manifest.recovery189)Need(MatchProducts189(Secondary189(rows,manifest.stores),games),"Inconsistent store recovery copy.");
        var ids=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var guids=new HashSet<Guid>();
        int images=0,awardFiles=0,objectives=0,clientLists=0;
        foreach(var row in rows){
            Guid previous;
            Need(!String.IsNullOrEmpty(row.id)&&!HasPath(row.id)&&!HasPath(row.name)&&ids.Add(row.id)&&
                Guid.TryParseExact(row.previous,"D",out previous)&&previous!=Guid.Empty&&guids.Add(previous),"Duplicate or invalid identity.");
            if(names.Contains(@"Art\"+Lib181.NativeHash(row.id)+".image"))images++;
            if(names.Contains(BadgePath(row.id))){
                var saved=Open<ClassicCommunity.Snapshot[]>(Path.Combine(dir,BadgePath(row.id)),"Luma.Awards.161/"+row.id,8*MB);
                Need(saved!=null&&saved.Length>0&&saved.Length<=5000&&saved.All(x=>x!=null&&
                    (!x.hidden||!x.unlocked&&x.title=="Logro secreto"&&x.detail==""&&x.art==""))&&
                    (row.total<1||row.total==saved.Length&&(row.unlocked<0||row.unlocked==saved.Count(x=>x.unlocked))),
                    "Invalid or conflicting achievement snapshot.");
                if(saved.Any(x=>!String.IsNullOrEmpty(x.client184))){
                    Need(Regex.IsMatch(saved[0].client184??"",@"\A[a-f0-9]{32}\z")&&saved.All(x=>x.client184==saved[0].client184),
                        "Mixed client accounts.");
                    clientLists++;
                }
                awardFiles++;objectives+=saved.Length;
            }
        }
        Need(clientLists==manifest.clientLists184&&awardFiles==manifest.awardFiles&&objectives==manifest.objectives&&
            awardFiles==names.Count(x=>x.StartsWith(@"Community\",StringComparison.Ordinal)),"Missing achievements.");
        Need(rows.Length==manifest.rows&&games.Length==manifest.stores&&images==manifest.images&&
            images+manifest.missing==rows.Length&&games.All(g=>ids.Contains(g.Key)&&!HasPath(g.name))&&
            games.Select(g=>g.Key).Distinct().Count()==games.Length,"Unexpected record counts.");
        var options=Json.Deserialize<ClassicHost.Options>(Text(Read(Path.Combine(dir,"players.json"),4096)));
        Need(options.Valid()&&names.Contains("player-"+(options.seat+1)+".json"),"Missing selected profile.");
        int history=0,recent=0,favorites=0,seats=0;
        for(int i=1;i<=8;i++){
            string key="player-"+i+".json";
            if(!names.Contains(key))continue;
            var order=Order181.Read(Path.Combine(dir,key));
            OrderSafe(order);
            history+=order.history.Count;recent+=order.recent.Count;favorites+=order.favorites.Count;seats++;
            string collection="collections-"+i+".json";
            if(names.Contains(collection))Need(Json.Deserialize<ClassicHost.SmartProfile>(Text(Read(Path.Combine(dir,collection),900000))).Accept(i-1),"Invalid collection marks.");
        }
        Need(history==manifest.history&&recent==manifest.recent&&favorites==manifest.favorites&&seats==manifest.seats,"Incomplete history.");
        return String.Format(CultureInfo.InvariantCulture,
            "PASS catalog-only | identities={0} products={1} emulators={2} covers={3} missing-at-source={4} profiles={5} history={6} recent={7} favorites={8} awards={9} objectives={10} ignored-or-empty={11} client-lists={12}",
            rows.Length,games.Length,manifest.emulators,images,manifest.missing,seats,history,recent,favorites,awardFiles,objectives,manifest.skipped,clientLists)+VerifyDetails187(dir,names,ids,manifest);
    }
    internal static bool Dispatch(string[] args){
        if(args.Length==0||args[0]!="--stage-catalog181")return false;
        try{
            string stage=AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
            string current=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LumaPC");
            Need(args.Length==2&&!String.Equals(stage,current,StringComparison.OrdinalIgnoreCase)&&
                String.Equals(stage,Environment.GetEnvironmentVariable("LUMA_STAGE_CATALOG181"),StringComparison.OrdinalIgnoreCase),
                "A verified staging directory is required.");
            Console.WriteLine(Run(args[1],stage,args[1]=="--verify"));
            Environment.ExitCode=0;
        }catch(Exception ex){
            Console.Error.WriteLine(ex is InvalidDataException?ex.Message:"Catalogue transfer aborted. Check source and staging directories.");
            Environment.ExitCode=4;
        }
        return true;
    }
    static string Run(string source,string stage,bool verifyOnly){
        Need(Lib181.LocalFolder(stage),"Local staging directory required.");
        string output=Path.Combine(stage,"Preview");
        if(verifyOnly)return Verify(output);
        Need(Lib181.LocalFolder(source)&&!String.Equals(source,stage,StringComparison.OrdinalIgnoreCase)&&
            !Directory.Exists(output)&&!File.Exists(output),"A fresh staging directory is required.");
        string temp=Path.Combine(stage,"Catalog181-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        Need(Lib181.LocalFolder(temp),"Staging path changed.");
        Catalog(source,temp);
        string result=Verify(temp);
        Directory.Move(temp,output);
        return result;
    }
}
