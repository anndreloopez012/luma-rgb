using System;
using System.Linq;
using Keys=System.Windows.Forms.Keys;
using Store186=NativeStores160;
using Move186=NativeStores160.Move185;

internal sealed partial class ClassicInstall {
    bool exports186;
    void ExportMenu186(){
        exports186=true;exchange185=null;listIssue="";Show("catalog-review",0);
    }
    bool BackExport186(){
        if(!exports186||listChoice!=PortableChoice185||page!="catalog-review"&&page!="catalog-wait")return false;
        ++version;
        if(page=="catalog-wait"||exchange185!=null)ExportMenu186();
        else PortableMenu185();
        return true;
    }
    void ExportScreen186(string who){
        title.Text="Exportaciones de tiendas";title.ToolTip=title.Text;
        var plan=exchange185;
        if(plan==null){
            Summary(who,listIssue==""?"Tus archivos":"Revisar archivo",listIssue!=""?listIssue:
                "Usa archivos propios en Documentos\\Luma. Las tiendas validan las licencias. Steam se vincula a la cuenta activa y Epic al jugador actual.");
            Row("Volver a Biblioteca portátil","Conservar la biblioteca actual","Volver",PortableMenu185);
            Row("Steam   ·   steam.xml","GetOwnedGames en XML con títulos de juegos","Revisar",()=>ReviewPortable185(Move186.Import,"Steam"));
            Row("Epic   ·   epic.csv","Legendary   ·   list-games --csv para Windows","Revisar",()=>ReviewPortable185(Move186.Import,"Epic"));
            Row("Deshacer última lista de Steam","Solo la importación XML de esta cuenta y jugador","Revisar",()=>ReviewPortable185(Move186.Remove,"Steam"));
            Row("Deshacer última lista de Epic","Solo la importación CSV de este jugador","Revisar",()=>ReviewPortable185(Move186.Remove,"Epic"));
            return;
        }
        bool undo=plan.mode==Move186.Remove;
        int count=plan.cards.Length;
        var data=plan.external;
        Summary(data.store.ToUpperInvariant()+"   ·   "+who,count==0?"Sin novedades":count+" fichas",
            undo?(count==0?"No hay una importación pendiente de deshacer.":"Se retirarán solo las fichas de la última importación. No se borran juegos ni archivos."):
            plan.known+" ya presentes\n"+data.skipped+" omitidas\n\nConfirma solo si reconoces los juegos. El archivo no acredita licencias.");
        Row("Cancelar","Mantener la biblioteca como está","Volver",ExportMenu186);
        if(count==0)return;
        Row("Revisar títulos","Ver la tienda y el identificador de cada juego","Explorar",()=>Show("catalog-items",0));
        Row(undo?"Deshacer importación":"Añadir fichas",undo?"Recuperar la lista anterior":"Se conserva la lista anterior. No se instalan juegos.","Confirmar",ConfirmPortable185);
    }
    static void ExportChecks186(ClassicInstall panel,Action layout,Action<bool,string> check){
        panel.Input(Keys.Down);panel.Input(Keys.Down);panel.Input(Keys.Down);panel.Input(Keys.Enter);layout();
        check(panel.exports186&&panel.cursor==0&&panel.rows.Count==5,"store exports are optional");
        panel.Input(Keys.Down);panel.Input(Keys.Enter);layout();
        check(panel.page=="catalog-wait","store snapshot only on request");
        panel.exchange185=new Store186.Exchange185{external=new Store186.External186{store="Steam"},mode=Move186.Import,
            cards=Enumerable.Range(1,7).Select(i=>new Store186.Title("Steam",i.ToString(),"Noche "+i)).ToArray()};
        panel.Show("catalog-review",0);layout();
        check(panel.rows.Count==3&&panel.rows[0].name=="Cancelar","review Steam export starts on cancel");
        panel.Input(Keys.Down);panel.Input(Keys.Enter);panel.Input(Keys.PageDown);layout();
        check(panel.cursor==5&&panel.page=="catalog-items","review a second page with controller");
        panel.Input(Keys.Escape);panel.Input(Keys.Escape);layout();
        check(panel.exports186&&panel.cursor==0&&panel.rows.Count==5&&panel.exchange185==null,"B returns to the store list");
        panel.Input(Keys.Down);panel.Input(Keys.Down);panel.Input(Keys.Enter);layout();
        int old=panel.version;
        panel.Input(Keys.Escape);layout();
        check(panel.exports186&&panel.page=="catalog-review"&&panel.version>old,"ignore cancelled Epic response");
        panel.Input(Keys.Escape);layout();
        check(!panel.exports186&&panel.cursor==0&&panel.receipts.Count==0,"back to portable without store activity");
    }
}
