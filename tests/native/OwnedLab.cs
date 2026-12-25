using System;
using System.IO;
using System.Diagnostics;
using System.Text;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using System.ComponentModel;
using Keys=System.Windows.Forms.Keys;

// Only compiled into the developer host with -LocalGames. The commercial
// binary is never in the package or the repository. No client, plugin,
// command line from a manifest or account registration is used.
sealed partial class PrivateGameBox:IDisposable{
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct Startup {
        public int size;public string reserved,desktop,title;public int x,y,width,height,cols,rows,fill,flags;
        public short show,extra;public IntPtr bytes,input,output,error,attributes;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Info{public IntPtr h,t;public int pid,tid;}
    [StructLayout(LayoutKind.Sequential)]
    struct Caps{public IntPtr sid,items;public int count,reserved;}
    [DllImport("userenv",CharSet=CharSet.Unicode)]static extern int CreateAppContainerProfile(string id,string display,string description,IntPtr caps,int count,out IntPtr sid);
    [DllImport("userenv",CharSet=CharSet.Unicode)]static extern int DeleteAppContainerProfile(string id);
    [DllImport("advapi32")]static extern IntPtr FreeSid(IntPtr sid);
    [DllImport("advapi32",SetLastError=true)]static extern bool OpenProcessToken(IntPtr process,int access,out IntPtr token);
    [DllImport("advapi32",SetLastError=true)]static extern bool GetTokenInformation(IntPtr token,int which,out int value,int size,out int read);
    [DllImport("kernel32",SetLastError=true)]static extern bool InitializeProcThreadAttributeList(IntPtr list,int count,int flags,ref IntPtr size);
    [DllImport("kernel32",SetLastError=true)]static extern bool UpdateProcThreadAttribute(IntPtr list,int flags,IntPtr which,ref Caps value,IntPtr size,IntPtr prior,IntPtr read);
    [DllImport("kernel32")]static extern void DeleteProcThreadAttributeList(IntPtr list);
    [DllImport("kernel32")]static extern bool CloseHandle(IntPtr handle);
    [DllImport("kernel32",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool CreateProcess(string exe,StringBuilder cmd,IntPtr proc,IntPtr thread,bool inherit,int flags,IntPtr env,string dir,ref Startup config,out Info result);
    readonly string id="Luma.Test."+Guid.NewGuid().ToString("N");
    readonly string root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Owned");
    IntPtr sid;
    bool profile,verified;
    internal readonly bool interactive;
    public PrivateGameBox(bool visible){interactive=visible;}
    [DllImport("user32",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr OpenDesktop(string name,uint flags,bool inherit,uint access);
    [DllImport("user32",SetLastError=true)]static extern bool GetUserObjectSecurity(IntPtr desk,ref int info,byte[] data,int count,out int needed);
    [DllImport("user32",SetLastError=true)]static extern bool SetUserObjectSecurity(IntPtr desk,ref int info,byte[] data);
    [DllImport("user32")]static extern bool CloseDesktop(IntPtr desk);
    void AllowPrivateWindow(){
        // This SID lives for a single test. Never modify the interactive desktop or window station.
        string name=Environment.GetEnvironmentVariable("LUMA_LAB_DESKTOP");
        Guid uuid;
        if(String.IsNullOrEmpty(name)||!name.StartsWith("LumaLab",StringComparison.Ordinal)||!Guid.TryParseExact(name.Substring(7),"N",out uuid))throw new InvalidOperationException();
        var desk=OpenDesktop(name,0,false,0x60081);
        if(desk==IntPtr.Zero)throw new Win32Exception();
        try{
            int info=4,n;
            GetUserObjectSecurity(desk,ref info,null,0,out n);
            var data=new byte[n];
            if(!GetUserObjectSecurity(desk,ref info,data,n,out n))throw new Win32Exception();
            var sd=new RawSecurityDescriptor(data,0);
            sd.DiscretionaryAcl.InsertAce(sd.DiscretionaryAcl.Count,new CommonAce(AceFlags.None,AceQualifier.AccessAllowed,0x200C7,new SecurityIdentifier(sid),false,null));
            data=new byte[sd.BinaryLength];sd.GetBinaryForm(data,0);
            if(!SetUserObjectSecurity(desk,ref info,data))throw new Win32Exception();
        }finally{CloseDesktop(desk);}
    }
    public void Verify(){
        if(!NativeLibrary159.LocalFolder(root)||!NativeLibrary159.LocalFile(Path.Combine(root,"Guard.exe"),256*1024))throw new InvalidDataException("Staging");
        File.WriteAllText(Path.Combine(root,"readonly.txt"),"probe");
        File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"canary.txt"),"private");
        int hr=CreateAppContainerProfile(id,id,"Luma temporary test",IntPtr.Zero,0,out sid);
        if(hr!=0)Marshal.ThrowExceptionForHR(hr);
        profile=true;
        if(!interactive)AllowPrivateWindow();
        var acl=Directory.GetAccessControl(root);
        acl.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(sid),FileSystemRights.ReadAndExecute,
            InheritanceFlags.ContainerInherit|InheritanceFlags.ObjectInherit,PropagationFlags.None,AccessControlType.Allow));
        Directory.SetAccessControl(root,acl);
        using(var check=Launch("Guard.exe","")){
            if(!check.WaitForExit(13000)){check.Kill();throw new TimeoutException("Guard");}
            if(check.ExitCode!=0)throw new Exception("Canary guard 0x"+check.ExitCode.ToString("X8"));
        }
        verified=true;Console.WriteLine("PASS AppContainer token, zero capabilities, protected canary denied, read-only game, window created");
    }
    public int AvailableChannels(){
        if(!verified)throw new InvalidOperationException();
        using(var check=Launch("Guard.exe"," --channels")){
            if(!check.WaitForExit(5000)){check.Kill();throw new TimeoutException("Channel probe");}
            if(check.ExitCode<40||check.ExitCode>44)throw new Exception("Invalid XInput report "+check.ExitCode);
            return check.ExitCode-40;
        }
    }
    [DllImport("userenv",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern int GetAppContainerFolderPath(string sid,out IntPtr value);
    internal void VerifyTemp(){PrivateTemp();}
    string PrivateTemp(){
        IntPtr value;
        int status=GetAppContainerFolderPath(new SecurityIdentifier(sid).Value,out value);
        if(status!=0)Marshal.ThrowExceptionForHR(status);
        try{
            string folder=Marshal.PtrToStringUni(value).TrimEnd('\\');
            if(String.Equals(Path.GetFileName(folder),"AC",StringComparison.OrdinalIgnoreCase))folder=Path.GetDirectoryName(folder);
            string temp=Path.Combine(folder,"AC","Temp");
            if(!String.Equals(Path.GetFileName(folder),id,StringComparison.OrdinalIgnoreCase)||
                !NativeLibrary159.LocalFolder(temp))throw new InvalidDataException("No isolated temporary folder. Last segment="+Path.GetFileName(folder)+", AC="+Directory.Exists(Path.Combine(folder,"AC"))+", temp="+Directory.Exists(temp));
            return temp;
        }finally{Marshal.FreeCoTaskMem(value);}
    }
    public Process Game(string exe){
        if(!verified||(exe!="Overcooked.exe"&&exe!="Overcooked2.exe"))throw new InvalidOperationException();
        const string flags=" -screen-fullscreen 0 -screen-width 960 -screen-height 540 -noaudio -silent-crashes";
        if(!interactive)return Launch(exe,flags+" -nolog");
        // Save the diagnostic file strictly inside the new AppContainer. The
        // entire profile is deleted on exit. Never expose logs in a report.
        string temp=PrivateTemp();
        string previous=Environment.GetEnvironmentVariable("TEMP"),prior=Environment.GetEnvironmentVariable("TMP");
        try{
            Environment.SetEnvironmentVariable("TMP",temp);
            Environment.SetEnvironmentVariable("TEMP",temp);
            return Launch(exe,flags+" -logFile \""+Path.Combine(temp,"trial-unity.log")+"\"");
        }finally{
            Environment.SetEnvironmentVariable("TEMP",previous);
            Environment.SetEnvironmentVariable("TMP",prior);
        }
    }
    Process Launch(string name,string args){
        var cfg=new Startup{size=Marshal.SizeOf(typeof(Startup)),desktop=interactive?null:Environment.GetEnvironmentVariable("LUMA_LAB_DESKTOP")};
        var caps=new Caps{sid=sid};
        var bytes=IntPtr.Zero;
        InitializeProcThreadAttributeList(IntPtr.Zero,1,0,ref bytes);
        if(bytes==IntPtr.Zero)throw new Win32Exception();
        cfg.attributes=Marshal.AllocHGlobal(bytes);
        bool ready=false;
        try{
            ready=InitializeProcThreadAttributeList(cfg.attributes,1,0,ref bytes);
            if(!ready||!UpdateProcThreadAttribute(cfg.attributes,0,new IntPtr(0x20009),ref caps,new IntPtr(Marshal.SizeOf(typeof(Caps))),IntPtr.Zero,IntPtr.Zero))throw new Win32Exception();
            string path=Path.Combine(root,name);
            Info info;
            if(!CreateProcess(path,new StringBuilder("\""+path+"\""+args),IntPtr.Zero,IntPtr.Zero,false,interactive?0x80000:0x84000,IntPtr.Zero,root,ref cfg,out info))throw new Win32Exception();
            try{
                var p=Process.GetProcessById(info.pid);
                try{
                    int value,len;IntPtr token;
                    if(p.Handle==IntPtr.Zero||!OpenProcessToken(info.h,8,out token))throw new Win32Exception();
                    try{if(!GetTokenInformation(token,29,out value,4,out len)||value!=1)throw new Exception("AppContainer missing");}
                    finally{CloseHandle(token);}
                    return p;
                }catch{if(!p.HasExited)p.Kill();p.Dispose();throw;}
            }finally{CloseHandle(info.t);CloseHandle(info.h);}
        }finally{if(ready)DeleteProcThreadAttributeList(cfg.attributes);Marshal.FreeHGlobal(cfg.attributes);}
    }
    public void Dispose(){
        if(sid!=IntPtr.Zero)FreeSid(sid);
        if(profile){
            int hr=DeleteAppContainerProfile(id);
            if(hr!=0)throw new Exception("Temporary profile cleanup failed: "+id+" 0x"+hr.ToString("X8"));
        }
    }
}

internal static partial class NativeLibrary159{
    internal static Entry OwnedIndex(string folder,string name){
        if(catalog.Length!=0)throw new InvalidOperationException("Separate catalogue required");
        string title=name=="Overcooked.exe"?"Overcooked":"Overcooked 2";
        var entry=GogGame(name=="Overcooked.exe"?"1223053864":"1297999995",title,folder,Path.Combine(folder,name),new string[0]);
        if(entry==null)throw new InvalidDataException("GOG manifest mismatch");
        catalog=new[]{entry};return entry;
    }
}

internal sealed partial class ClassicHost {
    delegate bool OwnedVisitor(IntPtr window,IntPtr arg);
    [DllImport("user32.dll")]static extern bool EnumWindows(OwnedVisitor visitor,IntPtr arg);
    [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")]static extern bool GetClientRect(IntPtr h,out OwnedRect bounds);
    [DllImport("user32.dll")]static extern bool PostMessage(IntPtr h,uint msg,IntPtr w,IntPtr l);
    struct OwnedRect{public int x,y,width,height;}
    [DllImport("user32",SetLastError=true)]static extern IntPtr SendMessageTimeout(IntPtr h,uint message,IntPtr w,IntPtr l,uint flags,uint timeout,out IntPtr result);
    static IntPtr OwnedWindow(Process game){
        if(game==null||game.HasExited)return IntPtr.Zero;
        IntPtr found=IntPtr.Zero;
        EnumWindows(delegate(IntPtr h,IntPtr arg){
            int pid;OwnedRect size;
            if(GetWindowThreadProcessId(h,out pid)==0||pid!=game.Id||!IsWindowVisible(h)||
                !GetClientRect(h,out size)||size.width<320||size.height<240)return true;
            var c=new StringBuilder(200);
            if(GetClassName(h,c,c.Capacity)>0&&c.ToString()=="UnityWndClass")found=h;
            return found==IntPtr.Zero;
        },IntPtr.Zero);
        return found;
    }
    // The hidden game keeps its own input. Only live Down events from
    // simultaneously connected seats can move the private WPF panels.
    bool checkedLivePanels,passedLivePanels;
    async Task LivePanels178(Process game){
        int seconds;
        Require(LabDesktop()&&test&&pending,"live panels require a private game session");
        if(!Int32.TryParse(Environment.GetEnvironmentVariable("LUMA_LAB_SECONDS"),out seconds)||seconds<1||seconds>100)
            throw new InvalidDataException("Invalid live panel deadline");
        checkedLivePanels=true;
        var clock=Stopwatch.StartNew();
        var bridge=new ClassicController{RepeatUp=true};
        var windows=new ClassicController();
        long first=0,second=0,lastStamp=0;
        int peak=0,channels=0,together=0;
        var selection=grid.Active?grid.Current:chosen;
        Side(false);surface.UpdateLayout();
        while(clock.Elapsed.TotalSeconds<seconds){
            await Task.Delay(20);
            Require(!game.HasExited&&pending&&toolOpen,"session lost during live navigation");
            var frame=PassiveBridge();
            Keys command,ignored;int unused;
            var now=clock.ElapsedMilliseconds;
            bool ok=bridge.ReadBridge(frame,DateTime.UtcNow.Ticks,now,out command);
            int count=windows.PassiveXInput(now,false,out ignored,out unused);
            channels=Math.Max(channels,count);
            if(!ok||frame.sample68==lastStamp)continue;
            lastStamp=frame.sample68;
            var players=new System.Collections.Generic.HashSet<long>();
            var routes=new System.Collections.Generic.HashSet<long>();
            var slots=new System.Collections.Generic.HashSet<int>();
            var moving=new System.Collections.Generic.HashSet<long>();
            foreach(var seat in frame.pads){
                if(seat==null||seat.session81<=0||seat.player132<=0)continue;
                Require(players.Add(seat.session81)&&slots.Add(seat.player132),"separate current players");
                if(seat.virtualOn&&seat.route81>0)Require(routes.Add(seat.route81),"separate virtual routes");
                if(seat.ty>55)moving.Add(seat.session81);
            }
            peak=Math.Max(peak,players.Count);
            if(first!=0&&!players.Contains(first)||second!=0&&!players.Contains(second)){
                Input(Keys.Escape);Side(false);first=second=0;
            }
            if(players.Count<2||count<2||routes.Count<2)continue;
            long source=bridge.LastSeat;
            if(command==Keys.Down&&source!=first&&players.Contains(source)&&second==0){
                int before=focus;
                Require(menu==(first==0?"menu":"quick"),"expected live panel");
                Input(Keys.Down);surface.UpdateLayout();
                Require(focus!=before&&toolOpen,"real input changes WPF focus");
                if(first==0){
                    first=source;
                    Input(Keys.Escape);Side(true);surface.UpdateLayout();
                }else second=source;
            }
            if(second!=0&&moving.Contains(first)&&moving.Contains(second)&&++together>=2){
                passedLivePanels=true;break;
            }
        }
        Input(Keys.Escape);
        Require(!anyPanel&&pending&&(grid.Active?grid.Current:chosen)==selection&&OwnedWindow(game)!=IntPtr.Zero,
            "same local game after navigation");
        Console.WriteLine("{0} live panel test: seats={1}, XInput={2}, distinct seats navigating left/right panels={3}, simultaneous down samples={4}. No injected game input.",
            passedLivePanels?"PASS":"PENDING",peak,channels,second!=0?2:first!=0?1:0,together);
    }
    async Task OwnedSession(PrivateGameBox box,string file){
        var entry=NativeLibrary159.OwnedIndex(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Owned"),file);
        Bind(new[]{entry},"Instalados");
        Require(chosen==entry&&test,"isolated GOG shelf");
        Process p=null;Task launched=null;int started=0,finished=0,returned=0;
        onRunning=(item,pid,birth)=>{if(item==null)finished++;else if(item==entry&&pid==p.Id&&birth==p.StartTime.ToUniversalTime().Ticks)started++;};
        labPlay=game=>launched=RunSession(game,()=>{p=box.Game(file);return "";},()=>OwnedWindow(p),ms=>returned++);
        try{
            if(file=="Overcooked2.exe"){
                Gallery(false);
                Require(grid.Active&&grid.Current==entry,"real installed game in grid");
                Input(Keys.X);
                Require(order.favorites.Contains(entry.id)&&!pending&&launched==null,"grid favorite does not start the game");
                Input(Keys.X);
                Require(!order.favorites.Contains(entry.id)&&grid.Current==entry,"remove favorite without losing selection");
                Input(Keys.Enter);
                Require(details.Active&&target==entry,"details before launch");
                Input(Keys.Enter);
            }else Input(Keys.X);
            Require(launched!=null,"native dispatch");
            for(int i=0;i<140&&started==0&&!launched.IsCompleted;i++){
                await Task.Delay(90);
                if(p!=null&&p.HasExited)throw new Exception("Game exited early 0x"+p.ExitCode.ToString("X8"));
            }
            Require(started==1&&p!=null&&!p.HasExited&&timed==entry.id,"game window and session");
            Console.WriteLine("PASS "+entry.name+" PID, executable, GOG identity, visible Unity window in isolated game container.");
            if(box.interactive)await ObserveCoop(p,box);
            else{
                // Only the invisible, private WPF host sees these commands.
                // No window messages or controller input are sent to Unity.
                for(int side=0;side<2;side++){
                    var selected=grid.Active?grid.Current:chosen;
                    Side(side==1);surface.UpdateLayout();
                    Require(toolOpen&&menu==(side==1?"quick":"menu")&&tools.Count>1,"open side panel during game");
                    int before=focus;Input(Keys.Down);
                    Require(focus!=before&&toolOpen,"navigate side panel during game");
                    Input(Keys.Escape);
                    Require(!anyPanel&&timed==entry.id&&pending&&!p.HasExited&&
                        (grid.Active?grid.Current:chosen)==selected,"same game and selection over both panels");
                }
                Console.WriteLine("PASS private WPF panels during live Unity session, internal Down/Back only. No visible overlay or hardware injection.");
            }
            if(!box.interactive&&Environment.GetEnvironmentVariable("LUMA_LAB_LIVE_PANELS")=="1")await LivePanels178(p);
            var meter=new ClassicController();
            int peak=0,peakX=0,peakRoutes=0;
            var keep=Stopwatch.StartNew();
            while(!box.interactive&&keep.ElapsedMilliseconds<7000){
                await Task.Delay(35);
                Require(!p.HasExited&&OwnedWindow(p)!=IntPtr.Zero,"game remained open");
                Keys ignored;int unused;
                int count=meter.PassiveXInput(keep.ElapsedMilliseconds,false,out ignored,out unused);
                var frame=PassiveBridge();
                if(frame==null||frame.pads==null)continue;
                var players=new System.Collections.Generic.HashSet<long>();
                var routes=new System.Collections.Generic.HashSet<long>();
                foreach(var seat in frame.pads){
                    if(seat.session81>0)Require(players.Add(seat.session81),"duplicate live seat");
                    if(seat.virtualOn&&seat.route81>0)Require(routes.Add(seat.route81),"duplicate live route");
                }
                if(players.Count>peak||players.Count==peak&&count>=peakX){
                    peak=players.Count;peakX=count;peakRoutes=routes.Count;
                }
            }
            if(!box.interactive)Console.WriteLine("During game, simultaneous bridge sessions={0}, virtual routes={1}, XInput channels={2}. In-game player join not tested.",peak,peakRoutes,peakX);
            if(!box.interactive||!p.HasExited){
                int inside=await Task.Run(()=>box.AvailableChannels());
                var h=OwnedWindow(p);int owner;
                IntPtr ignoredReply;
                Require(h!=IntPtr.Zero&&SendMessageTimeout(h,0,IntPtr.Zero,IntPtr.Zero,0x22,3000,out ignoredReply)!=IntPtr.Zero,"responsive Unity window");
                Console.WriteLine("PASS game window responds; XInput channels visible to peer with same AppContainer SID: "+inside);
                Require(h!=IntPtr.Zero&&GetWindowThreadProcessId(h,out owner)>0&&owner==p.Id&&!p.HasExited,"test game still owns the window");
                if(!box.interactive)CheckEnd179(p,entry);
                else Require(PostMessage(h,0x0010,IntPtr.Zero,IntPtr.Zero),"close only test copy");
            }
            Require(await Task.WhenAny(launched,Task.Delay(12000))==launched,"game close");
            await launched;
            long seconds;
            Require(p.HasExited&&p.ExitCode==0&&finished==1&&returned==1&&!pending&&order.played160.TryGetValue(entry.id,out seconds)&&seconds>0,"return and activity");
            if(file=="Overcooked2.exe"){
                Require(grid.Active&&grid.Current==entry&&!details.Active,"back in game grid");
                Input(Keys.Escape);
                Require(!grid.Active&&chosen==entry,"exit grid to matching title");
                Console.WriteLine("PASS grid favorite, remove, details, launch and return to selected game");
            }
            Input(Keys.Enter);Require(details.Active,"details after exit");Input(Keys.Escape);
            Require(!details.Active&&chosen==entry,"restored card");
            Require(!Array.Exists(AppDomain.CurrentDomain.GetAssemblies(),a=>a.GetName().Name.StartsWith("Playnite",StringComparison.OrdinalIgnoreCase)),"independent runtime");
            Console.WriteLine("PASS normal exit, actual time credited in memory, return, details, back. No Playnite assembly.");
        }finally{
            if(p!=null){
                if(!p.HasExited){p.Kill();p.WaitForExit(6000);}
                p.Dispose();
            }
        }
    }
    static int OwnedLab(bool interactive=false,bool verifyOnly=false){
        if(interactive)CheckTrialRoot();
        else Require(LabDesktop(),"private desktop only");
        var folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Owned");
        string file=File.Exists(Path.Combine(folder,"Overcooked.exe"))?"Overcooked.exe":"Overcooked2.exe";
        if(!NativeLibrary159.LocalFile(Path.Combine(folder,file),100L<<20))throw new InvalidDataException("Game copy");
        if(interactive&&file!="Overcooked2.exe")throw new InvalidDataException("Unexpected title");
        using(var box=new PrivateGameBox(interactive)){
            box.Verify();
            if(verifyOnly){box.VerifyTemp();Console.WriteLine("Isolated XInput channel count: "+box.AvailableChannels());return 0;}
            using(var host=new ClassicHost(true)){
                var window=host.MakeWindow();
                window.WindowState=WindowState.Normal;window.Width=1280;window.Height=720;
                window.Opacity=0;window.ShowActivated=false;window.ShowInTaskbar=false;
                var loop=new DispatcherFrame();Exception error=null;
                try{
                    window.Show();
                    window.Dispatcher.BeginInvoke(new Action(async ()=>{
                        try{await host.OwnedSession(box,file);}catch(Exception ex){error=ex;}finally{loop.Continue=false;}
                    }));
                    Dispatcher.PushFrame(loop);
                    if(error!=null)throw new InvalidOperationException("Owned game",error);
                    if(interactive&&!host.coopEvidence||host.checkedLivePanels&&!host.passedLivePanels)return 4;
                }finally{host.shuttingDown=true;window.Close();}
            }
        }
        return 0;
    }
}
