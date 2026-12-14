using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Threading;
using Microsoft.Win32;
using Newtonsoft.Json;
using Playnite.SDK;
using Playnite.SDK.Events;
using Playnite.SDK.Models;

public sealed partial class LumaCollections {
    // Indexes are data only. Neither a desktop transmitting to this client nor
    // a file from removable media can provide a command, script or executable.
    internal static class Module110 {
        internal const string Emu="emulators",Stream="stream",Saves="saves",Remote="Juegos en streaming";
        internal static readonly string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LumaPC","Modules");
        internal static readonly string[] Systems={"Nintendo 64","Nintendo DS","Nintendo 3DS","Nintendo GameCube",
            "Nintendo Switch","Super Nintendo","Game Boy","Game Boy Advance","PlayStation","PlayStation 2",
            "PlayStation 3","PlayStation 4","Arcade","Sega"};
        internal sealed class Row {
            public string id {get;set;}
            public string name {get;set;}
            public string platform {get;set;}
            public string cover {get;set;}
        }
        internal sealed class Catalog {
            public List<Row> games {get;set;}
        }
        internal sealed class Options {
            internal readonly bool handheld,stream,emulators,playnite,saves;
            internal Options(string role,string list){
                handheld=String.Equals(role,"handheld",StringComparison.OrdinalIgnoreCase);
                var modules=(list??"").Split(',').Select(x=>x.Trim()).ToList();
                playnite=modules.Contains("playnite",StringComparer.OrdinalIgnoreCase);
                saves=list==null||modules.Contains(Saves,StringComparer.OrdinalIgnoreCase);
                stream=modules.Contains(Stream,StringComparer.OrdinalIgnoreCase);
                emulators=modules.Contains(Emu,StringComparer.OrdinalIgnoreCase);
            }
            internal bool Imports(string kind){return kind==Stream?handheld&&stream:kind==Emu&&emulators;}
        }
        internal static Options Read(){
            try{using(var key=Registry.CurrentUser.OpenSubKey(@"Software\LumaPC")){
                if(key!=null)return new Options(key.GetValue("Edition") as string,key.GetValue("Modules") as string);
            }}catch{}
            return new Options(null,null);
        }
        internal static string PowerShell(){
            var win=Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            var system=Environment.Is64BitOperatingSystem&&!Environment.Is64BitProcess?"Sysnative":"System32";
            return Path.Combine(win,system,@"WindowsPowerShell\v1.0\powershell.exe");
        }
        internal static string Script(string kind){
            return Path.Combine(Root,kind==Emu?"Emulators110.ps1":kind==Stream?"Stream110.ps1":kind==Saves?"Saves110.ps1":ThrowKind());
        }
        static string ThrowKind(){throw new ArgumentException("Módulo desconocido");}
        internal static bool Id(string s){return s!=null&&Regex.IsMatch(s,@"\A[A-Za-z0-9_][A-Za-z0-9_-]{0,79}\z");}
        internal static bool Supported(string kind,string action,string id){
            Guid value;
            if(action=="Configure"&&String.IsNullOrEmpty(id))return kind==Stream||kind==Emu||kind==Saves;
            if(kind==Saves)return (action=="Before"||action=="After"||action=="Configure")&&Guid.TryParseExact(id,"D",out value)&&value!=Guid.Empty;
            return (kind==Emu||kind==Stream)&&((action=="Launch"&&Id(id))||(action=="Refresh"&&String.IsNullOrEmpty(id)));
        }
        internal static string Args(string kind,bool handheld,string action,string id){
            if(!Supported(kind,action,id)||kind==Stream&&!handheld&&action=="Launch")throw new ArgumentException();
            return "-NoLogo -NoProfile -NonInteractive -WindowStyle Hidden -ExecutionPolicy RemoteSigned -File \""+Script(kind)+
                "\" -Action "+action+(kind==Stream?" -Edition "+(handheld?"handheld":"desktop"):"")+
                (String.IsNullOrEmpty(id)?"":" -Id "+id);
        }
        internal static bool Invoke(string kind,bool handheld,string action,string id=null){
            try{
                if(!Stream70.ApplicationFile(Script(kind)))return false;
                var info=new ProcessStartInfo(PowerShell(),Args(kind,handheld,action,id)){CreateNoWindow=true,
                    WindowStyle=ProcessWindowStyle.Hidden,WorkingDirectory=Root,UseShellExecute=false};
                using(var process=Process.Start(info)){
                    if(process==null)return false;
                    if(action=="Configure")return true;
                    // Never terminate a copy in progress on a slow drive.
                    return process.WaitForExit(action=="Refresh"?90000:300000)&&process.ExitCode==0;
                }
            }catch{return false;}
        }
        internal static string Identity(string kind,string token){return "Luma110."+kind+"."+token;}
        internal static Guid ManagedKey(string kind,string token){return Key(Identity(kind,token));}
        internal static Guid PlatformKey(string system){return Key("platform110."+system);}
        internal static string Token(Game g,string kind){
            if(g==null||g.PluginId!=Guid.Empty||String.IsNullOrEmpty(g.GameId))return null;
            var prefix=Identity(kind,"");if(!g.GameId.StartsWith(prefix,StringComparison.Ordinal))return null;
            var token=g.GameId.Substring(prefix.Length);
            return Id(token)&&g.Id==ManagedKey(kind,token)?token:null;
        }
        internal static bool Match(Game g,string kind){
            string token=Token(g,kind);
            if(token==null||g.GameActions==null)return false;
            string expected=Args(kind,true,"Launch",token);
            return g.GameActions.Any(a=>a!=null&&a.IsPlayAction&&a.Type==GameActionType.File&&
                String.Equals(a.Path,PowerShell(),StringComparison.OrdinalIgnoreCase)&&a.Arguments==expected);
        }
        internal static string PlatformName(string kind,Row r){return kind==Stream?Remote:r.platform;}
        internal static Game Make(string kind,Row r,Guid platform,Guid source){
            if(!Id(r.id)||kind!=Emu&&kind!=Stream)throw new ArgumentException();
            var action=new GameAction{Type=GameActionType.File,Path=PowerShell(),WorkingDir=Root,
                Arguments=Args(kind,true,"Launch",r.id),Name=kind==Stream?"Jugar con Moonlight":"Jugar con Luma",
                TrackingMode=TrackingMode.OriginalProcess,IsPlayAction=true};
            return new Game(r.name){Id=ManagedKey(kind,r.id),GameId=Identity(kind,r.id),PluginId=Guid.Empty,
                PlatformIds=new List<Guid>{platform},SourceId=source,IsInstalled=true,OverrideInstallState=true,
                IncludeLibraryPluginAction=false,GameActions=new ObservableCollection<GameAction>{action}};
        }
        internal static string Cover(string file,string root){
            try{
                if(String.IsNullOrWhiteSpace(file)||file.Length>510||file.Length<4||file[1]!=':'||file[2]!='\\'||
                    file.Contains("..")||file.IndexOf(':',2)>=0||!new[]{".jpg",".jpeg",".png",".webp"}.Contains(Path.GetExtension(file),StringComparer.OrdinalIgnoreCase))return "";
                string path=Path.GetFullPath(file);
                if(!new[]{root,files70}.Any(dir=>path.StartsWith(dir+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)))return "";
                if(!Stream70.ApplicationFile(path))return "";
                var size=new FileInfo(path).Length;
                return size>0&&size<=8388608?path:"";
            }catch{return "";}
        }
        internal static List<Row> Parse(string kind,string json,string root){
            if(kind!=Stream&&kind!=Emu||String.IsNullOrWhiteSpace(json)||json.Length>Limit70)throw new InvalidDataException();
            var data=JsonConvert.DeserializeObject<Catalog>(json,new JsonSerializerSettings{MaxDepth=6,TypeNameHandling=TypeNameHandling.None});
            if(data==null||data.games==null||data.games.Count>20000)throw new InvalidDataException();
            var ids=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(var r in data.games){
                if(r==null||!Id(r.id)||!ids.Add(r.id)||String.IsNullOrWhiteSpace(r.name)||
                    (kind==Emu?!Systems.Contains(r.platform):r.platform!="Streaming"&&r.platform!=Remote))
                    throw new InvalidDataException();
                r.name=Text70(r.name,240);
                if(r.name.Length==0)throw new InvalidDataException();
                r.cover=Cover(r.cover,root);
            }
            return data.games;
        }
        internal static List<Row> ReadCatalog(string file,string kind,string root){
            if(!Stream70.ApplicationFile(file)||new FileInfo(file).Length>Limit70)throw new InvalidDataException();
            return Parse(kind,File.ReadAllText(file,new UTF8Encoding(false,true)),root);
        }
        // Only change visibility for our own shortcuts. A hidden game stays
        // hidden if the player hid it before the host unlisted that title.
        const string Paused="Luma · Despublicado";
        internal static bool Visibility(Game game,string kind,bool enabled){
            if(game.IsRunning||game.IsLaunching||!Match(game,kind))return false;
            var own=game.GameActions.First(a=>a!=null&&a.IsPlayAction&&a.Type==GameActionType.File&&
                a.Arguments==Args(kind,true,"Launch",Token(game,kind)));
            if(enabled&&own.Name==Paused){
                game.Hidden=false;game.IsInstalled=true;own.Name=kind==Stream?"Jugar con Moonlight":"Jugar con Luma";return true;
            }
            if(!enabled&&!game.Hidden){
                own.Name=Paused;game.Hidden=true;game.IsInstalled=false;return true;
            }
            return false;
        }
        internal static bool IsSaveStore(Guid provider){
            return provider.ToString("D")==StoreKeys[1]||provider.ToString("D")==StoreKeys[2];
        }
    }

