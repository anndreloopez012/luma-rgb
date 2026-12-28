using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using Library187=NativeLibrary159;

// Only the one-time importer sees original GUIDs, names of database files or
// absolute source paths. The player only consults native IDs and hashed art.
public static partial class CatalogTransfer181 {
    const string DetailsFile=@"Art\facts187.dat",DetailsSalt="Luma.DetailArchive.187";
    public sealed class Fact187 {
        public string id,genre,developer,publisher,year,rating,wall,description;
    }
    static string Wall187(string id){return @"Art\"+Library187.NativeHash(id)+".wall";}
    static string Clean187(string input,int max){
        if(String.IsNullOrEmpty(input))return "";
        var value=ClassicMetadata.Plain(input,max);
        return value.Length<=max?value:value.Substring(0,Char.IsHighSurrogate(value[max-1])?max-1:max);
    }
    static bool Safe187(Fact187 fact){
        return fact!=null&&!String.IsNullOrEmpty(fact.id)&&fact.id.Length<=144&&!HasPath(fact.id)&&
            fact.genre!=null&&fact.genre.Length<=60&&fact.developer!=null&&fact.developer.Length<=144&&
            fact.publisher!=null&&fact.publisher.Length<=144&&fact.description!=null&&fact.description.Length<=18000&&
            (String.IsNullOrEmpty(fact.wall)||fact.wall=="1")&&
            Regex.IsMatch(fact.year??"",@"\A(?:[12][0-9]{3})?\z")&&Regex.IsMatch(fact.rating??"",@"\A(?:[0-9]{1,2}|100)?\z");
    }
    static void Capture187(string target,Dictionary<string,string> keys,Manifest index){
        if(Environment.GetEnvironmentVariable("LUMA_STAGE_DETAILS187")!="1")return;
        var input=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"details187.bin");
        var records=Open<Fact187[]>(input,"Luma.DetailInput.187",16*MB);
        Need(records!=null&&records.Length<=20000,"Invalid descriptive library.");
        var seen=new HashSet<string>();
        var facts=new List<Fact187>();
        string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),@"Playnite\library\files");
        long budget=1024L*MB;
        foreach(var fact in records){
            string key;
            if(fact==null||fact.id==null||!keys.TryGetValue(fact.id,out key))continue;
            Guid previous;
            Need(Guid.TryParseExact(fact.id,"D",out previous)&&seen.Add(key),"Ambiguous detail identity.");
            var name=fact.wall;fact.wall="";
            if(!String.IsNullOrEmpty(name)){
                Guid file;
                Need(Regex.IsMatch(name,@"\A[a-fA-F0-9-]{36}\.(?:jpg|png|jpeg)\z",RegexOptions.IgnoreCase)&&
                    Guid.TryParseExact(Path.GetFileNameWithoutExtension(name),"D",out file),"Unexpected background name.");
                var path=Path.Combine(root,previous.ToString("D"),name);
                var data=Read(path,16*MB);
                Need(data.Length<=budget&&data.Length>=32&&
                    (data[0]==255&&data[1]==216&&data[2]==255||NativeStores160.EmbeddedPng160(data)||
                    BitConverter.ToUInt32(data,0)==0x46464952&&BitConverter.ToUInt32(data,8)==0x50424557&&
                    BitConverter.ToUInt32(data,4)==data.Length-8),"Invalid background.");
                Write(target,Wall187(key),data,index,16*MB);
                Need(ClassicArt.Read(Path.Combine(target,Wall187(key)),"thumbnail")!=null,"Undecodable background.");
                budget-=data.Length;fact.wall="1";index.walls187++;
            }
            fact.id=key;fact.description=Clean187(fact.description,18000);
            fact.genre=Clean187(fact.genre,60);
            fact.developer=Clean187(fact.developer,144);fact.publisher=Clean187(fact.publisher,144);
            Need(Safe187(fact),"Invalid fields in library details.");
            facts.Add(fact);
        }
        Need(facts.Count==keys.Count,"Not every migrated title has a unique matching record. Check the library export.");
        Write(target,DetailsFile,Seal(facts,DetailsSalt),index,16*MB);
        index.facts187=facts.Count;
    }
    static Fact187[] ReadFacts187(string root){
        var data=Open<Fact187[]>(Path.Combine(root,DetailsFile),DetailsSalt,16*MB);
        Need(data!=null&&data.Length>0&&data.Length<=20000&&data.All(Safe187)&&
            data.Select(x=>x.id).Distinct(StringComparer.Ordinal).Count()==data.Length,"Unexpected details index.");
        return data;
    }
    static string VerifyDetails187(string root,HashSet<string> names,HashSet<string> ids,Manifest index){
        int walls=names.Count(k=>k.EndsWith(".wall",StringComparison.Ordinal));
        Need(index.walls187==walls&&names.Contains(DetailsFile)==(index.facts187>0),"Missing detail assets.");
        if(index.facts187==0){Need(walls==0,"Unbound details.");return "";}
        var facts=ReadFacts187(root);
        Need(facts.Length==ids.Count&&index.facts187==ids.Count&&facts.All(f=>ids.Contains(f.id)&&
            names.Contains(Wall187(f.id))==(f.wall=="1"))&&facts.Count(f=>f.wall=="1")==walls,"Details or background mismatch.");
        return " details="+facts.Length+" backgrounds="+walls+" genres="+facts.Count(x=>x.genre!="")+
            " descriptions="+facts.Count(x=>x.description!="")+" release-years="+facts.Count(x=>!String.IsNullOrEmpty(x.year));
    }
    static volatile Dictionary<string,Fact187> active187=new Dictionary<string,Fact187>();
    static readonly string home187=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Preview");
    internal static void Attach187(){
        active187=File.Exists(Path.Combine(home187,DetailsFile))?
            ReadFacts187(home187).ToDictionary(x=>x.id,StringComparer.Ordinal):new Dictionary<string,Fact187>();
    }
    static Fact187 Find187(Library187.Entry game){
        Fact187 found;
        if(active187.Count==0||game==null)return null;
        if(active187.TryGetValue(game.id,out found))return found;
        var key=game.source=="Xbox"?NativeStores160.KeyOf("Xbox",(game.token??"").Split('!')[0]):"";
        return active187.TryGetValue(key,out found)?found:null;
    }
    internal static void TestRuntime187(Library187.Entry[] games){
        if(active187.Count==0)return;
        var matched=new HashSet<string>();
        int backgrounds=0;
        foreach(var game in games){
            var fact=Find187(game);
            if(fact==null)continue;
            matched.Add(fact.id);
            var details=new ClassicMetadata();
            Supplement187(game,details);
            Need((String.IsNullOrEmpty(fact.description)||details.description==fact.description)&&
                (String.IsNullOrEmpty(fact.genre)||details.originalGenre==fact.genre)&&
                (String.IsNullOrEmpty(fact.year)||details.year==fact.year),"Inconsistent native details.");
            if(fact.wall!="1")continue;
            string path=Background187(game);
            Need(Library187.LocalFile(path,16*MB)&&ClassicArt.Read(path,"thumbnail")!=null,"Missing native background.");
            backgrounds++;
        }
        Need(matched.Count==active187.Count,"Not every retained detail is available to the native engine.");
        Console.WriteLine("PASS native details by identity={0}, decoded native backgrounds={1}",matched.Count,backgrounds);
    }
    internal static string Background187(Library187.Entry game){
        var f=Find187(game);
        return f!=null&&f.wall=="1"?Path.Combine(home187,Wall187(f.id)):"";
    }
    internal static void Supplement187(Library187.Entry game,ClassicMetadata result){
        var f=Find187(game);
        if(f==null)return;
        if(!String.IsNullOrEmpty(f.year))result.year=f.year;
        if(f.genre!=""){result.originalGenre=f.genre;result.genre=ClassicMetadata.Genre(f.genre);}
        if(f.description!="")result.description=f.description;
        if(f.developer!="")result.developer=f.developer;
        if(f.publisher!="")result.publisher=f.publisher;
        if(!String.IsNullOrEmpty(f.rating))result.rating=f.rating+" / 100";
    }
}
