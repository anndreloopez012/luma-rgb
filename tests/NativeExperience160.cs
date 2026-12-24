using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using TestGame160=NativeLibrary159.Entry;

partial class Luz {
    internal static void CheckExperience160(Action<bool,string> check){
        using(var host=new Luz(new Size(920,625)))
        using(var view=new NativeView159(host,true))view.CheckJourney160(check);
    }
    sealed partial class NativeView159 {
        internal void CheckJourney160(Action<bool,string> check){
            int launch=0;
            var local=Enumerable.Range(10,14).Select(n=>new TestGame160("steam_"+n,"Juego "+n,"Steam","","",()=>{launch++;return "";}){token=n.ToString()}).ToArray();
            var remote=new TestGame160("steam_456","Remoto","Steam","","",null){token="456"};
            app.nativeList159=local;
            Combine160(local,new TestGame160[0]);
            PointAt(10);Combine160(local,new[]{local[0],remote,remote});
            check(More&&visible.Length==14&&all.Length==15&&pending160.Count==1,"Conservar Ver todos al combinar el catálogo sin duplicados");
            Input(Keys.Enter);PointAt(12);Input(Keys.Home);
            check(grid&&page160=="game"&&Selected.id=="steam_22","Ficha accesible desde la segunda fila");
            InspectLibrary159(check,"ficha-160");
            Invoke160(menu160.FindIndex(r=>r.title=="Amigos y Discord"));Input(Keys.Escape);
            check(page160=="game"&&menu160[row160].title=="Amigos y Discord","Regreso de amigos a la misma acción de la ficha");
            Input(Keys.Escape);
            Go160("Console");Invoke160(2);
            check(page160=="players"&&menu160.Count==4,"Cuatro jugadores");
            InspectLibrary159(check,"perfiles-160");
            Input(Keys.Escape);
            check(page160=="options"&&row160==2,"Regreso de perfiles a opciones");
            Input(Keys.Escape);
            Go160("Library");
            check(grid&&visible.Length==15&&groups[group]=="Todos","Biblioteca completa");
            expanding160=true;Go160("Store");
            check(waitingRoute160=="Store","Esperar las compras al arrancar");
            expanding160=false;deferred160=new[]{remote};TickPage160();
            check(visible.Length==1&&Selected.id==remote.id&&grid&&groups[group]=="Por instalar","Destino tras completar la lectura");
            Input(Keys.Enter);
            check(page160=="install"&&menu160[0].title.Contains("Steam"),"Oferta de instalación por tienda");
            Input(Keys.Enter);
            check(page160=="confirm"&&row160==0&&menu160[0].title=="Cancelar","Confirmación en cancelar");
            InspectLibrary159(check,"confirmacion-160");
            Input(Keys.Enter);Input(Keys.Escape);
            check(page160==""&&launch==0&&Selected.id==remote.id,"Cancelar conserva la selección sin ejecutar el cliente");
            order.favorites.Add(local[0].id);order.played160[local[0].id]=70;
            var shelf=Shelf160(all,order);
            check(shelf.items.Count==15&&shelf.items.Values.Count(x=>x.installed)==14&&shelf.items.Values.Single(x=>x.favorite).seconds==70,"Hub distingue favoritos, tiempo y juegos instalados");
        }
    }
}
