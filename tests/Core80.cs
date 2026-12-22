using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Security.Cryptography;

partial class Luz {
    internal static void Test80(Action<bool,string> check){
        var path=Environment.GetEnvironmentVariable("LUMA_TEST_CATALOG");
        if(!String.IsNullOrEmpty(path)){
            var games=ConsoleLibrary80.Parse(File.ReadAllText(path)).items;
            var art=games.Values.Where(t=>!String.IsNullOrEmpty(t.cover)).Take(8).ToArray();
            foreach(var a in art)check(ConsoleLibrary80.Cover(a)!=null,"Cover decoding");
            Console.WriteLine("Local catalog games="+games.Count+" installed="+games.Values.Count(a=>a.installed)+" decoded="+art.Length);
        }
        check(HubServer.Permission("arm")==0&&HubServer.Permission("mouse")==64&&HubServer.Permission("type")==64,"Direct input requires permission");
        check(SafeTarget120(Action120.Move,1,1,1)&&SafeTarget120(Action120.Move,0,0,1),"Move cursor while Luma is open");
        check(SafeTarget120(Action120.Click,1,2,1)&&!SafeTarget120(Action120.Click,2,1,1)&&!SafeTarget120(Action120.Click,1,0,1),"Focus another app, protect Luma");
        check(!SafeTarget120(Action120.Wheel,1,2,1)&&!SafeTarget120(Action120.Wheel,2,1,1)&&SafeTarget120(Action120.Wheel,2,2,1),"Wheel targets");
        check(!SafeTarget120(Action120.Keyboard,1,2,1)&&!SafeTarget120(Action120.Keyboard,0,2,1)&&SafeTarget120(Action120.Keyboard,2,1,1),"Typing restricted to foreground outside Luma");
        Action120 action;
        var click=MousePacket120("right",out action);
        int inputSize=IntPtr.Size==8?40:28,flagsAt=IntPtr.Size+12;
        check(click.Length==inputSize*2&&action==Action120.Click&&click[flagsAt]==8&&click[flagsAt+inputSize]==16,"Paired right click");
        var movement=MousePacket120("-400,205",out action);
        check(movement.Length==inputSize&&action==Action120.Move&&BitConverter.ToInt32(movement,IntPtr.Size)==-400&&BitConverter.ToInt32(movement,IntPtr.Size+4)==205,"Signed deltas");
        check(MousePacket120("401,0",out action)==null&&MousePacket120("bogus",out action)==null&&MousePacket120("left,1",out action)==null,"Reject invalid mouse input");
        check(BitConverter.ToInt32(MousePacket120("wheelDown",out action),IntPtr.Size+8)==-120&&action==Action120.Wheel,"Signed wheel");
        check(Unicode100("Hola ¡Sí! 🎮").Length==12*2*(IntPtr.Size==8?40:28),"UTF16 typing");
        check(Unicode100("")==null&&Unicode100("abc\n")==null&&Unicode100(new string('x',301))==null&&Unicode100("\ud800")==null,"Reject malformed text");
        foreach(var pair in new[]{"Intel Arc|Intel","GeForce|NVIDIA","Ryzen|AMD","Radeon|AMD","Logitech G|Logitech","USB|Otro"}){
            var fields=pair.Split('|');check(Compatibility100.Brand(fields[0])==fields[1],"Hardware "+fields[1]);
        }
        var gpu=new Dictionary<string,int>{{"pid_1_luid_0_eng0",22},{"pid_2_luid_0_eng0",21},{"pid_2_luid_1_eng0",33},{"bad",99}};
        check(Compatibility100.Peak(gpu)==43,"Peak by engine and adapter");
        check(!Compatibility100.Peak(new Dictionary<string,int>()).HasValue,"Unavailable GPU omitted");
        string report=Summary100(new[]{new Item511{group="Audio",name="private-serial Logitech",detail="sensitive"}},new[]{"private-route","ps"},20);
        check(!report.Contains("private")&&!report.Contains("sensitive")&&report.Contains("Logitech"),"Report allows known labels only");
        var now=DateTime.UtcNow;
        check(RecentFailure80(now.AddMinutes(-2),now)&&!RecentFailure80(now.AddMinutes(-6),now),"No restart loop");
        const string guid="d6764b3d-4b11-48da-890f-25fb4a03bbcd";
        string doc=Json4(new{version=1,games=new object[]{new{id=guid,name="Demo",installed=true,cover=@"C:\private.jpg",unlocked=31,total=10},new{id="invalid",name="Invalid"}},events=new object[]{new{id="x",kind="play",title="Demo"},new{id="x",kind="command"}}});
        var cat=ConsoleLibrary80.Parse(doc);
        check(cat.items.Count==1&&cat.items.Values.First().total==-1,"Invalid totals and ID");
        check(cat.events.Length==1&&cat.events[0].kind=="play","Notices allowlist");
        var item=new Shortcut{game=cat.items.First().Value,target=@"C:\secret",name="Demo",cover=true};
        var exposed=Json4(item);
        check(!exposed.Contains("secret")&&!exposed.Contains("private")&&exposed.Contains("Demo"),"Private fields stay local");
        check(!ConsoleLibrary80.Allowed(@"C:\temp\file.jpg",@"C:\temp\data"),"Cover confinement");
        check(!ConsoleLibrary80.Allowed(@"C:\temp\..\file.png",@"C:\temp"),"Traversal");
        check(!ConsoleLibrary80.Allowed("https://example.org/img.jpg",@"C:\temp"),"No remote images");
        bool rejected=false;try{ConsoleLibrary80.Parse("{\"version\":2}");}catch(InvalidDataException){rejected=true;}
        check(rejected,"Version");
        var pad1=new LivePad62{player132=1,outputStatus="ready",hidden=true,virtualOn=true};
        var pad2=new LivePad62{player132=2,outputStatus="ready",hidden=true,virtualOn=true};
        check(ReadyPlayers152(new[]{pad1,pad2})==2&&ReadyPlayers152(new[]{pad1,pad1})==1,"Independent assignments");
        pad2.outputNeutral=true;
        check(ReadyPlayers152(new[]{pad1,pad2})==1,"Inactive player");
        pad2.outputNeutral=false;pad2.hidden=false;
        check(ReadyPlayers152(new[]{pad1,pad2})==1,"Exclude duplicate physical route");
        var lite152=new Edition110("desktop","mobile");
        check(!VisibleCheck152(lite152,"playnite",false,false)&&VisibleCheck152(lite152,"mobile",false,false)&&VisibleCheck152(lite152,"recovery",false,false),"Minimal desktop");
        check(!VisibleCheck152(lite152,"steam",false,false)&&VisibleCheck152(lite152,"steam",true,false),"Optional store");
        check(ControllerHealth80(new LivePad62[0])=="idle","No player");
        check(ControllerHealth80(new[]{new LivePad62{outputStatus="ready",hidden=false,virtualOn=true}})=="attention","Unfiltered output");
        check(ControllerHealth80(new[]{new LivePad62{outputStatus="ready",hidden=true,virtualOn=true}})=="ok","Filtered");
        var p=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        var backup=new Backup80{desktop=Json4(LocalDeck60(p)),values=new List<Saved80>{new Saved80{name="Color",number=121},new Saved80{name="ProfilesV2",list=new[]{"Test"}}}};
        var b=Protect80(backup);
        check(Unseal80(b).values[0].number==121&&!Encoding.UTF8.GetString(b).Contains("ProfilesV2"),"Account recovery");
        b[b.Length-1]^=1;rejected=false;
        try{Unseal80(b);}catch(CryptographicException){rejected=true;}check(rejected,"Corrupt backup");
        check(!Setting80("HubAddress")&&!Setting80("Run")&&Setting80("Map11")&&!Setting80("Map12"),"Settings allowlist");
        TestRecovery119(check);
        var release=new Releases80.Release{version="8.0",branch="dist/luma-8.0-playnite-1.13.0",files=new[]{new Releases80.Part{name="Luma-Bundle-80.exe",size=3,sha256="BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD"}}};
        check(Releases80.Valid(release),"Valid version");
        var patch=new Releases80.Release{version="15.2.1",branch="dist/luma-15.2.1-playnite-1.23.0",
            files=new[]{new Releases80.Part{name="Luma-Bundle-1521.exe",size=3,sha256=release.files[0].sha256}}};
        check(Releases80.Valid(patch)&&LumaSetup115.Registration.FileLabel152(patch.version)=="15.2.1.0","Accept unique patch release");
        foreach(var bad in new[]{"15.2.0","15.2.00","15.2.12.0","15.2.1\n","15.2.12345","15/2.1"})
            check(!LumaSetup115.Registration.ValidLabel152(bad),"Refuse ambiguous patch labels");
        check(Releases80.Verify(release.files[0],new MemoryStream(Encoding.UTF8.GetBytes("abc"))),"Valid download");
        check(!Releases80.Verify(release.files[0],new MemoryStream(Encoding.UTF8.GetBytes("xyz"))),"Tampered download");
        release.core=new Releases80.Part{name="Luma.exe",size=3,sha256=release.files[0].sha256};
        check(Releases80.Valid(release),"Optional signed core");
        release.core.name="alternate.exe";check(!Releases80.Valid(release),"Fixed payload identity");release.core=null;
        var tmp=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"LumaTest-"+Guid.NewGuid().ToString("N"))).FullName;
        string live=Path.Combine(tmp,"live"),candidate=Path.Combine(tmp,"next"),rollbackFile=Path.Combine(tmp,"previous");
        try{
            File.WriteAllText(live,"v1");File.WriteAllText(candidate,"v2");string hash=Core100.Digest(candidate);
            check(!Core100.Swap(live,candidate,rollbackFile,"invalid",()=>true)&&File.ReadAllText(live)=="v1","Reject changed update");
            check(!Core100.Swap(live,candidate,rollbackFile,hash,()=>false)&&File.ReadAllText(live)=="v1"&&File.ReadAllText(candidate)=="v2","Rollback on timeout");
            bool crashed=false;
            try{Core100.Swap(live,candidate,rollbackFile,hash,()=>{throw new IOException();});}catch(IOException){crashed=true;}
            check(crashed&&File.ReadAllText(live)=="v1","Rollback on startup exception");
            check(Core100.Swap(live,candidate,rollbackFile,hash,()=>true)&&File.ReadAllText(live)=="v2"&&File.ReadAllText(rollbackFile)=="v1","Healthy update keeps rollbackFile");
        }finally{foreach(string f in new[]{live,candidate,rollbackFile})if(File.Exists(f))File.Delete(f);Directory.Delete(tmp);}
        release.files[0].name="../setup.exe";check(!Releases80.Valid(release),"Reject traversals");
    }
}
