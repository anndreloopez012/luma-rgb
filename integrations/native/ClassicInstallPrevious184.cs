using System;
using System.Linq;
using System.Threading.Tasks;
using Keys=System.Windows.Forms.Keys;
using Store184=NativeStores160;

internal sealed partial class ClassicInstall {
    const int PreviousChoice184=8;
    Store184.Previous184 previous184;

    async void OpenPrevious184(){
        if(disposed||page!="catalog"||savingList)return;
        int token=++version;
        listChoice=PreviousChoice184;previous184=null;listReview=null;listIssue="";
        Show("catalog-wait",0);
        if(test)return;
        Store184.Previous184 rows=null;
        string issue="";
        try{rows=await Task.Run(()=>Store184.ReviewPrevious184());}
        catch{issue="No se pudo comprobar el índice local. Se mantiene la biblioteca actual.";}
        if(disposed||token!=version||page!="catalog-wait")return;
        previous184=rows;listIssue=issue;Show("catalog-review",0);
    }
    async void RecoverPrevious184(){
        if(disposed||test||savingList||page!="catalog-review"||previous184==null)return;
        int token=++version;
        var reviewed=previous184;
        bool ok=false;savingList=true;Show("catalog-save",0);
        try{ok=await Task.Run(()=>Store184.ConfirmPrevious184(reviewed));}
        catch{ok=false;}
        finally{savingList=false;}
        if(disposed||token!=version)return;
        previous184=null;
        if(!ok){
            listIssue="No se pudo guardar la copia. Revisa si ya hay una importación o si faltan permisos.";
            Show("catalog-review",0);return;
        }
        Close();refresh();notice("Fichas recuperadas en este equipo. Revisa «Comparar biblioteca».");
    }
    void PreviousScreen184(){
        title.Text="Recuperar fichas de Luma";title.ToolTip=title.Text;
        var plan=previous184;
        if(page=="catalog-wait"){
            Summary("ESTE PC","Revisando…","Buscando las fichas que Luma ya guardó en tu cuenta de Windows.");
            Row("Cancelar","Volver sin cambiar la biblioteca","Volver",Back);return;
        }
        if(plan==null||plan.full||plan.exists||plan.cards.Length==0){
            bool imported=plan!=null&&(plan.full||plan.exists);
            Summary("ESTE PC",imported?"Ya importada":"Sin recuperar",listIssue!=""?listIssue:
                imported?"La biblioteca actual ya conserva una importación. Puedes comprobar qué fichas se detectan sin ella.":
                    "No se encontraron fichas anteriores de Luma. También puedes importar tus listas de tienda.");
            Row("Volver a las listas","Se conserva la biblioteca actual","Volver",Back);
            if(imported)Row("Comparar biblioteca","Consultar el origen de cada ficha","Revisar",()=>{Lists176(7);OpenReconcile183();});
            return;
        }
        if(page=="catalog-items"){
            Row("Volver al resumen","No se guardará nada hasta confirmar","Volver",Back);
            foreach(var card in plan.cards)Row(card.name,card.source+"   ·   Ficha guardada en este PC","Resumen",Back);
            return;
        }
        Summary("SOLO FICHAS",plan.cards.Length+" fichas",
            plan.localCount+" detectadas en este PC\n"+plan.addedPrior+" más del índice anterior\n"+plan.addedExport+" más de la exportación\n\nSe guardan títulos e identificadores. Cada tienda comprueba las licencias.");
        Row("Cancelar","Salir sin cambiar tu biblioteca","Volver",Back);
        Row("Revisar las fichas","Recorrer los títulos antes de guardar","Revisar",()=>Show("catalog-items",0));
        Row("Conservar en Luma","Añade "+plan.Added+" fichas. No instala juegos ni modifica perfiles.","Guardar",RecoverPrevious184);
    }
    static void PreviousChecks184(ClassicInstall panel,Action layout,Action<bool,string> check){
        Store184.PreviousChecks184(check);
        panel.Input(Keys.PageDown);panel.Input(Keys.PageDown);panel.Input(Keys.Up);panel.Input(Keys.Enter);layout();
        check(panel.listChoice==PreviousChoice184&&panel.page=="catalog-wait","explicit local Luma rescue");
        int token=panel.version;
        panel.Input(Keys.Escape);
        check(panel.cursor==8&&panel.page=="catalog"&&panel.version>token,"cancel local Luma review");
        panel.Input(Keys.Enter);
        panel.previous184=new Store184.Previous184{full=true};panel.Show("catalog-review",0);layout();
        check(panel.rows.Count==2&&panel.cursor==0,"never overwrite full migration");
        panel.previous184=new Store184.Previous184{addedPrior=6,addedExport=1,
            cards=Enumerable.Range(1,7).Select(n=>new Store184.Title("Steam",n.ToString(),"Encuentro "+n)).ToArray()};
        panel.Show("catalog-review",0);layout();
        check(panel.rows.Count==3&&panel.cursor==0&&panel.rows[0].name=="Cancelar","local recovery starts at cancel");
        panel.Input(Keys.Down);panel.Input(Keys.Enter);panel.Input(Keys.PageDown);layout();
        check(panel.page=="catalog-items"&&panel.rows.Count==8&&panel.cursor==5&&
            panel.summary.Children.OfType<System.Windows.Controls.TextBlock>().Any(t=>t.Text.Contains("Encuentro 5")),
            "review previous titles by controller");
        panel.Input(Keys.Escape);panel.Input(Keys.Escape);
        check(panel.page=="catalog"&&panel.cursor==8&&panel.previous184==null&&panel.receipts.Count==0,
            "leave recovery without store activity");
        panel.Input(Keys.PageUp);panel.Input(Keys.PageUp);
    }
}
