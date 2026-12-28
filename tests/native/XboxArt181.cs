using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Entry=NativeLibrary159.Entry;
using Keys=System.Windows.Forms.Keys;

// Isolated fixture only. The caller supplies the public package family,
// never an account, installed app list, local archive, token, URL or password.
internal static partial class NativeStores160 {
    internal static Entry PosterFixture181(string family){
        if(!WindowsId(family))throw new InvalidDataException("Invalid test product");
        var row=new Title("Xbox",family,"Demo");
        var sample=new ImageIndex("",new string[0],"",null,true);
        sample.entries.Add(row.Key,row);imageIndex=sample;
        return Card(row,Poster+row.Key,Scene+row.Key);
    }
}

internal sealed partial class ClassicStore {
    static void AssertPoster181(bool ok,string why){
        if(!ok)throw new InvalidOperationException("Xbox poster test: "+why);
    }
    static void WaitForPoster181(Func<bool> done){
        var frame=new DispatcherFrame();
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(25)};
        var clock=System.Diagnostics.Stopwatch.StartNew();
        timer.Tick+=delegate{if(done()||clock.Elapsed.TotalSeconds>14)frame.Continue=false;};
        timer.Start();
        try{Dispatcher.PushFrame(frame);}finally{timer.Stop();}
        AssertPoster181(done(),"timed out waiting for the product or poster");
    }
    static void PublicPoster181(Entry game){
        int callbacks=0,opened=0;
        var store=new ClassicStore(new Grid(),(entry,action)=>opened++,()=>{},false);
        store.PosterSaved181=(entry,image)=>{if(entry==game&&image!=null)callbacks++;};
        try{
            store.Open(game,new[]{game});
            WaitForPoster181(()=>store.posterAvailable181);
            AssertPoster181(callbacks==0&&ClassicArt.Thumbnail(game)==null,"no implicit download on store visit");
            store.Input(Keys.End);
            AssertPoster181(store.options[store.cursor].title=="Guardar portada de Xbox","dedicated action");
            store.Input(Keys.Enter);store.Input(Keys.Enter);
            WaitForPoster181(()=>!store.posterBusy181);
            AssertPoster181(store.posterSaved181&&callbacks==1&&opened==0,"exactly one save, no client launch");
            store.Input(Keys.Enter);
            AssertPoster181(callbacks==1&&opened==0,"completed action inert");
        }finally{store.Close();}
    }
    static void OfflinePoster181(Entry game){
        var bitmap=BitmapSource.Create(200,300,96,96,PixelFormats.Bgr24,null,new byte[180000],600);
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bitmap));
        using(var buffer=new MemoryStream()){
            png.Save(buffer);
            var bytes=ClassicStoreData.PosterJpeg181(buffer.ToArray());
            bool cancelled=false;
            try{NativeStores160.CachePoster181(game,bytes,new CancellationToken(true));}
            catch(OperationCanceledException){cancelled=true;}
            AssertPoster181(cancelled&&ClassicArt.Thumbnail(game)==null,"cancel before writing");
            AssertPoster181(NativeStores160.CachePoster181(game,bytes,CancellationToken.None)!=null,"save generated artwork");
        }
    }
    [STAThread] static int Main(string[] args){
        if(args.Length<2||args.Length>5||!(new[]{"--offline","--public-catalog","--restart"}).Contains(args[0]))return 2;
        if(!System.Text.RegularExpressions.Regex.IsMatch(new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory).Name,@"\Axbox-art-[0-9a-f]{32}\z"))return 2;
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        Check();
        foreach(var family in args.Skip(1)){
            var game=NativeStores160.PosterFixture181(family);
            if(args[0]=="--offline")OfflinePoster181(game);
            if(args[0]=="--public-catalog")PublicPoster181(game);
            var path=NativeStores160.ResolveImage(game.cover);
            AssertPoster181(NativeLibrary159.LocalFile(path,4<<20)&&Path.GetFileName(path)==game.id+".jpg","bounded cache for exact identity");
            var thumb=ClassicArt.Thumbnail(game) as BitmapSource;
            AssertPoster181(thumb!=null&&thumb.PixelWidth<=320&&thumb.PixelHeight<=480&&ClassicArt.Get(game,"cover")!=null,"cold and warm decoding");
            var bytes=File.ReadAllBytes(path);
            AssertPoster181(NativeStores160.CachePoster181(game,bytes,CancellationToken.None)==null,"existing poster protected");
            Console.WriteLine("PASS Xbox poster {0} {1}x{2}",args[0],thumb.PixelWidth,thumb.PixelHeight);
        }
        return 0;
    }
}
