using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Keys=System.Windows.Forms.Keys;
// The fixture uses only in-memory titles and temporary view state.
using Store183=NativeStores160;

internal sealed partial class ClassicInstall {
    static void ReconcileFlow183(ClassicInstall panel,Action layout,Action<bool,string> check){
        var saved=Enumerable.Range(1,8).Select(id=>new Store183.Title("Steam",id.ToString(),"Demo "+id))
            .Concat(new[]{new Store183.Title("Xbox","Microsoft.A_abcdefghijkl3","Demo 1"),
                new Store183.Title("Epic","Test","Demo 1"),new Store183.Title("GOG","6","Demo 6")}).ToArray();
        var local=new[]{Store183.Card(saved[0],"",""),
            Store183.Card(new Store183.Title("Xbox","9ABCDEF12345","Demo 1"),"","")};
        var merged=saved.Where((s,i)=>i!=3).Select(x=>Store183.Card(x,"","")).ToArray();
        var known=new HashSet<string>{saved[8].Key,saved[6].Key};
        var report=Store183.Reconcile183(saved,local,merged,known);
        check(report.rows.Length==11&&report.Alias==1&&report.Lost==1&&report.Retained==8&&
            report.rows[3].missing&&!report.rows[6].local&&report.rows[8].alias&&!report.rows[9].local,
            "exact store keys only, missing products, Xbox aliases and migrated-only titles");
        bool refused=false;
        try{Store183.Reconcile183(saved.Concat(saved).ToArray(),local,merged,known);}catch(InvalidDataException){refused=true;}
        check(refused,"ambiguous migration is not an intact recovery");
        panel.Input(Keys.PageDown);panel.Input(Keys.PageDown);panel.Input(Keys.Up);panel.Input(Keys.Up);panel.Input(Keys.Enter);layout();
        check(panel.listChoice==7&&panel.page=="catalog-wait","read-only inventory runs only on request");
        int request=panel.version;
        panel.Input(Keys.Escape);
        check(panel.page=="catalog"&&panel.version>request&&panel.cursor==7,"late inventory ignored after cancellation");
        panel.Input(Keys.Enter);panel.Show("catalog-review",0);layout();
        check(panel.rows.Count==1,"new account without prior inventory");
        panel.inventory183=report;panel.Show("catalog-review",0);layout();
        check(panel.rows.Count==5&&panel.rows[3].name=="Steam","single overview page for all stores and return");
        panel.Input(Keys.Down);panel.Input(Keys.Down);panel.Input(Keys.Down);panel.Input(Keys.Enter);layout();
        check(panel.source183=="Steam"&&panel.rows.Count==9&&panel.rows[1].name=="Demo 4"&&panel.rows[8].name=="Demo 1",
            "missing cards first, retained next, local last");
        panel.Input(Keys.PageDown);panel.Input(Keys.Enter);layout();
        check(panel.selected183!=null&&panel.rows.Count==1,"inspect only one product");
        panel.Input(Keys.Escape);layout();
        check(panel.cursor==5&&panel.first==5&&panel.selected183==null,"detail returns to the selected product");
        panel.Input(Keys.Escape);layout();
        check(panel.cursor==3&&panel.rows.Count==5,"store overview preserves cursor");
        panel.Input(Keys.Escape);
        check(panel.page=="catalog"&&panel.cursor==7&&panel.inventory183==null&&panel.receipts.Count==0,"no install, no records retained");
        panel.Input(Keys.PageUp);panel.Input(Keys.PageUp);
    }
}
