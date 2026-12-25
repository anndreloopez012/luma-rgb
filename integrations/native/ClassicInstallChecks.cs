using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Keys=System.Windows.Forms.Keys;
using Entry=NativeLibrary159.Entry;

internal sealed partial class ClassicInstall {
    internal static bool Check(){
        Action<bool,string> expect=(ok,text)=>{if(!ok)throw new InvalidOperationException("Instalación · "+text);};
        NativeStores160.ListChecks176(expect);
        CatalogFlowChecks176(expect);
        var id="Test_21";
        string data=@"{""game"":{""app_name"":""Test_21"",""title"":""Faro"",""is_dlc"":false},""manifest"":{""app_name"":""Test_21"",""disk_size"":6500000000,""download_size"":2100000000,""is_preloaded"":false}}";
        var valid=ParsePlan(data,id);
        expect(valid!=null&&valid.app==id&&valid.size==6500000000,"manifest");
        expect(ParsePlan(data,"Otra")==null&&ParsePlan(data.Replace("false","true"),id)==null,"edition");
        expect(ParsePlan(data.Replace("6500000000","0"),id)==null&&ParsePlan("[]",id)==null,"invalid size");
        foreach(var name in new[]{"--url","a/b","a b","NUL","A&x","x\" a","COM1","a:","."})expect(!Id(name),"reject unsafe ID");
        foreach(var path in new[]{@"R:\Windows",@"Q:\Juegos",@"R:\Juegos\..",@"R:\Juegos\aux.exe",@"R:\Juegos\$x",@"R:\Juegos\A.","R:\\Games\\A\" x"})
            expect(!Allowed(path,@"R:\"),"reject unsafe target");
        expect(Command(valid,@"R:\Epic Games")==@"-y install Test_21 --base-path ""R:\Epic Games"" --game-folder Test_21 --skip-dlcs --skip-sdl","arguments");
        expect(Command(valid,@"R:\Windows")==null&&Command(valid,@"R:\Juegos\..")==null,"blocked destination");
        expect(Enough(valid.size+GiB,valid.size)&&!Enough(valid.size+GiB-1,valid.size),"free space");
        expect(Progress("Progress: 97,99%")==97&&Progress("Progress: 100%")==99&&Progress("no data")==-1,"progress");
        expect(Progress("Progress: 120%")==-1&&Progress("Progress: 100.1%")==-1&&Progress("progress: 12.5 %")==12,"strict progress");
        using(var stream=new Transfer()){
            stream.Report("Progress: 64.0%");stream.Report("Progress: 32%");stream.Report("missing");
            expect(stream.percent==64,"late transfer sample");
            stream.Dispose();stream.Report("Progress: 98%");expect(stream.percent==64,"stopped transfer sample");
        }
        var libs=EpicPaths("DefaultAppInstallLocation=R:/Epic/",@"{""InstallationList"":[{""InstallLocation"":""P:/Apps/Uno""}]}");
        expect(libs.SequenceEqual(new[]{@"R:\Epic",@"P:\Apps"}),"Epic libraries");
        var steam=new Entry("steam_32","Faro","Steam","","",null){token="32"};
        const string code="9ABCDEF12345",family="Microsoft.Demo_abcdefghijkl3";
        var product=new NativeStores160.Product{id=code,family=family};
        var request=new Receipt{game=new Entry(NativeStores160.KeyOf("Xbox",code),"Faro","Xbox","","",null){token=code}};
        var local=new Entry("xbox_local","Faro","Xbox","","",()=>""){token=family+"!Game"};
        expect(!request.Matches(local),"no resolution by name");
        request.xboxFamily=NativeStores160.XboxFamily(code,product);
        expect(request.Matches(local),"resolved package");
        local.token="Microsoft.Other_abcdefghijkl3!Game";
        expect(!request.Matches(local)&&!request.Matches(request.game),"different or pending package");
        request.xboxFamily=NativeStores160.XboxFamily("9ABCDEF12346",product);
        expect(request.xboxFamily=="","wrong product");
        request.xboxFamily=NativeStores160.XboxFamily(family,null);
        local.token=family+"!Second";
        expect(request.Matches(local),"direct family");
        var now=DateTime.UtcNow;
        var r=new Receipt{game=steam,state=State.Pending,seen=now};
        Func<int,int,string> acf=(flags,downloaded)=>"\"AppState\"\n{\n\"appid\" \"32\"\n\"StateFlags\" \""+flags+"\"\n"+
            "\"BytesToDownload\" \"1000\"\n\"BytesDownloaded\" \""+downloaded+"\"\n}";
        Func<int,int,NativeStores160.SteamSample> sample=(flags,downloaded)=>NativeStores160.ReadSteamSample(acf(flags,downloaded),"32");
        r.Update(now,false,sample(512,730));expect(r.state==State.Paused&&r.percent==73,"pause");
        r.Update(now,false,sample(1024,1000));expect(r.state==State.Progress&&r.percent==99&&!r.text.Contains("100 %"),"pending verification");
        r.Update(now.AddMinutes(5),false,null);expect(r.state==State.Unknown&&!r.busy,"stale transfer");
        r.state=State.Pending;r.Update(now,true,null);expect(r.percent==100&&r.state==State.Done,"recognized game");
        var nowPlaying=new Receipt{game=steam,state=State.Pending,seen=now};
        nowPlaying.Update(now,false,sample(1024,420));
        nowPlaying.Update(now.AddSeconds(15),false,null);expect(nowPlaying.percent==42,"atomic manifest refresh");
        nowPlaying.Update(now.AddMinutes(4),false,sample(1024,420));
        expect(nowPlaying.tracked&&nowPlaying.stalled&&nowPlaying.Status=="Sin cambios","no false progress");
        nowPlaying.Update(now.AddMinutes(5),false,sample(1024,421));
        expect(nowPlaying.percent==42&&!nowPlaying.stalled,"sub-percent progress");
        using(var restart=new ClassicInstall(new Grid(),()=>{},()=>{},s=>{},true,()=>{})){
            var cards=new[]{steam};
            restart.library180=()=>cards;
            restart.Downloads();
            int ticket=restart.version;
            var seen=new[]{sample(512,480)};
            restart.ApplySteam180(ticket-1,cards,seen);
            restart.ApplySteam180(ticket,cards.ToArray(),seen);
            restart.ApplySteam180(ticket,cards,new[]{sample(6,420),sample(4,500),sample(1024,1100)});
            expect(restart.receipts.Count==0,"stale scan or stale byte totals");
            restart.Input(Keys.Down);
            string command=restart.rows[restart.cursor].name;
            restart.ApplySteam180(ticket,cards,seen);
            restart.ApplySteam180(ticket,cards,seen);
            expect(restart.receipts.Count==1&&restart.receipts[0].state==State.Paused&&
                restart.receipts[0].percent==48&&restart.rows[restart.cursor].name==command,"resume desk and preserve focus");
            restart.Input(Keys.Up);restart.Input(Keys.Up);restart.Input(Keys.Enter);
            expect(restart.page=="receipt"&&restart.selected.job==null,"observed transfer only");
            restart.Input(Keys.Escape);
            expect(restart.page=="desk"&&restart.receipts.Count==1,"receipt returns to desk");
        }
        using(var monitor=new ClassicInstall(new Grid(),()=>{},()=>{},s=>{},true)){
            var foreign=NativeStores160.ReadSteamSample(acf(512,480).Replace("32","33"),"33");
            expect(!monitor.AttachSteam(steam,foreign),"foreign manifest");
            expect(!monitor.AttachSteam(steam,sample(1024,1200)),"invalid byte counts");
            expect(!monitor.AttachSteam(steam,NativeStores160.ReadSteamSample(acf(512,480).Replace("}","\"appid\" \"34\"\n}"),"32")),"ambiguous ID");
            expect(monitor.AttachSteam(steam,sample(512,480)),"existing download");
            var followed=monitor.selected;
            expect(followed.job==null&&followed.state==State.Paused&&followed.percent==48&&monitor.receipts.Count==1&&
                !monitor.rows.Any(x=>x.name=="Cancelar descarga"),"passive pause");
            followed.Update(DateTime.UtcNow.AddMinutes(4),false,null);monitor.Paint(false);
            monitor.Input(Keys.Down);monitor.Input(Keys.Enter);
            expect(followed.state==State.Pending&&followed.job==null&&monitor.page=="receipt","resume tracking without store");
            followed.Update(DateTime.UtcNow,false,sample(1024,600));
            expect(followed.state==State.Progress&&followed.percent==60,"adopted progress");
            string staging=acf(1024,1000).Replace("}","\"BytesToStage\" \"75\"\n\"BytesStaged\" \"30\"\n}");
            followed.Update(DateTime.UtcNow,false,NativeStores160.ReadSteamSample(staging,"32"));
            expect(followed.percent==40&&followed.text.StartsWith("Preparando archivos"),"separate staging phase");
            followed.Update(DateTime.UtcNow,true,null);expect(followed.state==State.Done,"completed after reattachment");
        }
        int exits=0;
        var body=new Grid();
        using(var view=new ClassicInstall(body,()=>exits++,()=>{},s=>{},true)){
            view.game=new Entry("epic_test","Faro","Epic","","",null){token=id};
            view.disks=new[]{new Disk{root=@"R:\",suggested=@"R:\Games",free=5*GiB,total=20*GiB},new Disk{root=@"P:\",suggested=@"P:\Epic Games",free=17*GiB,total=50*GiB}};
            view.plan=valid;view.SelectDisk(0);view.Show("location",0);
            body.Measure(new Size(1920,1080));body.Arrange(new Rect(0,0,1920,1080));body.UpdateLayout();
            expect(!view.rows.Any(x=>x.name=="Instalar juego base"),"insufficient storage");
            view.Input(Keys.Right);expect(view.drive==1&&view.folder==@"P:\Epic Games","select disk");
            view.Input(Keys.Down);view.Input(Keys.Enter);expect(view.page=="folders","folder page");
            view.Input(Keys.Escape);expect(view.folder==@"P:\Epic Games","keep folder");
            view.Input(Keys.Down);view.Input(Keys.Down);view.Input(Keys.Enter);expect(view.page=="direct"&&view.cursor==0,"confirmation");
            view.Input(Keys.Enter);expect(view.page=="location"&&view.receipts.Count==0,"cancel is default");
            view.Input(Keys.Escape);expect(!view.Active&&exits==1,"return");
            expect(view.Create(steam,null)!=null&&view.Create(steam,null)==null,"duplicate");
            view.Downloads();view.Input(Keys.Enter);expect(view.page=="receipt","submission details");
            view.Input(Keys.Escape);expect(view.page=="desk","return to downloads");
            view.Input(Keys.Escape);expect(exits==2&&!view.Active&&view.list.Children.Count==0&&view.summary.Children.Count==0,"back clears download controls");
            using(var job=new Transfer())expect(!job.CanCancel&&!job.Cancel(),"no unrelated process can be stopped");
        }
        return true;
    }
}
