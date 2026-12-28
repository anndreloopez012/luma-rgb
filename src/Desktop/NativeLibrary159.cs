using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows.Media.Imaging;
using System.Xml;
using Microsoft.Win32;

// The PC owns the launch capabilities. The displayed card only identifies
// a game. Its text, paths and delegate are never trusted at dispatch time.
internal static partial class NativeLibrary159 {
    internal sealed class Entry {
        internal readonly string id,name,source,cover,background;
        internal string guid;
        internal readonly Func<string> start;
        internal string root="",file="",token="";
        internal Entry(string id,string name,string source,string cover,string background,Func<string> launch){
            this.id=id;this.name=Clean(name);this.source=source;this.cover=cover??"";this.background=background??"";
            guid=new Guid(NativeHash("Luma.Store.159/"+id)).ToString("D");start=launch;
        }
    }
    static partial void AppendEmulators(List<Entry> items);
    static partial void MatchEmulator(string exe,int pid,long birth,ref Entry active);
    static readonly object sync=new object();
    static volatile Entry[] catalog=new Entry[0];
#if LUMA_PARITY
    // The one-time converter decodes WebP and AVIF directly through WPF.
    // It must never create Preview before the staged catalog is committed.
    [ThreadStatic] internal static bool decodeInMemory183;
    static readonly string data=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Preview","Library");
#else
    static readonly string data=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"LumaPC\Native159");