    Module110.Options modules110=new Module110.Options(null,null);
    DispatcherTimer scan110;
    bool busy110,refreshing110;
    readonly Dictionary<string,string> versions110=new Dictionary<string,string>();
    readonly HashSet<string> errors110=new HashSet<string>();

    void Notify110(string key,string message,bool error,Action action=null){
        if(!running||dispatcher==null||dispatcher.HasShutdownStarted)return;
        dispatcher.BeginInvoke(new Action(delegate{
            if(!running)return;
            try{
                var id="Luma110."+key;
                api.Notifications.Remove(id);
                api.Notifications.Add(new NotificationMessage(id,message,error?NotificationType.Error:NotificationType.Info,action));
            }catch{}
        }),DispatcherPriority.Background);
    }
    Func<string,bool> exists110=Stream70.ApplicationFile;
    bool Available110(string kind){
        if(kind==Module110.Emu&&!modules110.emulators&&!modules110.playnite||kind==Module110.Stream&&!modules110.stream||kind==Module110.Saves&&!modules110.saves)return false;
        return exists110!=null&&exists110(Module110.Script(kind));
    }
    void StartModules110(){
        modules110=Module110.Read();
        Poll110();
        if(!modules110.emulators&&!modules110.stream&&!modules110.playnite)return;
        scan110=new DispatcherTimer(DispatcherPriority.Background,dispatcher){Interval=TimeSpan.FromSeconds(6)};
        scan110.Tick+=delegate{Poll110();};scan110.Start();
        if(modules110.Imports(Module110.Stream)&&Available110(Module110.Stream))Refresh110(Module110.Stream,false);
    }
    async void Refresh110(string kind,bool manual){
        if(refreshing110||!running||!Available110(kind))return;
        refreshing110=true;
        try{
            bool ok=await Task.Run(()=>Module110.Invoke(kind,modules110.handheld,"Refresh"));
            if(!running)return;
            if(ok){versions110.Remove(kind);Poll110();}
            else if(manual)Notify110(kind,"Luma · No se pudo actualizar. Revisa el módulo y la conexión. Se mantiene la colección anterior.",true,
                ()=>Module110.Invoke(kind,modules110.handheld,"Configure"));
        }finally{refreshing110=false;}
    }
    async void Poll110(){
        if(busy110||!running||!api.Database.IsOpen)return;
        busy110=true;
        try{
            modules110=Module110.Read();
            foreach(var kind in new[]{Module110.Stream,Module110.Emu}){
                if(!running||!api.Database.IsOpen)return;
                var active=modules110.Imports(kind);
                var file=Path.Combine(Module110.Root,kind+".json");
                try{
                    string prior;
                    versions110.TryGetValue(kind,out prior);
                    string version="disabled";
                    if(active){
                        if(!Available110(kind)||!Stream70.ApplicationFile(file))continue;
                        var info=new FileInfo(file);
                        version=info.LastWriteTimeUtc.Ticks+"-"+info.Length;
                    }
                    if(version==prior)continue;
                    var rows=active?await Task.Run(()=>Module110.ReadCatalog(file,kind,Module110.Root)):new List<Module110.Row>();
                    if(!running||!api.Database.IsOpen)return;
                    if(await Apply110(kind,rows)){
                        versions110[kind]=version;
                        errors110.Remove(kind);
                    }
                }catch(Exception ex){
                    if(errors110.Add(kind)){
                        logger.Warn("Luma · catálogo "+kind+" "+ex.GetType().Name);
                        Notify110("catalog."+kind,"Luma · No se pudo leer el catálogo de "+(kind==Module110.Stream?"streaming":"emulación")+". Revisa el módulo y vuelve a actualizar.",true);
                    }
                }
            }
        }finally{busy110=false;}
    }
    async Task<bool> Apply110(string kind,List<Module110.Row> rows){
        var db=api.Database;
        var wanted=new HashSet<Guid>(rows.Select(r=>Module110.ManagedKey(kind,r.id)));
        var scope=db.Games.Where(g=>Module110.Token(g,kind)!=null).ToArray();
        if(scope.Length==0&&rows.Count==0)return true;
        int changes=0;
        bool retry=false;
        var links=new Dictionary<string,Tuple<Guid,Guid>>();
        foreach(var title in rows.Select(r=>Module110.PlatformName(kind,r)).Distinct()){
            var platform=db.Platforms.FirstOrDefault(p=>String.Equals(p.Name,title,StringComparison.OrdinalIgnoreCase));
            if(platform==null){
                var sid=Module110.PlatformKey(title);
                platform=db.Platforms.Get(sid);
                if(platform==null){platform=new Platform(title){Id=sid};db.Platforms.Add(platform);}
            }
            string label=kind==Module110.Stream?"Moonlight":title;
            var source=db.Sources.FirstOrDefault(s=>String.Equals(s.Name,label,StringComparison.OrdinalIgnoreCase));
            if(source==null){
                var sid=Key("source110."+label);
                source=db.Sources.Get(sid);
                if(source==null){source=new GameSource(label){Id=sid};db.Sources.Add(source);}
            }
            links.Add(title,Tuple.Create(platform.Id,source.Id));
        }
        // Keep each SDK transaction short. Never hold BufferedUpdate over a
        // dispatcher yield, filesystem enumeration, or an external process.
        for(int index=0;index<rows.Count;index+=24){
            if(!running||!db.IsOpen)return false;
            using(db.BufferedUpdate()){
                foreach(var row in rows.Skip(index).Take(24)){
                    var identity=Module110.ManagedKey(kind,row.id);
                    var game=db.Games.Get(identity);
                    bool creating=game==null;
                    bool dirty=false;
                    if(creating){
                        var pair=links[Module110.PlatformName(kind,row)];
                        game=Module110.Make(kind,row,pair.Item1,pair.Item2);
                    }else{
                        if(!Module110.Match(game,kind))continue;
                        if(game.IsRunning||game.IsLaunching){retry=true;continue;}
                        dirty=Module110.Visibility(game,kind,true);
                    }
                    if(String.IsNullOrEmpty(game.CoverImage)&&!String.IsNullOrEmpty(row.cover)){
                        try{
                            var file=Module110.Cover(row.cover,Module110.Root);
                            if(file!=""){
                                game.CoverImage=db.AddFile(file,identity);
                                dirty=true;
                            }
                        }catch{ /* Missing artwork must not remove a playable title. */ }
                    }
                    if(creating){db.Games.Add(game);changes++;}
                    else if(dirty){db.Games.Update(game);changes++;}
                }
            }
            await Dispatcher.Yield(DispatcherPriority.Background);
        }
        if(!running||!db.IsOpen)return false;
        using(db.BufferedUpdate()){
            foreach(var g in scope){
                if(wanted.Contains(g.Id))continue;
                var current=db.Games.Get(g.Id);
                if(current==null)continue;
                if(current.IsRunning||current.IsLaunching){retry=true;continue;}
                if(Module110.Visibility(current,kind,false)){db.Games.Update(current);changes++;}
            }
        }
        if(changes>0){Schedule();Queue70();}
        return !retry;
    }

