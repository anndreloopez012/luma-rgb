using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32.SafeHandles;
using Game=Playnite.SDK.Models.Game;

public sealed partial class LumaCollections {
    // One manual request, one process. A handle stays pinned until the title
    // stops, so a reused PID or another foreground app can never take its place.
    internal sealed class MenuTarget118 : IDisposable {
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("kernel32.dll")] static extern SafeProcessHandle OpenProcess(uint access,bool inherit,int pid);
        [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(SafeProcessHandle h,uint timeout);
        [DllImport("kernel32.dll")] static extern bool GetProcessTimes(SafeProcessHandle h,out long created,out long exit,out long kernel,out long user);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,EntryPoint="QueryFullProcessImageNameW",ExactSpelling=true)]
        static extern bool ImageName(SafeProcessHandle h,uint flags,StringBuilder name,ref int size);
        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
        struct ProcessEntry {
            internal uint size,usage;
            internal int pid;
            internal UIntPtr heap;
            internal uint module,threads;
            internal int parent,priority;
            internal uint flags;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)] internal string name;
        }
        [DllImport("kernel32.dll")] static extern SafeFileHandle CreateToolhelp32Snapshot(uint flags,uint pid);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)] static extern bool Process32FirstW(SafeFileHandle h,ref ProcessEntry entry);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)] static extern bool Process32NextW(SafeFileHandle h,ref ProcessEntry entry);

        readonly object gate=new object();
        readonly long started=DateTime.UtcNow.ToFileTimeUtc();
        readonly int launchId;
        readonly string root,engine;
        readonly bool store;
        SafeProcessHandle launch,target;
        int pinned;
        bool disposed;

        internal MenuTarget118(Game game,int startedProcessId){
            if(game==null||game.Id==Guid.Empty||!game.IsInstalled)return;
            try{
                if(Module110.Match(game,Module110.Emu)){
                    string token=Module110.Token(game,Module110.Emu);
                    if(!Regex.IsMatch(token,@"\Aswitch_[a-f0-9]{24}\z"))return;
                    engine=Path.Combine(Module110.Root,@"EmuData\Engines\eden\eden.exe");
                }else{
                    if(Module110.Match(game,Module110.Stream))return;
                    var source=InstallPointer.Client(game.PluginId);
                    store=source=="Steam"||source=="Epic"||source=="GOG"||source=="Xbox";
                    root=(game.InstallDirectory??"").TrimEnd('\\');
                    if(!Folder(root))return;
                }
                launchId=startedProcessId;
                if(launchId>0)launch=OpenProcess(0x101000,false,launchId); // SYNCHRONIZE | QUERY_LIMITED_INFORMATION
            }catch{Dispose();}
        }

        static bool Canonical(string path){
            return !String.IsNullOrWhiteSpace(path)&&path.Length>3&&path[1]==':'&&path[2]=='\\'&&
                path.IndexOf(':',2)<0&&String.Equals(Path.GetFullPath(path),path,StringComparison.OrdinalIgnoreCase);
        }
        static bool Folder(string path){
            return Canonical(path)&&!Regex.IsMatch(path,@"(?i)^[a-z]:\\(?:windows|programdata)(?:\\|$)|\\(?:common|steamapps|steamlibrary|steam|epic|epic games|gog games|xboxgames|games|juegos|program files(?: \(x86\))?|windowsapps|users|appdata|local|downloads|desktop)$");
        }
        internal static bool Eligible(string directory,string exact,string file){
            try{
                if(!Canonical(file)||!file.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))return false;
                if(exact!=null)return String.Equals(exact,file,StringComparison.OrdinalIgnoreCase);
                if(!Folder(directory)||!file.StartsWith(directory+"\\",StringComparison.OrdinalIgnoreCase))return false;
                string leaf=Path.GetFileNameWithoutExtension(file);
                return !Regex.IsMatch(leaf,@"(?i)launcher|bootstrap|installer|^unins|^setup|updater|crashreport|crashhandler|anticheat|^start_protected_game|browser|webhelper|webview|^steam($|service|client)|^epicgames|^legendary|^goggalaxy|^galaxyclient|^ea(desktop|app|background)|^ubisoftconnect|^battle\.net|^playnite|^luma|^xbox|^gamebar|^discord|^teams|^spotify|^chrome|^msedge|^firefox|^opera|^brave|^vivaldi|^explorer|^powershell|^pwsh|^cmd$|^rundll32|^mshta|^conhost|^runtimebroker|^applicationframehost|^windows|^wscript|^cscript|^svchost");
            }catch{return false;}
        }
        internal static bool Related(int launchId,int pid,bool emulator,bool knownStore,bool linked,long when,long created){
            if(pid<=0||created<=0)return false;
            if(launchId>0)return linked;
            // Some store integrations report no PID. Only a freshly launched
            // title in its own validated directory is eligible in that case.
            return !emulator&&knownStore&&created>=when-TimeSpan.FromMinutes(3).Ticks&&created<=when+TimeSpan.FromMinutes(3).Ticks;
        }
        static bool Live(SafeProcessHandle handle){
            return handle!=null&&!handle.IsInvalid&&!handle.IsClosed&&WaitForSingleObject(handle,0)==258;
        }
        static string Image(SafeProcessHandle handle){
            int size=32768;var path=new StringBuilder(size);
            return ImageName(handle,0,path,ref size)?path.ToString():null;
        }
        static bool During(SafeProcessHandle parent,long born){
            long start,exit,k,u;
            return parent!=null&&!parent.IsInvalid&&GetProcessTimes(parent,out start,out exit,out k,out u)&&
                start>0&&start<=born&&(exit==0||born<=exit);
        }
        // One snapshot on a manual request for a child executable. No module
        // enumeration: the 32-bit plugin also works with a 64-bit game.
        bool Linked(int pid,long born){
            if(launchId<=0||launch==null||launch.IsInvalid)return false;
            if(pid==launchId)return Live(launch);
            if(engine!=null){
                var ps=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),@"System32\WindowsPowerShell\v1.0\powershell.exe");
                if(!Live(launch)||!String.Equals(Image(launch),ps,StringComparison.OrdinalIgnoreCase))return false;
            }
            var tree=new Dictionary<int,int>();
            using(var snapshot=CreateToolhelp32Snapshot(2,0)){
                var entry=new ProcessEntry{size=(uint)Marshal.SizeOf(typeof(ProcessEntry))};
                if(snapshot.IsInvalid||!Process32FirstW(snapshot,ref entry))return false;
                do{tree[entry.pid]=entry.parent;}while(Process32NextW(snapshot,ref entry));
            }
            for(int i=0;i<8;i++){
                int parent;
                if(!tree.TryGetValue(pid,out parent)||parent<=0||parent==pid)return false;
                if(parent==launchId)return During(launch,born);
                if(engine!=null)return false; // Luma starts Eden directly.
                using(var handle=OpenProcess(0x101000,false,parent)){
                    if(!During(handle,born))return false;
                    long exit,k,u;
                    if(!GetProcessTimes(handle,out born,out exit,out k,out u))return false;
                }
                pid=parent;
            }
            return false;
        }
        static int Front(){
            var h=GetForegroundWindow();int pid;
            return h!=IntPtr.Zero&&IsWindowVisible(h)&&!IsIconic(h)&&GetWindowThreadProcessId(h,out pid)!=0?pid:0;
        }
        internal int ForegroundPid(){
            lock(gate){
                if(disposed||root==null&&engine==null)return 0;
                try{
                    int pid=Front();
                    if(pid<=0)return 0;
                    if(target!=null)return pinned==pid&&Live(target)?pid:0;
                    var handle=OpenProcess(0x101000,false,pid);
                    try{
                        long born,exit,k,u;
                        if(!Live(handle)||!GetProcessTimes(handle,out born,out exit,out k,out u))return 0;
                        string file=Image(handle);
                        if(!Eligible(root,engine,file)||!Stream70.ApplicationFile(file))return 0;
                        if(!Related(launchId,pid,engine!=null,store,Linked(pid,born),started,born))return 0;
                        if(Front()!=pid||!Live(handle))return 0;
                        pinned=pid;target=handle;handle=null;
                        return pid;
                    }finally{if(handle!=null)handle.Dispose();}
                }catch{return 0;}
            }
        }
        internal long PinnedTicks155(int pid){
            lock(gate){
                long born,exit,k,u;
                if(!Pinned145(pid)||!GetProcessTimes(target,out born,out exit,out k,out u)||born<=0)return 0;
                return DateTime.FromFileTimeUtc(born).Ticks;
            }
        }
        internal bool Pinned145(int pid){
            lock(gate)return !disposed&&pinned==pid&&pid>0&&Live(target);
        }
        public void Dispose(){
            lock(gate){
                disposed=true;
                if(target!=null)target.Dispose();
                if(launch!=null)launch.Dispose();
            }
        }
    }
}
