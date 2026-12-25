using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Game160=NativeLibrary159.Entry;
using Library160=NativeLibrary159;

internal static partial class NativeStores160 {
    static volatile HashSet<string> epicKeys=new HashSet<string>();

    internal static bool CanInstall(Game160 item){
        if(!IsRemote(item)||String.IsNullOrEmpty(item.name)||String.IsNullOrEmpty(item.id)||
            item.id!=KeyOf(item.source,item.token))return false;
        return item.source!="Epic"||epicKeys.Contains(item.id);
    }
    internal static string Describe(Game160 game){
        if(!CanInstall(game))return "Sin identificador de instalación confirmado. Actualiza la tienda y vuelve a leer la biblioteca.";
        if(game.source=="Steam")return "Elige la biblioteca de destino en el diálogo de Steam. El cliente comprueba tu licencia.";
        if(game.source=="Epic")return "Confirma la cuenta, ubicación y opciones en Epic Games. El catálogo puede estar desactualizado.";
        if(game.source=="GOG")return "GOG Galaxy debe estar instalado. Confirma la descarga en la ficha del juego.";
        return "Windows comprueba el paquete y la licencia. Si solicita términos o una cuenta, usa Microsoft Store.";
    }
    internal static string Status(Game160 game){
        if(!CanInstall(game))return "No se ha verificado la instalación.";
        if(game.source=="Steam"){
            var label=SteamStatus(game.token);
            return label!=""?label:"Abrir el instalador de Steam";
        }
        if(game.source=="Epic")return "Ver las opciones de instalación de Epic Games";
        if(game.source=="GOG")return "Abrir la ficha de instalación en Galaxy";
        return "Ver el producto en Microsoft Store";
    }
    // A status line is presentation only. Job tracking needs the exact app,
    // phase and byte counters, including changes smaller than one percent.
    internal sealed class SteamSample {
        internal string app,label;
        internal long done,total;
        internal bool paused,staging,transferring;
        internal int Percent{get{return total>0?(int)(done*100m/total):-1;}}
    }
    internal static SteamSample ReadSteamSample(string text,string expected){
        if(text==null||text.Length>1<<20||KeyOf("Steam",expected)==""||!Regex.IsMatch(text,"\\A\\s*\"AppState\"\\s*\\{")||
            !text.TrimEnd().EndsWith("}",StringComparison.Ordinal))return null;
        Func<string,long> number=key=>{
            var m=Regex.Match(text,"(?m)^[ \\t]*\""+key+"\"[ \\t]+\"([0-9]{1,18})\"[ \\t]*\\r?$");
            long n;return m.Success&&!m.NextMatch().Success&&Int64.TryParse(m.Groups[1].Value,out n)?n:-1;
        };
        long flags=number("StateFlags");
        if(number("appid").ToString(System.Globalization.CultureInfo.InvariantCulture)!=expected||flags<=1)return null;
        var sample=new SteamSample{app=expected,paused=(flags&512)!=0,
            transferring=(flags&(512|1024|1048576|2097152|4194304))!=0};
        if(flags==4){sample.label="Steam indica instalación completa. Actualiza la biblioteca.";return sample;}
        long count=number("BytesToDownload"),done=number("BytesDownloaded");
        if(count<=0||done<0||done>count){sample.label="Steam está procesando una instalación.";return sample;}
        if(done==count&&number("BytesToStage")>0){
            done=number("BytesStaged");count=number("BytesToStage");
            if(done<0||done>count){sample.label="Steam está preparando los archivos.";return sample;}
            sample.staging=true;
        }
        sample.done=done;sample.total=count;
        sample.label=(sample.paused?"En pausa":sample.staging?"Preparando archivos":"Transferencia")+"   ·   "+sample.Percent+" % según Steam";
        return sample;
    }
    static string SteamLabel(SteamSample value){return value==null?"":value.label;}
    internal static string SteamProgress(string text,string expected){return SteamLabel(ReadSteamSample(text,expected));}
    static string SteamStatus(string id){return SteamLabel(SteamStatusSample(id));}
    internal static SteamSample SteamStatusSample(string id){
        try{
            string root=SteamRoot();
            if(root==""||KeyOf("Steam",id)=="")return null;
            foreach(string folder in Library160.SteamFolders160(root)){
                string path=Path.Combine(folder,@"steamapps\appmanifest_"+id+".acf");
                if(!Library160.LocalFile(path,1<<20))continue;
                var sample=ReadSteamSample(File.ReadAllText(path),id);
                if(sample!=null)return sample;
            }
        }catch{}
        return null;
    }
    internal static string Target(Title row){
        if(row==null||row.Key=="")return "";
        switch(row.source){
            case "Steam":return "steam://install/"+row.token;
            case "GOG":return "goggalaxy://openGameView/"+row.token;
            case "Epic":
                if(!Library160.SafeProduct(row.ns)||!Library160.SafeProduct(row.catalog))return "";
                return "com.epicgames.launcher://apps/"+row.ns+"%3A"+row.catalog+"%3A"+row.token+"?action=installer";
            case "Xbox":return "ms-windows-store://pdp/?"+(WindowsId(row.token)?"PFN=":"ProductId=")+row.token;
            default:return "";
        }
    }
    internal static string Install(Game160 item){
        try{
            var row=Validate(item);
            string target=Target(row);
            if(target=="")return "La tienda o el juego han cambiado. Actualiza la biblioteca.";
            if(row.source=="Xbox")return StorePage(target)?"":"Microsoft Store no pudo abrir esta ficha.";
            if(row.source=="Steam"&&SteamStatus(row.token)!="")return "Ya hay un registro local. Comprueba Descargas en Steam.";
            return Library160.RequestStore160(row.source,target,SteamRoot());
        }catch{return "Comprueba que el cliente oficial esté instalado y vuelve a intentarlo.";}
    }
    static Type Win(string name){
        return Type.GetType(name+", "+name.Substring(0,name.LastIndexOf('.'))+", ContentType=WindowsRuntime",true);
    }
    static bool StorePage(string uri){
        var type=Win("Windows.System.LauncherOptions");
        var options=Activator.CreateInstance(type);
        type.GetProperty("TargetApplicationPackageFamilyName").SetValue(options,"Microsoft.WindowsStore_8wekyb3d8bbwe",null);
        var method=Win("Windows.System.Launcher").GetMethods().Single(m=>m.Name=="LaunchUriAsync"&&
            m.GetParameters().Length==2&&m.GetParameters()[1].ParameterType==type);
        var extensions=Type.GetType("System.WindowsRuntimeSystemExtensions, System.Runtime.WindowsRuntime, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089",true);
        var convert=extensions.GetMethods().Single(m=>m.Name=="AsTask"&&m.IsGenericMethodDefinition&&
            m.GetParameters().Length==1&&m.GetParameters()[0].ParameterType.Name=="IAsyncOperation"+(char)96+"1").MakeGenericMethod(typeof(bool));
        var task=(Task<bool>)convert.Invoke(null,new object[]{method.Invoke(null,new object[]{new Uri(uri),options})});
        return task.Wait(9000)&&task.Result;
    }
}

