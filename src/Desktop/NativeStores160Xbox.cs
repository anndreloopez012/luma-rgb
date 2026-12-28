using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Game160=NativeLibrary159.Entry;
using Library160=NativeLibrary159;
using Object160=System.Collections.Generic.Dictionary<string,object>;

internal static partial class NativeStores160 {
    // Local, explicit second action. No automatic store agreements, elevation,
    // purchases, package substitutions, source mutations or interactive sign-in.
    internal sealed class Product {
        internal string id,family;
    }
    static Object160 Get(string url){
        // Cold .NET Framework launches may still default to SSL3 / TLS 1.0.
        var protocols=ServicePointManager.SecurityProtocol;
        if((int)protocols!=0&&(protocols&SecurityProtocolType.Tls12)==0&&((int)protocols&0x3000)==0)
            ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
        var req=(HttpWebRequest)WebRequest.Create(url);
        req.Timeout=10000;req.ReadWriteTimeout=10000;
        req.UserAgent="Luma/16.0";req.AllowAutoRedirect=false;req.UseDefaultCredentials=false;req.CookieContainer=null;
        using(var response=(HttpWebResponse)req.GetResponse()){
            if(response.StatusCode!=HttpStatusCode.OK||response.ContentLength>(4<<20))return null;
            using(var input=response.GetResponseStream())
            using(var data=new MemoryStream()){
                var buf=new byte[32768];int n;
                while((n=input.Read(buf,0,buf.Length))!=0){
                    if(data.Length+n>4<<20)return null;
                    data.Write(buf,0,n);
                }
                return Json().Deserialize<Object160>(Encoding.UTF8.GetString(data.ToArray()));
            }
        }
    }
    internal static Product Identify(Object160 response,string id,string market){
        if(KeyOf("Xbox",id)==""||!Match(market,"[A-Z]{2}"))return null;
        var products=Field(response,"Products") as System.Collections.IList;
        if(products==null||products.Count!=1||Object.Equals(Field(response,"HasMorePages"),true))return null;
        var game=products[0] as Object160;
        if(Value(game,"ProductKind")!="Game"||!Rows(game,"MarketProperties").Any(m=>Contains(m,"Markets",market)))return null;
        string code=Value(game,"ProductId"),family=Value(Field(game,"Properties")as Object160,"PackageFamilyName");
        bool byFamily=WindowsId(id);
        if(!WindowsId(family)||!Match(code,"[A-Z0-9]{12}")||!Ignore.Equals(id,byFamily?family:code))return null;
        // /lookup resolves a package through BigIds. /products?bigIds=... can
        // legitimately return just Products. Never accept an inconsistent list.
        if(byFamily||response.ContainsKey("BigIds")){
            var ids=Field(response,"BigIds") as System.Collections.IList;
            if(ids==null||ids.Count!=1||(ids[0] as string)!=code)return null;
        }
        return new Product{id=code,family=family};
    }
    internal static string WindowsMarket(){
        try{
            string market=RegionInfo.CurrentRegion.TwoLetterISORegionName.ToUpperInvariant();
            if(market!="IV"&&Match(market,"[A-Z]{2}"))return market;
        }catch(ArgumentException){}
        return "";
    }
    // Metadata only. Client execution and license checks remain in DownloadXbox.
    internal static Product XboxProduct(string token,string market){
        if(KeyOf("Xbox",token)==""||!Match(market,"[A-Z]{2}"))return null;
        string q=WindowsId(token)?"/lookup?alternateId=PackageFamilyName&value="+token+"&fieldsTemplate=Details":
            "?bigIds="+token.ToUpperInvariant();
        return Identify(Get("https://displaycatalog.mp.microsoft.com/v7.0/products"+q+"&market="+market+"&languages=es-MX,en-US"),token,market);
    }
    // A store product ID is not a package family or an activation ID. Retain
    // only exact Microsoft resolutions. The mapping can match a locally
    // discovered package, never authorize an install, URI or executable.
    internal static string XboxFamily(string token,Product resolved){
        if(WindowsId(token))return token;
        if(resolved==null||!Match(resolved.id,"[A-Z0-9]{12}")||!Ignore.Equals(token,resolved.id)||
            !WindowsId(resolved.family))return "";
        return resolved.family;
    }
    internal static string XboxInstalledFamily(Game160 game){
        if(game==null||game.start==null||game.source!="Xbox")return "";
        var parts=(game.token??"").Split('!');
        return parts.Length==2&&WindowsId(parts[0])&&Match(parts[1],"[A-Za-z0-9.]{1,64}")?parts[0]:"";
    }
    const int MaxPackageBytes=4<<20;
    static readonly byte[] packageScope=Encoding.ASCII.GetBytes("Luma.Xbox.Packages.164");
    static string PackageFile{get{return Path.Combine(home,"xbox-packages.dat");}}
    static Dictionary<string,string> ReadPackages(){
        if(!File.Exists(PackageFile))return new Dictionary<string,string>();
        if(!Library160.LocalFile(PackageFile,MaxPackageBytes))throw new InvalidDataException();
        var plain=ProtectedData.Unprotect(Convert.FromBase64String(File.ReadAllText(PackageFile)),packageScope,DataProtectionScope.CurrentUser);
        var map=Json().Deserialize<Dictionary<string,string>>(Encoding.UTF8.GetString(plain));
        if(map==null||map.Count>Limit||map.Any(p=>!Match(p.Key,"[A-Z0-9]{12}")||!WindowsId(p.Value)))
            throw new InvalidDataException();
        return map;
    }
    internal static bool RememberXbox(string token,Product resolved){
        if(WindowsId(token)||XboxFamily(token,resolved)=="")return false;
        lock(gate)try{
            if(!Ensure(Path.GetDirectoryName(home))||!Ensure(home))return false;
            var map=ReadPackages();
            string prior;
            if(map.TryGetValue(resolved.id,out prior)&&Ignore.Equals(prior,resolved.family))return true;
            map[resolved.id]=resolved.family;
            if(map.Count>Limit)return false;
            var plain=Encoding.UTF8.GetBytes(Json().Serialize(map));
            var data=Convert.ToBase64String(ProtectedData.Protect(plain,packageScope,DataProtectionScope.CurrentUser));
            if(data.Length>MaxPackageBytes)return false;
            Smart115.Atomic(PackageFile,data);
            return true;
        }catch{return false;}
    }
    internal static void MatchXboxCodes(HashSet<string> installed,Dictionary<string,string> families){
        foreach(var pair in families)
            if(Match(pair.Key,"[A-Z0-9]{12}")&&WindowsId(pair.Value)&&installed.Contains(KeyOf("Xbox",pair.Value)))
                installed.Add(KeyOf("Xbox",pair.Key));
    }
    static HashSet<string> WithXboxCodes(IEnumerable<Game160> games){
        var installed=Installed(games);
        lock(gate)try{MatchXboxCodes(installed,ReadPackages());}catch{}
#if LUMA_PARITY
        try{DiscoverInstalled172(installed,games);}catch{}
#endif
        return installed;
    }
    internal static bool AllowedManifest(Product item,Object160 response){
        var doc=Field(response,"Data")as Object160;
        if(item==null||Value(doc,"PackageIdentifier")!=item.id)return false;
        var installers=Rows(doc,"Versions").SelectMany(v=>Rows(v,"Installers")).ToArray();
        return installers.Length>0&&installers.All(r=>Value(r,"InstallerType")=="msstore"&&
            Value(r,"MSStoreProductIdentifier")==item.id&&Ignore.Equals(Value(r,"PackageFamilyName"),item.family));
    }
    internal static bool Official(string snapshot){
        if(String.IsNullOrEmpty(snapshot)||snapshot.Length>4096)return false;
        try{
            var row=Json().Deserialize<Object160>(snapshot);
            return Value(row,"Identifier")=="StoreEdgeFD"&&Value(row,"Type")=="Microsoft.Rest"&&Value(row,"Name")=="msstore"&&
                Value(row,"Arg").TrimEnd('/')=="https://storeedgefd.dsx.mp.microsoft.com/v9.0";
        }catch{return false;}
    }
    static string Package(string family){
        if(!WindowsId(family))return "";
        var manager=Win("Windows.Management.Deployment.PackageManager");
        var query=manager.GetMethod("FindPackagesForUser",new[]{typeof(string),typeof(string)});
        if(query==null)return "";
        var packages=(System.Collections.IEnumerable)query.Invoke(Activator.CreateInstance(manager),new object[]{"",family});
        foreach(var p in packages)try{
            if((bool)Prop(p,"IsResourcePackage")||(bool)Prop(p,"IsFramework")||!Ignore.Equals(Prop(Prop(p,"Id"),"FamilyName")as string,family))continue;
            string dir=Prop(Prop(p,"InstalledLocation"),"Path")as string;
            if(Library160.LocalFolder(dir))return dir;
        }catch{}
        return "";
    }
    static object Prop(object obj,string property){return obj.GetType().GetProperty(property).GetValue(obj,null);}
    internal static string Command(string id){
        if(!Match(id,"[A-Z0-9]{12}"))throw new ArgumentException("id");
        return "install --exact --id "+id+" --source msstore --installer-type msstore --scope user --silent --authentication-mode silent --disable-interactivity --no-upgrade";
    }
    static bool Winget(string path,string id){
        string args=id==null?"source export --name msstore --disable-interactivity":Command(id);
        var setup=new ProcessStartInfo(path,args){WorkingDirectory=Path.GetDirectoryName(path),
            UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,
            RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8};
        using(var p=new Process{StartInfo=setup}){
            var text=new StringBuilder();
            p.OutputDataReceived+=(s,e)=>{if(id==null&&e.Data!=null&&text.Length<4097)text.AppendLine(e.Data);};
            p.ErrorDataReceived+=(s,e)=>{};
            p.Start();p.StandardInput.Close();p.BeginOutputReadLine();p.BeginErrorReadLine();
            if(!p.WaitForExit(id==null?12000:21600000))return false;
            p.WaitForExit();
            return p.ExitCode==0&&(id!=null||Official(text.ToString()));
        }
    }
    static int pending;
    internal static string DownloadXbox(Game160 card,Action<Product> requested=null,Action accepted=null){
        if(Interlocked.CompareExchange(ref pending,1,0)!=0)return "Ya hay una descarga en curso.";
        try{
            var item=Validate(card);
            if(item==null||item.source!="Xbox")return "Comprueba que el juego esté disponible.";
            string market=WindowsMarket();
            if(market=="")return "Comprueba tu región de Microsoft Store.";
            var product=XboxProduct(item.token,market);
            if(product==null||!AllowedManifest(product,Get("https://storeedgefd.dsx.mp.microsoft.com/v9.0/packageManifests/"+product.id+"?Market="+market)))
                return "Sin oferta verificada para esta región. Abre Microsoft Store.";
            if(requested!=null)requested(product);
            if(Package(product.family)!="")return "El paquete ya está instalado. Actualiza la biblioteca.";
            var dir=Package("Microsoft.DesktopAppInstaller_8wekyb3d8bbwe");
            string exe=Path.Combine(dir,"winget.exe");
            if(dir==""||!Library160.LocalFile(exe,200<<20))return "Windows no tiene disponible el Instalador de aplicación.";
            using(var hold=File.OpenRead(exe)){
                if(!Winget(exe,null))return "Origen de Microsoft Store no confirmado. Usa la ficha de la tienda.";
                if(!Winget(exe,product.id))return "Windows no confirmó la descarga. Revisa la licencia y las condiciones en la tienda.";
            }
            if(accepted!=null)accepted();
            for(int n=0;n<8;n++){
                if(Package(product.family)!="")return "";
                Thread.Sleep(800);
            }
            return "Windows aún no ha registrado el juego. Vuelve a comprobarlo en Descargas.";
        }catch{return "No se pudo confirmar el paquete. Puedes abrir su ficha en Microsoft Store.";}
        finally{Interlocked.Exchange(ref pending,0);}
    }
}
