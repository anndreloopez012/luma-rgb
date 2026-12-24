using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using Game=NativeLibrary159.Entry;
using Library=NativeLibrary159;

// Existing Epic and GOG vaults are keyed by store identifier, not by the GUID
// generated for the new launcher. Only the installed Luma module may sync.
// The scripts own conflict detection, mutex, volume marker, writer lock,
// verified backups, staging, hash verification and immutable version history.
internal static class ClassicSaves {
    // Same installation as Workspace116. A standalone preview must never
    // look up another installation's scripts or saved-game configuration.
    static readonly string Root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Modules");
    static string Config{get{return Path.Combine(Root,"saves.json");}}
    // SHA-256 over the checked-in UTF-8 text (without BOM, LF). Update together
    // with installer/Saves110.ps1 or installer/SaveVolume110.ps1 and re-test.
    const string Driver="8246ac5aceff841f9a2bdac27c790bfcc5005a7810b5fe59f46b9551a1baaa6e";
    const string Volume="ef8485dd4b2c8542911208b51a56643a6d3502ebf29f74dcba4dbffd6411ccdd";
    const string Refused="Se protegió tu partida local. Revisa la unidad, el vínculo y las versiones en Luma → Almacenamiento → Partidas.";
    const string Unfinished="Hay una sesión de partidas sin resolver. Conserva la copia local y revisa Partidas antes de continuar.";
    static readonly object Gate=new object();
    internal sealed class Link{
        public string id{get;set;}
        public string key{get;set;}
        public string dir{get;set;}
        public string session{get;set;}
        public string last{get;set;}
    }
    sealed class Settings{
        public string root{get;set;}
        public string volume{get;set;}
        public Link[] games{get;set;}
    }
    static bool Supported(Game g){return g!=null&&(g.source=="Epic"||g.source=="GOG");}
    static string Key(Game game){
        if(!Supported(game)||String.IsNullOrWhiteSpace(game.id)||String.IsNullOrWhiteSpace(game.token)||NativeStores160.KeyOf(game.source,game.token)!=game.id)throw new InvalidDataException();
        return Library.NativeHash((game.source+"|"+game.token).Trim().ToLowerInvariant()).ToUpperInvariant();
    }
    static bool Hash(string s){return s!=null&&Regex.IsMatch(s,@"\A[a-fA-F0-9]{32}\z");}
    static string Normal(string path){
        if(String.IsNullOrWhiteSpace(path)||!Regex.IsMatch(path,@"\A[A-Za-z]:\\")||path.Length>238||
           path.IndexOf(':',2)>=0||path.Substring(3).Split('\\').Any(x=>x==""||x.EndsWith(" ")||x.EndsWith(".")||x.IndexOfAny(Path.GetInvalidFileNameChars())!=-1)||
           !String.Equals(Path.GetFullPath(path),path,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
        return path;
    }
    static bool Overlap(string a,string b){
        return (a+"\\").StartsWith(b+"\\",StringComparison.OrdinalIgnoreCase)||(b+"\\").StartsWith(a+"\\",StringComparison.OrdinalIgnoreCase);
    }
    static Settings Read(){
        try{File.GetAttributes(Config);}catch(FileNotFoundException){return null;}catch(DirectoryNotFoundException){return null;}
        if(!Library.LocalFile(Config,2<<20))throw new InvalidDataException();
        var cfg=new JavaScriptSerializer{RecursionLimit=8,MaxJsonLength=2<<20}.Deserialize<Settings>(File.ReadAllText(Config));
        if(cfg==null||cfg.games==null||cfg.games.Length>5000)throw new InvalidDataException();
        return cfg;
    }
    static Link Locate(Settings cfg,string key,string expected){
        if(cfg==null)return null;
        var ids=new HashSet<Guid>();var keys=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Link found=null;
        foreach(var row in cfg.games){
            Guid guid;
            if(row==null||!Guid.TryParseExact(row.id,"D",out guid)||guid==Guid.Empty||!Hash(row.key)||!keys.Add(row.key)||!ids.Add(guid))throw new InvalidDataException();
            bool match=String.Equals(row.key,key,StringComparison.OrdinalIgnoreCase);
            if(expected!=""&&match!=String.Equals(expected,row.id,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
            if(match)found=row;
        }
        if(found==null)return null;
        if(!Hash(cfg.volume)||!String.IsNullOrEmpty(found.last)&&!Hash(found.last))throw new InvalidDataException();
        Normal(cfg.root);Normal(found.dir);
        if(Path.GetDirectoryName(found.dir).Length<=3||Overlap(found.dir,cfg.root))throw new InvalidDataException();
        foreach(var row in cfg.games)if(row!=found&&Overlap(Normal(row.dir),found.dir))throw new InvalidDataException();
        return found;
    }
    // Only these display fields cross the in-memory PowerShell boundary. The
    // store token, launch delegate, executable, art and save paths stay private.
    public sealed class PanelGame {
        public string id{get;set;}
        public string nativeId{get;set;}
        public string key{get;set;}
        public string name{get;set;}
        public string source{get;set;}
    }
    static Guid Identity(string id){
        Guid value;
        if(!Guid.TryParseExact(id,"D",out value)||value==Guid.Empty)throw new InvalidDataException();
        return value;
    }
    static PanelGame[] Project(Settings cfg,IEnumerable<Game> games){
        var ids=new Dictionary<Guid,string>();
        var links=new Dictionary<string,Guid>(StringComparer.OrdinalIgnoreCase);
        if(cfg!=null)foreach(var link in cfg.games){
            if(link==null||!Hash(link.key))throw new InvalidDataException();
            Guid id=Identity(link.id);
            if(ids.ContainsKey(id)||links.ContainsKey(link.key))throw new InvalidDataException();
            ids.Add(id,link.key);links.Add(link.key,id);
        }
        var used=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var nativeIds=new HashSet<Guid>();
        var result=new List<PanelGame>();
        foreach(var game in games){
            if(!Supported(game)||game.start==null)continue;
            string key=Key(game),bound;
            Guid native=Identity(game.guid),linked;
            if(!used.Add(key)||!nativeIds.Add(native)||result.Count>=20000||
               ids.TryGetValue(native,out bound)&&!String.Equals(key,bound,StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Ambiguous save identity");
            if(!links.TryGetValue(key,out linked))linked=native;
            result.Add(new PanelGame{id=linked.ToString("D"),nativeId=native.ToString("D"),key=key,name=game.name,source=game.source});
        }
        return result.ToArray();
    }
    internal static PanelGame[] PanelRows(Game[] games){
        return Project(Read(),games??new Game[0]);
    }
    internal static string ConfigureId(Game g){
        if(!Supported(g)||g.start==null)return "";
        try{
            return PanelRows(new[]{g}).Single().id;
        }catch{return "";}
    }
    static void ValidateDrive(IList<string> volumes,Link link){
        if(volumes.Count!=1||Overlap(volumes[0],link.dir))throw new InvalidDataException();
    }
    static void CheckFolder(Settings cfg,Link link){
        if(!Library.LocalFolder(Path.GetDirectoryName(link.dir)))throw new InvalidDataException();
        if(File.Exists(link.dir)||Directory.Exists(link.dir)&&!Library.LocalFolder(link.dir))throw new InvalidDataException();
        foreach(string reserved in new[]{Root,Environment.GetFolderPath(Environment.SpecialFolder.Windows),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)})
            if(!String.IsNullOrEmpty(reserved)&&Overlap(link.dir,reserved))throw new InvalidDataException();
        var volumes=new List<string>();
        foreach(var drive in DriveInfo.GetDrives()){
            if(drive.DriveType!=DriveType.Fixed&&drive.DriveType!=DriveType.Removable||!drive.IsReady)continue;
            string path=Path.Combine(drive.RootDirectory.FullName,cfg.root.Substring(3));
            string tag=Path.Combine(path,".luma-volume");
            if(Library.LocalFile(tag,64)&&String.Equals(File.ReadAllText(tag).Trim(),cfg.volume,StringComparison.OrdinalIgnoreCase))volumes.Add(path);
        }
        ValidateDrive(volumes,link);
    }
    static FileStream Pin(string file,string hash){
        if(!Library.LocalFile(file,256<<10))throw new IOException();
        var held=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.Read);
        try{
            if(held.Length<=0||held.Length>(256<<10))throw new InvalidDataException();
            byte[] data;
            using(var reader=new BinaryReader(held,Encoding.UTF8,true))data=reader.ReadBytes((int)held.Length);
            string script=new UTF8Encoding(false,true).GetString(data).TrimStart('\ufeff').Replace("\r\n","\n");
            using(var sha=SHA256.Create()){
                if(BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(script))).Replace("-","").ToLowerInvariant()!=hash)throw new InvalidDataException();
            }
            return held;
        }catch{held.Dispose();throw;}
    }
    static string Run(string guid,bool after){
        Guid parsed;
        if(!Guid.TryParseExact(guid,"D",out parsed)||parsed==Guid.Empty)throw new InvalidDataException();
        string file=Path.Combine(Root,"Saves110.ps1");
        string shell=Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe");
        using(Pin(file,Driver))
        using(Pin(Path.Combine(Root,"SaveVolume110.ps1"),Volume)){
            string args="-NoLogo -NoProfile -NonInteractive -WindowStyle Hidden -ExecutionPolicy RemoteSigned -File \""+
                file+"\" -Action "+(after?"After":"Before")+" -Id "+parsed.ToString("D");
            var options=new ProcessStartInfo(shell,args){
                WorkingDirectory=Root,UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden
            };
            options.EnvironmentVariables["PSModulePath"]=Path.Combine(Path.GetDirectoryName(shell),"Modules");
            using(var worker=Process.Start(options)){
                // Do not terminate a slow writer while a new version is being verified.
                worker.WaitForExit();
                return worker.ExitCode==0?"":Refused;
            }
        }
    }
    static bool Same(Settings saved,Link link,Settings current,Link row){
        return row!=null&&saved.root==current.root&&saved.volume==current.volume&&link.dir==row.dir&&link.id==row.id&&link.key==row.key;
    }
    internal sealed class Session {
        readonly string id,key,folder,volume,root,session;
        int completed;
        internal Session(Link link,string volume,string root){
            id=link.id;key=link.key;folder=link.dir;session=link.session;
            this.root=root;this.volume=volume;
        }
        internal bool Matches(Link row,string origin,string device){
            return row!=null&&origin==root&&device==volume&&row.id==id&&row.key==key&&row.dir==folder&&
                   row.session==session&&row.session=="started-"+row.last;
        }
        internal string Finish(){
            if(Interlocked.Exchange(ref completed,1)!=0)return Unfinished;
            lock(Gate)try{
                var cfg=Read();var row=Locate(cfg,key,id);
                if(cfg==null||!Matches(row,cfg.root,cfg.volume))return Unfinished;
                CheckFolder(cfg,row);
                string error=Run(id,true);
                if(error!="")return error;
                var next=Read();var done=Locate(next,key,id);
                return Same(cfg,row,next,done)&&String.IsNullOrEmpty(done.session)?"":Unfinished;
            }catch{return Unfinished;}
        }
    }
    internal static string Prepare(Game game,out Session ticket){
        ticket=null;
        if(!Supported(game))return "";
        lock(Gate)try{
            var cfg=Read();if(cfg==null||cfg.games.Length==0)return "";
            var entry=Project(cfg,new[]{game}).Single();
            string key=entry.key;
            var row=Locate(cfg,key,entry.id);if(row==null)return "";
            if(!String.IsNullOrEmpty(row.session))return Unfinished;
            CheckFolder(cfg,row);
            string error=Run(row.id,false);if(error!="")return error;
            var next=Read();var started=Locate(next,key,row.id);
            if(!Same(cfg,row,next,started)||started.session!="started-"+started.last)return Unfinished;
            ticket=new Session(started,next.volume,next.root);return "";
        }catch{return Refused;}
    }
    // Pure fixtures, no store, user directories, module invocations or sync.
    internal static void Check(){
        var g=new Game("gog_12345","Juego","GOG","","",null){token="12345"};
        string id=Guid.NewGuid().ToString("D");
        var row=new Link{id=id,key=Key(g),dir=@"C:\Games\Luma\Test",last="",session=""};
        var cfg=new Settings{volume=Guid.NewGuid().ToString("N"),root=@"Z:\Partidas",games=new[]{row}};
        if(row.key!=Library.NativeHash("gog|12345").ToUpperInvariant()||Locate(cfg,row.key,id)!=row||Locate(null,row.key,id)!=null)throw new InvalidDataException("Save key");
        string other=Guid.NewGuid().ToString("D");
        Action<Action> reject=act=>{try{act();}catch(InvalidDataException){return;}throw new InvalidDataException("Unsafe save mapping");};
        var installed=new Game(g.id,"Juego GOG",g.source,"","",()=>{throw new InvalidOperationException();}){token=g.token};
        var otherStore=new Game("epic_"+Library.NativeHash("switch-id"),"Juego GOG","Epic","","",()=>{throw new InvalidOperationException();}){token="switch-id"};
        var skipped=new Game("steam_12345","Juego GOG","Steam","","",()=>{throw new InvalidOperationException();}){token=g.token};
        var list=Project(cfg,new[]{installed,otherStore,g,skipped});
        if(list.Length!=2||list[0].id!=id||list[0].nativeId!=installed.guid||list[0].key!=row.key||
           list[1].id!=otherStore.guid||list[1].key==row.key||Project(null,new[]{installed}).Single().id!=installed.guid||
           Project(cfg,new Game[0]).Length!=0)throw new InvalidDataException("Native save mapping");
        reject(()=>Project(cfg,new[]{installed,installed}));
        otherStore.guid=id;reject(()=>Project(cfg,new[]{otherStore}));
        var json=new JavaScriptSerializer();
        var fields=json.Deserialize<Dictionary<string,object>>(json.Serialize(list[0])).Keys;
        if(fields.Count!=5||fields.Except(new[]{"name","source","id","nativeId","key"}).Any())throw new InvalidDataException("Unexpected panel field");
        var round=json.Deserialize<Settings>(json.Serialize(cfg));
        if(Locate(round,row.key,id).dir!=row.dir)throw new InvalidDataException("Save config");
        ValidateDrive(new[]{cfg.root},row);
        reject(()=>ValidateDrive(new string[0],row));
        reject(()=>ValidateDrive(new[]{cfg.root,@"Y:\Partidas"},row));
        reject(()=>ValidateDrive(new[]{@"C:\Games"},row));
        row.session="started-";
        var ticket=new Session(row,cfg.volume,cfg.root);
        if(!ticket.Matches(row,cfg.root,cfg.volume)||ticket.Matches(row,cfg.root,new string('1',32)))throw new InvalidDataException("Save volume");
        row.session="";if(ticket.Matches(row,cfg.root,cfg.volume))throw new InvalidDataException("Save replay");
        row.last=new string('a',32);row.session="started-"+row.last;
        if(ticket.Matches(row,cfg.root,cfg.volume))throw new InvalidDataException("Save conflict");
        reject(()=>Locate(cfg,row.key,other));
        reject(()=>Locate(cfg,new string('0',32),id));
        reject(()=>Normal(@"C:\Games\..\Windows"));
        reject(()=>Normal(@"Z:\Games\save:stream"));
        cfg.games=new[]{row,row};reject(()=>Locate(cfg,row.key,id));
        cfg.games=new[]{row};cfg.root=row.dir;reject(()=>Locate(cfg,row.key,id));
        var epic=new Game("epic_"+Library.NativeHash("Epic-App"),"Juego","Epic","","",null){token="Epic-App"};
        if(Key(epic)!=Library.NativeHash("epic|epic-app").ToUpperInvariant())throw new InvalidDataException("Epic key");
    }
}
