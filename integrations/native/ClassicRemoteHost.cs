using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.ServiceProcess;
using System.Text;
using System.Text.RegularExpressions;
using Game=NativeLibrary159.Entry;
using Library=NativeLibrary159;

// The preview only proposes entries. Do not rewrite the server's apps.json,
// alter a service or publish anything to paired clients in the background.
internal static partial class ClassicRemote {
    static string Selection{get{return Path.Combine(Preview,"stream-selected.json");}}
    static string Proposed{get{return Path.Combine(Preview,"stream-proposed.json");}}
    static string Integrated{get{return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Luma.exe");}}
    sealed class HostList {
        public Dictionary<string,object>[] apps{get;set;}
    }
    internal static bool Publishable(Game game){
        Guid id;
        return game!=null&&game.start!=null&&!Streamed(game)&&game.source!="Local"&&
            Guid.TryParseExact(game.guid,"D",out id)&&id!=Guid.Empty;
    }
    static bool Desktop(Edition110 e){return !e.handheld&&e.Has("stream");}
    static HashSet<string> Staged(){
        var ids=new HashSet<string>(StringComparer.Ordinal);
        if(!File.Exists(Selection))return ids;
        var list=Load<string[]>(Selection,65536);
        if(list.Length>500)throw new InvalidDataException();
        foreach(string entry in list){
            Guid id;
            if(!Guid.TryParseExact(entry,"D",out id)||id==Guid.Empty||!ids.Add(id.ToString("D")))throw new InvalidDataException();
        }
        return ids;
    }
    internal static bool Selected(Game game){
        try{return Publishable(game)&&Staged().Contains(game.guid);}catch{return false;}
    }
    static void WriteStaged(string file,object data){
        if(!Library.LocalFolder(Path.GetDirectoryName(Preview)))throw new IOException();
        Directory.CreateDirectory(Preview);
        if(!Library.LocalFolder(Preview)||File.Exists(file)&&!Library.LocalFile(file,MaxCatalog))throw new IOException();
        var text=Json().Serialize(data);
        if(Encoding.UTF8.GetByteCount(text)>MaxCatalog)throw new InvalidDataException();
        Smart115.Atomic(file,text);
    }
    internal static void Stage(Game game,bool include){
        if(!Desktop(Edition110.Read())||!Publishable(game))throw new InvalidOperationException();
        var ids=Staged();
        if(include)ids.Add(game.guid);else ids.Remove(game.guid);
        if(ids.Count>500)throw new InvalidDataException();
        WriteStaged(Selection,ids.OrderBy(id=>id).ToArray());
    }
    static string Title(string title,Guid guid){
        var visible=Regex.Replace(title??"",@"[\s\p{Cc}\p{Cf}]+"," ").Trim();
        var text=new StringBuilder();
        for(int i=0;i<visible.Length;i++){
            string value=visible[i].ToString();
            if(Char.IsSurrogatePair(visible,i)){
                value="~"+((int)visible[i]).ToString("X4")+"~"+((int)visible[i+1]).ToString("X4");++i;
            }else if(Char.IsSurrogate(visible[i]))throw new InvalidDataException();
            else if(!Regex.IsMatch(value,"[ a-zA-Z0-9_:+!&.,()'#-]"))value="~"+((int)visible[i]).ToString("X4");
            if(text.Length+value.Length>178)break;
            text.Append(value);
        }
        if(text.Length==0)throw new InvalidDataException();
        return "Luma - "+text.ToString().Trim()+" ["+guid.ToString("N").Substring(0,16)+"]";
    }
    static string BinaryCommand(string binary){
        if(String.IsNullOrEmpty(binary)||Regex.IsMatch(binary,"[\\x00-\\x1F\"$%]")||
            !String.Equals(Path.GetFileName(binary),"Luma.exe",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
        return "\""+binary+"\"";
    }
    static string Command(Guid id,string binary){
        if(id==Guid.Empty)throw new InvalidDataException();
        return BinaryCommand(binary)+" --stream-game "+id.ToString("D");
    }
    static Dictionary<string,object> ProposedApp(Game game,string binary){
        if(!Publishable(game))throw new InvalidDataException();
        var id=Guid.ParseExact(game.guid,"D");
        return new Dictionary<string,object>{
            {"name",Title(game.name,id)},{"uuid",id.ToString("D")},{"cmd",""},{"detached",new[]{Command(id,binary)}},
            {"working-dir",Path.GetDirectoryName(binary)},{"image-path",""},{"allow-client-commands",false},{"elevated",false}
        };
    }
    // A replacement is only an in-memory patch for the stock Playnite entry.
    // Carry no command, env, artwork or metadata from the host into the preview.
    // Keeping the UUID also keeps Moonlight's association with this exact slot.
    static Dictionary<string,object> LibraryProposal(HostList catalog,string binary){
        if(catalog==null||catalog.apps==null||catalog.apps.Length>2000)return null;
        var stock=catalog.apps.Where(row=>row!=null&&row.ContainsKey("name")&&
            String.Equals(row["name"] as string,"Playnite",StringComparison.OrdinalIgnoreCase)).ToArray();
        if(stock.Length!=1)return null;
        var old=stock[0];
        object value;
        Guid id;
        if(!old.TryGetValue("uuid",out value)||!Guid.TryParseExact(value as string,"D",out id)||id==Guid.Empty||
           !old.TryGetValue("detached",out value))return null;
        var commands=value as System.Collections.IList;
        string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Playnite");
        string stockCommand="\""+Path.Combine(folder,"Playnite.FullscreenApp.exe")+"\" --startfullscreen --hidesplashscreen";
        if(commands==null||commands.Count!=1||!String.Equals(commands[0] as string,stockCommand,StringComparison.OrdinalIgnoreCase)||
           !old.TryGetValue("working-dir",out value)||!String.Equals(value as string,folder,StringComparison.OrdinalIgnoreCase)||
           !old.TryGetValue("cmd",out value)||!String.Equals(value,"")||
           !old.TryGetValue("allow-client-commands",out value)||!Object.Equals(value,false)||
           old.TryGetValue("elevated",out value)&&!Object.Equals(value,false)||
           old.Keys.Except(new[]{"name","uuid","cmd","detached","working-dir","image-path","allow-client-commands","elevated"}).Any())return null;
        string label=Title("Biblioteca",id);
        string tag=id.ToString("N").Substring(0,16)+"]";
        string launch=BinaryCommand(binary)+" --biblioteca-luma";
        foreach(var row in catalog.apps){
            if(row==old)continue;
            Guid other;
            if(row==null||row.TryGetValue("uuid",out value)&&Guid.TryParse(value as string,out other)&&other==id)return null;
            string name=row.TryGetValue("name",out value)?value as string:null;
            if(name!=null&&name.StartsWith("Luma - ",StringComparison.OrdinalIgnoreCase)&&
                (name.EndsWith(tag,StringComparison.OrdinalIgnoreCase)||name.StartsWith("Luma - Biblioteca [",StringComparison.OrdinalIgnoreCase)))return null;
            if(row.TryGetValue("cmd",out value)&&String.Equals(value as string,launch,StringComparison.OrdinalIgnoreCase))return null;
            if(row.TryGetValue("detached",out value)&&value is System.Collections.IList&&
                ((System.Collections.IList)value).Cast<object>().Any(x=>String.Equals(x as string,launch,StringComparison.OrdinalIgnoreCase)))return null;
        }
        return new Dictionary<string,object>{
            {"name",label},{"uuid",old["uuid"]},{"cmd",""},{"detached",new[]{launch}},
            {"working-dir",Path.GetDirectoryName(binary)},{"image-path",""},{"allow-client-commands",false},{"elevated",false}
        };
    }
    internal static bool ExportLibraryProposal(){
        if(!Desktop(Edition110.Read())||!Library.LocalFile(Integrated,512L<<20))return false;
        var patch=LibraryProposal(Load<HostList>(Server(),MaxCatalog),Integrated);
        if(patch==null)return false;
        // Deliberately not an apps.json file. This cannot be used in place of
        // the server's entire catalog and never performs a publication.
        WriteStaged(Path.Combine(Preview,"stream-library-proposal.json"),
            new{previewOnly=true,replaceUuid=patch["uuid"],replacement=patch});
        return true;
    }
    internal static int Export(Game[] library){
        if(!Desktop(Edition110.Read())||!Library.LocalFile(Integrated,512L<<20))throw new IOException();
        var ids=Staged();
        var available=library.Where(g=>Publishable(g)&&ids.Contains(g.guid)).ToArray();
        if(available.Length!=ids.Count||available.Select(g=>g.guid.Substring(0,18)).Distinct().Count()!=ids.Count)throw new InvalidDataException();
        var next=new HostList{apps=available.Select(g=>ProposedApp(g,Integrated)).ToArray()};
        WriteStaged(Proposed,next);
        return next.apps.Length;
    }
    static string Server(){
        string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string programs=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        var roots=new Dictionary<string,string>{
            {"WinpolloService",Path.Combine(local,@"WinhancedStreamingCompanion\Winpollo\config")},
            {"SunshineService",Path.Combine(programs,@"Sunshine\config")},
            {"ApolloService",Path.Combine(programs,@"Apollo\config")}
        };
        string dir=null;
        foreach(var pair in roots){
            try{
                using(var service=new ServiceController(pair.Key)){
                    if(service.Status!=ServiceControllerStatus.Running)continue;
                    if(dir!=null)return "";
                    dir=pair.Value;
                }
            }catch(InvalidOperationException){}
        }
        if(dir==null||!Library.LocalFolder(dir))return "";
        string file=Path.Combine(dir,"apps.json"),config=Path.Combine(dir,"sunshine.conf");
        if(File.Exists(config)){
            if(!Library.LocalFile(config,1<<20))return "";
            foreach(Match m in Regex.Matches(File.ReadAllText(config),@"(?im)^[ \t]*file_apps[ \t]*=[ \t]*([^#\r\n]*)")){
                string value=m.Groups[1].Value.Trim().Trim('"');
                if(!new[]{"apps.json","./apps.json",@".\apps.json",file}.Contains(value,StringComparer.OrdinalIgnoreCase))return "";
            }
        }
        return file;
    }
    static bool Authorized(Guid id,string binary,HostList catalog){
        if(id==Guid.Empty||catalog==null||catalog.apps==null||catalog.apps.Length>2000)return false;
        bool found=false;
        foreach(var row in catalog.apps){
            object value;
            Guid uuid;
            if(row==null||!row.TryGetValue("uuid",out value)||!Guid.TryParseExact(value as string,"D",out uuid)||id!=uuid)continue;
            if(found||!row.TryGetValue("name",out value)||ParseLabel(value as string).id!="s"+id.ToString("N").Substring(0,16)||
               !row.TryGetValue("cmd",out value)||!String.Equals(value,"")||
               !row.TryGetValue("working-dir",out value)||!String.Equals(value,Path.GetDirectoryName(binary))||
               !row.TryGetValue("allow-client-commands",out value)||!Object.Equals(value,false)||
               !row.TryGetValue("elevated",out value)||!Object.Equals(value,false)||!row.TryGetValue("detached",out value))return false;
            var command=value as System.Collections.IList;
            if(command==null||command.Count!=1||!String.Equals(command[0],Command(id,binary)))return false;
            found=true;
        }
        return found;
    }
    internal static bool Published(Guid id){
        if(id==Guid.Empty)return false;
        try{
            return Desktop(Edition110.Read())&&Library.LocalFile(Integrated,512L<<20)&&Staged().Contains(id.ToString("D"))&&
                Authorized(id,Integrated,Load<HostList>(Proposed,MaxCatalog))&&Authorized(id,Integrated,Load<HostList>(Server(),MaxCatalog));
        }catch{return false;}
    }
}
