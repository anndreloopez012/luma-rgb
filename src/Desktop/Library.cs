using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Web.Script.Serialization;
using Microsoft.Win32;
using NAudio.CoreAudioApi;

partial class Luz
{
    static string Json4(object value)
    {
        return new JavaScriptSerializer
        {
            MaxJsonLength = 24000000
        }.Serialize(value);
    }

    static string Vdf(string data, string field)
    {
        return Regex.Match(data, "\"" + field + "\"\\s*\"([^\"]*)\"", RegexOptions.IgnoreCase).Groups[1].Value.Replace(@"\\", @"\");
    }

    static IEnumerable<string> SteamFiles()
    {
        string root = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", "") as string;
        if (string.IsNullOrEmpty(root))
            yield break;
        string lib = Path.Combine(root, @"steamapps\libraryfolders.vdf");
        var folders = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            Path.GetFullPath(root)
        };
        if (File.Exists(lib))
            foreach (string line in File.ReadLines(lib))
            {
                string path = Vdf(line, "path");
                if (Regex.IsMatch(path, @"^[a-zA-Z]:\\"))
                    folders.Add(path);
            }

        foreach (string dir in folders)
        {
            string apps = Path.Combine(dir, "steamapps");
            if (Directory.Exists(apps))
                foreach (string file in Files102(apps,"appmanifest_*.acf",false))
                    yield return file;
        }
    }

    string downloading = "";
    void SteamProgress()
    {
        long sum = 0, done = 0;
        var names = new List<string>();
        foreach (string file in SteamFiles())
        {
            string data = File.ReadAllText(file);
            long need, got;
            if (long.TryParse(Vdf(data, "BytesToDownload"), out need) && long.TryParse(Vdf(data, "BytesDownloaded"), out got) && need > 0 && got >= 0 && got < need)
            {
                sum += need;
                done += got;
                names.Add(Vdf(data, "name"));
            }
        }

        if (sum == 0 && downloading != "")
        {
            string title = downloading;
            BeginInvoke((Action)delegate
            {
                tray.ShowBalloonTip(5000, "Luma · Steam", "Finalizó la actividad de descarga de " + title, System.Windows.Forms.ToolTipIcon.Info);
            });
        }

        downloading = string.Join(", ", names);
        progress = sum == 0 ? -1 : (int)(100.0 * done / sum);
    }

    sealed class Shortcut
    {
        public string id { get; set; }
        public string name { get; set; }
        public string source { get; set; }

        internal string target;
        internal ConsoleLibrary80.Entry game;
        internal string manifest102;
        internal string legacy152;
        public bool icon102 {get{return target!=null&&(source=="Aplicaciones"||source=="Mis accesos");}}
        public bool web102 {get{return id=="spotify"&&target=="https://open.spotify.com/";}}
        public string session127 {get{return game==null?"":ConsoleLibrary80.Key(game.id);}}
        public bool review127 {get{return game!=null&&(!installed||downloading)&&(game.native160!=null||ConsoleName=="Playnite");}}
        internal int steam127=-1;
        public int percent127 {get{
            int n=steam127>=0?steam127:game==null?-1:game.percent127??-1;
            return downloading&&n>=0&&n<=100?n:-1;
        }}
        public string platform="",last="";
        public bool installed=true,favorite,downloading,cover;
        public long seconds;
        public long size { get { return game==null?0:game.size; } }
        public int plays,unlocked=-1,total=-1;
    }

    readonly List<Shortcut> library = new List<Shortcut>();
    static string Shortcuts
    {
        get
        {
            return Path.Combine(DataDir, "Accesos");
        }
    }

