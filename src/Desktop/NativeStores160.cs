using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Game160=NativeLibrary159.Entry;
using Library160=NativeLibrary159;

// Store cards represent an invitation to install. They never supply launch
// commands, executable paths, URLs or evidence of a currently valid license.
internal static partial class NativeStores160 {
    static readonly string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
#if LUMA_PARITY
    static readonly string home=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Preview","Stores");
#else
    static readonly string home=Path.Combine(local,@"LumaPC\Native159\Stores");
#endif
    static readonly string archive=Path.Combine(home,"library.dat");
    static readonly string art=Path.Combine(home,"art");
    static readonly byte[] scope=Encoding.ASCII.GetBytes("Luma.Stores.160");
    static readonly object gate=new object();
    const int Limit=20000;
    const int MaxBytes=16*1024*1024;
    static readonly StringComparer Ignore=StringComparer.OrdinalIgnoreCase;

    internal sealed class Title {
        public string source,token,name;
        internal string ns="",catalog="";
        internal string[] posters=new string[0];
        internal string Key{get{return KeyOf(source,token);}}
        public Title(){}
        internal Title(string source,string token,string name){this.source=source;this.token=token;this.name=Clean(name);}
    }
    static string Clean(string value){
        return new string((value??"").Take(180).Select(c=>Char.IsControl(c)||Char.GetUnicodeCategory(c)==UnicodeCategory.Format||
            c=='\u2028'||c=='\u2029'?' ':c).ToArray()).Trim();
    }
    static bool Match(string id,string pattern){return id!=null&&id.Length<=150&&Regex.IsMatch(id,@"\A"+pattern+@"\z",RegexOptions.CultureInvariant);}
    static bool WindowsId(string id){return Match(id,@"[A-Za-z0-9.-]{3,50}_[A-Za-z0-9]{13}");}
    internal static string KeyOf(string source,string token){
        uint app;
        if(source=="Steam"&&Match(token,"[1-9][0-9]{0,9}")&&UInt32.TryParse(token,out app)&&
            token!="228980"&&token!="431960"&&token!="1628350"&&token!="1391110"&&token!="1070560")return "steam_"+token;
        if(source=="GOG"&&Match(token,"[1-9][0-9]{0,18}"))return "gog_"+token;
        if(source=="Epic"&&Library160.SafeProduct(token))return "epic_"+Library160.NativeHash(token);
        if(source=="Xbox"&&(WindowsId(token)||Match(token,"[A-Za-z0-9]{12}")))return "xbox_"+Library160.NativeHash(token.ToUpperInvariant());
        return "";
    }
    internal static bool IsRemote(Game160 item){return item!=null&&item.start==null&&item.file==""&&item.root=="";}
    static HashSet<string> Installed(IEnumerable<Game160> localGames){
        var ids=new HashSet<string>(StringComparer.Ordinal);
        foreach(var card in localGames){
            if(card==null||IsRemote(card))continue;
            ids.Add(card.id);
            if(card.source=="Xbox"){
                string family=XboxInstalledFamily(card);
                if(family!="")ids.Add(KeyOf("Xbox",family));
            }
        }
        return ids;
    }
    static void Add(Dictionary<string,Title> list,Title row){
        if(row==null||String.IsNullOrWhiteSpace(row.name))return;
        string key=row.Key;
        if(key==""||list.Count>=Limit||list.ContainsKey(key))return;
        list.Add(key,row);
    }
    internal static Title[] ImportRows(IEnumerable<ConsoleLibrary80.Entry> records,Game160[] installed){
        var claimed=Installed(installed);
        var result=new Dictionary<string,Title>();
        foreach(var row in records.Take(Limit)){
            if(row==null||row.installed||row.downloading||claimed.Contains(KeyOf(row.source,row.storeId)))continue;
            Add(result,new Title(row.source,row.storeId,row.name));
        }
        return result.Values.ToArray();
    }
    internal static int ImportCount(Game160[] installed){
        try{return ImportRows(ConsoleLibrary80.Read().items.Values,installed).Length;}catch{return 0;}
    }
    static bool Ensure(string path){
        if(!Library160.LocalFolder(Path.GetDirectoryName(path)))return false;
        Directory.CreateDirectory(path);
        return Library160.LocalFolder(path);
    }
    static JavaScriptSerializer Json(){return new JavaScriptSerializer{MaxJsonLength=MaxBytes,RecursionLimit=14};}
    static Title[] Saved(){
#if LUMA_PARITY
        bool recovered;
        return Saved189(out recovered);
#else
        return ReadArchive(archive);
#endif
    }
    static Title[] ReadArchive(string path){
        if(!Library160.LocalFile(path,MaxBytes))return new Title[0];
        byte[] bytes=ProtectedData.Unprotect(File.ReadAllBytes(path),scope,DataProtectionScope.CurrentUser);
        var raw=Json().Deserialize<Title[]>(Encoding.UTF8.GetString(bytes));
        if(raw==null||raw.Length>Limit)throw new InvalidDataException();
        return raw.Where(x=>x!=null).Select(x=>new Title(x.source,x.token,x.name)).ToArray();
    }
    static void Save(Title[] list){
        if(!Ensure(Path.GetDirectoryName(home))||!Ensure(home))throw new IOException();
        byte[] bytes=ProtectedData.Protect(Encoding.UTF8.GetBytes(Json().Serialize(list)),scope,DataProtectionScope.CurrentUser);
        if(bytes.Length>MaxBytes)throw new InvalidDataException();
        string tmp=Path.Combine(home,Guid.NewGuid().ToString("N")+".tmp");
        try{
            File.WriteAllBytes(tmp,bytes);
            if(File.Exists(archive)){
                if(!Library160.LocalFile(archive,MaxBytes))throw new InvalidDataException();
                File.Replace(tmp,archive,null);
            }else File.Move(tmp,archive);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    static readonly string covers=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),@"Playnite\library\files");
    static string CoverPath(Title row){return Path.Combine(art,row.Key+".jpg");}
    // Some exported .jpg files contain PNGs. Validate the real header and
    // IHDR dimensions before the existing decoder re-encodes a bounded JPEG.
    internal static bool EmbeddedPng160(byte[] header){
        if(header==null||header.Length<24||BitConverter.ToUInt64(header,0)!=0x0A1A0A0D474E5089UL||
            BitConverter.ToUInt32(header,8)!=0x0D000000||BitConverter.ToUInt32(header,12)!=0x52444849)return false;
        int w=System.Net.IPAddress.NetworkToHostOrder(BitConverter.ToInt32(header,16));
        int h=System.Net.IPAddress.NetworkToHostOrder(BitConverter.ToInt32(header,20));
        return w>0&&h>0&&w<=8192&&h<=8192&&(long)w*h<=18000000;
    }
    static void CopyCover(Title row,ConsoleLibrary80.Entry candidate,ref long remaining){
        // Restrict the legacy artwork to JPEG/PNG files under its library root.
        // Never follow URLs, take command data or retain a path into that library.
        if(candidate==null||!ConsoleLibrary80.Allowed(candidate.cover,covers)||!Library160.LocalFile(candidate.cover,8388608))return;
        string dest=CoverPath(row);
        if(File.Exists(dest)||!Ensure(art))return;
        string original=Library160.NativeArt(candidate.cover);
        if(String.IsNullOrEmpty(original)){
            using(var reader=new BinaryReader(File.OpenRead(candidate.cover)))
                if(!EmbeddedPng160(reader.ReadBytes(24)))return;
        }
        var bytes=ConsoleLibrary80.Cover(candidate);
        if(bytes==null||bytes.Length==0||bytes.Length>remaining)return;
        using(var output=new FileStream(dest,FileMode.CreateNew,FileAccess.Write))output.Write(bytes,0,bytes.Length);
        remaining-=bytes.Length;
    }

