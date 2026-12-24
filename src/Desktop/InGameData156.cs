using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using Microsoft.Win32.SafeHandles;
using Wic=System.Windows.Media.Imaging;

partial class Luz {
    // A snapshot for the original game window, before the overlay took focus.
    // No writes to Playnite or disk. Nothing here is served by the mobile Hub.
    internal sealed partial class GameData156 {
        const int Capacity=262144;
#if LUMA_PARITY
        static readonly string Files=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Preview","Art");
#else
        static readonly string Files=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),@"Playnite\library\files");
#endif
        static readonly string Cache=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"LumaPC\Art156");
#if !LUMA_PARITY
        static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
#endif
        string session;
        internal int Revision{get;private set;}
        public sealed class Award156 {
            public string name="",description="",date="",icon="";
            public bool unlocked=false,hidden=false;
        }
        public int pid=0,total=-1,unlocked=-1;
        public long born=0,started=0,seconds=0;
        public string id="",title="",cover="",store="",platform="",description="",guide="",notes="";
        public string background="",logo="",manual="";
        public Award156[] awards=new Award156[0];

        static string Clean(string text,int limit,bool lines=false){
            if(String.IsNullOrEmpty(text))return "";
            var result=new StringBuilder(Math.Min(text.Length,limit));
            foreach(char c in text){
                if(result.Length>=limit)break;
                if(c=='\r'&&lines)continue;
                if(c=='\n'&&lines)result.Append('\n');
                else if(Char.IsControl(c))result.Append(' ');
                else result.Append(c);
            }
            if(result.Length>0&&Char.IsHighSurrogate(result[result.Length-1]))result.Length--;
            return result.ToString().Trim();
        }
        static bool LocalPath(string path,string root){
            if(String.IsNullOrEmpty(path)||path.Length>512||path.Length<4||path[1]!=':'||path[2]!='\\'||
               path.IndexOf(':',2)>=0||!path.StartsWith(root+"\\",StringComparison.OrdinalIgnoreCase))return false;
            var ext=Path.GetExtension(path).ToLowerInvariant();
            return (ext==".jpg"||ext==".jpeg"||ext==".png"||ext==".bmp"||ext==".webp")&&
                String.Equals(path,Path.GetFullPath(path),StringComparison.OrdinalIgnoreCase);
        }
        static string LibraryFile(string path){
            try{return LocalPath(path,Files)?path:"";}catch{return "";}
        }
        bool Cached(string path,string name){
            return session!=null&&String.Equals(path,Path.Combine(session,name),StringComparison.OrdinalIgnoreCase);
        }
        bool AwardPath(string path){
            if(session==null||String.IsNullOrEmpty(path)||path.Length>512||
                !path.StartsWith(session+"\\",StringComparison.OrdinalIgnoreCase))return false;
            // The list can be sorted by most recently unlocked without renaming files.
            var name=Regex.Match(path.Substring(session.Length+1),@"\Aaward-([0-9]{1,3})\.png\z");
            return name.Success&&Int32.Parse(name.Groups[1].Value,CultureInfo.InvariantCulture)<512;
        }
        void Links(){
            var match=Regex.Match(guide!=null&&guide.Length<=96?guide:"",
                @"\Ahttps://steamcommunity\.com/app/([1-9][0-9]{0,9})/guides/\z");
            if(!String.Equals(store,"Steam",StringComparison.OrdinalIgnoreCase)||!match.Success){
                guide=manual="";return;
            }
            string app=match.Groups[1].Value;
            if(manual=="https://store.steampowered.com/manual/"+app+"/")return;
            string prefix="https://cdn.akamai.steamstatic.com/steam/apps/"+app+"/manuals/";
            if(String.IsNullOrEmpty(manual)||manual.Length>240||!manual.StartsWith(prefix,StringComparison.Ordinal)||
                manual.Contains("..")||!Regex.IsMatch(manual.Substring(prefix.Length),@"\A[a-zA-Z0-9_-][a-zA-Z0-9_.-]{0,148}\.pdf\z"))manual="";
        }
        bool Normalize(int process,long start){
            Guid game;
            if(pid!=process||born!=start||!Guid.TryParseExact(id,"D",out game)||game==Guid.Empty)return false;
            id=game.ToString("D");title=Clean(title,256);
            if(title.Length==0)return false;
            platform=Clean(platform,110);store=Clean(store,90);
            description=Clean(description,6000,true);notes=Clean(notes,6000,true);
            Links();
            session=Path.Combine(Cache,String.Format(CultureInfo.InvariantCulture,"{0}.{1}",process,start));
            cover=LibraryFile(cover);
            if(!Cached(background,"background.png"))background=LibraryFile(background);
            if(!Cached(logo,"logo.png"))logo="";
            if(seconds<0||seconds>TimeSpan.MaxValue.Ticks/TimeSpan.TicksPerSecond)seconds=0;
            if(started<=0||started>DateTime.UtcNow.Ticks)started=start;
            if(total<0||unlocked<0||unlocked>total)total=unlocked=-1;
            var list=new List<Award156>();
            if(awards!=null)for(int i=0;i<awards.Length&&i<512;i++){
                var row=awards[i];
                if(row==null)continue;
                if(!AwardPath(row.icon))row.icon="";
                if(row.hidden&&!row.unlocked){
                    row.name="Logro oculto";row.description=row.icon="";
                }else{
                    row.name=Clean(row.name,180);row.description=Clean(row.description,800,true);
                }
                row.date=row.unlocked?Clean(row.date,48):"";
                if(row.name.Length>0)list.Add(row);
            }
            awards=list.ToArray();
            return true;
        }

        internal static GameData156 Read(IntPtr hwnd){
            int process;
            if(hwnd==IntPtr.Zero||GetWindowThreadProcessId(hwnd,out process)==0||process<=0)return null;
#if LUMA_PARITY
            return Resolve158(hwnd,process);
#else
            try{
                using(var app=Process.GetProcessById(process)){
                    var born=app.StartTime.ToUniversalTime().Ticks;
                    string token=String.Format(CultureInfo.InvariantCulture,"{0}.{1}",process,born);
                    EventWaitHandle active;
                    if(!EventWaitHandle.TryOpenExisting(@"Local\Luma.Playnite155.Game."+token,EventWaitHandleRights.Synchronize,out active))return null;
                    using(active){
                        if(!active.WaitOne(0))return null;
                        using(var map=MemoryMappedFile.OpenExisting(@"Local\Luma.Playnite156.Game."+token,MemoryMappedFileRights.Read))
                        using(var view=map.CreateViewAccessor(0,Capacity,MemoryMappedFileAccess.Read)){
                            int seq=view.ReadInt32(0);
                            if(seq<=0||(seq&1)!=0)return null;
                            Thread.MemoryBarrier();
                            int count=view.ReadInt32(4);
                            if(count<2||count>Capacity-8)return null;
                            var bytes=new byte[count];
                            if(view.ReadArray(8,bytes,0,count)!=count)return null;
                            Thread.MemoryBarrier();
                            if(view.ReadInt32(0)!=seq)return null;
                            var json=new JavaScriptSerializer{MaxJsonLength=Capacity,RecursionLimit=8};
                            var result=json.Deserialize<GameData156>(Utf8.GetString(bytes));
                            int current;
                            if(result==null||!result.Normalize(process,born)||app.HasExited||
                               GetWindowThreadProcessId(hwnd,out current)==0||current!=process||
                               !active.WaitOne(0)||view.ReadInt32(0)!=seq)return null;
                            result.Revision=seq;return result;
                        }
                    }
                }
            }catch{return null;} // The publisher or the game can exit during a frame.
#endif
        }

        internal bool RequestIcons(){
#if LUMA_PARITY
            // The native reader resolves only the visible awards on demand.
            return nativeEntry161!=null&&awards!=null&&awards.Length!=0;
#else
            if(session==null)return false;
            string suffix=Path.GetFileName(session);
            try{
                EventWaitHandle active,request;
                if(!EventWaitHandle.TryOpenExisting(@"Local\Luma.Playnite155.Game."+suffix,EventWaitHandleRights.Synchronize,out active))return false;
                using(active){
                    if(!active.WaitOne(0)||!EventWaitHandle.TryOpenExisting(@"Local\Luma.Playnite156.Awards."+suffix,EventWaitHandleRights.Modify,out request))return false;
                    using(request)return request.Set();
                }
            }catch{return false;}
#endif
        }

        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,EntryPoint="GetFinalPathNameByHandleW",ExactSpelling=true)]
        static extern uint Resolved(SafeFileHandle handle,StringBuilder dest,uint size,uint flags);
