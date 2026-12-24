using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

// A small set of thumbnails belonging exclusively to the verified game session.
// Source addresses and requests stay in Playnite, never in the shared payload.
public sealed partial class LumaCollections {
    internal sealed class Artwork156:IDisposable {
        readonly object gate=new object();
        readonly string directory;
        readonly List<string> owned=new List<string>();
        readonly Dictionary<string,string> icons=new Dictionary<string,string>(StringComparer.Ordinal);
        readonly Dictionary<string,DateTime> retry=new Dictionary<string,DateTime>(StringComparer.Ordinal);
        readonly List<EventWaitHandle> events=new List<EventWaitHandle>();
        readonly List<RegisteredWaitHandle> waits=new List<RegisteredWaitHandle>();
        readonly List<int> pending=new List<int>();
        readonly CancellationTokenSource stop=new CancellationTokenSource();
        readonly CancellationToken cancel;
        readonly Action refresh;
        readonly Func<bool> showing;
        readonly Func<string,CancellationToken,Task<BitmapSource>> fetch;
        readonly string prefix;
        List<string> sources=new List<string>();
        bool disposed,ready,checkedMain;
        string hero="",logo="";
        int block=-1;
        internal Artwork156(int pid,long born,Action refresh,Func<bool> showing,
                Func<string,CancellationToken,Task<BitmapSource>> fetch=null,string testRoot=null){
            string stamp=pid+"."+born;
            directory=Path.Combine(testRoot??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "LumaPC","Art156"),stamp);
            prefix=@"Local\Luma.Playnite156.Awards."+stamp;
            cancel=stop.Token;
            this.fetch=fetch??AwardArt.Load;this.refresh=refresh;this.showing=showing;
        }
        internal void Publish(ActiveGame156.Card card){
            lock(gate){
                if(disposed)return;
                sources=card.awards.Take(512).Select(row=>row.source).ToList();
                foreach(var row in card.awards)row.icon=Lookup(row.source);
                if(sources.Count==0)return;
                try{
                    var acl=new EventWaitHandleSecurity();
                    acl.SetAccessRuleProtection(true,false);
                    using(var self=WindowsIdentity.GetCurrent())
                        acl.AddAccessRule(new EventWaitHandleAccessRule(self.User,EventWaitHandleRights.FullControl,AccessControlType.Allow));
                    int count=1+(sources.Count+15)/16;
                    while(events.Count<count){
                        int n=events.Count;
                        bool created;
                        var signal=new EventWaitHandle(false,EventResetMode.AutoReset,
                            n==0?prefix:prefix+"."+(n-1),out created,acl);
                        events.Add(signal);
                        if(!created)continue;
                        int number=Math.Max(0,n-1);
                        waits.Add(ThreadPool.RegisterWaitForSingleObject(signal,delegate{Request(number);},null,Timeout.Infinite,false));
                    }
                }catch(Exception){/* Missing optional artwork must not hide the session. */}
            }
        }
        // Cap queued pages during rapid scrolling. One worker, two image
        // requests at most. AwardArt also deduplicates across Playnite views.
        void Request(int index){
            lock(gate){
                if(disposed||block==index||index<0||index>=32||pending.Contains(index))return;
                if(block!=-1){
                    if(pending.Count==2)pending.RemoveAt(0);
                    pending.Add(index);return;
                }
                block=index;
            }
            Task.Run((Func<Task>)Pump);
        }
        async Task Pump(){
            while(true){
                try{
                    string[] batch;
                    lock(gate){
                        if(disposed)return;
                        batch=sources.Skip(16*block).Take(16).Where(url=>!String.IsNullOrEmpty(url)&&!icons.ContainsKey(url)&&
                            (!retry.ContainsKey(url)||retry[url]<DateTime.UtcNow)).Distinct().ToArray();
                    }
                    for(int i=0;i<batch.Length&&!cancel.IsCancellationRequested&&showing();i+=2){
                        var saved=await Task.WhenAll(batch.Skip(i).Take(2).Select(Download)).ConfigureAwait(false);
                        if(saved.Any(n=>n)&&!cancel.IsCancellationRequested)refresh();
                    }
                }catch(Exception){/* A disappearing overlay or a CDN outage is recoverable. */}
                lock(gate){
                    if(disposed||pending.Count==0){block=-1;return;}
                    block=pending[pending.Count-1];pending.RemoveAt(pending.Count-1);
                }
            }
        }
        async Task<bool> Download(string url){
            var image=await fetch(url,cancel).ConfigureAwait(false);
            if(cancel.IsCancellationRequested)return false;
            lock(gate){
                if(disposed||!sources.Contains(url)||icons.ContainsKey(url)||icons.Count>=512)return false;
                string file=Save("award-"+icons.Count+".png",image);
                if(file==""){retry[url]=DateTime.UtcNow.AddMinutes(2);return false;}
                icons[url]=file;
                return true;
            }
        }
        internal string Lookup(string url){
            lock(gate){
                string path;
                return !String.IsNullOrEmpty(url)&&icons.TryGetValue(url,out path)?path:"";
            }
        }
        internal int Reserve {get{return System.Text.Encoding.UTF8.GetByteCount(
            Newtonsoft.Json.JsonConvert.SerializeObject(Path.Combine(directory,"award-511.png")))-2;}}
        internal void MainImages(ActiveGame156.Card card,Game70 game,string background){
            card.background=Cover70(files70,background);
            if(!checkedMain){
                checkedMain=true;
                try{
                    BitmapSource mark=null,sky=null;
                    if(IsSteamApp(game.provider,game.storeId)){
                        var art=ReadSteamArt(SteamCachePath(),game.storeId,()=>!cancel.IsCancellationRequested);
                        if(art!=null){mark=art.Logo;sky=art.Hero;}
                    }
                    Guid gameId;
                    if(mark==null&&Guid.TryParseExact(game.id,"D",out gameId)&&!cancel.IsCancellationRequested){
                        string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                            "Playnite","ExtraMetadata","games",gameId.ToString("D"));
                        if(LocalArtFolder(root))mark=ReadSteamImage(new DirectoryInfo(root),"logo.png",900);
                    }
                    if(sky!=null&&sky.PixelHeight<=2160)hero=Save("background.png",sky);
                    if(mark!=null&&mark.PixelHeight<=1200)logo=Save("logo.png",mark);
                }catch(Exception){}
            }
            if(hero!="")card.background=hero;
            card.logo=logo;
        }
        bool Ensure(){
            if(ready)return LocalArtFolder(directory);
            string root=Path.GetDirectoryName(directory);
            if(!LocalArtFolder(Path.GetDirectoryName(root)))return false;
            Directory.CreateDirectory(root);
            if(!LocalArtFolder(root)||Directory.Exists(directory)||File.Exists(directory))return false;
            Directory.CreateDirectory(directory);
            ready=LocalArtFolder(directory);
            return ready;
        }
        string Save(string name,BitmapSource image){
            if(image==null||cancel.IsCancellationRequested)return "";
            try{
                var codec=new PngBitmapEncoder();
                codec.Frames.Add(BitmapFrame.Create(image));
                using(var temp=new MemoryStream()){
                    codec.Save(temp);
                    if(temp.Length<24||temp.Length>16*1024*1024)return "";
                    lock(gate){
                        if(disposed||!Ensure())return "";
                        string path=Path.Combine(directory,name);
                        using(var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                            owned.Add(path);temp.WriteTo(file);
                        }
                        return path;
                    }
                }
            }catch(Exception){return "";}
        }
        public void Dispose(){
            lock(gate){
                if(disposed)return;
                disposed=true;
                foreach(var w in waits)w.Unregister(null);
                foreach(var e in events)e.Dispose();
                waits.Clear();events.Clear();
                sources.Clear();icons.Clear();retry.Clear();pending.Clear();
            }
            stop.Cancel();stop.Dispose();
            // Only files created by this object, never recursively or through
            // a redirected folder. Unknown files in this location are left alone.
            if(!ready||!LocalArtFolder(directory))return;
            foreach(var file in owned){
                try{
                    if((File.GetAttributes(file)&FileAttributes.ReparsePoint)==0)File.Delete(file);
                }catch(IOException){}catch(UnauthorizedAccessException){}
            }
            try{Directory.Delete(directory,false);}catch(IOException){}catch(UnauthorizedAccessException){}
        }
    }
}
