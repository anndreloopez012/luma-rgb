using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

// This boundary deliberately imports metadata only. The web client cannot
// supply a command, cover path, executable, protocol URI or Playnite options.
internal static class ConsoleLibrary80 {
    #pragma warning disable 0649 // Filled by JavaScriptSerializer from the Playnite snapshot.
    public sealed class Entry {
        public string id,name,source,platform,last,storeId,cover;
        internal NativeLibrary159.Entry native160;
        public bool installed,favorite,downloading;
        public long seconds,size;
        public string drive;
        public int plays,unlocked=-1,total=-1;
        public int? percent127;
    }
    public sealed class Notice {
        public string id,kind,title,utc;
    }
    public sealed class Document {
        public int version;
        public List<Entry> games;
        public List<Notice> events;
    }
    #pragma warning restore 0649
    public sealed class Catalog {
        internal long stamp;
#if LUMA_PARITY
        // Rotates on player switch, never a persistent identity or a login.
        internal string profile175=Guid.NewGuid().ToString("N");
        // A tap issued before a game started must not launch it again after
        // its exit. This value survives score changes but not session edges.
        internal string command179=Guid.NewGuid().ToString("N");
#endif
        internal bool invalid;
        internal Dictionary<string,Entry> items=new Dictionary<string,Entry>();
        internal Notice[] events=new Notice[0];
    }
    static readonly object gate=new object();
    internal static readonly string FileName=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"LumaPC\Console\library.json");
    static readonly string Covers=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),@"Playnite\library\files");
    static Catalog cache=new Catalog();
    static long length=-1;
    static string Trim(string value,int limit) {
        value=new string((value??"").Take(limit).Where(x=>!Char.IsControl(x)).ToArray()).Trim();
        if(value.Length>0&&Char.IsHighSurrogate(value[value.Length-1]))value=value.Substring(0,value.Length-1);
        return value;
    }
    const int Limit=16777216;
    internal static string Key(string guid){return "pn"+guid.Replace("-","");}
    internal static Catalog Parse(string json){
        var doc=new JavaScriptSerializer{MaxJsonLength=Limit,RecursionLimit=9}.Deserialize<Document>(json);
        if(doc==null||doc.version!=1||doc.games==null||doc.games.Count>20000)throw new InvalidDataException();
        var cat=new Catalog();
        foreach(var e in doc.games){
            Guid g;
            if(e==null||!Guid.TryParseExact(e.id,"D",out g)||g==Guid.Empty)continue;
            e.id=g.ToString("D");e.name=Trim(e.name,180);if(e.name=="")continue;
            e.source=Trim(e.source,52);if(e.source=="")e.source="Playnite";
            e.platform=Trim(e.platform,80);e.last=Trim(e.last,40);
            e.seconds=Math.Max(0,e.seconds);e.plays=Math.Max(0,e.plays);
            if(e.size<0||e.size>1125899906842624L)e.size=0;
            if(!e.installed||!System.Text.RegularExpressions.Regex.IsMatch(e.drive??"", @"\A[A-Z]:\z"))e.drive="";
            if(e.total<=0||e.unlocked<0||e.unlocked>e.total)e.total=e.unlocked=-1;
            cat.items[Key(e.id)]=e;
        }
        cat.events=(doc.events??new List<Notice>()).Where(x=>x!=null&&!String.IsNullOrWhiteSpace(x.id)&&
            new[]{"install","achievement","friend","play"}.Contains(x.kind)).Take(48).Select(x=>
            new Notice{id=Trim(x.id,120),kind=x.kind,title=Trim(x.title,180),utc=Trim(x.utc,40)}).ToArray();
        return cat;
    }
    internal static Catalog Read(){
        lock(gate){
            try{
                var f=new FileInfo(FileName);
                if(!f.Exists)return cache=new Catalog();
                if(f.LastWriteTimeUtc.Ticks==cache.stamp&&f.Length==length)return cache;
                if(f.Length>Limit||(f.Attributes&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException();
                using(var stream=File.Open(FileName,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete))
                using(var reader=new StreamReader(stream)){
                    if(stream.Length>Limit)throw new InvalidDataException();
                    var next=Parse(reader.ReadToEnd());next.stamp=f.LastWriteTimeUtc.Ticks;length=f.Length;
                    return cache=next;
                }
            }catch{return cache=new Catalog{invalid=true};}
        }
    }
    internal static bool Allowed(string file,string root) {
        try{
            if(String.IsNullOrWhiteSpace(file)||!Path.IsPathRooted(file)||file.Length>480)return false;
            string path=Path.GetFullPath(file),baseDir=Path.GetFullPath(root).TrimEnd('\\')+"\\";
            if(!path.StartsWith(baseDir,StringComparison.OrdinalIgnoreCase)||path.IndexOf(':',2)>=0)return false;
            if(!new[]{".jpg",".png",".jpeg"}.Contains(Path.GetExtension(path).ToLowerInvariant()))return false;
            for(string p=path;p!=null&&p.Length>=baseDir.Length-1;p=Path.GetDirectoryName(p))
                if((File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)return false;
            return new FileInfo(path).Length<=8388608;
        }catch{return false;}
    }
    static readonly object artGate=new object();
    static readonly Dictionary<string,byte[]> art=new Dictionary<string,byte[]>();
    internal static byte[] Cover(Entry e){
        if(e==null)return null;
        string file=e.cover;
        if(e.native160==null){
            if(!Allowed(file,Covers))return null;
        }else{
#if LUMA_PARITY
            file=ClassicHost.CardFile(e.native160);
#else
            file=NativeStores160.ResolveImage(e.native160.cover);
#endif
            if(!NativeLibrary159.LocalFile(file,24<<20))return null;
        }
        lock(artGate)try{
            string key=e.id+"|"+file+"|"+File.GetLastWriteTimeUtc(file).Ticks;byte[] data;
            if(art.TryGetValue(key,out data))return data;
            using(var input=File.OpenRead(file))
            using(var image=Image.FromStream(input,false,false)){
                if(image.Width<=0||image.Height<=0||(long)image.Width*image.Height>18000000)return null;
                double scale=Math.Min(216d/image.Width,320d/image.Height);
                using(var bmp=new Bitmap(Math.Max(1,(int)(image.Width*scale)),Math.Max(1,(int)(image.Height*scale))))
                using(var g=Graphics.FromImage(bmp))
                using(var s=new MemoryStream()){
                    g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    g.DrawImage(image,0,0,bmp.Width,bmp.Height);bmp.Save(s,ImageFormat.Jpeg);
                    if(art.Count>=96)art.Clear();
                    return art[key]=s.ToArray();
                }
            }
        }catch{return null;}
    }
}

partial class Luz {
    long imported80;
    volatile Dictionary<string,ConsoleLibrary80.Entry> covers80=new Dictionary<string,ConsoleLibrary80.Entry>();
    static Shelf102 Import80(List<Shortcut> library){
        var source=nativeShelf160;
        if(source==null)return MergeCatalog152(library,new ConsoleLibrary80.Catalog());
        library.RemoveAll(x=>x.source=="Steam"&&!x.downloading||x.source=="Epic");
        return MergeCatalog152(library,source);
    }
    static Shelf102 MergeCatalog152(List<Shortcut> library,ConsoleLibrary80.Catalog cat){
        var existing=library.GroupBy(a=>a.id).ToDictionary(g=>g.Key,g=>g.First());
        var pictures=new Dictionary<string,ConsoleLibrary80.Entry>();
        // The same display name may denote a demo, DLC or another edition.
        // Preserve duplicate Playnite entries by GUID, never merge by title.
        foreach(var kv in cat.items.OrderBy(x=>x.Key,StringComparer.Ordinal)){
            var e=kv.Value;Shortcut app=null;
            string canonical=StoreKey152(e.source,e.storeId);
            if(canonical!=null&&existing.TryGetValue(canonical,out app)&&(app.game!=null||app.source!=e.source)){
                app=null;canonical=null;
            }
            if(app==null||app.game!=null){
                app=new Shortcut{id=canonical??kv.Key,name=e.name,source=e.source,installed=e.installed};
                library.Add(app);
                existing[app.id]=app;
            }
            app.game=e;app.favorite=e.favorite;app.platform=e.platform;app.seconds=e.seconds;app.plays=e.plays;app.last=e.last;
            app.unlocked=e.unlocked;app.total=e.total;app.downloading|=e.downloading;
            app.cover=!String.IsNullOrEmpty(e.cover)&&(e.native160!=null||new[]{".jpg",".jpeg",".png"}.Any(x=>e.cover.EndsWith(x,StringComparison.OrdinalIgnoreCase)));
            if(app.cover)pictures[app.id]=e;
        }
        return new Shelf102(library,pictures,cat.stamp,cat.invalid);
    }
    string Art80(string id){
        ConsoleLibrary80.Entry e;
        var pictures=currentShelf102==null?covers80:currentShelf102.pictures;
        var data=pictures.TryGetValue(id,out e)?ConsoleLibrary80.Cover(e):null;
        return Json4(new{image=data==null?"":"data:image/jpeg;base64,"+Convert.ToBase64String(data)});
    }
#if !LUMA_PARITY
    static bool Play80(Shortcut app){
        if(app.game==null||!app.installed||app.downloading)return false;
        ConsoleLibrary80.Entry current;
        if(!ConsoleLibrary80.Read().items.TryGetValue(ConsoleLibrary80.Key(app.game.id),out current)||!current.installed||current.downloading)return false;
        if(!File.Exists(PlaynitePath))return false;
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("playnite://playnite/start/"+current.id){UseShellExecute=true});
        return true;
    }
#endif
}
