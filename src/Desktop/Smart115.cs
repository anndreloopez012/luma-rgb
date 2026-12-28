using System;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Collections.Generic;
using System.Linq;
using System.Web.Script.Serialization;
using System.Text;
using System.Text.RegularExpressions;

// The rules have no command, shell or process-launch capability. Executable
// and endpoint identifiers are one-way local lookups. Only the PC can edit.
internal static class Smart115 {
    internal sealed class Rule {
        public string key="",title="",audio="",face="",light="";
        public bool enabled=true;
        public int ac=-1,dc=-1,acWatts=-1,dcWatts=-1;
        internal bool HasPower159{get{return ac>=0||dc>=0||acWatts>=0||dcWatts>=0;}}
        internal Rule Copy(){return (Rule)MemberwiseClone();}
        internal bool Device {get{return key!=null&&key.StartsWith("out-");}}
        internal bool Valid(){
            return ValidKey(key)&&!String.IsNullOrWhiteSpace(title)&&title.Length<=200&&!title.Any(Char.IsControl)&&
                (audio==""||ValidAudio(audio))&&new[]{"","switch","ps","xbox"}.Contains(face)&&
                light!=null&&light.Length<=650&&ac>=-1&&ac<=2&&dc>=-1&&dc<=2&&
                (acWatts==-1||acWatts>=5&&acWatts<=30)&&(dcWatts==-1||dcWatts>=5&&dcWatts<=25)&&
                (!Device||audio!=""&&face==""&&light==""&&!HasPower159);
        }
    }
    internal sealed class Book {
        public bool enabled=true;
        public Rule[] rules=new Rule[0];
        internal Book With(Rule r,bool remove){
            var a=rules.Where(x=>x.key!=r.key).ToList();
            if(!remove)a.Insert(0,r.Copy());
            return new Book{enabled=enabled,rules=a.ToArray()};
        }
    }
    internal static bool ValidKey(string k){
        return k!=null&&Regex.IsMatch(k,@"\A(all-games|pn[a-f0-9]{32}|(exe|out)-[a-f0-9]{16})\z");
    }
    internal static bool ValidAudio(string s){
        return s!=null&&Regex.IsMatch(s,@"\A(system|all|o[a-f0-9]{24}|[a-f0-9]{32})\z");
    }
    internal static bool Valid(Book b){
        return b!=null&&b.rules!=null&&b.rules.Length<=512&&b.rules.All(r=>r!=null&&r.Valid())&&
            b.rules.Select(r=>r.key).Distinct().Count()==b.rules.Length;
    }
    internal static Book Read(string folder){
        string file=Path.Combine(folder,"smart115.json");
        if(!File.Exists(file))return new Book();
        if(new FileInfo(file).Length>1500000||(File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException();
        var b=new JavaScriptSerializer().Deserialize<Book>(File.ReadAllText(file));
        if(!Valid(b))throw new InvalidDataException();
        return b;
    }
    internal static void Store(string folder,Book b){
        if(!Valid(b))throw new InvalidDataException();
        Atomic(Path.Combine(folder,"smart115.json"),new JavaScriptSerializer().Serialize(b));
    }
    internal static void Atomic(string path,string content){
        string dir=Path.GetDirectoryName(path);
        Directory.CreateDirectory(dir);
        // A valid destination near MAX_PATH may have no space left for a
        // GUID suffix. Use a short sibling, exclusively created by this call.
        string tmp=Path.Combine(dir,Path.GetRandomFileName());
        bool owned=false;
        try{
            using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                owned=true;
                using(var writer=new StreamWriter(f,new UTF8Encoding(false)))writer.Write(content);
            }
            if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
            owned=false;
        }finally{if(owned&&File.Exists(tmp))File.Delete(tmp);}
    }
    internal static string[] ConsoleGames(string name){
        try{
            using(var m=MemoryMappedFile.OpenExisting(name,MemoryMappedFileRights.Read))
            using(var v=m.CreateViewAccessor(0,272,MemoryMappedFileAccess.Read)){
                int rev=v.ReadInt32(0),count=v.ReadInt32(4);
                if(rev==0||(rev&1)!=0||count<1||count>16)return new string[0];
                var results=new List<string>();
                for(int i=0;i<count;i++){
                    var bytes=new byte[16];v.ReadArray(16+i*16,bytes,0,16);
                    var id=new Guid(bytes);if(id!=Guid.Empty)results.Add("pn"+id.ToString("N"));
                }
                System.Threading.Thread.MemoryBarrier();
                if(v.ReadInt32(0)==rev)return results.ToArray();
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
        return new string[0];
    }
    internal static Rule Resolve(Book book,IEnumerable<string> keys){
        if(!book.enabled)return null;
        foreach(string key in keys){
            var match=book.rules.FirstOrDefault(r=>r.enabled&&r.key==key);
            if(match!=null)return match;
        }
        return null;
    }
    // Never serialize an override. Its identity belongs to the active Playnite
    // title (even for a shared emulator), falling back to the executable hash.
    internal sealed class Temporary {
        string identity="";
        internal Rule rule;
        internal string label="";
        internal void Clear(){identity=label="";rule=null;}
        internal bool Set(string game,Rule value,string name){
            if(!ValidKey(game)||game=="all-games"||game.StartsWith("out-")||
                value==null||!value.Valid()||value.Device||!value.enabled)return false;
            identity=game;rule=value.Copy();label=name;
            return true;
        }
        internal Rule Pick(string game,bool enabled,Rule standard){
            if(!enabled||identity!=game)Clear();
            return enabled?rule??standard:null;
        }
    }
    // Only acquire a supported energy mode, separately for AC and battery.
    // The journal is flushed before a write. A later manual choice wins.
    internal sealed class Lease {
        readonly Func<int> read;
        readonly Func<int,int,bool> set;
        readonly string file;
        internal int before=-1,applied=-1;
        string session="";
        bool manual,invalid;
        internal string status="";
        internal Lease(string path,Func<int> read,Func<int,int,bool> set){
            this.file=path;this.read=read;this.set=set;
            if(File.Exists(path)){
                try{
                    if(new FileInfo(path).Length>12)throw new InvalidDataException();
                    var s=File.ReadAllText(path);
                    if(!Regex.IsMatch(s,@"\A[012]:[012]\z"))throw new InvalidDataException();
                    before=s[0]-'0';applied=s[2]-'0';
                }catch{status="Comprueba el modo de energía.";invalid=true;}
            }
        }
        bool Release(){
            if(before<0)return true;
            int now=read();
            if(now<0||now==applied&&!set(now,before)){status="Restauración de energía pendiente";return false;}
            before=applied=-1;
            if(File.Exists(file))File.Delete(file);
            return true;
        }
        internal void Step(string key,int desired){
            try{
                if(invalid)return;
                string next=desired<0?"":key+"|"+desired;
                if(next!=session||session==""&&before>=0){
                    if(!Release())return;
                    session=next;manual=false;status="";
                }
                if(desired<0||desired>2||manual||next=="")return;
                int current=read();
                if(current<0){status="Energía no disponible";return;}
                if(applied>=0){
                    if(applied!=current){manual=true;Release();status="Se conserva tu ajuste manual";}
                    return;
                }
                if(desired==current){manual=true;return;}
                Atomic(file,current+":"+desired);
                before=current;applied=desired;
                if(!set(current,desired)){
                    if(Release()){manual=true;status="Windows rechazó el cambio";}
                }else status="";
            }catch{status="Revisa la energía del equipo";}
        }
    }
    // User actions in the audio panel or Game Bar take priority over the
    // current rule, until the next transition or an explicit edit.
    internal sealed class AudioSwitch {
        string scope="";
        long revision=-1;
        bool manual;
        internal string status="";
        internal void Step(string source,string target,string previous,string active,long changes,Func<string,bool> available,Func<string,bool> select){
            string next=source+"|"+target;
            if(scope!=next){scope=next;manual=false;status="";}
            else if(changes!=revision){manual=true;status="Se conserva tu selección manual";}
            revision=changes;
            if(manual)return;
            bool missing=target!=""&&!available(target);
            string wanted=target==""||missing?previous:target;
            if(String.IsNullOrEmpty(wanted))return;
            if(!available(wanted)){
                if(target==""&&active==previous)return;
                wanted="system";
            }
            status=missing?"Salida o perfil de audio no disponible":"";
            if(wanted==active||!available(wanted))return;
            if(!select(wanted)&&!missing)status="Esperando al motor de audio…";
        }
    }
}
