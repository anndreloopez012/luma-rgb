using System;
using System.Globalization;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Media.Imaging;
using Media=System.Windows.Media;
using Game=NativeLibrary159.Entry;

// A native overlay only accepts an already matched title. Its bitmaps come
// from the same checked sources as the WPF shelf, including extensionless
// imported covers. Never interpret public string properties as file paths.
partial class Luz {
    internal sealed partial class GameData156 {
        Game nativeEntry161;
        internal string ProfileId161{get{return nativeEntry161==null?id:ClassicArchive.ProfileId(nativeEntry161);}}
        internal static GameData156 FromNative161(Game game,int pid,long birth,bool decorate=true){
            if(game==null||game.start==null||pid<=4||birth<=0||birth>DateTime.UtcNow.Ticks)return null;
            var data=new GameData156{nativeEntry161=game,id=game.guid,title=game.name,pid=pid,born=birth,started=birth,
                store=game.source,platform=ClassicHost.Platform(game),seconds=-1};
            if(game.source=="Steam"&&NativeCommunity160.SteamId(game.token))
                data.guide="https://steamcommunity.com/app/"+game.token+"/guides/";
            if(!data.Normalize(pid,birth))return null;
            data.Revision=-1;
            // The WinForms card and controller picker use these keys to
            // decide whether to request artwork. No local path leaves Luma.
            data.cover="luma:cover:"+game.guid;
            data.background="luma:background:"+game.guid;
            data.logo="luma:logo:"+game.guid;
            data.seconds=-1;
            if(decorate)ClassicHost.Decorate(game,data);
            return data;
        }
        internal void Refresh161(){ClassicHost.RefreshOverlay(nativeEntry161,this);}
        internal void UseSheet161(GameData156 sheet){
            if(sheet==null||sheet.id!=id||sheet.pid!=pid||sheet.born!=born)return;
            Revision=sheet.Revision;seconds=sheet.seconds;description=sheet.description;
            total=sheet.total;unlocked=sheet.unlocked;awards=sheet.awards;
        }
        internal bool SameSheet161(GameData156 prior){
            if(prior==null||prior.id!=id||prior.pid!=pid||prior.born!=born||prior.seconds!=seconds||
               prior.description!=description||prior.unlocked!=unlocked||prior.total!=total||prior.awards.Length!=awards.Length)return false;
            for(int i=0;i<awards.Length;++i){
                var a=awards[i];var b=prior.awards[i];
                if(a.hidden!=b.hidden||a.unlocked!=b.unlocked||a.name!=b.name||a.description!=b.description||
                    a.icon!=b.icon||a.date!=b.date)return false;
            }
            return true;
        }
        internal void Apply161(Game game,string text,NativeCommunity160.Result badges,long played,int version){
            if(nativeEntry161!=game||game==null)return;
            Revision=version;description=Clean(text,6000,true);
            seconds=played>=0&&played<=TimeSpan.MaxValue.Ticks/TimeSpan.TicksPerSecond?played:-1;
            if(badges==null)return;
            if(badges.total>0&&badges.total<=100000){
                total=badges.total;
                unlocked=badges.unlocked>=0&&badges.unlocked<=total?badges.unlocked:-1;
            }
            if(badges.items==null)return;
            awards=badges.items.Where(r=>r!=null&&String.IsNullOrEmpty(r.action)&&r.perform==null).Take(512).Select(r=>{
                if(r.hidden&&!r.unlocked)return new Award156{name="Logro oculto",hidden=true};
                var row=new Award156{name=Clean(r.title,180),description=Clean(r.detail,1400,true),unlocked=r.unlocked};
                row.icon=ClassicCommunity.Icon(game.source,game.token,r.icon);
                // Native providers encode dates in Unix seconds, imports in
                // UTC ticks. Both may have already localized the text.
                if(r.unlocked&&r.date>0){
                    DateTime when=r.date<=4102444800L?new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc).AddSeconds(r.date):
                        r.date<DateTime.MaxValue.Ticks?new DateTime(r.date,DateTimeKind.Utc):DateTime.MinValue;
                    if(when.Year>=1970&&when<=DateTime.UtcNow.AddDays(1)){
                        string date=when.ToLocalTime().ToString("d MMM yyyy",CultureInfo.GetCultureInfo("es-ES"));
                        if(!row.description.Contains(date))row.date=date;
                    }
                }
                return row;
            }).ToArray();
        }
        // Worker-thread conversion from a frozen and bounded WIC source to
        // a detached bitmap owned and disposed by the existing menu.
        internal static Bitmap Detached161(BitmapSource source,int width,int height){
            if(source==null||!source.IsFrozen||source.PixelWidth<=0||source.PixelHeight<=0||
               source.PixelWidth>8192||source.PixelHeight>8192||(long)source.PixelWidth*source.PixelHeight>24000000)return null;
            double ratio=Math.Min(1d,Math.Min((double)width/source.PixelWidth,(double)height/source.PixelHeight));
            if(ratio<1)source=new TransformedBitmap(source,new Media.ScaleTransform(ratio,ratio));
            if(source.Format!=Media.PixelFormats.Pbgra32)source=new FormatConvertedBitmap(source,Media.PixelFormats.Pbgra32,null,0);
            var image=new Bitmap(source.PixelWidth,source.PixelHeight,PixelFormat.Format32bppPArgb);
            try{
                var data=image.LockBits(new Rectangle(0,0,image.Width,image.Height),ImageLockMode.WriteOnly,image.PixelFormat);
                try{source.CopyPixels(System.Windows.Int32Rect.Empty,data.Scan0,data.Stride*image.Height,data.Stride);}
                finally{image.UnlockBits(data);}
                return image;
            }catch{image.Dispose();throw;}
        }
        Bitmap NativePicture161(string kind,int width,int height){
            try{return Detached161(ClassicArt.Get(nativeEntry161,kind) as BitmapSource,width,height);}catch{return null;}
        }
        internal Bitmap Artwork(){return NativePicture161("cover",512,720);}
        internal Bitmap Background(){return NativePicture161("background",1600,900);}
        internal Bitmap Logo(){return NativePicture161("logo",768,384);}
        internal Bitmap Icon(Award156 row,bool online=false){
            var game=nativeEntry161;
            if(game==null||row==null||row.hidden||String.IsNullOrEmpty(row.icon)||!awards.Contains(row))return null;
            try{
                string url=ClassicCommunity.Icon(game.source,game.token,row.icon);
                if(url==""||url!=row.icon)return null;
                string path=NativeCommunity160.PreviewIcon(url);
                if(path==""&&online){
                    // Only on opening an award page and only for a visible
                    // tile. Reuse the same provider allowlist and size limits.
                    var item=new NativeCommunity160.Item{id=game.source=="Steam"?game.token:game.source,icon=url};
                    path=NativeCommunity160.Picture(item);
                }
                if(String.IsNullOrEmpty(path)||!NativeLibrary159.LocalFile(path,524288))return null;
                var dir=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Preview","Community","Awards");
                string ext=Path.GetExtension(path);
                if(ext!=".jpg"&&ext!=".png"||!String.Equals(path,Path.Combine(dir,NativeLibrary159.NativeHash(url)+ext),
                    StringComparison.OrdinalIgnoreCase))return null;
                return Picture(path,dir,144,144,4096*1024);
            }catch{return null;}
        }
    }
}
