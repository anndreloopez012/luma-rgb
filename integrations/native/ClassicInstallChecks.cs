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
        r.Update(now,false,"En pausa   ·   73 % según Steam");expect(r.state==State.Paused&&r.percent==73,"pause");
        r.Update(now,false,"Transferencia   ·   100 % según Steam");expect(r.state==State.Progress&&r.percent==99,"pending verification");
        r.Update(now.AddMinutes(5),false,"");expect(r.state==State.Unknown&&!r.busy,"stale transfer");
        r.state=State.Pending;r.Update(now,true,"");expect(r.percent==100&&r.state==State.Done,"recognized game");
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