#if !LUMA_PARITY
        internal Bitmap Artwork(){return Picture(cover,Files)??NativeEmulatorArtwork159()??LocalArt159(nativeCover159,false)??SteamImage158("library_600x900.jpg",512,720,16000000);}
        internal Bitmap Background(){
            return Picture(background,Cached(background,"background.png")?session:Files,1600,900,28000000)??LocalArt159(nativeWall159,true)??SteamImage158("library_hero.jpg",1600,900,28000000);
        }
        internal Bitmap Logo(){return (Cached(logo,"logo.png")?Picture(logo,session,768,384,4000000):null)??SteamImage158("logo.png",768,384,4000000);}
        internal Bitmap Icon(Award156 row){
            if(row==null||(row.hidden&&!row.unlocked)||!AwardPath(row.icon))return null;
            return Picture(row.icon,session,144,144,144*144);
        }
#endif
        internal static Bitmap Picture(string path,string root,int width=512,int height=720,int pixels=16000000){
            try{
                if(!LocalPath(path,root))return null;
                var drive=new DriveInfo(Path.GetPathRoot(path)).DriveType;
                if(drive!=DriveType.Fixed&&drive!=DriveType.Removable)return null;
                for(string part=path;part!=null&&part.Length>3;part=Path.GetDirectoryName(part))
                    if((File.GetAttributes(part)&FileAttributes.ReparsePoint)!=0)return null;
                using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete)){
                    var actual=new StringBuilder(540);
                    uint n=Resolved(stream.SafeFileHandle,actual,(uint)actual.Capacity,0);
                    if(n==0||n>=actual.Capacity||!String.Equals(actual.ToString(),@"\\?\"+path,StringComparison.OrdinalIgnoreCase)||
                        stream.Length<16||stream.Length>8*1024*1024)return null;
                    // Restrict the container before invoking a codec. WebP may be absent on older Windows.
                    var head=new byte[12];if(stream.Read(head,0,12)!=12)return null;
                    var ext=Path.GetExtension(path).ToLowerInvariant();
                    if(ext==".png"?BitConverter.ToUInt64(head,0)!=0x0a1a0a0d474e5089UL:
                       ext==".webp"?BitConverter.ToUInt32(head,0)!=0x46464952U||BitConverter.ToUInt32(head,8)!=0x50424557U:
                       ext==".bmp"?head[0]!='B'||head[1]!='M':head[0]!=255||head[1]!=216||head[2]!=255)return null;
                    stream.Position=0;
                    // Inspect dimensions before decoding. Copy only the scaled pixels; no file
                    // locks or references to Playnite's files survive the current menu.
                    var decoder=Wic.BitmapDecoder.Create(stream,Wic.BitmapCreateOptions.IgnoreColorProfile,Wic.BitmapCacheOption.None);
                    var frame=decoder.Frames[0];
                    int w=frame.PixelWidth,h=frame.PixelHeight;
                    if(w<=0||h<=0||w>8192||h>8192||(long)w*h>pixels||pixels==144*144&&(w>144||h>144))return null;
                    Wic.BitmapSource image=frame;
                    double scale=Math.Min(1d,Math.Min((double)width/w,(double)height/h));
                    if(scale<1)image=new Wic.TransformedBitmap(image,new System.Windows.Media.ScaleTransform(scale,scale));
                    image=new Wic.FormatConvertedBitmap(image,System.Windows.Media.PixelFormats.Pbgra32,null,0);
                    var bitmap=new Bitmap(image.PixelWidth,image.PixelHeight,PixelFormat.Format32bppPArgb);
                    try{
                        var rect=new Rectangle(0,0,bitmap.Width,bitmap.Height);
                        var data=bitmap.LockBits(rect,ImageLockMode.WriteOnly,bitmap.PixelFormat);
                        try{image.CopyPixels(System.Windows.Int32Rect.Empty,data.Scan0,data.Stride*bitmap.Height,data.Stride);}
                        finally{bitmap.UnlockBits(data);}
                        return bitmap;
                    }catch{bitmap.Dispose();throw;}
                }
            }catch{return null;}
        }
    }
}