    void AddApp(string title, string source, string path, string id = null)
    {
        AddTo102(library,title,source,path,id);
    }
    static void AddTo102(List<Shortcut> library,string title,string source,string path,string id=null)
    {
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrEmpty(path) || library.Any(x => x.target == path || id != null && x.id == id))
            return;
        library.Add(new Shortcut { id = id ?? HubIdentity.Hash(path).Substring(0, 16), name = title, source = source, target = path });
    }

    internal static readonly string PlaynitePath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Playnite\Playnite.FullscreenApp.exe");
    internal static string ConsoleNameFor(string selected,bool installed){
        return installed?"Playnite":"Biblioteca";
    }
    internal static string ConsoleName{get{return "Luma";}}

    static Shelf102 Collect102()
    {
        var library=new List<Shortcut>();
        if(XboxAvailable152())AddTo102(library, "Xbox", "Aplicaciones", @"shell:AppsFolder\Microsoft.GamingApp_8wekyb3d8bbwe!Microsoft.Xbox.App", "xbox");
        AddTo102(library,"Luma","Aplicaciones",System.Windows.Forms.Application.ExecutablePath,"console");
        if(SteamAvailable152())AddTo102(library, "Steam", "Aplicaciones", "steam://open/games", "steam");
        using (var spotify = Registry.ClassesRoot.OpenSubKey("spotify"))
            AddTo102(library, "Spotify", "Aplicaciones", spotify == null ? "https://open.spotify.com/" : "spotify:", "spotify");
        foreach (string folder in new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.Programs),
            Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms)
        }

        )
        {
            if (!Directory.Exists(folder))
                continue;
            foreach (string file in Files102(folder,"*.lnk",true))
            {
                string title = Path.GetFileNameWithoutExtension(file);
                if (Regex.IsMatch(title, @"^(Discord|Epic Games Launcher|OBS Studio.*|Visual Studio Code|RetroArch|Dolphin|PCSX2|RPCS3|Cemu|Ryujinx|PPSSPP.*)$", RegexOptions.IgnoreCase))
                    AddTo102(library, title, "Aplicaciones", file, title.Equals("Discord",StringComparison.OrdinalIgnoreCase) ? "discord" : title.StartsWith("OBS") ? "obs" : title == "Visual Studio Code" ? "code" : null);
            }
        }

        if(!library.Any(x=>x.id=="discord")&&ProtocolAvailable152("discord"))
            AddTo102(library,"Discord","Aplicaciones","discord://","discord");
        if(!library.Any(x=>x.id=="code")&&ProtocolAvailable152("vscode"))
            AddTo102(library,"Visual Studio Code","Aplicaciones","vscode://","code");

        foreach (string file in Manifests102())
        try
        {
            string data = File.ReadAllText(file), id = Vdf(data, "appid");
            if (id != "228980" && Regex.IsMatch(id, @"^\d{1,10}$"))
            {
                int before=library.Count;
                AddTo102(library, Vdf(data, "name"), "Steam", "steam://rungameid/" + id);
                if(library.Count!=before){
                    var item=library[before];item.manifest102=file;
                    item.installed=SteamReady102(file,data,id,out item.downloading);
                    if(item.downloading)item.steam127=SteamPercent127(data);
                }
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}

        string epic = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Epic\EpicGamesLauncher\Data\Manifests");
        if (Directory.Exists(epic))
            foreach (string file in Files102(epic,"*.item",false))
                try
                {
                    var m = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(File.ReadAllText(file));
                    if (!Directory.Exists((string)m["InstallLocation"]))
                        continue;
                    var ids = new[]
                    {
                        "CatalogNamespace",
                        "CatalogItemId",
                        "AppName"
                    }.Select(k => Uri.EscapeDataString((string)m[k]));
                    string target="com.epicgames.launcher://apps/" + string.Join("%3A", ids) + "?action=launch&silent=true";
                    int before=library.Count;
                    AddTo102(library,(string)m["DisplayName"],"Epic",target,StoreKey152("Epic",(string)m["AppName"]));
                    if(library.Count!=before)library[before].legacy152=HubIdentity.Hash(target).Substring(0,16);
                }
                catch
                {
                }

        try{Directory.CreateDirectory(Shortcuts);}catch(IOException){}catch(UnauthorizedAccessException){}
        foreach (var file in Files102(Shortcuts,"*.lnk",false))
            AddTo102(library, Path.GetFileNameWithoutExtension(file), "Mis accesos", file);
        var shelf=Import80(library);
        if(!shelf.invalid)LegacyEpic152.Bind(shelf,Path.Combine(DataDir,"EpicAlias152.bin"));
        return shelf;
    }

    bool OpenApp(string id)
    {
        if(String.IsNullOrEmpty(id))return false;
        var shelf=currentShelf102;
        if(shelf==null||shelf.stamp!=ShelfStamp160||DateTime.UtcNow-shelf.created>TimeSpan.FromSeconds(12))shelf=Acquire102(true);
        Shortcut app;
        if(shelf==null||!shelf.byId.TryGetValue(id,out app))return false;
        if(app==null||!app.installed||app.downloading)return false;
        if(app.manifest102!=null){
            bool busy;
            try{if(!SteamReady102(app.manifest102,File.ReadAllText(app.manifest102),VdfId102(app.target),out busy)||busy)return false;}
            catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
        }
        if(app.id=="console"){BeginInvoke((Action)OpenNative159);return true;}
        if(app.game!=null&&app.game.native160!=null)return ViaNative160(app.game.native160,false);
        if(app.game!=null&&(app.target==null||ConsoleName=="Playnite"&&app.game.installed&&File.Exists(PlaynitePath)))return Play80(app);
        if(app.id=="console"&&app.target==PlaynitePath){
            if(!File.Exists(PlaynitePath))return false;
            var launcher=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,@"Integraciones\Playnite\LumaInicio.exe");
            bool guarded=File.Exists(launcher)&&!DeckRunning140();
            Process.Start(new ProcessStartInfo(guarded?launcher:PlaynitePath,guarded?"--biblioteca":"--startfullscreen --hidesplashscreen"){
                WorkingDirectory=Path.GetDirectoryName(guarded?launcher:PlaynitePath),UseShellExecute=false
            });
            return true;
        }
        if (app.target.StartsWith("shell:"))
            Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), app.target);
        else
            Process.Start(new ProcessStartInfo(app.target) { UseShellExecute = true });
        return true;
    }

    internal static int SteamPercent127(string data){
        long need,got;
        return long.TryParse(Vdf(data,"BytesToDownload"),out need)&&long.TryParse(Vdf(data,"BytesDownloaded"),out got)&&
            need>0&&got>=0&&got<need?(int)(100m*got/need):-1;
    }
    // Same deterministic identity as Playnite Module110.ManagedKey("stream",
    // "s" + host id prefix). This reference cannot launch or authorize a game.
    internal static string StreamIdentity127(string key){
        if(key==null||!Regex.IsMatch(key,@"\Apn[0-9a-f]{32}\z"))return "";
        using(var sha=System.Security.Cryptography.SHA256.Create()){
            var identity="LumaCollections.60.Luma110.stream.s"+key.Substring(2,16);
            return "pn"+new Guid(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(identity)).Take(16).ToArray()).ToString("N");
        }
    }

    // The paired device passes an opaque catalog key, never a URI, destination
    // or command. Playnite rechecks visibility/state and still needs local consent.
    bool Review127(Shortcut item){
        if(item!=null&&item.review127&&item.game.native160!=null)return ViaNative160(item.game.native160,true);
        if(item==null||!item.review127||!File.Exists(PlaynitePath)||Smart115.ConsoleGames(stream115).Length!=0)return false;
        ConsoleLibrary80.Entry game;
        if(!ConsoleLibrary80.Read().items.TryGetValue(item.session127,out game)||game.id!=item.game.id)return false;
        var root=Path.GetDirectoryName(ConsoleLibrary80.FileName);
        var path=Path.Combine(root,"review127.txt");
        var temp=Path.Combine(root,Guid.NewGuid().ToString("N")+".tmp");
        try{
            for(var dir=new DirectoryInfo(root);dir!=null;dir=dir.Parent)
                if((dir.Attributes&FileAttributes.ReparsePoint)!=0)return false;
            using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            using(var writer=new StreamWriter(stream,System.Text.Encoding.ASCII))writer.Write(game.id);
            if(File.Exists(path)){
                if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)return false;
                File.Replace(temp,path,null);
            }else File.Move(temp,path);
            var active=Process.GetProcessesByName("Playnite.FullscreenApp");
            try{
                foreach(var p in active){
                    if(p.MainWindowHandle==IntPtr.Zero)continue;
                    ShowWindowAsync(p.MainWindowHandle,9);
                    SetForegroundWindow(p.MainWindowHandle);
                    return true;
                }
            }finally{foreach(var p in active)p.Dispose();}
            using(var started=Process.Start(new ProcessStartInfo(PlaynitePath,"--startfullscreen --hidesplashscreen"){
                WorkingDirectory=Path.GetDirectoryName(PlaynitePath),UseShellExecute=true
            }))return started!=null;
        }catch(IOException){}catch(UnauthorizedAccessException){}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
        finally{try{File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}}
        return false;
    }

    [DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")]
    static extern bool ShowWindowAsync(IntPtr window, int how);
    static string Windows4(string select)
    {
        var all = new List<object>();
        foreach (var p in Process.GetProcesses())
            using (p)
                try
                {
                    if (p.MainWindowHandle == IntPtr.Zero || p.ProcessName == "Luma")
                        continue;
                    if (select == p.Id.ToString() || select == "discord" && p.ProcessName == "Discord")
                    {
                        ShowWindowAsync(p.MainWindowHandle, 9);
                        return SetForegroundWindow(p.MainWindowHandle) ? "{}" : null;
                    }

                    all.Add(new { id = p.Id, name = p.ProcessName });
                }
                catch
                {
                }

        return select == "" ? Json4(all) : null;
    }

    static string Mixer(string change)
    {
        string[] parts = change.Split(':');
        int level = 0;
        if (change != "" && (parts.Length != 2 || !int.TryParse(parts[1], out level) || level < 0 || level > 100))
            return null;
        var rows = new List<object>();
        bool set = false;
        using (var e = new MMDeviceEnumerator())
        using (var device = e.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia))
        {
            if (parts[0] == "master")
            {
                device.AudioEndpointVolume.MasterVolumeLevelScalar = level / 100f;
                set = true;
            }

            rows.Add(new { id = "master", name = "Windows", level = (int)Math.Round(100 * device.AudioEndpointVolume.MasterVolumeLevelScalar) });
            var manager = device.AudioSessionManager;
            var sessions = manager.Sessions;
            for (int i = 0; i < sessions.Count; i++)
                using (var session = sessions[i])
                    try
                    {
                        int pid = (int)session.GetProcessID;
                        if (pid == 0 || session.State.ToString().EndsWith("Expired"))
                            continue;
                        using (var p = Process.GetProcessById(pid))
                        {
                            string id = HubIdentity.Hash(session.GetSessionInstanceIdentifier).Substring(0, 16);
                            if (parts[0] == id)
                            {
                                session.SimpleAudioVolume.Volume = level / 100f;
                                set = true;
                            }

                            rows.Add(new { id = id, name = p.ProcessName, level = (int)Math.Round(100 * session.SimpleAudioVolume.Volume) });
                        }
                    }
                    catch
                    {
                    }
        }

        return change == "" || set ? Json4(rows) : null;
    }

    static bool Mic(bool toggle)
    {
        using (var e = new MMDeviceEnumerator())
        using (var m = e.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Communications))
        {
            if (toggle)
                m.AudioEndpointVolume.Mute = !m.AudioEndpointVolume.Mute;
            return m.AudioEndpointVolume.Mute;
        }
    }
}
