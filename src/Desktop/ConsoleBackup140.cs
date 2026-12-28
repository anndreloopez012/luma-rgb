using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using Microsoft.Win32;

partial class Luz {
    const int BackupLimit140=41943040;
    const int RosterLimit140=16777216;
    const string Plugin140="cdb8dca7-f890-4950-bcaf-89f29bf52d39";
    sealed class Roster140 {
        public int version=0,active=-1;
        public Player140[] players=null;
    }
    sealed class Player140 {
        public int avatar=-1;
        public string[] favorites=null,finished145=new string[0],pending145=new string[0];
        public Dictionary<string,Session140> sessions=null;
    }
    sealed class Session140 {
        public long seconds=-1;
        public int plays=-1;
        public string last=null;
    }
    static bool PlayerId140(string id){
        Guid g;
        return Guid.TryParseExact(id,"D",out g)||Guid.TryParseExact(id,"N",out g);
    }
    static bool MarkId140(string id){
        Guid g;
        return Guid.TryParseExact(id,"D",out g)&&g!=Guid.Empty;
    }
    static void ValidateConsole140(Backup80 snapshot){
        if(snapshot.version!=3){
            if(snapshot.players!=null||snapshot.previews!=null||snapshot.panorama.HasValue)throw new InvalidDataException();
            return;
        }
        if(snapshot.panorama.HasValue&&(snapshot.panorama<0||snapshot.panorama>15||(snapshot.panorama.Value&3)==3))throw new InvalidDataException();
        if(snapshot.previews!=null&&!new[]{"local","off","steam-allowed"}.Contains(snapshot.previews))throw new InvalidDataException();
        if(snapshot.players==null)return;
        if(Encoding.UTF8.GetByteCount(snapshot.players)>RosterLimit140)throw new InvalidDataException();
        try{
            var roster=new JavaScriptSerializer{MaxJsonLength=RosterLimit140,RecursionLimit=12}.Deserialize<Roster140>(snapshot.players);
            if(roster==null||roster.version!=1||roster.players==null||roster.players.Length>8||
                roster.active<0||roster.active>=roster.players.Length)throw new InvalidDataException();
            foreach(var p in roster.players){
                if(p==null||p.avatar<0||p.avatar>7||p.favorites==null||p.sessions==null||p.finished145==null||p.pending145==null||
                    !p.favorites.Concat(p.sessions.Keys).All(PlayerId140)||!p.pending145.Concat(p.finished145).All(MarkId140)||
                    p.pending145.Intersect(p.finished145).Any()||
                    p.sessions.Values.Any(s=>s==null||s.seconds<0||s.plays<0||s.last==null||s.last.Length>64))throw new InvalidDataException();
            }
        }catch(ArgumentException e){throw new InvalidDataException("Perfiles no válidos.",e);}
    }
    // Destination paths are derived from the account, never supplied by the archive.
    static string ConsolePath140(string root,bool players){
        if(players)return Path.Combine(root,"Console","players120.json");
#if LUMA_PARITY
        // Quarantine a legacy preference in Luma on restore. Do not create
        // the previous launcher's extension directory on a clean machine.
        return Path.Combine(root,"Console","previews120.txt");
#else
        var data=String.Equals(root,PadFolder61,StringComparison.OrdinalIgnoreCase)?ConsoleRoot80:Path.Combine(root,"Playnite");
        return Path.Combine(data,"ExtensionsData",Plugin140,"previews120.txt");
#endif
    }
    static void CaptureConsole140(string root,Backup80 snap,int? panorama){
        snap.version=3;
        snap.players=ReadText119(ConsolePath140(root,true),RosterLimit140);
        var text=ReadText119(ConsolePath140(root,false),32);
        snap.previews=text==null?null:text.Trim();
        snap.panorama=panorama;
        ValidateConsole140(snap);
    }
    static bool HasConsole140(Backup80 s){
        return s.version==3&&(s.players!=null||s.previews!=null||s.panorama.HasValue);
    }
    static bool DeckRunning140(){
#if LUMA_PARITY
        return false; // RestorePending80 runs in the single instance before opening the library.
#else
        return Running80("Playnite.FullscreenApp")||Running80("Playnite.DesktopApp");
#endif
    }
    // Never discard a damaged original to manufacture a valid "before" snapshot.
    // Only files with a validated replacement enter the current user's vault.
    // Damaged bytes stay separate from the regular .luma restore picker.
    sealed class Originals140 {
        readonly string folder;
        readonly Dictionary<string,byte[]> pending=new Dictionary<string,byte[]>();
        readonly List<string> moved=new List<string>();
        internal Originals140(string vault){
            folder=Path.Combine(vault,"Originales-"+Guid.NewGuid().ToString("N"));
        }
        internal string Folder {get{return folder;}}
        internal bool Saved {get{return Directory.Exists(folder);}}
        void Check(string path,int limit,Action<string> validate){
            CheckPath119(path);
            if(!File.Exists(path))return;
            var info=new FileInfo(path);
            if(info.Length>BackupLimit140)throw new InvalidDataException("El archivo dañado supera el límite de recuperación.");
            var bytes=File.ReadAllBytes(path);
            try{validate(ReadText119(path,limit));return;}
            catch(Exception ex){
                // An unavailable disk, denied access or sharing violation is not corruption.
                if(!(ex is InvalidDataException||ex is ArgumentException||ex is InvalidOperationException||
                    ex is FormatException||ex is OverflowException||ex is NullReferenceException))throw;
            }
            pending.Add(path,bytes);
        }
        internal void Prepare(string root,string desktop,Backup80 replacement){
            Validate119(replacement);
            if(Decode60(replacement.desktop)==null)throw new InvalidDataException();
            if(desktop!=null)Check(desktop,2097152,s=>{if(Decode60(s)==null)throw new InvalidDataException();});
            if(replacement.audio!=null)Check(ProfilePath119(root,true),1048576,s=>Validate119(new Backup80{version=2,audio=s}));
            if(replacement.games!=null)Check(ProfilePath119(root,false),1500000,s=>Validate119(new Backup80{version=2,games=s}));
#if LUMA_PARITY
            if(replacement.library181!=null)for(int i=0;i<Slots181;i++){
                int slot=i;
                if(replacement.library181[i]!=null)Check(LibraryPath181(root,i),Limit181(i),s=>ValidateSlot181(slot,s));
            }
#endif
            if(replacement.players!=null)Check(ConsolePath140(root,true),RosterLimit140,s=>ValidateConsole140(new Backup80{version=3,players=s}));
            if(replacement.previews!=null)Check(ConsolePath140(root,false),32,s=>ValidateConsole140(new Backup80{version=3,previews=s.Trim()}));
        }
        internal void Save(string name,byte[] bytes){
            CheckPath119(folder);
            Directory.CreateDirectory(folder);
            string dest=Path.Combine(folder,name+".dpapi");
            var encrypted=ProtectedData.Protect(bytes,null,DataProtectionScope.CurrentUser);
            using(var fs=new FileStream(dest,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                fs.Write(encrypted,0,encrypted.Length);fs.Flush(true);
            }
            if(!bytes.SequenceEqual(ReadOriginal(dest)))throw new IOException();
        }
        internal static byte[] ReadOriginal(string path){
            CheckPath119(path);
            return ProtectedData.Unprotect(File.ReadAllBytes(path),null,DataProtectionScope.CurrentUser);
        }
        internal void Archive(){
            foreach(var pair in pending)Save(Path.GetFileName(pair.Key),pair.Value);
            foreach(var pair in pending){
                CheckPath119(pair.Key);
                if(!pair.Value.SequenceEqual(File.ReadAllBytes(pair.Key)))throw new IOException("Cambió el original.");
                File.Delete(pair.Key);
                moved.Add(pair.Key);
            }
        }
        internal void Undo(){
            foreach(string path in moved){
                CheckPath119(path);
                if(File.Exists(path))continue; // Never erase a newer version.
                string saved=Path.Combine(folder,Path.GetFileName(path)+".dpapi");
                byte[] bytes=ReadOriginal(saved);
                if(!pending[path].SequenceEqual(bytes))throw new InvalidDataException();
                using(var fs=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                    fs.Write(bytes,0,bytes.Length);fs.Flush(true);
                }
            }
        }
    }
    static void ConsoleFiles140(string root,Backup80 target,Backup80 undo){
        if(!HasConsole140(undo??target))return;
        foreach(bool player in new[]{true,false}){
            string path=ConsolePath140(root,player);
            int limit=player?RosterLimit140:32;
            string value=player?target.players:target.previews;
            string applied=undo==null?null:player?undo.players:undo.previews;
            if(undo==null?value==null:applied==null)continue;
            string current=ReadText119(path,limit);
            if(current==value)continue;
            if(undo!=null&&current!=applied)throw new IOException("El perfil de jugador cambió.");
            if(value==null)File.Delete(path);else Atomic60(path,value);
            if(ReadText119(path,limit)!=value)throw new IOException();
        }
    }
}
