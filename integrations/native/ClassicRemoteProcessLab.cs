using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using Game=NativeLibrary159.Entry;
using Keys=System.Windows.Forms.Keys;
using W=System.Windows;

// A self-closing child substitutes for the external renderer. No SDK, private
// catalog, network, game image, emulator program or external account is used.
internal static partial class NativeLibrary159 {
    internal static partial class Emu {
        internal static Action ProbeOwner(Game game,string image){
            ClassicHost.CheckRemoteProbe(image);
            var item=new Session{parent=Process.GetCurrentProcess(),image=image,entry=game};
            lock(Gate){
                if(running!=null)throw new InvalidOperationException();
                running=item;earlyExit="";
            }
            return delegate{Closed(item);item.parent.Dispose();};
        }
    }
}

internal static partial class ClassicRemote {
    internal static void ProbeSession(Game game,string image){
        ClassicHost.CheckRemoteProbe(image);
        lock(Gate){
            if(current!=null)throw new InvalidOperationException();
            var early=new Session{game=game,process=new Process(),image=image};
            current=early;
            End(early);
            if(Failure(game)==""||current!=null)throw new InvalidOperationException("Missing early Moonlight exit");
            failed=reason="";
            StartSession(game,Start(new Client{path=image},"--lab-game"));
            End(early);
            if(Failure(game)!=""||current==null)throw new InvalidOperationException("Late exit invalidated new Moonlight session");
        }
    }
    internal static bool ProbePending(){lock(Gate)return current!=null;}
    internal static bool ProbeControllers(Game game){
        // This fixture runs only in a newly staged lab folder. Never write
        // controller choices to a real preview, global profile or client.
        var root=new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
        Guid key;
        if(!root.Name.StartsWith("luma-test-",StringComparison.Ordinal)||!Guid.TryParseExact(root.Name.Substring(10),"N",out key)||
            !String.Equals(Environment.GetEnvironmentVariable("LOCALAPPDATA"),Path.Combine(root.FullName,"scratch","LOCALAPPDATA"),StringComparison.OrdinalIgnoreCase)||
            File.Exists(PadFile(game)))return false;
        foreach(bool? value in new bool?[]{true,false,null}){
            SetControllers(game,value);
            if(IndependentControllers(game)!=value)return false;
        }
        return true;
    }
}

