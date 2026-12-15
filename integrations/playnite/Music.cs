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
            var paths=new MusicPaths(GetPluginUserDataPath(),api.Paths.ConfigurationPath);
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
    private void SelectMusic(Game game){ MusicOnUI(m=>m.Select(game)); }
    private void StopMusic()
    {
        var deck=musicDeck;
        musicDeck=null;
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
    public override void OnGameStarting(OnGameStartingEventArgs args){if(!Before110(args))return;LaunchEvent(args.Game,true,false);GameAudio(args.Game,true);}
    public override void OnGameStarted(OnGameStartedEventArgs args){Track115(args.Game,true);Played70(args.Game);LaunchEvent(args.Game,false,true);GameAudio(args.Game,true);}
    public override void OnGameStartupCancelled(OnGameStartupCancelledEventArgs args){Track115(args.Game,false);After110(args.Game);Queue70();LaunchEvent(args.Game,false,false);GameAudio(args.Game,false);}
    public override void OnGameStopped(OnGameStoppedEventArgs args){Track115(args.Game,false);After110(args.Game);if(args.Game!=null)Invalidate70(args.Game.Id);Queue70();LaunchEvent(args.Game,false,false);GameAudio(args.Game,false);}

    internal sealed class MusicPaths
    {
        internal readonly string root,config;
        internal MusicPaths(string data,string configuration){root=data;config=configuration;}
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
        string Link(Guid id){return Path.Combine(root,"Music",id.ToString("D")+".track");}
        internal string Personal(Guid id){
            try{
                var file=new FileInfo(Link(id));
                if(!LocalArtFolder(file.DirectoryName)||!file.Exists||file.Length>4096||(file.Attributes&FileAttributes.ReparsePoint)!=0)return null;
                var name=File.ReadAllText(file.FullName);
                return AllowedTrack(name)?name:null;
            }catch{return null;}
        }
        internal void Assign(Guid id,string path){
            if(id==Guid.Empty||!LocalArtFolder(root)||(path!=null&&!AllowedTrack(path)))throw new IOException();
            var file=new FileInfo(Link(id));
            Directory.CreateDirectory(file.DirectoryName);
            if(!LocalArtFolder(file.DirectoryName)||(file.Exists&&(file.Attributes&FileAttributes.ReparsePoint)!=0))throw new IOException();
            File.WriteAllText(file.FullName,path??"");
        }
        internal string Resolve(Guid key,string install)
        {
            try{
                if(key==Guid.Empty)return null;
                string id=key.ToString("D"),folder=Path.Combine(root,"Music");
                string found=Personal(key)??Track(folder,id)??Track(Path.Combine(folder,id));
                if(found!=null)return found;
                var extra=Path.Combine(config,"ExtraMetadata","games",id);
                found=Track(extra,"Music")??Track(extra,"Theme")??Track(Path.Combine(extra,"Music"));
                if(found!=null)return found;
                if(!LocalArtFolder(install))return null;
                var game=new DirectoryInfo(install);
                if(game.Parent==null||game.Parent.Parent==null)return null;
                foreach(var sub in new[]{"Original Soundtrack","Soundtrack","OST",@"Bonus Content\Soundtrack","Music"}){
                    found=Track(Path.Combine(game.FullName,sub));
                    if(found!=null)return found;
                }
                if(game.Parent.Name.Equals("common",StringComparison.OrdinalIgnoreCase)&&
                    game.Parent.Parent.Name.Equals("steamapps",StringComparison.OrdinalIgnoreCase)){
                    var albums=Path.Combine(game.Parent.Parent.FullName,"music");
                    foreach(var suffix in new[]{""," Soundtrack"," Original Soundtrack"," OST"}){
                        found=Track(Path.Combine(albums,game.Name+suffix));
                        if(found!=null)return found;
                    }
                }
            }catch(Exception){}
            return null;
        }
    }

    internal sealed class MusicDeck
    {
        readonly object native,settings;
        readonly MethodInfo volumeMethod;
        readonly MusicPaths paths;
        readonly Playnite.SDK.IItemCollection<Game> library;
        readonly DispatcherTimer fade=new DispatcherTimer(DispatcherPriority.Background);
        readonly HashSet<Guid> games=new HashSet<Guid>();
        readonly System.Diagnostics.Stopwatch transition=new System.Diagnostics.Stopwatch();
        readonly Dispatcher dispatcher=Dispatcher.CurrentDispatcher;
        readonly string cache;
        readonly Dictionary<Guid,string> files=new Dictionary<Guid,string>();
        MediaPlayer current,old;
        double oldStart;
        Guid selected,loaded,previous;
        string install;
        int revision,recheckQueued;
        bool closed,active,paused,generated,ready;
        double level;
        internal bool Muted{get;private set;}
        internal MusicDeck(object engine,object preferences,MusicPaths locations,Playnite.SDK.IItemCollection<Game> library=null)
        {
            native=engine;settings=preferences;paths=locations;
            this.library=library;
            volumeMethod=native.GetType().GetMethod("SetMusicVolume",new Type[]{typeof(float)});
            cache=Path.Combine(paths.root,"Ambient");
        }
        internal static object Property(object obj,string name)
        {
            if(obj==null)return null;
            var p=obj.GetType().GetProperty(name);return p==null?null:p.GetValue(obj,null);
        }
        void NativeVolume(double value){volumeMethod.Invoke(native,new object[]{(float)value});}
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
                // Playnite also writes its own level on reactivation. Muting this
                // channel only avoids competing melodies, including after alt-tab.
                NativeVolume(0);
                level=true.Equals(Property(settings,"IsMusicMuted"))?0:Background();
                if(!Allowed){
                    revision++;fade.Stop();Release(ref old);
                    if(current!=null){current.Volume=0;current.Pause();}
                    Label("",Muted?"Música silenciada":level==0?"Volumen de fondo desactivado":"En pausa");return;
                }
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
        internal void Assign(Guid id,string path){
            paths.Assign(id,path);
            if(id==selected){loaded=Guid.Empty; Request();}
        }
        internal void Select(Game game)
        {
            Guid id=game==null?Guid.Empty:game.Id;
            if(selected==id)return;
            selected=id;
            install=game!=null&&game.IsInstalled?game.InstallDirectory:null;
            Request();
        }
        void Request()
        {
            int ticket=++revision;
            if(closed||!Allowed)return;
            if(current!=null&&loaded==selected)return;
            if(current!=null){
                // Rapid scrolling may cancel a decoder before its first sample.
                // Keep only the louder audible deck and never queue stale media.
                if(!ready||current.Volume==0||(old!=null&&old.Volume>current.Volume)){
                    Release(ref current);
                }else{
                    Release(ref old);old=current;previous=loaded;current=null;
                }
                ready=false;
                if(old!=null){
                    oldStart=old.Volume;
                    transition.Restart();fade.Start();
                }
            }
            Label("",selected==Guid.Empty?"Elige un juego":"Preparando el audio…");
            if(selected!=Guid.Empty)Load(ticket,selected,install,false);
        }
        async void Load(int ticket,Guid key,string directory,bool forceAmbient)
        {
            try{
                if(!forceAmbient)await Task.Delay(370);
                if(ticket!=revision||!Allowed)return;
                var path=forceAmbient?null:await Task.Run(()=>paths.Resolve(key,directory));
                if(ticket!=revision||!Allowed)return;
                bool synth=path==null;
                if(synth){
                    string existing;
                    if(files.TryGetValue(key,out existing)&&File.Exists(existing))path=existing;
                    else{
                        path=await Task.Run(()=>OriginalScore.Save(cache,key));
                        if(path==null){
                            if(ticket==revision&&Allowed)Label("","Audio no disponible");
                            return;
                        }
                        if(closed||ticket!=revision||!Allowed){RemoveGenerated(path);return;}
                        if(files.Count>=6){
                            var victim=files.Keys.First(x=>x!=loaded&&(old==null||x!=previous));
                            RemoveGenerated(files[victim]);files.Remove(victim);
                        }
                        files[key]=path;
                    }
                }
                var player=new MediaPlayer();
                current=player;loaded=key;generated=synth;ready=false;
                player.Volume=0;
                player.MediaOpened+=Opened;player.MediaFailed+=Failed;player.MediaEnded+=Loop;
                player.Open(new Uri(path,UriKind.Absolute));
            }catch(Exception){if(ticket==revision&&Allowed)Recover(key,forceAmbient);}
        }
        void Recover(Guid key,bool synthesized)
        {
            ready=false;Release(ref current);
            Label("",synthesized?"Audio no disponible":"Preparando el ambiente…");
            if(!synthesized)Load(++revision,key,null,true);
        }
        void Opened(object sender,EventArgs args)
        {
            if(closed||current!=sender)return;
            ready=true;
            if(!Allowed||loaded!=selected)return;
            BeginTrack();
        }
        void BeginTrack()
        {
            if(old!=null)oldStart=old.Volume;
            transition.Restart();fade.Start();current.Play();
            Label(generated?"Ambiente original":"Banda sonora");
        }
        void Failed(object sender,ExceptionEventArgs args)
        {
            if(!closed&&sender==current&&selected==loaded)Recover(loaded,generated);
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
            double elapsed=transition.Elapsed.TotalMilliseconds;
            // Bridge the selection debounce + decoding, but never leave the
            // previous card playing indefinitely if a file cannot be opened.
            if(!ready&&selected!=Guid.Empty)elapsed-=650;
            if(old!=null){
                old.Volume=Math.Min(oldStart,level)*FadeGain(650-elapsed);
                if(elapsed>=650)Release(ref old);
            }
            if(ready&&current!=null)current.Volume=level*FadeGain(elapsed);
            if(old==null&&(!ready||elapsed>=650))fade.Stop();
        }
        void Release(ref MediaPlayer slot)
        {
            var player=slot;slot=null;
            if(player==null)return;
            player.MediaOpened-=Opened;player.MediaEnded-=Loop;player.MediaFailed-=Failed;
            try{player.Close();}catch(Exception){}
        }
        static void RemoveGenerated(string path)
        {
            try{File.Delete(path);}catch(Exception){}
        }
        void Shutdown(object sender,EventArgs e){Close();}
        internal void Close()
        {
            if(closed)return;
            closed=true;revision++;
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
            foreach(var path in files.Values)RemoveGenerated(path);
            files.Clear();
        }
    }

    // Original eight-bar phrases. A seeded progression, inversion, melody,
    // tempo and delay give each game its own quiet, reproducible signature.
    internal static class OriginalScore
    {
        const int Rate=22050;
        static readonly double[] Table=Enumerable.Range(0,8192).Select(i=>Math.Sin(2*Math.PI*i/8192)).ToArray();
        static readonly int[][] Progressions={
            new[]{0,4,5,3},new[]{5,3,0,4},new[]{0,2,3,1},new[]{1,4,0,5},new[]{3,0,5,4}
        };
        static readonly int[] Scale={0,2,4,5,7,9,11};
        static double Hz(int tonic,int step)
        {
            int note=tonic+Scale[step%7]+12*(step/7);
            return 440*Math.Pow(2,(note-69)/12.0);
        }
        static void Tone(float[] samples,int offset,int duration,double hz,double gain,bool bell)
        {
            double phase=0,delta=8192*hz/Rate;
            int rise=bell?460:Rate/3;
            double release=bell?.99985:.999988;
            for(int j=0;j<duration;j++){
                int a=(int)phase;
                var value=Table[a&8191]+.17*Table[(a*2)&8191]+.067*Table[(a*3)&8191];
                var envelope=Math.Min(1.0,j/(double)rise)*Math.Min(1.0,(duration-j)/(double)(Rate/2));
                samples[(offset+j)%samples.Length]+=(float)(gain*value*envelope);
                gain*=release;phase+=delta;
            }
        }
        internal static byte[] Render(Guid key)
        {
            var random=new Random(BitConverter.ToInt32(key.ToByteArray(),0));
            int beat=(int)Math.Round(Rate*60.0/random.Next(78,99));
            var notes=new float[32*beat];
            int tonic=45+random.Next(10);
            int[] chords=Progressions[random.Next(Progressions.Length)];
            int[] motif={0,2,4,7,5,4,2,1};
            for(int bar=0;bar<8;bar++){
                int root=chords[bar%4],start=bar*4*beat;
                Tone(notes,start,beat*5,Hz(tonic-12,root),.139,false);
                foreach(int degree in new[]{0,2,4,8})
                    Tone(notes,start+degree*300,beat*5,Hz(tonic,root+degree),.071,false);
                for(int i=0;i<8;i++){
                    if((i==3||i==6)&&random.Next(2)==0)continue;
                    int step=root+motif[(i+bar%2)%8]+(bar>=4&&i<2?7:0);
                    Tone(notes,start+i*beat/2,beat*2,Hz(tonic+12,step),.043+random.NextDouble()*.044,true);
                }
            }
            using(var stream=new MemoryStream(44+notes.Length*4))
            using(var writer=new BinaryWriter(stream)){
                writer.Write(0x46464952);writer.Write(36+notes.Length*4);writer.Write(0x45564157);
                writer.Write(0x20746D66);writer.Write(16);writer.Write((short)1);writer.Write((short)2);
                writer.Write(Rate);writer.Write(Rate*4);writer.Write((short)4);writer.Write((short)16);
                writer.Write(0x61746164);writer.Write(notes.Length*4);
                for(int i=0;i<notes.Length;i++){
                    var echo=notes[(i+notes.Length-beat*3/4)%notes.Length]*.24;
                    // A subtle stereo reflection. Opposite signs preserve the
                    // centered melody and bass when the output is folded to mono.
                    var side=(notes[(i+notes.Length-beat/2)%notes.Length]-
                              notes[(i+notes.Length-beat/2-173)%notes.Length])*.105;
                    var edge=Math.Min(1.0,Math.Min(i,notes.Length-1-i)/500.0);
                    writer.Write((short)Math.Max(-32000,Math.Min(32000,30000*edge*(notes[i]+echo+side))));
                    writer.Write((short)Math.Max(-32000,Math.Min(32000,30000*edge*(notes[i]+echo-side))));
                }
                return stream.ToArray();
            }
        }
        internal static string Save(string folder,Guid key)
        {
            try{
                if(!LocalArtFolder(Path.GetDirectoryName(folder)))return null;
                Directory.CreateDirectory(folder);
                if(!LocalArtFolder(folder))return null;
                string filename=Path.Combine(folder,"score-"+Guid.NewGuid().ToString("N")+".wav");
                byte[] wave=Render(key);
                using(var stream=File.Open(filename,FileMode.CreateNew,FileAccess.Write,FileShare.Read))
                    stream.Write(wave,0,wave.Length);
                return filename;
            }catch(Exception){return null;}
        }
    }
}
