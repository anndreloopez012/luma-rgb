using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Catalog=NativeLibrary159;
using Game=NativeLibrary159.Entry;
using JsonMap=System.Collections.Generic.Dictionary<string,object>;

// Called on a worker. Only read bounded local files, never URLs supplied by
// metadata. Every returned surface is detached from the stream and frozen.
internal static class ClassicArt {
    const int Budget=48*1024*1024;
    sealed class Surface {
        internal string key;
        internal BitmapSource image;
        internal int bytes;
    }
    static readonly object Gate=new object();
    static readonly Dictionary<string,LinkedListNode<Surface>> Cache=new Dictionary<string,LinkedListNode<Surface>>(StringComparer.OrdinalIgnoreCase);
    static readonly LinkedList<Surface> Order=new LinkedList<Surface>();
    static readonly ConditionalWeakTable<ImageSource,DropShadowEffect> Contrast=new ConditionalWeakTable<ImageSource,DropShadowEffect>();
    static int retained;
    internal static DropShadowEffect LogoShadow(ImageSource image){
        DropShadowEffect value;
        return image!=null&&Contrast.TryGetValue(image,out value)?value:null;
    }

    // The classic carousel and grid use 320 px thumbnails. Keep full-size
    // surfaces separate in the LRU for details, music and launch artwork.
    internal static ImageSource Thumbnail(Game game){return Get(game,"cover",true);}
    internal static ImageSource Get(Game game,string kind){return Get(game,kind,false);}
    static ImageSource Get(Game game,string kind,bool small){
        if(game==null||(kind!="logo"&&kind!="cover"&&kind!="background"))return null;
        try{
            foreach(var candidate in Files(game,kind)){
                try{
                    var image=Read(candidate,small?"thumbnail":kind);
                    if(image!=null){
                        if(kind=="cover"&&game.source=="Steam"&&game.id=="utility_"+game.token&&candidate==game.cover)
                            return UtilityPoster181(image);
                        return image;
                    }
                }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
                catch(NotSupportedException){}catch(InvalidOperationException){}catch(System.Runtime.InteropServices.COMException){}
                catch(FormatException){}catch(OverflowException){}
            }
        }catch{}
        return null;
    }

    // Keep the complete, branded landscape header inside a portrait card.
    // The cache belongs to the source surface. No extra files or UI thread.
    static readonly ConditionalWeakTable<BitmapSource,BitmapSource> utility181=new ConditionalWeakTable<BitmapSource,BitmapSource>();
    internal static BitmapSource UtilityPoster181(BitmapSource image){
        if(image==null||image.PixelWidth<=image.PixelHeight||image.PixelWidth>480)return image;
        return utility181.GetValue(image,src=>{
            int w=src.PixelWidth,h=src.PixelHeight,canvas=w*13/10,top=(canvas-h)/2,stride=4*w;
            var pixels=new byte[stride*canvas];
            var rgb=new FormatConvertedBitmap(src,PixelFormats.Bgra32,null,0);
            rgb.CopyPixels(pixels,stride,stride*top);
            for(int y=0;y<canvas;y++){
                if(y>=top&&y<top+h)continue;
                int edge=y<top?top:top+h-1;
                double t=Math.Abs(y-edge)/(double)Math.Max(1,y<top?top:canvas-top-h);
                t=t*t*(3-2*t);
                for(int x=0;x<w;x++){
                    int from=edge*stride+x*4,to=y*stride+x*4;
                    pixels[to]=(byte)(pixels[from]*(1-t)+35*t);
                    pixels[to+1]=(byte)(pixels[from+1]*(1-t)+21*t);
                    pixels[to+2]=(byte)(pixels[from+2]*(1-t)+11*t);
                    pixels[to+3]=255;
                }
            }
            var result=BitmapSource.Create(w,canvas,96,96,PixelFormats.Bgra32,null,pixels,stride);
            result.Freeze();
            return result;
        });
    }

