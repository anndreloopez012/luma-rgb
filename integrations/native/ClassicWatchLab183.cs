using System;
using System.IO;
using System.Linq;
using System.Windows.Controls;
using Keys183=System.Windows.Forms.Keys;
using Entry183=NativeLibrary159.Entry;
using Stores183=NativeStores160;

// The profile lab executes each half in its own process. Fake cards have no
// launch commands and no store callbacks. Both runs use the real user DPAPI.
internal sealed partial class ClassicInstall {
    internal static void WatchLab183(string root,bool seed,Action<bool,string> check){
        Func<string,string,Entry183> game=(store,id)=>new Entry183(Stores183.KeyOf(store,id),store+" prueba",store,"","",null){token=id};
        var cards=new[]{game("GOG","4100012345"),game("Xbox","9TEST1234567"),game("Epic","Luma_Test_183"),game("Steam","32")};
        string file=Path.Combine(root,"downloads-1.dat");
        using(var view=new ClassicInstall(new Grid(),()=>{},()=>{throw new Exception("unexpected refresh");},s=>{},true)){
            if(seed){
                view.Observe183(0,root,cards);
                foreach(var item in cards){
                    var row=new Receipt{game=item,state=State.Pending,seen=DateTime.UtcNow,percent=93};
                    view.receipts.Add(row);view.Accepted183(row);
                }
                string value=File.ReadAllText(file);
                check(Decode183(value,0).Length==3&&view.receipts[3].requested183==0,"only applicable store requests are persisted");
                bool invalid=false;
                try{Decode183(value,1);}catch(System.Security.Cryptography.CryptographicException){invalid=true;}
                check(invalid,"another seat cannot interpret the watch file");
                return;
            }
            view.Observe183(0,root,cards);
            check(view.receipts.Count==3&&view.receipts.All(r=>r.state==State.Pending&&r.job==null&&r.percent==-1),
                "passive requests recovered without old progress or jobs");
            view.Observe183(1,root,cards);
            check(view.receipts.Count==0,"switch to empty guest");
            view.Observe183(0,root,cards.Concat(new[]{cards[1]}).ToArray());
            check(view.receipts.Count==2&&view.receipts.All(r=>r.game.source!="Xbox"),"ambiguous Xbox identity skipped");
            view.SaveWatch183();
            check(Decode183(File.ReadAllText(file),0).Length==3,"temporary ambiguity survives a second write");
            view.Observe183(0,root,cards);
            check(view.receipts.Count==3&&view.deferred183.Count==0,"store reappears without profile change");
            view.Downloads();view.Input(Keys183.Enter);
            check(view.page=="receipt"&&view.selected.game==cards[0]&&view.rows.Any(x=>x.name=="Dejar de seguir")&&
                !view.rows.Any(x=>x.name=="Cancelar descarga"),"controller actions are scoped to the observer");
            view.Input(Keys183.Down);view.Input(Keys183.Enter);
            check(view.page=="desk"&&view.receipts.Count==2&&Decode183(File.ReadAllText(file),0).Length==2,
                "remove from watch without contacting store");
            view.Observe183(1,root,cards);
            var records=Decode183(File.ReadAllText(file),0);
            records[0].ticks=DateTime.UtcNow.AddDays(-8).Ticks;
            Smart115.Atomic(file,Encode183(records,0));
            view.Observe183(0,root,cards);
            check(view.receipts.Count==1&&view.receipts[0].game==cards[1],"old requests expire without affecting another store");
            var late=view.receipts.Single();
            late.xboxFamily="Luma.Demo_abcdefghijklm";
            check(!view.AwaitPackage183(late,false,"error")&&!view.AwaitPackage183(late,true,"")&&
                view.AwaitPackage183(late,true,"windows pending"),"only an accepted job awaiting registration enters the watch");
            late.Update(DateTime.UtcNow.AddMinutes(4),false,null);
            check(!late.busy&&Passive183(late,DateTime.UtcNow)&&!Passive183(late,DateTime.UtcNow.AddHours(7)),
                "slow download is passive and has bounded polling");
            var installed=new Entry183(late.game.id,"Instalado","Xbox","","",()=>""){token=late.game.token};
            installed.token=late.xboxFamily+"!App";
            view.Observe183(0,root,new[]{installed});
            check(late.state==State.Done&&Decode183(File.ReadAllText(file),0).Length==0,"late Xbox completion on catalogue refresh");
            Smart115.Atomic(file,"broken");
            view.SaveWatch183();
            check(File.ReadAllText(file)=="broken"&&view.watchPath=="","concurrent change preserved");
            view.Observe183(1,root,cards);view.Observe183(0,root,cards);
            check(view.receipts.Count==0&&view.watchPath=="","corrupt state ignored");
            Console.WriteLine("PASS download recovery: GOG, Xbox, Epic, separate player, controller removal, expiry and conflicting change");
        }
    }
}