    // Only true on local confirmation. Read(false) never opens the former library.
    internal static Game160[] Read(Game160[] installed,bool includeSnapshot){
        return ReadCatalog160(installed,includeSnapshot,true);
    }
    static Game160[] ReadCatalog160(Game160[] installed,bool includeSnapshot,bool useArchive,bool withUserLists=true,bool publish=true){
#if LUMA_PARITY
        if(includeSnapshot)throw new InvalidOperationException("Use the isolated import.");
#endif
        lock(gate){
            var owned=new Dictionary<string,Title>();
            var present=WithXboxCodes(installed);
#if LUMA_PARITY
            bool restored189=false;
            if(useArchive)foreach(var row in Saved189(out restored189))Add(owned,row);
            if(useArchive&&publish)Recovered189=restored189;
#else
            if(useArchive)try{foreach(var row in Saved())Add(owned,row);}catch{if(includeSnapshot)throw;}
#endif
            var oldArt=new Dictionary<string,ConsoleLibrary80.Entry>();
            if(includeSnapshot){
                var catalog=ConsoleLibrary80.Read();
                if(catalog.invalid)throw new InvalidDataException();
                foreach(var row in ImportRows(catalog.items.Values,installed))Add(owned,row);
                foreach(var candidate in catalog.items.Values){
                    string key=KeyOf(candidate.source,candidate.storeId);
                    if(!candidate.installed&&owned.ContainsKey(key)&&!oldArt.ContainsKey(key))oldArt[key]=candidate;
                }
                if(owned.Count>0)Save(owned.Values.ToArray());
            }
#if LUMA_PARITY
            bool migratedSteam=owned.Values.Any(t=>t.source=="Steam");
#endif
            try{foreach(var row in Galaxy())Add(owned,row);}catch{}
#if LUMA_PARITY
            AddSteamActivity173(owned,present,migratedSteam);
            IncludeXbox172(owned,present);
            if(useArchive&&withUserLists)AddLists176(owned,present);
#endif
            var egl=EpicDir();
            Dictionary<string,Title> epic=null;
            try{
#if LUMA_PARITY
                epic=ReadEpic178(egl,publish);
#else
                epic=Epic(egl);
#endif
                foreach(var item in epic){
                    Title found;
                    if(owned.TryGetValue(item.Key,out found)){
                        found.ns=item.Value.ns;found.catalog=item.Value.catalog;found.posters=item.Value.posters;
                    }else Add(owned,item.Value);
                }
            }catch{}
            if(publish)epicKeys=epic==null?new HashSet<string>():new HashSet<string>(epic.Keys,StringComparer.Ordinal);
            Library160.EpicArt159 epicArt=null;
            try{epicArt=new Library160.EpicArt159(egl);}catch{}
#if LUMA_PARITY
            if(publish&&epic!=null)foreach(var extra in extras178.Values)extra.art=epicArt;
#endif
            string steam=SteamRoot();
            string[] caches=Library160.GalaxyCaches160();
            var result=new List<Game160>();
            var index=new ImageIndex(steam,caches,egl,epicArt,useArchive);
            long remaining=96L<<20;
            foreach(var pair in owned){
                if(present.Contains(pair.Key))continue;
                var row=pair.Value;
                index.entries.Add(pair.Key,row);
                try{
                    ConsoleLibrary80.Entry candidate;
                    if(oldArt.TryGetValue(pair.Key,out candidate)&&!index.HasPoster(row))
                        CopyCover(row,candidate,ref remaining);
                }catch{}
                result.Add(Card(row,Poster+pair.Key,Scene+pair.Key));
            }
            if(publish)imageIndex=index;
            return result.OrderBy(x=>x.name,StringComparer.CurrentCultureIgnoreCase).ThenBy(x=>x.id,StringComparer.Ordinal).ToArray();
        }
    }
    internal static Game160 Card(Title t,string cover,string wall){
        return new Game160(t.Key,t.name,t.source,cover,wall,null){token=t.token};
    }
    // Rebuild the actual destination on every request; a painted tile alone
    // cannot initiate a download. Never invoke delegates from remote cards.
    static Title Validate(Game160 item){
        if(!CanInstall(item))return null;
        var installed=Library160.Read();
        var present=WithXboxCodes(installed);
        if(present.Contains(item.id))return null;
        var records=new Dictionary<string,Title>();
        lock(gate){
            try{foreach(var t in Saved())Add(records,t);}catch{}
#if LUMA_PARITY
            bool migratedSteam=records.Values.Any(t=>t.source=="Steam");
#endif
            try{foreach(var t in Galaxy())Add(records,t);}catch{}
#if LUMA_PARITY
            if(item.source=="Steam")AddSteamActivity173(records,present,migratedSteam,item.token);
            if(item.source=="Xbox"){
                IncludeXbox172(records,present);
                if(present.Contains(item.id))return null;
            }
            if(!records.ContainsKey(item.id))AddLists176(records,present,item.source);
#endif
            if(item.source=="Epic"){
                var epic=Epic(EpicDir());
                Title matched;
                if(epic.TryGetValue(item.id,out matched)){
                    if(records.ContainsKey(item.id))matched.name=records[item.id].name;
                    records[item.id]=matched;
                }
            }
        }
        Title verified;
        if(!records.TryGetValue(item.id,out verified)||verified.source!=item.source||verified.token!=item.token||
            verified.name!=item.name||Card(verified,"","").guid!=item.guid)return null;
        return verified;
    }
}

internal static partial class NativeLibrary159 {
    internal static string[] GalaxyCaches160(){
        return Dirs(Path.Combine(commonData,@"GOG.com\Galaxy\webcache"),128)
            .Where(d=>Regex.IsMatch(Path.GetFileName(d),@"\A[0-9]+\z")).ToArray();
    }
    internal static void SteamImages160(string root,string id,out string cover,out string wall){
        string cache=Path.Combine(root,@"appcache\librarycache");
        cover=SteamArt(cache,id,false);wall=SteamArt(cache,id,true);
    }
    internal static void GalaxyImages160(string[] caches,string id,out string cover,out string wall){
        cover=GogImage(caches,id,false);wall=GogImage(caches,id,true);
    }
}
