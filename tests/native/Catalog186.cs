using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using System.Text.RegularExpressions;

internal static partial class NativeStores160 {
    static void Assert186(bool result,string message){if(!result)throw new InvalidDataException(message);}
    static void Refused186(Action action){
        try{action();}catch(InvalidDataException){return;}catch(XmlException){return;}
        throw new InvalidDataException("Invalid input accepted");
    }
    static string XmlTest186(IEnumerable<Title> titles){
        return "<response><game_count>"+titles.Count()+"</game_count><games>"+String.Concat(titles.Select(t=>
            "<message><appid>"+t.token+"</appid><name>"+System.Security.SecurityElement.Escape(t.name)+
            "</name><playtime_forever>89</playtime_forever></message>"))+"</games></response>";
    }
    const string CsvHeaders186="App name,App title,Version,Is DLC\r\n";
    static void FormatTests186(){
        int skipped;
        var input=XmlTest186(new[]{new Title("Steam","46","Faro & Luz"),new Title("Steam","46","Faro & Luz"),
            new Title("Steam","431960","Wallpaper")});
        var games=SteamXml186(input,out skipped);
        Assert186(games.Length==1&&games[0].name=="Faro & Luz"&&skipped==2,"Steam filtering");
        Refused186(()=>SteamXml186(input.Replace("3</game_count>","2</game_count>"),out skipped));
        Refused186(()=>SteamXml186("<!DOCTYPE response>"+input,out skipped));
        Refused186(()=>SteamXml186(input.Replace("46","04"),out skipped));
        Refused186(()=>SteamXml186(input.Replace("<appid>46","<appid>2</appid><appid>46"),out skipped));
        Refused186(()=>SteamXml186(input.Replace("Faro &amp; Luz","https://example.invalid/"),out skipped));
        var rows=EpicCsv186(CsvHeaders186+"App,\"Faro, \"\"Luz\"\"\",v2,False\r\nAddon,X,1,True\nEmpty,Otro,,False",out skipped);
        Assert186(rows.Length==1&&skipped==2&&rows[0].name=="Faro, \"Luz\"","CSV quoting and DLC");
        foreach(var bad in new[]{"../app,Kit,1,False","Game,\"Incomplete,1,False","Game,Kit,1,0","Game,Kit,1,False,extra",
            "Game,Kit,1,False\nGame,Other,1,False","Game,Kit,1,False\rjunk","Game,https://example.invalid/,1,False"}){
            Refused186(()=>EpicCsv186(CsvHeaders186+bad,out skipped));
        }
        Console.WriteLine("PASS Steam XML and Epic CSV fixtures, duplicate, DLC, tools, DTD, paths, links and incomplete data");
    }
    static void AddSynthetic186(string docs){
        string path=Path.Combine(docs,"Luma","epic.csv");
        File.WriteAllText(path,CsvHeaders186+"AppA,Estrella,1,False");
        var plan=Prepare186(0,"Epic",false,docs,new Title[0]);
        Assert186(plan.cards.Length==1&&!HasExports186(0),"Preview wrote data");
        File.WriteAllText(path,CsvHeaders186+"AppB,Estrella,1,False");
        Assert186(!Commit185(plan),"Changed file");
        plan=Prepare186(0,"Epic",false,docs,new Title[0]);
        Assert186(Commit185(plan)&&!Commit185(plan),"First save or replay");
        File.WriteAllText(path,CsvHeaders186+"AppA,Estrella,1,False\nAppB,Estrella,1,False");
        plan=Prepare186(0,"Epic",false,docs,new Title[0]);
        Assert186(plan.known==1&&plan.cards.Length==1&&Commit185(plan),"Merge interrupted");
        File.Delete(path);
    }
    static void VerifySynthetic186(string docs){
        var mapped=new Dictionary<string,Title>();
        AddExports186(mapped,new HashSet<string>(),"Epic");
        Assert186(mapped.Count==2&&HasExports186(0)&&!HasExports186(1),"Reload or player separation");
        string profile=Path.Combine(Path.GetDirectoryName(home),"players.json");
        var undo=Prepare186(0,"Epic",true,docs,new Title[0]);
        Assert186(undo.cards.Length==1&&undo.cards[0].token=="AppA","Wrong checkpoint");
        File.WriteAllText(profile,Json().Serialize(new ClassicHost.Options{seat=1}));
        var other=new Dictionary<string,Title>();
        AddExports186(other,new HashSet<string>(),"Epic");
        Assert186(other.Count==0&&!Commit185(undo),"Unexpected player");
        File.WriteAllText(profile,Json().Serialize(new ClassicHost.Options{seat=0}));
        Assert186(Commit185(undo)&&!Commit185(undo),"Undo or replay");
        mapped.Clear();AddExports186(mapped,new HashSet<string>(),"Epic");
        Assert186(mapped.Count==1&&mapped.Values.Single().token=="AppB","Previous index changed");
        Assert186(Prepare186(0,"Epic",true,docs,new Title[0]).cards.Length==0,"Second rollback");
        Console.WriteLine("PASS reload, player isolation, stale review, backup and rollback");
    }
    // A test-only XML fixture built from the user's approved Luma metadata.
    // Never identify this as a first-party export or proof of ownership.
    static void LocalFormat186(string docs,bool restart){
        var reference=ConsoleLibrary80.Read().items.Values.Where(t=>t.source=="Steam"&&KeyOf("Steam",t.storeId)!="")
            .Select(t=>new Title("Steam",t.storeId,t.name)).ToArray();
        Assert186(reference.Length>0,"Need local Steam reference");
        var current=Products185();
        var keys=new HashSet<string>(current.Select(c=>c.Key));
        int absent=reference.Count(t=>!keys.Contains(t.Key));
        if(!restart){
            string path=Path.Combine(docs,"Luma","steam.xml");
            File.WriteAllText(path,XmlTest186(reference));
            var plan=Prepare186(0,"Steam",false,docs,current);
            Assert186(plan.cards.Length==absent&&plan.known+plan.cards.Length==reference.Length,"Missing or repeated product");
            if(absent>0)Assert186(Commit185(plan),"Steam local fixture save");
            File.Delete(path);
            Console.WriteLine("PASS simulated Steam export from private reference, known={0} new={1}",plan.known,plan.cards.Length);
        }else{
            Assert186(absent==0&&keys.Count==current.Length,"Steam receiver lost products");
            Console.WriteLine("PASS simulated Steam export after restart, matching={0} missing={1}",reference.Length,absent);
        }
    }
    static void Main(string[] args){
        var dir=new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
        bool restart=args[1]=="restart",local=args[0]=="local";
        Assert186(dir.Parent.Name=="build"&&Regex.IsMatch(dir.Name,"^catalog-lab-[a-f0-9]{32}$")&&
            home==Path.Combine(dir.FullName,"Preview","Stores")&&!File.Exists(archive)&&!File.Exists(rescued184),"Private lab only");
        string docs=Path.Combine(dir.FullName,"Documents");
        if(!restart){
            Directory.CreateDirectory(Path.Combine(docs,"Luma"));
            FormatTests186();AddSynthetic186(docs);
        }else VerifySynthetic186(docs);
        if(local)LocalFormat186(docs,restart);
    }
}
