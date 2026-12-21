// Isolated tests with no audible playback, real library or account access.
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Playnite.SDK.Models;

public sealed partial class LumaCollections
{
    sealed class MusicFixture
    {
        public float BackgroundVolume {get;set;}
        public bool IsMusicMuted {get;set;}
        public float Actual;
        public void SetMusicVolume(float value){Actual=value;}
        public double Gain {get{return Math.Ceiling(128*Actual*Actual)/128;}}
    }
    static void CheckMusic(bool ok,string message){if(!ok)throw new Exception("Music: "+message);}
    static void Pump118(int ms){
        var frame=new DispatcherFrame();
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(ms)};
        timer.Tick+=delegate{timer.Stop();frame.Continue=false;};
        timer.Start();Dispatcher.PushFrame(frame);
    }
    internal sealed partial class MusicDeck {
        internal void CheckSelection(Game one,Game two,Game missing){
            active=true;
            Select(one);Select(two);Pump118(1750);
            CheckMusic(current!=null&&ready&&loaded==two.Id&&selected==two.Id,"fast movement plays latest game");
            var engine=(MusicFixture)native;
            Select(missing);Pump118(1350);
            CheckMusic(current==null&&old==null&&!ready&&bedGain==1&&Math.Abs(engine.Gain-engine.BackgroundVolume)<1.0/128&&
                (string)Application.Current.Resources["LumaMusicLabel"]==OrbitLabel,"no album plays Orbit");
            Select(new Game("Another"){Id=Guid.NewGuid()});Pump118(475);
            CheckMusic(bedGain==1&&!bedTransition.IsRunning&&Math.Abs(engine.Gain-engine.BackgroundVolume)<1.0/128,"keep continuous bed across missing albums");
            Pause(true);
            CheckMusic(engine.Actual==0,"background stops on pause");
            Pause(false);Pump118(1350);
            CheckMusic(bedGain==1&&engine.Actual>0,"restore background after pause");
            string folder=Path.Combine(paths.userMusic,"Luma","Fondo");
            Directory.CreateDirectory(folder);
            string fallback=Path.Combine(folder,"Clouds.wav");
            File.Copy(paths.Personal(two.Id),fallback);
            File.Copy(paths.Personal(two.Id),Path.Combine(folder,"Sky.wav"));
            CheckMusic(BackgroundTrack118()==fallback,"automatic alphabetical background");
            Select(missing);Pump118(1350);
            CheckMusic(ready&&current!=null&&sharedPath==fallback&&engine.Actual==0&&
                (string)Application.Current.Resources["LumaMusicLabel"]=="Clouds","custom bed replaces Orbit");
            var firstPlayer=current;
            Select(new Game("Next"){Id=Guid.NewGuid()});Pump118(650);
            CheckMusic(current==firstPlayer&&loaded==selected&&ready&&engine.Actual==0,"continuous shared song");
            AssignBackground118(Path.Combine(folder,"Sky.wav"));Pump118(1250);
            CheckMusic(ready&&sharedPath==Path.Combine(folder,"Sky.wav")&&BackgroundTrack118()==sharedPath,"manual shared song wins");
            AssignBackground118(null);Pump118(1250);
            CheckMusic(ready&&sharedPath==fallback&&File.Exists(fallback),"restore auto without deleting songs");
            Select(one);Pump118(1300);
            CheckMusic(current!=null&&ready&&loaded==one.Id&&engine.Actual==0&&bedGain==0&&sharedPath==null,"real audio replaces bed");
            Playing(one.Id,true);
            CheckMusic(!Allowed&&current.Volume==0,"mute while running");
            Playing(one.Id,false);Select(null);Pump118(760);
            CheckMusic(current==null&&old==null,"no grid selection");
        }
    }
    [STAThread] public static void Main(string[] args)
    {
        var app=new Application();
        string root=Path.Combine(Path.GetTempPath(),"Luma-MusicTest-"+Guid.NewGuid().ToString("N"));
        var first=new Guid("af668250-451d-4df3-9fd1-4aa5b656c593");
        var second=new Guid("72d39d19-b42b-4556-ac9c-ecaef50e4c23");
        System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
        var source=File.ReadAllBytes(Path.Combine("bundle","LumaDeck_6f62a7ff-f19a-4cb7-89ab-fdd880056721","Audio","background.wav"));
        CheckMusic(BitConverter.ToInt32(source,0)==0x46464952&&BitConverter.ToInt32(source,40)==source.Length-44&&
            source.Length==44+96*32000*4&&source.Skip(44).Take(32000).Any(b=>b!=0),"continuous 96 s native background");
        // All WPF fixture playback is silent, even on a live desktop.
        Array.Resize(ref source,44+2*32000*4);
        Array.Clear(source,44,source.Length-44);
        BitConverter.GetBytes(source.Length-8).CopyTo(source,4);
        BitConverter.GetBytes(source.Length-44).CopyTo(source,40);
        TestTarget118();
        var segment=Enumerable.Repeat((byte)64,44+44100*4).ToArray();
        var clipped=MenuLoopback118.Finish(segment,44100);
        CheckMusic(BitConverter.ToInt32(clipped,44)==0&&BitConverter.ToInt32(clipped,clipped.Length-4)==0&&
            BitConverter.ToInt32(clipped,44+22050*4)==0x40404040,"soft loop edges on both channels");
        bool rejected=false;
        try{MenuLoopback118.Finish(new byte[44+44100*4],44100);}catch(InvalidDataException){rejected=true;}
        CheckMusic(rejected,"a silent capture cannot replace a theme");
        CheckMusic(MenuClip118.Chord(230,220,2)&&!MenuClip118.Chord(255,0,2)&&!MenuClip118.Chord(254,254,1),"requires both triggers and down");
        if(args.Length==2){
            var demo=new MusicPaths(root,root);
            var songs=demo.Tracks(new Album118(first,args[0],args[1]));
            CheckMusic(songs.Length>0,"real album");
            var probe=new MediaPlayer{Volume=0};
            bool ok=false;
            probe.MediaOpened+=delegate{ok=probe.NaturalDuration.HasTimeSpan&&probe.NaturalDuration.TimeSpan.TotalSeconds>1;};
            probe.Open(new Uri(songs[0]));
            for(int i=0;!ok&&i<60;i++)Pump118(100);
            CheckMusic(ok,"real track decoded");
            Console.WriteLine("PASS "+args[0]+" | "+songs.Length+" tracks | "+MusicPaths.Pretty(songs[0])+" | "+(int)probe.NaturalDuration.TimeSpan.TotalSeconds+" seconds");
            probe.Close();return;
        }
        CheckMusic(MusicDeck.FadeGain(-50)==0&&MusicDeck.FadeGain(800)>.99999,"fade limits");
        var mixer=new MusicFixture{BackgroundVolume=.12f};
        var steps=new System.Collections.Generic.HashSet<double>();
        for(int i=0;i<=650;i+=5){
            double a=MusicDeck.FadeGain(i),b=MusicDeck.FadeGain(650-i);
            CheckMusic(Math.Abs(a*a+b*b-1)<1e-8,"equal power blend");
            double gain=a*mixer.BackgroundVolume;
            mixer.SetMusicVolume((float)MusicDeck.MixerSlider(gain));
            CheckMusic(Math.Abs(mixer.Gain-gain)<1.0/128,"mixer quantization");
            steps.Add(mixer.Gain);
        }
        CheckMusic(steps.Count==17&&steps.Contains(0),"smooth fade at default volume");
        var paths=new MusicPaths(root,root,Path.Combine(root,"UserMusic"));
        string install=Path.Combine(root,"steamapps","common","North");
        string album=Path.Combine(root,"steamapps","music","North Soundtrack");
        string extra=Path.Combine(root,"ExtraMetadata","games",first.ToString("D"));
        string personal=Path.Combine(root,"Music");
        string ost=Path.Combine(install,"OST");
        foreach(string dir in new[]{album,extra,personal,ost})Directory.CreateDirectory(dir);
        try{
            CheckMusic(paths.Resolve(first,@"\\invalid\game")==null,"ignore nonlocal path");
            File.WriteAllBytes(Path.Combine(album,"01.wav"),source);
            CheckMusic(paths.Resolve(first,install)==Path.Combine(album,"01.wav"),"steam album");
            File.WriteAllBytes(Path.Combine(ost,"theme.wav"),source);
            CheckMusic(paths.Resolve(first,install)==Path.Combine(ost,"theme.wav"),"game soundtrack");
            var track=Path.Combine(extra,"Music.wav");
            File.WriteAllBytes(track,source);
            CheckMusic(paths.Resolve(first,install)==track,"metadata override");
            string custom=Path.Combine(personal,first+".wav");
            File.WriteAllBytes(custom,source);
            CheckMusic(paths.Resolve(first,install)==custom&&paths.Resolve(second,null)==null,"game isolation");
            string ambient=custom;
            string d=Path.Combine(root,"epic","North","content","OST","Disc 01");
            Directory.CreateDirectory(d);
            File.WriteAllBytes(Path.Combine(d,"02 Ending.wav"),source);
            File.WriteAllBytes(Path.Combine(d,"01 Overture.wav"),source);
            File.WriteAllBytes(Path.Combine(d,"03 Main Theme.wav"),source);
            File.WriteAllBytes(Path.Combine(d,"04 SFX.wav"),source);
            var discovered=paths.Tracks(new Album118(second,"North: Definitive Edition",Path.Combine(root,"epic","North")));
            CheckMusic(discovered.Length==3&&MusicPaths.Pretty(discovered[0])=="Main Theme","nested OST skips effects and ranks main theme");
            var alt=new MusicPaths(root,root,null,()=>new[]{Path.GetDirectoryName(album)});
            CheckMusic(alt.Tracks(new Album118(second,"North 2",null,true)).Length==0,"no sequel cross-match");
            CheckMusic(alt.Tracks(new Album118(second,"North",null,true)).Length==1,"separate Steam music library");
            CheckMusic(alt.Tracks(new Album118(second,"South",Path.Combine(root,"epic","North"))).Length==0,"shared emulator directory");
            var clip=MenuClip118.FileFor(root,second);
            MenuClip118.Save(paths,second,source);
            CheckMusic(paths.Personal(second)==clip&&MenuClip118.IsClip(root,second,clip)&&paths.Personal(first)==null,"local clip linked to one game");
            MenuClip118.Save(paths,second,source);
            CheckMusic(File.Exists(clip),"replace approved clip");
            var fake=new MusicFixture{BackgroundVolume=.12f};
            var deck=new MusicDeck(fake,fake,paths);
            deck.Start();
            CheckMusic(fake.Actual==0&&!deck.Muted,"native channel suppression");
            deck.CheckSelection(new Game("North"){Id=first},new Game("South"){Id=second},new Game("Missing"){Id=Guid.NewGuid()});
            deck.Select(new Game("Test"){Id=first});deck.Pause(true);
            deck.Playing(first,true);deck.Playing(first,true);deck.Playing(first,false);
            deck.Toggle();CheckMusic(deck.Muted&&File.Exists(Path.Combine(root,"music-muted.flag")),"mute");
            deck.Toggle();CheckMusic(!deck.Muted&&!File.Exists(Path.Combine(root,"music-muted.flag")),"restore");
            deck.Close();CheckMusic(fake.Actual==fake.BackgroundVolume,"native volume restored");
            fake.IsMusicMuted=true;
            deck=new MusicDeck(fake,fake,paths);deck.Start();deck.Close();
            CheckMusic(fake.Actual==0,"preserve Playnite mute");
            paths.Assign(first,Path.Combine(album,"01.wav"));
            CheckMusic(paths.Resolve(first,install)==Path.Combine(album,"01.wav"),"override choice");
            paths.Assign(first,null);
            CheckMusic(paths.Personal(first)==null&&!MusicPaths.AllowedTrack(Path.Combine(album,"bad.cmd")),"restore choice");
            var player=new MediaPlayer{Volume=0};
            var frame=new DispatcherFrame();
            var timeout=new DispatcherTimer{Interval=TimeSpan.FromSeconds(6)};
            bool opened=false;
            timeout.Tick+=delegate{frame.Continue=false;};
            player.MediaOpened+=delegate{opened=player.NaturalDuration.HasTimeSpan;frame.Continue=false;};
            player.MediaFailed+=delegate{frame.Continue=false;};
            player.Open(new Uri(ambient));
            timeout.Start();Dispatcher.PushFrame(frame);timeout.Stop();player.Close();
            CheckMusic(opened,"WPF decode");
            Console.WriteLine("PASS music · albums, selection, continuous Orbit fallback, menu capture safeguards, WAV, WPF decode and application mute");
        }finally{
            if(Path.GetDirectoryName(root)==Path.GetTempPath().TrimEnd('\\')&&Path.GetFileName(root).StartsWith("Luma-MusicTest-"))
                Directory.Delete(root,true);
        }
    }
}