    // A portable save must finish restoring before the game can write to it.
    // Closing a game starts the backup without waiting on the Playnite UI.
    readonly HashSet<Guid> saveSessions110=new HashSet<Guid>();
    readonly HashSet<Guid> backup110=new HashSet<Guid>();
    void SaveError110(string message,Guid id){
        Notify110("saves",message+" Conecta la memoria y pulsa aquí para revisar las partidas.",true,
            ()=>Module110.Invoke(Module110.Saves,false,"Configure",id.ToString("D")));
    }
    bool Before110(OnGameStartingEventArgs args){
        var game=args.Game;
        if(args.CancelStartup||game==null)return false;
        foreach(string kind in new[]{Module110.Stream,Module110.Emu}){
            if(Module110.Token(game,kind)==null)continue;
            if(modules110.Imports(kind)&&Available110(kind)&&Module110.Match(game,kind))return true;
            args.CancelStartup=true;Notify110("disabled","Luma · Revisa los módulos instalados y actualiza la colección antes de jugar.",true);return false;
        }
        if(!Module110.IsSaveStore(game.PluginId)||game.Id==Guid.Empty||!Module110.Read().saves)return true;
        lock(backup110){
            if(backup110.Contains(game.Id)){
                args.CancelStartup=true;
                Notify110("saves","Luma · La copia anterior aún está en curso. Espera a que termine antes de jugar.",true);
                return false;
            }
        }
        var catalog=Path.Combine(Module110.Root,"saves.json");
        if(!File.Exists(catalog))return true;
        if(!Stream70.ApplicationFile(catalog)||!Module110.Invoke(Module110.Saves,false,"Before",game.Id.ToString("D"))){
            args.CancelStartup=true;SaveError110("Luma · Se canceló el inicio para proteger tu partida.",game.Id);return false;
        }
        lock(backup110)saveSessions110.Add(game.Id);
        return true;
    }
    void After110(Game game){
        if(game==null)return;
        Guid id=game.Id;
        lock(backup110){if(!saveSessions110.Remove(id)||!backup110.Add(id))return;}
        Task.Run(delegate{
            try{
                if(!Module110.Invoke(Module110.Saves,false,"After",id.ToString("D")))
                    SaveError110("Luma · No se pudo confirmar la copia final. Conserva la partida local.",id);
            }finally{lock(backup110)backup110.Remove(id);}
        });
    }
}
