using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Web.Script.Serialization;
using Game=NativeLibrary159.Entry;
using Order=Luz.NativeOrder159;

// Explicit offline conversion. A player can own a favorite or history entry
// but can never confer permission to launch a path or install a product.
internal sealed partial class ClassicHost {
    public sealed class SavedPlayer {
        public string[] pending145=new string[0],finished145=new string[0];
        public bool favoritesFirst{get;set;}
        public bool localOnly{get;set;}
        public int avatar{get;set;}
        public string[] favorites=new string[0];
        public Dictionary<string,SavedSession> sessions=new Dictionary<string,SavedSession>();
    }
    public sealed class SavedSession {
        public long seconds;
        public string last;
    }
    public sealed class SavedTeam {
        public int version{get;set;}
        public int active{get;set;}
        public SavedPlayer[] players{get;set;}
    }
    static Order ConvertPlayer(SavedPlayer source,Dictionary<string,string> ids,Order baseline){
        var result=baseline??new Order();
        if(source==null||source.avatar<0||source.avatar>=8||source.sessions==null||source.favorites==null||
            source.sessions.Count>20000||source.favorites.Length>20000)throw new InvalidDataException("Invalid player");
        string id;
        if(baseline==null){
            foreach(var favorite in source.favorites){
                if(favorite!=null&&ids.TryGetValue(favorite,out id)&&!result.favorites.Contains(id))result.favorites.Add(id);
            }
        }
        foreach(var pair in source.sessions){
            if(!ids.TryGetValue(pair.Key,out id))continue;
            var s=pair.Value;
            if(s==null||s.seconds<0||s.seconds>3155760000L)throw new InvalidDataException("Invalid duration");
            Luz.History159 before;
            if(!result.history.TryGetValue(id,out before))result.history[id]=before=new Luz.History159();
            before.seconds=s.seconds;
            DateTimeOffset time;
            if(DateTimeOffset.TryParse(s.last,CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal,out time)&&
                time.Year>=1970&&time.UtcDateTime<DateTime.UtcNow.AddDays(1))result.last160[id]=time.UtcDateTime.ToString("o");
            else result.last160.Remove(id);
        }
        result.recent=result.last160.OrderByDescending(x=>x.Value,StringComparer.Ordinal).Take(256).Select(x=>x.Key).ToList();
        return result;
    }
    static int ImportPlayers(){
        var input=Path.Combine(Path.GetDirectoryName(ConsoleLibrary80.FileName),"players120.json");
        if(!NativeLibrary159.LocalFile(input,2<<20))throw new InvalidDataException("No Luma player export");
        var serializer=new JavaScriptSerializer{MaxJsonLength=2<<20,RecursionLimit=9};
        var team=serializer.Deserialize<SavedTeam>(File.ReadAllText(input));
        if(team==null||team.version!=1||team.players==null||team.players.Length<1||team.players.Length>8||
            team.active<0||team.active>=team.players.Length)throw new InvalidDataException("Invalid roster");
        var catalog=ConsoleLibrary80.Read();
        if(catalog.invalid||catalog.items.Count==0)throw new InvalidDataException("Invalid Luma export");
        var games=Read();
        var byId=games.ToDictionary(g=>g.id);
        var byGuid=games.GroupBy(g=>g.guid).Where(p=>p.Count()==1).ToDictionary(p=>p.Key,p=>p.First().id);
        var ids=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        foreach(var row in catalog.items.Values){
            string key=NativeStores160.KeyOf(row.source,row.storeId);
            if(!byId.ContainsKey(key)&&!byGuid.TryGetValue(row.id,out key))continue;
            if(byId[key].source==row.source&&!ClassicArchive.Info(byId[key]))ids[row.id]=key;
        }
        var merged=Luz.Import159.From(games,catalog.items.Values).CopyTo(new Order());
        var prefs=new Options{seat=team.active};
        var files=new Dictionary<string,string>();
        for(int i=0;i<team.players.Length;i++){
            var converted=ConvertPlayer(team.players[i],ids,i==0?merged:null);
            prefs.avatars[i]=team.players[i].avatar;
            prefs.favoritesFirst[i]=team.players[i].favoritesFirst;prefs.localOnly[i]=team.players[i].localOnly;
            ImportSmart(files,i,team.players[i].pending145,team.players[i].finished145,ids);
            files["player-"+(i+1)+".json"]=serializer.Serialize(converted);
        }
        files["players.json"]=serializer.Serialize(prefs);
        if(!NativeLibrary159.LocalFolder(Path.GetDirectoryName(Home)))throw new IOException();
        Directory.CreateDirectory(Home);
        if(!NativeLibrary159.LocalFolder(Home)||files.Keys.Any(k=>File.Exists(Path.Combine(Home,k)))||
            files.Values.Any(text=>System.Text.Encoding.UTF8.GetByteCount(text)>900000))
            throw new IOException("Preview profiles exist or are too large. No replacement attempted.");
        foreach(var pair in files){
            using(var f=new FileStream(Path.Combine(Home,pair.Key),FileMode.CreateNew,FileAccess.Write))
            using(var w=new StreamWriter(f))w.Write(pair.Value);
        }
        Console.WriteLine("Isolated profiles: "+team.players.Length+", identified records: "+ids.Count);
        return 0;
    }
}
