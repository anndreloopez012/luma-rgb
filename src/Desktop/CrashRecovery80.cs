using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;

partial class Luz {
    static int restarting80;
    internal static bool RecentFailure80(DateTime last,DateTime now){
        return last>now.AddMinutes(-5)&&last<now.AddMinutes(5);
    }
    // Only a fatal managed exception can schedule one retry. Closing the
    // tray application, updating it or stopping a game never relaunches Luma.
    static void Fault80(Exception ex){
        if(Interlocked.Exchange(ref restarting80,1)!=0)return;
        try{
            Directory.CreateDirectory(DataDir);
            string path=Path.Combine(DataDir,"Inicio-8.log");
            bool repeated=RecentFailure80(File.GetLastWriteTimeUtc(path),DateTime.UtcNow);
            File.WriteAllText(path,DateTime.UtcNow.ToString("O")+" "+(ex==null?"Error":ex.GetType().Name));
            Process.Start(new ProcessStartInfo(Application.ExecutablePath,(repeated?"--seguro ":"--recuperar ")+Process.GetCurrentProcess().Id){
                UseShellExecute=false,WorkingDirectory=AppDomain.CurrentDomain.BaseDirectory,CreateNoWindow=true
            });
        }catch{}
    }
    static bool Wait80(string[] args){
        if(args.Length!=2||(args[0]!="--recuperar"&&args[0]!="--seguro"))return false;
        int pid;if(!int.TryParse(args[1],out pid)||pid<=0)return false;
        try{
            using(var p=Process.GetProcessById(pid)){
                if(!String.Equals(p.MainModule.FileName,Application.ExecutablePath,StringComparison.OrdinalIgnoreCase))return false;
                p.WaitForExit(12000);
            }
        }catch{}
        return true;
    }
}
