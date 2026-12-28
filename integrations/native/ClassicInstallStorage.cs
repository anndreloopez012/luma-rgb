using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Entry=NativeLibrary159.Entry;
using Library=NativeLibrary159;
using Dict=System.Collections.Generic.Dictionary<string,object>;

// The same local paths and catalog IDs as the native launch engine. A folder
// read from a client is never permission to install there or modify the client.
internal static partial class NativeStores160 {
    internal static bool CurrentEpic161(Entry game){
        try{
            if(!IsRemote(game)||IsEpicExtra178(game)||game.source!="Epic"||game.id!=KeyOf("Epic",game.token)||String.IsNullOrEmpty(game.id))return false;
            if(CanInstall(game))return Validate(game)!=null;
            // A migrated card without a cached EGL catalog ID cannot initiate
            // a store URI. Legendary can still verify this exact app itself.
            if(Library.Read().Any(g=>g.id==game.id))return false;
            lock(gate){
                var saved=Saved().SingleOrDefault(t=>t.Key==game.id);
                // A portable entry may be reviewed by Legendary in exactly the
                // same way as the original local import. It cannot create an
                // Epic Launcher URI, provide a session or authorize any install.
                if(saved==null){
                    var supplemental=new Dictionary<string,Title>();
                    AddLists176(supplemental,new HashSet<string>(),"Epic");
                    supplemental.TryGetValue(game.id,out saved);
                }
                return saved!=null&&saved.source==game.source&&saved.token==game.token&&saved.name==game.name&&
                    Card(saved,"","").guid==game.guid;
            }
        }catch{return false;}
    }
    internal static string[] SteamLibraries161(){
        try{
            var first=SteamRoot();
            return String.IsNullOrEmpty(first)?new string[0]:Library.SteamFolders160(first)
                .Select(x=>Path.Combine(x,@"steamapps\common")).Where(Library.LocalFolder).ToArray();
        }catch{return new string[0];}
    }
}

