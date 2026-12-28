using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Game=NativeLibrary159.Entry;
using Item=NativeCommunity160.Item;
using Result=NativeCommunity160.Result;

// Offline, explicit conversion of a SuccessStory 3.7.1 snapshot. Mirrors Luma
// Deck's Achievements.cs and AwardArt.cs. Do not load the extension, retain its
// profile paths or expose credentials or hidden objectives in the portable UI.
internal static partial class ClassicCommunity {
    internal const string Extension=@"Playnite\ExtensionsData\cebe6d32-8c46-4459-b993-5a5189d60788\SuccessStory";
    static readonly string Folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Preview","Community");
    const int MaxBytes=8<<20;
    static string FileName(string key){return Path.Combine(Folder,"awards-"+NativeLibrary159.NativeHash(key)+".dat");}
    static byte[] Entropy(string key){return Encoding.UTF8.GetBytes("Luma.Awards.161/"+key);}
    static JavaScriptSerializer Json(){return new JavaScriptSerializer{MaxJsonLength=MaxBytes,RecursionLimit=16};}
    sealed class Source {
        public string Id{get;set;}
        public bool IsIgnored{get;set;}
        public bool IsDeleted{get;set;}
        public List<SourceItem> Items{get;set;}
    }
    sealed class SourceItem {
        public string Name{get;set;}
        public string Description{get;set;}
        public bool IsHidden{get;set;}
        public string DateUnlocked{get;set;}
        public string UrlLocked{get;set;}
        public string UrlUnlocked{get;set;}
    }
    public sealed class Snapshot {
        public string title,detail,art,client184;
        public bool hidden,unlocked;
        public long ticks;
    }
    static string Text(string s,int max){
        string t=new string((s??"").Take(max).Where(c=>!Char.IsControl(c)&&Char.GetUnicodeCategory(c)!=UnicodeCategory.Format).ToArray()).Trim();
        return t.Length>0&&Char.IsHighSurrogate(t[t.Length-1])?t.Substring(0,t.Length-1):t;
    }
    internal static string Icon(string source,string app,string url){
        if(String.IsNullOrEmpty(url)||url.Length>900||url.Contains(".."))return "";
        if(source=="Steam")return NativeCommunity160.SteamIcon(app,url);
        if(source=="GOG"&&Regex.IsMatch(url,@"\Ahttps://(?:images\.gog\.com|images(?:-[0-9])?\.gog-statics\.com)/[a-fA-F0-9]{24,128}(?:_[A-Za-z0-9_-]{1,48})?(?:\.(?:png|jpe?g))?\z"))return url;
        if(source=="Epic"&&Regex.IsMatch(url,@"\Ahttps://cdn[12]\.(?:epicgames|unrealengine)\.com/(?:[a-zA-Z0-9_-]{1,100}/){0,6}[a-zA-Z0-9_.-]{1,180}\.(?:jpe?g|png)\z",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant))return url;
        if(source=="Xbox"){
            if(Regex.IsMatch(url,@"\Ahttps://image-ssl\.xboxlive\.com/global/t\.[0-9a-fA-F]{1,16}/ach/0/[0-9a-fA-F]{1,16}\z"))return url;
            var m=Regex.Match(url,@"\Ahttps://images-eds-ssl\.xboxlive\.com/image\?url=([a-zA-Z0-9_.~-]{20,768})(?:&(?:h|w)=[0-9]{1,4}){0,2}\z");
            if(m.Success)return "https://images-eds-ssl.xboxlive.com/image?url="+m.Groups[1].Value+"&h=120&w=120";
        }
        return "";
    }
    static Snapshot[] Parse(string raw,Guid expected,string source,string app){
        if(expected==Guid.Empty||String.IsNullOrWhiteSpace(raw)||raw.Length>MaxBytes)return null;
        var file=Json().Deserialize<Source>(raw);
        Guid owner;
        if(file==null||!Guid.TryParse(file.Id,out owner)||owner!=expected||file.IsIgnored||file.IsDeleted||
            file.Items==null)return null;
        return ParseItems(file,source,app);
    }
    static Snapshot[] ParseItems(Source file,string source,string app){
        if(file.Items==null||file.Items.Count<1||file.Items.Count>5000||file.Items.Any(x=>x==null))return null;
        var list=new List<Snapshot>();
        foreach(var row in file.Items){
            DateTimeOffset date;
            bool done=DateTimeOffset.TryParseExact(row.DateUnlocked,new[]{"yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK","yyyy-MM-dd'T'HH:mm:ssK","yyyy-MM-dd"},
                CultureInfo.InvariantCulture,DateTimeStyles.AssumeLocal,out date)&&date.Year>1&&date.UtcDateTime<=DateTime.UtcNow.AddDays(1);
            if(!done&&row.IsHidden){list.Add(new Snapshot{title="Logro secreto",detail="",art="",hidden=true});continue;}
            string art=Icon(source,app,done?row.UrlUnlocked:row.UrlLocked);
            if(!done&&art=="")art=Icon(source,app,row.UrlUnlocked);
            list.Add(new Snapshot{title=String.IsNullOrWhiteSpace(row.Name)?"Logro":Text(row.Name,180),detail=Text(row.Description,1200),
                unlocked=done,ticks=done&&date.Year!=1982?date.UtcDateTime.Ticks:0,art=art});
        }
        return list.OrderByDescending(i=>i.unlocked).ThenByDescending(i=>i.ticks).ToArray();
    }
    // The one-time catalogue converter retains the same privacy filters as
    // the explicit import. An empty file or a stale count is not progress.
    internal static Snapshot[] Convert181(string raw,Guid id,string provider,string app,int total,int unlocked){
        var rows=Parse(raw,id,provider,app);
        if(rows==null||total>0&&(rows.Length!=total||unlocked>=0&&rows.Count(r=>r.unlocked)!=unlocked))return null;
        return rows;
    }
    internal static int Import(){
        string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),Extension);
        var catalog=ConsoleLibrary80.Read();
        if(catalog.invalid||catalog.items.Count<1||!NativeLibrary159.LocalFolder(root)){
            Console.WriteLine("No usable achievement export. Kept existing snapshots.");return 2;
        }
        if(!NativeCommunity160.PrepareSnapshots())throw new IOException("Invalid preview folder");
        int copied=0,rows=0,found=0,empty=0,invalid=0,mismatched=0;
        long budget=256L<<20;
        foreach(var group in catalog.items.Values.GroupBy(g=>NativeStores160.KeyOf(g.source,g.storeId))){
            if(group.Key==""||group.Count()!=1)continue;
            var row=group.First();
            Guid id;
            if(!Guid.TryParseExact(row.id,"D",out id)||id==Guid.Empty)continue;
            string path=Path.Combine(root,id.ToString("D")+".json");
            if(!NativeLibrary159.LocalFile(path,MaxBytes))continue;
            found++;
            Snapshot[] data;
            try{
                var bytes=NativeCommunity160.LocalData(path,MaxBytes);
                if(bytes==null||bytes.Length>budget){invalid++;continue;}
                budget-=bytes.Length;
                string raw=new UTF8Encoding(false,true).GetString(bytes).TrimStart('\ufeff');
                var source=Json().Deserialize<Source>(raw);
                Guid owner;
                if(source==null||!Guid.TryParse(source.Id,out owner)||owner!=id||source.IsDeleted||source.IsIgnored){invalid++;continue;}
                if(source.Items==null||source.Items.Count==0){empty++;continue;}
                data=ParseItems(source,row.source,row.storeId);
            }catch{invalid++;continue;}
            if(data==null){invalid++;continue;}
            if(row.total>0&&row.total!=data.Length||row.unlocked>=0&&row.total>0&&row.unlocked!=data.Count(x=>x.unlocked)){mismatched++;continue;}
            string dest=FileName(group.Key);
            if(File.Exists(dest)&&!NativeLibrary159.LocalFile(dest,MaxBytes)){invalid++;continue;}
            byte[] enc=ProtectedData.Protect(Encoding.UTF8.GetBytes(Json().Serialize(data)),Entropy(group.Key),DataProtectionScope.CurrentUser);
            if(enc.Length>MaxBytes){invalid++;continue;}
            string tmp=Path.Combine(Folder,Guid.NewGuid().ToString("N")+".tmp");
            using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write))f.Write(enc,0,enc.Length);
            if(File.Exists(dest))File.Replace(tmp,dest,null);else File.Move(tmp,dest);
            var copy=ReadKey179(group.Key);
            if(copy==null||Json().Serialize(copy)!=Json().Serialize(data))throw new InvalidDataException("Achievement readback mismatch");
            copied++;rows+=copy.Length;
        }
        Console.WriteLine("Achievement files with known game IDs={0}, empty={1}, ignored or invalid={2}, different totals={3}.",
            found,empty,invalid,mismatched);
        Console.WriteLine("Verified local achievement snapshots: {0} games / {1} objectives",copied,rows);
        if(copied==0)Console.WriteLine("No compatible achievement rows. Previous data and native provider records kept.");
        return copied==0||mismatched+invalid!=0?4:0;
    }
    static Snapshot[] Read(Game g){
        string key=NativeStores160.KeyOf(g.source,g.source=="Xbox"?(g.token??"").Split('!')[0]:g.token);
        var data=ReadKey179(key);
        if(data==null||data.All(x=>String.IsNullOrEmpty(x.client184)))return data;
        return Match184(data,key,NativeCommunity160.Owner184(g.source))?data:null;
    }
    static Snapshot[] ReadKey179(string key){
        if(String.IsNullOrEmpty(key))return null;
        try{
            var bytes=NativeCommunity160.LocalData(FileName(key),MaxBytes);
            if(bytes==null)return null;
            var saved=Json().Deserialize<Snapshot[]>(Encoding.UTF8.GetString(ProtectedData.Unprotect(bytes,Entropy(key),DataProtectionScope.CurrentUser)));
            return saved!=null&&saved.Length>0&&saved.Length<=5000&&saved.All(o=>o!=null)?saved:null;
        }catch{return null;}
    }
    static Result Combine(Game g,Result now,Snapshot[] rows,string fallback){
        if(now.total>0&&now.unlocked>=0&&(rows==null||rows.Length!=now.total||
            rows.Count(x=>x.unlocked&&!x.hidden)!=now.unlocked||now.items.Count(x=>x.action=="")>=now.total))return now;
        string[] digits=(fallback??"").Split('/');
        int total=-1,won=-1,n;
        if(digits.Length==2&&Int32.TryParse(digits[1],out n)&&n>0&&n<=100000){
            total=n;if(Int32.TryParse(digits[0],out n)&&n>=0&&n<=total)won=n;
        }
        bool replacing=rows!=null&&(total<1||total==rows.Length)&&(now.total<1||now.total==rows.Length);
        if(replacing){
            if(now.total>0&&now.unlocked>=0){won=now.unlocked;total=now.total;}
            int actual=rows.Count(x=>x.unlocked&&!x.hidden);
            if(won>=0&&won!=actual)replacing=false;
            else{
                var result=new List<Item>();
                foreach(var r in rows){
                    if(r.hidden){result.Add(new Item{title="Logro secreto",hidden=true});continue;}
                    string url=Icon(g.source,g.token,r.art);
                    string when=r.unlocked&&r.ticks>0&&r.ticks<DateTime.MaxValue.Ticks?
                        "   ·   "+new DateTime(r.ticks,DateTimeKind.Utc).ToLocalTime().ToString("d MMM yyyy",CultureInfo.GetCultureInfo("es-ES")):"";
                    result.Add(new Item{title=r.title,detail=Text(r.detail,1200)+when,id=g.source=="Steam"?g.token:g.source,
                        date=r.ticks,unlocked=r.unlocked,icon=url,image=NativeCommunity160.PreviewIcon(url)});
                }
                now.items=result.Concat(now.items.Where(x=>x.action!="")).ToArray();total=rows.Length;won=actual;
            }
        }
        if(total<1)return now;
        if(now.total>0&&total!=now.total)return now;
        now.total=total;now.unlocked=won;
        now.summary=(won<0?"—":won.ToString())+" / "+total+"   ·   "+g.source+(replacing?"   ·   Copia local":"   ·   Resumen importado");
        return now;
    }
    // Do not read the Windows account's unlocks or imported personal archive
    // for a separate local player. A missing count is unknown, never zero.
    internal static Result LocalProgress177(Game game,Luz.NativeOrder159 order){
        Luz.History159 own;
        if(game!=null&&order!=null&&order.history.TryGetValue(game.id,out own)&&own.total>0&&
           own.wins>=0&&own.wins<=own.total)
            return new Result{unlocked=own.wins,total=own.total,summary=own.wins+" / "+own.total+"   ·   Este perfil"};
        return new Result{summary="Este perfil aún no tiene datos de logros"};
    }
    internal static Result Awards(Game g){
        Result result=NativeCommunity160.Awards(g);
        if(g==null)return result;
        string fallback=ClassicArchive.Progress(g);
        if(fallback==""&&g.source=="Xbox"){
            string token=(g.token??"").Split('!')[0],key=NativeStores160.KeyOf("Xbox",token);
            if(key!=""&&key!=g.id)fallback=ClassicArchive.Progress(new Game(key,g.name,"Xbox","","",null){token=token});
        }
        return Combine(g,result,Read(g),fallback);
    }
    static readonly object presenceGate=new object();
    static int presence;
    internal static void Session(string title){
        int epoch=Interlocked.Increment(ref presence);
        Task.Run(()=>{try{lock(presenceGate)if(epoch==presence)NativeCommunity160.Session(title);}catch{}});
    }
    internal static void Check(){
        CheckClients184();
        Guid gid=Guid.NewGuid();
        string remote="https://cdn1.epicgames.com/game/badge.png";
        var serialized=Json().Serialize(new{Id=gid.ToString(),Items=new object[]{
            new{Name="Victoria",Description="Ganar la carrera",UrlUnlocked=remote,DateUnlocked="1982-01-01"},
            new{Name="Secreto",Description="Invisible",IsHidden=true,UrlLocked=remote},
            new{Name="Seguir",UrlLocked="https://cdn1.epicgames.com.evil.com/a.png"}}});
        if(ParseItems(new Source{Items=new List<SourceItem>()},"Steam","123")!=null||
            ParseItems(new Source{Items=new List<SourceItem>{null}},"GOG","123")!=null)
            throw new InvalidDataException("An empty snapshot cannot imply zero progress");
        var read=Convert181(serialized,gid,"Epic","demo",3,1);
        if(Convert181(serialized,gid,"Epic","demo",3,2)!=null||
           Convert181(serialized,gid,"Epic","demo",4,-1)!=null||
           Convert181(serialized,Guid.NewGuid(),"Epic","demo",3,1)!=null)
            throw new InvalidDataException("Conflicting achievement history");
        if(read==null||read.Length!=3||read[0].art!=remote||read[0].ticks!=0||!read[0].unlocked||read[1].title!="Logro secreto"||
           read[1].detail!=""||read[1].art!=""||read[2].art!=""||Parse(serialized,Guid.NewGuid(),"Epic","demo")!=null)throw new InvalidDataException("Achievement privacy");
        var xbox=new Game("xbox_demo","Ejemplo","Xbox","","",null);
        string badge="https://image-ssl.xboxlive.com/global/t.16af/ach/0/3";
        if(Icon("Xbox","",badge)!=badge||Icon("Xbox","",remote)!=""||Icon("Epic","",badge)!=""||Icon("Xbox","",badge+"?token=value")!="")throw new InvalidDataException("Invalid badge source");
        var progress=Combine(xbox,new Result(),null,"— / 32");
        if(progress.total!=32||progress.unlocked!=-1)throw new InvalidDataException("Unknown progress");
        if(Combine(xbox,new Result{unlocked=1,total=3},read,"").items.Length!=3)throw new InvalidDataException("Incomplete local awards");
        if(Combine(xbox,new Result{unlocked=2,total=3},read,"").items.Length!=0)throw new InvalidDataException("Contradictory live data");
        if(Combine(xbox,new Result(),read,"2 / 3").items.Length!=0)throw new InvalidDataException("Conflicting unlock state");
        var demo=Combine(xbox,new Result(),read,"1 / 3");
        if(demo.total!=3||demo.items.Length!=3||demo.unlocked!=1||!demo.items[1].hidden)throw new InvalidDataException("Import totals");
        var detailed=new Result{unlocked=4,total=18};
        var summary=new Result{unlocked=5,total=18};
        DateTime early=new DateTime(2020,1,1),late=early.AddHours(1);
        if(NativeCommunity160.SteamCurrent(detailed,early,summary,late)!=summary||
           NativeCommunity160.SteamCurrent(detailed,late,summary,early)!=detailed||
           NativeCommunity160.SteamCurrent(summary,early,detailed,late)!=summary||
           NativeCommunity160.SteamCurrent(detailed,early,new Result{unlocked=5,total=19},late)!=detailed)
            throw new InvalidDataException("Steam cache reconciliation");
        ClassicActivity.Check();
    }
}
internal static partial class NativeCommunity160 {
    internal static string PreviewIcon(string url){return CachedIcon(url);}
    internal static bool PrepareSnapshots(){return Prepare(SocialData);}
    internal static byte[] LocalData(string path,int max){return Bounded(path,max);}
    internal static string Picture(Item row){
        if(row==null||row.hidden)return "";
        if(!String.IsNullOrEmpty(row.image))return row.image;
        if(row.id!="Epic"&&row.id!="Xbox"&&row.id!="GOG")return Artwork(row);
        string url=ClassicCommunity.Icon(row.id,"",row.icon);
        if(url==""||!downloads.Wait(1200))return "";
        try{
            var cached=CachedIcon(url);if(cached!="")return cached;
            string dir=Path.Combine(SocialData,"Awards");
            if(!Prepare(dir)||Directory.EnumerateFiles(dir).Take(4096).Count()>=4096)return "";
            byte[] bytes=PublicGet(new Uri(url),true,524288);
            if(bytes==null||bytes.Length<16)return "";
            string ext=bytes[0]==137&&bytes[1]==80?".png":bytes[0]==255&&bytes[1]==216?".jpg":"";
            if(ext=="")return "";
            string target=Path.Combine(dir,NativeLibrary159.NativeHash(url)+ext);
            string temp=Path.Combine(dir,Guid.NewGuid().ToString("N")+ext);
            try{
                using(var f=new FileStream(temp,FileMode.CreateNew,FileAccess.Write))f.Write(bytes,0,bytes.Length);
                if(NativeLibrary159.NativeArt(temp)==""||File.Exists(target))return CachedIcon(url);
                File.Move(temp,target);return CachedIcon(url);
            }finally{if(File.Exists(temp))File.Delete(temp);}
        }catch{return "";}
        finally{downloads.Release();}
    }
}
