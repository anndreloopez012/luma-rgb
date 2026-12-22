using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Playnite.SDK.Events;
using Playnite.SDK.Models;

public sealed partial class LumaCollections
{
    // Playnite's public fullscreen AudioEngine exposes one background channel.
    // Leave all interface sounds, controller feedback and Windows volume untouched.
    private MusicDeck musicDeck;
    private void StartMusic()
    {
        if(!artActive || !running || Application.Current==null || api==null) return;
        try {
            var type=Type.GetType("Playnite.PlayniteApplication, Playnite");
            var current=type.GetProperty("Current").GetValue(null,null);
            var settings=MusicDeck.Property(MusicDeck.Property(current,"AppSettings"),"Fullscreen");
            var audio=current.GetType().GetProperty("Audio").GetValue(null,null);
            if(!Convert.ToString(MusicDeck.Property(settings,"Theme")).StartsWith("LumaDeck_",StringComparison.Ordinal))return;
            var paths=new MusicPaths(GetPluginUserDataPath(),api.Paths.ConfigurationPath,
                Environment.GetFolderPath(Environment.SpecialFolder.MyMusic),MusicPaths.SteamAlbums);
            musicDeck=new MusicDeck(audio,settings,paths,api.Database.Games);
            musicDeck.Start();
            if(logger!=null)logger.Info("Luma · música por juego disponible");
        }catch(Exception ex){
            StopMusic();
            if(logger!=null)logger.Warn("Luma · música de Playnite conservada "+ex.GetType().Name);
        }
    }
    private void MusicOnUI(Action<MusicDeck> work)
    {
        var d=dispatcher;
        if(d==null||d.HasShutdownStarted||!running||!artActive)return;
        Action invoke=delegate{
            if(musicDeck!=null&&running&&artActive)work(musicDeck);
        };
        if(d.CheckAccess())invoke();else d.BeginInvoke(invoke);
    }
    Game nativeMusic118;
    bool galleryMusic118;
    private void SelectMusic(Game game){
        SelectTrailer120(game);
        MusicOnUI(m=>{nativeMusic118=game;if(!galleryMusic118)m.Select(game);});
    }
    private void SetGalleryMusic(Game game,bool overlay){
        GalleryTrailer120(game,overlay);
        MusicOnUI(m=>{
            galleryMusic118=overlay;
            if(!overlay&&game!=null)nativeMusic118=game;
            m.Select(overlay?game:nativeMusic118);
        });
    }
    private void StopMusic()
    {
        var deck=musicDeck;
        musicDeck=null;nativeMusic118=null;galleryMusic118=false;
        if(deck==null||dispatcher==null||dispatcher.HasShutdownStarted)return;
        if(dispatcher.CheckAccess())deck.Close();else dispatcher.BeginInvoke(new Action(deck.Close));
    }
    private bool MusicMuted {get{return musicDeck==null||musicDeck.Muted;}}
    private void ToggleMusic(){MusicOnUI(m=>m.Toggle());}
    private void PauseMusic(bool pause){MusicOnUI(m=>m.Pause(pause));}
    private void GameAudio(Game game,bool playing)
    {
        if(game==null)return;
        var id=game.Id;
        MusicOnUI(m=>m.Playing(id,playing));
    }
    public override void OnGameStarting(OnGameStartingEventArgs args){
        skipHome160=true;
        if(!Before110(args))return;LaunchEvent(args.Game,true,false);GameAudio(args.Game,true);
    }
    public override void OnGameStarted(OnGameStartedEventArgs args){
        skipHome160=true;
        try{SessionStart160(args.Game);}catch(Exception ex){logger.Warn("Luma · inicio de resumen "+ex.GetType().Name);}
        Track145(args.Game,true,args.StartedProcessId);
        Track115(args.Game,true);Played70(args.Game);LaunchEvent(args.Game,false,true);GameAudio(args.Game,true);
        MusicOnUI(m=>m.clip.Started(args.Game,args.StartedProcessId));
    }
    public override void OnGameStartupCancelled(OnGameStartupCancelledEventArgs args){GuestCancel160(args.Game);Track115(args.Game,false);After110(args.Game);Queue70();LaunchEvent(args.Game,false,false);GameAudio(args.Game,false);}
    public override void OnGameStopped(OnGameStoppedEventArgs args){
        skipHome160=true;
        try{SessionEnd160(args.Game,args.ElapsedSeconds);}catch(Exception ex){logger.Warn("Luma · fin de resumen "+ex.GetType().Name);}
        Track145(args.Game,false);
        Track115(args.Game,false);After110(args.Game);
        if(args.Game!=null){
            Invalidate70(args.Game.Id);
            try{StopPlayer120(args.Game,args.ElapsedSeconds);}catch(Exception ex){logger.Warn("Luma · perfil "+ex.GetType().Name);}
        }
        Queue70();LaunchEvent(args.Game,false,false);GameAudio(args.Game,false);
    }

