using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using Game=NativeLibrary159.Entry;
using Library=NativeLibrary159;

// Optional one-shot adapter for Luma's existing export. Never load another
// application's database, plugin, login, executable, protocol or arguments.
internal static class ClassicArchive {
    public sealed class Record {
        public string id,name,previous;
        public int total,unlocked;
    }
    static readonly string Root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Preview","Art");
    static readonly string Manifest=Path.Combine(Root,"catalog.dat");
    static readonly byte[] salt=Encoding.UTF8.GetBytes("Luma.Classic.Art.1");
    static readonly string[] tools={"431960","1628350","228980","1391110","1070560"};
    static Dictionary<string,Record> records=new Dictionary<string,Record>();
    static string ArtFile(string key){return Path.Combine(Root,Library.NativeHash(key)+".image");}
    // Keep earlier per-game tuning and rules. This ID is never interpreted
    // as a command, accepted from the phone or used to determine ownership.
    internal static string ProfileId(Game game){
        if(game==null)return "";
        string key=game.source=="Xbox"?NativeStores160.KeyOf("Xbox",(game.token??"").Split('!')[0]):game.id;
        Record row;Guid id;
        return records.TryGetValue(key,out row)&&Guid.TryParseExact(row.previous,"D",out id)&&id!=Guid.Empty?id.ToString("D"):game.guid;
    }
    internal static string Art(Game g){
        if(records.Count==0)return null;
        if(records.ContainsKey(g.id))return ArtFile(g.id);
        string key=g.source=="Xbox"?NativeStores160.KeyOf("Xbox",(g.token??"").Split('!')[0]):"";
        return records.ContainsKey(key)?ArtFile(key):ArtFile("guid_"+g.guid);
    }
    internal static bool Info(Game g){return g!=null&&(g.id.StartsWith("utility_",StringComparison.Ordinal)||NativeStores160.IsEpicExtra178(g));}
    internal static string Progress(Game g){
        Record row;
        return records.TryGetValue(g.id,out row)&&row.total>0&&row.total<=100000&&row.unlocked<=row.total?
            (row.unlocked<0?"—":row.unlocked.ToString())+" / "+row.total:"";
    }
    internal static void Load(){
        if(!Library.LocalFile(Manifest,8<<20))return;
        byte[] blob=ProtectedData.Unprotect(File.ReadAllBytes(Manifest),salt,DataProtectionScope.CurrentUser);
        var data=new JavaScriptSerializer{MaxJsonLength=8<<20}.Deserialize<Record[]>(Encoding.UTF8.GetString(blob));
        if(data==null||data.Length>20000)throw new InvalidDataException("Invalid art index");
        records=data.ToDictionary(x=>x.id,StringComparer.Ordinal);
    }
    internal static IEnumerable<Game> Tools(){
        foreach(string app in tools){
            Record row;
            if(records.TryGetValue("utility_"+app,out row))
                yield return new Game(row.id,row.name,"Steam","","",null){token=app};
        }
    }
    static string Key(ConsoleLibrary80.Entry row){
        if(row.source=="Steam"&&tools.Contains(row.storeId))return "utility_"+row.storeId;
        string key=NativeStores160.KeyOf(row.source,row.storeId);
        return key==""?"guid_"+row.id:key;
    }
    internal static int Import(){
        string dir=Path.GetDirectoryName(Root);
        if(!Library.LocalFolder(Path.GetDirectoryName(dir)))throw new IOException();
        Directory.CreateDirectory(dir);
        if(!Library.LocalFolder(dir))throw new IOException();
        Directory.CreateDirectory(Root);
        if(!Library.LocalFolder(Root))throw new IOException();
        string baseDir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),@"Playnite\library\files");
        string file=ConsoleLibrary80.FileName;
        if(!Library.LocalFile(file,16<<20))throw new InvalidDataException("Luma export unavailable");
        var raw=File.ReadAllText(file);
        var cat=ConsoleLibrary80.Parse(raw);
        // Older exports keep a total even when the player's progress was unknown.
        var doc=new JavaScriptSerializer{MaxJsonLength=16<<20,RecursionLimit=9}.Deserialize<ConsoleLibrary80.Document>(raw);
        var totals=doc.games.Where(x=>x!=null&&x.id!=null&&x.total>0&&x.total<=100000)
            .GroupBy(x=>x.id,StringComparer.OrdinalIgnoreCase).ToDictionary(x=>x.Key,x=>x.First().total,StringComparer.OrdinalIgnoreCase);
        var rows=new List<Record>();
        int written=0;
        long budget=1024L<<20;
        foreach(var pair in cat.items.Values.GroupBy(Key).Where(x=>x.Count()==1)){
            var row=pair.First();
            int total;totals.TryGetValue(row.id,out total);
            rows.Add(new Record{id=pair.Key,previous=row.id,name=row.name,total=total,unlocked=row.unlocked});
            if(!ConsoleLibrary80.Allowed(row.cover,baseDir)||!Library.LocalFile(row.cover,8<<20))continue;
            string outPath=ArtFile(pair.Key);
            if(File.Exists(outPath))continue;
            try{
                byte[] data=File.ReadAllBytes(row.cover);
                if(data.Length>budget||data.Length<32||data.Length>8<<20)continue;
                if(!(data[0]==255&&data[1]==216&&data[2]==255)&&!NativeStores160.EmbeddedPng160(data))continue;
                using(var stream=new FileStream(outPath,FileMode.CreateNew,FileAccess.Write))stream.Write(data,0,data.Length);
                budget-=data.Length;++written;
            }catch(IOException){}
        }
        if(rows.Count==0)throw new InvalidDataException("No unambiguous records");
        string json=new JavaScriptSerializer{MaxJsonLength=8<<20}.Serialize(rows);
        byte[] bytes=ProtectedData.Protect(Encoding.UTF8.GetBytes(json),salt,DataProtectionScope.CurrentUser);
        string tmp=Path.Combine(Root,Guid.NewGuid().ToString("N")+".tmp");
        using(var stream=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write))stream.Write(bytes,0,bytes.Length);
        if(File.Exists(Manifest)){
            if(!Library.LocalFile(Manifest,8<<20))throw new IOException();
            File.Replace(tmp,Manifest,null);
        }else File.Move(tmp,Manifest);
        Console.WriteLine("Local art index: {0} records, {1} covers copied",rows.Count,written);
        return 0;
    }
}
