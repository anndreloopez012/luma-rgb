using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

// Controller-only flow. The fixed filenames avoid launching a desktop file
// picker in fullscreen. Reading is opt-in and confirmation starts on Cancel.
internal sealed partial class ClassicInstall {
    NativeStores160.Review176 listReview;
    bool savingList;
    int listChoice;
    string listIssue="";
    bool xboxPicker188;
    void Lists176(int at){
        if(disposed||savingList)return;
        version++;listReview=null;listIssue="";inventory183=null;previous184=null;exchange185=null;xboxPicker188=false;Show("catalog",at);
    }
    void XboxSources188(int at){
        if(disposed||savingList)return;
        version++;listReview=null;listIssue="";listChoice=2;xboxPicker188=false;Show("catalog-xbox",at);
    }
    async void Examine176(int choice,bool xbox=false){
        if(disposed||page!=(choice==2?"catalog-xbox":"catalog")||savingList||xbox&&choice!=2)return;
        int token=++version;
        listChoice=choice;listReview=null;listIssue="";xboxPicker188=xbox;
        Show("catalog-wait",0);
        if(test)return;
        NativeStores160.Review176 result=null;
        string error="";
        try{result=await Task.Run(()=>choice==6?NativeStores160.BrowseSteam180():xbox?NativeStores160.BrowseXbox188():NativeStores160.ReviewList176(choice));}
        catch(NativeStores160.InvalidLine179 issue){
            error="Comprueba la línea "+issue.number+". Usa solo el identificador o un enlace oficial de la tienda, sin parámetros. Ningún juego ha cambiado.";
        }
        catch(FileNotFoundException){error="Comprueba el nombre del archivo y que esté disponible en Documentos\\Luma de este equipo.";}
        catch(InvalidOperationException){error=choice==2||choice==4?"Comprueba el archivo y el catálogo local de Xbox.":"Comprueba el formato de la lista y que la cuenta de Steam siga abierta.";}
        catch{error="Revisa el formato y los identificadores del archivo. No se añadió ningún título.";}
        if(disposed||token!=version||page!="catalog-wait")return;
        if(choice==6&&result==null)error="Abre Steam con tu cuenta y comprueba que el catálogo local esté disponible. No se ha añadido ningún juego.";
        if(xbox&&result==null)error="Comprueba que Xbox y GOG Galaxy hayan actualizado su catálogo o usa xbox.txt. Tu biblioteca no ha cambiado.";
        listReview=result;listIssue=error;
        Show("catalog-review",0);
    }
    async void Confirm176(){
        if(test||disposed||savingList||page!="catalog-review"||listReview==null)return;
        int token=++version;
        var current=listReview;
        savingList=true;Show("catalog-save",0);
        bool ok=false;
        try{ok=await Task.Run(()=>NativeStores160.ConfirmList176(current));}
        catch{ok=false;}
        finally{savingList=false;}
        if(disposed||token!=version)return;
        if(!ok){
            listReview=null;listIssue="La cuenta, el archivo o el permiso de escritura cambió. Vuelve a revisar la lista.";
            Show("catalog-review",0);return;
        }
        Close();refresh();
        notice(current.Remove?"Lista de "+current.Store+" retirada.":"Lista de "+current.Store+" actualizada.");
    }
    void StoreChoices188(NativeStores160.SteamPicker180 picker){
        string store=listReview.Store;
        bool xbox=store=="Xbox";
        int count=picker.picks.Count;
        int total=picker.candidates.Length;
        if(total==0){
            Summary(store.ToUpperInvariant(),"Sin novedades",xbox?
                "No hay más fichas de suscripción para PC en los catálogos locales de Xbox y GOG Galaxy. Puedes usar xbox.txt.":
                "No hay más fichas de Windows para revisar en este equipo. Puedes usar tu lista de Steam.");
            Row("Volver a las listas","Se conserva tu biblioteca","Volver",Back);return;
        }
        Summary(store.ToUpperInvariant()+"   ·   SIN VERIFICAR",count==0?"Elige tus juegos":count+" de "+total,xbox?
            "Fichas de suscripción guardadas por Galaxy. Algunos títulos pueden haber salido del catálogo.\n\nXbox comprobará el acceso al instalar.":
            "Son sugerencias de la cuenta activa y de paquetes del PC. Pueden incluir otros usuarios.\n\nSteam validará la licencia al instalar.");
        Action review=()=>{
            if(!picker.Stage(listReview))return;
            Show("catalog-review",0);
        };
        // Keep review within four controller presses even in a long catalog.
        // One fixed action and four games per page also keep the cursor stable.
        for(int i=0;i<total;i++){
            if(i%4==0){
                if(count==0)Row("Volver a las listas",total+" fichas disponibles · Ninguna seleccionada","Volver",Back);
                else Row("Revisar selección",count+" marcados · Todavía no se guardaron","Revisar",review);
            }
            var item=picker.candidates[i];
            bool on=picker.picks.Contains(item.token);
            Row(item.name,store+"   ·   "+item.token+(on?"   ·   Seleccionado":""),on?"Quitar":"Marcar",()=>{
                picker.at=cursor;
                if(picker.Toggle(listReview,item))Paint(false);
                else notice("Tu lista está llena. Retira una ficha antes de añadir otra.");
            });
        }
    }
    void CatalogScreen176(){
        title.Text="Recuperar biblioteca";title.ToolTip=title.Text;
        if(page=="catalog-epic"||page=="catalog-epic-detail"){EpicPage178();return;}
        if(page=="catalog-xbox"){
            Summary("XBOX   ·   WINDOWS","Añadir fichas","Revisa el catálogo local o usa un archivo propio. Tú decides qué fichas guardar. Xbox valida el acceso a cada juego.");
            Row("Catálogo de suscripción","Juegos para PC detectados en Xbox y GOG Galaxy","Explorar",()=>Examine176(2,true));
            Row("Xbox   ·   xbox.txt","Código, familia de paquete o enlace de Xbox o Microsoft Store","Revisar",()=>Examine176(2));
            Row("Volver a las listas","Conservar tu biblioteca","Volver",Back);
            return;
        }
        if(page=="catalog"){
            Summary("ARCHIVOS LOCALES","Tus listas","En Documentos\\Luma, guarda un ID o enlace oficial por línea en el TXT. Omite todo desde «?» o «#».\n\nRevisión local. Solo se guardan los ID que confirmes.");
            Row("Steam   ·   steam.json","Lista de juegos exportada con GetOwnedGames","Revisar",()=>Examine176(0));
            Row("Steam   ·   steam.txt","ID de juego o enlace de Steam Store o Comunidad","Revisar",()=>Examine176(1));
            Row("Xbox   ·   Catálogo o lista","Explorar fichas de suscripción o revisar xbox.txt","Abrir",()=>XboxSources188(0));
            Row("Retirar lista de Steam","Solo la lista añadida para la cuenta de Steam activa","Opciones",()=>Examine176(3));
            Row("Retirar lista de Xbox","Solo la lista añadida para este usuario de Windows","Opciones",()=>Examine176(4));
            Row("Epic   ·   Utilidades y complementos","Fichas locales independientes de tus juegos","Explorar",OpenEpic178);
            Row("Catálogo local de Steam","Juegos de Windows · Sin comprobar licencia","Explorar",()=>Examine176(6));
            Row("Comparar biblioteca","Qué fichas conservas gracias a la importación","Revisar",OpenReconcile183);
            Row("Recuperar fichas de Luma","Revisar el catálogo de este usuario de Windows","Revisar",OpenPrevious184);
            Row("Biblioteca portátil","Llevar tus fichas a otro PC o recuperar una copia","Abrir",PortableMenu185);
            return;
        }
        if(listChoice==ReconcileOption183&&page!="catalog-save"){ReconcileScreen183();return;}
        if(listChoice==PreviousChoice184&&page!="catalog-save"){PreviousScreen184();return;}
        if(listChoice==PortableChoice185&&page!="catalog-save"){PortableScreen185();return;}
        if(page=="catalog-wait"||page=="catalog-save"){
            Summary("BIBLIOTECA",savingList?"Guardando…":"Verificando…","Solo se procesan los identificadores. La tienda comprobará la licencia al instalar.");
            if(savingList)Row("Guardando cambios","Espera un momento","En curso",()=>{});
            else Row("Cancelar","Volver sin aplicar cambios","Volver",Back);
            return;
        }
        var result=listReview;
        if(result==null){
            Summary("ARCHIVOS LOCALES","Revisa la lista",listIssue);
            Row("Volver a las listas",listChoice==6||xboxPicker188?"Volver sin aplicar cambios":"Comprobar el nombre y el formato del archivo","Volver",Back);
            return;
        }
        var picker=result.picker180;
        if(picker!=null&&!picker.staged){StoreChoices188(picker);return;}
        string who=result.Store=="Steam"?"Cuenta activa de Steam":"Usuario actual de Windows";
        if(page=="catalog-items"){
            Row("Volver al resumen",who,"Volver",Back);
            foreach(var item in result.additions)Row(item.name,result.Store+"   ·   "+item.token,"Resumen",Back);
            return;
        }
        if(picker!=null){
            Summary(result.Store.ToUpperInvariant()+"   ·   SIN VERIFICAR","¿Añadir fichas?",result.additions.Length+" marcadas · "+who+".\n\nNo se instalan juegos ni se comprueban licencias.");
            Row("Cancelar","Volver sin cambiar tu biblioteca","Volver",Back);
            Row("Revisar los juegos","Ver los nombres e identificadores seleccionados","Revisar",()=>Show("catalog-items",0));
            Row("Cambiar selección","Seguir eligiendo en el catálogo","Editar",()=>{picker.staged=false;Show("catalog-review",picker.at);});
            Row("Añadir a mi biblioteca","Solo se guardan los ID seleccionados","Confirmar",Confirm176);
            return;
        }
        if(result.Remove){
            Summary(result.Store.ToUpperInvariant(),result.previous.Length==0?"Sin lista":"¿Retirar lista?",
                who+". Se conservan los juegos instalados, las partidas y el archivo original.");
            Row("Volver a las listas","Mantener la biblioteca tal como está","Volver",Back);
            if(result.previous.Length>0)Row("Retirar la lista",result.previous.Length+" identificadores guardados en Luma","Retirar",Confirm176);
            return;
        }
        int added=result.additions.Length;
        Summary(result.Store.ToUpperInvariant(),added==0?"Sin novedades":added==1?"Una ficha nueva":added+" fichas nuevas",
            who+"\nLeídos   "+result.read+"\nRepetidos   "+result.duplicates+"\nEn tu biblioteca   "+result.available+
            "\nSin verificar   "+result.Unverified+"\n\nLa tienda valida la licencia al instalar.");
        Row("Volver a las listas","Salir sin guardar","Volver",Back);
        if(added==0)return;
        Row("Revisar los juegos","Ver nombres e identificadores",added+" nuevos",()=>Show("catalog-items",0));
        Row("Añadir a mi biblioteca","Solo se guardan las fichas. No se descarga ningún juego.","Confirmar",Confirm176);
    }
}
