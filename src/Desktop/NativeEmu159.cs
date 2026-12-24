using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Management;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

// The same local index is used by the emulator setup and both launchers.
// Public entries never contain the path to the user's game, keys or saves.
internal static partial class NativeLibrary159 {
    internal static partial class Emu {
        internal static readonly string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"LumaPC\Modules");
        internal static readonly string Covers=Path.Combine(Root,@"EmuData\Covers");
        const string Retro=@"retro\RetroArch-Win64\retroarch.exe";
        sealed class SystemInfo {
            internal string platform,exe,core;
            internal string[] ext;
            internal SystemInfo(string platform,string extensions,string core="",string exe=Retro){
                this.platform=platform;this.exe=exe;this.core=core;ext=extensions.Split(' ');
            }
        }
        static readonly Dictionary<string,SystemInfo> Systems=new Dictionary<string,SystemInfo>(StringComparer.Ordinal){
            {"switch",new SystemInfo("Nintendo Switch","nsp xci nro","",@"eden\eden.exe")},
            {"n64",new SystemInfo("Nintendo 64","z64 n64 v64","mupen64plus_next")},
            {"nds",new SystemInfo("Nintendo DS","nds","melondsds")},
            {"3ds",new SystemInfo("Nintendo 3DS","cci cxi 3dsx","azahar")},
            {"gamecube",new SystemInfo("Nintendo GameCube","gcm iso rvz gcz ciso","dolphin")},
            {"snes",new SystemInfo("Super Nintendo","sfc smc fig","snes9x")},
            {"gb",new SystemInfo("Game Boy","gb gbc","gambatte")},
            {"gba",new SystemInfo("Game Boy Advance","gba","mgba")},
            {"ps1",new SystemInfo("PlayStation","cue chd m3u pbp","mednafen_psx")},
            {"ps2",new SystemInfo("PlayStation 2","iso chd cso gz bin","",@"pcsx\pcsx2-qt.exe")},
            {"ps3",new SystemInfo("PlayStation 3","bin","",@"rpcs\rpcs3.exe")},
            {"ps4",new SystemInfo("PlayStation 4","bin","",@"shad\shadPS4.exe")},
            {"arcade",new SystemInfo("Arcade","zip 7z","fbneo")},
            {"sega",new SystemInfo("Sega","md gen smd sms gg sg cue chd","genesis_plus_gx")}
        };
        internal sealed class Index {
            public Row[] games {get;set;}
            public Row[] profiles {get;set;}
            public Row[] catalog {get;set;}
        }
        internal sealed class Row {
            public string id {get;set;}
            public string name {get;set;}
            public string platform {get;set;}
            public string cover {get;set;}
            public string console {get;set;}
            public string file {get;set;}
            public bool enabled {get;set;}
            public string folder {get;set;}
            public string Updates {get;set;}
            public string Firmware {get;set;}
            public string core {get;set;}
            public string[] ext {get;set;}
        }
        static Index Load(string relative){
            const int Limit=12*1024*1024;
            string path=Path.Combine(Root,relative);
            if(!LocalFile(path,Limit))throw new InvalidDataException();
            var json=new JavaScriptSerializer{MaxJsonLength=Limit,RecursionLimit=10};
            return json.Deserialize<Index>(File.ReadAllText(path,new UTF8Encoding(false,true)));
        }
        internal static Dictionary<string,Row> Unique(Row[] rows,int max){
            if(rows==null||rows.Length>max)throw new InvalidDataException();
            var result=new Dictionary<string,Row>(StringComparer.OrdinalIgnoreCase);
            foreach(var row in rows){
                if(row==null||String.IsNullOrEmpty(row.id)||row.id.Length>64)continue;
                // Ambiguous rows must not silently select a different game.
                result[row.id]=result.ContainsKey(row.id)?null:row;
            }
            return result;
        }
        internal static bool Token(string token){
            return token!=null&&token.Length<=36&&Regex.IsMatch(token,@"\A[a-z0-9]+_[a-f0-9]{24}\z")&&Systems.ContainsKey(token.Split('_')[0]);
        }
        internal static string Hash(string relative){
            using(var sha=SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(relative.ToLowerInvariant())),0,12).Replace("-","").ToLowerInvariant();
        }
        static bool Inside(string path,string folder){
            return !String.IsNullOrWhiteSpace(folder)&&path.StartsWith(folder.TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase);
        }
        static bool Canonical(string path){
            return !String.IsNullOrEmpty(path)&&path.Length>3&&path.Length<=512&&Regex.IsMatch(path,@"\A[A-Za-z]:\\")&&
                path.IndexOf(':',2)<0&&path.IndexOfAny(Path.GetInvalidPathChars())<0&&path.IndexOfAny(new[]{'*','?'})<0&&
                String.Equals(path,Path.GetFullPath(path),StringComparison.OrdinalIgnoreCase);
        }
        internal static bool Valid(Row label,Row source,Row profile,Row engine){
            if(label==null||source==null||profile==null||engine==null||!profile.enabled||!Token(label.id)||
                label.id!=source.id||source.console!=profile.id||profile.id!=engine.id||
                profile.id!=label.id.Split('_')[0]||String.IsNullOrWhiteSpace(label.name)||label.name.Length>240||
                label.name.Any(Char.IsControl)||!Canonical(source.file)||!Canonical(profile.folder))return false;
            SystemInfo spec=Systems[profile.id];
            if(label.platform!=spec.platform||engine.platform!=spec.platform||engine.core!=spec.core||
                !Inside(source.file,profile.folder)||Inside(source.file,profile.Updates)||Inside(source.file,profile.Firmware)||
                !spec.ext.Contains(Path.GetExtension(source.file).TrimStart('.'),StringComparer.OrdinalIgnoreCase))return false;
            if(profile.id=="ps3"||profile.id=="ps4"){
                string parent=Path.GetFileName(Path.GetDirectoryName(source.file));
                if(!String.Equals(Path.GetFileName(source.file),"eboot.bin",StringComparison.OrdinalIgnoreCase)||
                    (profile.id=="ps3")!=String.Equals(parent,"USRDIR",StringComparison.OrdinalIgnoreCase))return false;
            }
            var relative=source.file.Substring(profile.folder.TrimEnd('\\').Length+1);
            return label.id==profile.id+"_"+Hash(relative);
        }
        internal static string CoverPath(Row game){
            if(game==null||!Token(game.id)||!Canonical(game.cover)||!String.Equals(Path.GetDirectoryName(game.cover),Covers,StringComparison.OrdinalIgnoreCase))return "";
            return Regex.IsMatch(Path.GetFileName(game.cover),@"\A"+game.id+@"(?:\.catalog|\.[0-9a-f]{24}\.generated)?\.(?:png|jpe?g)\z",
                RegexOptions.IgnoreCase|RegexOptions.CultureInvariant)?game.cover:"";
        }
        static string Engine(string key){
            return Path.Combine(Root,@"EmuData\Engines",Systems[key].exe);
        }
        static bool Ready(string key){
            var spec=Systems[key];
            if(!Pe(Engine(key)))return false;
            if(spec.core=="")return true;
            var dll=spec.core=="azahar"?@"azahar\azahar_libretro.dll":@"cores\RetroArch-Win64\cores\"+spec.core+"_libretro.dll";
            return LocalFile(Path.Combine(Root,@"EmuData\Engines",dll),1024L*1024*1024);
        }
        internal static void Append(List<Entry> items,string selected=null){
            if(!Edition110.Read().Has("emulators")||!LocalFolder(Root))return;
            var labels=Unique(Load("emulators.json").games,10000);
            var sources=Unique(Load(@"EmuData\games.json").games,10000);
            var profiles=Unique(Load(@"EmuData\profiles.json").profiles,64);
            var engines=Unique(Load("Emu110.lock.json").catalog,64);
            var ready=new Dictionary<string,bool>();
            foreach(var pair in labels){
                if(selected!=null&&pair.Key!=selected)continue;
                try{
                    Row label=pair.Value,source,profile,engine;
                    if(!sources.TryGetValue(pair.Key,out source)||source==null||source.console==null||
                        !profiles.TryGetValue(source.console,out profile)||!engines.TryGetValue(source.console,out engine)||
                        !Valid(label,source,profile,engine))continue;
                    string key=source.console;
                    if(!ready.ContainsKey(key))ready[key]=Ready(key)&&LocalFolder(profile.folder);
                    if(!ready[key]||!LocalFile(source.file,512L*1024*1024*1024))continue;
                    string id="emu_"+label.id,cover=CoverPath(label);
                    if(cover!="")cover=NativeArt(cover);
                    Entry item=null;
                    item=new Entry(id,label.name.Trim(),label.platform,cover,"",()=>Launch(item,label,source,profile,engine)){
                        guid=EmulatorGuid159(id).ToString("D")};
                    items.Add(item);
                }catch(InvalidDataException){}catch(ArgumentException){}catch(IOException){}catch(UnauthorizedAccessException){}
            }
        }
        // Reuse Luma's installed session service. It validates the token again,
        // maps separate controller slots, applies save options, waits for the
        // emulator to exit and restores the old controller setup in finally.
        internal static ProcessStartInfo Command(string token){
            if(!Token(token))throw new ArgumentException();
            string system=Environment.Is64BitOperatingSystem&&!Environment.Is64BitProcess?"Sysnative":"System32";
            var shell=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),system,@"WindowsPowerShell\v1.0\powershell.exe");
            return new ProcessStartInfo(shell,"-NoLogo -NoProfile -NonInteractive -WindowStyle Hidden -ExecutionPolicy RemoteSigned -File \""+
                Path.Combine(Root,"Emulators110.ps1")+"\" -Action Launch -Id "+token){
                WorkingDirectory=Root,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,UseShellExecute=false};
        }
        static readonly string[] Scripts={"Emulators110","Emu110Core","SaveVolume110","Emu110History","Emu110Artwork","Emu110BoxArt",
            "Emu110Poster","Emu110Pads","Emu110Language","Emu110EdenPads","Emu110RetroPads","Emu110SonyPads"};
        internal static bool ModulesReady(){
            return Scripts.All(x=>LocalFile(Path.Combine(Root,x+".ps1"),1024*1024));
        }
        static readonly object Gate=new object();
        sealed class Session {
            internal Process parent;
            internal string image;
            internal Entry entry;
            internal int child;
            internal long born;
        }
        static Session running;
        static string earlyExit="";
        internal static string Failure(Entry item){
            lock(Gate)return item!=null&&item.id==earlyExit?
                "El emulador terminó antes de mostrar el juego. Revisa los archivos y los mandos en Emuladores.":"";
        }
        static void Closed(Session session){
            lock(Gate){
                if(running!=session)return;
                running=null;
                if(session.child==0)earlyExit=session.entry.id;
            }
        }
        static string Launch(Entry item,Row label,Row source,Row profile,Row engine){
            lock(Gate){
                if(running!=null)return "Ya hay una sesión de emulación en curso.";
                if(!Edition110.Read().Has("emulators")||!ModulesReady()||
                    !Ready(source.console))return "Revisa el motor desde Emuladores.";
                if(!Valid(label,source,profile,engine)||!LocalFile(source.file,512L*1024*1024*1024))return "Conecta la unidad y actualiza Emuladores.";
                var p=new Process{StartInfo=Command(label.id),EnableRaisingEvents=true};
                var session=new Session{parent=p,image=Engine(source.console),entry=item};
                p.Exited+=delegate{
                    Closed(session);
                    p.Dispose();
                };
                try{
                    earlyExit="";
                    running=session;
                    if(!p.Start())throw new InvalidOperationException();
                    return "";
                }catch{
                    running=null;p.Dispose();
                    return "No se pudo abrir la consola.";
                }
            }
        }
        // Pin the first verified child, never another process with a matching name.
        internal static Entry Match(string image,int pid,long birth){
            Session s;
            lock(Gate)s=running;
            if(s==null||pid<=4||!String.Equals(s.image,image,StringComparison.OrdinalIgnoreCase))return null;
            try{
                if(s.parent.HasExited||birth<s.parent.StartTime.ToUniversalTime().Ticks)return null;
                lock(Gate)if(s.child!=0)return s==running&&s.child==pid&&s.born==birth?s.entry:null;
                using(var child=Process.GetProcessById(pid))
                using(var info=new ManagementObject("Win32_Process.Handle='"+pid+"'")){
                    if(child.StartTime.ToUniversalTime().Ticks!=birth||child.SessionId!=s.parent.SessionId||
                        !String.Equals(child.MainModule.FileName,image,StringComparison.OrdinalIgnoreCase))return null;
                    info.Options.Timeout=TimeSpan.FromSeconds(2);
                    if(Convert.ToInt32(info["ParentProcessId"])!=s.parent.Id||child.HasExited||s.parent.HasExited)return null;
                    lock(Gate){
                        if(s!=running||s.child!=0&&s.child!=pid)return null;
                        s.child=pid;s.born=birth;return s.entry;
                    }
                }
            }catch{return null;}
        }
        internal static Entry Active(int pid,out long birth){
            birth=0;
            lock(Gate)if(running==null)return null;
            using(var proc=Process.GetProcessById(pid)){
                birth=proc.StartTime.ToUniversalTime().Ticks;
                return Match(proc.MainModule.FileName,pid,birth);
            }
        }
    }
    // Stable identity shared with the original Luma emulator import. Existing
    // controller profiles remain valid if the launcher changes.
    internal static Guid EmulatorGuid159(string id){
        if(id==null||!id.StartsWith("emu_",StringComparison.Ordinal)||!Emu.Token(id.Substring(4)))return Guid.Empty;
        using(var hash=SHA256.Create())
            return new Guid(hash.ComputeHash(Encoding.UTF8.GetBytes("LumaCollections.60.Luma110.emulators."+id.Substring(4))).Take(16).ToArray());
    }
    static partial void AppendEmulators(List<Entry> items){
        try{Emu.Append(items);}catch{} // A broken or disconnected index does not hide PC games.
    }
    static partial void MatchEmulator(string exe,int pid,long birth,ref Entry active){
        var found=Emu.Match(exe,pid,birth);
        if(found!=null)active=found;
    }
}

partial class Luz {
    internal sealed partial class GameData156 {
        string emulatorCover159="";
        static GameData156 NativeEmulator159(int process){
            long start;
            var item=NativeLibrary159.Emu.Active(process,out start);
            if(item==null)return null;
            var result=new GameData156{title=item.name,platform=item.source,store=item.source,pid=process,born=start,
                started=start,id=item.guid,emulatorCover159=item.cover};
            if(!result.Normalize(process,start))return null;
            // Normalize only accepts art from the original launcher. A checked
            // native cover must also signal that the sheet should request art.
            result.cover=result.emulatorCover159??"";
            result.Revision=-1;
            return result;
        }
        Bitmap NativeEmulatorArtwork159(){
            return String.IsNullOrEmpty(emulatorCover159)?null:Picture(emulatorCover159,NativeLibrary159.Emu.Covers);
        }
    }
}
