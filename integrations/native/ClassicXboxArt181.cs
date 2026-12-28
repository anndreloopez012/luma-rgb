using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Entry=NativeLibrary159.Entry;
using Offer=ClassicStoreData.StoreInfo;
using ProductDocument=System.Collections.Generic.Dictionary<string,object>;

internal static partial class ClassicStoreData {
    const string PosterMime181="image/jpeg, image/png";
    const int MaxPoster181=4*1024*1024;
    internal static bool PosterType181(string type){
        var value=(type??"").Split(';')[0].Trim();
        return String.Equals(value,"image/jpeg",StringComparison.OrdinalIgnoreCase)||
            String.Equals(value,"image/png",StringComparison.OrdinalIgnoreCase);
    }
    // Keep only an opaque Microsoft image ID in the in-memory price cache.
    // Never follow URLs, query strings or redirect targets supplied by a catalog.
    internal static string PosterId181(string url){
        if(!ShopPattern(url,@"(?:https:)?//store-images\.s-microsoft\.com/image/apps\.[a-zA-Z0-9_-]{1,100}(?:\.[a-zA-Z0-9_-]{1,100}){1,8}"))return "";
        return url.Substring(url.LastIndexOf('/')+1);
    }
    internal static string PosterFromProduct181(Offer offer,ProductDocument document){
        if(offer==null||offer.Store!="Xbox"||offer.Region==""||document==null)return "";
        var product=NativeStores160.Identify(document,offer.Key,offer.Region);
        if(product==null||offer.Url!=XboxProduct+product.id)return "";
        var products=ShopArray(document,"Products");
        if(products.Length!=1)return "";
        foreach(var locale in ShopArray(products[0],"LocalizedProperties")){
            foreach(var image in ShopArray(locale,"Images")){
                if(ShopText(image,"ImagePurpose")!="Poster")continue;
                string id=PosterId181(ShopText(image,"Uri"));
                if(id!="")return id;
            }
        }
        return "";
    }
    // Decode just one bounded portrait. Re-encode pixels without retaining
    // metadata, remote URLs or bytes appended after the original image.
    internal static byte[] PosterJpeg181(byte[] data){
        if(data==null||data.Length<32||data.Length>MaxPoster181)return null;
        bool jpeg=data[0]==255&&data[1]==216&&data[2]==255&&data[data.Length-2]==255&&data[data.Length-1]==217;
        if(!jpeg&&!NativeStores160.EmbeddedPng160(data))return null;
        try{
            using(var input=new MemoryStream(data,false))
            using(var output=new MemoryStream()){
                var decoder=BitmapDecoder.Create(input,BitmapCreateOptions.DelayCreation|BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.None);
                if(decoder.Frames.Count!=1||!(jpeg?decoder is JpegBitmapDecoder:decoder is PngBitmapDecoder))return null;
                var frame=decoder.Frames[0];
                int w=frame.PixelWidth,h=frame.PixelHeight;
                if(w<160||w>1600||h<200||h>2400||w*2<h||w>=h)return null;
                var rgb=new FormatConvertedBitmap(frame,PixelFormats.Bgr24,null,0);
                var encoder=new JpegBitmapEncoder{QualityLevel=94};
                encoder.Frames.Add(BitmapFrame.Create(rgb));
                encoder.Save(output);
                return output.Length>0&&output.Length<=MaxPoster181?output.ToArray():null;
            }
        }catch(Exception){return null;}
    }
    internal static string PosterRequest181(Entry game,Offer offer){
        if(!NativeStores160.IsRemote(game)||game.source!="Xbox"||offer==null||offer.Store!="Xbox"||
            offer.Expires<=DateTime.UtcNow||String.IsNullOrEmpty(offer.XboxPoster181)||game.id!=NativeStores160.KeyOf("Xbox",game.token)||
            game.id==""||game.id!=NativeStores160.KeyOf("Xbox",offer.Key))return "";
        string url="https://store-images.s-microsoft.com/image/"+offer.XboxPoster181;
        return PosterId181(url)==offer.XboxPoster181?url+"?w=600&h=900":"";
    }
    internal static async Task<ImageSource> FetchPoster181(Entry game,Offer offer,CancellationToken cancel){
        string url=PosterRequest181(game,offer);
        if(url==""||ClassicArt.Thumbnail(game)!=null)return null;
        var raw=await PublicBytes(url,MaxPoster181,PosterMime181,cancel).ConfigureAwait(false);
        cancel.ThrowIfCancellationRequested();
        var bytes=PosterJpeg181(raw);
        if(bytes==null||PosterRequest181(game,offer)!=url)return null;
        return NativeStores160.CachePoster181(game,bytes,cancel);
    }
}

internal static partial class NativeStores160 {
    internal static ImageSource CachePoster181(Entry game,byte[] bytes,CancellationToken cancel){
        if(!IsRemote(game)||game.source!="Xbox"||game.id==""||game.id!=KeyOf("Xbox",game.token)||
            game.cover!=Poster+game.id||bytes==null||bytes.Length<32||bytes.Length>4<<20)return null;
        cancel.ThrowIfCancellationRequested();
        if(!Ensure(Path.GetDirectoryName(home))||!Ensure(home)||!Ensure(art))return null;
        string path=CoverPath(new Title("Xbox",game.token,game.name));
        if(File.Exists(path))return null;
        string tmp=Path.Combine(art,Guid.NewGuid().ToString("N")+".tmp");
        try{
            using(var stream=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write))stream.Write(bytes,0,bytes.Length);
            var thumb=ClassicArt.Read(tmp,"thumbnail");
            if(thumb==null)return null;
            cancel.ThrowIfCancellationRequested();
            File.Move(tmp,path);
            return thumb;
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
}

internal sealed partial class ClassicStore {
    internal Action<Entry,ImageSource> PosterSaved181;
    bool posterAvailable181,posterBusy181,posterSaved181;
    async void SavePoster181(){
        if(test||!Active||tab!=0||pending==null||!posterAvailable181||posterBusy181||posterSaved181)return;
        var entry=game;var offer=current;var cancel=pending.Token;
        if(ClassicStoreData.PosterRequest181(entry,offer)==""){hint.Text="Actualiza con Y para verificar la portada.";return;}
        posterBusy181=true;
        hint.Text="Descargando la portada de Microsoft…";
        ImageSource image=null;
        try{image=await Task.Run(()=>ClassicStoreData.FetchPoster181(entry,offer,cancel),cancel);}
        catch(OperationCanceledException){}
        catch(Exception){}
        if(image!=null&&PosterSaved181!=null)PosterSaved181(entry,image);
        if(cancel.IsCancellationRequested||!Active||entry!=game||current!=offer)return;
        posterBusy181=false;
        if(image==null){hint.Text="No se pudo guardar la portada. Actualiza con Y o vuelve a intentarlo.";return;}
        posterSaved181=true;
        int index=cursor;Overview();Select(index);
        hint.Text="Portada guardada en esta PC. Pulsa B para volver.";
    }
}