    internal sealed partial class MusicPaths
    {
        internal readonly string root,config;
        static readonly string[] formats={".mp3",".wav",".m4a",".flac"};
        static bool Playable(FileInfo file)
        {
            return formats.Contains(file.Extension,StringComparer.OrdinalIgnoreCase)&&file.Exists&&
                (file.Attributes&FileAttributes.ReparsePoint)==0&&file.Length>=44&&file.Length<512L*1024*1024;
        }
        static string Track(string folder,string name=null)
        {
            try{
                if(!LocalArtFolder(folder))return null;
                if(name!=null){
                    foreach(string extension in formats){
                        var file=new FileInfo(Path.Combine(folder,name+extension));
                        if(Playable(file))return file.FullName;
                    }
                    return null;
                }
                return new DirectoryInfo(folder).EnumerateFiles().Take(128).Where(Playable)
                    .OrderByDescending(f=>f.Name.IndexOf("theme",StringComparison.OrdinalIgnoreCase)>=0)
                    .ThenBy(f=>f.Name,StringComparer.OrdinalIgnoreCase).Select(f=>f.FullName).FirstOrDefault();
            }catch(Exception){return null;}
        }
        internal static bool AllowedTrack(string file){
            try{
                if(string.IsNullOrWhiteSpace(file)||file.Length>1024||file.IndexOfAny(new[]{(char)10,(char)13})>=0)return false;
                if(!LocalArtFolder(Path.GetDirectoryName(file)))return false;
                var info=new FileInfo(file);
                return String.Equals(info.FullName,file,StringComparison.OrdinalIgnoreCase)&&Playable(info);
            }catch{return false;}
        }
        string Link(Guid id){return Path.Combine(root,"Music",id==Guid.Empty?"background.track":id.ToString("D")+".track");}
        internal string Personal(Guid id){return id==Guid.Empty?null:ReadLink(id);}
        string ReadLink(Guid id){
            try{
                var file=new FileInfo(Link(id));
                if(!LocalArtFolder(file.DirectoryName)||!file.Exists||file.Length>4096||(file.Attributes&FileAttributes.ReparsePoint)!=0)return null;
                var name=File.ReadAllText(file.FullName);
                return AllowedTrack(name)?name:null;
            }catch{return null;}
        }
        internal void Assign(Guid id,string path){
            if(id==Guid.Empty)throw new IOException();
            WriteLink(id,path);
        }
        internal void AssignBackground118(string path){WriteLink(Guid.Empty,path);}
        internal string BackgroundTrack118(){
            var custom=ReadLink(Guid.Empty);
            if(custom!=null||String.IsNullOrWhiteSpace(userMusic))return custom;
            try{
                string dir=Path.Combine(userMusic,"Luma","Fondo");
                if(!LocalArtFolder(dir))return null;
                return new DirectoryInfo(dir).EnumerateFiles()
                    .Where(f=>(f.Attributes&(FileAttributes.System|FileAttributes.Hidden))==0&&Playable(f))
                    .OrderBy(f=>f.Name,StringComparer.OrdinalIgnoreCase).Select(f=>f.FullName).FirstOrDefault();
            }catch{return null;}
        }
        void WriteLink(Guid id,string path){
            if(!LocalArtFolder(root)||(path!=null&&!AllowedTrack(path)))throw new IOException();
            var file=new FileInfo(Link(id));
            Directory.CreateDirectory(file.DirectoryName);
            if(!LocalArtFolder(file.DirectoryName)||(file.Exists&&(file.Attributes&FileAttributes.ReparsePoint)!=0))throw new IOException();
            File.WriteAllText(file.FullName,path??"");
        }
        internal string Resolve(Guid key,string install){
            return Tracks(new Album118(key,"",install)).FirstOrDefault();
        }
    }