#endif
    static readonly string commonData=Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
    static readonly StringComparison insensitive=StringComparison.OrdinalIgnoreCase;
    static string Clean(string value){
        var text=new string((value??"").Take(250).Select(c=>Char.IsControl(c)||Char.GetUnicodeCategory(c)==System.Globalization.UnicodeCategory.Format?' ':c).ToArray());
        return text.Trim();
    }
    internal static string NativeHash(string value){
        using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value)),0,16).Replace("-","").ToLowerInvariant();
    }
    static bool Disk(string path){
        if(String.IsNullOrEmpty(path)||path.Length<3||path.Length>259||!Regex.IsMatch(path,@"\A[A-Za-z]:\\")||
            path.IndexOf(':',2)>=0||!String.Equals(path,Path.GetFullPath(path),insensitive))return false;
        var type=new DriveInfo(path.Substring(0,3)).DriveType;
        return type==DriveType.Fixed||type==DriveType.Removable;
    }
    internal static bool LocalFolder(string path){
        try{
            if(!Disk(path))return false;
            for(var dir=new DirectoryInfo(path);dir!=null;dir=dir.Parent)
                if(!dir.Exists||(dir.Attributes&FileAttributes.ReparsePoint)!=0)return false;
            return true;
        }catch{return false;}
    }
    internal static bool LocalFile(string path,long max){
        try{
            if(!Disk(path))return false;
            var f=new FileInfo(path);
            return f.Exists&&f.Length>0&&f.Length<=max&&(f.Attributes&FileAttributes.ReparsePoint)==0&&LocalFolder(f.DirectoryName);
        }catch{return false;}
    }
    static bool Within(string file,string root){
        return !String.IsNullOrEmpty(file)&&!String.IsNullOrEmpty(root)&&root.Length>3&&file.StartsWith(root.TrimEnd('\\')+@"\",insensitive);
    }
    static bool Pe(string file){
        if(!String.Equals(Path.GetExtension(file),".exe",insensitive)||!LocalFile(file,4L<<30))return false;
        using(var input=new BinaryReader(File.OpenRead(file))){
            if(input.BaseStream.Length<128||input.ReadUInt16()!=0x5a4d)return false;
            input.BaseStream.Position=60;int pos=input.ReadInt32();
            if(pos<64||pos>input.BaseStream.Length-24)return false;
            input.BaseStream.Position=pos;
            if(input.ReadUInt32()!=0x4550)return false;
            input.BaseStream.Position=pos+22;
            return (input.ReadUInt16()&0x2002)==2;
        }
    }
    static IEnumerable<string> Files(string folder,string pattern,int max){
        try{return LocalFolder(folder)?Directory.EnumerateFiles(folder,pattern).Take(max).ToArray():new string[0];}
        catch{return new string[0];}
    }
    static string[] Dirs(string folder,int max){
        try{return LocalFolder(folder)?Directory.EnumerateDirectories(folder).Take(max).ToArray():new string[0];}
        catch{return new string[0];}
    }
    internal static string NativeArt(string path){
        try{
            if(!LocalFile(path,24<<20)||!Regex.IsMatch(path,@"(?i)\.(jpe?g|png|bmp|webp)\z"))return "";
            bool convert=path.EndsWith(".webp",insensitive);
            using(var stream=File.OpenRead(path)){
                byte[] header=new byte[12];
                if(stream.Read(header,0,12)!=12)return "";
                // Epic v2 also caches AVIF images with a .jpg extension.
                if(Encoding.ASCII.GetString(header,4,8)=="ftypavif")convert=true;
                else if(convert){
                    if(Encoding.ASCII.GetString(header,0,4)!="RIFF"||Encoding.ASCII.GetString(header,8,4)!="WEBP")return "";
                }else if(path.EndsWith(".png",insensitive)){
                    if(BitConverter.ToUInt64(header,0)!=0x0a1a0a0d474e5089UL)return "";
                }else if(path.EndsWith(".bmp",insensitive)){
                    if(header[0]!=66||header[1]!=77)return "";
                }else if(header[0]!=0xff||header[1]!=0xd8||header[2]!=0xff)return "";
                stream.Position=0;
                var decoder=BitmapDecoder.Create(stream,BitmapCreateOptions.DelayCreation|BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.None);
                var frame=decoder.Frames[0];
                if(frame.PixelWidth<=0||frame.PixelHeight<=0||frame.PixelWidth>8192||frame.PixelHeight>8192||
                    (long)frame.PixelWidth*frame.PixelHeight>24000000)return "";
                if(!convert)return path;
#if LUMA_PARITY
                if(decodeInMemory183)return path;
#endif
                // WinForms does not decode WebP or AVIF. Convert only known local artwork
                // through Windows' image codecs, never fetch external assets.
                if(!PrepareData())return "";
                string folder=Path.Combine(data,"art");
                Directory.CreateDirectory(folder);
                if(!LocalFolder(folder))return "";
                string dest=Path.Combine(folder,NativeHash(path+":"+stream.Length+":"+File.GetLastWriteTimeUtc(path).Ticks)+".png");
                if(File.Exists(dest))return NativeArt(dest);
                var encoder=new PngBitmapEncoder();encoder.Frames.Add(frame);
                string temp=Path.Combine(folder,Guid.NewGuid().ToString("N")+".tmp");
                try{
                    using(var outFile=new FileStream(temp,FileMode.CreateNew,FileAccess.Write))encoder.Save(outFile);
                    File.Move(temp,dest);
                }finally{if(File.Exists(temp))File.Delete(temp);}
                return NativeArt(dest);
            }
        }catch{return "";}
    }
    static string FirstImage(IEnumerable<string> candidates){
        return candidates.Select(NativeArt).FirstOrDefault(x=>x!="")??"";
    }
    static string SideArt(string folder,bool hero){
        var names=hero?new[]{"background","library_hero","hero"}:new[]{"cover","library_600x900","poster"};
        return FirstImage(names.SelectMany(n=>new[]{".jpg",".png",".jpeg",".webp"}.Select(ext=>Path.Combine(folder,n+ext))));
    }
    internal static Entry[] Merge(IEnumerable<Entry> all){
        var rows=all.Where(e=>e!=null&&e.name!=""&&e.id!=""&&e.start!=null)
            .GroupBy(e=>e.id,StringComparer.Ordinal).Select(g=>g.First()).ToArray();
        // Keep distinct editions with the same display name. Only collapse
        // a manual .exe if the shop already owns this exact executable.
        var owned=new HashSet<string>(rows.Where(e=>e.source!="Local"&&e.file!="").Select(e=>e.file),StringComparer.OrdinalIgnoreCase);
        return rows.Where(e=>e.source!="Local"||!owned.Contains(e.file))
            .OrderBy(e=>e.name,StringComparer.CurrentCultureIgnoreCase).ThenBy(e=>e.id,StringComparer.Ordinal).ToArray();
    }
    internal static Entry[] Read(){
        lock(sync){
            var items=new List<Entry>();
            try{Steam(items);}catch{}
            try{Epic(items);}catch{}
#if LUMA_PARITY
            try{ClassicInstall.LegendaryGames(items);}catch{}
#endif
            try{Gog(items);}catch{}
            try{Xbox(items);}catch{}
            try{Locals(items);}catch{}
            try{AppendEmulators(items);}catch{}
            var list=Merge(items);catalog=list;return (Entry[])list.Clone();
        }
    }
    internal static string Launch(Entry item){
        if(item==null)return "Selecciona un juego.";
        try{
            var indexed=Resolve(Read(),item);
            if(indexed==null)return "Este juego ya no está disponible. Actualiza la biblioteca.";
            return indexed.start();
        }catch{return "No se pudo abrir el juego. Comprueba la instalación y la tienda.";}
    }
    internal static Entry Resolve(IEnumerable<Entry> list,Entry item){
        return item==null?null:list.SingleOrDefault(e=>e.id==item.id&&e.source==item.source&&e.guid==item.guid);
    }
    internal static Entry Active(string exe,int pid,long birth){
        try{
            if(pid<=4||birth<=0||!GameExit155.Eligible(exe))return null;
            using(var game=Process.GetProcessById(pid)){
                if(game.StartTime.ToUniversalTime().Ticks!=birth||!String.Equals(game.MainModule.FileName,exe,insensitive))return null;
                Entry active=null;
                MatchEmulator(exe,pid,birth,ref active);
                if(active!=null)return game.HasExited?null:active;
                var list=catalog;
                var exact=list.Where(e=>e.file!=""&&String.Equals(e.file,exe,insensitive)).Take(2).ToArray();
                if(exact.Length!=0)return exact.Length==1&&!game.HasExited?exact[0]:null;
                var roots=list.Where(e=>Within(exe,e.root)).Take(2).ToArray();
                if(roots.Length!=1||!LocalFile(exe,4L<<30))return null;
                active=roots[0];
                if(active.source=="Steam"&&Convert.ToString(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","RunningAppID",0))!=active.token)return null;
                return game.HasExited?null:active;
            }
        }catch{return null;}
    }
    static string Start(string file,string args,string working=null){
        using(var p=Process.Start(new ProcessStartInfo(file,args){UseShellExecute=false,WorkingDirectory=working??Path.GetDirectoryName(file)}))
            return p==null?"No se pudo iniciar el juego.":"";
    }

    static string SteamArt(string cache,string id,bool hero){
        var folder=Path.Combine(cache,id);
        var dirs=Dirs(folder,48).Where(d=>Regex.IsMatch(Path.GetFileName(d),@"\A[0-9a-fA-F]{32,64}\z"))
            .OrderByDescending(d=>Directory.GetLastWriteTimeUtc(d)).Concat(new[]{folder}).ToArray();
        var names=hero?new[]{"library_hero","library_header","header"}:new[]{"library_600x900","library_capsule","library_header","header"};
        foreach(var name in names){
            var files=dirs.SelectMany(d=>Files(d,name+"*.jpg",32)).Where(f=>
                Regex.IsMatch(Path.GetFileName(f),@"\A"+name+@"(?:_(?!blur)[a-z0-9-]{2,22})?\.jpg\z",RegexOptions.IgnoreCase));
            var chosen=FirstImage(files.OrderBy(f=>{
                var stem=Path.GetFileNameWithoutExtension(f);
                return stem.EndsWith("_latam")?0:stem.EndsWith("_spanish")?1:stem==name?2:3;
            }).Concat(new[]{Path.Combine(cache,id+"_"+name+".jpg")}));
            if(chosen!="")return chosen;
        }
        return "";
    }
    static string Field(string text,string key){
        return Regex.Match(text,"(?im)^\\s*\""+key+"\"\\s+\"([^\"\\r\\n]*)\"").Groups[1].Value.Replace(@"\\",@"\");
    }
    internal static Entry SteamGame(string manifest,string steam){
        string id=Regex.Match(Path.GetFileName(manifest),@"(?i)\Aappmanifest_([1-9][0-9]{0,9})\.acf\z").Groups[1].Value;
        uint num;
        if(!UInt32.TryParse(id,out num)||id=="228980"||!LocalFile(manifest,1<<20))return null;
        string text=File.ReadAllText(manifest),folder=Field(text,"installdir"),name=Field(text,"name");
        int flags;
        if(Field(text,"appid")!=id||!Int32.TryParse(Field(text,"StateFlags"),out flags)||(flags&4)==0||
            (flags&1)!=0||folder==""||folder=="."||folder==".."||folder.IndexOfAny(Path.GetInvalidFileNameChars())>=0)return null;
        long size,loaded;
        if(long.TryParse(Field(text,"BytesToDownload"),out size)&&size>0&&long.TryParse(Field(text,"BytesDownloaded"),out loaded)&&size>loaded)return null;
        string root=Path.Combine(Path.GetDirectoryName(manifest),"common",folder);
        if(!LocalFolder(root)||Regex.IsMatch(folder,@"(?i)\A(Steamworks Shared|SteamVR|Steam Controller Configs|wallpaper_engine|SteamLinuxRuntime.*)\z"))return null;
        string cache=Path.Combine(steam,@"appcache\librarycache");
        return new Entry("steam_"+id,name,"Steam",SteamArt(cache,id,false),SteamArt(cache,id,true),
            ()=>Store("steam","steam.exe","-applaunch "+id,steam)){root=root,token=id};
    }
    static void Steam(List<Entry> items){
        var path=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath","") as string;
        if(String.IsNullOrEmpty(path))return;
        string root=path.Replace('/','\\');
        if(!LocalFolder(root))return;
        var folders=new HashSet<string>(StringComparer.OrdinalIgnoreCase){root};
        string meta=Path.Combine(root,@"steamapps\libraryfolders.vdf");
        if(LocalFile(meta,2<<20))foreach(var line in File.ReadLines(meta).Take(65000)){
            var folder=Field(line,"path");
            if(folder!=""&&LocalFolder(folder))folders.Add(folder);
        }
        foreach(var dir in folders.Take(64))foreach(var manifest in Files(Path.Combine(dir,"steamapps"),"appmanifest_*.acf",8192))
            try{var row=SteamGame(manifest,root);if(row!=null)items.Add(row);}catch{}
    }

    [DllImport("shlwapi.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern int AssocQueryStringW(uint flags,uint kind,string scheme,string verb,StringBuilder buffer,ref uint size);
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct TrustFile {
        internal uint size;
        [MarshalAs(UnmanagedType.LPWStr)]internal string path;
        internal IntPtr handle,subject;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct TrustOptions {
        internal uint size;
        internal IntPtr policy,client;
        internal uint ui,revocation,choice;
        internal IntPtr file;
        internal uint action;
        internal IntPtr state,url;
        internal uint flags,context;
        internal IntPtr signature;
    }
    [DllImport("wintrust.dll",ExactSpelling=true)]
    static extern int WinVerifyTrust(IntPtr hwnd,ref Guid action,ref TrustOptions options);
    static bool SignedBy(string path,string expected){
        var file=new TrustFile{size=(uint)Marshal.SizeOf(typeof(TrustFile)),path=path};
        var info=Marshal.AllocHGlobal((int)file.size);
        try{
            Marshal.StructureToPtr(file,info,false);
            var action=new Guid("00aac56b-cd44-11d0-8cc2-00c04fc295ee");
            // WTD_UI_NONE, WTD_CHOICE_FILE, WTD_CACHE_ONLY_URL_RETRIEVAL.
            var settings=new TrustOptions{size=(uint)Marshal.SizeOf(typeof(TrustOptions)),ui=2,choice=1,file=info,flags=0x1000};
            if(WinVerifyTrust(new IntPtr(-1),ref action,ref settings)!=0)return false;
            using(var leaf=X509Certificate.CreateFromSignedFile(path))
            using(var signer=new X509Certificate2(leaf))
                return Regex.IsMatch(signer.GetNameInfo(X509NameType.SimpleName,false),expected,RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        }finally{Marshal.DestroyStructure(info,typeof(TrustFile));Marshal.FreeHGlobal(info);}
    }
    internal static string StoreFile159(string scheme,string registered,string steamRoot){
        if(!String.IsNullOrEmpty(registered)&&LocalFile(registered,4L<<30))return registered;
        if(scheme!="steam"||!LocalFolder(steamRoot))return "";
        string file=Path.Combine(steamRoot,"steam.exe");
        return LocalFile(file,4L<<30)?file:"";
    }
    static string Store(string scheme,string executable,string args,string steamRoot=null){
        uint size=32768;
        var path=new StringBuilder((int)size);
        string registered=AssocQueryStringW(0x1000,2,scheme,"open",path,ref size)==0?path.ToString():"";
        // A missing protocol does not invalidate a signed Steam installation.
        // Both routes pass exactly the same PE and Authenticode checks below.
        string file=StoreFile159(scheme,registered,steamRoot);
        if(file=="")return "Instala o repara el cliente de la tienda.";
        string publisher=scheme=="steam"?@"\AValve (Corp\.?|Corporation)\z":@"\AEpic Games,? Inc\.?\z";
        if(!String.Equals(Path.GetFileName(file),executable,insensitive)||!Pe(file))return "Revisa la aplicación de la tienda.";
        using(var guard=File.OpenRead(file)){
            if(!SignedBy(file,publisher))return "Windows no validó la firma de la tienda.";
            return Start(file,args);
        }
    }
    static Dictionary<string,object> Metadata(string file){
        if(!LocalFile(file,2<<20))return null;
        return new JavaScriptSerializer{RecursionLimit=32}.Deserialize<Dictionary<string,object>>(File.ReadAllText(file));
    }
    static string Value(Dictionary<string,object> obj,string key){
        object raw;return obj!=null&&obj.TryGetValue(key,out raw)?raw as string??"":"";
    }
    internal static bool SafeProduct(string id){
        return Regex.IsMatch(id??"",@"\A[A-Za-z0-9][A-Za-z0-9_-]{0,127}\z");
    }
    internal static Entry EpicGame(string manifest){
        var doc=Metadata(manifest);
        string ns=Value(doc,"CatalogNamespace"),catalogId=Value(doc,"CatalogItemId"),product=Value(doc,"AppName"),
            main=Value(doc,"MainGameAppName"),root=Value(doc,"InstallLocation").Replace('/','\\').TrimEnd('\\'),
            exe=Value(doc,"LaunchExecutable").Replace('/','\\'),title=Value(doc,"DisplayName");
        object incomplete;
        if(!SafeProduct(ns)||!SafeProduct(catalogId)||!SafeProduct(product)||main!=""&&main!=product||
            doc.TryGetValue("bIsIncompleteInstall",out incomplete)&&!false.Equals(incomplete)||
            !LocalFolder(root)||root.Length<=3||String.IsNullOrEmpty(exe)||Path.IsPathRooted(exe))return null;
        return EpicInstall159(ns,catalogId,product,root,exe,title,"","");
    }
    static Entry EpicInstall159(string ns,string catalogId,string product,string root,string exe,string title,string cover,string wall){
        if(!SafeProduct(ns)||!SafeProduct(catalogId)||!SafeProduct(product)||!LocalFolder(root)||root.Length<=3||
            String.IsNullOrEmpty(exe)||Path.IsPathRooted(exe))return null;
        string file=Path.Combine(root,exe);
        if(!Within(file,root)||!Pe(file))return null;
        string url="com.epicgames.launcher://apps/"+ns+"%3A"+catalogId+"%3A"+product+"?action=launch&silent=true";
        return new Entry("epic_"+NativeHash(product),title,"Epic",cover==""?SideArt(root,false):cover,wall==""?SideArt(root,true):wall,
            ()=>Store("com.epicgames.launcher","EpicGamesLauncher.exe",url)){file=file,root=root,token=product};
    }
    static void Epic(List<Entry> items){
        var egl=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"com.epicgames.eglv2");
        try{
            var configured=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Epic Games\EpicGamesLauncher","AppDataPath","") as string;
            if(LocalFolder(configured)&&LocalFile(Path.Combine(configured,"installations.jsonl"),16<<20))egl=configured;
        }catch{}
        if(LocalFile(Path.Combine(egl,"installations.jsonl"),16<<20)){
            items.AddRange(EpicV2159(egl));return;
        }
        var folder=Path.Combine(commonData,@"Epic\EpicGamesLauncher\Data\Manifests");
        foreach(string file in Files(folder,"*.item",8192))
            try{var item=EpicGame(file);if(item!=null)items.Add(item);}catch{}
    }

    static string GogImage(string[] caches,string id,bool hero){
        string mask=hero?"*_glx_bg_top_padding_*.webp":"*_glx_vertical_cover.webp";
        var candidates=caches.SelectMany(cache=>Files(Path.Combine(cache,"gog",id),mask,12));
        return FirstImage(candidates);
    }
    internal static string GogWorking159(string root,string file,string requested){
        string candidate=(requested??"").TrimEnd('\\');
        if((String.Equals(root.TrimEnd('\\'),candidate,insensitive)||Within(candidate,root))&&LocalFolder(candidate))
            return candidate;
        return Path.GetDirectoryName(file);
    }
    internal static Entry GogGame(string id,string title,string folder,string file,string[] caches,string working=null){
        if(!Regex.IsMatch(id??"",@"\A[1-9][0-9]{0,18}\z")||!LocalFolder(folder)||!Within(file,folder)||!Pe(file))return null;
        string info=Path.Combine(folder,"goggame-"+id+".info");
        var obj=Metadata(info);
        if(Value(obj,"gameId")!=id||Value(obj,"rootGameId")!=""&&Value(obj,"rootGameId")!=id)return null;
        var cover=GogImage(caches,id,false);var background=GogImage(caches,id,true);
        // Only HKLM's registered executable in the game's own folder.
        // Never use playTasks, command lines or working directories from JSON.
        return new Entry("gog_"+id,title,"GOG",cover!=""?cover:SideArt(folder,false),
            background!=""?background:SideArt(folder,true),()=>Start(file,"",GogWorking159(folder,file,working))){file=file,root=folder,token=id};
    }
    static string KeyValue(RegistryKey key,string name){
        return key.GetValue(name,null,RegistryValueOptions.DoNotExpandEnvironmentNames) as string??"";
    }
    static void Gog(List<Entry> items){
        // Only inspect product image folders, not Galaxy's user or browser data.
        var caches=Dirs(Path.Combine(commonData,@"GOG.com\Galaxy\webcache"),128)
            .Where(d=>Regex.IsMatch(Path.GetFileName(d),@"\A[0-9]+\z")).ToArray();
        foreach(var view in new[]{RegistryView.Registry32,RegistryView.Registry64})
        using(var hive=RegistryKey.OpenBaseKey(RegistryHive.LocalMachine,view))
        using(var games=hive.OpenSubKey(@"SOFTWARE\GOG.com\Games")){
            if(games==null)continue;
            foreach(string id in games.GetSubKeyNames().Take(8192))try{
                using(var key=games.OpenSubKey(id)){
                    if(key==null||KeyValue(key,"gameID")!=id)continue;
                    string working=KeyValue(key,"workingDir");
                    if(working=="")working=KeyValue(key,"WorkingDirectory");
                    var game=GogGame(id,KeyValue(key,"gameName"),KeyValue(key,"path"),KeyValue(key,"exe"),caches,working);
                    if(game!=null)items.Add(game);
                }
            }catch{}
        }
    }
    static bool PrepareData(){
        try{
            string parent=Path.GetDirectoryName(data);
            if(!LocalFolder(Path.GetDirectoryName(parent)))return false;
            Directory.CreateDirectory(parent);
            if(!LocalFolder(parent))return false;
            Directory.CreateDirectory(data);
            return LocalFolder(data);
        }catch{return false;}
    }
    // Only the local file picker calls AddLocal. Do not accept external
    // command lines, URLs, shortcut targets or untrusted catalog paths.
    static readonly string localList=Path.Combine(data,"local.dat");
    static readonly byte[] scope=Encoding.UTF8.GetBytes("Luma.LocalGame.159");
    static string[] LocalPaths(){
        if(!File.Exists(localList))return new string[0];
        if(!LocalFile(localList,1<<20))throw new InvalidDataException();
        var clear=ProtectedData.Unprotect(File.ReadAllBytes(localList),scope,DataProtectionScope.CurrentUser);
        return new JavaScriptSerializer().Deserialize<string[]>(Encoding.UTF8.GetString(clear));
    }
    static void SaveLocal(IEnumerable<string> selected){
        string temp=Path.Combine(data,Guid.NewGuid().ToString("N")+".tmp");
        var bytes=Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(selected.ToArray()));
        var blob=ProtectedData.Protect(bytes,scope,DataProtectionScope.CurrentUser);
        if(blob.Length>1<<20||!PrepareData())throw new IOException();
        try{
            using(var f=new FileStream(temp,FileMode.CreateNew,FileAccess.Write))f.Write(blob,0,blob.Length);
            if(File.Exists(localList))File.Replace(temp,localList,null);else File.Move(temp,localList);
        }finally{if(File.Exists(temp))File.Delete(temp);}
    }
    static string LocalId(string file){return "local_"+NativeHash(file.ToUpperInvariant());}
    internal static bool LocalAllowed(string file){
        try{return Pe(file)&&GameExit155.Eligible(file);}catch{return false;}
    }
    internal static string AddLocal(string absoluteExePath){
        if(!LocalAllowed(absoluteExePath))return "Elige el .exe local del juego, sin accesos directos.";
        lock(sync)try{
            var list=LocalPaths();
            if(list.Contains(absoluteExePath,StringComparer.OrdinalIgnoreCase)||
                catalog.Any(e=>String.Equals(e.file,absoluteExePath,insensitive)||Within(absoluteExePath,e.root)))return "Ese juego ya forma parte de la biblioteca.";
            SaveLocal(list.Concat(new[]{absoluteExePath}));return "";
        }catch{return "No se pudo guardar el acceso local.";}
    }
    internal static string RemoveLocal(Entry item){
        if(item==null||item.source!="Local")return "Solo puedes quitar juegos añadidos a mano.";
        lock(sync)try{
            var paths=LocalPaths();var next=paths.Where(file=>LocalId(file)!=item.id).ToArray();
            if(next.Length==paths.Length)return "El juego ya no figura en la biblioteca.";
            SaveLocal(next);return "";
        }catch{return "No se pudo quitar el acceso local.";}
    }
    static void Locals(List<Entry> items){
        foreach(string file in LocalPaths())try{
            if(!LocalAllowed(file))continue;
            var folder=Path.GetDirectoryName(file);
            var title=Path.GetFileNameWithoutExtension(file);
            string label=FileVersionInfo.GetVersionInfo(file).ProductName;
            if(!String.IsNullOrWhiteSpace(label))title=label;
            items.Add(new Entry(LocalId(file),title,"Local",SideArt(folder,false),SideArt(folder,true),
                ()=>Start(file,"")){file=file});
        }catch{}
    }

    [ComImport,Guid("2e941141-7f97-4756-ba1d-9decde894a3d"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IActivation159 {
        [PreserveSig]int ActivateApplication([MarshalAs(UnmanagedType.LPWStr)]string id,
            [MarshalAs(UnmanagedType.LPWStr)]string args,uint options,out uint pid);
    }
    static string OpenXbox(string app){
        object activator=Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("45ba127d-10a8-46ea-8ab7-56ea9078943c")));
        try{
            uint pid;
            return ((IActivation159)activator).ActivateApplication(app,null,0,out pid)==0?"":"Abre Xbox y comprueba la licencia del juego.";
        }finally{Marshal.ReleaseComObject(activator);}
    }
    static object Property159(object item,string key){return item.GetType().GetProperty(key).GetValue(item,null);}
    static XmlDocument Config159(string file){
        if(!LocalFile(file,2<<20))return null;
        var doc=new XmlDocument{XmlResolver=null};
        using(var reader=XmlReader.Create(file,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=2<<20}))doc.Load(reader);
        return doc;
    }
    internal static Entry PackageGame(string folder,string family,string title){
        // Only registered PC game packages whose launch identifier agrees
        // across MicrosoftGame.config and AppxManifest.xml. Never run their
        // executable or arguments directly. Let Windows check the license.
        if(!Regex.IsMatch(family??"",@"\A[A-Za-z0-9.-]{3,50}_[A-Za-z0-9]{13}\z"))return null;
        var cfg=Config159(Path.Combine(folder,"MicrosoftGame.config"));
        if(cfg==null)return null;
        var manifest=Config159(Path.Combine(folder,"AppxManifest.xml"));
        if(manifest==null)return null;
        var applications=manifest.SelectNodes("//*[local-name()='Applications']/*[local-name()='Application']").Cast<XmlElement>().ToArray();
        foreach(XmlElement exe in cfg.SelectNodes("//*[local-name()='ExecutableList']/*[local-name()='Executable']")){
            string id=exe.GetAttribute("Id"),leaf=exe.GetAttribute("Name").Replace('/','\\');
            string familyTarget=exe.GetAttribute("TargetDeviceFamily"),dev=exe.GetAttribute("IsDevOnly");
            if(leaf==""||Path.IsPathRooted(leaf)||familyTarget!=""&&!familyTarget.Equals("PC",insensitive)||
                dev!=""&&dev!="0"&&!dev.Equals("false",insensitive))continue;
            // GDK may generate the application Id. Do not guess Game0 or use
            // the first app. Only take a unique matching packaged executable.
            if(id==""){
                var matches=applications.Where(a=>String.Equals(a.GetAttribute("Executable").Replace('/','\\'),leaf,insensitive)).Take(2).ToArray();
                if(matches.Length!=1)continue;
                id=matches[0].GetAttribute("Id");
            }
            if(!Regex.IsMatch(id,@"\A[A-Za-z0-9.]{1,64}\z")||applications.Count(a=>a.GetAttribute("Id")==id)!=1)continue;
            string path=Path.Combine(folder,leaf);
            if(!Within(path,folder)||!Pe(path))continue;
            string app=family+"!"+id;
            var art=cfg.SelectSingleNode("//*[local-name()='ShellVisuals']") as XmlElement;
            string cover="",wall="";
            if(art!=null){
                Func<string,string> image=key=>{
                    string relative=art.GetAttribute(key).Replace('/','\\');
                    if(relative==""||Path.IsPathRooted(relative))return "";
                    var file=Path.Combine(folder,relative);
                    return Within(file,folder)?NativeArt(file):"";
                };
                cover=image("Square480x480Logo");
                if(cover=="")cover=image("Square150x150Logo");
                wall=image("Wide310x150Logo");
            }
            return new Entry("xbox_"+NativeHash(app),title,"Xbox",cover,wall,()=>OpenXbox(app)){token=app,file=path,root=folder};
        }
        return null;
    }
    static void Xbox(List<Entry> items){
        var manager=Type.GetType("Windows.Management.Deployment.PackageManager, Windows.Management.Deployment, ContentType=WindowsRuntime",true);
        var packages=(IEnumerable)manager.GetMethod("FindPackagesForUser",new[]{typeof(string)}).Invoke(Activator.CreateInstance(manager),new object[]{""});
        foreach(var pkg in packages)try{
            if((bool)Property159(pkg,"IsFramework")||(bool)Property159(pkg,"IsResourcePackage"))continue;
            string dir=(string)Property159(Property159(pkg,"InstalledLocation"),"Path");
            if(!File.Exists(Path.Combine(dir,"MicrosoftGame.config")))continue;
            var game=PackageGame(dir,(string)Property159(Property159(pkg,"Id"),"FamilyName"),(string)Property159(pkg,"DisplayName"));
            if(game!=null)items.Add(game);
        }catch{}
    }
}
