using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Runtime.InteropServices;

partial class Luz {
    const string PanelBus154=@"Local\Luma.Panels154.";
    const int leftHot154=0x4901,rightHot154=0x4902;
    readonly EventWaitHandle[] panelEvents154=new EventWaitHandle[4];
    readonly RegisteredWaitHandle[] panelWaits154=new RegisteredWaitHandle[2];
    Sheet154 sheet154;
    bool stopSheet154,hotLeft154,hotRight154;
    int routeTicket154;
    [DllImport("user32.dll",EntryPoint="IsIconic")] static extern bool Iconic154(IntPtr h);
    [DllImport("user32.dll",EntryPoint="IsWindow")] static extern bool Valid154(IntPtr h);
    static string PanelArg154(string[] args){
        return args.Contains("--menu-luma")?"Menu":args.Contains("--rapido-luma")?"Quick":null;
    }
    static bool Signal154(string name){return SendPanel154(PanelBus154+name);}
    static bool SendPanel154(string name){
        try{using(var ev=EventWaitHandle.OpenExisting(name))return ev.Set();}catch{return false;}
    }
    void BeginPanels154(string start){
        for(int i=0;i<4;i++){
            string name=new[]{"Menu","Quick","Visible","Pulse"}[i];
            panelEvents154[i]=new EventWaitHandle(false,i==2?EventResetMode.ManualReset:EventResetMode.AutoReset,PanelBus154+name);
            if(i>=2)panelEvents154[i].Reset();
        }
        for(int i=0;i<2;i++){
            bool right=i==1;
            panelWaits154[i]=ThreadPool.RegisterWaitForSingleObject(panelEvents154[i],delegate{
                try{BeginInvoke((Action)delegate{if(!stopSheet154)Panel154(right);});}catch(InvalidOperationException){}
            },null,Timeout.Infinite,false);
        }
        hotLeft154=RegisterHotKey(Handle,leftHot154,0x4003,0x4c);
        hotRight154=RegisterHotKey(Handle,rightHot154,0x4003,0x52);
        VisibleChanged+=delegate{WideClosed156();};
        if(start!=null)BeginInvoke((Action)delegate{Panel154(start=="Quick");});
    }
    bool HotPanel154(int id){
        if(id==leftHot154&&hotLeft154){Panel154(false);return true;}
        if(id==rightHot154&&hotRight154){Panel154(true);return true;}
        return false;
    }
    void StopPanels154(){
        stopSheet154=true;routeTicket154++;EndLibrary159();
        if(wide154!=null)RestoreHost156();
        if(sheet154!=null)sheet154.End(false);
        DropCurtain156();
        if(hotLeft154)UnregisterHotKey(Handle,leftHot154);
        if(hotRight154)UnregisterHotKey(Handle,rightHot154);
        foreach(var w in panelWaits154)if(w!=null)w.Unregister(null);
        foreach(var h in panelEvents154)if(h!=null)h.Dispose();
    }
    void Pulse154(){if(panelEvents154[3]!=null)panelEvents154[3].Set();}
    sealed class Destination154 {
        internal IntPtr previous,sheet;
        internal GameExit155 game;
#if LUMA_PARITY
        internal ClassicHost.Playing179 session179;
#endif
        internal int pid,app155=-1;
        internal bool right;
        internal string page="",key="";
        internal Destination154(IntPtr handle){
            previous=handle;
            if(handle!=IntPtr.Zero)game=GameExit155.Capture(handle);
            if(handle!=IntPtr.Zero)GetWindowThreadProcessId(handle,out pid);
        }
        internal bool Alive{
            get{int p;return previous!=IntPtr.Zero&&Valid154(previous)&&GetWindowThreadProcessId(previous,out p)!=0&&p==pid;}
        }
        internal void Focus(){if(Alive)Focus154(previous);}
    }
    volatile Destination154 active154;
    Destination154 wide154;
    IntPtr ProfileWindow154(IntPtr h){
        var target=active154;
        return target!=null&&(h==target.sheet||wide154!=null&&SameApp156(h,target.sheet))&&target.Alive?target.previous:h;
    }
    static void Focus154(IntPtr window){
        if(window==IntPtr.Zero||!Valid154(window))return;
        if(Iconic154(window))ShowWindowAsync(window,9);
        SetForegroundWindow(window);
    }
    void Panel154(bool quick){
        if(stopSheet154||IsDisposed||Disposing)return;
        ++routeTicket154;
        if(changing156)return;
        if(wide154!=null){LeaveWide156(true);return;}
        if(sheet154!=null){
            if(quick&&!sheet154.RightSide)sheet154.Switch(true);
            else sheet154.End(true);
            return;
        }
        var origin=new Destination154(GetForegroundWindow()){right=quick};
#if LUMA_PARITY
        // Remember the launch even if the player has returned to the library.
        // Never replace a different foreground game or its exit authorization.
        if(HasNative159&&origin.game==null){
            var session=native159.Running179;
            if(session!=null&&(session.window==origin.previous||ReadGame158(origin.previous)==null))
                origin.session179=session;
        }
#endif
        ShowSheet154(origin);
    }
    void ShowSheet154(Destination154 origin){
        if(stopSheet154||sheet154!=null)return;
        var overlay=new Sheet154(this,origin,false);
        sheet154=overlay;
        try{
            origin.sheet=overlay.Handle;active154=origin;
            Pulse154();
            if(panelEvents154[2]!=null)panelEvents154[2].Set();
            BeginCurtain156(origin);
            if(curtain156!=null)overlay.Owner=curtain156;
            overlay.Show();
            if(!overlay.IsDisposed){overlay.Activate();Focus154(origin.sheet);}
        }catch{
            Release154(overlay);overlay.Dispose();Hint154("No se pudo abrir el panel. Vuelve a intentarlo.");
        }
    }
    void Release154(Sheet154 sender){
        if(sender!=sheet154)return;
        sheet154=null;active154=null;
        if(wide154!=null)RestoreHost156();
        if(sender.Owner==curtain156)sender.Owner=null;
        DropCurtain156();
        if(panelEvents154[2]!=null)panelEvents154[2].Reset();
    }
    void Wide154(Destination154 origin,Action command){
        if(sheet154==null||changing156||stopSheet154||wide154!=null)return;
        if(origin.previous==Handle){
            sheet154.End(false);Reveal();if(Home57())command();return;
        }
        changing156=true;
        try{
            priorTop156=TopMost;priorOwner156=Owner;
            wide154=origin;
            stageArea155=(origin.Alive?Screen.FromHandle(origin.previous):Screen.FromPoint(Cursor.Position)).Bounds;
            if(curtain156!=null){Owner=curtain156;curtain156.Dim156(true);}
            TopMost=true;
            Pulse154();
            Reveal();Align155(true);
            sheet154.Expand156();
            if(Home57())command();
            if(Visible&&Enabled&&sheet154!=null){Focus154(Handle);Pulse154();}
        }catch{
            changing156=false;LeaveWide156(true);
            Hint154("No se pudo abrir esta sección del panel.");
        }finally{changing156=false;WideClosed156();}
    }
    bool ReturnWide154(){
        if(wide154==null||Front57!=null||stopSheet154||sheet154==null||changing156)return false;
        changing156=true;
        try{
            if(curtain156!=null)curtain156.Dim156(false);
            Hide();RestoreHost156();
            sheet154.Resume156();return true;
        }finally{changing156=false;}
    }
    void Hint154(string note){
        try{tray.ShowBalloonTip(3300,"Luma",note,ToolTipIcon.Info);}catch{}
    }
    static readonly string[] routes154={"Home","Library","Search","Friends","Store","Music","Profile","Native","Classic","Console","Orbit"
#if LUMA_PARITY
        ,"Downloads"
#endif
    };
    static IntPtr LauncherWindow154(){
#if LUMA_PARITY
        return IntPtr.Zero;
#else
        IntPtr result=IntPtr.Zero;
        foreach(var p in Process.GetProcessesByName("Playnite.FullscreenApp")){
            using(p)try{
                if(p.MainWindowHandle!=IntPtr.Zero&&String.Equals(p.MainModule.FileName,PlaynitePath,StringComparison.OrdinalIgnoreCase))result=p.MainWindowHandle;
            }catch{}
        }
        return result;
#endif
    }
#if LUMA_PARITY
    static string LibraryRoute160(string route){return route=="Native"?"Console":route;}
#else
    static string LibraryRoute160(string route){return route=="Native"?"Console":route=="Music"?"Orbit":route;}
#endif
#if LUMA_PARITY
    void Route154(string route){
        if(stopSheet154||!routes154.Contains(route))return;
        OpenNative159();
        if(HasNative159)native159.Go160(LibraryRoute160(route=="Classic"?"Library":route));
    }
#else
    async void Route154(string route){
        if(!routes154.Contains(route))return;
        if(route!="Classic"){
            OpenNative159();
            if(HasNative159)native159.Go160(LibraryRoute160(route));
            return;
        }
        if(wide154!=null){LeaveWide156(false);if(wide154!=null)return;}
        int token=++routeTicket154;
        try{
            if(!File.Exists(PlaynitePath)){Hint154("Activa Playnite en los módulos de Luma.");return;}
            var window=LauncherWindow154();
            if(window==IntPtr.Zero){
                using(var p=Process.Start(new ProcessStartInfo(PlaynitePath,"--startfullscreen --hidesplashscreen"){
                    UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(PlaynitePath)
                })){}
            }
            bool focused=false;
            for(int attempt=0;attempt<100&&token==routeTicket154&&!stopSheet154;attempt++){
                if(window==IntPtr.Zero||!Valid154(window))window=LauncherWindow154();
                if(window!=IntPtr.Zero){
                    if(!focused){Focus154(window);focused=true;}
                    if(SendPanel154(@"Local\Luma.Playnite154."+route))return;
                }
                await Task.Delay(150);
            }
            if(token==routeTicket154&&!stopSheet154)Hint154("Playnite no respondió. Revisa el complemento Luma Deck.");
        }catch{Hint154("No se pudo abrir Playnite.");}
    }
#endif
}
