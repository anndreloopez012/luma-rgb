// These tests use in-memory textures and samples. No audio output or RGB writes.
using System;
using System.IO;
using System.Runtime.Serialization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
public sealed partial class LumaCollections
{
    static void ExpectOrbit(bool value,string message){if(!value)throw new Exception("Orbit: "+message);}
    [STAThread]
    static void Main(string[] args){
        var app=new Application();
        var owner=(LumaCollections)FormatterServices.GetUninitializedObject(typeof(LumaCollections));
        owner.skies120=new ImageSource[]{ReadCosmos(),null,null};
        for(int n=0;n<3;n++){
            owner.skyBits120=n;owner.ApplySky120();
            var image=(BitmapSource)owner.skies120[n];
            ExpectOrbit(image!=null&&image.IsFrozen&&image.PixelWidth>1500&&image.PixelHeight>600,"panorama");
            ExpectOrbit(ReferenceEquals(app.Resources["LumaCosmos"],image)&&
                String.Equals(app.Resources["LumaScene120"],n.ToString()),"dynamic selection");
            var intro=new BootScene(owner);
            intro.Build();
            owner.ApplySky120();
            ExpectOrbit(ReferenceEquals(owner.skies120[n],image),"cached");
            if(args.Length==1){
                var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(image));
                using(var file=File.Create(Path.Combine(args[0],"scene"+n+".png")))png.Save(file);
            }
        }
        ExpectOrbit(Orbit120.Check(-1)==0&&Orbit120.Check(3)==0&&Orbit120.Check(26)==0&&Orbit120.Check(14)==14,"settings");
        var volume=new{InterfaceVolume=.44,BackgroundVolume=.25};
        ExpectOrbit(ChimeLevel120(volume,false,4)==.44&&ChimeLevel120(volume,true,0)==0&&
            ChimeLevel120(volume,false,8)==0&&ChimeLevel120(new{BackgroundVolume=0,InterfaceVolume=.32},false,0)==0&&
            ChimeLevel120(new{InterfaceVolume=1,BackgroundVolume=1,IsSoundMuted=true},false,0)==0,"mute");
        byte[] cue=Chime120(1);
        int peak=0;
        for(int pos=44;pos<cue.Length;pos+=2)peak=Math.Max(peak,Math.Abs((int)BitConverter.ToInt16(cue,pos)));
        ExpectOrbit(BitConverter.ToInt32(cue,4)==cue.Length-8&&BitConverter.ToInt32(cue,40)==cue.Length-44&&
            peak>2500&&peak<31000&&BitConverter.ToInt16(cue,cue.Length-2)==0,"cue PCM");
        Console.WriteLine("PASS three cinematic scenes, cue and silence");
    }
}
