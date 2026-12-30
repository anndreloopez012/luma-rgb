// Windows-only harness, no SwitchDesktop or global input. Only the opt-in
// coop suite runs its staged game visibly in a restricted AppContainer.
using System;
using System.Diagnostics;
using System.ComponentModel;
using System.IO;
using System.Text;
using System.Runtime.InteropServices;

static class DesktopLab {
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct Start {
        public int size;
        public string reserved,desktop,title;
        public int x,y,w,h,cols,rows,fill,flags;
        public short show,extra;
        public IntPtr bytes,input,output,error;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Child { public IntPtr process,thread; public int pid,tid; }
    [DllImport("user32",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern IntPtr CreateDesktop(string name,string device,IntPtr mode,int flags,uint access,IntPtr security);
    [DllImport("user32")] static extern bool CloseDesktop(IntPtr desktop);
    [DllImport("user32")] static extern IntPtr GetThreadDesktop(uint tid);
    [DllImport("user32",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern bool GetUserObjectInformation(IntPtr handle,int which,StringBuilder value,int bytes,out int count);
    [DllImport("kernel32")] static extern uint GetCurrentThreadId();
    [DllImport("kernel32",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern bool CreateProcess(string app,StringBuilder cmd,IntPtr proc,IntPtr thread,bool inherit,uint flags,
        IntPtr env,string cwd,ref Start start,out Child child);
    [DllImport("kernel32")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32")] static extern uint WaitForSingleObject(IntPtr h,uint ms);
    [DllImport("kernel32")] static extern bool GetExitCodeProcess(IntPtr h,out int code);
    static string Desktop(){
        int size;var name=new StringBuilder(256);
        if(!GetUserObjectInformation(GetThreadDesktop(GetCurrentThreadId()),2,name,512,out size))throw new Win32Exception();
        return name.ToString();
    }
    static int Run(string arg){
        Console.WriteLine("Running "+arg);
        var start=new ProcessStartInfo(Path.Combine(Environment.CurrentDirectory,"Luma.Native.exe"),arg){
            UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true
        };
        using(var app=Process.Start(start)){
            var stdout=app.StandardOutput.ReadToEndAsync();
            var stderr=app.StandardError.ReadToEndAsync();
            if(!app.WaitForExit(arg=="--lab-coop"?380000:150000)){
                // Only the child created above may be stopped on timeout.
                app.Kill();throw new TimeoutException(arg);
            }
            Console.Write(stdout.Result);Console.Write(stderr.Result);
            if((arg=="--lab-controllers"||arg=="--lab-coop"||arg=="--lab-owned")&&(app.ExitCode==3||app.ExitCode==4))return app.ExitCode;
            if(app.ExitCode!=0)throw new Exception(arg+" exited "+app.ExitCode);
            return 0;
        }
    }
    static int Suites(string name,string suite){
        Guid id;
        if(String.IsNullOrEmpty(name)||!name.StartsWith("LumaLab",StringComparison.Ordinal)||
            !Guid.TryParseExact(name.Substring(7),"N",out id)||name!=Desktop())return 3;
        using(var log=new StreamWriter("report.log",false,Encoding.UTF8)){
            log.AutoFlush=true;Console.SetOut(log);
            try{
                Console.WriteLine("Private desktop verified: "+name);
                if(suite=="controllers")return Run("--lab-controllers");
                else if(suite=="recovery"){
                    Run("--lab-library");Run("--lab-restart");
                    if(File.Exists("Window188.png"))Run("--lab-window188");
                }
                else if(suite=="lists"){Run("--lab-lists");Run("--lab-lists-restart");}
                else if(suite=="hub")Run("--lab-hub");
                else if(suite=="parallel")Run("--lab-parallel");
                else if(suite=="community")Run("--lab-community");
                else if(suite=="owned")return Run("--lab-owned");
                else{
                    foreach(var check in new[]{"--check-integrated","--check","--check-window","--lab-session","--lab-remote","--lab-hub","--lab-profiles"})Run(check);
                    if(suite=="public")Run("--lab-public");
                }
                return 0;
            }catch(Exception e){Console.WriteLine(e);return 1;}
        }
    }
    static int Main(string[] args){
        string folder=AppDomain.CurrentDomain.BaseDirectory;
        Environment.CurrentDirectory=folder;
        const string key="LUMA_LAB_DESKTOP";
        if(args.Length==1&&args[0]=="child")return Suites(Environment.GetEnvironmentVariable(key),Environment.GetEnvironmentVariable("LUMA_LAB_SUITE"));
        if(args.Length==1&&(args[0]=="coop"||args[0]=="canary")){
            if(!String.Equals(Desktop(),"Default",StringComparison.OrdinalIgnoreCase)||Directory.Exists("Preview")||
                File.Exists("trial.log")||File.Exists("finish.request"))return 2;
            foreach(string v in new[]{"TEMP","TMP","USERPROFILE","APPDATA","LOCALAPPDATA"})
                Environment.SetEnvironmentVariable(v,Directory.CreateDirectory(Path.Combine(folder,"scratch",v)).FullName);
            Environment.SetEnvironmentVariable("LUMA_LAB_COOP",new DirectoryInfo(folder).Name);
            return Run("--lab-"+args[0]);
        }
        if(args.Length>1||args.Length==1&&Array.IndexOf(new[]{"public","controllers","community","owned","hub","recovery","lists","parallel"},args[0])<0||File.Exists("report.log")||Directory.Exists("Preview")&&(args.Length!=1||(args[0]!="recovery"&&args[0]!="parallel")))return 2;
        var old=Desktop();var name="LumaLab"+Guid.NewGuid().ToString("N");
        var desk=CreateDesktop(name,null,IntPtr.Zero,0,0x000F01FF,IntPtr.Zero);
        if(desk==IntPtr.Zero)throw new Win32Exception();
        try{
            Environment.SetEnvironmentVariable(key,name);
            Environment.SetEnvironmentVariable("LUMA_LAB_SUITE",args.Length==1?args[0]:"");
            if(args.Length==1&&args[0]=="lists")
                Environment.SetEnvironmentVariable("LUMA_LAB_XBOX_CATALOG_ROOT",Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
            foreach(string v in new[]{"TEMP","TMP","USERPROFILE","APPDATA","LOCALAPPDATA"})
                Environment.SetEnvironmentVariable(v,Directory.CreateDirectory(Path.Combine(folder,"scratch",v)).FullName);
            if(args.Length==1&&args[0]=="parallel"){
                var local=Path.Combine(folder,"scratch","USERPROFILE","AppData","Local");
                Environment.SetEnvironmentVariable("LOCALAPPDATA",Directory.CreateDirectory(local).FullName);
            }
            string exe=typeof(DesktopLab).Assembly.Location;
            var start=new Start{size=Marshal.SizeOf(typeof(Start)),desktop=name};
            Child task;
            if(!CreateProcess(exe,new StringBuilder("\""+exe+"\" child"),IntPtr.Zero,IntPtr.Zero,false,0x08000000,
                IntPtr.Zero,folder,ref start,out task))throw new Win32Exception();
            try{
                int result;
                if(WaitForSingleObject(task.process,800000)!=0||!GetExitCodeProcess(task.process,out result))throw new TimeoutException();
                if(File.Exists("report.log"))Console.Write(File.ReadAllText("report.log"));
                if(Desktop()!=old)throw new Exception("Unexpected desktop change");
                return result;
            }finally{CloseHandle(task.thread);CloseHandle(task.process);}
        }finally{CloseDesktop(desk);}
    }
}
