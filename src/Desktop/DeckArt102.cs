using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Win32;

partial class Luz {
    // The peer supplies only an existing ID, never a file name, shell name or URI.
    // Shortcuts are read as data, without Resolve, launch, arguments or web calls.
    [ComImport,Guid("000214F9-0000-0000-C000-000000000046"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IconLink102 {
        void GetPath([Out,MarshalAs(UnmanagedType.LPWStr)] StringBuilder path,int cap,IntPtr data,uint flags);
        void GetIDList();void SetIDList();void GetDescription();void SetDescription();
        void GetWorkingDirectory();void SetWorkingDirectory();
        void GetArguments([Out,MarshalAs(UnmanagedType.LPWStr)] StringBuilder args,int cap);void SetArguments();
        void GetHotkey();void SetHotkey();void GetShowCmd();void SetShowCmd();
        void GetIconLocation([Out,MarshalAs(UnmanagedType.LPWStr)] StringBuilder path,int cap,out int index);
    }
    [ComImport,Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface TileFactory102 {
        [PreserveSig]int GetImage(Size size,uint flags,out IntPtr bitmap);
    }
    [DllImport("shell32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern int SHCreateItemFromParsingName(string path,IntPtr context,ref Guid iid,out TileFactory102 item);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern uint PrivateExtractIconsW(string path,int index,int w,int h,out IntPtr icon,IntPtr resource,uint count,uint flags);
    [DllImport("user32.dll",EntryPoint="DestroyIcon")]static extern bool FreeIcon102(IntPtr h);
    [DllImport("gdi32.dll",EntryPoint="DeleteObject")]static extern bool FreeTile102(IntPtr h);

    internal static bool IconPath102(string path){
        if(String.IsNullOrWhiteSpace(path)||path.Length>512||path.Length<4||path[1]!=':'||!Char.IsLetter(path[0])||
           (path[2]!='\\'&&path[2]!='/')||path.IndexOf(':',2)>=0)return false;
        try{
            path=Path.GetFullPath(path);
            if(new DriveInfo(Path.GetPathRoot(path)).DriveType!=DriveType.Fixed)return false;
            var ext=Path.GetExtension(path).ToLowerInvariant();
            if(ext!=".exe"&&ext!=".ico"&&ext!=".dll"&&ext!=".lnk")return false;
            string parent=Path.GetPathRoot(path);
            foreach(string part in path.Substring(parent.Length).Split('\\')){
                parent=Path.Combine(parent,part);
                if((File.GetAttributes(parent)&FileAttributes.ReparsePoint)!=0)return false;
            }
            return File.Exists(path);
        }catch{return false;}
    }
    static Bitmap Extract102(string path,int index){
        if(String.IsNullOrWhiteSpace(path))return null;
        path=Environment.ExpandEnvironmentVariables(path.Trim('"'));
        if(!IconPath102(path)||path.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase))return null;
        IntPtr handle=IntPtr.Zero;
        try{
            if(PrivateExtractIconsW(path,index,80,80,out handle,IntPtr.Zero,1,0)!=1||handle==IntPtr.Zero)return null;
            using(var icon=Icon.FromHandle(handle))return icon.ToBitmap();
        }finally{if(handle!=IntPtr.Zero)FreeIcon102(handle);}
    }
    static Bitmap LinkIcon102(string file){
        if(!IconPath102(file))return null;
        var obj=Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("00021401-0000-0000-C000-000000000046")));
        try{
            ((IPersistFile)obj).Load(file,0);
            var link=(IconLink102)obj;
            int index;
            var path=new StringBuilder(1024);
            link.GetIconLocation(path,path.Capacity,out index);
            var image=Extract102(path.ToString(),index);
            if(image!=null)return image;
            path.Clear();
            link.GetPath(path,path.Capacity,IntPtr.Zero,4);
            return Extract102(path.ToString(),0);
        }finally{Marshal.ReleaseComObject(obj);}
    }
    static Bitmap Tile102(string name){
        Guid iid=typeof(TileFactory102).GUID;
        TileFactory102 item=null;IntPtr tile=IntPtr.Zero;
        try{
            if(SHCreateItemFromParsingName(@"shell:AppsFolder\"+name,IntPtr.Zero,ref iid,out item)!=0||item==null||
                item.GetImage(new Size(80,80),5,out tile)!=0||tile==IntPtr.Zero)return null;
            using(var raw=Image.FromHbitmap(tile)){
                var rect=new Rectangle(0,0,raw.Width,raw.Height);
                var data=raw.LockBits(rect,ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
                try{
                    using(var argb=new Bitmap(raw.Width,raw.Height,data.Stride,PixelFormat.Format32bppPArgb,data.Scan0))
                        return new Bitmap(argb);
                }finally{raw.UnlockBits(data);}
            }
        }finally{if(tile!=IntPtr.Zero)FreeTile102(tile);if(item!=null)Marshal.ReleaseComObject(item);}
    }
    // A web-only music shortcut has no local executable or packaged asset.
    static Bitmap WebPlayer102(){
        var image=new Bitmap(80,80);
        using(var g=Graphics.FromImage(image))
        using(var fill=new LinearGradientBrush(new Rectangle(0,0,80,80),Color.FromArgb(74,236,169),Color.FromArgb(18,175,109),65f))
        using(var ink=new SolidBrush(Color.FromArgb(13,36,39))){
            g.SmoothingMode=SmoothingMode.AntiAlias;g.FillEllipse(fill,1,1,78,78);
            g.FillPolygon(ink,new[]{new Point(30,26),new Point(58,19),new Point(58,30),new Point(30,37)});
            g.FillRectangle(ink,30,28,5,26);g.FillRectangle(ink,53,24,5,25);
            g.FillEllipse(ink,17,48,18,14);g.FillEllipse(ink,40,43,18,14);
        }
        return image;
    }
    static Bitmap ApplicationArt102(Shortcut app){
        if(app.id=="xbox")return Tile102("Microsoft.GamingApp_8wekyb3d8bbwe!Microsoft.Xbox.App");
        if(app.id=="steam")return Extract102(ProtocolExecutable152("steam")??(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamExe","") as string),0);
        if(app.id=="spotify"){
            var img=Extract102(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),@"Spotify\Spotify.exe"),0);
            if(img==null)try{img=Tile102("SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify");}catch(COMException){}
            return img??WebPlayer102();
        }
        if(app.id=="discord"&&app.target=="discord://")return Extract102(ProtocolExecutable152("discord"),0);
        if(app.id=="code"&&app.target=="vscode://")return Extract102(ProtocolExecutable152("vscode"),0);
        return app.target.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase)?LinkIcon102(app.target):Extract102(app.target,0);
    }
    static byte[] MakeIcon102(Shortcut app){
        if(!app.icon102)return ConsoleLibrary80.Cover(app.game);
        using(var img=ApplicationArt102(app)){
            if(img==null||img.Width<1||img.Height<1)return null;
            using(var buffer=new MemoryStream()){
                img.Save(buffer,ImageFormat.Png);
                return buffer.Length<=65536?buffer.ToArray():null;
            }
        }
    }
    readonly object iconsGate102=new object();
    readonly Dictionary<string,byte[]> iconFiles102=new Dictionary<string,byte[]>();
    readonly Queue<string> order102=new Queue<string>();
    static string CacheKey102(Shortcut item,long stamp){
        return item.id+"|"+(item.icon102?item.target+"|"+(DateTime.UtcNow.Ticks/TimeSpan.TicksPerMinute/10).ToString():stamp.ToString());
    }
    byte[] GetIcon102(Shortcut app,string key){
        lock(iconsGate102){
            byte[] bytes;
            if(iconFiles102.TryGetValue(key,out bytes))return bytes;
            try{bytes=MakeIcon102(app);}catch{bytes=null;}
            while(order102.Count>=96)iconFiles102.Remove(order102.Dequeue());
            order102.Enqueue(key);iconFiles102.Add(key,bytes);
            return bytes;
        }
    }
    static bool KnownId102(string id){
        return id!=null&&id.Length>0&&id.Length<=48&&id.All(c=>c=='_'||c=='-'||c>='a'&&c<='z'||c>='A'&&c<='Z'||c>='0'&&c<='9');
    }
    string IconResponse102(string id){
        if(!KnownId102(id))return null;
        var snapshot=Acquire102(false);
        Shortcut app;
        if(snapshot==null||!snapshot.byId.TryGetValue(id,out app))return "{\"image\":\"\"}";
        byte[] bytes=GetIcon102(app,CacheKey102(app,snapshot.stamp));
        return Json4(new{image=bytes==null?"":(app.icon102?"data:image/png;base64,":"data:image/jpeg;base64,")+Convert.ToBase64String(bytes)});
    }
    // Only the UI thread touches GDI objects. At most one decode task runs
    // per window, and cache eviction never disposes an image during Paint.
    event Action DeckIconsReady102;
    readonly Dictionary<string,Bitmap> deckArt102=new Dictionary<string,Bitmap>();
    readonly Queue<string> paintOrder102=new Queue<string>();
    readonly HashSet<string> waiting102=new HashSet<string>();
    readonly Queue<KeyValuePair<string,Shortcut>> jobs102=new Queue<KeyValuePair<string,Shortcut>>();
    bool processing102,artClosed102;
    Image DeckIcon102(string command){
        if(artClosed102||String.IsNullOrEmpty(command))return null;
        var id=command.StartsWith("app",StringComparison.Ordinal)?command.Substring(3):command;
        Shortcut app;
        var snapshot=currentShelf102;
        if(snapshot==null||!snapshot.byId.TryGetValue(id,out app)||(!app.icon102&&!app.cover))return null;
        return CachedArt102(app,snapshot.stamp);
    }
    Image CachedArt102(Shortcut app,long stamp){
        string key=CacheKey102(app,stamp);Bitmap image;
        if(deckArt102.TryGetValue(key,out image))return image;
        if(IsHandleCreated&&waiting102.Count<48&&waiting102.Add(key)){
            jobs102.Enqueue(new KeyValuePair<string,Shortcut>(key,app));
            if(!processing102)DrawNext102();
        }
        return null;
    }
    async void DrawNext102(){
        processing102=true;
        try{
            await Task.Yield();
            while(!artClosed102&&jobs102.Count>0){
                var pair=jobs102.Dequeue();
                byte[] bytes=await Task.Run(()=>GetIcon102(pair.Value,pair.Key));
                waiting102.Remove(pair.Key);
                if(artClosed102||stop||IsDisposed||Disposing)return;
                Bitmap image=null;
                if(bytes!=null)try{
                    using(var data=new MemoryStream(bytes))
                    using(var source=Image.FromStream(data))image=new Bitmap(source);
                }catch{image=null;}
                while(paintOrder102.Count>=96){
                    string oldest=paintOrder102.Dequeue();var old=deckArt102[oldest];
                    if(old!=null)old.Dispose();deckArt102.Remove(oldest);
                }
                paintOrder102.Enqueue(pair.Key);deckArt102[pair.Key]=image;
                if(jobs102.Count==0||paintOrder102.Count%6==0){
                    var changed=DeckIconsReady102;if(changed!=null)changed();
                    if(Visible&&desktopTab==3)Render();
                }
            }
        }catch(ObjectDisposedException){}catch(InvalidOperationException){}
        finally{processing102=false;}
    }
    void ClearDeckIcons102(){
        artClosed102=true;
        foreach(var bmp in deckArt102.Values)if(bmp!=null)bmp.Dispose();
        paintOrder102.Clear();deckArt102.Clear();jobs102.Clear();waiting102.Clear();
    }
}
