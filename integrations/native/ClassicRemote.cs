using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Game=NativeLibrary159.Entry;
using Library=NativeLibrary159;

// Native adapter for installer/Stream110.ps1. Library reads are offline. Only
// an explicit refresh/launch contacts the already-paired private desktop.
// Catalog data provides a title, never a command, program or network address.
internal static partial class ClassicRemote {
    internal const string Platform="Juegos en streaming";
    static readonly object Gate=new object();
    static readonly string Root=Library.Emu.Root;
    static readonly string Preview=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Preview");
    static readonly string ArtRoot=Path.Combine(Root,"StreamCovers");
    static readonly Regex Label=new Regex(@"\ALuma - ([~ a-zA-Z0-9_:+!&.,()'#-]{1,178}) \[([0-9a-f]{16})\]\z",RegexOptions.CultureInvariant);
    static readonly Regex Address=new Regex(@"\A((?:10|192\.168|172\.(?:1[6-9]|2[0-9]|3[01]))\.[0-9.]+)(?::([1-9][0-9]{3,4}))?\z",RegexOptions.CultureInvariant);
    static readonly string[] Resolutions={"1280x720","1280x800","1920x1080","1920x1200","2560x1440","2560x1600","3840x2160"};
    static readonly int[] Rates={30,40,60,90,120,144};
    const int MaxCatalog=4*1024*1024;
    internal sealed class Profile {
        public string address{get;set;}
        public string resolution{get;set;}
        public int fps{get;set;}
        public int mbps{get;set;}
        public string codec{get;set;}
        public string audio{get;set;}
        public bool? multi{get;set;}
        public bool? localAudio{get;set;}
        public bool? hdr{get;set;}
        public bool? overlay{get;set;}
        public bool adaptive{get;set;}
    }
    sealed class Preference { public string executable{get;set;} }
    sealed class Catalog {
        public int version{get;set;}
        public string address{get;set;}
        public Row[] games{get;set;}
    }
    sealed class Row {
        public string app{get;set;}
        public string name{get;set;}
        public string id{get;set;}
        public string platform{get;set;}
        public string cover{get;set;}
    }
    sealed class Client {
        internal string path;
        internal int major;
        internal Profile profile;
    }
    sealed class Session {
        internal Game game;
        internal Process process;
        internal string image;
        internal int pid;
        internal long birth;
        internal bool observed;
    }
    static Session current;
    static bool refresh;
    static string failed,reason;
    static JavaScriptSerializer Json(){return new JavaScriptSerializer{MaxJsonLength=MaxCatalog,RecursionLimit=8};}
    static T Load<T>(string file,int max) where T:class{
        if(!Library.LocalFile(file,max))throw new InvalidDataException();
        var value=Json().Deserialize<T>(File.ReadAllText(file,new UTF8Encoding(false,true)));
        if(value==null)throw new InvalidDataException();
        return value;
    }
    static bool Handheld(Edition110 e){return e!=null&&e.handheld&&e.Has("stream");}
    internal static bool Streamed(Game game){return game!=null&&game.source=="Moonlight";}
    static bool Private(string address){
        if(String.IsNullOrEmpty(address)||address.Length>21)return false;
        var match=Address.Match(address);
        IPAddress ip;int port;
        return match.Success&&IPAddress.TryParse(match.Groups[1].Value,out ip)&&ip.AddressFamily==AddressFamily.InterNetwork&&
            ip.ToString()==match.Groups[1].Value&&(!match.Groups[2].Success||Int32.TryParse(match.Groups[2].Value,out port)&&port>=1024&&port<=65510);
    }
    static bool Valid(Profile p){
        return p!=null&&Private(p.address)&&Resolutions.Contains(p.resolution)&&Rates.Contains(p.fps)&&p.mbps>=2&&p.mbps<=150&&
            new[]{"auto","H.264","HEVC","AV1"}.Contains(p.codec)&&new[]{"stereo","5.1-surround","7.1-surround"}.Contains(p.audio)&&
            p.overlay.HasValue&&p.multi.HasValue&&p.hdr.HasValue&&p.localAudio.HasValue;
    }
    static Profile Settings(){
        if(!Handheld(Edition110.Read()))return null;
        var p=Load<Profile>(Path.Combine(Root,"stream-client.json"),4096);
        return Valid(p)?p:null;
    }
    static Row ParseLabel(string app){
        if(app==null||app.Length>210)throw new InvalidDataException();
        var match=Label.Match(app);
        if(!match.Success)throw new InvalidDataException();
        string name=Regex.Replace(match.Groups[1].Value,"~([0-9A-F]{4})",m=>((char)Convert.ToInt32(m.Groups[1].Value,16)).ToString());
        if(String.IsNullOrWhiteSpace(name)||Regex.IsMatch(name,@"[\p{Cc}\p{Cf}\p{Zl}\p{Zp}]"))throw new InvalidDataException();
        new UTF8Encoding(false,true).GetByteCount(name);
        return new Row{id="s"+match.Groups[2].Value,app=app,name=name,platform="Streaming",cover=""};
    }
    static string CoverCache(string address,Row r){
        // Tokens identify a host's own titles. A second paired desktop may
        // advertise the same token with entirely different artwork.
        return Path.Combine(Preview,"moon-cover-"+Library.NativeHash(address+"|"+r.id)+".image");
    }
    static string Art(Row r,string address){
        if(String.IsNullOrEmpty(r.cover))return "";
        // Cover paths are limited to local trusted caches. No network artwork.
        var expected=Path.Combine(ArtRoot,r.id+".png");
        if(String.Equals(expected,r.cover,StringComparison.OrdinalIgnoreCase)&&Library.LocalFile(expected,8<<20))return expected;
        string isolated=CoverCache(address,r);
        if(String.Equals(isolated,r.cover,StringComparison.OrdinalIgnoreCase)&&Library.LocalFile(isolated,8<<20))return isolated;
        return "";
    }
    static string Stable(string token){
        using(var sha=System.Security.Cryptography.SHA256.Create()){
            var bytes=sha.ComputeHash(Encoding.UTF8.GetBytes("LumaCollections.60.Luma110.stream."+token));
            return new Guid(bytes.Take(16).ToArray()).ToString("D");
        }
    }
    static Game[] Cards(Catalog catalog,Profile prefs){
        if(!Valid(prefs)||catalog==null||catalog.version!=1||catalog.address!=prefs.address||
            catalog.games==null||catalog.games.Length>500)throw new InvalidDataException();
        var set=new HashSet<string>();
        var result=new List<Game>();
        foreach(var row in catalog.games){
            if(row==null||row.platform!="Streaming"&&row.platform!=Platform)throw new InvalidDataException();
            var checkedRow=ParseLabel(row.app);
            if(checkedRow.id!=row.id||checkedRow.name!=row.name||!set.Add(row.id))throw new InvalidDataException();
            string key="stream_"+Library.NativeHash(catalog.address+"|"+row.id);
            Game item=null;
            item=new Game(key,checkedRow.name,"Moonlight",Art(row,catalog.address),"",()=>Launch(item)){token=row.id,guid=Stable(row.id)};
            result.Add(item);
        }
        return result.ToArray();
    }
    static string Cache(Profile p){return Path.Combine(Preview,"moon-"+Library.NativeHash(p.address)+".json");}
    static Catalog Last(Profile p){
        string original=Path.Combine(Root,"stream.json");
        string preview=Cache(p);
        string[] files={preview,original};
        if(Library.LocalFile(original,MaxCatalog)&&Library.LocalFile(preview,MaxCatalog)&&File.GetLastWriteTimeUtc(original)>File.GetLastWriteTimeUtc(preview))
            Array.Reverse(files);
        foreach(var path in files){
            try{
                var catalog=Load<Catalog>(path,MaxCatalog);
                Cards(catalog,p);
                return catalog;
            }catch(InvalidDataException){}catch(IOException){}catch(UnauthorizedAccessException){}
             catch(ArgumentException){}catch(InvalidOperationException){}
        }
        return null;
    }
    internal static Game[] Read(){
        try{
            Profile p=Settings();
            if(p!=null)return Cards(Last(p),p);
        }catch{} // An unpaired or malformed handheld profile cannot suppress PC titles.
        return new Game[0];
    }
    static Client Inspect(string path,Profile prefs){
        if(String.IsNullOrEmpty(path)||!String.Equals(Path.GetFileName(path),"Moonlight.exe",StringComparison.OrdinalIgnoreCase)||
            !Library.LocalFile(path,512L<<20))return null;
        var info=FileVersionInfo.GetVersionInfo(path);
        if(info.FileMajorPart<5||(info.ProductName+" "+info.FileDescription+" "+info.OriginalFilename).IndexOf("Moonlight",StringComparison.OrdinalIgnoreCase)<0)return null;
        return new Client{path=path,major=info.FileMajorPart,profile=prefs};
    }
    static Client Resolve(Profile p){
        if(!Valid(p))return null;
        var pref=Path.Combine(Root,"moonlight-path.json");
        if(File.Exists(pref)){
            string selected=Load<Preference>(pref,4096).executable;
            if(!String.IsNullOrEmpty(selected))return Inspect(selected,p);
        }
        Client app=Inspect(Path.Combine(Root,@"Moonlight-6.2.0\Moonlight.exe"),p);
        if(app!=null)return app;
        foreach(var dir in new[]{Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs")}){
            foreach(var child in new[]{"Moonlight Game Streaming","Moonlight"}){
                app=Inspect(Path.Combine(dir,child,"Moonlight.exe"),p);
                if(app!=null)return app;
            }
        }
        return null;
    }
    static string Flag(bool? enabled,string feature){return (enabled==true?" --":" --no-")+feature;}
    static string Arguments(Profile p,Row row,string token,int major,bool battery,int charge,long link,bool? independent=null){
        if(!Valid(p)||row==null||major<5||row.id!=token||ParseLabel(row.app).id!=token)throw new InvalidDataException();
        bool limited=p.adaptive&&(battery&&charge>=0&&charge<=25||link>0&&link<100);
        bool saver=limited||p.adaptive&&battery;
        var resolution=limited?Resolutions[0]:saver&&!Resolutions.Take(2).Contains(p.resolution)?Resolutions[1]:p.resolution;
        var bitrate=Math.Min(p.mbps,limited?8:saver?15:150);
        return String.Format(CultureInfo.InvariantCulture,"stream {0} \"{1}\" --resolution {2} --fps {3} --bitrate {4} --display-mode fullscreen --video-codec {5} --audio-config {6} --frame-pacing --keep-awake",
            p.address,row.app,resolution,saver?Math.Min(p.fps,60):p.fps,bitrate*1000,major==5&&p.codec=="AV1"?"auto":p.codec,p.audio)+
            Flag(independent??p.multi,"multi-controller")+Flag(p.localAudio,"audio-on-host")+(major==5?"":Flag(p.hdr,"hdr")+Flag(p.overlay,"performance-overlay"));
    }
    static long Link(Profile p){
        // Choose the interface that routes to this particular paired machine.
        // Connect only sets the default peer. No packet is sent.
        if(!p.adaptive)return 0;
        try{
            using(var udp=new UdpClient(AddressFamily.InterNetwork)){
                udp.Connect(IPAddress.Parse(p.address.Split(':')[0]),47989);
                var local=((IPEndPoint)udp.Client.LocalEndPoint).Address;
                foreach(var nic in NetworkInterface.GetAllNetworkInterfaces())
                    if(nic.OperationalStatus==OperationalStatus.Up&&nic.GetIPProperties().UnicastAddresses.Any(a=>a.Address.Equals(local)))return nic.Speed/1000000;
            }
        }catch{}
        return 0;
    }
    static ProcessStartInfo Start(Client app,string arguments){
        return new ProcessStartInfo(app.path,arguments){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(app.path)};
    }
    internal static string Launch(Game game){
        if(!Streamed(game)){
            return Emulator(game)?StartEmulator(game):Library.Launch(game);
        }
        lock(Gate){
            if(current!=null)return "Ya hay una transmisión en curso.";
            if(refresh)return "Espera a que termine la sincronización.";
            failed=reason="";
            try{
                Profile p=Settings();
                if(p==null)return "Configura el cliente Moonlight en esta portátil.";
                var cat=Last(p);
                if(cat==null)return "Sincroniza los juegos del escritorio.";
                var match=Library.Resolve(Cards(cat,p),game);
                if(match==null||match.name!=game.name||match.token!=game.token)return "Este juego ya no está publicado. Actualiza la lista.";
                var app=Resolve(p);
                if(app==null)return "Selecciona un cliente Moonlight compatible.";
                var row=cat.games.Single(x=>x.id==match.token);
                var state=System.Windows.Forms.SystemInformation.PowerStatus;
                bool battery=state.PowerLineStatus==System.Windows.Forms.PowerLineStatus.Offline;
                int charge=state.BatteryLifePercent>=0&&state.BatteryLifePercent<=1?(int)Math.Round(100*state.BatteryLifePercent):-1;
                var info=Start(app,Arguments(p,row,match.token,app.major,battery,charge,Link(p),IndependentControllers(match)));
                StartSession(match,info);
                return "";
            }catch{return "No se pudo iniciar Moonlight. Comprueba la vinculación y la red local.";}
        }
    }
    // Gate is held by the caller until the process and exit callback are registered.
    static void StartSession(Game game,ProcessStartInfo info){
        var process=new Process{StartInfo=info};
        var session=new Session{game=game,process=process,image=info.FileName};
        try{
            if(!process.Start())throw new InvalidOperationException();
            session.pid=process.Id;session.birth=process.StartTime.ToUniversalTime().Ticks;
            current=session;
            process.Exited+=delegate{End(session);};
            process.EnableRaisingEvents=true;
        }catch{
            current=null;process.Dispose();throw;
        }
    }
    static void End(Session session){
        lock(Gate){
            if(current!=session)return;
            current=null;
            failed=session.observed?"":session.game.id;
            reason=session.observed?"":"La ventana de Moonlight se cerró antes de iniciar la sesión.";
            session.process.Dispose();
        }
    }
    static bool Matches(Session s,string image,int pid,long birth){
        return s!=null&&pid>4&&birth>0&&s.pid==pid&&s.birth==birth&&String.Equals(s.image,image,StringComparison.OrdinalIgnoreCase);
    }
    internal static Game Active(string image,int pid,long birth){
        lock(Gate){
            var active=current;
            if(Matches(active,image,pid,birth)){
                try{
                    // HasExited may invoke End synchronously. A reused PID must
                    // never signal a successful handoff or clear a later failure.
                    if(active.process.HasExited||active!=current)return null;
                    active.observed=true;
                    return active.game;
                }catch{return null;}
            }
        }
        return Library.Active(image,pid,birth);
    }
    internal static string Failure(Game game){
        if(Emulator(game))return Library.Emu.Failure(game);
        lock(Gate)return Streamed(game)&&failed==game.id?reason:"";
    }
}
