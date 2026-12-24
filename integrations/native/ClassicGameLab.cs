using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Interop;
using System.Windows.Threading;
using Game=NativeLibrary159.Entry;
using W=System.Windows;
using Forms=System.Windows.Forms;

// Only a private desktop and an ephemeral copy of this assembly may participate.
// No store enumeration, player files, presence, saves, power profiles or global input.
internal static partial class NativeLibrary159 {
    internal static Entry LabIndex(string file){
        if(catalog.Length!=0||!LocalAllowed(file))throw new InvalidDataException("Session fixture");
        var item=new Entry(LocalId(file),"Sesión local","Local","","",()=>Start(file,"--lab-game")){file=file};
        catalog=new[]{item};
        return item;
    }
    internal static string LabLaunch(Entry item){
        var indexed=Resolve(catalog,item);
        if(indexed==null||!LocalAllowed(indexed.file))return "Session index mismatch";
        return indexed.start();
    }
}

internal sealed partial class ClassicHost {
    Action<Game> labPlay;
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] static extern IntPtr GetThreadDesktop(uint id);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool GetUserObjectInformation(IntPtr obj,int index,StringBuilder text,int bytes,out int length);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindow(string type,string title);
    static bool LabDesktop(){
        var name=Environment.GetEnvironmentVariable("LUMA_LAB_DESKTOP")??"";
        var desk=new StringBuilder(128);int needed;Guid id;
        return name.StartsWith("LumaLab",StringComparison.Ordinal)&&Guid.TryParseExact(name.Substring(7),"N",out id)&&
            GetUserObjectInformation(GetThreadDesktop(GetCurrentThreadId()),2,desk,2*desk.Capacity,out needed)&&desk.ToString()==name;
    }

    // A top-level but never visible HWND has a real process owner on a disconnected
    // desktop. The child is self-limiting even if the parent exits unexpectedly.
    static int GameLabChild(){
        var name=Path.GetFileNameWithoutExtension(typeof(ClassicHost).Assembly.Location);
        Guid id;
        if(!LabDesktop()||!name.StartsWith("Session",StringComparison.Ordinal)||
            !Guid.TryParseExact(name.Substring(7),"N",out id))return 2;
        using(var done=EventWaitHandle.OpenExisting(@"Local\Luma."+name)){
            var window=new Forms.NativeWindow();
            window.CreateHandle(new Forms.CreateParams{Caption=name,Width=64,Height=64});
            try{return done.WaitOne(TimeSpan.FromSeconds(20))?0:3;}
            finally{window.DestroyHandle();}
        }
    }

    async Task ExerciseSession(Game game,EventWaitHandle done,IntPtr library){
        Require(test&&library!=IntPtr.Zero,"lab host");
        Bind(new[]{game},"Instalados");
        Require(chosen==game&&order.recent.Count==0,"fresh local shelf");
        string name=Path.GetFileNameWithoutExtension(game.file);
        Func<IntPtr> owner=()=>FindWindow(null,name);
        int pid=0,started=0,ended=0,returned=0;
        long born=0,absence=-1;
        bool detached=false;
        onRunning=(item,id,birth)=>{
            if(item==null){ended++;detached=timed==""&&elapsed==null;return;}
            if(item==game){started++;pid=id;born=birth;}
        };
        Task run=null;
        labPlay=selected=>run=RunSession(selected,()=>NativeLibrary159.LabLaunch(selected),owner,
            ms=>{returned++;absence=ms;});
        Input(Forms.Keys.X);
        Require(run!=null&&launch.Active&&pending,"X opens launch screen");
        var watch=Stopwatch.StartNew();
        while(started==0&&!run.IsCompleted&&watch.Elapsed.TotalSeconds<14)await Task.Delay(80);
        Require(started==1&&pid>4&&born>0&&timed==game.id&&pending&&!launch.Active,"live game published");
        long seconds;
        using(var child=Process.GetProcessById(pid)){
            // Pin the original kernel object while alive. A lookup by PID alone
            // cannot retrieve ExitCode once all handles to a process are gone.
            Require(child.Handle!=IntPtr.Zero,"hold fixture handle");
            int actual;
            var hwnd=owner();
            Require(hwnd!=IntPtr.Zero&&GetWindowThreadProcessId(hwnd,out actual)!=0&&actual==pid,"window belongs to child");
            Require(child.StartTime.ToUniversalTime().Ticks==born&&
                String.Equals(child.MainModule.FileName,game.file,StringComparison.OrdinalIgnoreCase),"child birth + path");
            Require(ClassicRemote.Active(game.file,pid,born)==game&&ClassicRemote.Active(game.file,pid,born+1)==null&&
                ClassicRemote.Active(game.file+".exe",pid,born)==null,"reject stale or wrong image");
            Require(Match(game,library)==null&&!ShouldRestore(30,hwnd),"respect unrelated window");
            await Task.Delay(1500);
            Require(!child.HasExited&&ended==0&&!run.IsCompleted&&order.recent.SequenceEqual(new[]{game.id}),"one live session");
            done.Set();
            await run;
            Require(child.HasExited&&child.ExitCode==0&&owner()==IntPtr.Zero,"child finished");
        }
        Require(ClassicRemote.Active(game.file,pid,born)==null&&started==1&&ended==1&&detached,"detach expired identity");
        Require(order.played160.TryGetValue(game.id,out seconds)&&seconds>=1&&order.last160.ContainsKey(game.id)&&
            Collection("Recientes").SequenceEqual(new[]{game}),"credited time and activity");
        Require(returned==1&&ShouldRestore(absence,IntPtr.Zero)&&!ShouldRestore(absence,library)&&
            !ShouldRestore(3901,IntPtr.Zero),"recent exit only, never steal another app");
        Require(chosen==game&&!pending&&!launch.Active&&!details.Active,"back on shelf");
        Input(Forms.Keys.Enter);Require(details.Active&&target==game,"input works after exit");
        Input(Forms.Keys.Escape);Require(!details.Active&&chosen==game,"return to game card");
        Console.WriteLine("Session: PID "+pid+", HWND/path/birth verified, "+seconds+
            " s, recent + player time, return + input. Focus policy verified. Interactive foreground unverified on private desktop.");
    }

    static int GameLab(){
        Require(LabDesktop(),"isolated desktop required");
        string name="Session"+Guid.NewGuid().ToString("N");
        string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,name+".exe");
        bool created;
        using(var done=new EventWaitHandle(false,EventResetMode.ManualReset,@"Local\Luma."+name,out created)){
            Require(created,"unique fixture");
            File.Copy(typeof(ClassicHost).Assembly.Location,file,false);
            try{
                using(var pin=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.Read))
                using(var host=new ClassicHost(true)){
                    var game=NativeLibrary159.LabIndex(file);
                    var window=host.MakeWindow();
                    window.WindowState=W.WindowState.Normal;window.WindowStartupLocation=W.WindowStartupLocation.Manual;
                    window.Top=window.Left=-24000;window.Width=1280;window.Height=720;
                    window.Opacity=0;window.ShowActivated=false;window.ShowInTaskbar=false;
                    var loop=new DispatcherFrame();
                    Exception error=null;
                    try{
                        window.Show();
                        window.Dispatcher.BeginInvoke(new Action(async ()=>{
                            try{await host.ExerciseSession(game,done,new WindowInteropHelper(window).Handle);}
                            catch(Exception ex){error=ex;}
                            finally{loop.Continue=false;}
                        }));
                        Dispatcher.PushFrame(loop);
                        if(error!=null)throw new InvalidOperationException("Session lab",error);
                        Require(!window.IsActive,"no foreground requested");
                    }finally{done.Set();host.shuttingDown=true;window.Close();}
                }
            }finally{
                done.Set();
                for(int n=0;;n++){
                    try{File.Delete(file);break;}
                    catch(IOException){if(n>=40)throw;}
                    catch(UnauthorizedAccessException){if(n>=40)throw;}
                    Thread.Sleep(100);
                }
            }
        }
        Console.WriteLine("Native session passed: "+checkedCases);
        return 0;
    }
}
