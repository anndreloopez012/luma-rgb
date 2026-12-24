using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;

public partial class Pad {
    static partial void HomeProgress150(uint id,string app,int elapsedMs);
    static partial void HomeEnd150(uint id,string result);

    // Physical Home is independent of the selected profile, gyro owner and
    // virtual output. Only a fresh press can start a countdown. No other pad
    // can inherit its time, including one already held when the owner leaves.
    const int HomeLimit150=3000,HomeGap150=250;
    static Pad activeHome150;
    interface IHomeTarget150:IDisposable {
        bool Current();
        void Progress(uint pad,int elapsed);
        string End();
    }
    static Func<IHomeTarget150> captureHome150=HomeTarget150.Capture;
    IHomeTarget150 homeTarget150;
    long homeLast150=-1,homeStart150,homeRawAt150=-1,homeNext150,homeOpened150=-1;
    bool homeLatch150,homeNotice150,homeRawRelease150,homeRawDown150;
    IntPtr homeHid150;

    void RawHome150(IntPtr device,bool pressed){
        // A release and a new press may both arrive between two SDL polls.
        // Never join these into one continuous press.
        long now=clock.ElapsedMilliseconds;
        if(activeHome150==this&&((homeHid150!=IntPtr.Zero&&homeHid150!=device)||
           (pressed&&homeRawRelease150)||(homeRawAt150>=0&&now-homeRawAt150>HomeGap150)))CancelHome150();
        homeHid150=device;
        homeRawAt150=now;
        homeRawDown150=pressed;
        homeRawRelease150=!pressed&&activeHome150==this;
    }
    void ReadHome150(){
        long now=clock.ElapsedMilliseconds;
        home=SDL_GetGamepadButton(dev,5)!=0;
        bool held=home;
        if(homeOpened150<0)homeOpened150=now;
        if(homeRawAt150>=0){
            if(now-homeRawAt150<=HomeGap150)held=homeRawDown150;
            else{
                // A sleeping receiver can retain the last SDL sample. Require
                // neutral and another fresh press after losing the HID stream.
                if(homeRawDown150||activeHome150==this)CancelHome150();
                homeRawAt150=-1;homeHid150=IntPtr.Zero;
            }
        }
        if(now-homeOpened150<HomeGap150){
            homeLatch150=held;homeLast150=now;return;
        }
        var action=HomePanel154(now,held,SDL_GetGamepadButton(dev,10)!=0,
            MutedBar133(now)||stopEden133!=null);
        if(action!=PanelAction154.None&&now>nextAction){
            nextAction=now+250;
            RequestPanel154(action,now);
        }
    }
    void CancelHome150(){
        homeLatch150=true;
        if(activeHome150==this)FinishHome150("cancelled");
    }
    void FinishHome150(string result){
        activeHome150=null;
        if(homeTarget150!=null){homeTarget150.Dispose();homeTarget150=null;}
        if(homeNotice150||result!="cancelled"){
            try{HomeEnd150(id,result);}catch{}
        }
        homeNotice150=false;homeRawRelease150=false;
    }
    bool StepHome150(long now,bool held,bool blocked){
        bool gap=homeLast150<0||now<homeLast150||now-homeLast150>HomeGap150;
        homeLast150=now;
        if(gap){
            CancelHome150();homeLatch150=held;
            return false;
        }
        if(!held){
            homeLatch150=false;
            if(activeHome150!=this)return false;
            bool tap=!homeNotice150&&now-homeStart150<900&&(homeTarget150==null||homeTarget150.Current());
            FinishHome150("cancelled");
            return tap;
        }
        if(!homeLatch150){
            homeLatch150=true;
            if(activeHome150!=null)return false;
            homes++;activeHome150=this;homeStart150=now;
            homeRawRelease150=false;homeNext150=now+550;
            homeTarget150=blocked?null:captureHome150();
            return false;
        }
        if(activeHome150!=this)return false;
        long elapsed=now-homeStart150;
        if(homeTarget150==null){
            // Retain the regular short tap over the shell or Game Bar.
            if(elapsed>HomeLimit150)FinishHome150("protected");
            return false;
        }
        if(blocked||!homeTarget150.Current()){
            CancelHome150();return false;
        }
        if(elapsed>HomeLimit150){
            // A Manba which was streaming full reports must itself confirm
            // the held state beyond 3 s. Never extrapolate from its last frame.
            if(homeRawAt150>=0&&homeRawAt150-homeStart150<=HomeLimit150)return false;
            string result="cancelled";
            try{
                if(homeNotice150&&homeTarget150.Current())
                    result=homeTarget150.End();
            }catch{result="failed";}
            finally{FinishHome150(result);}
        }else if(now>=homeNext150){
            homeNext150=now+30;homeNotice150=true;
            try{homeTarget150.Progress(id,(int)elapsed);}
            catch{CancelHome150();}
        }
        return false;
    }

