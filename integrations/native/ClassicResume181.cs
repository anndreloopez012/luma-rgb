using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Game=NativeLibrary159.Entry;

internal sealed partial class ClassicHost {
    delegate bool Visit181(IntPtr h,IntPtr data);
    [DllImport("user32.dll")] static extern bool EnumDesktopWindows(IntPtr desktop,Visit181 visit,IntPtr data);
    [DllImport("user32.dll",EntryPoint="IsWindowVisible")] static extern bool Visible181(IntPtr h);
    [DllImport("user32.dll",EntryPoint="GetWindow")] static extern IntPtr Owner181(IntPtr h,uint code);
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int Style181(IntPtr h,int index);

    // Rebuild a live session from this desktop and the current installed
    // catalogue only. No persisted PID, window title, process name or IPC input
    // can identify a game. Do not guess between two games or two instances.
    static Playing179 FindSession181(Game[] games){
        if(!games.Any(g=>g.start!=null&&(g.file!=""||g.source=="Steam")))return null;
        Playing179 found=null;
        try{
            using(var self=Process.GetCurrentProcess()){
                int own=self.Id,session=self.SessionId;
                var desktop=GetThreadDesktop(GetCurrentThreadId());
                if(session==0||desktop==IntPtr.Zero)return null;
                bool complete=EnumDesktopWindows(desktop,delegate(IntPtr h,IntPtr unused){
                    try{
                        int id;
                        if(!Visible181(h)||Owner181(h,4)!=IntPtr.Zero||(Style181(h,-20)&0x08000080)!=0||
                            GetWindowThreadProcessId(h,out id)==0||id<=4||id==own)return true;
                        using(var process=Process.GetProcessById(id)){
                            if(process.SessionId!=session)return true;
                            var path=process.MainModule.FileName;
                            long born=process.StartTime.ToUniversalTime().Ticks;
                            var verified=NativeLibrary159.Active(path,id,born);
                            // Folder heuristics alone do not authorize adoption.
                            // Steam also requires the live app ID and its manifest.
                            if(verified==null||!String.Equals(verified.file,path,StringComparison.OrdinalIgnoreCase)&&
                                (verified.source!="Steam"||!GameExit155.Steam(path)))return true;
                            var game=NativeLibrary159.Resolve(games,verified);
                            if(game==null||game.start==null||process.MainWindowHandle!=h||process.HasExited)return true;
                            if(found!=null)return false;
                            found=new Playing179(game,h,id,born);
                        }
                    }catch{ /* inaccessible or vanished window */ }
                    return true;
                },IntPtr.Zero);
                return complete&&found!=null&&found.Matches()?found:null;
            }
        }catch{return null;}
    }
    // The game already owns its files. Never repeat launch preparation,
    // restore saves or backfill time before this player actually joined.
    async void Follow181(Playing179 session){
        try{await Recover181(session,GetForegroundWindow,RestoreAfterGame);}
        catch{if(!disposed)Notice("La partida cambió al abrir la biblioteca.");}
    }
    async Task Recover181(Playing179 session,Func<IntPtr> foreground,Action<long> restore){
        if(disposed||pending||timed!=""||session==null||!all.Contains(session.game)||!session.Matches())return;
        using(var process=Match(session.game,session.window)){
            if(process==null||process.Id!=session.pid||process.StartTime.ToUniversalTime().Ticks!=session.born)return;
            pending=true;
            try{
                StopIntro();Motion();
                Notice("Partida en curso · "+session.game.name);
                await Track181(session,process,foreground,restore,false);
            }catch{
                if(!disposed)Notice("No se pudo mantener la conexión con el juego.");
            }finally{
                Detach179();EndContext();pending=false;
                if(!disposed)Return();
            }
        }
    }
}
