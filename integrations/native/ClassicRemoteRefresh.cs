using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Library=NativeLibrary159;

internal static partial class ClassicRemote {
    const string Header="Name, ID, HDR Support, App Collection Game, Hidden, Direct Launch, Boxart URL";
    static readonly Regex CSV=new Regex("\\A\"((?:[^\"]|\"\")*)\",[0-9]+,(?:true|false),(?:true|false),(true|false),(?:true|false),\"((?:[^\"]|\"\")*)\"\\z",
        RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(120));
    static Catalog ParseList(Profile p,string text,bool csv){
        if(!Valid(p)||String.IsNullOrWhiteSpace(text)||text.Length>MaxCatalog)throw new InvalidDataException();
        var games=new List<Row>();
        using(var reader=new StringReader(text)){
            if(csv&&reader.ReadLine()!=Header)throw new InvalidDataException();
            string line;
            while((line=reader.ReadLine())!=null){
                if(String.IsNullOrWhiteSpace(line))continue;
                if(line.Length>8192)throw new InvalidDataException();
                string app=line,art="";
                if(csv){
                    var match=CSV.Match(line);
                    if(!match.Success)throw new InvalidDataException();
                    if(match.Groups[2].Value=="true")continue;
                    app=match.Groups[1].Value;
                    art=match.Groups[3].Value;
                }
                if(!Regex.IsMatch(app,"^\\s*\"?Luma\\s*-",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant))continue;
                var row=ParseLabel(app);
                if(games.Count>=500)throw new InvalidDataException();
                row.cover=art;
                games.Add(row);
            }
        }
        var catalog=new Catalog{version=1,address=p.address,games=games.ToArray()};
        Cards(catalog,p); // Reject duplicates and malformed entries before touching the cache.
        return catalog;
    }
    static string CopyArt(Client app,Row row){
        try{
            Uri uri;
            if(!Uri.TryCreate(row.cover,UriKind.Absolute,out uri)||!uri.IsFile||uri.IsUnc||uri.Host!=""||uri.Query!=""||uri.Fragment!="")return "";
            string dir=Path.GetDirectoryName(app.path);
            string cache=File.Exists(Path.Combine(dir,"portable.dat"))?Path.Combine(dir,"boxart"):
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Moonlight Game Streaming Project\Moonlight\cache\boxart");
            string file=uri.LocalPath;
            if(!file.StartsWith(cache+@"\",StringComparison.OrdinalIgnoreCase)||!Library.LocalFile(file,8<<20)||
                !Regex.IsMatch(file,@"\.(jpe?g|png)\z",RegexOptions.CultureInvariant|RegexOptions.IgnoreCase))return "";
            string copy=CoverCache(app.profile.address,row);
            bool present=Library.LocalFile(copy,8<<20);
            if(present&&File.GetLastWriteTimeUtc(copy)>=File.GetLastWriteTimeUtc(file)&&
                Readable186(File.ReadAllBytes(copy)))return copy;
            if(!Library.LocalFolder(Preview)||!present&&File.Exists(copy))return "";
            var data=File.ReadAllBytes(file);
            if(!Readable186(data))return "";
            string temp=copy+"."+Guid.NewGuid().ToString("N")+".tmp";
            bool own=false;
            try{
                using(var dest=new FileStream(temp,FileMode.CreateNew,FileAccess.Write)){own=true;dest.Write(data,0,data.Length);}
                if(present)File.Replace(temp,copy,null);else File.Move(temp,copy);
                own=false;
            }finally{if(own&&File.Exists(temp))File.Delete(temp);}
            return copy;
        }catch{return "";}
    }
    static async Task<string> Drain(StreamReader reader,int maximum){
        var text=new StringBuilder();
        char[] buffer=new char[4096];
        int n;
        while((n=await reader.ReadAsync(buffer,0,buffer.Length).ConfigureAwait(false))>0){
            if(text.Length<=maximum)text.Append(buffer,0,n);
        }
        if(text.Length>maximum)throw new InvalidDataException();
        return text.ToString();
    }
    // Only fixed, localized hints may enter the overlay. Command output can
    // include computer names or network addresses and stays in memory.
    enum SyncIssue183 { Offline,Pairing,Client }
    sealed class ClientFailure183:Exception {
        internal readonly SyncIssue183 issue;
        internal ClientFailure183(SyncIssue183 issue){this.issue=issue;}
    }
    static SyncIssue183 Issue183(string error){
        string detail=(error??"").ToLowerInvariant();
        if(detail.Contains("not been paired")||detail.Contains("not paired")||detail.Contains("no está emparejado")||
           detail.Contains("no se ha emparejado")||detail.Contains("no está vinculado")||detail.Contains("no está enlazado")||
           detail.Contains("no se ha vinculado")||detail.Contains("no se ha enlazado"))return SyncIssue183.Pairing;
        if(detail.Contains("failed to connect")||detail.Contains("no se pudo conectar")||detail.Contains("timed out"))
            return SyncIssue183.Offline;
        return SyncIssue183.Client;
    }
    static string SyncHint183(SyncIssue183 issue){
        if(issue==SyncIssue183.Pairing)return "Vincula el escritorio en Moonlight y vuelve a sincronizar. Se conserva la lista.";
        if(issue==SyncIssue183.Offline)return "El escritorio no responde. Comprueba el servidor y la red. Se conserva la lista.";
        return "Moonlight no pudo leer los juegos. Revisa el cliente. Se conserva la lista.";
    }
    static Catalog List(Client app,bool csv){
        if(!Valid(app.profile))throw new InvalidDataException();
        var info=Start(app,"list "+app.profile.address+(csv?" --csv":""));
        info.CreateNoWindow=true;info.RedirectStandardOutput=true;info.RedirectStandardError=true;
        info.StandardOutputEncoding=Encoding.Default;
        using(var request=Process.Start(info)){
            var output=Drain(request.StandardOutput,MaxCatalog);var errors=Drain(request.StandardError,65536);
            if(!request.WaitForExit(39000)||!Task.WaitAll(new Task[]{output,errors},3000))throw new TimeoutException();
            if(csv&&!output.Result.StartsWith("Name, ID, ",StringComparison.Ordinal)&&
                Regex.IsMatch(errors.Result,"unknown option|unrecognized option",RegexOptions.IgnoreCase))return List(app,false);
            if(request.ExitCode!=0)throw new ClientFailure183(Issue183(errors.Result));
            return ParseList(app.profile,output.Result,csv);
        }
    }
    static bool Same(Profile before,Profile after){return Valid(before)&&Valid(after)&&before.address==after.address;}
    internal static string Sync(){
        lock(Gate){
            if(refresh||current!=null)return "Espera a que termine la sesión o la sincronización.";
            refresh=true;
        }
        try{
            var p=Settings();
            if(p==null)return "Configura primero el escritorio en Streaming.";
            var app=Resolve(p);
            if(app==null)return "Selecciona Moonlight 5 o posterior.";
            var catalog=List(app,true);
            if(!Same(p,Settings()))throw new InvalidDataException();
            var old=Last(p);
            if(!Library.LocalFolder(Path.GetDirectoryName(Preview)))throw new IOException();
            Directory.CreateDirectory(Preview);
            if(!Library.LocalFolder(Preview))throw new IOException();
            long used=0;
            foreach(var row in catalog.games){
                row.cover=used<128L<<20?CopyArt(app,row):"";
                var prior=old==null?null:old.games.FirstOrDefault(x=>x.id==row.id&&x.name==row.name);
                if(row.cover==""&&prior!=null)row.cover=Art(prior,p.address);
                if(row.cover!="")used+=new FileInfo(row.cover).Length;
            }
            var data=Json().Serialize(catalog);
            string path=Cache(p);
            if(Encoding.UTF8.GetByteCount(data)>MaxCatalog||File.Exists(path)&&!Library.LocalFile(path,MaxCatalog)||
                !Same(p,Settings()))throw new InvalidDataException();
            Smart115.Atomic(path,data);
            return catalog.games.Length==0?"Sin títulos publicados en este escritorio.":catalog.games.Length+" títulos en streaming.";
        }catch(ClientFailure183 ex){return SyncHint183(ex.issue);}
        catch(TimeoutException){return SyncHint183(SyncIssue183.Offline);}
        catch(InvalidDataException){return "La lista de juegos está incompleta o ha cambiado el escritorio. Se conserva la anterior.";}
        catch{return "No se pudo sincronizar. Se conserva la lista anterior. Revisa la vinculación y la red.";}
        finally{lock(Gate)refresh=false;}
    }
}
