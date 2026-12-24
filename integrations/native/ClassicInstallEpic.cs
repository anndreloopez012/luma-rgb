using System;
using System.Diagnostics;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;
using System.Web.Script.Serialization;
using Entry=NativeLibrary159.Entry;
using Library=NativeLibrary159;
using Dict=System.Collections.Generic.Dictionary<string,object>;

// Same pinned Legendary build as Luma Deck. This module has no authentication
// UI or credentials. Only the user's own Legendary instance checks entitlement.
internal sealed partial class ClassicInstall {
    const string Sha="6BE77857DC0A6DD33EA7442CE8B5291944EC6DA53757F81CA95B57CE794BAF5B";
    static string Tool{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        @"LumaConsole\Tools\Legendary\legendary-0.21.1.exe");}}
    static FileStream Verified(){
        if(!Library.LocalFile(Tool,17654404))return null;
        var hold=File.OpenRead(Tool);
        try{
            using(var sha=SHA256.Create()){
                if(hold.Length==17654404&&BitConverter.ToString(sha.ComputeHash(hold)).Replace("-","")==Sha)return hold;
            }
        }catch{}
        hold.Dispose();return null;
    }
    public sealed class Plan {
        public string app{get;set;}
        public string title{get;set;}
        public string parent{get;set;}
        public long size{get;set;}
        public long bytes{get;set;}
        public bool installed{get;set;}
    }
    static long Number(Dict json,string name){
        object n=Field(json,name);
        return n is int?(int)n:n is long?(long)n:-1L;
    }
    static bool Measure(long n){return n>0&&n<=2000000000000L;}
    static Plan ParsePlan(string json,string expected){
        if(!Id(expected))return null;
        var obj=Data(json);
        var game=Field(obj,"game") as Dict;
        var manifest=Field(obj,"manifest") as Dict;
        var install=Field(obj,"install") as Dict;
        var name=Value(game,"title").Trim();
        if(Value(game,"app_name")!=expected||Value(manifest,"app_name")!=expected||
            !false.Equals(Field(game,"is_dlc"))||Field(manifest,"is_preloaded")!=null&&!false.Equals(Field(manifest,"is_preloaded"))||
            name.Length==0||name.Length>250||name.Any(Char.IsControl))return null;
        long size=Number(manifest,"disk_size"),bytes=Number(manifest,"download_size");
        if(!Measure(size)||!Measure(bytes))return null;
        var result=new Plan{app=expected,title=name,bytes=bytes,size=size};
        string path=Value(install,"install_path").Replace('/','\\').TrimEnd('\\');
        if(path.Length>0){
            try{
                var parent=Path.GetDirectoryName(path);
                if(!Destination(parent,expected,path))return null;
                result.parent=parent;result.installed=true;
            }catch{return null;}
        }
        return result;
    }
    static int Progress(string text){
        var m=Regex.Match(text??"",@"\bProgress:\s*([0-9]{1,3})(?:[.,][0-9]+)?%");
        return m.Success?Math.Min(99,int.Parse(m.Groups[1].Value)):-1;
    }
    // Never terminate a shared store client. This unnamed job contains only
    // the download command started here. Closing the panel leaves it alive.
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern IntPtr CreateJobObject(IntPtr security,string name);
    [DllImport("kernel32.dll")]static extern bool AssignProcessToJobObject(IntPtr job,IntPtr process);
    [DllImport("kernel32.dll")]static extern bool TerminateJobObject(IntPtr job,uint code);
    [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr h);
    sealed class Transfer:IDisposable {
        readonly object gate=new object();
        IntPtr job;
        internal volatile int percent=-1;
        internal volatile bool cancelled;
        internal bool CanCancel{get{lock(gate)return !cancelled&&job!=IntPtr.Zero;}}
        internal void Bind(Process p){
            lock(gate){
                var id=CreateJobObject(IntPtr.Zero,null);
                if(id==IntPtr.Zero)return;
                try{if(!p.HasExited&&AssignProcessToJobObject(id,p.Handle)){job=id;id=IntPtr.Zero;}}
                finally{if(id!=IntPtr.Zero)CloseHandle(id);}
            }
        }
        internal bool Cancel(){
            lock(gate){
                if(!CanCancel||!TerminateJobObject(job,1))return false;
                cancelled=true;return true;
            }
        }
        public void Dispose(){lock(gate){if(job!=IntPtr.Zero)CloseHandle(job);job=IntPtr.Zero;}}
    }
    static ProcessStartInfo Startup(string args){
        return new ProcessStartInfo(Tool,args){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Path.GetDirectoryName(Tool)};
    }
    static string Run(string args,Transfer transfer){
        using(var protection=Verified()){
            if(protection==null)return null;
            var config=Startup(args);
            config.RedirectStandardInput=config.RedirectStandardOutput=config.RedirectStandardError=true;
            config.StandardOutputEncoding=Encoding.UTF8;
            config.EnvironmentVariables["PYTHONIOENCODING"]="utf-8";
            using(var p=new Process{StartInfo=config}){
                var output=new StringBuilder();
                p.ErrorDataReceived+=(s,e)=>{
                    if(transfer==null||e.Data==null||e.Data.Length>8192)return;
                    int value=Progress(e.Data);
                    if(value>=0)transfer.percent=value;
                };
                p.OutputDataReceived+=(s,e)=>{
                    if(transfer==null&&e.Data!=null&&output.Length<=4<<20)output.AppendLine(e.Data);
                };
                p.Start();
                if(transfer!=null)transfer.Bind(p);
                p.StandardInput.Close();p.BeginOutputReadLine();p.BeginErrorReadLine();
                if(transfer==null&&!p.WaitForExit(45000)){
                    try{p.Kill();}catch{}
                    return null;
                }
                p.WaitForExit();
                return p.ExitCode==0&&output.Length<=4<<20?output.ToString():null;
            }
        }
    }
    static Plan Inspect(string app,bool offline){
        try{
            if(!Id(app))return null;
            var result=ParsePlan(Run("info "+app+" --json"+(offline?" --offline":""),null),app);
            return result!=null&&result.installed&&!ValidCopy(result)?null:result;
        }catch{return null;}
    }
    static bool ValidCopy(Plan data){
        if(data==null||!data.installed||!Measure(data.size)||!Measure(data.bytes)||!Id(data.app)||String.IsNullOrEmpty(data.parent)||
            String.IsNullOrWhiteSpace(data.title)||data.title.Length>250)return false;
        var path=Path.Combine(data.parent,data.app);
        return Destination(data.parent,data.app,path)&&Clean(path)&&Library.LocalFolder(path);
    }
    static string ReceiptFolder{get{return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Preview","Legendary");}}
    static readonly byte[] salt=Encoding.ASCII.GetBytes("Luma.Classic.Legendary.161");
    static string ReceiptFile(string app){return Path.Combine(ReceiptFolder,Library.NativeHash(app)+".dat");}
    static bool Register(Plan data){
        if(!ValidCopy(data))return false;
        string root=Path.GetDirectoryName(ReceiptFolder);
        if(!Library.LocalFolder(Path.GetDirectoryName(root)))return false;
        Directory.CreateDirectory(root);if(!Library.LocalFolder(root))return false;
        Directory.CreateDirectory(ReceiptFolder);if(!Library.LocalFolder(ReceiptFolder))return false;
        string f=ReceiptFile(data.app);
        if(File.Exists(f)&&!Library.LocalFile(f,8192))return false;
        var json=new JavaScriptSerializer().Serialize(data);
        var bytes=ProtectedData.Protect(Encoding.UTF8.GetBytes(json),salt,DataProtectionScope.CurrentUser);
        Smart115.Atomic(f,Convert.ToBase64String(bytes));return true;
    }
    internal static void LegendaryGames(List<Entry> installed){
        var folder=ReceiptFolder;
        if(!Library.LocalFolder(folder)||!Library.LocalFile(Tool,17654404))return;
        foreach(var f in Directory.EnumerateFiles(folder,"*.dat").Take(2048))try{
            if(!Library.LocalFile(f,8192))continue;
            var bytes=ProtectedData.Unprotect(Convert.FromBase64String(File.ReadAllText(f)),salt,DataProtectionScope.CurrentUser);
            var data=new JavaScriptSerializer{RecursionLimit=4,MaxJsonLength=8192}.Deserialize<Plan>(Encoding.UTF8.GetString(bytes));
            if(!ValidCopy(data)||!CI.Equals(f,ReceiptFile(data.app)))continue;
            string key=NativeStores160.KeyOf("Epic",data.app);
            if(key.Length==0||installed.Any(x=>x!=null&&x.id==key))continue;
            installed.Add(new Entry(key,data.title,"Epic","","",()=>StartLegendary(data)){
                root=Path.Combine(data.parent,data.app),token=data.app});
        }catch{}
    }
    static string StartLegendary(Plan data){
        var receipt=Inspect(data.app,true);
        if(!ValidCopy(receipt)||!CI.Equals(data.parent,receipt.parent))return "Legendary no confirmó la ubicación del juego.";
        using(var hold=Verified()){
            if(hold==null)return "Comprueba la instalación de Legendary.";
            using(var p=Process.Start(Startup("launch "+data.app)))return p!=null?"":"Legendary no pudo iniciar el juego.";
        }
    }
    static string Command(Plan plan,string parent){
        if(plan==null||!Id(plan.app)||!Measure(plan.size)||!Measure(plan.bytes)||String.IsNullOrEmpty(parent)||
            !Destination(parent,plan.app,Path.Combine(parent,plan.app)))return null;
        return "-y install "+plan.app+" --base-path \""+parent+"\" --game-folder "+plan.app+" --skip-dlcs --skip-sdl";
    }
    static string RunEpic(Entry game,Plan selected,string parent,Transfer job){
        if(selected==null||selected.app!=game.token||!NativeStores160.CurrentEpic161(game))return "Actualiza la biblioteca de Epic.";
        var current=Inspect(game.token,selected.installed);
        if(current==null||current.app!=selected.app||current.title!=selected.title||current.size!=selected.size||
            current.bytes!=selected.bytes||current.installed!=selected.installed)
            return "La edición o el tamaño ha cambiado. Revisa la ficha de Epic.";
        if(!current.installed){
            string command=Command(current,parent);
            if(command==null||!Ready(parent,current.app,current.size))return "Revisa el espacio libre y elige una carpeta nueva.";
            Directory.CreateDirectory(parent);
            if(!Ready(parent,current.app,current.size))return "El destino ha cambiado. Comprueba la carpeta.";
            string outcome;
            try{outcome=Run(command,job);}finally{job.Dispose();}
            if(job.cancelled)return "Descarga cancelada. Se conservaron los archivos parciales.";
            if(outcome==null)return "Legendary no completó la descarga. Revisa tu sesión y la carpeta.";
            current=Inspect(game.token,true);
        }
        if(!ValidCopy(current)||!CI.Equals(parent,current.parent)||!Register(current))
            return "No se confirmó la instalación. Revisa la ubicación en Epic.";
        job.percent=100;
        return "";
    }
}
