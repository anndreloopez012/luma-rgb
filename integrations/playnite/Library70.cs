using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using Newtonsoft.Json;
using Playnite.SDK.Models;
using Playnite.SDK.Events;

public sealed partial class LumaCollections {
    // Only scalar values cross the UI thread boundary. No registry or disk access
    // in SDK callbacks. A single writer serializes updates from both Playnite modes.
    internal sealed class Game70 {
        internal Game70 Copy120(){return (Game70)MemberwiseClone();}
        public string id,name,source,platform,last,cover,storeId;
        public bool installed,favorite,downloading;
        public long seconds;
        public int plays,unlocked=-1,total=-1;
        [JsonProperty(NullValueHandling=NullValueHandling.Ignore)] public int? percent127;
        [JsonIgnore] internal Guid provider;
        [JsonIgnore] internal string emulation;
        [JsonIgnore] internal bool emulatorReady,remote110,managed110;
        [JsonIgnore] internal Mode145 mode145;
        [JsonIgnore] internal Progress145 state145;
        [JsonIgnore] internal int couch160;
        [JsonIgnore] internal string installedAt160;
        public long size;
        public string drive="";
    }
    internal sealed class Event70 {
        public string id,kind,title,utc;
    }
    internal sealed class Shelf70 {
        public int version=1;
        public List<Game70> games=new List<Game70>();
        public List<Event70> events=new List<Event70>();
    }
    internal const int Limit70=16*1024*1024;
    internal static string Text70(string s,int max){
        if(String.IsNullOrWhiteSpace(s))return "";
        string result=new string(s.Take(max).Where(c=>!Char.IsControl(c)).ToArray()).Trim();
        if(result.Length>0&&Char.IsHighSurrogate(result[result.Length-1]))result=result.Substring(0,result.Length-1);
        return result;
    }
    static string When70(DateTime time){return time.ToUniversalTime().ToString("o",CultureInfo.InvariantCulture);}
    internal static Game70 Summary70(Game game,Dictionary<Guid,string> platforms,Dictionary<Guid,string> emulators){
        if(game==null||game.Hidden||game.Id==Guid.Empty||String.IsNullOrWhiteSpace(game.Name))return null;
        var client=InstallPointer.Client(game.PluginId);
        var row=new Game70{
            id=game.Id.ToString("D"),name=Text70(game.Name,240),
            source=client==""?"Playnite":client,platform=game.PlatformIds==null?"":Text70(String.Join(" · ",
                game.PlatformIds.Where(platforms.ContainsKey).Select(k=>platforms[k]).Distinct().Take(4)),140),
            last=!game.LastActivity.HasValue||game.LastActivity.Value==DateTime.MinValue?"":When70(game.LastActivity.Value),
            storeId=GameCenter.CanDelegate(client,game.GameId)?Text70(game.GameId,150):"",
            installed=game.IsInstalled,favorite=game.Favorite,downloading=game.IsInstalling,
            seconds=(long)Math.Min((ulong)Int64.MaxValue,game.Playtime),plays=(int)Math.Min((ulong)Int32.MaxValue,game.PlayCount),
            cover=game.CoverImage??"",provider=game.PluginId,
            size=(long)Math.Min((ulong)Int64.MaxValue,game.InstallSize??0),
            drive=game.IsInstalled&&System.Text.RegularExpressions.Regex.IsMatch(game.InstallDirectory??"", @"\A[A-Za-z]:\\")
                ?game.InstallDirectory.Substring(0,2).ToUpperInvariant():""
        };
        var emu=game.GameActions==null?null:game.GameActions.FirstOrDefault(a=>a!=null&&a.IsPlayAction&&a.Type==GameActionType.Emulator);
        if(Module110.Match(game,Module110.Stream)){
            row.remote110=true;row.managed110=true;row.source="Moonlight";
        }else if(Module110.Match(game,Module110.Emu)){
            row.managed110=true;row.emulatorReady=true;row.emulation="Luma · "+row.platform;row.source=row.platform;
        }else if(emu!=null){
            string label;
            row.emulatorReady=emulators.TryGetValue(emu.EmulatorId,out label);
            row.emulation=row.emulatorReady?Text70(label,80):"Emulador sin asociar";
        }else if(game.Roms!=null&&game.Roms.Count!=0)row.emulation="ROM sin acción de emulador";
        return row.name==""?null:row;
    }
    internal static string Cover70(string root,string file){
        try{
            if(String.IsNullOrWhiteSpace(file)||file.Length>510||file.Contains("..")||file.StartsWith("\\")||file.StartsWith("/")||
                file.Skip(2).Contains(':')||String.IsNullOrEmpty(root))return "";
            if(!new[]{".jpg",".jpeg",".png",".webp"}.Contains(Path.GetExtension(file),StringComparer.OrdinalIgnoreCase))return "";
            string full=Path.GetFullPath(Path.Combine(root,file));
            if(!full.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)||!LocalArtFolder(Path.GetDirectoryName(full)))return "";
            var item=new FileInfo(full);
            return item.Exists&&(item.Attributes&FileAttributes.ReparsePoint)==0&&item.Length>0&&item.Length<=16*1024*1024?full:"";
        }catch{return "";}
    }
    static string EventKey70(string id){
        // A stable prefix lets us drop the history when the parent game is hidden.
        return String.IsNullOrEmpty(id)?"friends":Key("history:"+id).ToString("N").Substring(0,16);
    }
    static Event70 EventFor70(string id,string kind,string title){
        return new Event70{id=EventKey70(id)+"-"+Guid.NewGuid().ToString("N").Substring(0,14),kind=kind,title=Text70(title,175),utc=When70(DateTime.UtcNow)};
    }
    internal static void Reconcile70(Shelf70 before,Shelf70 next,IEnumerable<Event70> queued){
        var previous=(before.games??new List<Game70>()).Where(g=>g!=null&&g.id!=null).GroupBy(g=>g.id).ToDictionary(g=>g.Key,g=>g.First());
        var allowed=new HashSet<string>{"friends"};
        var logs=new List<Event70>();
        foreach(var game in next.games){
            allowed.Add(EventKey70(game.id));
            Game70 last;
            if(!previous.TryGetValue(game.id,out last))continue;
            if(game.installed&&!last.installed)logs.Add(EventFor70(game.id,"install","Instalado · "+game.name));
            if(last.total==game.total&&game.total>0&&last.unlocked>=0&&game.unlocked>last.unlocked)
                logs.Add(EventFor70(game.id,"achievement",game.name+" · "+game.unlocked+" de "+game.total+" logros"));
        }
        logs.AddRange(queued);
        if(before.events!=null)logs.AddRange(before.events);
        next.events=logs.Where(x=>x!=null&&!String.IsNullOrEmpty(x.id)&&x.id.Length<48&&allowed.Contains(x.id.Split('-')[0])&&
            new[]{"play","install","achievement","friend"}.Contains(x.kind)&&!String.IsNullOrEmpty(x.title)&&x.title.Length<=175&&!String.IsNullOrEmpty(x.utc)&&x.utc.Length<44)
            .GroupBy(x=>x.id).Select(x=>x.First()).OrderByDescending(x=>x.utc,StringComparer.Ordinal).Take(48).ToList();
        var recent=next.events.Where(x=>x.kind=="install").GroupBy(x=>x.id.Split('-')[0]).ToDictionary(g=>g.Key,g=>g.First().utc);
        if(recent.Count>0)foreach(var row in next.games)if(row.installed)recent.TryGetValue(EventKey70(row.id),out row.installedAt160);
    }
    static Shelf70 ReadShelf70(string file){
        try{
            var info=new FileInfo(file);
            if(info.Exists&&info.Length<=Limit70&&(info.Attributes&FileAttributes.ReparsePoint)==0){
                var data=JsonConvert.DeserializeObject<Shelf70>(File.ReadAllText(file),new JsonSerializerSettings{MaxDepth=8,TypeNameHandling=TypeNameHandling.None});
                if(data!=null&&data.version==1&&data.games!=null&&data.games.Count<=20000)return data;
            }
        }catch{}
        return new Shelf70();
    }
    internal static void SaveShelf70(string folder,Shelf70 data){
        var parent=Path.GetDirectoryName(folder);
        if(!LocalArtFolder(parent))throw new IOException();
        Directory.CreateDirectory(folder);
        if(!LocalArtFolder(folder))throw new IOException();
        var target=Path.Combine(folder,"library.json");
        var temp=Path.Combine(folder,Guid.NewGuid().ToString("N")+".tmp");
        var json=JsonConvert.SerializeObject(data,Formatting.None,new JsonSerializerSettings{TypeNameHandling=TypeNameHandling.None});
        if(Encoding.UTF8.GetByteCount(json)>Limit70){
            foreach(var g in data.games)g.cover="";
            json=JsonConvert.SerializeObject(data);
            if(Encoding.UTF8.GetByteCount(json)>Limit70)throw new IOException("Catálogo demasiado grande");
        }
        try{
            File.WriteAllText(temp,json,new UTF8Encoding(false));
            if(File.Exists(target)){
                if((File.GetAttributes(target)&FileAttributes.ReparsePoint)!=0)throw new IOException();
                File.Replace(temp,target,null);
            }else File.Move(temp,target);
        }finally{if(File.Exists(temp))File.Delete(temp);}
    }
    volatile Shelf70 shelf70;
    readonly List<Event70> pending70=new List<Event70>();
    DispatcherTimer exportTimer70;
    FileSystemWatcher watcher70;
    bool exporting70,repeat70;
    int scheduled70;
    string libraryDir70;
    void StartLibrary70(){
        libraryDir70=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LumaPC","Console");
        StartPlayers120();
        if(achievementFolder==null&&!String.IsNullOrEmpty(api.Paths.ExtensionsDataPath))
            achievementFolder=Path.Combine(api.Paths.ExtensionsDataPath,AchievementPluginId,"SuccessStory");
        exportTimer70=new DispatcherTimer(DispatcherPriority.Background,dispatcher){Interval=TimeSpan.FromMilliseconds(1200)};
        exportTimer70.Tick+=Export70;
        api.Database.Games.ItemUpdated+=LibraryChanged70;
        api.Database.Features.ItemUpdated+=LibraryChanged70;
        api.Database.Tags.ItemUpdated+=LibraryChanged70;
        api.Database.Categories.ItemUpdated+=LibraryChanged70;
        api.Database.CompletionStatuses.ItemUpdated+=LibraryChanged70;
        api.Database.Platforms.ItemUpdated+=LibraryChanged70;
        api.Database.Emulators.ItemUpdated+=LibraryChanged70;
        api.Database.Emulators.ItemCollectionChanged+=LibraryChanged70;
        exportTimer70.Start();
    }
    void StopLibrary70(){
        FlushPlayers120();
        StopDesk90();
        if(exportTimer70==null)return;
        exportTimer70.Stop();
        api.Database.Games.ItemUpdated-=LibraryChanged70;
        api.Database.Features.ItemUpdated-=LibraryChanged70;
        api.Database.Tags.ItemUpdated-=LibraryChanged70;
        api.Database.Categories.ItemUpdated-=LibraryChanged70;
        api.Database.CompletionStatuses.ItemUpdated-=LibraryChanged70;
        api.Database.Platforms.ItemUpdated-=LibraryChanged70;
        api.Database.Emulators.ItemUpdated-=LibraryChanged70;
        api.Database.Emulators.ItemCollectionChanged-=LibraryChanged70;
        if(watcher70!=null)watcher70.Dispose();
    }
    void LibraryChanged70(object s,EventArgs e){
        var file=e as FileSystemEventArgs;
        Guid id;
        if(file!=null&&Guid.TryParse(Path.GetFileNameWithoutExtension(file.Name),out id))Invalidate70(id);
        var renamed=e as RenamedEventArgs;
        if(renamed!=null&&Guid.TryParse(Path.GetFileNameWithoutExtension(renamed.OldName),out id))Invalidate70(id);
        Queue70();
    }
    // A short-lived, memory-only cache keeps a burst of SDK changes from
    // repeatedly parsing every trophy file. Never cache across Steam users.
    readonly Dictionary<Guid,Tuple<Guid,string,int,int,DateTime>> stats70=new Dictionary<Guid,Tuple<Guid,string,int,int,DateTime>>();
    readonly HashSet<Guid> dirty70=new HashSet<Guid>();
    int steamSession70;
    void Invalidate70(Guid key){
        lock(dirty70)dirty70.Add(key);
    }
    void PrepareStats70(){
        int session=0;
        try{session=(int)Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam\ActiveProcess","ActiveUser",0);}catch{}
        if(session!=steamSession70){stats70.Clear();steamSession70=session;}
        lock(dirty70){foreach(var key in dirty70)stats70.Remove(key);dirty70.Clear();}
        if(stats70.Count>20000)stats70.Clear();
    }
    void Queue70(Event70 notice=null){
        var ui=dispatcher;
        if(!running||ui==null||ui.HasShutdownStarted)return;
        if(notice==null&&Interlocked.Exchange(ref scheduled70,1)!=0)return;
        ui.BeginInvoke(new Action(delegate{
            if(notice==null)Interlocked.Exchange(ref scheduled70,0);
            if(!running||exportTimer70==null)return;
            if(notice!=null){pending70.Add(notice);if(pending70.Count>48)pending70.RemoveAt(0);}
            if(exporting70){repeat70=true;return;}
            if(!exportTimer70.IsEnabled)exportTimer70.Start();
        }),DispatcherPriority.Background);
    }
    public override void OnGameInstalled(OnGameInstalledEventArgs args){ReceiptResult90(args.Game,true);Queue70();}
    public override void OnGameUninstalled(OnGameUninstalledEventArgs args){Queue70();}
    public override void OnGameInstallationCancelled(OnGameInstallationCancelledEventArgs args){ReceiptResult90(args.Game,false);Queue70();}
    void Played70(Game g){
        try{PlayPlayer120(g);}catch(Exception ex){if(logger!=null)logger.Warn("Luma · perfil "+ex.GetType().Name);}
        if(g!=null&&!g.Hidden&&g.Id!=Guid.Empty)Queue70(EventFor70(g.Id.ToString("D"),"play","En partida · "+g.Name));
    }
    static readonly string files70=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"Playnite","library","files");
    async void Export70(object sender,EventArgs args){
        exportTimer70.Stop();
        if(exporting70||!running||!api.Database.IsOpen)return;
        exporting70=true;
        try{
            var db=api.Database;
            var metadata=new Metadata145(db);
            var platforms=db.Platforms.ToDictionary(p=>p.Id,p=>p.Name);
            var emulators=db.Emulators.ToDictionary(e=>e.Id,e=>e.Name);
            var providers=api.Addons.Plugins.OfType<Playnite.SDK.Plugins.LibraryPlugin>().GroupBy(p=>p.Id).ToDictionary(g=>g.Key,g=>Text70(g.First().Name,56));
            var shelf=new Shelf70();
            var selected=db.Games.Where(g=>!g.Hidden).Take(20000).ToList();
            var queued=pending70.ToArray();
            var slice=System.Diagnostics.Stopwatch.StartNew();
            foreach(var game in selected){
                if(!running)return;
                var row=Summary70(game,platforms,emulators);
                if(row!=null){
                    metadata.Apply(game,row);
                    string provider;
                    if(row.source=="Playnite"&&providers.TryGetValue(game.PluginId,out provider)&&provider!="")row.source=provider;
                    row.downloading|=TrackingTransfer90(game.Id)||row.source=="Epic"&&epicJob!=null&&!epicJob.Done&&epicJob.Id==row.storeId||
                        row.source=="Xbox"&&currentWindowsJob!=null&&!currentWindowsJob.Finished&&currentWindowsJob.Target.Addresses(row.storeId);
                    if(row.downloading){
                        var receipt=ReceiptFor90(game.Id);
                        int value=row.source=="Epic"&&epicJob!=null&&!epicJob.Done&&epicJob.Id==row.storeId?epicJob.Percent:
                            receipt!=null&&receipt.Current(game)&&receipt.download?receipt.percent:-1;
                        if(value>=0&&value<=100)row.percent127=value;
                    }
                    shelf.games.Add(row);
                }
                if(slice.ElapsedMilliseconds>=6){await Dispatcher.Yield(DispatcherPriority.Background);slice.Restart();}
            }
            if(!running)return;
            var before=shelf70;
            await Task.Run(delegate{
                if(!LocalArtFolder(Path.GetDirectoryName(libraryDir70)))Directory.CreateDirectory(Path.GetDirectoryName(libraryDir70));
                if(!LocalArtFolder(Path.GetDirectoryName(libraryDir70))||Directory.Exists(libraryDir70)&&!LocalArtFolder(libraryDir70))throw new IOException();
                if(before==null)before=ReadShelf70(Path.Combine(libraryDir70,"library.json"));
                if(watcher70==null&&LocalArtFolder(achievementFolder)){
                    try{
                        var watcher=new FileSystemWatcher(achievementFolder,"*.json");
                        watcher.Changed+=LibraryChanged70;watcher.Created+=LibraryChanged70;
                        watcher.Renamed+=LibraryChanged70;watcher.Deleted+=LibraryChanged70;
                        watcher.EnableRaisingEvents=true;
                        if(running)watcher70=watcher;else watcher.Dispose();
                    }catch{}
                }
                PrepareStats70();
                foreach(var game in shelf.games){
                    if(!running)return;
                    game.cover=Cover70(files70,game.cover);
                    ReadStats70(game);
                }
                Reconcile70(before,shelf,queued);
                if(running)SaveShelf70(libraryDir70,shelf);
            });
            if(running){
                shelf70=shelf;pending70.RemoveAll(e=>queued.Contains(e));
                if(center!=null&&center.InHome160)center.RefreshSalon160();
            }
        }catch(Exception ex){
            if(logger!=null)logger.Warn("Luma · sincronización de biblioteca "+ex.GetType().Name);
        }finally{
            exporting70=false;
            if(running&&repeat70){repeat70=false;exportTimer70.Start();}
        }
    }
    void ReadStats70(Game70 game){
        try{
            var key=Guid.Parse(game.id);
            Tuple<Guid,string,int,int,DateTime> hit;
            if(stats70.TryGetValue(key,out hit)&&hit.Item1==game.provider&&hit.Item2==game.storeId&&hit.Item5>DateTime.UtcNow){
                game.total=hit.Item3;game.unlocked=hit.Item4;return;
            }
            var entry=new AchievementSelection(null){Id=key,PluginId=game.provider,GameId=game.storeId};
            var stats=TrophyCounts(entry);
            if(stats.Total>0){game.total=stats.Total;game.unlocked=stats.Unknown?-1:stats.Unlocked;}
            stats70[key]=Tuple.Create(game.provider,game.storeId,game.total,game.unlocked,DateTime.UtcNow.AddMinutes(3));
        }catch{}
    }
}
