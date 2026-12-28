using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Game183=NativeLibrary159.Entry;

// The reference is Luma's user-bound inventory of store cards. Read the stores
// first and publish neither scan. Recommendations, public metadata and lists
// supplied by hand cannot stand in for independent local detection.
internal static partial class NativeStores160 {
    internal sealed class Inventory183 {
        internal sealed class Item {
            internal Title card;
            internal bool local,alias,missing;
        }
        internal Item[] rows;
        internal int Retained{get{return rows.Count(x=>!x.local&&!x.missing);}}
        internal int Lost{get{return rows.Count(x=>x.missing);}}
        internal int Alias{get{return rows.Count(x=>x.alias);}}
    }
    // A product code and a package family denote the same record only if
    // the Windows cache provides both directions and the SKU was seen
    // independently. Never add any card or persist a guess from a title.
    static HashSet<string> Families183(Game183[] direct,HashSet<string> installed){
        var result=new HashSet<string>(installed,StringComparer.Ordinal);
        var codes=direct.Where(g=>g.source=="Xbox"&&Match(g.token,"[A-Z0-9]{12}"))
            .Select(g=>g.token).Distinct().ToArray();
        if(codes.Length==0||!NativeLibrary159.LocalFile(XboxMetadata172,512L<<20))return result;
        try{
            using(var db=new XboxSnapshot172(XboxMetadata172,Stopwatch.StartNew())){
                var cards=XboxClaims176(db.Catalog("product_summary",codes));
                var aliases=db.Catalog("product_altid_pfn",cards.Values.Select(x=>x.family));
                foreach(var pair in cards)
                    if(CacheProduct172(aliases,pair.Value.family)==pair.Key)
                        result.Add(KeyOf("Xbox",pair.Value.family));
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}catch(InvalidDataException){}
        return result;
    }
    internal static Inventory183 Reconcile183(Title[] imported,Game183[] direct,Game183[] merged,HashSet<string> aliases){
        var references=new HashSet<string>(StringComparer.Ordinal);
        var local=new HashSet<string>(direct.Select(g=>g.id),StringComparer.Ordinal);
        var complete=new HashSet<string>(merged.Select(g=>g.id),StringComparer.Ordinal);
        if(local.Count!=direct.Length||complete.Count!=merged.Length)throw new InvalidDataException();
        var rows=new List<Inventory183.Item>();
        foreach(var card in imported){
            if(card==null||card.Key==""||String.IsNullOrWhiteSpace(card.name)||!references.Add(card.Key))
                throw new InvalidDataException();
            bool alias=card.source=="Xbox"&&!local.Contains(card.Key)&&aliases.Contains(card.Key);
            rows.Add(new Inventory183.Item{card=card,local=alias||local.Contains(card.Key),alias=alias,
                missing=!complete.Contains(card.Key)&&!alias});
        }
        return new Inventory183{rows=rows.ToArray()};
    }
    internal static Inventory183 InspectInventory183(){
        bool full=File.Exists(archive);
        int seat=Seat185();
        bool portable=HasPortable185(seat);
        if(!full&&!File.Exists(rescued184)&&!portable)return null;
        uint account=NativeCommunity160.ActiveSteam();
        var installed=NativeLibrary159.StoreGames172();
        var direct=installed.Concat(ReadCatalog160(installed,false,false,false,false)).ToArray();
        var aliases=Families183(direct,WithXboxCodes(installed));
        var imported=full?Saved():File.Exists(rescued184)?ReadPrevious184(rescued184):new Title[0];
        if(portable){
            var transfer=Open185(seat,ReadBytes185(Local185(seat)));
            var related=Aliases184(imported.Concat(transfer));
            var seen=new HashSet<string>(imported.Select(t=>t.Key),StringComparer.Ordinal);
            imported=imported.Concat(transfer.Where(t=>Include184(seen,related,t.Key))).ToArray();
        }
        if(imported.Length==0)throw new InvalidDataException();
        var current=installed.Concat(ReadCatalog160(installed,false,true,!full||portable,false)).ToArray();
        if(account!=NativeCommunity160.ActiveSteam()||seat!=Seat185())throw new InvalidOperationException();
        return Reconcile183(imported,direct,current,aliases);
    }
}

internal sealed partial class ClassicInstall {
    const int ReconcileOption183=7;
    NativeStores160.Inventory183 inventory183;
    string source183="";
    int storeRow183,itemRow183;
    NativeStores160.Inventory183.Item selected183;
    async void OpenReconcile183(){
        if(disposed||page!="catalog"||savingList)return;
        int request=++version;
        listChoice=ReconcileOption183;listReview=null;listIssue="";
        source183="";selected183=null;inventory183=null;
        Show("catalog-wait",0);
        if(test)return;
        NativeStores160.Inventory183 found=null;
        string issue="";
        try{found=await Task.Run(()=>NativeStores160.InspectInventory183());}
        catch{issue="No se pudo contrastar el inventario. Conserva tu copia y vuelve a intentarlo con la misma cuenta.";}
        if(disposed||request!=version||page!="catalog-wait")return;
        inventory183=found;listIssue=issue;Show("catalog-review",0);
    }
    bool BackReconcile183(){
        if(listChoice!=ReconcileOption183||source183=="")return false;
        if(selected183!=null){selected183=null;Show("catalog-review",itemRow183);}
        else{source183="";Show("catalog-review",storeRow183);}
        return true;
    }
    void ReconcileScreen183(){
        title.Text=source183==""?"Comparar biblioteca":"Biblioteca   ·   "+source183;
        title.ToolTip=title.Text;
        if(page=="catalog-wait"){
            Summary("SOLO LECTURA","Comparando…","Consultando las tiendas de este equipo y el catálogo que guardaste en Luma.");
            Row("Volver a las listas","No se modifica tu biblioteca","Cancelar",Back);
            return;
        }
        if(inventory183==null){
            Summary("BIBLIOTECA",listIssue==""?"Sin importación":"Revisar copia",
                listIssue==""?"Esta comparación necesita un catálogo importado de Luma. Tu biblioteca local sigue disponible.":listIssue);
            Row("Volver a las listas","Conservar tu biblioteca actual","Volver",Back);
            return;
        }
        var rows183=inventory183.rows;
        if(source183==""){
            int lost=inventory183.Lost;
            int local=rows183.Count(x=>x.local&&!x.missing);
            Summary("FICHAS DE TIENDAS",rows183.Length+" importadas",
                "Detectadas en el PC   "+local+"\nSolo por la copia   "+inventory183.Retained+
                "\nPor revisar   "+lost+"\n\nConserva tu copia. Cada tienda comprueba las licencias.");
            Row("Volver a las listas","La comparación no modifica tu catálogo","Volver",Back);
            foreach(var group in rows183.GroupBy(x=>x.card.source).OrderBy(x=>x.Key,StringComparer.Ordinal)){
                string store=group.Key;
                int suspect=group.Count(x=>x.missing);
                int archived=group.Count(x=>!x.local&&!x.missing);
                string detail=group.Count()+" fichas   ·   "+archived+" solo por la copia";
                if(suspect>0)detail+="   ·   "+suspect+" por revisar";
                Row(store,detail,"Ver",()=>{storeRow183=cursor;source183=store;Show("catalog-review",0);});
            }
            return;
        }
        if(selected183!=null){
            Summary(source183.ToUpperInvariant(),selected183.missing?"Por revisar":selected183.alias?"Equivalencia Xbox":
                selected183.local?"En este PC":"Solo por la copia",selected183.card.name);
            Row("Volver a "+source183,"Regresar al título seleccionado","Volver",Back);
            return;
        }
        var items=rows183.Where(x=>x.card.source==source183).OrderByDescending(x=>x.missing)
            .ThenBy(x=>x.local).ThenBy(x=>x.card.name,StringComparer.CurrentCultureIgnoreCase).ToArray();
        Summary("COMPARACIÓN LOCAL",items.Length+" fichas","Primero verás los títulos que requieren revisión o dependen de tu copia. La detección incluye fichas sin instalar.");
        Row("Volver al resumen","Consultar otra tienda","Volver",Back);
        foreach(var row in items){
            var item=row;
            Row(item.card.name,item.missing?"Por revisar   ·   Falta en el catálogo actual":
                item.alias?"Equivalencia verificada de Xbox":item.local?"Detectado en este PC":"Conservado por la copia",
                "Detalle",()=>{itemRow183=cursor;selected183=item;Show("catalog-review",0);});
        }
    }
}