    internal sealed partial class MusicDeck
    {
        readonly object native,settings;
        readonly MethodInfo volumeMethod;
        readonly MusicPaths paths;
        readonly Playnite.SDK.IItemCollection<Game> library;
        readonly DispatcherTimer fade=new DispatcherTimer(DispatcherPriority.Background);
        readonly HashSet<Guid> games=new HashSet<Guid>();
        readonly System.Diagnostics.Stopwatch transition=new System.Diagnostics.Stopwatch();
        readonly Dispatcher dispatcher=Dispatcher.CurrentDispatcher;
        internal readonly MenuClip118 clip;
        MediaPlayer current,old;
        double oldStart;
        Guid selected,loaded;
        int revision,recheckQueued;
        bool closed,active,paused,ready;
        double level;
        internal bool Muted{get;private set;}
        internal MusicDeck(object engine,object preferences,MusicPaths locations,Playnite.SDK.IItemCollection<Game> library=null)
        {
            native=engine;settings=preferences;paths=locations;
            this.library=library;
            volumeMethod=native.GetType().GetMethod("SetMusicVolume",new Type[]{typeof(float)});
            clip=new MenuClip118(paths,id=>{if(id==selected){loaded=Guid.Empty;Request();}});
            timeout.Tick+=TimedOut;
        }
        internal static object Property(object obj,string name)
        {
            if(obj==null)return null;
            var p=obj.GetType().GetProperty(name);return p==null?null:p.GetValue(obj,null);
        }
        // Playnite keeps the theme loop in time even when its gain is zero.
        // Share this single bed between all cards that have no playable album.
        const string OrbitLabel="Órbita  ·  Luma";
        double bedGain,bedStart,bedTarget;
        readonly System.Diagnostics.Stopwatch bedTransition=new System.Diagnostics.Stopwatch();
        void NativeVolume(double value){volumeMethod.Invoke(native,new object[]{(float)value});}
        // AudioEngine.GetVolume squares the slider before converting to 128
        // mixer steps. Use a linear gain envelope here, as for MediaPlayer.
        // At 12% this gives 16 usable fade steps instead of only two.
        internal static double MixerSlider(double gain){
            return Math.Sqrt(Math.Max(0,Math.Min(1,gain)));
        }
        void Bed(bool on){
            if(on)Label(OrbitLabel,"Órbita  ·  Fondo de Luma");
            double target=on?1:0;
            if(bedTarget==target)return;
            bedTarget=target;bedStart=bedGain;
            bedTransition.Restart();fade.Start();
        }
        void BlendBed(){
            if(!bedTransition.IsRunning)return;
            double ms=bedTransition.Elapsed.TotalMilliseconds;
            bedGain=bedTarget==0?bedStart*FadeGain(650-ms):bedStart+(1-bedStart)*FadeGain(ms);
            if(ms>=650){bedGain=bedTarget;bedTransition.Reset();}
            NativeVolume(MixerSlider(level*bedGain));
        }
        double Background(){return Math.Max(0,Math.Min(1,Convert.ToDouble(Property(settings,"BackgroundVolume"))));}
        bool Allowed {get{return !closed&&active&&!paused&&!Muted&&games.Count==0&&level>0;}}
        internal void Start()
        {
            var app=Application.Current;
            if(volumeMethod==null||Property(settings,"BackgroundVolume")==null)throw new NotSupportedException();
            active=app.Windows.OfType<Window>().Any(w=>w.IsActive);
            fade.Interval=TimeSpan.FromMilliseconds(32);
            fade.Tick+=Blend;
            app.Activated+=Activate;app.Deactivated+=Deactivate;
            dispatcher.ShutdownStarted+=Shutdown;
            var changes=settings as INotifyPropertyChanged;
            if(changes!=null)changes.PropertyChanged+=SettingsChanged;
            Muted=File.Exists(Path.Combine(paths.root,"music-muted.flag"));
            Update();
        }
        void Activate(object s,EventArgs e){active=true;Later();}
        void Deactivate(object s,EventArgs e){active=false;Update();}
        void SettingsChanged(object s,PropertyChangedEventArgs e)
        {
            if(e.PropertyName=="BackgroundVolume"||e.PropertyName=="IsMusicMuted"||e.PropertyName=="MuteInBackground")Later();
        }
        void Later()
        {
            if(!closed&&!dispatcher.HasShutdownStarted)dispatcher.BeginInvoke(new Action(Update),DispatcherPriority.Background);
        }
        internal void Toggle()
        {
            Muted=!Muted;
            try{
                string flag=Path.Combine(paths.root,"music-muted.flag");
                if(LocalArtFolder(paths.root)){
                    if(Muted){using(var f=File.Open(flag,FileMode.CreateNew,FileAccess.Write)){}}
                    else if(File.Exists(flag)&&new FileInfo(flag).Length==0&&(File.GetAttributes(flag)&FileAttributes.ReparsePoint)==0)File.Delete(flag);
                }
            }catch(Exception){}
            Update();
        }
        // Playnite can clear IsLaunching after a controller exception without
        // sending StartupCancelled or Stopped. Track only our pending games.
        void LibraryChanged(object sender,EventArgs e){QueueRecheck();}
        void QueueRecheck()
        {
            if(dispatcher.HasShutdownStarted||System.Threading.Interlocked.Exchange(ref recheckQueued,1)!=0)return;
            dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(delegate{
                System.Threading.Interlocked.Exchange(ref recheckQueued,0);
                if(closed||games.Count==0)return;
                foreach(var id in games.ToArray()){
                    Game game;
                    try{game=library.Get(id);}catch(Exception){continue;}
                    if(game==null||(!game.IsLaunching&&!game.IsRunning))Playing(id,false);
                }
            }));
        }
        void StopWatching()
        {
            if(library==null)return;
            library.ItemUpdated-=LibraryChanged;
            library.ItemCollectionChanged-=LibraryChanged;
        }
        internal void Playing(Guid id,bool value)
        {
            if(!value&&!closed)clip.End(id);
            if(closed||!(value?games.Add(id):games.Remove(id)))return;
            if(value&&library!=null){
                if(games.Count==1){
                    library.ItemUpdated+=LibraryChanged;
                    library.ItemCollectionChanged+=LibraryChanged;
                }
                // A fast failure may precede this UI-thread callback.
                QueueRecheck();
            }else if(games.Count==0)StopWatching();
            Update();
        }
        internal void Pause(bool value){paused=value;Update();}
        void Label(string value,string status=null)
        {
            if(Application.Current==null)return;
            var resources=Application.Current.Resources;
            resources["LumaMusicLabel"]=value;
            resources["LumaMusicStatus"]=status??(value.Length==0?"":"Sonando  ·  "+value);
        }
        void Update()
        {
            if(closed)return;
            try{
                level=true.Equals(Property(settings,"IsMusicMuted"))?0:Background();
                if(!Allowed){
                    bedTransition.Reset();bedGain=bedTarget=0;NativeVolume(0);
                    revision++;fade.Stop();timeout.Stop();Release(ref old);
                    if(!ready)Release(ref current);
                    if(current!=null){current.Volume=0;current.Pause();}
                    Label("",Muted?"Música silenciada":level==0?"Volumen de fondo desactivado":"En pausa");return;
                }
                // Playnite rewrites this volume on focus and preference changes.
                NativeVolume(MixerSlider(level*bedGain));
                if(current!=null&&selected==loaded){
                    if(!ready)return;
                    if(!fade.IsEnabled&&current.Volume==0)BeginTrack();
                    else if(!fade.IsEnabled)current.Volume=level;
                    return;
                }
                Request();
            }catch(Exception){Close();}
        }
        internal string Personal(Guid id){return paths.Personal(id);}
        internal bool Recorded(Guid id,string file){return MenuClip118.IsClip(paths.root,id,file);}
        internal void Assign(Guid id,string path){
            paths.Assign(id,path);
            if(id==selected){loaded=Guid.Empty; Request();}
        }
        internal string[] AlbumTracks(Album118 game){return paths.Tracks(game,false);}
        internal string BackgroundTrack118(){return paths.BackgroundTrack118();}
        internal void AssignBackground118(string file){
            paths.AssignBackground118(file);
            if(selected!=Guid.Empty&&(current==null||sharedPath!=null)){
                loaded=Guid.Empty;Request();
            }
        }
        string sharedPath;
        int sharedIndex=-1;
        Album118 selection;
        string[] choices=new string[0];
        string nowPlaying="";
        int attempt;
        readonly DispatcherTimer timeout=new DispatcherTimer{Interval=TimeSpan.FromSeconds(8)};
        internal void Select(Game game)
        {
            Guid id=game==null?Guid.Empty:game.Id;
            if(id==selected)return;
            selected=id;selection=game==null?null:new Album118(game);
            Request();
        }
        internal void Refresh(Game game){
            if(game!=null&&selected==game.Id){
                selection=new Album118(game);loaded=Guid.Empty;Request();
            }
        }
        void Request()
        {
            int ticket=++revision;
            timeout.Stop();
            if(closed||!Allowed)return;
            if(current!=null&&ready&&selected!=Guid.Empty&&loaded==selected)return;
            choices=new string[0];attempt=0;sharedIndex=-1;
            // Keep a shared track rolling until the new game's own album has
            // been resolved. Rapid browsing must not restart the background.
            if(current!=null&&ready&&sharedPath!=null&&selected!=Guid.Empty){
                Load(ticket,selection);return;
            }
            FadeCurrent118();
            if(selected==Guid.Empty)Bed(false);
            if(selected==Guid.Empty||bedTarget==0)Label("",selected==Guid.Empty?"Elige un juego":"Buscando la banda sonora…");
            if(selected!=Guid.Empty)Load(ticket,selection);
        }
        void FadeCurrent118(){
            nowPlaying="";sharedPath=null;
            if(current!=null){
                if(!ready||current.Volume==0||(old!=null&&old.Volume>current.Volume)){
                    Release(ref current);
                }else{
                    Release(ref old);old=current;current=null;
                }
                ready=false;
                if(old!=null){
                    oldStart=old.Volume;transition.Restart();fade.Start();
                }
            }
        }
        async void Load(int ticket,Album118 album)
        {
            try{
                await Task.Delay(330);
                if(ticket!=revision||!Allowed)return;
                var result=await Task.Run(()=>new {tracks=paths.Tracks(album).Take(5).ToArray(),fallback=paths.BackgroundTrack118()});
                if(ticket!=revision||!Allowed||selected!=album.key)return;
                if(current!=null&&ready&&sharedPath!=null){
                    if(result.tracks.Length==0&&String.Equals(result.fallback,sharedPath,StringComparison.OrdinalIgnoreCase)){
                        loaded=selected;
                        if(current.Volume==0)BeginTrack();
                        return;
                    }
                    FadeCurrent118();
                }
                choices=result.tracks;attempt=0;sharedIndex=-1;
                if(result.fallback!=null&&!choices.Contains(result.fallback,StringComparer.OrdinalIgnoreCase)){
                    sharedIndex=choices.Length;choices=choices.Concat(new[]{result.fallback}).ToArray();
                }
                TryTrack();
            }catch(Exception){if(ticket==revision&&Allowed)Unavailable();}
        }
        void Unavailable(){
            timeout.Stop();Release(ref current);ready=false;sharedPath=null;
            Bed(selected!=Guid.Empty&&Allowed);
        }
        void TryTrack(){
            timeout.Stop();ready=false;Release(ref current);
            // A corrupt first track should not suppress the entire album.
            while(Allowed&&attempt<choices.Length){
                string path=choices[attempt++];
                try{
                    if(!MusicPaths.AllowedTrack(path))continue;
                    var player=new MediaPlayer();
                    current=player;loaded=selected;
                    sharedPath=attempt-1==sharedIndex?path:null;
                    nowPlaying=MusicPaths.Pretty(path);
                    if(MenuClip118.IsClip(paths.root,selected,path))nowPlaying="Música del menú";
                    player.Volume=0;player.MediaOpened+=Opened;player.MediaFailed+=Failed;player.MediaEnded+=Loop;
                    timeout.Start();player.Open(new Uri(path,UriKind.Absolute));
                    return;
                }catch(Exception){timeout.Stop();Release(ref current);}
            }
            Unavailable();
        }
        void TimedOut(object sender,EventArgs args){
            timeout.Stop();if(!closed&&current!=null&&!ready&&selected==loaded)TryTrack();
        }
        void Opened(object sender,EventArgs args)
        {
            if(closed||current!=sender)return;
            timeout.Stop();ready=true;
            if(!Allowed||loaded!=selected)return;
            BeginTrack();
        }
        void BeginTrack()
        {
            Bed(false);
            if(old!=null)oldStart=old.Volume;
            transition.Restart();fade.Start();current.Play();
            string name=nowPlaying.Length>43?nowPlaying.Substring(0,40).TrimEnd()+"…":nowPlaying;
            Label(name,(sharedPath==null?"Sonando  ·  ":"Fondo  ·  ")+name);
        }
        void Failed(object sender,ExceptionEventArgs args)
        {
            if(!closed&&sender==current&&selected==loaded)TryTrack();
        }
        void Loop(object sender,EventArgs args)
        {
            if(current!=sender||!Allowed||closed)return;
            current.Position=TimeSpan.Zero;current.Play();
        }
        internal static double FadeGain(double milliseconds)
        {
            return Math.Sin(Math.Max(0,Math.Min(1,milliseconds/650))*Math.PI/2);
        }
        void Blend(object sender,EventArgs args)
        {
            if(!Allowed){fade.Stop();return;}
            BlendBed();
            double elapsed=transition.Elapsed.TotalMilliseconds;
            // Always fade the previous game's track immediately. A missing
            // or slow album must never keep the previous theme on screen.
            if(old!=null){
                old.Volume=Math.Min(oldStart,level)*FadeGain(650-elapsed);
                if(elapsed>=650)Release(ref old);
            }
            if(ready&&current!=null)current.Volume=level*FadeGain(elapsed);
            if(!bedTransition.IsRunning&&old==null&&(!ready||elapsed>=650))fade.Stop();
        }
        void Release(ref MediaPlayer slot)
        {
            var player=slot;slot=null;
            if(player==null)return;
            player.MediaOpened-=Opened;player.MediaEnded-=Loop;player.MediaFailed-=Failed;
            try{player.Close();}catch(Exception){}
        }
        void Shutdown(object sender,EventArgs e){Close();}
        internal void Close()
        {
            if(closed)return;
            closed=true;revision++;clip.Dispose();timeout.Stop();timeout.Tick-=TimedOut;
            dispatcher.ShutdownStarted-=Shutdown;
            if(games.Count!=0)StopWatching();
            games.Clear();
            fade.Stop();fade.Tick-=Blend;
            var app=Application.Current;
            if(app!=null){app.Activated-=Activate;app.Deactivated-=Deactivate;}
            var changes=settings as INotifyPropertyChanged;
            if(changes!=null)changes.PropertyChanged-=SettingsChanged;
            Release(ref current);Release(ref old);
            Label("");
            try{NativeVolume(true.Equals(Property(settings,"IsMusicMuted"))?0:Background());}catch(Exception){}
        }
    }
}