    // Never close a shell host, a shared system process, Luma itself or a
    // store on behalf of a game. Installed emulators are ordinary user apps.
    static bool HomeApp150(string image){
        if(String.IsNullOrWhiteSpace(image)||!Path.IsPathRooted(image)||
           !image.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))return false;
        string windows=Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        if(windows==""||image.StartsWith(windows+@"\",StringComparison.OrdinalIgnoreCase))return false;
        string name=Path.GetFileNameWithoutExtension(image).ToLowerInvariant();
        if(name==""||name.StartsWith("luma")||name.StartsWith("playnite")||name.StartsWith("gamebar")||
           name.StartsWith("xbox")||name.StartsWith("manbaconsola")||name.StartsWith("shellexperiencehost")||
           name.StartsWith("startmenuexperiencehost"))return false;
        switch(name){
            case "explorer":case "applicationframehost":case "searchhost":case "searchapp":
            case "dwm":case "winlogon":case "logonui":case "systemsettings":case "taskmgr":
            case "credentialuibroker":case "textinputhost":case "conhost":case "runtimebroker":
            case "msedgewebview2":case "openrgb":case "sunshine":case "winpollo":
            case "steam":case "steamwebhelper":case "epicgameslauncher":case "epicwebhelper":
            case "galaxyclient":case "galaxyclient helper":case "gamingservices":return false;
        }
        return true;
    }

    sealed class HomeTarget150 : IHomeTarget150 {
        [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(IntPtr process,uint ms);
        [DllImport("kernel32.dll")] static extern bool IsProcessCritical(IntPtr process,out bool critical);
        [DllImport("kernel32.dll")] static extern bool TerminateProcess(IntPtr process,uint status);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]
        static extern bool QueryFullProcessImageName(IntPtr process,int flags,StringBuilder image,ref int size);
        [DllImport("advapi32.dll")] static extern bool OpenProcessToken(IntPtr process,int rights,out IntPtr token);
        [DllImport("advapi32.dll")] static extern bool GetTokenInformation(IntPtr token,int kind,out int value,int size,out int returned);
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr window,int cmd);
        [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int Style(IntPtr window,int kind);
        delegate void FocusEvent(IntPtr hook,uint code,IntPtr hwnd,int obj,int child,uint tid,uint stamp);
        [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint first,uint last,IntPtr module,FocusEvent callback,uint process,uint thread,uint flags);
        [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr hook);
        static readonly FocusEvent focusChange=FocusChanged;
        static void FocusChanged(IntPtr hook,uint code,IntPtr hwnd,int obj,int child,uint tid,uint stamp){
            var pad=activeHome150;
            var target=pad==null?null:pad.homeTarget150 as HomeTarget150;
            if(target!=null&&hook==target.watch&&hwnd!=target.window)target.lost=true;
        }
        int pid;
        uint thread;
        bool lost;
        IntPtr window,observed,watch;
        string app;
        const uint QueryAndSync=0x101000; // SYNCHRONIZE and PROCESS_QUERY_LIMITED_INFORMATION

        static bool SameUser(IntPtr process){
            IntPtr token;
            if(!OpenProcessToken(process,8,out token))return false;
            try{
                int elevated,size;
                if(!GetTokenInformation(token,20,out elevated,4,out size)||size!=4||elevated!=0)return false;
                using(var own=WindowsIdentity.GetCurrent())
                using(var other=new WindowsIdentity(token))
                    return own.User!=null&&own.User.Equals(other.User);
            }finally{CloseBar133(token);}
        }
        static bool Allowed(IntPtr process){
            bool critical;
            return process!=IntPtr.Zero&&IsProcessCritical(process,out critical)&&!critical&&SameUser(process);
        }
        internal static HomeTarget150 Capture(){
            var target=new HomeTarget150();
            bool valid=false;
            try{
                target.window=GetForegroundWindow();
                if(target.window==IntPtr.Zero||target.window==GetShellWindow()||ActiveBar133())return null;
                target.thread=GetWindowThreadProcessId(target.window,out target.pid);
                if(target.thread==0||target.pid<=4)return null;
                using(var self=Process.GetCurrentProcess())
                using(var other=Process.GetProcessById(target.pid))
                    if(self.Id==target.pid||self.SessionId==0||self.SessionId!=other.SessionId)return null;
                target.observed=OpenBar133(QueryAndSync,false,target.pid);
                if(!Allowed(target.observed))return null;
                int size=2048;
                var image=new StringBuilder(size);
                if(!QueryFullProcessImageName(target.observed,0,image,ref size)||!HomeApp150(image.ToString()))return null;
                target.app=Path.GetFileNameWithoutExtension(image.ToString());
                // Only watch foreground changes during this physical press.
                // Detect an Alt+Tab out and back between two polling frames.
                target.watch=SetWinEventHook(3,3,IntPtr.Zero,focusChange,0,0,0);
                if(target.watch==IntPtr.Zero||!target.Current())return null;
                valid=true;
                return target;
            }catch{return null;}
            finally{if(!valid)target.Dispose();}
        }
        public bool Current(){
            int current;
            if(lost||observed==IntPtr.Zero||GetForegroundWindow()!=window||
               GetWindowThreadProcessId(window,out current)!=thread||current!=pid||
               !IsWindowVisible(window)||!IsWindowEnabled(window)||IsIconic(window)||
               GetWindow(window,4)!=IntPtr.Zero||(Style(window,-20)&0x08000080)!=0||
               WaitForSingleObject(observed,0)!=258)return false;
            IntPtr popup=GetLastActivePopup(window);
            return popup==IntPtr.Zero||popup==window||!IsWindowVisible(popup);
        }
        public void Progress(uint pad,int elapsed){HomeProgress150(pad,app,elapsed);}
        public string End(){
            // The original handle stays open until after the final identity
            // check. If it has exited, even a reused PID cannot be targeted.
            if(ActiveBar133()||!Current())return "cancelled";
            IntPtr handle=OpenBar133(QueryAndSync|1,false,pid);
            if(handle==IntPtr.Zero)return "failed";
            try{
                if(!Allowed(handle))return "protected";
                if(!Current()||GetForegroundWindow()!=window)return "cancelled";
                if(!TerminateProcess(handle,1))return "failed";
                return WaitForSingleObject(handle,120)==0?"closed":"failed";
            }finally{CloseBar133(handle);}
        }
        public void Dispose(){
            if(watch!=IntPtr.Zero){UnhookWinEvent(watch);watch=IntPtr.Zero;}
            if(observed!=IntPtr.Zero){CloseBar133(observed);observed=IntPtr.Zero;}
        }
    }
}
