using System;
using System.Threading;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;

partial class Luz {
    NativeLibrary159.Entry[] nativeList159=new NativeLibrary159.Entry[0];
    NativeLibrary159.Entry pickedPower159;
    string nativeRequest159="";
    DateTime nativeDeadline159;
    EventWaitHandle librarySignal159;
    RegisteredWaitHandle libraryWait159;
    void BindLibrary159(bool start){
        librarySignal159=new EventWaitHandle(false,EventResetMode.AutoReset,PanelBus154+"Library159");
        libraryWait159=ThreadPool.RegisterWaitForSingleObject(librarySignal159,delegate{
            try{BeginInvoke(new Action(()=>{
                if(stopSheet154||IsDisposed||Disposing||changing156||wide154!=null&&!Enabled)return;
                // Bring the library through the same path as a local menu
                // request. Simply focusing an existing library leaves the
                // controller captured by a still-visible topmost sheet.
                ++routeTicket154;
                OpenNative159();
            }));}
            catch(InvalidOperationException){}
        },null,Timeout.Infinite,false);
        GameExit155.NativeSession159=(image,pid,born)=>pid==nativePid159&&born==nativeBirth159&&
#if LUMA_PARITY
            ClassicRemote.Active(image,pid,born)!=null;
#else
            NativeLibrary159.Active(image,pid,born)!=null;
#endif
        if(start)BeginInvoke(new Action(OpenNative159));
        else BeginInvoke(new Action(LoadShelf160));
    }
    void EndLibrary159(){
#if LUMA_PARITY
        EndStream161();
#endif
        if(currentTitle160!="")Presence160("");
        GameExit155.NativeSession159=null;
        if(libraryWait159!=null)libraryWait159.Unregister(null);
        if(librarySignal159!=null)librarySignal159.Dispose();
        if(HasNative159)native159.Close();
    }
    static ConsoleLibrary80.Entry AsLocal159(NativeLibrary159.Entry x){
        return new ConsoleLibrary80.Entry{id=x.guid,name=x.name,source=x.source,platform=x.source,installed=true};
    }
    ConsoleLibrary80.Entry[] PowerSources159(){
        if(HasNative159||nativeList159.Length>0)return nativeList159.Select(AsLocal159).ToArray();
#if LUMA_PARITY
        return new ConsoleLibrary80.Entry[0];
#else
        return ConsoleLibrary80.Read().items.Values.Where(x=>x.installed&&!x.downloading).ToArray();
#endif
    }
    long nativeBirth159;
    int nativePid159;
    string nativeGame159="";
    // A request is not evidence that a game is running. Require an exact
    // foreground process match before leasing per-game resources, then retain
    // its PID and creation time while the overlay has focus.
    string[] RunningNative159(){
        if(nativePid159>0){
            try{using(var proc=Process.GetProcessById(nativePid159))
                if(proc.StartTime.ToUniversalTime().Ticks==nativeBirth159&&!proc.HasExited){ObserveSession160();return new[]{nativeGame159};}
            }catch{}
            nativePid159=0;nativeGame159="";NativeStopped160();
        }
        if(nativeList159.Length==0||nativeRequest159==""||DateTime.UtcNow>nativeDeadline159)return new string[0];
        var h=ProfileWindow154(GetForegroundWindow());
        int pid;
        if(h!=IntPtr.Zero&&GetWindowThreadProcessId(h,out pid)!=0&&pid>4){
            var entry=nativeList159.FirstOrDefault(t=>t.id==nativeRequest159);
            if(entry!=null){
                var game=ReadGame158(h);
                if(game!=null&&game.id==entry.guid&&game.pid==pid){
                    nativePid159=pid;nativeBirth159=game.born;nativeGame159=ConsoleLibrary80.Key(game.id);
                    nativeRequest159="";
                    NativeStarted160(entry);
                    return new[]{nativeGame159};
                }
            }
        }
        return new string[0];
    }
#if !LUMA_PARITY
    internal sealed partial class GameData156 {
        string nativeCover159="",nativeWall159="";
        static GameData156 NativePc159(int pid,long born,string path){
            var x=NativeLibrary159.Active(path,pid,born);
            if(x==null)return null;
            var data=new GameData156{pid=pid,born=born,started=born,id=x.guid,title=x.name,store=x.source,
                platform="PC (Windows)",nativeCover159=x.cover,nativeWall159=x.background,
                guide=x.source=="Steam"?"https://steamcommunity.com/app/"+x.token+"/guides/":""};
            if(!data.Normalize(pid,born))return null;
            data.Revision=-1;return data;
        }
    }
#endif
    sealed partial class NativeView159 {
        int action159;
        void OpenEnergyForSelected159(){
            if(Selected==null||More||preview)return;
            app.pickedPower159=Selected;
            try{app.QuickSystem159("energy");}finally{app.pickedPower159=null;}
        }
    }
}
