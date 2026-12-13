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
    }
    static void CheckMusic(bool ok,string message){if(!ok)throw new Exception("Music: "+message);}
    [STAThread] public static void Main()
    {
        var app=new Application();
        string root=Path.Combine(Path.GetTempPath(),"Luma-MusicTest-"+Guid.NewGuid().ToString("N"));
        var first=new Guid("af668250-451d-4df3-9fd1-4aa5b656c593");
        var second=new Guid("72d39d19-b42b-4556-ac9c-ecaef50e4c23");
        var clock=System.Diagnostics.Stopwatch.StartNew();
        var source=OriginalScore.Render(first);
        var ms=clock.ElapsedMilliseconds;
        CheckMusic(source.SequenceEqual(OriginalScore.Render(first))&&!source.SequenceEqual(OriginalScore.Render(second)),"seed");
        CheckMusic(BitConverter.ToInt32(source,0)==0x46464952&&BitConverter.ToInt32(source,40)==source.Length-44,"wav");
        CheckMusic(source.Length>840000&&source.Length<1200000,"duration");
        long energy=0;int peak=0;
        for(int n=44;n<source.Length;n+=2){
            int value=BitConverter.ToInt16(source,n);peak=Math.Max(peak,Math.Abs(value));energy+=value*value;
        }
        CheckMusic(peak<32000&&energy/source.Length>500000,"audio level");
        var paths=new MusicPaths(root,root);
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
            string ambient=OriginalScore.Save(Path.Combine(root,"Ambient"),first);
            CheckMusic(File.ReadAllBytes(ambient).SequenceEqual(source),"cache output");
            var fake=new MusicFixture{BackgroundVolume=.12f};
            var deck=new MusicDeck(fake,fake,paths);
            deck.Start();
            CheckMusic(fake.Actual==0&&!deck.Muted,"native channel suppression");
            deck.Select(new Game("Test"){Id=first});deck.Pause(true);
            deck.Playing(first,true);deck.Playing(first,true);deck.Playing(first,false);
            deck.Toggle();CheckMusic(deck.Muted&&File.Exists(Path.Combine(root,"music-muted.flag")),"mute");
            deck.Toggle();CheckMusic(!deck.Muted&&!File.Exists(Path.Combine(root,"music-muted.flag")),"restore");
            deck.Close();CheckMusic(fake.Actual==fake.BackgroundVolume,"native volume restored");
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
            Console.WriteLine("PASS music · local OST, overrides, deterministic PCM, WPF decode, mute and restore, "+ms+" ms");
        }finally{
            if(Path.GetDirectoryName(root)==Path.GetTempPath().TrimEnd('\\')&&Path.GetFileName(root).StartsWith("Luma-MusicTest-"))
                Directory.Delete(root,true);
        }
    }
}
