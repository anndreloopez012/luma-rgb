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
                if(parent==null||!Directory.Exists(existing)||!SafeTarget(parent.FullName,id,existing))return null;
                plan.Installed=true;plan.Parent=parent.FullName;
            }
            return plan;
        }
        internal static bool SafeTarget(string parent,string id,string child) {
            if(!SafeId(id)||!Path.IsPathRooted(parent)||parent.Length<4||parent[1]!=':'||parent.Contains(".."))return false;
            string local=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),@"LumaGames\Epic");
            string root=Path.Combine(Path.GetPathRoot(parent),@"LumaGames\Epic");
            if(!String.Equals(parent,local,StringComparison.OrdinalIgnoreCase)&&!String.Equals(parent,root,StringComparison.OrdinalIgnoreCase))return false;
            return String.Equals(Path.Combine(parent,id),child.TrimEnd('\\'),StringComparison.OrdinalIgnoreCase);
        }
        static bool CleanTarget(string dest){
            for(var dir=new DirectoryInfo(dest);dir!=null;dir=dir.Parent)
                if(dir.Exists&&(dir.Attributes&FileAttributes.ReparsePoint)!=0)return false;
            return true;
        }
        internal static IEnumerable<string> Locations(long bytes){
            foreach(var drive in DriveInfo.GetDrives()){
                string path=null;
                try{
                    if(drive.DriveType!=DriveType.Fixed||!drive.IsReady||drive.AvailableFreeSpace<bytes+1073741824L)continue;
                    var home=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                    path=Path.Combine(drive.Name==Path.GetPathRoot(home)?home:drive.Name,@"LumaGames\Epic");
                }catch{continue;}
                if(path!=null)yield return path;
            }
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
                string dest=Path.Combine(Parent,Id);
                if(!SafeTarget(Parent,Id,dest)||!CleanTarget(dest)||Directory.Exists(dest)||File.Exists(dest)||
                   !Locations(Size).Contains(Parent))return;
                Directory.CreateDirectory(Parent);
                if(!CleanTarget(Parent))return;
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
        if(!Directory.Exists(path)||!EpicTransfer.SafeTarget(plan.Parent,plan.Id,path))return;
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
        epicJob=plan;plan.Message="Preparando la descarga";
        try{await Task.Run(()=>plan.Download());RegisterEpic(key,plan);}
        catch(Exception ex){logger.Warn("Luma · revisión de Epic "+ex.GetType().Name);}
    }
    internal sealed partial class GameCenter {
        EpicTransfer epic;
        bool chooseEpic;
        string epicPath,epicStatus;
        void DescribeLegendary(){
            if(tab!=6)return;
            if(epic!=null){
                var downloading=owner.epicJob==epic;
                Info("EPIC   /   PC",downloading?(epic.Done?(epic.Installed?"Instalado":"En pausa"):"Descargando"):epic.Installed?"Detectado":"Juego base",epic.Title);
                if(downloading){
                    if(epic.Percent>=0)InstallMeter(epic.Percent);
                    Note(epic.Message??"Preparando");
                }else{
                    Note("Descarga    "+(epic.Transfer/1073741824d).ToString("0.00")+" GiB");
                    Note("En disco    "+(epic.Size/1073741824d).ToString("0.00")+" GiB");
                    if(epicPath!=null)Note(epicPath);
                }
            }else Info("EPIC   /   PC","Instalación",epicStatus??"Buscando la edición para Windows…");
            hint.Text="Legendary    ·    Solo juegos de tu cuenta. Sin compras ni complementos.";
        }
        bool BackFromLegendary(){
            if(epicPath!=null){epicPath=null;DrawEpic();return true;}
            if(chooseEpic){chooseEpic=false;DrawEpic();return true;}
            return false;
        }
        void DrawEpic(){
            ClearList("Instalación","Epic");
            if(epic==null){
                Item("\uE72C","Comprobar disponibilidad","Consultar el juego con Legendary.","Actualizar",()=>Load(6));
                if(File.Exists(EpicTransfer.Tool))Item("\uE77B","Vincular Epic a Legendary","Una vez en el navegador. Después pulsa Actualizar.","Inicio de sesión",delegate{
                    if(!EpicTransfer.Verified()){hint.Text="Comprueba la instalación de Legendary.";return;}
                    Process.Start(new ProcessStartInfo(EpicTransfer.Tool,"auth"){UseShellExecute=true,WorkingDirectory=Path.GetDirectoryName(EpicTransfer.Tool)});
                },Gold);
            }else if(owner.epicJob==epic){
                if(epic.Done&&!epic.Installed)Item("\uE72C","Comprobar de nuevo","No se sobrescribirá la carpeta anterior.","Actualizar",()=>{owner.epicJob=null;Load(6);});
            }else if(epic.Installed){
                Item("\uE73E","Registrar en la biblioteca","Se reconoce la instalación de Luma.","Añadir",()=>{owner.RegisterEpic(game.Id,epic);Close();});
            }else if(epicPath!=null){
                Item("\uE72B","Cancelar","Volver a unidades.",cancelKey,()=>BackFromLegendary(),Blue);
                Item("\uE896","Instalar el juego base","Solo archivos requeridos. Puede necesitar componentes adicionales al jugar.","Confirmar",delegate{
                    if(owner.epicJob!=null&&!owner.epicJob.Done){hint.Text="Hay otra descarga activa.";return;}
                    epic.Parent=epicPath;owner.StartEpic(game.Id,epic);LegendaryPage();
                });
            }else if(chooseEpic){
                var options=EpicTransfer.Locations(epic.Size).ToList();
                if(options.Count==0)Item("\uEDA2","Espacio insuficiente","Comprueba las unidades disponibles.","Volver",()=>BackFromLegendary());
                foreach(string folder in options){var here=folder;Item("\uEDA2","Unidad "+here.Substring(0,2),here,"Elegir",()=>{epicPath=here;DrawEpic();});}
            }else Item("\uE896","Elegir ubicación","Consulta el espacio y confirma antes de descargar.","Unidades",()=>{chooseEpic=true;DrawEpic();});
            Item("\uE72B","Volver","Cerrar el panel. Las descargas en curso continúan.",cancelKey,Close,Blue);
            Select(0);
        }
        async void LegendaryPage(){
            int request=version;var token=pending.Token;
            chooseEpic=false;epicPath=null;epic=null;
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
                ClearList("Disponibilidad","Epic");DescribeLegendary();
                string id=game.GameId;
                if(owner.api==null||!File.Exists(EpicTransfer.Tool))epicStatus="Para este juego se necesita Legendary 0.21.1 para Windows x64.";
                else if(!EpicTransfer.SafeId(id))epicStatus="La biblioteca no identifica esta edición de Epic.";
                else if(job!=null&&!job.Done)epicStatus="Hay otra descarga de Epic en curso.";
                else{
                    epic=await Task.Run(()=>EpicTransfer.Check(id,false),token);
                    if(!SameInstall(request))return;
                    if(epic==null)epicStatus="No se confirmó una descarga para esta cuenta. Revisa la vinculación o la edición del juego.";
                }
                DrawEpic();
            }catch(OperationCanceledException){}catch(Exception ex){if(SameInstall(request))Error(ex);}
        }
    }
}
