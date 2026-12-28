using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

internal static class Releases80 {
    internal const string Current="16.0";
    public sealed class Part {
        public string name {get;set;}
        public string sha256 {get;set;}
        public long size {get;set;}
    }
    public sealed class Release {
        public string version {get;set;}
        public string branch {get;set;}
        public Part core {get;set;}
        public Part[] files {get;set;}
    }
    public sealed class Channel {
        public Release current {get;set;}
        public Release previous {get;set;}
        public Release stable {get;set;}
        public string channel {get;set;}
    }
    const string Repo="https://raw.githubusercontent.com/anndreloopez012/luma-rgb/";
    internal static bool Valid(Release r){
        if(r==null||!LumaSetup115.Registration.ValidLabel152(r.version)||
#if LUMA_PARITY
           !Regex.IsMatch(r.branch??"",@"\Adist/luma-"+Regex.Escape(r.version)+@"-native-[0-9]+\z")||
#else
           !Regex.IsMatch(r.branch??"",@"\Adist/luma-"+Regex.Escape(r.version)+@"-playnite-[0-9]+\.[0-9]+\.[0-9]+\z")||
#endif
           r.files==null||r.files.Length<1||r.files.Length>12)return false;
        if(r.core!=null&&(r.core.name!="Luma.exe"||r.core.size<1||r.core.size>32000000||
           !Regex.IsMatch(r.core.sha256??"",@"\A[0-9A-Fa-f]{64}\z")))return false;
        for(int i=0;i<r.files.Length;i++){
            var f=r.files[i];
            if(f==null||f.name!="Luma-Bundle-"+r.version.Replace(".","")+(i==0?".exe":"-"+i+".bin")||
                f.size<1||f.size>64000000||!Regex.IsMatch(f.sha256??"",@"\A[0-9A-Fa-f]{64}\z"))return false;
        }
        return true;
    }
    static void Download(string url,Stream output,long limit){
        // Framework csc targets can otherwise negotiate obsolete defaults on Windows.
        // Keep Windows certificate and host validation and use TLS 1.2 for GitHub.
        ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
        var req=(HttpWebRequest)WebRequest.Create(url);req.AllowAutoRedirect=false;
        req.Timeout=req.ReadWriteTimeout=30000;req.UserAgent="Luma-Desktop/"+Current;
        using(var reply=(HttpWebResponse)req.GetResponse()){
            if(reply.StatusCode!=HttpStatusCode.OK||reply.ContentLength>limit)throw new IOException();
            using(var src=reply.GetResponseStream()){
                var buffer=new byte[65536];int count;long received=0;
                while((count=src.Read(buffer,0,buffer.Length))>0){
                    if((received+=count)>limit)throw new InvalidDataException();
                    output.Write(buffer,0,count);
                }
            }
        }
    }
    internal static Channel Query(){
        using(var s=new MemoryStream()){
#if LUMA_PARITY
            try{Download(Repo+"main/updates/windows-native.json",s,16000);}
            catch(WebException ex){
                var reply=ex.Response as HttpWebResponse;
                if(reply==null||reply.StatusCode!=HttpStatusCode.NotFound)throw;
                reply.Dispose();
                return null; // No native channel yet. Never fall back to the classic installer.
            }
#else
            Download(Repo+"main/updates/windows.json",s,16000);
#endif
            var ch=new JavaScriptSerializer().Deserialize<Channel>(System.Text.Encoding.UTF8.GetString(s.ToArray()));
            if(ch==null||!Valid(ch.current)||(ch.channel!=null&&ch.channel!="trial"&&ch.channel!="stable")||
                (ch.stable!=null&&!Valid(ch.stable))||(ch.channel=="trial"&&ch.current.core!=null)||
                (ch.previous!=null&&(!Valid(ch.previous)||
                new Version(ch.previous.version)>=new Version(ch.current.version))))throw new InvalidDataException();
            return ch;
        }
    }
    internal static bool Verify(Part part,Stream stream){
        if(part.size!=stream.Length)return false;
        using(var sha=SHA256.Create())return String.Equals(BitConverter.ToString(sha.ComputeHash(stream)).Replace("-",""),part.sha256,StringComparison.OrdinalIgnoreCase);
    }
    static void SafeFolder119(string path){
        for(string p=Path.GetFullPath(path);!String.IsNullOrEmpty(p);p=Path.GetDirectoryName(p))
            if(Directory.Exists(p)&&(File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException();
    }
    internal static string Fetch119(Release r,string root,bool core,Action<string,Stream,long> fetch){
        if(!Valid(r)||core&&(r.core==null||new Version(r.version)<=new Version(Current)))throw new InvalidDataException();
        string id=Guid.NewGuid().ToString("N");
        string dir=Path.Combine(root,core?id:r.version+"-"+id);
        var parts=core?new[]{r.core}:r.files;
        SafeFolder119(root);
        if(Directory.Exists(dir))throw new IOException();
        Directory.CreateDirectory(dir);
        try{
            SafeFolder119(dir);
            foreach(var part in parts){
                var path=Path.Combine(dir,part.name+".partial");
                using(var s=new FileStream(path,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None)){
                    fetch(Repo+r.branch+"/"+part.name,s,part.size);
                    s.Position=0;if(!Verify(part,s))throw new InvalidDataException();
                }
            }
            // Publish the .exe last. Never offer an incomplete set for installation.
            foreach(var part in parts.Reverse()){
                string path=Path.Combine(dir,part.name);
                File.Move(path+".partial",path);
            }
            return core?id:dir;
        }catch{
            // Only this attempt's allowlisted filenames. Keep other versions intact.
            try{
                SafeFolder119(dir);
                foreach(var part in parts){
                    string path=Path.Combine(dir,part.name);
                    File.Delete(path);
                    File.Delete(path+".partial");
                }
                Directory.Delete(dir);
            }catch(IOException){}catch(UnauthorizedAccessException){}catch(InvalidDataException){}
            throw;
        }
    }
    internal static string PrepareCore(Release r,string root){
        return Fetch119(r,root,true,Download);
    }
    internal static string Stage(Release r){
        return Fetch119(r,Path.Combine(Core100.Root,"Updates"),false,Download);
    }
}
partial class Luz {
    bool checking80;
    bool auto80 {get{return Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\LumaPC","CheckUpdates80",0))==1;}}
    bool automatic100 {get{return Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\LumaPC","InstallSigned100",0))==1;}}
    void ToggleAuto100(){
        if(!automatic100&&MessageBox.Show("Buscar y aplicar versiones firmadas del panel y del Hub en segundo plano. Se comprobará la identidad del editor y se guardará una copia. Las versiones de prueba solo mostrarán un aviso. ¿Activar?","Luma · Actualización",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
        using(var reg=Registry.CurrentUser.CreateSubKey(key)){
            if(!automatic100)reg.SetValue("CheckUpdates80",1);
            reg.SetValue("InstallSigned100",automatic100?0:1);
        }
        Render();
    }
    bool CanApply100(){
        return !stop&&!IsDisposed&&auto80&&automatic100&&!Visible&&!playing&&
#if LUMA_PARITY
            !HasNative159&&
#else
            !Running80("Playnite.FullscreenApp")&&!Running80("Playnite.DesktopApp")&&
#endif
            String.Equals(Application.ExecutablePath,Core100.App,StringComparison.OrdinalIgnoreCase);
    }
    void ToggleUpdates80(){
        using(var reg=Registry.CurrentUser.CreateSubKey(key)){if(auto80)reg.SetValue("InstallSigned100",0);reg.SetValue("CheckUpdates80",auto80?0:1);}
        Render();
    }
    async void Updates80(bool previous,bool background){
        if(checking80||stop)return;
        checking80=true;Render();
        try{
            if(background){await Task.Delay(30000);if(stop||!auto80)return;}
            var ch=await Task.Run(()=>Releases80.Query());
            if(stop||IsDisposed)return;
            if(ch==null){
                if(!background)MessageBox.Show("Todavía no hay paquetes publicados para la biblioteca nativa.","Luma · Actualizaciones");
                return;
            }
            var release=previous?ch.previous:ch.current;
            // A signed installation only follows verified stable releases.
            if(!previous&&ch.channel=="trial"&&await Task.Run(()=>Core100.SignedInstallation119())){
                if(stop||IsDisposed)return;
                release=ch.stable;
                if(release==null){
                    if(!background)MessageBox.Show("No hay novedades del canal estable.","Luma · Actualizaciones");
                    return;
                }
            }
            if(release==null)throw new InvalidDataException();
            if(!previous&&new Version(release.version)<=new Version(Releases80.Current)){
                if(!background)MessageBox.Show("Tu versión está al día.","Luma "+Releases80.Current);
                return;
            }
            if(background){
                if(!auto80)return;
                if(release.core!=null&&CanApply100()&&File.Exists(Core100.Worker)&&System.Diagnostics.FileVersionInfo.GetVersionInfo(Core100.Worker).ProductName=="Luma Hub"&&
                   await Task.Run(()=>Core100.SignedInstallation119())&&CanApply100()){
                    string id=await Task.Run(()=>Releases80.PrepareCore(release,Core100.Area));
                    string file=Path.Combine(Core100.Area,id,"Luma.exe");
                    bool trusted=await Task.Run(()=>Core100.SamePublisher(file,release.core.sha256,release.version));
                    if(!trusted||!CanApply100()){
                        try{File.Delete(file);Directory.Delete(Path.GetDirectoryName(file));}catch(IOException){}catch(UnauthorizedAccessException){}
                        if(!trusted)throw new InvalidDataException();
                    }else{
                        Snapshot80();
                        var args=System.Diagnostics.Process.GetCurrentProcess().Id+" "+id+" "+release.core.sha256+" "+release.version;
                        using(var worker=System.Diagnostics.Process.Start(Core100.Start(Core100.Worker,args))){
                            if(worker==null)throw new InvalidDataException();
                            quit=true;Close();return;
                        }
                    }
                }
                if(stop||IsDisposed)return;
                tray.ShowBalloonTip(7000,"Luma "+release.version+" disponible","Revisa el instalador completo en Menú → Sistema → Mantenimiento.",ToolTipIcon.Info);return;
            }
            if(previous&&new Version(release.version)>=new Version(Releases80.Current)){
                MessageBox.Show("El canal no ofrece una edición anterior a la que usas.","Luma · Actualizaciones");return;
            }
            string prompt=previous?"Preparar la versión anterior ":"Descargar la versión ";
            if(MessageBox.Show(prompt+release.version+" y guardar una copia de tus ajustes, perfiles de audio y juego y Deck. Esta edición de prueba no tiene firma de editor. Luma comprobará cada archivo y abrirá la carpeta. Para instalar, ejecuta el EXE sin separarlo de los archivos de datos. ¿Continuar?","Luma · Actualizaciones",MessageBoxButtons.YesNo,MessageBoxIcon.Information)!=DialogResult.Yes)return;
            Snapshot80();
            var folder=await Task.Run(()=>Releases80.Stage(release));
            if(!stop&&!IsDisposed)System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(folder){UseShellExecute=true});
        }catch{if(background&&!stop&&automatic100)tray.ShowBalloonTip(6000,"Actualización pendiente","No se pudo confirmar la actualización. Luma conserva la versión anterior.",ToolTipIcon.Warning);if(!background&&!stop)MessageBox.Show("No se pudo verificar el paquete o preparar la copia. Tu instalación sigue intacta.","Luma");}
        finally{checking80=false;if(!stop&&!IsDisposed)Render();}
    }
}
