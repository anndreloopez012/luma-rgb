using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

public sealed partial class LumaCollections {
    internal sealed partial class GameCenter {
        bool refreshPrice;
        async Task PricesPage(int request,CancellationToken token) {
            StoreInfo data=null;
            if(store!=null){
                Info(store.Store+"   /   "+region,"Tienda","Consultando la ficha del juego…");
                bool fresh=refreshPrice;refreshPrice=false;
                data=await FetchStoreAsync(store,token,fresh);
                if(closed||version!=request)return;
            }
            bool priced=data!=null&&data.Price!="";
            bool sale=priced&&data.Discount!="";
            string source=data==null?"PLAYNITE":data.Store.ToUpperInvariant()+"   /   "+region;
            string summary=data==null?"Este juego no tiene una tienda vinculada.":
                sale?data.Discount+"   ·   Antes "+data.Original:
                priced?"Precio público de "+data.Store:
                data.Store=="Epic"?"Abre Epic para ver el precio de tu cuenta.":
                "Consulta la disponibilidad de esta edición en "+data.Store+".";
            Info(source,priced?data.Price:data==null?"Biblioteca":"Ver en tienda",summary);
            if(data!=null){
                if(sale&&data.Ends!="")Note("Hasta el "+data.Ends);
                if(data.Reviews!=""){
                    var score=T(data.Reviews,25,Gold,true);
                    score.Margin=new Thickness(0,18,0,0);
                    score.TextWrapping=TextWrapping.Wrap;
                    feature.Children.Add(score);
                }
                if(data.Players!="")Note(data.Players+" jugando en Steam");
            }

            if(game!=null&&(game.CriticScore.HasValue||game.CommunityScore.HasValue||game.UserScore.HasValue)){
                var label=T("Playnite   /   Puntuación sobre 100",21,Soft,true);
                label.Margin=new Thickness(0,28,0,12);
                feature.Children.Add(label);
                var stats=Columns(0,0,0);
                var scores=new int?[]{game.CriticScore,game.CommunityScore,game.UserScore};
                var labels=new[]{"Crítica","Comunidad","Tu nota"};
                var colors=new[]{Gold,Blue,Mint};
                for(int i=0;i<3;i++){
                    var value=scores[i];
                    bool valid=value.HasValue&&value.Value>=0&&value.Value<=100;
                    var stack=new StackPanel();
                    stack.Children.Add(T(valid?value.Value.ToString():"—",37,valid?colors[i]:Muted,true));
                    stack.Children.Add(T(labels[i],19,Soft));
                    var block=Box(stack,B("#76101E2E"),15,12,10);
                    block.Margin=new Thickness(0,0,i==2?0:8,0);
                    Put(stats,block,i);
                }
                feature.Children.Add(stats);
            }

            ClearList("Explorar",data==null||data.Checked==""?"":"Consulta   "+data.Checked);
            Item("\uE8EC","Ofertas para PC","Descuentos, fechas y reseñas de Steam y GOG.","Ver ofertas",()=>Load(4),Accents[4]);
            Item("\uE7BF","Regalos de Epic","Consulta las promociones disponibles para tu región.","Ver gratis",()=>Load(3),Accents[3]);
            Item("\uE774","Páginas","Regalos, juegos gratuitos y bundles en el visor de Luma.","Explorar",()=>Load(9),Accents[9]);
            if(data!=null&&data.Url!=""){
                bool search=data.Url.Contains("?q=")||data.Url.Contains("?query=")||data.Url.Contains("?term=");
                string link=search?"Buscar en "+data.Store:"Abrir ficha en "+data.Store;
                string detail=search?"Se buscará el título en el sitio oficial.":
                    data.Release!=""?"Lanzamiento  ·  "+data.Release:"Consulta las ediciones y el precio de tu región.";
                Item("\uE8A7",link,detail,"Ver en Luma",()=>OpenViewer(data.Store,data.Url),Blue);
                if(!priced&&data.Checked==""&&data.Key!=""&&data.Store!="Epic")
                    Item("\uE72C","Volver a consultar","Actualizar la información de esta edición.","Reintentar",delegate{refreshPrice=true;Load(2);},Gold);
            }
            ReturnStore156();
            Hint62=sale?"Oferta en hora local. Confirma el precio en la tienda.":
                "Los precios pueden variar según la cuenta y la región.";
        }

        async Task FreePage(int request,CancellationToken token) {
            Info("EPIC   /   "+region,"Regalos","Buscando promociones activas…");
            var offers=await FetchEpicPromosAsync(region,token);
            if(closed||version!=request)return;
            if(offers==null||offers.Count==0){
                bool offline=offers==null;
                Info("EPIC   /   "+region,offline?"Sin conexión":"Sin regalos",
                    offline?"No pudimos consultar las promociones de Epic.":"No hay juegos gratis confirmados en este momento.");
                ClearList("Promociones de Epic");
                Item("\uE72C","Volver a consultar","Comprobar si hay nuevas promociones.","Reintentar",delegate{PromoCache.Refresh=DateTime.MinValue;Load(3);});
                Item("\uE8A7","Abrir Epic Games Store","Ver la sección de juegos gratuitos.","Ver en Luma",
                    ()=>OpenViewer("Epic","https://store.epicgames.com/es-MX/free-games"),Blue);
            }else{
                var first=offers[0];
                Info("EPIC   /   "+region,offers.Count==1?"1 regalo":offers.Count+" regalos",
                    offers.Count==1?"Puedes reclamarlo hasta el "+first.Ends+".":"La primera oferta termina el "+first.Ends+".");
                Note("Explora la ficha en Luma. Para reclamar, usa tu cuenta en Epic.");
                ClearList("Gratis por tiempo limitado","Consulta   "+first.Checked);
                foreach(var offer in offers){
                    var current=offer;
                    Item("\uE7BF",current.Title,"Gratis hasta el "+current.Ends+"   ·   Hora local","Abrir en Epic",delegate{
                        if(DateTime.UtcNow>=current.Expires){Load(3);return;}
                        OpenViewer("Epic",current.Url);
                    },Mint);
                }
            }
            ReturnStore156();
            Hint62="Vista sin sesión. Los canjes se completan en Epic.";
        }
        void ReturnStore156(){
            bool playing=InGame154&&ResumeGame154;
            Item("\uE72B",playing?"Volver al juego":"Volver a Playnite",
                playing?"Seguir con la partida en curso.":"Cerrar el centro del juego.","B",ExitStore156,Soft);
        }
    }
}
