using System;
using System.IO;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Playnite.SDK.Models;
using Newtonsoft.Json.Linq;

public sealed partial class LumaCollections {
    // Only use a verified, explicitly installed backend. No browser cookies,
    // personal keys, sign-in responses, tokens or client log files are read.
    internal sealed class EpicTransfer {
        internal const string Digest="6BE77857DC0A6DD33EA7442CE8B5291944EC6DA53757F81CA95B57CE794BAF5B";
        internal static string Tool { get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            @"LumaConsole\Tools\Legendary\legendary-0.21.1.exe");} }
        internal static bool Verified(){
            try{
                var file=new FileInfo(Tool);
                if(!file.Exists||file.Length!=17654404||(file.Attributes&FileAttributes.ReparsePoint)!=0)return false;
                using(var sha=SHA256.Create())using(var stream=file.OpenRead())
                    return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","")==Digest;
            }catch{return false;}
        }
        internal static bool SafeId(string id){
            return ShopPattern(id,"[A-Za-z0-9][A-Za-z0-9_-]{0,127}")&&
                !Regex.IsMatch(id,@"^(nul|aux|prn|con|com[0-9]|lpt[0-9])$",RegexOptions.IgnoreCase);
        }
        internal string Id,Title,Parent;
        internal long Size,Transfer;
        internal volatile int Percent=-1;
        internal volatile string Message;
        internal volatile bool Done;
        internal bool Installed;
        internal static EpicTransfer Parse(JObject root,string id){
            if(!SafeId(id)||root==null||ShopText(root,"game.app_name")!=id||ShopText(root,"manifest.app_name")!=id||
               !false.Equals((bool?)root.SelectToken("game.is_dlc"))||DealFlag(root,"manifest.is_preloaded"))return null;
            var size=ShopNum(root,"manifest.disk_size");var bytes=ShopNum(root,"manifest.download_size");
            if(size<=0||size>2000000000000m||bytes<=0||bytes>2000000000000m)return null;
            var title=ShopText(root,"game.title").Trim();
            if(String.IsNullOrEmpty(title)||title.Length>250)return null;
            var plan=new EpicTransfer{Id=id,Size=(long)size,Transfer=(long)bytes,Title=title};
            string existing=ShopText(root,"install.install_path");
            if(existing!=""){
                var parent=Directory.GetParent(existing);
                if(parent==null||!SafeTarget(parent.FullName,id,existing)||!Destinations.Clean(existing)||!Directory.Exists(existing))return null;
                plan.Installed=true;plan.Parent=parent.FullName;
            }
            return plan;
        }
        internal static bool SafeTarget(string parent,string id,string child) {
            if(!SafeId(id)||String.IsNullOrEmpty(parent)||parent.Length<4||String.IsNullOrEmpty(child)||
                child.Length>240||!Destinations.Allowed(parent,parent.Substring(0,2)))return false;
            return String.Equals(Path.Combine(parent,id),child.TrimEnd('\\'),StringComparison.OrdinalIgnoreCase);
        }
        internal static bool Enough(long free,long bytes){return bytes>0&&free>=bytes&&free-bytes>=1073741824L;}
        internal static bool CanStart(string parent,string id,long bytes) {
            try{
                string dest=Path.Combine(parent,id);
                return SafeTarget(parent,id,dest)&&Destinations.Clean(dest)&&!Directory.Exists(dest)&&!File.Exists(dest)&&
                    Enough(new DriveInfo(Path.GetPathRoot(parent)).AvailableFreeSpace,bytes);
            }catch{return false;}
        }
        internal static int Progress(string line){
            var m=Regex.Match(line??"",@"\bProgress:\s*([0-9]{1,3})(?:[.,][0-9]+)?%");
            return m.Success?Math.Min(99,int.Parse(m.Groups[1].Value,CultureInfo.InvariantCulture)):-1;
        }
        // Only extract the numeric progress value. Never persist process output.
        static JObject Run(string args,EpicTransfer download){
            if(!Verified())return null;
            using(var p=new Process()){
                p.StartInfo=new ProcessStartInfo(Tool,args){WorkingDirectory=Path.GetDirectoryName(Tool),CreateNoWindow=true,
                    StandardOutputEncoding=Encoding.UTF8,UseShellExecute=false,RedirectStandardInput=true,
                    RedirectStandardOutput=true,RedirectStandardError=true};
                p.StartInfo.EnvironmentVariables["PYTHONIOENCODING"]="utf-8";
                var output=new StringBuilder();
                p.ErrorDataReceived+=(s,e)=>{if(download!=null&&e.Data!=null){int pc=Progress(e.Data);if(pc>=0)download.Percent=pc;}};
                p.OutputDataReceived+=(s,e)=>{if(download==null&&e.Data!=null&&output.Length<4*1024*1024)output.AppendLine(e.Data);};
                p.Start();p.StandardInput.Close();p.BeginErrorReadLine();p.BeginOutputReadLine();
                if(download==null&&!p.WaitForExit(45000)){try{p.Kill();}catch{}return null;}
                p.WaitForExit();
                if(p.ExitCode!=0)return null;
                return download!=null?new JObject():ShopJson(output.ToString());
            }
        }
        internal static EpicTransfer Check(string id,bool offline){
            try{return SafeId(id)?Parse(Run("info "+id+" --json"+(offline?" --offline":""),null),id):null;}
            catch{return null;}
        }
        internal void Download(){
            try{
                if(!CanStart(Parent,Id,Size))return;
                Directory.CreateDirectory(Parent);
                if(!CanStart(Parent,Id,Size))return;
                Message="Descargando el juego base";
                if(Run("-y install "+Id+" --base-path \""+Parent+"\" --game-folder "+Id+" --skip-dlcs --skip-sdl",this)==null)return;
                var receipt=Check(Id,true);
                Installed=receipt!=null&&receipt.Installed&&receipt.Parent==Parent;
                if(Installed)Percent=100;
            }catch{Installed=false;}
            finally{
                Message=Installed?"Archivos verificados":"No se verificó la instalación. Comprueba el espacio, la cuenta y la carpeta de destino.";
                Done=true;
            }
        }
    }
    EpicTransfer epicJob;
    void RegisterEpic(Guid key,EpicTransfer plan){
        if(!running||!plan.Installed)return;
        var g=api.Database.Games.Get(key);
        if(g==null||g.GameId!=plan.Id||InstallPointer.Client(g.PluginId)!="Epic"||g.IsInstalled||g.IsRunning)return;
        var path=Path.Combine(plan.Parent,plan.Id);
        if(!EpicTransfer.SafeTarget(plan.Parent,plan.Id,path)||!Destinations.Clean(path)||!Directory.Exists(path))return;
        if(g.GameActions==null)g.GameActions=new ObservableCollection<GameAction>();
        if(!g.GameActions.Any(a=>a.Path==EpicTransfer.Tool&&a.Arguments=="launch "+plan.Id))
            g.GameActions.Add(new GameAction{Type=GameActionType.File,Name="Epic · Luma",Path=EpicTransfer.Tool,
                Arguments="launch "+plan.Id,WorkingDir=Path.GetDirectoryName(EpicTransfer.Tool),IsPlayAction=true,
                TrackingMode=TrackingMode.Directory,TrackingPath=path});
        g.InstallDirectory=path;g.OverrideInstallState=true;g.IsInstalled=true;
        api.Database.Games.Update(g);
    }
    async void StartEpic(Guid key,EpicTransfer plan){
        if(epicJob!=null&&!epicJob.Done)return;
        epicJob=plan;Queue70();plan.Message="Preparando la descarga";
        try{await Task.Run(()=>plan.Download());RegisterEpic(key,plan);}
        catch(Exception ex){logger.Warn("Luma · revisión de Epic "+ex.GetType().Name);}
        finally{Queue70();}
    }
    internal sealed partial class GameCenter {
        EpicTransfer epic;
        int epicDrive,epicFolderRequest;
        string epicPath,epicStatus,browseFolder;
        string[] epicLibraries=new string[0];
        bool EpicReady {get{return epic!=null&&owner.epicJob!=epic&&!epic.Installed&&storage.Length>0;}}
        void DescribeLegendary(){
            if(tab!=6)return;
            if(EpicReady){
                var d=storage[epicDrive];
                bool fits=EpicTransfer.Enough(d.Free,epic.Size);
                Info("EPIC   /   "+d.Letter,InstallBackend.Size(epic.Size),"Espacio necesario para el juego base.");
                InstallMeter(d.Percent);
                Note(InstallBackend.Size(d.Free)+" libres de "+InstallBackend.Size(d.Total));
                Note("Descarga   ·   "+InstallBackend.Size(epic.Transfer));
                Hint62=browseFolder!=null?cancelKey+"   Cancelar y conservar la ruta anterior":!fits?"Elige otra unidad. Se reserva 1 GiB para archivos temporales.":
                    "← →    Cambiar disco      ·      "+acceptKey+"    Elegir      ·      "+cancelKey+"    Volver";
            }else if(epic!=null){
                bool job=owner.epicJob==epic;
                Info("EPIC   /   PC",epic.Installed?"Instalado":job?(epic.Done?"Sin completar":"Descargando"):"Sin disco",
                    job?epic.Message??"Preparando la descarga":epic.Installed?"Ya existe una copia de este juego.":"No se detectaron unidades fijas.");
                if(job&&epic.Percent>=0)InstallMeter(epic.Percent);
                Hint62=cancelKey+"    Volver a la biblioteca";
            }else{
                Info("EPIC   /   PC","Juego base",epicStatus??"Buscando la edición para Windows…");
                Hint62="Legendary    ·    Cuenta de Epic Games";
            }
        }
        bool BackFromLegendary(){
            if(browseFolder==null)return false;
            ++epicFolderRequest;browseFolder=null;DrawEpic(1);return true;
        }
        bool ChangeDisk(int by){
            if(tab!=6||InstallClient!="Epic"||browseFolder!=null||!EpicReady||cursor!=0)return false;
            if(storage.Length>1){
                epicDrive=(epicDrive+by+storage.Length)%storage.Length;
                epicPath=Destinations.Recommended(storage[epicDrive].Letter,epicLibraries);
                DrawEpic();
            }else Select(1);
            return true;
        }
        async void BrowseDisk(string folder){
            var request=++epicFolderRequest;
            var page=version;
            var token=pending.Token;
            browseFolder=folder;
            string disk=storage[epicDrive].Letter;
            ClearList("Cambiar carpeta",disk);
            Hint62="Leyendo carpetas…";
            try{
                var entries=await Task.Run(()=>Destinations.Children(folder,disk),token);
                if(!SameInstall(page)||request!=epicFolderRequest)return;
                DrawFolders(folder,entries);
            }catch(OperationCanceledException){}catch{if(SameInstall(page)&&request==epicFolderRequest)BackFromLegendary();}
        }
        void DrawFolders(string folder,string[] entries){
            string disk=storage[epicDrive].Letter;
            string recommended=Destinations.Recommended(disk,epicLibraries);
            ClearList("Cambiar carpeta",disk);
            if(Destinations.Allowed(folder,disk))
                Item("\uE73E","Usar esta carpeta",Path.Combine(folder,epic.Id),"Elegir",()=>{epicPath=folder;BackFromLegendary();});
            if(folder.Length>3){
                string up=Path.GetDirectoryName(folder);
                if(!Destinations.Allowed(up,disk)&&!String.Equals(up,Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),StringComparison.OrdinalIgnoreCase))up=disk+@"\";
                Item("\uE74A","Subir un nivel",up,"Abrir",()=>BrowseDisk(up),Blue);
            }
            Item("\uE8DE","Ruta sugerida",recommended,"Restablecer",()=>{epicPath=recommended;BackFromLegendary();},Blue);
            foreach(string path in entries){
                string p=path;
                Item("\uE8B7",Path.GetFileName(p),null,"Abrir",()=>BrowseDisk(p),Blue);
            }
            Select(0);
        }
        void DrawEpic(int at=0){
            ClearList("Instalar","Epic Games");
            if(epic==null){
                if(File.Exists(EpicTransfer.Tool)&&EpicTransfer.SafeId(game.GameId)){
                    Item("\uE77B","Vincular Epic","Abre la autenticación de Legendary. Después vuelve a comprobar el juego.","Cuenta",delegate{
                        if(!EpicTransfer.Verified()){Hint62="Comprueba la instalación de Legendary.";return;}
                        Process.Start(new ProcessStartInfo(EpicTransfer.Tool,"auth"){UseShellExecute=true,WorkingDirectory=Path.GetDirectoryName(EpicTransfer.Tool)});
                    },Gold);
                    Item("\uE72C","Volver a comprobar",null,"Actualizar",()=>Load(6));
                }
                if(EpicTransfer.SafeId(game.GameId)&&(owner.epicJob==null||owner.epicJob.Done))NativeAction();
            }else if(owner.epicJob==epic){
                if(epic.Done&&!epic.Installed)Item("\uE72C","Reintentar","Se conservarán los archivos existentes.","Actualizar",()=>{owner.epicJob=null;Load(6);});
                else Item("\uE72B","Volver a la biblioteca",epic.Done?null:"La descarga continuará en segundo plano.",cancelKey,Close,Blue);
            }else if(epic.Installed){
                Item("\uE73E","Registrar en la biblioteca","Se reconoce la instalación de Luma.","Añadir",()=>{owner.RegisterEpic(game.Id,epic);Close();});
            }else if(EpicReady){
                var d=storage[epicDrive];
                bool known=epicLibraries.Contains(epicPath,StringComparer.OrdinalIgnoreCase);
                Item("\uEDA2","Disco   "+d.Letter,InstallBackend.Size(d.Free)+" disponibles",storage.Length>1?"←   "+(epicDrive+1)+" / "+storage.Length+"   →":"Local",()=>ChangeDisk(1));
                Item("\uE8B7",known?"Biblioteca de Epic":epicPath==Destinations.Recommended(d.Letter,epicLibraries)?"Carpeta sugerida":"Carpeta personalizada",
                    Path.Combine(epicPath,epic.Id),"Cambiar",()=>BrowseDisk(d.Letter+@"\"),Blue);
                if(EpicTransfer.Enough(d.Free,epic.Size))Item("\uE896","Instalar",epic.Title,InstallBackend.Size(epic.Transfer),SubmitEpic);
            }
            if(actions.Count==0)Item("\uE72C","Volver a comprobar",null,"Actualizar",()=>Load(6));
            Select(at);
        }
        void SubmitEpic(){
            if(!EpicReady||!CurrentInstall()||game.GameId!=epic.Id||owner.epicJob!=null&&!owner.epicJob.Done)return;
            if(!Destinations.Usable(epicPath,storage[epicDrive].Letter)||!EpicTransfer.CanStart(epicPath,epic.Id,epic.Size)){
                Hint62="Comprueba la ruta y el espacio. La carpeta del juego debe ser nueva.";return;
            }
            epic.Parent=epicPath;owner.StartEpic(game.Id,epic);LegendaryPage();
        }
        async void LegendaryPage(){
            int request=version;var token=pending.Token;
            ++epicFolderRequest;browseFolder=null;epicPath=null;epic=null;
            var job=owner.epicJob;
            try{
                if(job!=null&&job.Id==game.GameId){
                    epic=job;DrawEpic();
                    while(!job.Done&&SameInstall(request)){
                        await Task.Delay(750,token);
                        if(SameInstall(request))DescribeLegendary();
                    }
                    if(SameInstall(request))DrawEpic();
                    return;
                }
                epicStatus=null;
                ClearList("Instalar","Epic Games");DescribeLegendary();
                string id=game.GameId;
                if(owner.api==null||!File.Exists(EpicTransfer.Tool))epicStatus="Para elegir disco desde Playnite instala Legendary 0.21.1 con Luma.";
                else if(!EpicTransfer.SafeId(id))epicStatus="La biblioteca no identifica esta edición de Epic.";
                else if(job!=null&&!job.Done)epicStatus="Hay otra descarga de Epic en curso.";
                else{
                    var result=await Task.Run(()=>EpicTransfer.Check(id,false),token);
                    if(!SameInstall(request))return;
                    if(result==null)epicStatus="No se pudo verificar este título. Comprueba tu sesión o continúa en Epic.";
                    else{
                        var local=await Task.Run(()=>new{Disks=InstallBackend.Drives(),Paths=Destinations.EpicLibraries()},token);
                        if(!SameInstall(request))return;
                        epic=result;storage=local.Disks;epicLibraries=local.Paths;
                        if(EpicReady){
                            var preferred=storage.OrderByDescending(d=>EpicTransfer.Enough(d.Free,epic.Size))
                                .ThenByDescending(d=>epicLibraries.Any(p=>Destinations.Allowed(p,d.Letter))).First();
                            epicDrive=Array.IndexOf(storage,preferred);
                            epicPath=Destinations.Recommended(preferred.Letter,epicLibraries);
                        }
                    }
                }
                DrawEpic();
            }catch(OperationCanceledException){}catch(Exception ex){if(SameInstall(request))Error(ex);}
        }
    }
}
