using System;
using System.Linq;
using System.IO;
using Game=NativeLibrary159.Entry;
using Library=NativeLibrary159;

// Entirely synthetic. Never opens a service, process, connection, drive,
// installed catalog or user profile, including in the negative scenarios.
internal static partial class ClassicRemote {
    internal static bool Check(){
        int passes=0;
        Action<bool,string> ok=(pass,checkName)=>{
            if(!pass)throw new InvalidOperationException("Moonlight: "+checkName);
            passes++;
        };
        Action<Action,string> reject=(action,caseName)=>{
            bool rejected=false;
            try{action();}catch(InvalidDataException){rejected=true;}
            ok(rejected,caseName);
        };
        ok(Issue183("Computer lab.invalid has not been paired.")==SyncIssue183.Pairing,"client needs pairing");
        ok(Issue183("No se pudo conectar con el host") == SyncIssue183.Offline,"offline host");
        ok(SyncHint183(Issue183("unknown client lab.invalid")).IndexOf("lab.invalid",StringComparison.Ordinal)<0,"hide raw client messages");
        var handheld=new Edition110("handheld","stream,emulators");
        var desktop=new Edition110("desktop","stream");
        ok(Handheld(handheld)&&!Handheld(desktop)&&Desktop(desktop)&&!Desktop(handheld),"edition");
        ok(!Handheld(new Edition110("handheld","emulators")),"client optional");
        foreach(string bad in new[]{"0.0.0.0","127.0.0.1","8.8.8.8","10.1.2.3:22","10.1.2.3:65535","10.1.2.3 --help","10.1.2.3\n","10.0.0.256","10.0.1","host.example"})
            ok(!Private(bad),"private host validation");
        var p=new Profile{address="10.4.3.2:50489",resolution="1920x1200",fps=120,mbps=35,audio="stereo",codec="AV1",
            adaptive=true,hdr=true,localAudio=false,multi=true,overlay=false};
        var stamp=Json().Serialize(p);
        var primary=new Game("steam_71","Órbita ★","Steam","","",()=>{throw new InvalidOperationException();});
        var id=Guid.ParseExact(primary.guid,"D");
        string label=Title(primary.name,id);
        var row=ParseLabel(label);
        ok(Valid(p)&&row.name==primary.name&&row.id=="s"+id.ToString("N").Substring(0,16),"classic title encoding");
        var csv=Header+"\r\n\"Desktop\",0,false,false,false,false,\"\"\r\n\""+label+"\",8,true,false,false,true,\"\"\r\n";
        var source=ParseList(p,csv,true);
        var games=Cards(source,p);
        var empty=ParseList(p,Header,true);
        ok(Summary186(source,null,p).Contains("Sincroniza"),"initial stream list");
        ok(Summary186(source,source,p).Contains("lista actual"),"verified cached labels");
        ok(Summary186(empty,source,p).Contains("Sincroniza"),"last published title removed");
        ok(Summary186(empty,empty,p).Contains("Sin juegos"),"empty paired catalog");
        var revised=ParseList(p,csv.Replace(label,Title("New name",id)),true);
        ok(Summary186(revised,source,p).Contains("Sincroniza"),"shared title renamed");
        var selected=new Client{path="test",major=6,profile=p};
        ok(Matches186(selected,selected)&&!Matches186(selected,new Client{path="other",major=6,profile=p})
            &&!Matches186(selected,null),"client selection changed during check");
        ok(Issue183("Este equipo no se ha enlazado")==SyncIssue183.Pairing,"localized unpaired hint");
        ok(!Readable186(new byte[33]),"invalid stream artwork");
        ok(games.Length==1&&Streamed(games[0])&&games[0].start!=null&&games[0].name==primary.name,"visible entry");
        ok(Cards(ParseList(p,csv.Replace(",false,true,\"\"",",true,true,\"\""),true),p).Length==0,"hidden entry");
        ok(Cards(ParseList(p,label,false),p)[0].guid==games[0].guid,"plain fallback");
        reject(()=>ParseList(p,label+"\n"+label,false),"duplicate");
        reject(()=>ParseList(p,csv+"truncated",true),"incomplete response");
        reject(()=>ParseList(p,"Luma - Broken",false),"incomplete label");
        reject(()=>ParseLabel("Luma - ~000A [0000000000000000]"),"control character");
        reject(()=>ParseLabel("Luma - test\" --flag [0000000000000000]"),"flag injection");
        reject(()=>Arguments(p,row,"s0000000000000000",6,false,99,1000),"unmatched entry");
        ok(Cards(source,p)[0].id==games[0].id,"invalid updates leave last good catalog untouched");
        var changed=Json().Deserialize<Profile>(stamp);changed.address="10.1.2.3";
        ok(!Same(p,changed),"desktop changed during refresh");
        reject(()=>Cards(source,changed),"stale desktop");
        changed.codec="auto --foo";
        reject(()=>Arguments(changed,row,row.id,6,false,99,1000),"invalid quality");
        string high=Arguments(p,row,row.id,6,false,100,1000);
        var alternate=Json().Deserialize<Profile>(stamp);alternate.address="10.1.2.3";
        var second=Cards(ParseList(alternate,csv,true),alternate).Single();
        var solo=new PadOption{card=games[0].id,independent=false};
        var choice=Json().Deserialize<PadOption>(Json().Serialize(solo));
        ok(PadMode(choice,games[0])==false&&PadMode(choice,second)==null&&PadMode(null,games[0])==null&&
            PadFile(games[0])!=PadFile(second),"controller preference tied to a host and a game");
        reject(()=>PadFile(primary),"no local controller override");
        reject(()=>PadFile(new Game(@"stream_..\bad","Invalid","Moonlight","","",null)),"invalid controller preference key");
        ok(Arguments(p,row,row.id,6,false,100,1000,PadMode(choice,games[0]))==high.Replace(" --multi-controller"," --no-multi-controller")&&
            Arguments(p,row,row.id,6,false,100,1000,null)==high,"single seat and reset");
        alternate.multi=false;
        foreach(int version in new[]{5,6}){
            string normal=Arguments(alternate,row,row.id,version,true,21,60);
            string separate=Arguments(alternate,row,row.id,version,true,21,60,true);
            ok(normal.Contains(" --no-multi-controller")&&separate==normal.Replace(" --no-multi-controller"," --multi-controller")&&
                alternate.multi==false&&Json().Serialize(p)==stamp,"distinct players without changing the host profile");
        }
        var info=Start(new Client{path=@"C:\Programs\Moonlight.exe",profile=p,major=6},high);
        ok(!info.UseShellExecute&&info.Arguments.StartsWith("stream "+p.address+" \""+label+"\"")&&info.Arguments.Contains("--multi-controller")&&
           info.Arguments.Contains("--video-codec AV1")&&info.Arguments.Contains("--bitrate 35000"),"launch");
        ok(Arguments(p,row,row.id,6,true,60,1000).Contains("--resolution 1280x800 --fps 60 --bitrate 15000"),"battery");
        ok(Arguments(p,row,row.id,6,true,15,1000).Contains("--resolution 1280x720 --fps 60 --bitrate 8000"),"low battery");
        ok(Arguments(p,row,row.id,6,false,100,40).Contains("--resolution 1280x720 --fps 60 --bitrate 8000"),"slow link");
        var legacy=Arguments(p,row,row.id,5,false,100,1000);
        ok(!legacy.Contains("overlay")&&!legacy.Contains("hdr")&&legacy.Contains("--video-codec auto")&&Json().Serialize(p)==stamp,"version five and stable profile");
        var session=new Session{game=games[0],image=info.FileName,pid=41,birth=9876};
        ok(Matches(session,info.FileName,41,9876)&&!Matches(session,info.FileName,41,9877)&&
           !Matches(session,info.FileName,42,9876)&&!Matches(session,"other",41,9876)&&!Matches(null,info.FileName,41,9876),"process identity");
        ok(Missing(desktop,true,true,true)!=""&&Missing(handheld,false,true,true)!=""&&Missing(handheld,true,false,true)!=""&&
           Missing(handheld,true,true,false)!=""&&Missing(handheld,true,true,true)=="","missing emulator resources");
        var saves=new Saves{root=@"D:\Saves",volume=Guid.NewGuid().ToString("N")};
        ok(!SaveReady(saves,new string[0],x=>null)&&!SaveReady(saves,new[]{@"D:\",@"F:\"},x=>saves.volume)&&
           SaveReady(saves,new[]{@"F:\"},x=>x==@"F:\Saves\.luma-volume"?saves.volume:null),"volume identity");
        string exe=@"C:\Programs\Luma.exe";
        var app=ProposedApp(primary,exe);
        var list=new HostList{apps=new[]{app}};
        var restored=Json().Deserialize<HostList>(Json().Serialize(list));
        ok(!Publishable(games[0])&&Authorized(id,exe,restored)&&!Authorized(Guid.NewGuid(),exe,restored),"published game");
        ok(!Authorized(id,exe,new HostList{apps=new[]{app,app}}),"duplicate publication");
        app["elevated"]=true;ok(!Authorized(id,exe,list),"elevated publication");
        app["elevated"]=false;app["detached"]=new[]{Command(id,exe)+" --other"};
        ok(!Authorized(id,exe,list),"modified launch target");
        string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Playnite");
        var prior=new System.Collections.Generic.Dictionary<string,object>{
            {"name","Playnite"},{"cmd",""},{"uuid",id.ToString("D")},{"working-dir",folder},{"allow-client-commands",false},
            {"detached",new[]{"\""+Path.Combine(folder,"Playnite.FullscreenApp.exe")+"\" --startfullscreen --hidesplashscreen"}}};
        var other=new System.Collections.Generic.Dictionary<string,object>{{"name","Desktop"},{"uuid",Guid.NewGuid().ToString("D")}};
        var oldHost=new HostList{apps=new[]{other,prior}};
        string unchanged=Json().Serialize(oldHost);
        var change=LibraryProposal(oldHost,exe);
        ok(change!=null&&unchanged==Json().Serialize(oldHost)&&Object.Equals(change["uuid"],prior["uuid"])&&
            ((string[])change["detached"]).Single()=="\""+exe+"\" --biblioteca-luma"&&
            ParseLabel((string)change["name"]).name=="Biblioteca","preview one replacement and preserve original");
        ok(LibraryProposal(new HostList{apps=new[]{prior,prior}},exe)==null&&
           LibraryProposal(new HostList{apps=new[]{prior,change}},exe)==null,"no duplicate launcher");
        other["uuid"]=prior["uuid"];ok(LibraryProposal(oldHost,exe)==null,"reject ambiguous UUID");
        other["uuid"]=Guid.NewGuid().ToString("D");
        prior["prep-cmd"]=new[]{"custom"};ok(LibraryProposal(oldHost,exe)==null,"preserve custom startup entry");
        prior.Remove("prep-cmd");prior["allow-client-commands"]=true;ok(LibraryProposal(oldHost,exe)==null,"no delegated commands");
        prior["allow-client-commands"]=false;prior["detached"]=new[]{"not-the-launcher"};
        ok(LibraryProposal(oldHost,exe)==null,"require existing trusted command");
        CheckHost185(ok);
        Console.WriteLine("Moonlight / emulator checks: "+passes);
        return true;
    }
}
