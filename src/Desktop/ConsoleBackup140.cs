using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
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
                    !p.favorites.Concat(p.pending145).Concat(p.finished145).Concat(p.sessions.Keys).All(PlayerId140)||
                    p.sessions.Values.Any(s=>s==null||s.seconds<0||s.plays<0||s.last==null||s.last.Length>64))throw new InvalidDataException();
            }
        }catch(ArgumentException e){throw new InvalidDataException("Perfiles no válidos.",e);}
    }
    // Destination paths are derived from the account, never supplied by the archive.
    static string ConsolePath140(string root,bool players){
        if(players)return Path.Combine(root,"Console","players120.json");
        var data=String.Equals(root,PadFolder61,StringComparison.OrdinalIgnoreCase)?ConsoleRoot80:Path.Combine(root,"Playnite");
        return Path.Combine(data,"ExtensionsData",Plugin140,"previews120.txt");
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
        return Running80("Playnite.FullscreenApp")||Running80("Playnite.DesktopApp");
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
