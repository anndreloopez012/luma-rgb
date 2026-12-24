using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Security.Cryptography;
using System.Windows.Forms;
using System.Text.RegularExpressions;

[assembly: System.Reflection.AssemblyFileVersion("15.5.0.0")]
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
        if(!LumaSetup115.Registration.ValidLabel152(version)||
           !Regex.IsMatch(hash??"",@"\A[0-9a-fA-F]{64}\z")||
           !String.Equals(Digest(next),hash,StringComparison.OrdinalIgnoreCase))return false;
        foreach(var file in new[]{next,Path.GetDirectoryName(next),Path.GetDirectoryName(Area),Area})
            if((File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)return false;
        var old=FileVersionInfo.GetVersionInfo(App);
        var info=FileVersionInfo.GetVersionInfo(next);
        if(info.OriginalFilename!="Luma.exe"||info.ProductName!="Luma Hub"||info.FileVersion!=LumaSetup115.Registration.FileLabel152(version)||
           new Version(info.FileVersion)<=new Version(old.FileVersion))return false;
        return Signed119(next);
    }
    // No download is useful for a trial installation. The first signed version
    // requires the full installer, never a key supplied by the update channel.
    internal static bool SignedInstallation119(){
        try{
            using(var cert=new System.Security.Cryptography.X509Certificates.X509Certificate2(App)){
                if(cert.GetRawCertData().Length==0)return false;
            }
            return Signed119(App);
        }catch(CryptographicException){return false;}
    }
    static bool Signed119(string next){
        foreach(var file in new[]{App,Worker,Root})
            if((File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)return false;
        const string script=@"$ErrorActionPreference='Stop';try{
          Import-Module ($PSHOME+'\Modules\Microsoft.PowerShell.Security\Microsoft.PowerShell.Security.psd1')
          $pin=$null;foreach($p in @($env:LUMA_OLD,$env:LUMA_NEW,$env:LUMA_RUN)){
            $s=Microsoft.PowerShell.Security\Get-AuthenticodeSignature -LiteralPath $p
            if($s.Status -ne 'Valid' -or $s.SignatureType -ne 'Authenticode' -or !$s.TimeStamperCertificate){exit 2}
            $raw=[Convert]::ToBase64String($s.SignerCertificate.RawData)
            if($pin -and $raw -cne $pin){exit 3};$pin=$raw
          };exit 0
        }catch{exit 4}";
        var psi=Start(Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe"),
            "-NoProfile -NonInteractive -Command \""+script+"\"");
        psi.EnvironmentVariables["PSModulePath"]=Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\Modules");
        psi.EnvironmentVariables["LUMA_OLD"]=App;psi.EnvironmentVariables["LUMA_NEW"]=next;psi.EnvironmentVariables["LUMA_RUN"]=Worker;
        using(var p=Process.Start(psi))return p.WaitForExit(45000)&&p.ExitCode==0;
    }
    internal static ProcessStartInfo Start(string path,string args){
        return new ProcessStartInfo(path,args){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Root};
    }
    // Atomic replacement on a single volume. A failed launch never consumes the known-good copy.
    internal static bool Swap(string app,string next,string backup,string hash,Func<bool> probe,string expected=null){
        if(File.Exists(backup)||!String.Equals(Digest(next),hash,StringComparison.OrdinalIgnoreCase))return false;
        string original=Digest(app);
        if(expected!=null&&original!=expected)throw new InvalidDataException("La instalación cambió.");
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
    // Only one update at a time. Persist the exact pair BEFORE Replace. On a
    // subsequent start, a pending trial has never passed the startup probe.
    // No path, user input or launch argument is stored in this journal.
    internal sealed class Journal130 {
        internal readonly string id,original,candidate,runner,label;
        readonly string app,worker,dir,backup,next,pending;
        static void Require(bool ok){if(!ok)throw new InvalidDataException("Actualización pendiente no verificable.");}
        static void Direct(string file){
            for(string p=Path.GetFullPath(file);p!=null;p=Path.GetDirectoryName(p))
                Require((File.GetAttributes(p)&FileAttributes.ReparsePoint)==0);
        }
        internal static string Marker(string root){return Path.Combine(root,"Updates","Core","pending130.txt");}
        Journal130(string root,string[] fields){
            Guid guid;
            Require(fields.Length==5&&Guid.TryParseExact(fields[0],"N",out guid)&&guid!=Guid.Empty&&
                Regex.IsMatch(fields[0],@"\A[0-9a-f]{32}\z")&&LumaSetup115.Registration.ValidLabel152(fields[4]));
            for(int i=1;i<=3;i++)Require(Regex.IsMatch(fields[i]??"",@"\A[0-9A-F]{64}\z"));
            Require(fields[1]!=fields[2]);
            id=fields[0];original=fields[1];candidate=fields[2];runner=fields[3];label=fields[4];
            pending=Marker(root);
            dir=Path.Combine(Path.GetDirectoryName(pending),id);app=Path.Combine(root,"Luma.exe");worker=Path.Combine(root,"LumaUpdate.exe");
            next=Path.Combine(dir,"Luma.exe");backup=Path.Combine(dir,"anterior.exe");
            Direct(dir);Direct(app);Direct(worker);
        }
        string Encode(){return String.Join("\n",new[]{id,original,candidate,runner,label});}
        internal static Journal130 Begin(string root,string id,string expected,string version,string oldHash,string workerHash){
            string worker=Path.Combine(root,"LumaUpdate.exe"),app=Path.Combine(root,"Luma.exe");
            Direct(worker);Direct(app);
            var j=new Journal130(root,new[]{id,oldHash,(expected??"").ToUpperInvariant(),workerHash,version});
            Direct(j.next);
            Require(!File.Exists(j.pending)&&!File.Exists(j.backup)&&Digest(j.next)==j.candidate&&
                Digest(app)==j.original&&Digest(worker)==j.runner);
            string temp=Path.Combine(j.dir,"pending130.tmp");
            byte[] bytes=System.Text.Encoding.ASCII.GetBytes(j.Encode());
            using(var s=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                s.Write(bytes,0,bytes.Length);s.Flush(true);
            }
            File.Move(temp,j.pending);
            return j;
        }
        internal static Journal130 Read(string root){
            string file=Marker(root);
            Direct(file);
            Require(new FileInfo(file).Length<=256);
            var text=File.ReadAllText(file,System.Text.Encoding.ASCII);
            var j=new Journal130(root,text.Split('\n'));
            Require(j.Encode()==text);
            return j;
        }
        internal bool Trial(){
            Direct(pending);Direct(dir);Direct(app);Direct(worker);
            Require(new FileInfo(pending).Length<=256&&File.ReadAllText(pending)==Encode()&&Digest(worker)==runner);
            string current=Digest(app);
            if(current==original)return false;
            Require(current==candidate&&!File.Exists(next)&&!Directory.Exists(next));
            Direct(backup);
            Require(Digest(backup)==original);
            return true;
        }
        internal bool Trusted(){
            // Both processes repeat the trust check. The marker can never
            // nominate a publisher, file path, installer or command.
            if(app!=App||worker!=Worker||!Trial())return false;
            var prior=FileVersionInfo.GetVersionInfo(backup);
            var trial=FileVersionInfo.GetVersionInfo(app);
            var updater=FileVersionInfo.GetVersionInfo(worker);
            return prior.OriginalFilename=="Luma.exe"&&trial.OriginalFilename=="Luma.exe"&&updater.OriginalFilename=="LumaUpdate.exe"&&
                prior.ProductName=="Luma Hub"&&trial.ProductName=="Luma Hub"&&updater.ProductName=="Luma Hub"&&
                prior.CompanyName=="Luma RGB"&&trial.CompanyName=="Luma RGB"&&updater.CompanyName=="Luma RGB"&&
                trial.FileVersion==LumaSetup115.Registration.FileLabel152(label)&&new Version(prior.FileVersion)<new Version(trial.FileVersion)&&
                new Version(updater.FileVersion)<=new Version(prior.FileVersion)&&Signed119(backup)&&Trial();
        }
        internal void Finish(bool confirmed){
            Require(Trial()==confirmed);
            File.Move(pending,Path.Combine(dir,confirmed?"confirmed130.txt":"restored130.txt"));
        }
        internal void Restore(Func<bool> verify){
            Require(Trial()&&verify()&&Trial());
            File.Replace(backup,app,next);
            Finish(false);
        }
    }
    static bool Acquire130(Mutex gate){
        try{return gate.WaitOne(0);}catch(AbandonedMutexException){return true;}
    }
    static void Warning130(){
        MessageBox.Show("No se pudo verificar o recuperar la actualización interrumpida. Se mantienen los archivos disponibles. Repara Luma con el instalador completo antes de volver a actualizar.",
            "Luma · Recuperación",MessageBoxButtons.OK,MessageBoxIcon.Warning);
    }
    // Called only in the first application instance, before loading hardware,
    // profiles and background services. The running EXE cannot replace itself.
    internal static bool Resume130(string[] args){
        if(!String.Equals(Application.ExecutablePath,App,StringComparison.OrdinalIgnoreCase)||!File.Exists(Journal130.Marker(Root)))return false;
        bool trial=false;
        try{
            using(var gate=new Mutex(false,@"Local\Luma.Update100")){
                if(!Acquire130(gate)){
                    // A normal health probe runs while its worker owns the gate.
                    return !(args.Length==2&&args[0]=="--probar-inicio"&&args[1]==Journal130.Read(Root).id);
                }
                try{
                    var j=Journal130.Read(Root);
                    trial=Digest(App)==j.candidate;
                    if(!j.Trial()){j.Finish(false);return false;}
                    if(!j.Trusted())throw new InvalidDataException();
                    using(var current=Process.GetCurrentProcess())
                    using(var worker=Process.Start(Start(Worker,current.Id+" "+j.id+" --recuperar-130"))){
                        if(worker==null)throw new IOException();
                    }
                    return true;
                }finally{gate.ReleaseMutex();}
            }
        }catch{
            // Never initialize an unconfirmed trial after a failed recovery.
            // A newer full installer may already have replaced the pair.
            Warning130();return trial;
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
        bool recovering=args.Length==3&&args[2]=="--recuperar-130";
        if((!recovering&&args.Length!=4)||!int.TryParse(args[0],out pid)||pid<=0||!Guid.TryParseExact(args[1],"N",out n)||
           !String.Equals(Application.ExecutablePath,Worker,StringComparison.OrdinalIgnoreCase))return 1;
        string dir=Path.Combine(Area,n.ToString("N")),next=Path.Combine(dir,"Luma.exe");
        bool exited=false;
        try{
            if((File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)return 1;
            try{using(var p=Process.GetProcessById(pid)){
                if(!String.Equals(p.MainModule.FileName,App,StringComparison.OrdinalIgnoreCase)||!p.WaitForExit(20000))return 2;
            }}catch(ArgumentException){}
            using(var gate=new Mutex(false,@"Local\Luma.Update100")){
                if(!Acquire130(gate))return 3;
                try{
                    if(recovering){
                        var pending=Journal130.Read(Root);
                        if(pending.id!=n.ToString("N"))throw new InvalidDataException();
                        pending.Restore(pending.Trusted);
                        exited=true;
                        return 0;
                    }
                    string installed=Digest(App),updater=Digest(Worker);
                    var backup=Path.Combine(dir,"anterior.exe");
                    Journal130 journal=null;
                    try{
                        if(!SamePublisher(next,args[2],args[3]))return 4;
                        journal=Journal130.Begin(Root,n.ToString("N"),args[2],args[3],installed,updater);
                    }finally{
                        if(journal==null&&!File.Exists(Journal130.Marker(Root))&&Digest(App)==installed&&Digest(Worker)==updater)
                            exited=SignedInstallation119();
                    }
                    bool ok=false;
                    try{
                        ok=Swap(App,next,backup,args[2],()=>Probe(n.ToString("N")),journal.original);
                    }finally{
                        // If the trial, worker or known-good image changed,
                        // leave the journal intact. Never relaunch that image.
                        journal.Finish(ok);
                        exited=!ok;
                    }
                    if(!ok)return 5;
                    // A healthy launch is committed. A missing/legacy registration
                    // must not stop a running game or replace the active process.
                    try{LumaSetup115.Registration.Sync(args[3],args[2],journal.runner,true,false);}
                    catch{return 7;}
                    return 0;
                }finally{gate.ReleaseMutex();}
            }
        }catch{if(recovering)Warning130();return 6;}
        finally{
            if(exited)try{Process.Start(Start(App,"--revertida"));}catch{}
        }
    }
#endif
}

#region Registration115
// Compiled in the updater. Register-Luma115.ps1 shares this exact implementation.
// Existing per-user Inno registrations only. Never executes a registry command.
namespace LumaSetup115 {
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Security.Cryptography;
    using System.Text.RegularExpressions;
    using Microsoft.Win32;

    public static class Registration {
        const string Key=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\LumaRGB.Desktop_is1";
        static readonly string[] Fields={"DisplayName","MajorVersion","VersionMajor","MinorVersion","VersionMinor","DisplayVersion"};
        static void Require(bool ok,string detail){
            if(!ok)throw new InvalidDataException("Registro de Luma · "+detail);
        }
        internal static bool ValidLabel152(string label){
            return Regex.IsMatch(label??"",@"\A[1-9][0-9]?\.[0-9](?:\.[1-9][0-9]{0,3})?\z");
        }
        internal static string FileLabel152(string label){
            return label+(VersionOf(label).Build<0?".0.0":".0");
        }
        static Version VersionOf(string label){
            Require(ValidLabel152(label),"versión no reconocida");
            return new Version(label);
        }
        static bool Eq(string a,string b){return String.Equals(a,b,StringComparison.OrdinalIgnoreCase);}
        static string Value(Func<string,object> read,string name){
            string value=read(name) as string;
            Require(!String.IsNullOrEmpty(value),"falta "+name);
            return value;
        }
        static void VerifyPath(string path){
            var file=new FileInfo(path);
            Require(file.Exists&&file.Length>0&&(file.Attributes&FileAttributes.ReparsePoint)==0,"archivo ausente o enlazado");
            for(var dir=file.Directory;dir!=null;dir=dir.Parent)
                Require((dir.Attributes&FileAttributes.ReparsePoint)==0,"ruta enlazada");
        }
        internal static void VerifyBinary(string path,string label,string expected,bool matching){
            var info=FileVersionInfo.GetVersionInfo(path);
            Require(info.OriginalFilename==Path.GetFileName(path)&&info.CompanyName=="Luma RGB"&&info.ProductName=="Luma Hub"&&
                !String.IsNullOrEmpty(info.FileVersion)&&info.ProductVersion==info.FileVersion,"identidad de aplicación inesperada");
            var fileVersion=new Version(info.FileVersion);
            var requested=new Version(FileLabel152(label));
            Require(matching?fileVersion==requested:fileVersion<=requested,"la versión instalada no corresponde");
            using(var sha=SHA256.Create())
            using(var f=File.OpenRead(path)){
                var actual=BitConverter.ToString(sha.ComputeHash(f)).Replace("-","");
                Require(Eq(expected,actual),"la huella de "+Path.GetFileName(path)+" no coincide");
            }
        }
        static void VerifyUninstaller(string path){
            VerifyPath(path);
            VerifyPath(Path.ChangeExtension(path,"dat"));
            var info=FileVersionInfo.GetVersionInfo(path);
            Require((info.CompanyName??"").Trim()=="Luma RGB"&&(info.ProductName??"").Trim()=="Luma Hub"&&
                    (info.FileDescription??"").Trim()=="Setup/Uninstall","desinstalador de otra aplicación");
        }
        internal static string Run(string root,string label,Func<string,object> read,Action<string,object> write,Action<string> inspect){
            Version next=VersionOf(label);
            Require(Eq(Value(read,"InstallLocation").TrimEnd('\\'),root)&&Eq(Value(read,"Inno Setup: App Path"),root)&&
                    Eq(Value(read,"DisplayIcon"),Path.Combine(root,"Luma.exe"))&&Value(read,"Publisher")=="Luma RGB",
                    "otra instalación o editor");
            string uninstall=Value(read,"UninstallString");
            var match=Regex.Match(uninstall,"^\""+Regex.Escape(root)+"\\\\(unins[0-9]{3}\\.exe)\"\\z",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
            Require(match.Success&&Eq(Value(read,"QuietUninstallString"),uninstall+" /SILENT"),"ruta de desinstalación imprevista");
            inspect(Path.Combine(root,match.Groups[1].Value));
            var before=new object[Fields.Length];
            for(int i=0;i<Fields.Length;i++)before[i]=read(Fields[i]);
            string previous=before[5] as string,title=before[0] as string;
            Version old=VersionOf(previous);
            Require(old<=next,"se rechaza retroceder de versión");
            Require(title=="Luma Hub"||Regex.IsMatch(title??"",@"\ALuma Hub(?: \p{L}{1,20})? "+Regex.Escape(previous)+@"\z"),
                    "nombre de producto inesperado");
            Require(Object.Equals(before[1],old.Major)&&Object.Equals(before[2],old.Major)&&
                    Object.Equals(before[3],old.Minor)&&Object.Equals(before[4],old.Minor),"metadatos de versión contradictorios");
            if(previous==label)return "Registro al día · "+label;
            if(write==null)return "Vista previa · "+previous+" → "+label;
            var after=new object[]{title=="Luma Hub"?title:title.Substring(0,title.Length-previous.Length)+label,
                                  next.Major,next.Major,next.Minor,next.Minor,label};
            var touched=new List<int>();
            try{
                for(int i=0;i<Fields.Length;i++){
                    Require(Object.Equals(before[i],read(Fields[i])),"el registro cambió durante la operación");
                    if(Object.Equals(before[i],after[i]))continue;
                    touched.Add(i);
                    write(Fields[i],after[i]);
                }
                for(int i=0;i<Fields.Length;i++)Require(Object.Equals(after[i],read(Fields[i])),"error de verificación");
            }catch{
                bool restored=true;
                for(int pos=touched.Count-1;pos>=0;pos--){
                    int i=touched[pos];
                    try{
                        if(Object.Equals(read(Fields[i]),after[i]))write(Fields[i],before[i]);
                        if(!Object.Equals(read(Fields[i]),before[i]))restored=false;
                    }catch{restored=false;}
                }
                Require(restored,"la restauración fue incompleta. Revisa el instalador de Luma.");
                throw;
            }
            return "Registro actualizado · "+previous+" → "+label;
        }
        public static string Sync(string label,string appHash,string workerHash,bool apply,bool sameBuild){
            VersionOf(label);
            string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LumaPC");
            string app=Path.Combine(root,"Luma.exe"),worker=Path.Combine(root,"LumaUpdate.exe");
            VerifyPath(app);VerifyPath(worker);
            using(var appGuard=File.OpenRead(app))
            using(var workerGuard=File.OpenRead(worker)){
                VerifyBinary(app,label,appHash,true);
                VerifyBinary(worker,label,workerHash,sameBuild);
                using(var key=Registry.CurrentUser.OpenSubKey(Key,apply)){
                    Require(key!=null,"no existe instalación por usuario");
                    Func<string,object> read=name=>{
                        bool number=Array.IndexOf(Fields,name)>=1&&Array.IndexOf(Fields,name)<=4;
                        Require(key.GetValueKind(name)==(number?RegistryValueKind.DWord:RegistryValueKind.String),
                                "tipo de dato no válido para "+name);
                        return key.GetValue(name,null,RegistryValueOptions.DoNotExpandEnvironmentNames);
                    };
                    Action<string,object> write=null;
                    if(apply)write=(name,v)=>key.SetValue(name,v,v is int?RegistryValueKind.DWord:RegistryValueKind.String);
                    return Run(root,label,read,write,VerifyUninstaller);
                }
            }
        }
    }
}
#endregion
