using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Security.Cryptography;
using System.Windows.Forms;
using System.Text.RegularExpressions;

[assembly: System.Reflection.AssemblyFileVersion("11.1.0.0")]
[assembly: System.Reflection.AssemblyProduct("Luma Hub")]
[assembly: System.Reflection.AssemblyCompany("Luma RGB")]
// This worker never accepts a file path, command or shell fragment from the channel.
internal static class Core100 {
    internal static readonly string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LumaPC");
    internal static readonly string App=Path.Combine(Root,"Luma.exe"), Worker=Path.Combine(Root,"LumaUpdate.exe");
    internal static readonly string Area=Path.Combine(Root,"Updates","Core");
    internal static string Digest(string file){
        using(var sha=SHA256.Create())using(var f=File.OpenRead(file))
            return BitConverter.ToString(sha.ComputeHash(f)).Replace("-","");
    }
    internal static bool SamePublisher(string next,string hash,string version){
        if(!Regex.IsMatch(version??"",@"\A[1-9][0-9]?\.[0-9]\z")||
           !Regex.IsMatch(hash??"",@"\A[0-9a-fA-F]{64}\z")||
           !String.Equals(Digest(next),hash,StringComparison.OrdinalIgnoreCase))return false;
        foreach(var file in new[]{App,next,Worker,Root,Path.GetDirectoryName(Area),Area})
            if((File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)return false;
        var old=FileVersionInfo.GetVersionInfo(App);
        var info=FileVersionInfo.GetVersionInfo(next);
        if(info.OriginalFilename!="Luma.exe"||info.ProductName!="Luma Hub"||info.FileVersion!=version+".0.0"||
           new Version(info.FileVersion)<=new Version(old.FileVersion))return false;
        const string script=@"$ErrorActionPreference='Stop';try{
          $pin=$null;foreach($p in @($env:LUMA_OLD,$env:LUMA_NEW,$env:LUMA_RUN)){
            $s=Microsoft.PowerShell.Security\Get-AuthenticodeSignature -LiteralPath $p
            if($s.Status -ne 'Valid' -or $s.SignatureType -ne 'Authenticode' -or !$s.TimeStamperCertificate){exit 2}
            $raw=[Convert]::ToBase64String($s.SignerCertificate.RawData)
            if($pin -and $raw -cne $pin){exit 3};$pin=$raw
          };exit 0
        }catch{exit 4}";
        var psi=Start(Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe"),
            "-NoProfile -NonInteractive -Command \""+script+"\"");
        psi.EnvironmentVariables["LUMA_OLD"]=App;psi.EnvironmentVariables["LUMA_NEW"]=next;psi.EnvironmentVariables["LUMA_RUN"]=Worker;
        using(var p=Process.Start(psi))return p.WaitForExit(45000)&&p.ExitCode==0;
    }
    internal static ProcessStartInfo Start(string path,string args){
        return new ProcessStartInfo(path,args){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Root};
    }
    // Atomic replacement on a single volume. A failed launch never consumes the known-good copy.
    internal static bool Swap(string app,string next,string backup,string hash,Func<bool> probe){
        if(File.Exists(backup)||!String.Equals(Digest(next),hash,StringComparison.OrdinalIgnoreCase))return false;
        string original=Digest(app);
        File.Replace(next,app,backup);
        bool ok=false;
        try{
            ok=String.Equals(Digest(app),hash,StringComparison.OrdinalIgnoreCase)&&probe();
            return ok;
        }finally{
            if(!ok){
                if(Digest(backup)!=original||!String.Equals(Digest(app),hash,StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Cambió el archivo durante la actualización.");
                File.Replace(backup,app,next);
            }
        }
    }
#if WORKER
    static bool Probe(string id){
        using(var ready=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\LumaCore."+id))
        using(var child=Process.Start(Start(App,"--probar-inicio "+id))){
            for(int i=0;i<90;i++){
                if(child.HasExited)return false;
                if(ready.WaitOne(500))return !child.HasExited;
            }
            // The only process eligible for timeout is the child this worker created.
            if(!child.HasExited){child.Kill();child.WaitForExit(8000);}
            return false;
        }
    }
    [STAThread]static int Main(string[] args){
        int pid;Guid n;
        if(args.Length!=4||!int.TryParse(args[0],out pid)||pid<=0||!Guid.TryParseExact(args[1],"N",out n)||
           !String.Equals(Application.ExecutablePath,Worker,StringComparison.OrdinalIgnoreCase))return 1;
        string dir=Path.Combine(Area,n.ToString("N")),next=Path.Combine(dir,"Luma.exe");
        bool exited=false;
        try{
            if((File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)return 1;
            try{using(var p=Process.GetProcessById(pid)){
                if(!String.Equals(p.MainModule.FileName,App,StringComparison.OrdinalIgnoreCase)||!p.WaitForExit(20000))return 2;
            }}catch(ArgumentException){}
            exited=true;
            using(var gate=new Mutex(false,@"Local\Luma.Update100")){
                if(!gate.WaitOne(0))return 3;
                try{
                    if(!SamePublisher(next,args[2],args[3]))return 4;
                    var backup=Path.Combine(dir,"anterior.exe");
                    bool ok=Swap(App,next,backup,args[2],()=>Probe(n.ToString("N")));
                    exited=!ok;
                    return ok?0:5;
                }finally{gate.ReleaseMutex();}
            }
        }catch{return 6;}
        finally{
            if(exited)try{Process.Start(Start(App,"--revertida"));}catch{}
        }
    }
#endif
}
