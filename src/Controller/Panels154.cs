using System;
using System.Diagnostics;
using System.IO;
using System.Security.AccessControl;
using System.Threading;

public partial class Pad {
    const string panelBus154=@"Local\Luma.Panels154.";
    enum PanelAction154 { None,Menu,Quick
#if LUMA_PARITY
        ,Library159
#endif
    }
    static readonly PanelLease154 panels154=new PanelLease154();

    // Luma owns both events. A hung UI cannot renew this lease. Stop suppressing
    // the game on timeout, even if the manual event is still set. Never write
    // HidHide settings or reconnect a device when switching between panels.
    sealed class PanelLease154 {
        internal bool visible;
        long pulseAt=-1,guardUntil;
        internal bool Muted(long now){return visible||now<guardUntil;}
        internal void Opening(long now){guardUntil=now+450;}
        internal bool Update(long now,bool shown,bool pulse){
            if(!shown)pulseAt=-1;
            else if(pulseAt<0||pulse)pulseAt=now;
            bool active=shown&&now>=pulseAt&&now-pulseAt<2000;
            if(active==visible)return false;
            visible=active;
            guardUntil=active?0:now+80;
            return true;
        }
    }
    static bool ReadPanel154(string name){
        // Short-lived handles prevent a crashed instance leaving stale state.
        EventWaitHandle ev;
        if(!EventWaitHandle.TryOpenExisting(name,EventWaitHandleRights.Synchronize,out ev))return false;
        using(ev)return ev.WaitOne(0);
    }
    static bool SignalPanel154(string name){
        EventWaitHandle ev;
        if(!EventWaitHandle.TryOpenExisting(name,EventWaitHandleRights.Modify,out ev))return false;
        using(ev)return ev.Set();
    }
    static long nextPanelLaunch154;
    static bool OpenPanel154(PanelAction154 action,long now){
        if(action==PanelAction154.None)return false;
        try{
            if(SignalPanel154(panelBus154+action))return true;
            if(now<nextPanelLaunch154)return false;
            string file=Path.GetFullPath(Path.Combine(profileDir,"Luma.exe"));
            if(!String.Equals(Path.GetDirectoryName(file),profileDir,StringComparison.OrdinalIgnoreCase)||
               !File.Exists(file)||((File.GetAttributes(file)|File.GetAttributes(profileDir))&FileAttributes.ReparsePoint)!=0)return false;
            // A running Luma may still be starting its tray. Do not spawn a
            // second copy against an unresponsive or incompatible instance.
            int session;
            using(var self=Process.GetCurrentProcess())session=self.SessionId;
            bool running=false;
            foreach(var process in Process.GetProcessesByName("Luma"))using(process){
                try{if(process.SessionId==session&&String.Equals(process.MainModule.FileName,file,
                    StringComparison.OrdinalIgnoreCase))running=true;}
                catch(InvalidOperationException){} // Process exited during enumeration.
            }
            if(running)return SignalPanel154(panelBus154+action);
            nextPanelLaunch154=now+4000;
            string args=action==PanelAction154.Quick?"--rapido-luma":"--menu-luma";
#if LUMA_PARITY
            if(action==PanelAction154.Library159)args="--biblioteca-luma";
#endif
            using(var process=Process.Start(new ProcessStartInfo(file,args){
                UseShellExecute=false,WorkingDirectory=profileDir
            }))return process!=null;
        }catch(Exception){return false;}
    }
    static void RequestPanel154(PanelAction154 action,long now){
        if(!OpenPanel154(action,now)){
            lastAction="Luma no disponible";
            if(tray!=null)Balloon("No se pudo abrir el menú. Comprueba que Luma esté actualizado.");
            return;
        }
        lastAction=panels154.visible?"Cerrar Luma":action==PanelAction154.Quick?"Ajustes rápidos":"Menú de Luma";
        if(!panels154.visible)panels154.Opening(now);
        ResetInput154();
    }
    static void ResetInput154(){
        owner=0;verifyAt=0;nextTelemetry=0;contextAt=0;checkGame=0;
        foreach(var p in pads.Values){
            p.rx=p.ry=0;
            p.gesture=new SquareGesture();
        }
    }
    static void PanelTick154(long now){
        bool shown=false,pulse=false;
        try{
            shown=ReadPanel154(panelBus154+"Visible");
            pulse=shown&&ReadPanel154(panelBus154+"Pulse");
        }catch(Exception){shown=false;}
        if(panels154.Update(now,shown,pulse))ResetInput154();
    }

    bool priorShoulder154,priorLeft154,releaseAim154,releaseStick154;
    bool StickReady154(bool panel){
        // Navigation is a digital direction beyond 19000. Do not let the
        // direction used to close a panel leak into gameplay, even for a
        // single frame. Leave space for ordinary hardware drift at rest.
        int deflection=Math.Max(Math.Abs((int)axOut),Math.Abs((int)ayOut));
        if(panel&&deflection>19000)releaseStick154=true;
        if(deflection<16000)releaseStick154=false;
        return !releaseStick154;
    }
    PanelAction154 HomePanel154(long now,bool held,bool shoulder,bool legacy){
        bool press=shoulder&&!priorShoulder154;
        priorShoulder154=shoulder;
        bool left=(menu152&256)!=0;
        bool leftPress=left&&!priorLeft154;
        priorLeft154=left;
        bool muted=panels154.Muted(now);
        // Home plus a fresh shoulder on the SAME controller. A shoulder held
        // in gameplay does not change Home. Resolve this before the long-press
        // timer, so even a slow chord cancels the close preview safely.
        bool fresh=homeLast150>=0&&now>=homeLast150&&now-homeLast150<=HomeGap150;
        bool owns=activeHome150==this;
        bool start=held&&activeHome150==null&&!homeLatch150;
        // A visible sheet already consumes the shoulder via menu152. Do
        // not send Quick or a trailing Menu that would close the new side.
        // Include the release frame in case the two edges were sampled together.
        bool switchSide=panels154.visible&&(press||leftPress);
        if(!legacy&&fresh&&(owns||start)&&(switchSide||held&&(press||leftPress)&&!muted)){
            CancelHome150();
            homeLatch150=held;
            homeLast150=now;
            if(switchSide)return PanelAction154.None;
            return leftPress&&!press?PanelAction154.Menu:PanelAction154.Quick;
        }
        bool tap=StepHome150(now,held,legacy||muted);
        // Menu is also Luma's close command when either side is visible.
        if(!tap||legacy)return PanelAction154.None;
        return panels154.visible?PanelAction154.Menu:PanelAction154.Quick;
    }
}
