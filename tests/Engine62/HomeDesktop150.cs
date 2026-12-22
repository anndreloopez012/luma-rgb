// Launch via HomeDesktop150.ps1. Both UI threads are attached to a new,
// non-input desktop before they create windows. The test has no arbitrary PID
// parameter. Only the live child process it launches can pass the extra guard.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

internal static class OrbitFixture {
    [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern IntPtr CreateDesktop(string name,IntPtr device,IntPtr mode,uint flags,uint access,IntPtr security);
    [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern IntPtr OpenDesktop(string name,uint flags,bool inherit,uint access);
    [DllImport("user32.dll",SetLastError=true)] static extern bool SetThreadDesktop(IntPtr desktop);
    [DllImport("user32.dll")] static extern IntPtr SetActiveWindow(IntPtr window);
    [DllImport("user32.dll")] static extern bool CloseDesktop(IntPtr desktop);
    internal static string Signal(string name,string key){return @"Local\"+name+"."+key;}

    static void Child(string name){
        using(var change=EventWaitHandle.OpenExisting(Signal(name,"change")))
        using(var finish=EventWaitHandle.OpenExisting(Signal(name,"finish")))
        using(var primary=new Form{Text="Órbita · Prueba de Home"})
        using(var other=new Form{Text="Segunda ventana"})
        using(var timer=new System.Windows.Forms.Timer{Interval=20}){
            var age=Stopwatch.StartNew();
            primary.Shown+=delegate{SetActiveWindow(primary.Handle);};
            timer.Tick+=delegate{
                if(age.Elapsed.TotalSeconds>25||finish.WaitOne(0)){primary.Close();return;}
                if(!change.WaitOne(0))return;
                if(other.Visible){other.Hide();SetActiveWindow(primary.Handle);}
                else{other.Show();SetActiveWindow(other.Handle);}
            };
            timer.Start();
            Application.Run(primary);
        }
    }

    public static int Main(string[] args){
        bool child=args.Length==1;
        Guid token=Guid.NewGuid();
        if(args.Length>1||(child&&!Guid.TryParseExact(args[0],"N",out token)))return 3;
        string name="HomeTest"+token.ToString("N");
        // Read/create/write objects, menus, enumerate and set a local event hook.
        // No DESKTOP_SWITCHDESKTOP right is requested.
        const uint access=0x0001|0x0002|0x0004|0x0008|0x0040|0x0080;
        var desktop=child?OpenDesktop(name,0,false,access):
            CreateDesktop(name,IntPtr.Zero,IntPtr.Zero,0,access,IntPtr.Zero);
        if(desktop==IntPtr.Zero){Console.Error.WriteLine("Desktop access "+Marshal.GetLastWin32Error());return 4;}
        Exception error=null;
        var worker=new Thread(new ThreadStart(delegate{
            try{
                if(!SetThreadDesktop(desktop))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                if(child)Child(name);
                else Pad.CheckHome150(name,token);
            }catch(Exception e){error=e;}
        }));
        // STA initializes a hidden COM window on the launch desktop, which
        // prevents SetThreadDesktop. Neither window uses an OLE operation.
        worker.SetApartmentState(ApartmentState.MTA);
        worker.Start();worker.Join();
        CloseDesktop(desktop);
        if(error!=null){Console.Error.WriteLine(error);return 2;}
        return 0;
    }
}

public partial class Pad {
    [StructLayout(LayoutKind.Sequential)]
    struct ThreadFocus150 {
        public int size,flags;
        public IntPtr active,focus,capture,menu,move,caret;
        public int left,top,right,bottom;
    }
    [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint thread,ref ThreadFocus150 info);
    [DllImport("user32.dll")] static extern IntPtr GetActiveWindow();
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int FixtureStyle(IntPtr h,int index);
    [DllImport("kernel32.dll",EntryPoint="GetProcessId")] static extern int FixturePid(IntPtr handle);
    static Process fixture;
    static uint fixtureThread;
    static IntPtr fixtureWindow;
    static bool nativeFocus;
    static long heldFrom,stopAt;
    static int attempts;

    static void Expect150(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
    static IntPtr FixtureActive150(){
        var info=new ThreadFocus150{size=Marshal.SizeOf(typeof(ThreadFocus150))};
        return fixtureThread!=0&&GetGUIThreadInfo(fixtureThread,ref info)?info.active:IntPtr.Zero;
    }
    static IntPtr FixtureFocus150(){
        // Windows can report no foreground window for an inactive desktop.
        // In that case only the throwaway WinForms thread's own active HWND
        // supplies the focus sample. All window/process checks remain real.
        return nativeFocus?GetForegroundWindow():FixtureActive150();
    }
    static bool PermitFixture150(IntPtr handle){
        attempts++;
        stopAt=clock.ElapsedMilliseconds-heldFrom;
        int pid;
        return attempts==1&&stopAt>3000&&fixture!=null&&!fixture.HasExited&&
            FixturePid(handle)==fixture.Id&&FixtureFocus150()==fixtureWindow&&
            GetWindowThreadProcessId(fixtureWindow,out pid)==fixtureThread&&pid==fixture.Id;
    }
    static void Pump150(){
        Application.DoEvents();
        Thread.Sleep(16);
    }
    static void Await150(Func<bool> ready,string check){
        long until=clock.ElapsedMilliseconds+3500;
        while(!ready()){
            Expect150(!fixture.HasExited&&clock.ElapsedMilliseconds<until,check);
            Pump150();
        }
    }
    static void CheckCard150(){
        Expect150(homeCard150!=null&&homeCard150.Visible,"Countdown not visible");
        int flags=FixtureStyle(homeCard150.Handle,-20);
        Expect150((flags&0x080800a8)==0x080800a8,"Expected a non-activating, click-through, topmost overlay");
        Expect150(GetActiveWindow()!=homeCard150.Handle&&FixtureFocus150()==fixtureWindow,"Countdown took focus");
        using(var shot=new Bitmap(homeCard150.Width,homeCard150.Height)){
            homeCard150.DrawToBitmap(shot,new Rectangle(Point.Empty,shot.Size));
            shot.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"home-card.png"),ImageFormat.Png);
        }
    }
    static void Hold150(Pad test,int duration,EventWaitHandle change,bool shouldFinish){
        Expect150(FixtureFocus150()==fixtureWindow,"Wrong initial focus");
        heldFrom=clock.ElapsedMilliseconds;
        bool changed=false,captured=false;
        while(clock.ElapsedMilliseconds-heldFrom<duration){
            long now=clock.ElapsedMilliseconds,elapsed=now-heldFrom;
            if(change!=null&&!changed&&elapsed>=1200){change.Set();changed=true;}
            if(!changed)Expect150(FixtureFocus150()==fixtureWindow,"Foreground changed unexpectedly");
            Expect150(!test.StepHome150(now,true,false),"Holding should not toggle Game Bar");
            Pump150();
            if(attempts!=0||fixture.HasExited)break;
            if(!changed&&elapsed>=1600&&!captured){CheckCard150();captured=true;}
            if(changed&&elapsed>=1850)Expect150(FixtureFocus150()!=IntPtr.Zero&&FixtureFocus150()!=fixtureWindow,"Failed to switch window");
        }
        Expect150(!test.StepHome150(clock.ElapsedMilliseconds,false,false),"Release opened Game Bar");
        if(shouldFinish){
            Expect150(captured&&attempts==1&&fixture.WaitForExit(1600)&&fixture.ExitCode==1,"Expected one force close of the test app");
            Console.WriteLine("PASS Home held for "+stopAt+" ms, only the disposable child stopped");
        }else{
            Expect150((changed||captured)&&attempts==0&&!fixture.HasExited,"Unexpected close");
            Console.WriteLine(changed?"PASS changed window cancels hold":"PASS release before threshold and non-activating countdown");
        }
    }
    internal static void CheckHome150(string name,Guid token){
        using(var change=new EventWaitHandle(false,EventResetMode.AutoReset,OrbitFixture.Signal(name,"change")))
        using(var finish=new EventWaitHandle(false,EventResetMode.AutoReset,OrbitFixture.Signal(name,"finish")))
        using(fixture=Process.Start(new ProcessStartInfo{
            FileName=typeof(OrbitFixture).Assembly.Location,Arguments=token.ToString("N"),
            UseShellExecute=false,CreateNoWindow=true
        })){
            var test=new Pad{id=42,manba=true};
            try{
                Await150(delegate{
                    fixture.Refresh();
                    fixtureWindow=fixture.MainWindowHandle;
                    if(fixtureWindow==IntPtr.Zero)return false;
                    int pid;
                    fixtureThread=GetWindowThreadProcessId(fixtureWindow,out pid);
                    return pid==fixture.Id&&FixtureActive150()==fixtureWindow;
                },"Private WinForms window not active");
                nativeFocus=GetForegroundWindow()==fixtureWindow;
                Console.WriteLine("Isolated desktop focus source "+(nativeFocus?"GetForegroundWindow":"GetGUIThreadInfo"));
                test.StepHome150(clock.ElapsedMilliseconds,false,false);
                Hold150(test,2650,null,false);
                Hold150(test,3350,change,false);
                change.Set();
                Await150(delegate{return FixtureFocus150()==fixtureWindow;},"Focus did not return");
                Hold150(test,4250,null,true);
            }finally{
                test.CancelHome150();finish.Set();
                fixture.WaitForExit(2000);
            }
        }
    }
}