internal static partial class NativeLibrary159 {
    internal static IEnumerable<string> SteamFolders160(string root){
        var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase){root};
        string list=Path.Combine(root,@"steamapps\libraryfolders.vdf");
        if(LocalFile(list,2<<20))foreach(string line in File.ReadLines(list).Take(65536)){
            string dir=Field(line,"path");
            if(dir!=""&&LocalFolder(dir))seen.Add(dir);
            if(seen.Count>=64)break;
        }
        return seen;
    }
    internal static string RequestStore160(string shop,string destination,string steam){
        if(shop=="Steam")return Store("steam","steam.exe",destination,steam);
        if(shop=="Epic")return Store("com.epicgames.launcher","EpicGamesLauncher.exe",destination);
        if(shop!="GOG")return "Proveedor no disponible.";
        uint len=32768;
        var text=new StringBuilder((int)len);
        if(AssocQueryStringW(0x1000,2,"goggalaxy","open",text,ref len)!=0)return "Instala o repara GOG Galaxy.";
        string file=text.ToString();
        if(!String.Equals(Path.GetFileName(file),"GalaxyClient.exe",insensitive)||!Pe(file))return "Revisa la aplicación de GOG.";
        using(var hold=File.OpenRead(file)){
            if(!SignedBy(file,@"\AGOG\s+sp\.?\s+z\s+o\.o\.?\z"))return "Windows no confirmó la firma de Galaxy.";
            return Start(file,"/urlProtocol=\""+destination+"\"");
        }
    }
}
