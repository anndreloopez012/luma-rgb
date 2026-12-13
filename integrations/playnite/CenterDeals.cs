using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

public sealed partial class LumaCollections {
    internal sealed partial class GameCenter {
        static readonly string[] DealFilters={"Todas las tiendas","Steam","GOG"};
        int dealFilter,returnToDeal;
        StoreInfo activeDeal;
        bool BackFromOffer(){
            if(activeDeal==null)return false;
            activeDeal=null;DisplayDeals();Select(returnToDeal);return true;
        }
        async void DealDetail(StoreInfo entry) {
            int stamp=version;
            try{
                returnToDeal=cursor;
                activeDeal=entry;
                ClearList("Ficha de la oferta",entry.Store);
                Info(entry.Store.ToUpperInvariant()+"   /   "+region,entry.Price,entry.Title);
                Note("Antes "+entry.Original+"    ·    "+entry.Discount);
                if(entry.Ends!="")Note("Hasta el "+entry.Ends);
                Item("\uE72B","Volver a ofertas","Conservar el filtro y la selección.","B",()=>BackFromOffer(),Mint);
                Item("\uE8A7","Ver en "+entry.Store,"Explora imágenes, vídeos y detalles de la edición.","Ver en Luma",delegate{
                    if(DateTime.UtcNow>=entry.Expires){Load(4);return;}
                    OpenViewer(entry.Store,entry.Url);
                },Blue);
                hint.Text="Consultando reseñas y actividad…";
                Select(0);Animate(stage);
                var data=await FetchStoreAsync(entry,pending.Token);
                if(closed||tab!=4||version!=stamp||activeDeal!=entry)return;
                if(data!=null){
                    if(data.Reviews!="")Note(data.Reviews);
                    if(data.Release!="")Note("Lanzamiento   ·   "+data.Release);
                    if(data.Players!="")Note(data.Players+" jugando ahora");
                    if(data.Price!=""&&data.Price!=entry.Price)Note("Precio en la ficha   ·   "+data.Price);
                }
                hint.Text="B    Volver a la lista     ·     Los precios dependen de la edición y del país.";
            }catch(OperationCanceledException){}catch(Exception ex){if(!closed&&stamp==version&&activeDeal==entry)Error(ex);}
        }
        List<StoreInfo> deals, shownDeals;
        async Task DealsPage(int request,CancellationToken ct){
            deals=null;shownDeals=null;dealFilter=0;activeDeal=null;
            Info("OFERTAS   /   "+region,"Buscando…","Consultando descuentos en los catálogos públicos de Steam y GOG.");
            var result=await FetchDealsAsync(region,ct);
            if(closed||version!=request)return;
            deals=result;
            DisplayDeals();
        }
        void FilterDeals(){
            if(activeDeal!=null||tab!=4||deals==null||deals.Count==0)return;
            dealFilter=(dealFilter+1)%DealFilters.Length;
            DisplayDeals();
        }
        void DisplayDeals(){
            shownDeals=(deals??new List<StoreInfo>()).Where(x=>dealFilter==0||x.Store==DealFilters[dealFilter]).ToList();
            ClearList("Destacados   /   "+DealFilters[dealFilter],shownDeals.Count==0?"":"Consulta   "+shownDeals[0].Checked);
            foreach(var item in shownDeals){
                var entry=item;
                string sub=entry.Store+"   ·   "+entry.Price+"    /    Antes "+entry.Original;
                Item("\uE719",entry.Title,sub,entry.Discount,delegate {
                    if(DateTime.UtcNow>=entry.Expires){Load(4);return;}
                    DealDetail(entry);
                },entry.Store=="Steam"?Blue:"#D9AEFF");
            }
            if(shownDeals.Count==0)Item("\uE72C","Consultar ofertas","Volver a buscar promociones en Steam y GOG.","Reintentar",()=>Load(4));
            Item("\uE8A7","Especiales de Epic","Ver las promociones en la tienda oficial.","Ver en Luma",()=>OpenViewer("Epic","https://store.epicgames.com/sales-and-specials?lang=es-MX"),Blue);
            Item("\uE7BF","Regalos de Epic","Ver los juegos gratis por tiempo limitado.","Ver gratis",()=>Load(3),Accents[3]);
            hint.Text=deals!=null&&deals.Count>0?"X    Filtrar por tienda      ·      A    Ver ficha":"Los descuentos dependen del catálogo de cada tienda.";
            Select(0);
        }
        void DescribeDeal(){
            if(shownDeals==null||activeDeal!=null)return;
            if(cursor<shownDeals.Count){
                var entry=shownDeals[cursor];
                Info(entry.Store.ToUpperInvariant()+"   /   "+region,entry.Price,"Antes "+entry.Original);
                var savings=T(entry.Discount,43,accent,true);
                var badge=Box(savings,B("#900C1B2A"),19,18,4);
                badge.Margin=new Thickness(0,20,0,10);
                badge.HorizontalAlignment=HorizontalAlignment.Left;
                feature.Children.Add(badge);
                Note(String.IsNullOrEmpty(entry.Ends)?"Confirma la oferta al abrir la tienda.":"Hasta el "+entry.Ends+" en hora local.");
            }else if(cursor==0&&shownDeals.Count==0){
                Info("OFERTAS   /   "+region,deals==null?"Sin conexión":"Sin resultados",deals==null?
                    "No pudimos consultar los catálogos. Comprueba tu conexión y vuelve a intentarlo.":
                    "No recibimos ofertas verificables para este filtro.");
            }else{
                Info("EPIC   /   "+region,cursor==actions.Count-1?"Gratis":"Especiales",
                    "Confirma la edición y la disponibilidad para tu cuenta antes de elegir.");
            }
            if(deals==null||deals.Count==0)return;
            var filter=Box(T("X     "+DealFilters[dealFilter]+"   ›",24,accent,true),B("#AA122E44"),16,19,12);
            filter.HorizontalAlignment=HorizontalAlignment.Left;
            filter.Margin=new Thickness(0,26,0,0);
            Click(filter,FilterDeals);
            feature.Children.Add(filter);
        }
    }
}
