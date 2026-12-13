using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;

public sealed partial class LumaCollections {
    // Only the visible achievement page may request public artwork. Never send
    // account identifiers, names, application credentials or arbitrary URLs.
    internal static class AwardArt {
        const int Limit=512*1024;
        const string SteamRoot="https://shared.steamstatic.com/community_assets/images/apps/";
        const string SteamFile=@"[a-zA-Z0-9_-][a-zA-Z0-9_.-]{0,148}\.(?:jpe?g|png)";
        static readonly Regex SteamUrl=new Regex(
            @"\Ahttps://(?:shared\.steamstatic\.com/community_assets|cdn\.(?:akamai|cloudflare)\.steamstatic\.com/steamcommunity/public|steamcdn-a\.akamaihd\.net/steamcommunity/public|steamcommunity-a\.akamaihd\.net/public|steamcdn\.akamaihd\.net/steamcommunity/public)/images/apps/([1-9][0-9]{0,9})/("+SteamFile+@")\z",
            RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        static readonly Regex OtherUrl=new Regex(
            @"\Ahttps://(?:(?:images\.gog\.com|images(?:-[0-9])?\.gog-statics\.com)/[a-f0-9]{24,128}(?:_[a-z0-9_-]{1,48})?(?:\.(?:png|jpe?g))?|cdn[12]\.(?:epicgames|unrealengine)\.com/(?:[a-z0-9_-]{1,100}/){0,6}[a-z0-9_.-]{1,180}\.(?:jpe?g|png)|image-ssl\.xboxlive\.com/global/t\.[0-9a-f]{1,16}/ach/0/[0-9a-f]{1,16})\z",
            RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        static readonly Regex XboxUrl=new Regex(
            @"\Ahttps://images-eds-ssl\.xboxlive\.com/image\?url=([a-zA-Z0-9_.~-]{20,768})(?:&(?:h|w)=[0-9]{1,4}){0,2}\z",
            RegexOptions.CultureInvariant);
        internal static string Canonical(string url,string steamId=null){
            if(string.IsNullOrEmpty(url)||url.Length>900||url.Contains(".."))return "";
            var steam=SteamUrl.Match(url);
            if(steam.Success){
                string id=steam.Groups[1].Value;
                if(!IsSteamApp(SteamLibraryId,id)||(steamId!=null&&id!=steamId))return "";
                return SteamRoot+id+"/"+steam.Groups[2].Value;
            }
            if(steamId!=null)return "";
            if(OtherUrl.IsMatch(url))return url;
            var xbox=XboxUrl.Match(url);
            return xbox.Success?"https://images-eds-ssl.xboxlive.com/image?url="+xbox.Groups[1].Value+"&h=120&w=120":"";
        }
        internal static string SteamIcon(string id,string file){
            if(string.IsNullOrEmpty(file)||file.Length>160)return "";
            return Canonical(SteamRoot+id+"/"+file,id);
        }

        // Memory-only LRU. Retain up to 96 small frozen bitmaps, never the
        // downloaded buffers. Share in-flight work between the list and detail.
        sealed class Slot {
            internal Task<BitmapSource> Work;
            internal DateTime Touched;
            internal CancellationToken Token;
        }
        static readonly Dictionary<string,Slot> Cache=new Dictionary<string,Slot>(StringComparer.Ordinal);
        static readonly SemaphoreSlim Gate=new SemaphoreSlim(3);
        internal static Task<BitmapSource> Load(string url,CancellationToken token){
            string key=Canonical(url);
            if(key==""||token.IsCancellationRequested)return Task.FromResult<BitmapSource>(null);
            lock(Cache){
                var now=DateTime.UtcNow;
                Slot slot;
                if(Cache.TryGetValue(key,out slot)){
                    if(slot.Work.Status==TaskStatus.RanToCompletion){
                        if(slot.Work.Result!=null){slot.Touched=now;return slot.Work;}
                        if(!slot.Token.IsCancellationRequested&&now-slot.Touched<TimeSpan.FromMinutes(2))return slot.Work;
                    }else if(!slot.Work.IsCompleted&&!slot.Token.IsCancellationRequested)return slot.Work;
                    Cache.Remove(key);
                }
                if(Cache.Count(x=>!x.Value.Work.IsCompleted)>=24)return Task.FromResult<BitmapSource>(null);
                if(Cache.Count>=96){
                    var oldest=Cache.Where(p=>p.Value.Work.IsCompleted).OrderBy(p=>p.Value.Touched).First();
                    Cache.Remove(oldest.Key);
                }
                slot=new Slot{Touched=now,Token=token,Work=Task.Run(()=>Fetch(key,token))};
                Cache[key]=slot;
                return slot.Work;
            }
        }
        static async Task<BitmapSource> Fetch(string url,CancellationToken token){
            try{
                await Gate.WaitAsync(token).ConfigureAwait(false);
                try{
                    using(var budget=CancellationTokenSource.CreateLinkedTokenSource(token)){
                        budget.CancelAfter(6500);
                        var data=await PublicBytes(url,Limit,"image/*",budget.Token).ConfigureAwait(false);
                        budget.Token.ThrowIfCancellationRequested();
                        return Decode(data);
                    }
                }finally{Gate.Release();}
            }catch(Exception){return null;} // Artwork must never interrupt controller navigation.
        }
        internal static BitmapSource Decode(byte[] data){
            if(data==null||data.Length<24||data.Length>Limit)return null;
            bool png=data.Take(8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10});
            bool jpeg=data[0]==255&&data[1]==216&&data[2]==255;
            if(!png&&!jpeg)return null;
            try{
                using(var stream=new MemoryStream(data,false)){
                    var frame=BitmapFrame.Create(stream,BitmapCreateOptions.DelayCreation|BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.None);
                    int w=frame.PixelWidth,h=frame.PixelHeight;
                    if(w<16||h<16||w>1024||h>1024||w>h*2||h>w*2)return null;
                    stream.Position=0;
                    var image=new BitmapImage();
                    image.BeginInit();
                    image.CacheOption=BitmapCacheOption.OnLoad;
                    image.CreateOptions=BitmapCreateOptions.IgnoreColorProfile;
                    if(Math.Max(w,h)>144){
                        if(w>=h)image.DecodePixelWidth=144;else image.DecodePixelHeight=144;
                    }
                    image.StreamSource=stream;
                    image.EndInit();
                    var converted=new FormatConvertedBitmap(image,PixelFormats.Pbgra32,null,0);
                    int stride=converted.PixelWidth*4;
                    var pixels=new byte[stride*converted.PixelHeight];
                    converted.CopyPixels(pixels,stride,0);
                    var result=BitmapSource.Create(converted.PixelWidth,converted.PixelHeight,96,96,PixelFormats.Pbgra32,null,pixels,stride);
                    result.Freeze();
                    return result;
                }
            }catch(Exception){return null;}
        }
    }
}