internal sealed partial class ClassicHost {
    internal static void CheckRemoteProbe(string image){
        string name=Path.GetFileNameWithoutExtension(image);Guid id;
        if(!LabDesktop()||!name.StartsWith("Session",StringComparison.Ordinal)||
           !Guid.TryParseExact(name.Substring(7),"N",out id)||
           image!=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,name+".exe"))
            throw new InvalidOperationException("Private process fixture required");
    }
    async Task RemoteRound(bool stream){
        string tag="Session"+Guid.NewGuid().ToString("N");
        string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,tag+".exe");
        string id="emu_switch_"+new string('a',24);
        var game=stream?ClassicRemote.ProbeStream():new Game(id,"Luna","Nintendo Switch","","",
            ()=>{throw new InvalidOperationException();}){guid=NativeLibrary159.EmulatorGuid159(id).ToString("D")};
        string scope=stream?ClassicRemote.Platform:game.source;
        Bind(new[]{game},scope);
        Require(test&&MemoryProfiles&&chosen==game&&LabDesktop(),"private remote shell");
        if(stream)Require(ClassicRemote.ProbeControllers(game),"remember distinct players, single controller and default");
        if(!stream){
            NativeLibrary159.Emu.ProbeOwner(game,path)();
            Require(ClassicRemote.Failure(game)!=""&&ClassicRemote.Failure(ClassicRemote.ProbeStream())=="",
                "early emulator exit attributed to the correct title");
        }
        bool fresh;
        using(var stop=new EventWaitHandle(false,EventResetMode.ManualReset,@"Local\Luma."+tag,out fresh)){
            Require(fresh,"new remote event");
            File.Copy(typeof(ClassicHost).Assembly.Location,path,false);
            Action detach=null;
            Process fixture=null;
            try{
                using(var pin=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
                    int started=0,returned=0,ended=0,pid=0;
                    long birth=0,duration=0;
                    Task launched=null;
                    Func<IntPtr> guest=()=>FindWindow(null,tag);
                    Func<string> start=()=>{
                        if(stream)ClassicRemote.ProbeSession(game,path);
                        else{
                            detach=NativeLibrary159.Emu.ProbeOwner(game,path);
                            fixture=Process.Start(new ProcessStartInfo(path,"--lab-game"){
                                UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Path.GetDirectoryName(path)
                            });
                        }
                        return "";
                    };
                    onRunning=(item,process,time)=>{
                        if(item==null)ended++;
                        else if(item==game){started++;pid=process;birth=time;}
                    };
                    labPlay=g=>launched=RunSession(g,start,guest,ms=>returned++);
                    Input(Keys.X);
                    Require(launched!=null&&pending,"remote launch");
                    while(started==0&&!launched.IsCompleted)await Task.Delay(110);
                    Require(started==1&&pid>4&&timed==game.id&&ClassicRemote.Failure(game)=="","remote identity");
                    using(var child=Process.GetProcessById(pid)){
                        Require(!child.HasExited&&child.Handle!=IntPtr.Zero&&child.StartTime.ToUniversalTime().Ticks==birth&&
                            ClassicRemote.Active(path,pid,birth)==game&&ClassicRemote.Active(path,pid,birth+1)==null&&
                            ClassicRemote.Active(path+".other",pid,birth)==null,"remote process not interchangeable");
                        await Task.Delay(1400);
                        CheckEnd179(child,game);
                        await launched;
                        Require(child.HasExited&&child.ExitCode==0&&ended==1&&returned==1&&!pending&&timed=="",
                            "remote return and normal exit");
                    }
                    Require(ClassicRemote.Active(path,pid,birth)==null&&
                        order.played160.TryGetValue(game.id,out duration)&&duration>0&&chosen==game,
                        "remote session expired and activity retained");
                    if(stream){
                        // Wait for the asynchronous Exited callback before
                        // reading the reason preserved for this title.
                        for(int n=0;n<60&&ClassicRemote.ProbePending();n++)await Task.Delay(50);
                        Require(!ClassicRemote.ProbePending()&&ClassicRemote.Failure(game)=="","no false error after Moonlight returns");
                    }
                    Input(Keys.Enter);Require(details.Active&&target==game,"remote details after exit");
                    Input(Keys.Escape);Require(!details.Active&&chosen==game,"remote selection retained");
                }
            }finally{
                stop.Set();
                if(fixture!=null)fixture.Dispose();
                if(detach!=null)detach();
                for(int i=0;;i++){
                    try{File.Delete(path);break;}
                    catch(IOException){if(i>=40)throw;}
                    catch(UnauthorizedAccessException){if(i>=40)throw;}
                    Thread.Sleep(100);
                }
            }
        }
        Console.WriteLine("PASS "+scope+" process fixture: window, launch, PID, birth, return, activity and controls");
    }
    static int RemoteProcessLab(){
        Require(LabDesktop(),"private desktop required");
#if LUMA_OWNED_LAB
        string probe=Environment.GetEnvironmentVariable("LUMA_REMOTE_LAB");
        if(!String.IsNullOrEmpty(probe))return ClassicRemote.RuntimeLab(probe);
#endif
        using(var host=new ClassicHost(true)){
            var window=host.MakeWindow();
            window.WindowState=W.WindowState.Normal;window.WindowStartupLocation=W.WindowStartupLocation.Manual;
            window.Top=window.Left=-24000;window.Width=1280;window.Height=720;
            window.Opacity=0;window.ShowActivated=false;window.ShowInTaskbar=false;
            var loop=new DispatcherFrame();
            Exception error=null;
            try{
                window.Show();
                window.Dispatcher.BeginInvoke(new Action(async ()=>{
                    try{await host.RemoteRound(false);await host.RemoteRound(true);}
                    catch(Exception ex){error=ex;}
                    finally{loop.Continue=false;}
                }));
                Dispatcher.PushFrame(loop);
                if(error!=null)throw new InvalidOperationException("Remote fixture",error);
                Require(!window.IsActive,"no focus requested");
            }finally{host.shuttingDown=true;window.Close();}
        }
        Console.WriteLine("Native renderer probes: "+checkedCases+". No real emulator or stream was started.");
        return 0;
    }
}
