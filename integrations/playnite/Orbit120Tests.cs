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
        var texture=System.Threading.Tasks.Task.Run((Func<BitmapSource>)Accretion151.Bake).Result;
        ExpectOrbit(texture.IsFrozen&&texture.PixelWidth==768,"shared plasma");
        byte[] rgba=new byte[768*768*4];texture.CopyPixels(rgba,768*4,0);
        int visible=0;
        for(int i=0;i<rgba.Length;i+=4){
            if(rgba[i+3]>16)visible++;
            if(rgba[i]>rgba[i+3]||rgba[i+1]>rgba[i+3]||rgba[i+2]>rgba[i+3])throw new Exception("Premultiplied plasma");
        }
        ExpectOrbit(visible>50000&&rgba[(384*768+384)*4+3]==0,"dark centre and visible arcs");
        owner.plasma151=texture;
        if(args.Length==1){
            var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(texture));
            using(var file=File.Create(Path.Combine(args[0],"plasma.png")))png.Save(file);
        }
        for(int n=0;n<3;n++){
            owner.skyBits120=n;owner.ApplySky120();
            var image=(BitmapSource)owner.skies120[n];
            ExpectOrbit(image!=null&&image.IsFrozen&&image.PixelWidth>1500&&image.PixelHeight>600,"panorama");
            ExpectOrbit(ReferenceEquals(app.Resources["LumaCosmos"],image)&&
                String.Equals(app.Resources["LumaScene120"],n.ToString()),"dynamic selection");
            var intro=new BootScene(owner);
            intro.Build();
            if(n==0){
                intro.layer.Measure(new Size(1536,864));intro.layer.Arrange(new Rect(0,0,1536,864));intro.layer.UpdateLayout();
                intro.story.Begin(intro.layer,true);
                foreach(int ms in new[]{345,960,1410}){
                    intro.story.SeekAlignedToLastTick(intro.layer,TimeSpan.FromMilliseconds(ms),System.Windows.Media.Animation.TimeSeekOrigin.BeginTime);
                    if(args.Length!=1)continue;
                    var imageAt=new RenderTargetBitmap(1536,864,96,96,PixelFormats.Pbgra32);
                    imageAt.Render(intro.layer);
                    var shot=new PngBitmapEncoder();shot.Frames.Add(BitmapFrame.Create(imageAt));
                    using(var file=File.Create(Path.Combine(args[0],"boot"+ms+".png")))shot.Save(file);
                }
                intro.story.Remove(intro.layer);
            }
            owner.ApplySky120();
            ExpectOrbit(ReferenceEquals(owner.skies120[n],image),"cached");
            if(args.Length==1){
                var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(image));
                using(var file=File.Create(Path.Combine(args[0],"scene"+n+".png")))png.Save(file);
            }
        }
        ExpectOrbit(Orbit120.Check(-1)==0&&Orbit120.Check(3)==0&&Orbit120.Check(26)==0&&Orbit120.Check(14)==14,"settings");
        ExpectOrbit(Valid155(-2)==-1&&Valid155(12)==12&&Valid155(13)==-1,"persisted choice bounds");
        ExpectOrbit(DeepSpace155.Names.Length==SceneCount155&&DeepSpace155.Texts.Length==SceneCount155,"descriptions");
        var visited=new System.Collections.Generic.HashSet<int>();
        int scene=-1;
        for(int i=0;i<SceneCount155;i++){
            scene=Following155(scene);
            ExpectOrbit(visited.Add(scene)&&scene>=0&&scene<SceneCount155,"cycle order");
            int n=scene;
            var frame=System.Threading.Tasks.Task.Run(()=>DeepSpace155.Render(n)).Result;
            ExpectOrbit(frame.Length==3&&Array.TrueForAll(frame,layer=>layer.IsFrozen&&layer.Format==PixelFormats.Pbgra32&&
                layer.PixelWidth>1500&&layer.PixelHeight>600),"frozen depth planes");
            owner.motion155=true;owner.Show155(new SpaceFrame155(scene,frame));
            string slot=owner.bank155;
            ExpectOrbit(slot==(i%2==0?"B":"A")&&ReferenceEquals(frame[2],app.Resources["LumaDepth155"+slot+"2"]),"bank swap");
            Release155(slot=="A"?"B":"A");
            ExpectOrbit(!app.Resources.Contains("LumaDepth155"+(slot=="A"?"B":"A")+"2"),"release old planes");
            owner.UpdateMotion155(false);
            ExpectOrbit(Object.Equals(app.Resources["LumaMove155"],"off")&&Object.Equals(app.Resources["LumaScene120"],"still"),"motion paused");
            owner.UpdateMotion155(true);
            ExpectOrbit(Object.Equals(app.Resources["LumaMove155"],"on")&&Object.Equals(app.Resources["LumaScene120"],"deep"),"motion active");
            if(args.Length==1&&i<2){
                for(int layer=0;layer<3;layer++){
                    var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(frame[layer]));
                    using(var file=File.Create(Path.Combine(args[0],"deep"+slot+layer+".png")))png.Save(file);
                }
            }
        }
        ExpectOrbit(Following155(scene)==Following155(-1),"cycle wraps");
        owner.StopSky155();
        ExpectOrbit(owner.current155==null&&owner.next155==null&&!app.Resources.Contains("LumaDepth155A0")&&
            !app.Resources.Contains("LumaLayer155B")&&!app.Resources.Contains("LumaFade155"),"clear scene resources on shutdown");
        var volume=new{InterfaceVolume=.44,BackgroundVolume=.25};
        ExpectOrbit(ChimeLevel120(volume,false,4)==.44&&ChimeLevel120(volume,true,0)==0&&
            ChimeLevel120(volume,false,8)==0&&ChimeLevel120(new{BackgroundVolume=0,InterfaceVolume=.32},false,0)==0&&
            ChimeLevel120(new{InterfaceVolume=1,BackgroundVolume=1,IsSoundMuted=true},false,0)==0,"mute");
        byte[] cue=Chime120(1);
        int peak=0;
        for(int pos=44;pos<cue.Length;pos+=2)peak=Math.Max(peak,Math.Abs((int)BitConverter.ToInt16(cue,pos)));
        ExpectOrbit(BitConverter.ToInt32(cue,4)==cue.Length-8&&BitConverter.ToInt32(cue,40)==cue.Length-44&&
            peak>2500&&peak<31000&&BitConverter.ToInt16(cue,cue.Length-2)==0,"cue PCM");
        Console.WriteLine("PASS ten deep scenes, double-buffering, motion, three classic skies, cue and silence");
    }
}
