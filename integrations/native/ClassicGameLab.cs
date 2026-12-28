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

    // A top-level GUI fixture has a real process owner on a disconnected
    // desktop. The child is self-limiting even if the parent exits unexpectedly.
    static int GameLabChild(){
        var name=Path.GetFileNameWithoutExtension(typeof(ClassicHost).Assembly.Location);
        Guid id;
        if(!LabDesktop()||!name.StartsWith("Session",StringComparison.Ordinal)||
            !Guid.TryParseExact(name.Substring(7),"N",out id))return 2;
        using(var done=EventWaitHandle.OpenExisting(@"Local\Luma."+name)){
            bool minimized=Environment.GetEnvironmentVariable("LUMA_LAB_BACKGROUND")==name;
            using(var window=new Forms.Form{Text=name,Width=360,Height=240,ShowInTaskbar=minimized,
                WindowState=minimized?Forms.FormWindowState.Minimized:Forms.FormWindowState.Normal})
            using(var timeout=new Forms.Timer{Interval=100}){
                var clock=Stopwatch.StartNew();int result=0;
                timeout.Tick+=delegate{
                    if(done.WaitOne(0))window.Close();
                    else if(clock.Elapsed.TotalSeconds>=20){result=3;window.Close();}
                };
                timeout.Start();Forms.Application.Run(window);return result;
            }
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
            var active=Running179;
            Require(active!=null&&active.pid==pid&&active.born==born&&active.window==hwnd,"session pinned to the original window");
            Require(!new Playing179(game,library,pid,born).Matches()&&!new Playing179(game,hwnd,pid,born+1).Matches(),
                "reject unrelated window and wrong creation time");
            var play=Part<System.Windows.Controls.Button>("PART_ButtonPlay");
            Require(play.Content as string=="Reanudar"&&ResumeSession179(game),"X resumes the active match");
            CheckEnd179(child,game);
            await run;
            Require(!active.Matches()&&Running179==null&&!anyPanel,"no stale command after exit");
            Require(play.Content as string=="Jugar"&&!ResumeSession179(game),"launch action restored on exit");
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

    void CheckEnd179(Process child,Game game){
        Require(test&&LabDesktop()&&Running179!=null&&Running179.game==game&&Running179.pid==child.Id,"explicit test session");
        foreach(string side in new[]{"menu","quick","game"}){
            Tools(side);surface.UpdateLayout();
            Require(commands.Count>=2&&System.Windows.Automation.AutomationProperties.GetName(tools[1])=="Cerrar juego","exit offered in "+side);
            Input(Forms.Keys.Down);Input(Forms.Keys.Enter);
            Require(menu=="finish"&&focus==0&&commands.Count==2,"cancel selected by default");
            Input(Forms.Keys.Enter);
            Require(menu==side&&focus==1&&!child.HasExited,"cancel returns to the same entry");
            Input(Forms.Keys.Escape);
        }
        Side(false);Input(Forms.Keys.X);Input(Forms.Keys.Escape);
        Require(menu=="menu"&&focus==0&&!child.HasExited,"X and B cancel");
        Input(Forms.Keys.X);Input(Forms.Keys.Down);Input(Forms.Keys.Enter);
        Require(!anyPanel,"accepted close returns control");
        Console.WriteLine("PASS game attached, three exit entries, neutral default, back and explicit close with the original HWND");
    }

    [DllImport("user32.dll",EntryPoint="IsIconic")] static extern bool Minimized181(IntPtr h);
    static async Task WaitChild181(Process child){
        for(int n=0;n<80;n++){
            child.Refresh();
            if(!child.HasExited&&child.MainWindowHandle!=IntPtr.Zero&&Minimized181(child.MainWindowHandle))return;
            await Task.Delay(75);
        }
        throw new InvalidOperationException("Minimized child missing");
    }
    static async Task BackgroundLab181(Game game,IntPtr library){
        Require(LabDesktop()&&library!=IntPtr.Zero,"private desktop only");
        var info=new ProcessStartInfo(game.file,"--lab-game"){UseShellExecute=false,CreateNoWindow=true};
        info.EnvironmentVariables["LUMA_LAB_BACKGROUND"]=Path.GetFileNameWithoutExtension(game.file);
        using(var child=Process.Start(info)){
            Require(child.Handle!=IntPtr.Zero,"pinned background game");
            await WaitChild181(child);
            using(var other=Process.Start(info)){
                await WaitChild181(other);
                Require(FindSession181(new[]{game})==null,"two instances must not auto-attach");
                Require(other.CloseMainWindow()&&other.WaitForExit(3000)&&other.ExitCode==0,"other fixture stopped");
            }
            using(var reopened=new ClassicHost(true)){
                var found=await Task.Run(()=>FindSession181(new[]{game}));
                Require(found!=null&&found.pid==child.Id&&found.window==child.MainWindowHandle&&found.Matches(),"reopen with game minimized");
                reopened.Bind(new[]{game},"Instalados");
                int started=0,stopped=0,launches=0,returns=0;
                long since=-1;
                reopened.onRunning=(item,pid,born)=>{if(item==null)stopped++;else started++;};
                reopened.labPlay=entry=>launches++;
                var recovery=reopened.Recover181(found,()=>library,ms=>{returns++;since=ms;});
                Require(reopened.Running179==found&&started==1&&reopened.pending,"background match owned once");
                reopened.Input(Forms.Keys.X);
                Require(launches==0&&reopened.Part<System.Windows.Controls.Button>("PART_ButtonPlay").Content as string=="Reanudar","X does not relaunch");
                var j1=new Luz.LivePad62{session81=101,player132=1,mask161=0};
                var j2=new Luz.LivePad62{session81=202,player132=2,mask161=0};
                var frame=new Luz.Pads62{pads=new[]{j1,j2}};
                var controller=new ClassicController();long now=0;
                Action<int,int> send=(a,b)=>{
                    j1.mask161=a;j2.mask161=b;frame.sample68=DateTime.UtcNow.Ticks;
                    Forms.Keys key;
                    Require(controller.ReadBridge(frame,frame.sample68,now+=50,out key),"two isolated bridge inputs");
                    reopened.InputPad185(controller,key);
                };
                send(0,0);send(32,0);send(0,0);
                Require(reopened.menu=="menu"&&reopened.toolOpen,"J1 game menu");
                send(0,16384);send(0,0);
                Require(reopened.menu=="finish"&&reopened.focus==0,"J2 shortcut starts at Cancel");
                send(2,0);send(4098,0);send(0,0);
                Require(reopened.menu=="finish"&&reopened.focus==1&&reopened.toolOpen,"held direction plus A rejected");
                Array.Reverse(frame.pads);send(0,4096);send(0,0);
                Require(!child.HasExited&&reopened.toolOpen&&reopened.menu=="finish"&&reopened.focus==1,"J2 cannot confirm J1 choice after reorder");
                j1.session81=303;
                send(4096,0);send(0,0);
                Require(!child.HasExited&&reopened.menu=="finish"&&reopened.focus==0&&reopened.confirmSeat181==0,
                    "replacement in J1 restores Cancel and ignores held A");
                send(2,0);send(0,0);
                frame.pads=new[]{j2};send(0,4096);
                Require(!child.HasExited&&reopened.menu=="finish"&&reopened.focus==0,
                    "owner unplugged during guest A, only the choice is revoked");
                frame.pads=new[]{j2,j1};send(4096,0);send(0,0);
                Require(reopened.focus==0&&reopened.menu=="finish"&&!child.HasExited,"same identifier reconnect needs neutral");
                send(2,0);send(0,0);now+=600;send(0,0);
                Require(reopened.confirmSeat181==303&&reopened.focus==1,"reconnected owner can choose again");
                Array.Reverse(frame.pads);send(4096,8192);send(0,0);
                Require(!child.HasExited&&reopened.menu=="menu"&&reopened.toolOpen,"J2 cancel wins even when J1 is enumerated first");
                reopened.SharedExit185(child);
                controller.Reset();send(0,0);send(16384,0);send(0,0);send(2,0);send(0,0);send(4096,0);
                Require(!reopened.anyPanel,"J1 clean confirmation accepted");
                await recovery;
                Require(child.HasExited&&child.ExitCode==0&&stopped==1&&returns==1&&since>=0&&since<=3900,"one real window close and recent return");
                Require(!reopened.pending&&reopened.Running179==null&&!found.Matches()&&FindSession181(new[]{game})==null,"no stale match");
                send(0,0);send(0,4096);
                Require(reopened.details.Active&&reopened.target==game,"second pad navigation after return");
                Console.WriteLine("PASS minimized window on reopen, ambiguous processes rejected, J1/J2 independent, fresh same-player close and return");
                Console.WriteLine("PASS reassigned J1 cannot confirm prior choice and simultaneous J2 cancel takes precedence");
            }
        }
        using(var host=new ClassicHost(true)){
            host.Bind(new[]{game},"Instalados");
            Process hidden=null;
            int attached=0,returns=0;
            long absent=0;
            host.onRunning=(entry,pid,birth)=>{if(entry==game)attached++;};
            try{
                var run=host.RunSession(game,()=>{hidden=Process.Start(info);return "";},()=>library,ms=>{returns++;absent=ms;});
                while(!run.IsCompleted&&attached==0)await Task.Delay(90);
                Require(attached==1&&host.Running179!=null&&host.Running179.pid==hidden.Id&&
                    Minimized181(host.Running179.window)&&!host.launch.Active,"launch observed without foreground");
                var session=host.Running179;
                var reader=new ClassicController();
                var one=new Luz.LivePad62{player132=1,session81=1501,mask161=0};
                var two=new Luz.LivePad62{player132=2,session81=1502,mask161=0};
                var frame=new Luz.Pads62{pads=new[]{one,two}};
                long now=0;
                Action<int,int> send=(first,second)=>{
                    one.mask161=first;two.mask161=second;frame.sample68=DateTime.UtcNow.Ticks;
                    Forms.Keys key;
                    Require(reader.ReadBridge(frame,frame.sample68,now+=25,out key),"passive session input");
                    host.InputPad185(reader,key);
                };
                send(0,0);send(32,0);send(0,0);send(0,16384);send(0,0);send(0,2);send(0,0);
                Require(host.toolOpen&&host.menu=="finish"&&host.confirmSeat181==1502&&host.asking179==session,
                    "J2 owns pending close before independent exit");
                Require(hidden.CloseMainWindow(),"private child exit");
                await run;
                Require(returns==1&&absent<0&&!ShouldRestore(absent,IntPtr.Zero)&&!host.pending,"unused background game cannot steal focus");
                Require(!host.anyPanel&&host.asking179==null&&host.confirmSeat181==0&&session.finished&&session.SinceClose181<0,
                    "natural exit invalidates the entire confirmation without requesting a second close");
                send(4096,0);
                Require(host.details.Active&&host.target==game&&returns==1,"J1 can navigate immediately after a J2 cancellation by game exit");
                Console.WriteLine("PASS launch behind library, no focus takeover on spontaneous background exit");
                Console.WriteLine("PASS spontaneous exit during J2 confirmation, no stale authority, J1 input restored");
            }finally{if(hidden!=null)hidden.Dispose();}
        }
    }

    // All input is synthetic. Use the actual WPF library, menu and process
    // tracker with the same disposable, minimized child recovered above.
    void SharedExit185(Process child){
        Require(LabDesktop()&&test&&menu=="menu"&&toolOpen&&Running179.pid==child.Id,"private shared exit");
        var reader=new ClassicController{RepeatUp=true};
        var pads=Enumerable.Range(1,8).Select(i=>new Luz.LivePad62{
            player132=i,session81=1000+i,mask161=0,virtualOn=true,route81=30+i}).ToArray();
        var frame=new Luz.Pads62{pads=pads};
        long tick=DateTime.UtcNow.Ticks,ms=0;
        Action<int,int> sample=(first,last)=>{
            pads[0].mask161=first;pads[7].mask161=last;
            frame.sample68=tick+=TimeSpan.TicksPerMillisecond*25;
            Forms.Keys key;
            Require(reader.ReadBridge(frame,tick,ms+=25,out key),"shared controller ownership");
            InputPad185(reader,key);
        };
        Action armed=()=>{
            Require(!child.HasExited&&toolOpen&&menu=="finish"&&focus==1&&confirmSeat181==1008,
                "only the last player selected close");
        };
        Action cancelled=()=>{
            Require(!child.HasExited&&toolOpen&&menu=="finish"&&focus==0&&confirmSeat181==0,
                "interruption must restore Cancel");
        };
        sample(0,0);sample(16384,0);sample(0,0);cancelled();
        sample(0,2);ms+=900;sample(0,2);sample(0,0);armed();
        // An unrelated disconnect is not evidence that J8 disappeared.
        frame.pads=pads.Skip(1).Reverse().ToArray();sample(0,0);armed();
        frame.pads=pads;sample(0,0);armed();
        pads[6].route81=pads[7].route81;sample(0,4096);cancelled();
        pads[6].route81=37;sample(0,4096);sample(0,0);cancelled();
        sample(0,2);sample(0,0);armed();
        tick-=TimeSpan.TicksPerMillisecond*50;sample(0,4096);cancelled();
        tick+=TimeSpan.TicksPerMillisecond*50;sample(0,4096);sample(0,0);cancelled();
        sample(0,2);sample(0,0);armed();
        reader.Reset();DropPadChoice185();sample(0,0);cancelled();
        sample(0,2);sample(0,0);armed();
        var neutral=new Luz.Pads62{pads=new Luz.LivePad62[0]};
        Forms.Keys none;
        Require(!reader.ReadBridge(neutral,tick,ms,out none),"all players disconnected");
        InputPad185(reader,none);cancelled();
        sample(0,4096);sample(0,0);cancelled();
        sample(0,2);sample(0,0);armed();
        // Exercise the same reader's transition from physical sessions to
        // XInput, then WinMM, and back while the close dialog stays visible.
        // The Windows slots are deliberately sparse and shared by both APIs.
        int xi=9;int[] buttons=new int[8];
        Func<uint,byte[],int> xbox=(id,data)=>{
            if((xi&(1<<(int)id))==0)return 1167;
            Array.Clear(data,0,data.Length);data[4]=(byte)buttons[id];data[5]=(byte)(buttons[id]>>8);
            return 0;
        };
        Func<uint,uint[],int> generic=(id,data)=>{
            if(id!=0&&id!=3&&id!=7)return 1;
            data[2]=data[3]=32768;data[8]=(uint)buttons[id]>>12;
            if(buttons[id]==2)data[10]=18000;
            return 0;
        };
        Action<int,int> windows=(one,four)=>{
            Forms.Keys key;
            buttons[0]=one;buttons[3]=four;
            Require(!reader.ReadBridge(neutral,tick,ms,out key),"Windows fallback only when bridge is empty");
            if(!reader.ReadX183(xbox,ms+=25,out key))key=reader.ReadGeneric175(generic,ms);
            InputPad185(reader,key);
        };
        windows(0,4096);windows(0,0);cancelled();
        windows(0,2);windows(0,0);
        long slot=confirmSeat181;
        Require(focus==1&&slot<0,"Windows slot 4 owns the selection");
        windows(4096,0);windows(0,0);
        Require(focus==1&&confirmSeat181==slot,"slot 1 cannot confirm for slot 4");
        xi=1;windows(0,0);cancelled();
        xi=9;windows(0,4096);windows(0,0);cancelled();
        windows(0,2);windows(0,0);
        Require(focus==1&&confirmSeat181<0&&confirmSeat181!=slot,"new slot 4 identity after reconnect");
        slot=confirmSeat181;
        xi=0;windows(0,4096);windows(0,0);cancelled();
        windows(0,2);windows(0,0);
        Require(focus==1&&confirmSeat181<0&&confirmSeat181!=slot,"WinMM cannot inherit XInput slot authority");
        sample(0,4096);sample(0,0);cancelled();
        sample(0,2);sample(0,0);armed();
        Console.WriteLine("PASS simulated bridge to XInput to WinMM to bridge, sparse seats, same-slot reconnect and neutral resets");
        sample(8192,4096);sample(0,0);
        Require(menu=="menu"&&toolOpen&&Running179.pid==child.Id,"J1 cancel beats J8 confirm");
        Console.WriteLine("PASS 8 simulated players: held direction, unrelated dropout, duplicate route, reordered frame, focus transfer, total unplug and simultaneous cancel");
    }

    void HeadingLab185(){
        // Count the actual binding events used to trigger the storyboard.
        // Unlike frame timing these invariants also hold on a busy CI runner.
        var games=new[]{new Game("steam_17","Faro","Steam","","",null){token="17"},
            new Game("steam_18","Faro","Steam","","",null){token="18"}};
        Bind(games,"Steam");
        var cue=Part<W.Controls.TextBlock>("HeadlineCue");
        Action settle=()=>cue.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(()=>{}));
        settle();
        int events=0;
        W.Data.Binding.AddTargetUpdatedHandler(cue,(s,e)=>{if(e.Property==W.Controls.TextBlock.TextProperty)events++;});
        for(int i=0;i<2;i++){
            if(i>0){Input(Forms.Keys.Right);settle();}
            Require(cue.Text==chosen.id&&events==i,"title transition tracks distinct IDs, including equal names");
            int original=revision;
            ShowIdentity(chosen,sky.Cosmos,null,new[]{"Demo","2026"});
            for(int j=0;j<5;j++){
                Input(i==0?Forms.Keys.Left:Forms.Keys.Right);
                Input(i==0?Forms.Keys.BrowserBack:Forms.Keys.BrowserForward);
            }
            settle();
            Require(revision==original&&events==i&&surface.Resources.Contains("LumaLogo"),
                "late identity or repeated edge restarted the title");
        }
        Console.WriteLine("PASS real title binding, equal display names, asynchronous identity and both navigation edges");
    }

    static int GameLab(){
        Require(LabDesktop(),"isolated desktop required");
        using(var preview=new ClassicHost(true))preview.HeadingLab185();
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
                            try{
                                var handle=new WindowInteropHelper(window).Handle;
                                await host.ExerciseSession(game,done,handle);
                                await BackgroundLab181(game,handle);
                            }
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