internal sealed partial class ClassicInstall {
    const long GiB=1073741824L;
    static readonly StringComparer CI=StringComparer.OrdinalIgnoreCase;
    static string Size(long n){
        return n>=GiB?(n/(double)GiB).ToString("0.0")+" GiB":(n/1048576d).ToString("0.0")+" MiB";
    }
    static bool Enough(long free,long need){return need>0&&free>=need&&free-need>=GiB;}
    sealed class Disk {
        internal string root,known,suggested;
        internal long free,total;
        internal string Letter{get{return root.Substring(0,2);}}
    }
    static string Profile{get{return Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);}}
    static bool Id(string id){
        return !String.IsNullOrEmpty(id)&&Regex.IsMatch(id,@"\A[a-zA-Z0-9][a-zA-Z0-9_-]{0,127}\z")&&
            !Regex.IsMatch(id,@"\A(?:nul|con|aux|prn|com[0-9]|lpt[0-9])\z",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    }
    static bool Allowed(string path,string root){
        try{
            if(path==null||path.Length<4||path.Length>200||!Regex.IsMatch(path,@"\A[A-Za-z]:\\")||
                !CI.Equals(root,path.Substring(0,3))||path.IndexOf('/')>=0||path.Contains("~")||
                !CI.Equals(path,Path.GetFullPath(path)))return false;
            string[] parts=path.Substring(3).Split('\\');
            foreach(var p in parts){
                if(p.Length==0||p!=p.Trim()||p[0]=='$'||p[0]=='.'||p.EndsWith(".")||
                    p.IndexOfAny(Path.GetInvalidFileNameChars())>=0||
                    Regex.IsMatch(p,@"\A(?:con|prn|aux|nul|com[0-9¹²³]|lpt[0-9¹²³])(?:\.|\z)",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant))return false;
            }
            if(Regex.IsMatch(parts[0],@"\A(?:Windows|System Volume Information|WindowsApps|WpSystem|ProgramData|Program Files(?: \(x86\))?|Recovery|Boot|PerfLogs)\z",
                RegexOptions.IgnoreCase|RegexOptions.CultureInvariant))return false;
            if(CI.Equals(parts[0],"Users")&&(!path.StartsWith(Profile+"\\",StringComparison.OrdinalIgnoreCase)||
                parts.Length<3||CI.Equals(parts[2],"AppData")))return false;
            return true;
        }catch{return false;}
    }
    static bool Clean(string path){
        try{
            var d=new DirectoryInfo(path);
            if(d.Parent==null)return d.Exists&&new DriveInfo(d.Root.Name).DriveType==DriveType.Fixed;
            if(!Clean(d.Parent.FullName))return false;
            try{
                const FileAttributes unsafeFlags=FileAttributes.ReparsePoint|FileAttributes.System|FileAttributes.Hidden;
                return (File.GetAttributes(path)&(unsafeFlags|FileAttributes.Directory))==FileAttributes.Directory;
            }catch(FileNotFoundException){return true;}catch(DirectoryNotFoundException){return true;}
        }catch{return false;}
    }
    static bool Destination(string parent,string app,string path){
        return Id(app)&&parent!=null&&parent.Length>=4&&Allowed(parent,parent.Substring(0,3))&&
            path!=null&&path.Length<=240&&CI.Equals(Path.Combine(parent,app),path.TrimEnd('\\'));
    }
    static bool Ready(string parent,string app,long bytes){
        try{
            var dir=Path.Combine(parent,app);
            return Destination(parent,app,dir)&&Clean(dir)&&!Directory.Exists(dir)&&!File.Exists(dir)&&
                Enough(new DriveInfo(Path.GetPathRoot(dir)).AvailableFreeSpace,bytes);
        }catch{return false;}
    }
    static string[] Children(string path,string root){
        try{
            if(!CI.Equals(path,root)&&!CI.Equals(path,Profile)&&!Allowed(path,root))return new string[0];
            if(!Clean(path))return new string[0];
            var rows=Directory.EnumerateDirectories(path).Where(p=>Allowed(p,root)&&Clean(p)).Take(512).OrderBy(p=>p,CI).ToList();
            if(CI.Equals(path,root)&&CI.Equals(Path.GetPathRoot(Profile),root)&&Clean(Profile))rows.Insert(0,Profile);
            return rows.ToArray();
        }catch{return new string[0];}
    }
    static object Field(Dict d,string key){
        object value;return d!=null&&d.TryGetValue(key,out value)?value:null;
    }
    static Dict Data(string text){
        if(String.IsNullOrEmpty(text)||text.Length>4<<20)return null;
        try{return new JavaScriptSerializer{MaxJsonLength=4<<20,RecursionLimit=32}.DeserializeObject(text) as Dict;}
        catch{return null;}
    }
    static string Value(Dict d,string key){return Field(d,key) as string??"";}
    static string[] EpicPaths(string settings,string installed){
        var rows=new List<string>();
        var m=Regex.Match(settings??"",@"(?im)^[ \t]*DefaultAppInstallLocation[ \t]*=[ \t]*([^\r\n]+)");
        if(m.Success)rows.Add(m.Groups[1].Value.Trim().Trim('"').Replace('/','\\').TrimEnd('\\'));
        var entries=Field(Data(installed),"InstallationList") as object[];
        if(entries!=null)foreach(var entry in entries.Take(512)){
            var loc=Value(entry as Dict,"InstallLocation").Replace('/','\\').TrimEnd('\\');
            if(!Regex.IsMatch(loc,@"\A[A-Za-z]:\\"))continue;
            try{rows.Add(Path.GetDirectoryName(loc));}catch{}
        }
        return rows.Where(p=>!String.IsNullOrEmpty(p)&&p.Length>=4&&Regex.IsMatch(p,@"\A[A-Za-z]:\\")).Distinct(CI).ToArray();
    }
    static string[] Libraries(string source){
        if(source=="Steam")return NativeStores160.SteamLibraries161();
        var paths=new List<string>();
        if(source=="Epic"){
            string config=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"EpicGamesLauncher\Saved\Config");
            string data=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),@"Epic\UnrealEngineLauncher\LauncherInstalled.dat");
            string setting="";
            foreach(string type in new[]{"Windows","WindowsEditor"})try{
                string f=Path.Combine(config,type,"GameUserSettings.ini");
                if(Library.LocalFile(f,1<<20))setting+="\n"+File.ReadLines(f).FirstOrDefault(x=>
                    x.TrimStart().StartsWith("DefaultAppInstallLocation",StringComparison.OrdinalIgnoreCase));
            }catch{}
            try{paths.AddRange(EpicPaths(setting,Library.LocalFile(data,4<<20)?File.ReadAllText(data):""));}catch{}
        }
        if(source=="Epic"||source=="GOG"){
            foreach(var entry in Library.Read().Where(x=>x.source==source&&!String.IsNullOrEmpty(x.root))){
                try{paths.Add(Path.GetDirectoryName(entry.root.TrimEnd('\\')));}catch{}
            }
        }
        return paths.Where(p=>!String.IsNullOrEmpty(p)&&Library.LocalFolder(p)).Distinct(CI).ToArray();
    }
    static Disk[] Disks(string source,long bytes){
        string[] folders=Libraries(source);
        var disks=new List<Disk>();
        foreach(var drive in DriveInfo.GetDrives().Take(26))try{
            if(drive.DriveType!=DriveType.Fixed||!drive.IsReady)continue;
            string root=drive.Name;
            string known=folders.FirstOrDefault(p=>p.StartsWith(root,StringComparison.OrdinalIgnoreCase));
            string suggested="";
            if(source=="Epic"){
                suggested=folders.FirstOrDefault(p=>Allowed(p,root)&&Clean(p))??
                    Path.Combine(CI.Equals(Path.GetPathRoot(Profile),root)?Profile:root,"Epic Games");
            }
            disks.Add(new Disk{root=root,free=drive.AvailableFreeSpace,total=drive.TotalSize,known=known,suggested=suggested});
        }catch{}
        return disks.OrderByDescending(d=>Enough(d.free,bytes)).ThenByDescending(d=>!String.IsNullOrEmpty(d.known)).ToArray();
    }
}
