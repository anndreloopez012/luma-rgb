using System;
using System.IO;
using System.Windows.Forms;

// Disposable desktop fixture. This window is never installed or packaged.
// Run only the exact first catalogue item on the hosted Windows machine.
static class HostedGame {
    [STAThread] static int Main(){
        if(Environment.GetEnvironmentVariable("RUNNER_ENVIRONMENT")!="github-hosted"||
           Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"||
           Path.GetFileName(Application.ExecutablePath)!="Orbit01.exe"||
           new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory).Name!="Fixtures")return 2;
        using(var window=new Form{Text="Luma / Orbit 01",Width=720,Height=430,StartPosition=FormStartPosition.CenterScreen})
        using(var timer=new Timer{Interval=35000}){
            window.Shown+=delegate{window.Activate();timer.Start();};
            bool expired=false;
            timer.Tick+=delegate{expired=true;timer.Stop();window.Close();};
            Application.Run(window);
            if(expired)return 5;
        }
        return 0;
    }
}