    static IEnumerable<string> Files(Game game,string kind){
        // User-supplied per-game art is optional. An installation directory is
        // never inferred from a display name, and ROM folders are not shared.
        var pictures=Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        if(Catalog.SafeProduct(game.id)&&!String.IsNullOrEmpty(pictures)){
            string own=Path.Combine(pictures,"Luma",game.id);
            if(Catalog.LocalFolder(own))foreach(var file in Sidecars(own,kind))yield return file;
        }
        if(kind=="cover"){
            var archived=ClassicArchive.Art(game);
            if(!String.IsNullOrEmpty(archived))yield return archived;
        }
        if(kind=="background"){
            var background=CatalogTransfer181.Background187(game);
            if(background!="")yield return background;
        }
        string root=game.root;
        if(game.source=="Local"&&Catalog.LocalFile(game.file,4L<<30))root=Path.GetDirectoryName(game.file);
        if(kind=="logo"){
            if(game.source=="Steam")foreach(var file in Steam(game.token,true))yield return file;
            if(game.source=="Epic"){
                var path=EpicLogo(game.token);
                if(!String.IsNullOrEmpty(path))yield return path;
            }
        }else{
            // Store cards use opaque image references. Resolve on demand rather
            // than indexing or decoding the user's entire collection at startup.
            string resolved=NativeStores160.ResolveImage(kind=="cover"?game.cover:game.background);
            if(!String.IsNullOrEmpty(resolved))yield return resolved;
            if(kind=="background"&&game.source=="Steam")
                foreach(var file in Steam(game.token,false))yield return file;
        }
        if(!String.IsNullOrEmpty(root)&&root.Length>3&&Catalog.LocalFolder(root))
            foreach(var file in Sidecars(root,kind))yield return file;
    }

    static IEnumerable<string> Sidecars(string directory,string kind){
        string[] names=kind=="logo"?new[]{"logo","library_logo","clearlogo"}:
            kind=="background"?new[]{"background","library_hero","hero"}:new[]{"cover","library_600x900","poster"};
        foreach(string name in names)foreach(var extension in new[]{".png",".jpg",".webp",".jpeg"}){
            if(kind=="logo"&&(extension==".jpg"||extension==".jpeg"))continue;
            string file=Path.Combine(directory,name+extension);
            if(File.Exists(file))yield return file;
        }
    }

    static IEnumerable<string> Steam(string app,bool logo){
        uint value;
        if(app==null||app.Length>10||!UInt32.TryParse(app,out value)||value==0||
            !String.Equals(value.ToString(System.Globalization.CultureInfo.InvariantCulture),app,StringComparison.Ordinal))yield break;
        string home=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath","") as string;
        if(String.IsNullOrEmpty(home))yield break;
        string cache=Path.Combine(home.Replace('/','\\'),@"appcache\librarycache");
        if(!Catalog.LocalFolder(cache))yield break;
        foreach(string f in SteamCandidates(cache,app,logo))yield return f;
    }

    internal static IEnumerable<string> SteamCandidates(string cache,string app,bool logo){
        if(!Regex.IsMatch(app??"",@"\A[1-9][0-9]{0,9}\z")||!Catalog.LocalFolder(cache))yield break;
        string folder=Path.Combine(cache,app);
        var names=logo?new[]{"logo","library_logo"}:new[]{"library_hero"};
        var list=new List<string>();
        if(Catalog.LocalFolder(folder)){
            var hashes=Directory.EnumerateDirectories(folder).Take(64)
                .Where(d=>Regex.IsMatch(Path.GetFileName(d),@"\A[a-f0-9A-F]{32,64}\z")&&Catalog.LocalFolder(d))
                .OrderByDescending(Directory.GetLastWriteTimeUtc);
            foreach(var d in hashes.Concat(new[]{folder})){
                foreach(string f in Directory.EnumerateFiles(d).Take(128)){
                    string leaf=Path.GetFileName(f);
                    if(Regex.IsMatch(leaf,logo?
                        @"\A(?:library_)?logo(?:_[a-z0-9-]{2,22})?\.(png|webp)\z":
                        @"\Alibrary_hero(?:_(?!blur)[a-z0-9-]{2,22})?\.(jpe?g|png|webp)\z",
                        RegexOptions.IgnoreCase|RegexOptions.CultureInvariant))list.Add(f);
                }
            }
        }
        foreach(var file in list.OrderBy(f=>{
            string stem=Path.GetFileNameWithoutExtension(f).ToLowerInvariant();
            return stem.EndsWith("_latam")?0:stem.EndsWith("_spanish")?1:names.Contains(stem)?2:3;
        }))yield return file;
        foreach(string name in names)foreach(string suffix in new[]{"_spanish","","_english"}){
            string file=Path.Combine(cache,app+"_"+name+suffix+(logo?".png":".jpg"));
            if(File.Exists(file))yield return file;
        }
    }

