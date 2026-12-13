using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using Newtonsoft.Json.Linq;
using Playnite.SDK.Models;

public sealed partial class LumaCollections {
    // Fixed providers only. No shell, Store URIs, account material, game-name
    // searches, implicit agreement flags or generic installer fallback.
    internal static class InstallBackend {
        internal sealed class Status {
            internal string Title, Detail;
            internal int Percent=-1;
            internal Status(string title,string detail){Title=title;Detail=detail;}
        }
        internal static string Size(long bytes) {
            return bytes>=1073741824 ? (bytes/1073741824d).ToString("0.0")+" GiB" :
                bytes>=1048576 ? (bytes/1048576d).ToString("0.0")+" MiB" : (bytes/1024d).ToString("0")+" KiB";
        }
        internal sealed class Disk {
            internal string Letter;
            internal long Free,Total;
            internal int Percent{get{return Total>0?(int)Math.Max(0,Math.Min(100,100d*Free/Total)):0;}}
            internal string Description{get{return Letter+"   ·   "+Size(Free)+" libres";}}
        }
        internal static Disk[] Drives(){
            var results=new List<Disk>();
            foreach(var d in DriveInfo.GetDrives().Take(26)){
                try{
                    if(d.DriveType==DriveType.Fixed&&d.IsReady)
                        results.Add(new Disk{Letter=d.Name.Substring(0,2),Free=d.AvailableFreeSpace,Total=d.TotalSize});
                }catch(Exception){}
            }
            return results.ToArray();
        }
        // Steam ACF is a read-only observation, never an installation recipe.
        static string LocalText(string dir,string file){
            if(!LocalArtFolder(dir))return "";
            var item=new FileInfo(Path.Combine(dir,file));
            if(!item.Exists||(item.Attributes&FileAttributes.ReparsePoint)!=0||item.Length>1024*1024)return "";
            using(var input=item.Open(FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
            using(var reader=new StreamReader(input,Encoding.UTF8)){
                char[] buffer=new char[Math.Min(1024*1024,(int)item.Length)];
                return new string(buffer,0,reader.ReadBlock(buffer,0,buffer.Length));
            }
        }
        static long Number(string text,string key){
            var m=Regex.Match(text,"(?m)^[ \\t]*\""+key+"\"[ \\t]+\"([0-9]{1,18})\"[ \\t]*\\r?$");
            long value;
            return m.Success&&Int64.TryParse(m.Groups[1].Value,out value)?value:-1;
        }
        internal static Status Manifest(string text,string app,string drive){
            if(!IsSteamApp(SteamLibraryId,app)||text==null||text.Length>1024*1024||
               !Regex.IsMatch(text,"\\A\\s*\"AppState\"\\s*\\{")||!text.TrimEnd().EndsWith("}")||
               Number(text,"appid").ToString()!=app)return null;
            long state=Number(text,"StateFlags");
            if(state<0)return null;
            if(state==4)return new Status("En el disco",drive+" · Steam registra este título como instalado. Actualiza la biblioteca de Playnite.");
            if(state==1)return null;
            long total=Number(text,"BytesToDownload"), done=Number(text,"BytesDownloaded");
            string label=(state&512)!=0?"En pausa":"Descarga";
            if(total>0&&done==total&&Number(text,"BytesToStage")>0){
                total=Number(text,"BytesToStage");done=Number(text,"BytesStaged");
                if((state&512)==0)label="Preparación";
            }
            if(total<=0||done<0||done>total)return new Status("Registro local",drive+" · Steam aún no informa de la cantidad de datos transferidos.");
            return new Status(label,drive+" · "+Size(done)+" de "+Size(total)+" según Steam."){Percent=(int)(100d*done/total)};
        }
        internal static Status LocalStatus(string client,string id){
            if(client=="Steam"&&IsSteamApp(SteamLibraryId,id)){
                var cache=SteamCachePath();
                if(!String.IsNullOrEmpty(cache)){
                    string first=Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(cache)),"steamapps");
                    string list=LocalText(first,"libraryfolders.vdf");
                    var folders=new HashSet<string>(StringComparer.OrdinalIgnoreCase){first};
                    foreach(Match m in Regex.Matches(list,"(?m)^[ \\t]*\"path\"[ \\t]+\"([A-Za-z]:[^\"\\r\\n]{1,245})\"[ \\t]*\\r?$")){
                        if(folders.Count>=24)break;
                        folders.Add(Path.Combine(m.Groups[1].Value.Replace(@"\\",@"\"),"steamapps"));
                    }
                    foreach(var dir in folders){
                        try{
                            var info=Manifest(LocalText(dir,"appmanifest_"+id+".acf"),id,dir.Substring(0,2));
                            if(info!=null)return info;
                        }catch(Exception){}
                    }
                }
                return new Status("Sin transferencia","No se detecta una descarga local para este juego.");
            }
            if(client=="GOG"&&ShopId(id)){
                foreach(var view in new[]{RegistryView.Registry32,RegistryView.Registry64}){
                    try{
                        using(var root=RegistryKey.OpenBaseKey(RegistryHive.LocalMachine,view))
                        using(var key=root.OpenSubKey(@"SOFTWARE\GOG.com\Games\"+id,false)){
                            if(key==null)continue;
                            var dir=key.GetValue("path",null,RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
                            if(!LocalArtFolder(dir))continue;
                            string info=Path.Combine(dir,"goggame-"+id+".info");
                            var exe=key.GetValue("exe",null,RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
                            if(Stream70.ApplicationFile(info)||!String.IsNullOrEmpty(exe)&&
                               String.Equals(Path.GetDirectoryName(exe),dir.TrimEnd('\\'),StringComparison.OrdinalIgnoreCase)&&Stream70.ApplicationFile(exe))
                                return new Status("En el disco",dir.Substring(0,2)+" · GOG registra una copia. Actualiza la biblioteca de Playnite.");
                        }
                    }catch{}
                }
                return new Status("Sin copia local","No se encontró una instalación registrada por GOG.");
            }
            return new Status("Sin identificar","El identificador de este juego no permite comprobarlo.");
        }

        // Resolve the OS-registered App Installer only, never PATH, an alias
        // in a game folder or a user-supplied binary.
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
        static extern int GetPackagesByPackageFamily(string family,ref uint count,[Out]IntPtr[] names,ref uint length,IntPtr buffer);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
        static extern int GetPackagePathByFullName(string name,ref uint length,StringBuilder path);
        internal static string Registered(string family){
            if(!ShopPattern(family,XboxPfn))return null;
            uint n=0,len=0;
            if(GetPackagesByPackageFamily(family,ref n,null,ref len,IntPtr.Zero)!=122||n==0||n>32||len==0||len>16384)return null;
            var names=new IntPtr[n];var data=Marshal.AllocHGlobal((int)len*2);
            try{
                if(GetPackagesByPackageFamily(family,ref n,names,ref len,data)!=0)return null;
                foreach(var ptr in names){
                    string full=Marshal.PtrToStringUni(ptr);
                    if(String.IsNullOrEmpty(full)||full.Contains("_neutral_~_"))continue;
                    var path=new StringBuilder(1024);uint size=(uint)path.Capacity;
                    if(GetPackagePathByFullName(full,ref size,path)==0&&path.Length>3)return path.ToString();
                }
            }finally{Marshal.FreeHGlobal(data);}
            return null;
        }
        internal static string Winget(){
            var dir=Registered("Microsoft.DesktopAppInstaller_8wekyb3d8bbwe");
            if(String.IsNullOrEmpty(dir))return null;
            var path=Path.Combine(dir,"winget.exe");
            return File.Exists(path)&&(File.GetAttributes(path)&FileAttributes.ReparsePoint)==0?path:null;
        }
        internal sealed class Product {
            internal string Id,Family,Title;
            internal bool Addresses(string key){
                return ShopPattern(key,XboxPfn)&&String.Equals(Family,key,StringComparison.OrdinalIgnoreCase)||
                    ShopPattern((key??"").ToUpperInvariant(),XboxCode)&&String.Equals(Id,key,StringComparison.OrdinalIgnoreCase);
            }
        }
        internal static Product MatchProduct(JObject response,string family,string market){
            bool commercial=ShopPattern((family??"").ToUpperInvariant(),XboxCode);
            if((!commercial&&!ShopPattern(family,XboxPfn))||!ShopPattern(market,"[A-Z]{2}"))return null;
            var games=ShopArray(response,"Products").Where(o=>ShopText(o,"ProductKind")=="Game"&&
                String.Equals(ShopText(o,commercial?"ProductId":"Properties.PackageFamilyName"),family,StringComparison.OrdinalIgnoreCase)&&
                ShopArray(o,"MarketProperties").Any(p=>ShopContains(p,"Markets",market))).Take(2).ToList();
            if(games.Count!=1)return null;
            string id=ShopText(games[0],"ProductId"),title=ShopText(games[0],"LocalizedProperties[0].ProductTitle").Trim();
            if(!ShopPattern(id,XboxCode)||!ShopContains(response,"BigIds",id)||title.Length==0||title.Length>180||title.Any(Char.IsControl))return null;
            var actual=ShopText(games[0],"Properties.PackageFamilyName");
            if(!ShopPattern(actual,XboxPfn))return null;
            return new Product{Id=id,Family=actual,Title=title};
        }
        internal static bool Offered(Product p,JObject response){
            if(p==null||ShopText(response,"Data.PackageIdentifier")!=p.Id)return false;
            var installers=ShopArray(response,"Data.Versions").SelectMany(v=>ShopArray(v,"Installers")).ToList();
            return installers.Count!=0&&installers.All(i=>ShopText(i,"InstallerType")=="msstore"&&
                ShopText(i,"MSStoreProductIdentifier")==p.Id&&String.Equals(ShopText(i,"PackageFamilyName"),p.Family,StringComparison.OrdinalIgnoreCase));
        }
        internal static async Task<Product> Resolve(string family,string market,CancellationToken cancel){
            bool commercial=ShopPattern((family??"").ToUpperInvariant(),XboxCode);
            if((!commercial&&!ShopPattern(family,XboxPfn))||!ShopPattern(market,"[A-Z]{2}"))return null;
            string lookup=commercial?"?bigIds="+family.ToUpperInvariant():"/lookup?alternateId=PackageFamilyName&value="+family+"&fieldsTemplate=Details";
            var details=await ShopGet("https://displaycatalog.mp.microsoft.com/v7.0/products"+lookup+
                "&market="+market+"&languages=es-MX,en-US",cancel).ConfigureAwait(false);
            cancel.ThrowIfCancellationRequested();
            var product=MatchProduct(details,family,market);
            if(product==null)return null;
            var manifest=await ShopGet("https://storeedgefd.dsx.mp.microsoft.com/v9.0/packageManifests/"+product.Id+"?Market="+market,cancel).ConfigureAwait(false);
            cancel.ThrowIfCancellationRequested();
            return Offered(product,manifest)?product:null;
        }
        static ProcessStartInfo StartInfo(string exe,string args){
            return new ProcessStartInfo(exe,args){WorkingDirectory=Path.GetDirectoryName(exe),UseShellExecute=false,
                RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true,StandardOutputEncoding=Encoding.UTF8};
        }
        internal static bool OfficialSource(string text){
            try{
                var data=ShopJson(text);
                return ShopText(data,"Name")=="msstore"&&ShopText(data,"Identifier")=="StoreEdgeFD"&&ShopText(data,"Type")=="Microsoft.Rest"&&
                    ShopText(data,"Arg").TrimEnd('/')=="https://storeedgefd.dsx.mp.microsoft.com/v9.0";
            }catch(Exception){return false;}
        }
        internal static bool CanUse(string exe){
            if(exe==null)return false;
            using(var p=Process.Start(StartInfo(exe,"source export --name msstore --disable-interactivity"))){
                p.StandardInput.Close();
                var stdout=p.StandardOutput.ReadToEndAsync();p.BeginErrorReadLine();
                return p.WaitForExit(8500)&&p.ExitCode==0&&stdout.Wait(1000)&&stdout.Result.Length<4096&&OfficialSource(stdout.Result);
            }
        }
        internal static string Arguments(string id){
            if(!ShopPattern(id,XboxCode))throw new ArgumentException("id");
            return "install --exact --id "+id+" --source msstore --installer-type msstore --scope user --silent --authentication-mode silent --disable-interactivity --no-upgrade";
        }
        internal sealed class Job {
            internal readonly Product Target;
            internal volatile string State="Verificando el origen";
            internal volatile bool Finished,Installed;
            internal Job(Product target){Target=target;}
            internal async Task Download(string market){
                try{
                    var match=await Resolve(Target.Family,market,CancellationToken.None).ConfigureAwait(false);
                    var exe=Winget();
                    if(match==null||match.Id!=Target.Id||!match.Addresses(Target.Family)||match.Title!=Target.Title||!CanUse(exe)){
                        State="No se pudo volver a verificar la edición y el origen.";return;
                    }
                    if(Registered(Target.Family)==null){
                        State="Windows está procesando la instalación.";
                        using(var p=Process.Start(StartInfo(exe,Arguments(Target.Id)))){
                            p.StandardInput.Close();
                            p.BeginOutputReadLine();p.BeginErrorReadLine();p.WaitForExit();
                            if(p.ExitCode!=0){
                                State="WinGet no completó la instalación. Código 0x"+p.ExitCode.ToString("X8")+". Comprueba licencia o requisitos.";
                                return;
                            }
                        }
                    }
                    for(int retry=0;retry<6;retry++){
                        if(Registered(Target.Family)!=null){Installed=true;break;}
                        if(retry!=5)await Task.Delay(1000).ConfigureAwait(false);
                    }
                    State=Installed?"Windows confirmó el paquete instalado.":"Windows aún no ha registrado el juego. Vuelve a comprobarlo.";
                }catch(Exception){State="No se pudo completar la instalación con Windows.";}
                finally{Finished=true;}
            }
        }
    }
}
