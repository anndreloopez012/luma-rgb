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
    void Lists176(int at){
        if(disposed||savingList)return;
        version++;listReview=null;listIssue="";Show("catalog",at);
    }
    async void Examine176(int choice){
        if(disposed||page!="catalog"||savingList)return;
        int token=++version;
        listChoice=choice;listReview=null;listIssue="";
        Show("catalog-wait",0);
        if(test)return;
        NativeStores160.Review176 result=null;
        string error="";
        try{result=await Task.Run(()=>NativeStores160.ReviewList176(choice));}
        catch(FileNotFoundException){error="Comprueba el nombre del archivo y que esté disponible en Documentos\\Luma de este equipo.";}
        catch(InvalidOperationException){error=choice==2||choice==4?"Comprueba el archivo y el catálogo local de Xbox.":"Comprueba el formato de la lista y que la cuenta de Steam siga abierta.";}
        catch{error="Revisa el formato y los identificadores del archivo. No se añadió ningún título.";}
        if(disposed||token!=version||page!="catalog-wait")return;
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
    void CatalogScreen176(){
        title.Text="Recuperar biblioteca";title.ToolTip=title.Text;
        if(page=="catalog-epic"||page=="catalog-epic-detail"){EpicPage178();return;}
        if(page=="catalog"){
            Summary("ARCHIVOS LOCALES","Tus listas","Guarda la lista en la carpeta Luma de Documentos. Solo se añadirán juegos para Windows que la tienda identifique en este equipo.\n\nNo incluyas claves ni contraseñas.");
            Row("Steam   ·   steam.json","Lista de juegos exportada con GetOwnedGames","Revisar",()=>Examine176(0));
            Row("Steam   ·   steam.txt","Un identificador numérico de juego por línea","Revisar",()=>Examine176(1));
            Row("Xbox   ·   xbox.txt","Un código de producto de 12 caracteres por línea","Revisar",()=>Examine176(2));
            Row("Retirar lista de Steam","Solo la lista añadida para la cuenta de Steam activa","Opciones",()=>Examine176(3));
            Row("Retirar lista de Xbox","Solo la lista añadida para este usuario de Windows","Opciones",()=>Examine176(4));
            Row("Epic   ·   Utilidades y complementos","Fichas locales independientes de tus juegos","Explorar",OpenEpic178);
            return;
        }
        if(page=="catalog-wait"||page=="catalog-save"){
            Summary("BIBLIOTECA",savingList?"Guardando…":"Verificando…","Solo se procesan los identificadores. La tienda comprobará la licencia al instalar.");
            if(savingList)Row("Guardando cambios","Espera un momento","En curso",()=>{});
            else Row("Cancelar","Volver sin aplicar cambios","Volver",Back);
            return;
        }
        var result=listReview;
        if(result==null){
            Summary("ARCHIVOS LOCALES","Revisa la lista",listIssue);
            Row("Volver a las listas","Comprobar el nombre y el formato del archivo","Volver",Back);
            return;
        }
        string who=result.Store=="Steam"?"Cuenta activa de Steam":"Usuario actual de Windows";
        if(page=="catalog-items"){
            Row("Volver al resumen",who,"Volver",Back);
            foreach(var item in result.additions)Row(item.name,result.Store+"   ·   "+item.token,"Resumen",Back);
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
            who+"\n\nLeídos   "+result.read+"\nRepetidos   "+result.duplicates+"\nYa disponibles o sin verificar   "+(result.read-result.duplicates-added)+
            "\n\nLa tienda valida la licencia al instalar.");
        Row("Volver a las listas","Salir sin guardar","Volver",Back);
        if(added==0)return;
        Row("Revisar los juegos","Ver nombres e identificadores",added+" nuevos",()=>Show("catalog-items",0));
        Row("Añadir a mi biblioteca","Solo se guardan las fichas. No se descarga ningún juego.","Confirmar",Confirm176);
    }
}