    // Epic's public product cache (no account data). Match exactly one
    // release and use only an indexed, hex-named local logo if it exists.
    static readonly object EpicGate=new object();
    static Dictionary<string,string> epicLogos;
    static long epicRevision;
    static string epicFolder;
    static string EpicLogo(string token){
        if(!Catalog.SafeProduct(token))return null;
        try{
            string root=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Epic Games\EpicGamesLauncher","AppDataPath","") as string;
            if(!Catalog.LocalFolder(root))root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"com.epicgames.eglv2");
            string file=Path.Combine(root,@"cache\prod\catalog-cache.json");
            if(!Catalog.LocalFile(file,24<<20))return null;
            long stamp=File.GetLastWriteTimeUtc(file).Ticks;
            lock(EpicGate){
                if(root!=epicFolder||stamp!=epicRevision||epicLogos==null){
                    var names=new Dictionary<string,string>(StringComparer.Ordinal);
                    var json=new JavaScriptSerializer{MaxJsonLength=24<<20,RecursionLimit=32};
                    var items=json.Deserialize<JsonMap>(File.ReadAllText(file))["items"] as JsonMap;
                    foreach(var pair in items.Take(20000)){
                        var row=pair.Value as JsonMap;object raw;
                        if(row==null||!row.TryGetValue("item",out raw))continue;
                        var product=raw as JsonMap;
                        if(Value(product,"id")!=pair.Key)continue;
                        var image=Children(product,"keyImages").FirstOrDefault(r=>Value(r,"type")=="DieselGameBoxLogo");
                        var md5=Value(image,"md5");
                        if(!Regex.IsMatch(md5,@"\A[a-fA-F0-9]{32}\z"))continue;
                        string path=Path.Combine(root,"images",md5.ToLowerInvariant()+".jpg");
                        foreach(var release in Children(product,"releaseInfo")){
                            string id=Value(release,"appId");
                            if(Catalog.SafeProduct(id))names[id]=names.ContainsKey(id)&&names[id]!=path?"":path;
                        }
                    }
                    epicLogos=names;epicRevision=stamp;epicFolder=root;
                }
                string result;
                return epicLogos.TryGetValue(token,out result)?result:null;
            }
        }catch{return null;}
    }
    static string Value(JsonMap data,string field){
        object value;return data!=null&&data.TryGetValue(field,out value)?value as string??"":"";
    }
    static IEnumerable<JsonMap> Children(JsonMap data,string key){
        object value;
        return data!=null&&data.TryGetValue(key,out value)&&value is IList?
            ((IList)value).OfType<JsonMap>().Take(128):Enumerable.Empty<JsonMap>();
    }

    internal static BitmapSource Read(string path,string kind){
        if(!Catalog.LocalFile(path,24<<20))return null;
        var file=new FileInfo(path);
        string key=kind+"|"+path+"|"+file.Length+"|"+file.LastWriteTimeUtc.Ticks;
        lock(Gate){
            LinkedListNode<Surface> hit;
            if(Cache.TryGetValue(key,out hit)){
                Order.Remove(hit);Order.AddFirst(hit);return hit.Value.image;
            }
        }
        BitmapSource bitmap;
        using(var input=file.Open(FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
            if(input.Length<16||input.Length>24<<20)return null;
            var h=new byte[12];
            if(input.Read(h,0,12)!=12)return null;
            if(!(h[0]==66&&h[1]==77)&&!(h[0]==255&&h[1]==216&&h[2]==255)&&BitConverter.ToUInt64(h,0)!=0x0a1a0a0d474e5089UL&&
               !(BitConverter.ToUInt32(h,0)==0x46464952&&BitConverter.ToUInt32(h,8)==0x50424557)&&
               System.Text.Encoding.ASCII.GetString(h,4,8)!="ftypavif")return null;
            input.Position=0;
            var frame=BitmapDecoder.Create(input,BitmapCreateOptions.DelayCreation|BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.None).Frames[0];
            int width=frame.PixelWidth,height=frame.PixelHeight;
            if(width<16||height<16||width>8192||height>8192||(long)width*height>24000000)return null;
            if(kind=="background"&&(width<640||height<240||width*10<height*13||width>height*5))return null;
            if(kind=="logo"&&width<48)return null;
            int maxW=kind=="thumbnail"?320:kind=="cover"?480:kind=="logo"?900:2560;
            int maxH=kind=="thumbnail"?480:kind=="cover"?720:kind=="logo"?650:1440;
            input.Position=0;
            var scaled=new BitmapImage();
            scaled.BeginInit();scaled.CacheOption=BitmapCacheOption.OnLoad;
            scaled.CreateOptions=BitmapCreateOptions.IgnoreColorProfile;
            if(width>maxW||height>maxH){
                if(width*maxH>height*maxW)scaled.DecodePixelWidth=maxW;else scaled.DecodePixelHeight=maxH;
            }
            scaled.StreamSource=input;scaled.EndInit();scaled.Freeze();
            if(scaled.PixelWidth>maxW||scaled.PixelHeight>maxH)return null;
            bitmap=kind=="logo"?Trim(scaled):scaled;
        }
        if(bitmap==null||!bitmap.IsFrozen)return null;
        // CroppedBitmap retains the decoded original, including its transparent margins.
        var source=(bitmap as CroppedBitmap);
        var retainedImage=source==null?bitmap:source.Source;
        var size=retainedImage.PixelWidth*retainedImage.PixelHeight*Math.Max(4,(retainedImage.Format.BitsPerPixel+7)/8);
        lock(Gate){
            LinkedListNode<Surface> hit;
            if(Cache.TryGetValue(key,out hit))return hit.Value.image;
            while(Order.Count>0&&(retained+size>Budget||Order.Count>=80)){
                var last=Order.Last.Value;Order.RemoveLast();Cache.Remove(last.key);retained-=last.bytes;
            }
            Cache[key]=Order.AddFirst(new Surface{key=key,image=bitmap,bytes=size});retained+=size;
        }
        return bitmap;
    }

    internal static bool ContrastCheck(){
        Func<byte,BitmapSource> sample=level=>{
            byte[] data=new byte[64*32*4];
            for(int y=3;y<29;y++)for(int x=4;x<60;x++){
                int at=(y*64+x)*4;
                data[at]=data[at+1]=data[at+2]=level;
                data[at+3]=255;
            }
            var image=BitmapSource.Create(64,32,96,96,PixelFormats.Bgra32,null,data,64*4);
            image.Freeze();return Trim(image);
        };
        var dark=LogoShadow(sample(30));var light=LogoShadow(sample(238));
        return dark!=null&&dark.IsFrozen&&dark.BlurRadius==9&&dark.Color.R==236&&dark.ShadowDepth==0&&
            light!=null&&light.IsFrozen&&light.BlurRadius==13&&light.Color.R==0&&light.ShadowDepth==2&&LogoShadow(null)==null;
    }
    static BitmapSource Trim(BitmapSource input){
        var pixels=new FormatConvertedBitmap(input,PixelFormats.Bgra32,null,0);
        int w=pixels.PixelWidth,h=pixels.PixelHeight;
        var data=new byte[w*h*4];pixels.CopyPixels(data,w*4,0);
        int left=w,top=h,right=0,bottom=0,opaque=0,clear=0,samples=0,step=Math.Max(1,h/56);long light=0;
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            int i=(y*w+x)*4;
            if(data[i+3]<16){clear++;continue;}
            if(data[i+3]>=110)opaque++;
            // Reuse the classic scan cadence and disregard translucent edges.
            if(y%step==0&&x%3==0&&data[i+3]>=160){
                samples++;light+=(data[i+2]*54+data[i+1]*183+data[i]*19)>>8;
            }
            if(x<left)left=x;if(y<top)top=y;
            if(x>right)right=x;if(y>bottom)bottom=y;
        }
        // A solid header/capsule is not a transparent title mark.
        if(clear<w*h/100||opaque<64||right-left<24||bottom-top<10)return null;
        // Preserve the original transparent margins used by the classic wordmark.
        var image=input;
        bool dark=samples>0&&light<113L*samples;
        var shadow=new DropShadowEffect{
            ShadowDepth=dark?0:2,BlurRadius=dark?9:13,
            Color=dark?Color.FromRgb(236,250,255):Color.FromRgb(0,7,18),
            Opacity=dark?.94:.85,RenderingBias=RenderingBias.Performance
        };
        shadow.Freeze();
        Contrast.Add(image,shadow);
        return image;
    }
}
