using System;
using System.Linq;
using System.Threading.Tasks;
using Keys=System.Windows.Forms.Keys;
using Move185=NativeStores160.Move185;
using Store185=NativeStores160;

internal sealed partial class ClassicInstall {
    const int PortableChoice185=9;
    Store185.Exchange185 exchange185;
    int PortablePlayer185{get{return test?0:watchSeat;}}
    void PortableMenu185(){
        listChoice=PortableChoice185;exchange185=null;listIssue="";listReview=null;exports186=false;
        Show("catalog-review",0);
    }
    async void ReviewPortable185(Move185 mode,string store=null){
        if(disposed||savingList||page!="catalog-review"||listChoice!=PortableChoice185)return;
        int ticket=++version,seat=PortablePlayer185;
        Show("catalog-wait",0);
        if(test)return;
        Store185.Exchange185 result=null;
        string error="";
        try{result=await Task.Run(()=>store==null?Store185.ReviewMove185(seat,mode):
            Store185.ReviewExport186(seat,store,mode==Move185.Remove));}
        catch{error=store=="Steam"?"Comprueba la cuenta activa y Documentos\\Luma\\steam.xml. Usa GetOwnedGames con include_appinfo.":
            store=="Epic"?"Revisa Documentos\\Luma\\epic.csv. Usa la lista de juegos en UTF-8 exportada por Legendary.":
            mode==Move185.Export?"Revisa Documentos. Si ya existe una copia, muévela antes de exportar.":
            mode==Move185.Remove?"No se pudo verificar el índice de este jugador. Se conserva sin cambios.":
            "Revisa el archivo, su integridad y el número de jugador. Usa la misma ranura en ambos equipos.";}
        if(disposed||ticket!=version||page!="catalog-wait")return;
        exchange185=result;listIssue=error;Show("catalog-review",0);
    }
    async void ConfirmPortable185(){
        if(disposed||savingList||test||page!="catalog-review"||exchange185==null)return;
        int ticket=++version;
        var review=exchange185;
        bool saved=false;savingList=true;Show("catalog-save",0);
        try{saved=await Task.Run(()=>Store185.Commit185(review));}
        catch{saved=false;}
        finally{savingList=false;}
        if(disposed||ticket!=version)return;
        exchange185=null;
        if(!saved){listIssue="La copia o el jugador cambiaron. Comprueba el archivo y los permisos.";Show("catalog-review",0);return;}
        Close();
        if(review.mode!=Move185.Export)refresh();
        if(review.external!=null&&review.mode==Move185.Remove){notice("Última importación de "+review.external.store+" deshecha.");return;}
        notice(review.mode==Move185.Export?"Copia creada en Documentos\\Luma\\"+Store185.File185(review.seat):
            review.mode==Move185.Remove?"Índice portátil retirado. Se conservan los juegos y la copia.":"Fichas añadidas a J"+(review.seat+1)+". La tienda comprueba las licencias.");
    }
    void PortableScreen185(){
        int slot=PortablePlayer185;
        string who="JUGADOR "+(slot+1);
        title.Text="Biblioteca portátil";title.ToolTip=title.Text;
        if(page=="catalog-wait"){
            Summary(who,"Verificando…","Comprobando títulos, tiendas e identificadores de producto.");
            Row("Cancelar","Salir sin aplicar cambios","Volver",Back);return;
        }
        if(slot<0||slot>7){
            Summary("PERFIL","Sin acceso","Comprueba que puedas guardar los ajustes del jugador.");
            Row("Volver","No se modificó la biblioteca","Volver",Back);return;
        }
        if(exports186&&page!="catalog-items"){ExportScreen186(who);return;}
        string file=Store185.File185(slot);
        var plan=exchange185;
        if(plan==null){
            Summary(who,listIssue==""?"Entre equipos":"Revisa la copia",listIssue!=""?listIssue:
                "Documentos\\Luma\\"+file+"\n\nCopia el archivo a la misma carpeta del otro PC. Usa el mismo jugador. Contiene títulos e ID visibles, sin cuentas ni partidas.");
            Row("Volver a las listas","Conservar la biblioteca actual","Volver",Back);
            Row("Exportar fichas","Steam, Epic, GOG y Xbox   ·   "+file,"Revisar",()=>ReviewPortable185(Move185.Export));
            Row("Importar fichas","Solo de una copia de confianza   ·   "+file,"Revisar",()=>ReviewPortable185(Move185.Import));
            Row("Exportaciones de tiendas","Leer tus listas de Steam o Epic y deshacer la importación","Abrir",ExportMenu186);
            if(!test&&Store185.HasPortable185(slot))Row("Retirar índice portátil","Conservar la copia y los juegos instalados","Revisar",()=>ReviewPortable185(Move185.Remove));
            return;
        }
        if(page=="catalog-items"){
            Row("Volver al resumen","Ningún cambio hasta confirmar","Volver",Back);
            foreach(var card in plan.cards)Row(card.name,card.source+"   ·   "+card.token,"Resumen",Back);
            return;
        }
        bool export=plan.mode==Move185.Export,remove=plan.mode==Move185.Remove;
        int total=plan.cards.Length;
        string breakdown=String.Join("   ·   ",plan.cards.GroupBy(t=>t.source).Select(s=>s.Key+" "+s.Count()));
        Summary(who,total==0?"Sin novedades":total+" fichas",breakdown+"\n\n"+(export?
            "Títulos e ID visibles en "+file+". Comparte la copia solo con tus equipos.":remove?
            "Se retiran solo las fichas incorporadas desde el archivo portátil para este jugador.":
            plan.known+" ya presentes o repetidas. La tienda validará cada licencia. No se inicia ninguna descarga."));
        Row("Cancelar","No aplicar cambios","Volver",PortableMenu185);
        if(total==0)return;
        Row("Revisar títulos","Comprobar los juegos de cada tienda","Explorar",()=>Show("catalog-items",0));
        Row(export?"Guardar copia":remove?"Retirar índice":"Añadir fichas",
            export?"Documentos\\Luma\\"+file:"Solo para J"+(slot+1)+"   ·   Tus partidas se conservan","Confirmar",ConfirmPortable185);
    }
    static void PortableChecks185(ClassicInstall panel,Action layout,Action<bool,string> check){
        panel.Input(Keys.PageDown);panel.Input(Keys.PageDown);panel.Input(Keys.Enter);layout();
        check(panel.listChoice==9&&panel.cursor==0&&panel.rows.Count==4,"portable catalog opens in review, closed by default");
        ExportChecks186(panel,layout,check);
        panel.Input(Keys.Down);panel.Input(Keys.Enter);layout();
        check(panel.page=="catalog-wait","no automatic export");
        panel.exchange185=new Store185.Exchange185{mode=Move185.Import,known=10,
            cards=Enumerable.Range(1,7).Select(i=>new Store185.Title("Steam",i.ToString(),"Aurora "+i)).ToArray()};
        panel.Show("catalog-review",0);layout();
        check(panel.rows[0].name=="Cancelar"&&panel.rows.Count==3,"explicit consent for portable metadata");
        panel.Input(Keys.Down);panel.Input(Keys.Enter);panel.Input(Keys.PageDown);layout();
        check(panel.page=="catalog-items"&&panel.cursor==5,"inspect transferred cards with pad");
        panel.Input(Keys.Escape);panel.Input(Keys.Escape);
        check(panel.cursor==9&&panel.page=="catalog"&&panel.exchange185==null&&panel.receipts.Count==0,"cancel without transferring");
        panel.Input(Keys.PageUp);panel.Input(Keys.PageUp);
    }
}
