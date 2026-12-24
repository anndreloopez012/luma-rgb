using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Card159=NativeLibrary159.Entry;

partial class Luz {
    // The preview constructor skips device reads, launch routines, saved user
    // preferences, timers and image loading. Never show a native window in CI.
    internal static void CheckNativeView159(Action<bool,string> check){
        using(var host=new Luz(new Size(920,625)))
        using(var view=new NativeView159(host,true))view.CheckNavigation159(check);
    }
    sealed partial class NativeView159 {
        void InspectLibrary159(Action<bool,string> check,string scene){
            check(!Visible&&preview,"Vista aislada de biblioteca · "+scene);
            check(Slots==0?Selected==null:at>=0&&at<Slots&&(More||Selected!=null),"Foco válido en "+scene);
            var dir=Environment.GetEnvironmentVariable("LUMA_REVIEW110");
            var sizes=String.IsNullOrWhiteSpace(dir)?new[]{new Size(1280,720)}:
                new[]{new Size(1280,720),new Size(1920,1080),new Size(1280,800)};
            foreach(var size in sizes){
                using(var image=new Bitmap(size.Width,size.Height))
                using(var g=Graphics.FromImage(image)){
                    DrawLibrary159(g,image.Width,image.Height,true);
                    if(!String.IsNullOrWhiteSpace(dir)){
                        Directory.CreateDirectory(dir);
                        image.Save(Path.Combine(dir,"biblioteca-"+scene+"-"+image.Width+"x"+image.Height+".png"),
                            System.Drawing.Imaging.ImageFormat.Png);
                    }
                }
            }
        }
        internal void CheckNavigation159(Action<bool,string> check){
            int launches=0;
            var stores=new[]{"Steam","Epic","GOG","Xbox","Nintendo Switch","Nintendo 3DS","PlayStation 2","Local"};
            var names=new[]{"Alba en Órbita · La última estación de los exploradores del cinturón de asteroides",
                "Atlas de luna","Boreal","Bruma","Centinela","Ciudad sumergida","Delta libre","Destino celeste",
                "El jardín de las estrellas","Ensueño","Faro","Gravedad cero","Horizonte","Isla de fuego",
                "Jardín de invierno","La travesía","Marea","Niebla","Océano de cristal","Paralelo","Quinta estación",
                "Rumbo al norte","Satélite","Templo del eco","Universo","Velo nocturno","Vértice"};
            var source=Enumerable.Range(0,299).Select(i=>new Card159(
                "demo_"+i.ToString("D3"),i<names.Length?names[i]:"Zona "+i.ToString("D3"),
                stores[i%stores.Length],"","",()=>{launches++;return "";}){guid=Guid.NewGuid().ToString("D")}).ToArray();
            long now=0;
            Action<int> press=mask=>{
                gesture.Step(0,now+=30);
                var k=gesture.Step(mask,now+=30);
                if(k!=Keys.None)Input(k);
                gesture.Step(0,now+=30);
            };
            const int up=1,down=2,left=4,right=8,lb=256,rb=512,lt=1024,rt=2048,a=4096,b=8192,x=16384,y=32768;
            SetItems(new Card159[0]);
            check(Slots==0&&groups.SequenceEqual(new[]{"Instalados","Recientes","Favoritos"}),"Tres secciones base aunque falte el catálogo");
            press(left);press(right);press(down);press(x);press(a);
            check(Selected==null&&order.favorites.Count==0&&!busy,"Vacío sin acceso a índices, programas ni diálogo de archivos");
            InspectLibrary159(check,"vacia");
            SetItems(source.Take(10).ToArray());
            for(int i=0;i<12;i++)press(right);
            check(at==9&&Slots==10&&!More&&Selected==source[9],"Con diez títulos la última tarjeta es un juego");
            SetItems(source);
            check(groups.Length==stores.Length+3&&groups.Skip(3).Distinct().Count()==stores.Length,"Una categoría por origen de juego");
            check(at==0&&Selected==source[0]&&Slots==11&&visible.Length==source.Length,"Diez portadas y una tarjeta para ver toda la biblioteca");
            InspectLibrary159(check,"fila");
            gesture.Reset();
            check(gesture.Step(a,now+=30)==Keys.None,"Al regresar al lanzador el mando debe quedar en neutro");
            for(int i=1;i<=10;i++){
                press(right);
                check(at==i&&More==(i==10),"La cruceta alcanza la tarjeta "+(i+1));
            }
            press(right);press(x);press(down);
            check(More&&!detail&&order.favorites.Count==0,"Ver todos no se interpreta como un juego oculto");
            InspectLibrary159(check,"todos");
            press(a);
            check(grid&&at==0&&!More&&Slots==299,"A abre una cuadrícula con el catálogo completo");
            press(down);check(at==cols,"Bajar mantiene la columna");
            press(down);check(at==capacity,"Acceso a la primera tarjeta de la segunda página");
            press(up);check(at==cols,"Retroceder una fila entre páginas");
            press(down);
            InspectLibrary159(check,"cuadricula");
            for(int i=at;i<source.Length;i++)press(right);
            check(at==source.Length-1&&Selected==source.Last(),"El último elemento de una fila incompleta sigue accesible");
            press(x);check(order.favorites.SequenceEqual(new[]{source.Last().id}),"X añade el último juego a Favoritos");
            press(a);check(launches==0&&!busy,"A en previsualización no ejecuta juegos");
            InspectLibrary159(check,"ultima-pagina");
            alert="";
            press(b);check(!grid&&More,"B desde una portada fuera de la fila vuelve a Ver todos");
            press(left);press(down);
            check(detail&&Selected==source[9],"Ficha de la décima tarjeta");
            InspectLibrary159(check,"ficha");
            press(b);check(!detail&&at==9,"Volver sin perder la portada seleccionada");
            press(rt);check(grid&&at==9,"Gatillo para ampliar conservando el juego");
            press(lt);check(!grid&&at==9,"Gatillo para volver a la fila");
            press(rb);
            check(groups[group]=="Recientes"&&Selected==null,"Recientes vacío sin juegos inventados");
            press(a);check(group==0&&Selected==source[0],"A desde una categoría vacía permite regresar a Instalados");
            order.Push(source[1].id);order.Push(source[2].id);order.Push(source[1].id);
            press(rb);
            check(visible.SequenceEqual(new[]{source[1],source[2]}),"El último juego va primero y sin duplicados");
            press(rb);
            check(groups[group]=="Favoritos"&&Selected==source.Last(),"Acceder al favorito con RB");
            press(x);
            check(Selected==null&&order.favorites.Count==0,"Al quitar el último favorito la selección se vacía");
            alert="";
            InspectLibrary159(check,"favoritos-vacios");
            press(rb);
            check(group==3&&visible.Length>0&&visible.All(v=>v.source==groups[group]),"Filtro por tienda o consola");
            Tab(0);press(lb);check(group==groups.Length-1,"LB retrocede circularmente");
            press(rb);check(group==0,"RB vuelve a Instalados");
            press(up);press(left);check(hoverTop==5,"Cabecera accesible con la cruceta");
            press(right);press(a);
            check(keyboard&&typed==""&&hoverTop<0,"Abrir búsqueda en la cabecera");
            press(a);press(right);press(a);press(x);
            check(typed=="A","Botón A escribe y X borra en el teclado del mando");
            press(down);press(up);
            check(keyboardAt==1,"Ir y volver entre filas del teclado");
            InspectLibrary159(check,"teclado");
            press(b);check(!keyboard&&term==""&&visible.Length==299,"Cancelar conserva la biblioteca");
            press(y);press(left);press(a);
            check(typed=="","Borrar en una búsqueda vacía es seguro");
            var msg=new Message();
            Action<Keys> key=k=>check(ProcessCmdKey(ref msg,k),"Tecla física en biblioteca "+k);
            key(Keys.X);key(Keys.Y);key(Keys.Space);
            check(typed=="XY "&&keyboard,"X e Y escriben en teclado físico sin cambiar favoritos ni confirmar");
            key(Keys.Back);key(Keys.Back);key(Keys.Back);
            foreach(char c in "ORBITA")key((Keys)(int)c);
            key(Keys.Enter);
            check(!keyboard&&grid&&visible.Length==1&&Selected==source[0],"Búsqueda de mayúsculas y tildes con teclado físico");
            key(Keys.Escape);
            check(term==""&&!grid&&visible.Length==299,"Escape limpia búsqueda y recupera la lista");
            press(y);
            for(int i=0;i<34;i++)press(a);
            check(typed.Length==32,"Limitar el texto de búsqueda por mando");
            press(y);
            check(grid&&term.Length==32&&Selected==null,"Una búsqueda sin coincidencias no deja una tarjeta antigua");
            InspectLibrary159(check,"sin-resultados");
            press(b);press(up);press(down);
            check(hoverTop==-1&&Selected==source[0],"Volver desde la cabecera a la fila tras limpiar la búsqueda");
            key(Keys.Tab);check(grid,"Tab abre la cuadrícula");key(Keys.Tab);check(!grid,"Tab recupera la fila");
            busy=true;press(x);press(a);press(rb);busy=false;
            check(order.favorites.Count==0&&group==0&&launches==0,"Durante el escaneo no se activan acciones duplicadas");
            foreach(var game in source)order.Push(game.id);
            check(order.recent.Count==256&&order.recent[0]==source.Last().id&&order.recent.Distinct().Count()==256,"Historial acotado y sin duplicados");
            Tab(3);
            var previous=groups[group];
            SetItems(source.Where(item=>item.source!=previous).ToArray());
            check(group==0&&!groups.Contains(previous)&&Selected!=null,"Si desaparece la tienda elegida, volver a Instalados");
            SetItems(source);Tab(0);
            source[0].token="1111";source[1].token="two";source[2].token="three";
            var classic=new[]{
                new ConsoleLibrary80.Entry{source="Steam",storeId="1111",installed=true,favorite=true,seconds=7201,last="2020-09-08T12:00:00.0000000Z",unlocked=12,total=37},
                new ConsoleLibrary80.Entry{source="Epic",storeId="two",installed=true,last="2021-08-09T11:00:00.0000000Z"},
                new ConsoleLibrary80.Entry{source="GOG",storeId="three",installed=false,favorite=true},
                new ConsoleLibrary80.Entry{source="Epic",storeId="1111",installed=true,favorite=true},
                new ConsoleLibrary80.Entry{source=source[4].source,id=source[4].guid,installed=true,favorite=true}
            };
            var plan=Import159.From(source,classic);
            check(plan.recent.SequenceEqual(new[]{source[1].id,source[0].id}),"Fechas UTC y orden de última partida");
            check(plan.stars.Count==2&&plan.stars.Contains(source[0].id)&&plan.stars.Contains(source[4].id),"Coincidencia exacta por tienda o consola");
            check(plan.stats.Count==1&&plan.stats[source[0].id].Caption().Contains("12 / 37"),"Las estadísticas se etiquetan como históricas");
            check(!Import159.From(source,new[]{classic[0],classic[0]}).Any,"No resolver coincidencias ambiguas del origen");
            check(!Import159.From(new[]{source[0],source[0]},new[]{classic[0]}).Any,"No resolver coincidencias ambiguas del destino");
            order=new NativeOrder159();order.Star(source[4].id);order.Push(source[2].id);
            offerImport159=true;press(up);press(left);
            check(hoverTop==6,"Importar está a la izquierda de Buscar con la cruceta");
            migration159=plan;
            InspectLibrary159(check,"copia-historial");
            press(x);press(rb);press(b);
            check(!order.migrated&&order.favorites.Count==1&&migration159==null&&group==0,"B cancela la copia sin editar ni cambiar de colección");
            migration159=plan;press(a);
            check(order.migrated&&!offerImport159&&order.recent[0]==source[2].id&&order.favorites.Count==2&&order.history.Count==1,"A incorpora una única copia sin reemplazar la selección personal");
            var saved=new System.Web.Script.Serialization.JavaScriptSerializer();
            var round=saved.Deserialize<NativeOrder159>(saved.Serialize(order));
            check(round.migrated&&round.history[source[0].id].seconds==7201,"Historial legible tras el reinicio sin catálogo externo");
            check(!Visible&&!frame.Enabled&&launches==0,"Prueba completa sin mostrar ventanas ni ejecutar títulos");
        }
    }
}
