using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using Lib176=NativeLibrary159;
using Map176=System.Collections.Generic.Dictionary<string,object>;

// Explicit offline recovery. The user supplies IDs, never a key or a web
// session. Resolve each card independently against published local metadata.
// Neither a file nor a catalog match grants a license or starts a download.
internal static partial class NativeStores160 {
    internal sealed class Review176 {
        internal SteamPicker180 picker180;
        internal int option,read,duplicates,available;
        internal int Unverified{get{return read-duplicates-available-additions.Length;}}
        internal string owner;
        internal string[] previous,proposed;
        internal Title[] additions;
        internal bool Remove{get{return option>=3;}}
        internal string Store{get{return Source176(option);}}
    }
    static readonly string[] ListNames176={"steam.json","steam.txt","xbox.txt"};
    static readonly UTF8Encoding Encoder176=new UTF8Encoding(false,true);
    static string Source176(int option){
        if(option<0||option>4)throw new InvalidDataException();
        return option==2||option==4?"Xbox":"Steam";
    }
    static int Max176(string store){return store=="Steam"?4096:1024;}
    static string Owner176(string store){
        if(store=="Xbox")return "Xbox.Windows";
        uint id=NativeCommunity160.ActiveSteam();
        if(id==0)throw new InvalidOperationException();
        return "Steam."+Lib176.NativeHash("Catalog176/"+id.ToString(CultureInfo.InvariantCulture));
    }
    static string File176(string owner){return Path.Combine(home,"local-"+owner+".dat");}
    static string[] Ids176(int option,string text,bool canonicalOnly=false){
        string store=Source176(option);
        var ids=new List<string>();
        if(String.IsNullOrWhiteSpace(text)||text.Length>4<<20)throw new InvalidDataException();
        if(option==0){
            // GetOwnedGames response saved as JSON. Discard all descriptive
            // fields, URLs and durations, even if names appear to be valid.
            var js=new JavaScriptSerializer{MaxJsonLength=4<<20,RecursionLimit=8};
            var root=js.DeserializeObject(text) as Map176;
            var body=Field(root,"response") as Map176;
            var games=Field(body,"games") as object[];
            object total=Field(body,"game_count");
            if(root==null||root.Count!=1||body==null||body.Count!=2||!(total is int)||games==null||
                (int)total!=games.Length||games.Length>Max176(store))throw new InvalidDataException();
            foreach(object obj in games){
                var row=obj as Map176;
                var id=Field(row,"appid");
                if(!(id is int)&&!(id is long))throw new InvalidDataException();
                ids.Add(Convert.ToString(id,CultureInfo.InvariantCulture));
            }
        }else{
            int number=0;
            foreach(var row in text.Split('\n')){
                ++number;
                string id=row.Trim();
                if(id.Length==0)continue;
                if(ids.Count>=Max176(store))throw new InvalidDataException();
                try{ids.Add(canonicalOnly?id:ProductLine179(store,id));}
                catch(InvalidDataException){throw new InvalidLine179(number);}
            }
        }
        if(ids.Count==0||ids.Any(i=>store=="Steam"?!NativeCommunity160.SteamId(i):
            !Match(i,"[A-Z0-9]{12}")&&(canonicalOnly||!WindowsId(i))))
            throw new InvalidDataException();
        return ids.ToArray();
    }
    static string[] Prior176(string store,string owner){
        string path=File176(owner);
        if(!File.Exists(path))return new string[0];
        if(!Lib176.LocalFile(path,128<<10))throw new InvalidDataException();
        var data=ProtectedData.Unprotect(File.ReadAllBytes(path),Encoder176.GetBytes("Luma.Local.176/"+owner),DataProtectionScope.CurrentUser);
        var ids=Ids176(store=="Steam"?1:2,Encoder176.GetString(data),true);
        if(ids.Distinct().Count()!=ids.Length)throw new InvalidDataException();
        return ids;
    }
    static Title[] WindowsGames176(string[] ids,Dictionary<uint,string> metadata){
        return ids.Where(id=>KeyOf("Steam",id)!=""&&metadata.ContainsKey(UInt32.Parse(id,CultureInfo.InvariantCulture)))
            .Select(id=>new Title("Steam",id,metadata[UInt32.Parse(id,CultureInfo.InvariantCulture)]))
            .Where(t=>t.name.Length>0).ToArray();
    }
    static Dictionary<string,XboxCandidate172> XboxClaims176(Dictionary<string,string> products){
        var output=new Dictionary<string,XboxCandidate172>();
        foreach(var pair in products){
            var row=Field(CacheDocument172(pair.Value),"data") as Map176;
            string pfn=CatalogFamily172(pair.Key,row);
            if(pfn==""||!Object.Equals(Field(row,"isDownloadable"),true))continue;
            var title=new Title("Xbox",pair.Key,Value(row,"title"));
            if(title.name.Length>0)output.Add(pair.Key,new XboxCandidate172{family=pfn,game=title});
        }
        return output;
    }
    static Title[] Verify176(string store,string[] ids,Dictionary<string,Title> existing,HashSet<string> installed){
        if(ids.Length==0)return new Title[0];
        var wanted=ids.Distinct(StringComparer.Ordinal).Where(id=>{
            string key=KeyOf(store,id);
            return key!=""&&!installed.Contains(key)&&!existing.ContainsKey(key);
        }).ToArray();
        if(wanted.Length==0)return new Title[0];
        if(store=="Steam"){
            string root=SteamRoot();
            if(String.IsNullOrEmpty(root))return new Title[0];
            string shards=Path.Combine(root,@"appcache\appinfo");
            if(!Lib176.LocalFolder(shards))return new Title[0];
            var metadata=new Dictionary<uint,string>();
            var selected=new HashSet<uint>(wanted.Select(id=>UInt32.Parse(id,CultureInfo.InvariantCulture)));
            NativeCommunity160.ReadSmartShards(shards,selected,metadata);
            return WindowsGames176(wanted,metadata);
        }
        if(!Lib176.LocalFile(XboxMetadata172,512L<<20))return new Title[0];
        using(var db=new XboxSnapshot172(XboxMetadata172,Stopwatch.StartNew())){
            var candidates=XboxClaims176(db.Catalog("product_summary",wanted));
            var aliases=db.Catalog("product_altid_pfn",candidates.Values.Select(candidate=>candidate.family));
            return XboxCards176(candidates,aliases,existing,installed);
        }
    }
    static Title[] XboxCards176(Dictionary<string,XboxCandidate172> candidates,Dictionary<string,string> aliases,
        Dictionary<string,Title> existing,HashSet<string> installed){
        return candidates.Values.Where(item=>{
            string alias=KeyOf("Xbox",item.family);
            return !installed.Contains(alias)&&!existing.ContainsKey(alias)&&CacheProduct172(aliases,item.family)==item.game.token;
        }).Select(item=>item.game).ToArray();
    }
    static void AddLists176(Dictionary<string,Title> cards,HashSet<string> installed,string store=null){
        foreach(string source in new[]{"Steam","Xbox"}){
            if(store!=null&&source!=store)continue;
            try{
                string owner=Owner176(source);
                string[] ids=Prior176(source,owner);
                if(ids.Length==0)continue;
                var add=Verify176(source,ids,cards,installed);
                if(Owner176(source)==owner)foreach(var item in add)Add(cards,item);
            }catch{/* A missing account or unreadable file must not hide installed games. */}
        }
        AddPrevious184(cards,installed,store);
        AddPortable185(cards,installed,store);
        AddExports186(cards,installed,store);
    }
    internal static Review176 ReviewList176(int option){return ReviewAt178(option,null);}
    static Review176 ReviewAt178(int option,string testFolder){
        string store=Source176(option);
        string owner=Owner176(store);
        var old=Prior176(store,owner);
        var review=new Review176{option=option,owner=owner,previous=old,proposed=new string[0],additions=new Title[0]};
        if(review.Remove)return review;
        string docs=testFolder??Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        if(String.IsNullOrEmpty(docs))throw new IOException();
        string path=Path.Combine(docs,"Luma",ListNames176[option]);
        if(!Lib176.LocalFile(path,4<<20))throw new FileNotFoundException();
        string[] input;
        using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
            if(file.Length>4<<20)throw new InvalidDataException();
            using(var reader=new StreamReader(file,Encoder176,true))input=Ids176(option,reader.ReadToEnd());
        }
        var installed=Lib176.StoreGames172();
        var existing=new Dictionary<string,Title>(StringComparer.Ordinal);
        // This lookup uses only the native catalog, never the old launcher.
        var current=ReadCatalog160(installed,false,true,false,false);
        foreach(var item in current)if(item.source==store)existing[item.id]=new Title(store,item.token,item.name);
        ReviewInput179(review,input,existing,WithXboxCodes(installed));
        if(review.proposed.Length>Max176(store)||Owner176(store)!=owner)throw new InvalidDataException();
        return review;
    }
    internal static bool ConfirmList176(Review176 review){
        lock(gate){
            if(review==null||review.picker180!=null&&!review.picker180.Ready(review)||
                !review.Remove&&review.additions.Length==0||review.owner!=Owner176(review.Store)||
                !Prior176(review.Store,review.owner).SequenceEqual(review.previous))return false;
            if(!Ensure(Path.GetDirectoryName(home))||!Ensure(home))return false;
            string path=File176(review.owner);
            if(review.Remove){
                if(review.previous.Length==0||!Lib176.LocalFile(path,128<<10))return false;
                File.Delete(path);
                return true;
            }
            // Commit exactly the reviewed IDs. Never re-open the user's input
            // after approval and never replace the migrated or installed set.
            string tmp=Path.Combine(home,Guid.NewGuid().ToString("N")+".tmp");
            var bytes=ProtectedData.Protect(Encoder176.GetBytes(String.Join("\n",review.proposed)),
                Encoder176.GetBytes("Luma.Local.176/"+review.owner),DataProtectionScope.CurrentUser);
            try{
                using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){f.Write(bytes,0,bytes.Length);f.Flush(true);}
                if(Owner176(review.Store)!=review.owner)return false;
                if(review.previous.Length==0)File.Move(tmp,path);
                else if(Lib176.LocalFile(path,128<<10))File.Replace(tmp,path,null);
                else return false;
                return true;
            }finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
    }
}
