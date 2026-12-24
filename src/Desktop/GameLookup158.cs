using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Security.AccessControl;
using System.Threading;
using Microsoft.Win32;

partial class Luz {
    // Title and artwork only. This lookup does not authorize a process exit.
    // Keep both the menu and the controller router on the same game snapshot.
    readonly object lookup158=new object();
    long checked158;
    int lastPid158;
    IntPtr lastWindow158;
    GameData156 lastGame158;
    GameData156 ReadGame158(IntPtr hwnd){
        int pid;
        if(hwnd==IntPtr.Zero||GetWindowThreadProcessId(hwnd,out pid)==0||pid<=4)return null;
        lock(lookup158){
            long now=Stopwatch.GetTimestamp();
            if(lastWindow158==hwnd&&pid==lastPid158&&now-checked158<Stopwatch.Frequency*(lastGame158==null?.32:.93))
                return lastGame158;
            lastWindow158=hwnd;lastPid158=pid;checked158=now;
            return lastGame158=GameData156.Resolve158(hwnd,pid);
        }
    }

    internal sealed partial class GameData156 {
#if !LUMA_PARITY
        static string LocalSteamId158(string image){
            const string common=@"\steamapps\common\";
            int off=image.IndexOf(common,StringComparison.OrdinalIgnoreCase);
            if(off<2||image[1]!=':'||image[2]!='\\')return "";
            var app=Convert.ToString(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","RunningAppID",0));
            if(!Regex.IsMatch(app,@"\A[1-9][0-9]{0,9}\z"))return "";
            var file=new FileInfo(Path.Combine(image.Substring(0,off+1),"steamapps","appmanifest_"+app+".acf"));
            return file.Exists&&file.Length<1024*1024&&(file.Attributes&FileAttributes.ReparsePoint)==0&&
                GameExit155.MatchSteam(image,app,File.ReadAllText(file.FullName))?app:"";
        }
        static bool Marker158(int pid,long born){
            EventWaitHandle ev;
            if(!EventWaitHandle.TryOpenExisting(@"Local\Luma.Playnite155.Game."+pid+"."+born,EventWaitHandleRights.Synchronize,out ev))return false;
            using(ev)return ev.WaitOne(0);
        }
        internal static ConsoleLibrary80.Entry Exact158(ConsoleLibrary80.Catalog library,string[] playing,bool marked,string steam){
            // A Playnite receipt plus one running title covers shared emulators.
            // Never pick the last selected card, most recent game, or a similar name.
            if(library==null||library.invalid)return null;
            ConsoleLibrary80.Entry exact;
            if(marked&&playing!=null&&playing.Length==1&&library.items.TryGetValue(playing[0],out exact)&&
                exact.installed&&!exact.downloading&&(steam==""||String.Equals(exact.source,"Steam",StringComparison.OrdinalIgnoreCase)&&exact.storeId==steam))
                return exact;
            if(steam=="")return null;
            var matches=library.items.Values.Where(e=>e.installed&&!e.downloading&&String.Equals(e.source,"Steam",StringComparison.OrdinalIgnoreCase)&&e.storeId==steam)
                .Take(2).ToArray();
            return matches.Length==1?matches[0]:null;
        }
#endif
        internal static GameData156 Resolve158(IntPtr hwnd,int pid){
#if LUMA_PARITY
            // The same PID, birth time and image that own the launch must
            // still own this window. Never infer a title from the last card.
            if(hwnd==IntPtr.Zero||pid<=4)return null;
            try{
                using(var app=Process.GetProcessById(pid)){
                    long birth=app.StartTime.ToUniversalTime().Ticks;
                    var game=ClassicRemote.Active(app.MainModule.FileName,pid,birth);
                    int owner;
                    if(game==null||app.HasExited||GetWindowThreadProcessId(hwnd,out owner)==0||owner!=pid)return null;
                    return FromNative161(game,pid,birth);
                }
            }catch{return null;}
#else
            var rich=Read(hwnd);
            try{
                if(rich!=null){
                    if(rich.cover==""){
                        ConsoleLibrary80.Entry known;
                        if(ConsoleLibrary80.Read().items.TryGetValue(ConsoleLibrary80.Key(rich.id),out known))
                            rich.cover=LibraryFile(known.cover);
                    }
                    return rich;
                }
                var emulator=NativeEmulator159(pid);
                if(emulator!=null)return emulator;
                using(var app=Process.GetProcessById(pid)){
                    long birth=app.StartTime.ToUniversalTime().Ticks;
                    bool marked=Marker158(pid,birth);
                    string steam="";
                    try{
                        var image=app.MainModule.FileName;
                        if(!GameExit155.Eligible(image))return null;
                        if(!marked){var local=NativePc159(pid,birth,image);if(local!=null)return local;}
                        steam=LocalSteamId158(image);
                    }catch{if(!marked)return null;}
                    if(!marked&&steam=="")return null;
                    var entry=Exact158(ConsoleLibrary80.Read(),marked?Smart115.ConsoleGames(stream115):null,marked,steam);
                    if(entry==null)return null;
                    var result=FromEntry158(entry,pid,birth);
                    int active;
                    if(app.HasExited||GetWindowThreadProcessId(hwnd,out active)==0||active!=pid||marked&&!Marker158(pid,birth))return null;
                    return result;
                }
            }catch{return rich;}
#endif
        }
        internal static GameData156 FromEntry158(ConsoleLibrary80.Entry entry,int pid,long birth){
            if(entry==null)return null;
            var data=new GameData156{pid=pid,born=birth,started=birth,id=entry.id,title=entry.name,cover=entry.cover,
                store=entry.source,platform=entry.platform,seconds=entry.seconds,total=entry.total,unlocked=entry.unlocked,
                guide="https://steamcommunity.com/app/"+entry.storeId+"/guides/"};
            if(!data.Normalize(pid,birth))return null;
            data.Revision=-1;
            return data;
        }
        internal bool SteamArt158{get{return Community156.Game(guide)!="";}}
        // Only called by the background image loader. Steam has both legacy
        // files and folders named after a content hash. Never load arbitrary
        // paths from a game or profile. Picture also validates the open handle.
        Bitmap SteamImage158(string filename,int width,int height,int pixels){
            try{
                string app=Community156.Game(guide);
                if(app=="")return null;
                string path=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath","") as string;
                if(String.IsNullOrEmpty(path)||path.Length<3||path[1]!=':'||path.IndexOf(':',2)>=0)return null;
                string root=Path.GetFullPath(Path.Combine(path,@"appcache\librarycache"));
                if(root[2]!='\\'||!Directory.Exists(root))return null;
                string folder=Path.Combine(root,app);
                if(Directory.Exists(folder)&&(File.GetAttributes(folder)&FileAttributes.ReparsePoint)==0){
                    foreach(var dir in Directory.EnumerateDirectories(folder).Take(48).Where(d=>
                        Regex.IsMatch(Path.GetFileName(d),@"\A[0-9a-fA-F]{32,64}\z")&&(File.GetAttributes(d)&FileAttributes.ReparsePoint)==0)
                        .OrderByDescending(d=>Directory.GetLastWriteTimeUtc(d))){
                        string file=Path.Combine(dir,filename);
                        if(!File.Exists(file))continue;
                        var img=Picture(file,root,width,height,pixels);
                        if(img!=null)return img;
                    }
                    var current=Picture(Path.Combine(folder,filename),root,width,height,pixels);
                    if(current!=null)return current;
                }
                return Picture(Path.Combine(root,app+"_"+filename),root,width,height,pixels);
            }catch{return null;}
        }
    }
}
