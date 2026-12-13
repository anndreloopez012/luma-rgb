using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

public sealed partial class LumaCollections {
    internal sealed partial class GameCenter {
        // These are public catalogues, never claims about today's promotions.
        sealed class Source {
            internal readonly string Title, Url, Summary, Notes, Color, Glyph;
            internal readonly int Type;
            internal Source(int type, string title, string url, string summary, string notes, string color, string glyph) {
                Type=type;Title=title;Url=url;Summary=summary;Notes=notes;Color=color;Glyph=glyph;
            }
        }
        static readonly string[] SourceTypes={"Todas","Regalos","Bundles","Gratis","Con Prime"};
        static readonly Source[] Sites={
            new Source(1,"Epic Games","https://store.epicgames.com/es-MX/free-games","Regalos de la semana y próximos títulos.",
                "Mira qué juegos puedes añadir a tu biblioteca antes de que cambie la selección.","#AEAAFF","\uE7BF"),
            new Source(1,"Steam al 100 %","https://store.steampowered.com/search/?maxprice=free&specials=1&l=spanish","Ofertas que bajan su precio a cero.",
                "Puedes encontrar juegos y complementos. Algunos requieren el juego base. La lista puede estar vacía.","#76CEE8","\uE8EC"),
            new Source(1,"GamerPower","https://www.gamerpower.com/giveaways/pc","Radar de regalos para PC en distintas tiendas.",
                "Compara las fechas y los requisitos de cada promoción. Los enlaces a otras páginas están desactivados.","#AFCBFF","\uE774"),
            new Source(2,"Humble Bundle","https://www.humblebundle.com/games","Paquetes de juegos y causas solidarias.",
                "Compara los niveles de cada lote, el contenido que incluye y su fecha de cierre.","#FF938A","\uE8F1"),
            new Source(2,"Fanatical","https://www.fanatical.com/es/bundle","Colecciones y lotes que puedes armar.",
                "Elige entre paquetes cerrados y selecciones a medida. Revisa la tienda de activación.","#FFB75E","\uE8FD"),
            new Source(2,"itch.io Bundles","https://itch.io/bundles","Paquetes creados por la comunidad.",
                "Descubre proyectos independientes y causas colectivas. Algunos lotes incluyen recursos para crear juegos.","#F694BF","\uECA5"),
            new Source(3,"Steam","https://store.steampowered.com/genre/Free%20to%20Play/?l=spanish","Novedades y éxitos gratuitos.",
                "Consulta imágenes, tráilers y reseñas. Algunos títulos ofrecen compras dentro del juego.","#77CAFF","\uE7FC"),
            new Source(3,"GOG","https://www.gog.com/en/partner/free_games","Clásicos y juegos gratuitos en PC.",
                "Explora el catálogo gratuito y comprueba los requisitos de cada edición para Windows.","#D798FF","\uE7F4"),
            new Source(3,"itch.io","https://itch.io/games/free","Juegos independientes de acceso gratuito.",
                "Prueba otra forma de jugar. Hay proyectos experimentales, demos y obras completas.","#FF949B","\uE756"),
            new Source(3,"Xbox","https://www.xbox.com/es-MX/games/free-to-play","Juegos gratuitos del catálogo Xbox.",
                "Revisa las plataformas de cada ficha. Algunos títulos solo están disponibles en consola.","#8FE89D","\uE7FC"),
            new Source(4,"Amazon Luna","https://luna.amazon.com/claims/home","Selección de juegos para miembros Prime.",
                "Requiere una suscripción. El catálogo y la opción de canje dependen del país de la cuenta.","#71DFEF","\uE753")
        };
        Source[] visibleSites;
        int sourceType;
        void SourcesPage(){
            visibleSites=Sites.Where(s=>sourceType==0||sourceType==s.Type).ToArray();
            ClearList("Explorar   /   "+SourceTypes[sourceType],visibleSites.Length==1?"1 destino":visibleSites.Length+" destinos");
            foreach(var src in visibleSites){
                var item=src;
                Item(src.Glyph,src.Title,src.Summary,SourceTypes[src.Type]+"   ›",()=>OpenViewer(item.Title,item.Url),src.Color);
            }
            hint.Text="X    Filtrar      ·      Vista sin sesión. Los canjes se hacen en la tienda.";
            Select(0);
        }
        void NextSource(){
            if(tab!=9||viewer!=null)return;
            sourceType=(sourceType+1)%SourceTypes.Length;
            SourcesPage();
        }
        // Locally drawn, resolution-independent artwork. Only open the source when chosen.
        FrameworkElement SourceArt(Source site){
            int ix=Array.IndexOf(Sites,site);
            var art=new Canvas{Width=424,Height=190,Clip=new RectangleGeometry(new Rect(0,0,424,190),21,21),
                Background=Blend("#091829",site.Color,77)};
            Action<UIElement,double,double> add=(el,x,y)=>{Canvas.SetLeft(el,x);Canvas.SetTop(el,y);art.Children.Add(el);};
            var random=new Random(197+ix);
            for(int i=0;i<29;i++){
                double size=i%5==0?3:1.6;
                add(new System.Windows.Shapes.Ellipse{Width=size,Height=size,Fill=B(White),Opacity=.28+random.NextDouble()*.62},
                    random.Next(3,422),random.Next(0,105));
            }
            var planet=new Grid{Width=143,Height=143};
            planet.Children.Add(new System.Windows.Shapes.Ellipse{Fill=Blend(White,site.Color,120),Opacity=.9});
            planet.Children.Add(new System.Windows.Shapes.Ellipse{Fill=Blend("#07092039","#BE061126",90),Opacity=.55});
            var emblem=Icon(site.Glyph,56,"#102038");emblem.HorizontalAlignment=HorizontalAlignment.Center;
            emblem.Margin=new Thickness(0,0,0,14);planet.Children.Add(emblem);add(planet,220,23);
            var orbit=new System.Windows.Shapes.Ellipse{Width=254,Height=57,Stroke=B("#D0F4FFFF"),StrokeThickness=2.5,
                RenderTransformOrigin=new Point(.5,.5),RenderTransform=new RotateTransform(-26+ix*3)};
            add(orbit,164,77);
            for(int j=0;j<3;j++){
                var geometry=new StreamGeometry();
                using(var p=geometry.Open()){
                    p.BeginFigure(new Point(0,191),true,true);
                    for(int x=0;x<=432;x+=24)p.LineTo(new Point(x,120+19*j+random.Next(27)-Math.Max(0,140-x)*.23),true,false);
                    p.LineTo(new Point(432,191),true,false);
                }
                geometry.Freeze();
                var panel=new System.Windows.Shapes.Path{Data=geometry,Stroke=B(site.Color),StrokeThickness=1.1,
                    Fill=Blend(j==0?"#38516C":j==1?"#1C344D":"#0F1C31","#071020",88),Opacity=.79+j*.10};
                add(panel,0,0);
            }
            var mark=T((ix+1).ToString("00")+"    /    "+Sites.Length.ToString("00"),18,White,true);add(mark,22,19);
            var frame=new Viewbox{Stretch=Stretch.Uniform,Child=art,Margin=new Thickness(0,0,0,20)};
            Animate(frame);return frame;
        }
        void DescribeSource(){
            if(visibleSites==null||cursor<0||cursor>=visibleSites.Length)return;
            var s=visibleSites[cursor];
            feature.Children.Clear();feature.Children.Add(SourceArt(s));
            var site=T(new Uri(s.Url).Host,23,s.Color,true);
            feature.Children.Add(site);
            var title=T(s.Title,45,White,true);title.Margin=new Thickness(0,3,0,0);
            feature.Children.Add(new Viewbox{Child=title,StretchDirection=StretchDirection.DownOnly,HorizontalAlignment=HorizontalAlignment.Left});
            var text=T(s.Notes,23,Soft);text.TextWrapping=TextWrapping.Wrap;text.LineHeight=31;text.Margin=new Thickness(0,11,0,17);
            feature.Children.Add(text);
            var enter=Box(T(acceptKey+"     Abrir en Luma    ›",23,Ink,true),Blend(s.Color,"#D4F9FF"),13,18,10);
            enter.HorizontalAlignment=HorizontalAlignment.Left;Click(enter,()=>OpenViewer(s.Title,s.Url));feature.Children.Add(enter);
        }
        // Strict origins and safe top-level destinations. The viewer has no address bar,
        // no Playnite session and no system-browser fallback.
        internal static bool BrowseAllowed(string address,string root){
            Uri link;
            if(String.IsNullOrWhiteSpace(address)||address.Length>3072||address.Contains("\\")||
                !Uri.TryCreate(address,UriKind.Absolute,out link)||link.Scheme!=Uri.UriSchemeHttps||!link.IsDefaultPort||
                !String.IsNullOrEmpty(link.UserInfo)||link.HostNameType!=UriHostNameType.Dns)return false;
            string host=link.IdnHost.ToLowerInvariant();
            if(root!=null&&host!=root)return false;
            if(!Sites.Any(s=>new Uri(s.Url).Host==host))return false;
            var path=Uri.UnescapeDataString(link.AbsolutePath).ToLowerInvariant().Trim('/');
            return !path.Split('/').Any(x=>new[]{"login","signin","sign-in","authorize","oauth","account","cart","checkout","payment",
                "purchase","buy","redeem","auth","register","join","download","wallet","payments","order","logout","billing","checkout.html"}.Contains(x))&&
                !path.EndsWith(".exe")&&!path.EndsWith(".zip")&&!path.EndsWith(".msi");
        }
        interface IViewer:IDisposable{
            FrameworkElement Panel{get;}
            void Input(string key);
        }
        IViewer viewer;
        void OpenViewer(string title,string url){
            if(viewer!=null||closed)return;
            if(!BrowseAllowed(url,null)){hint.Text="Destino no disponible para la vista sin sesión.";return;}
            try{
                viewer=new StoreBrowser(owner.api,title,url,acceptKey,cancelKey,EndViewer);
                layer.Children.Add(viewer.Panel);Panel.SetZIndex(viewer.Panel,100);Keyboard.Focus(layer);
            } catch(Exception ex){
                EndViewer();if(owner.logger!=null)owner.logger.Warn("Luma · visor "+ex.GetType().Name);
                hint.Text="Visor no disponible. Comprueba Chromium en Playnite.";
            }
        }
        void EndViewer(){
            var current=viewer;if(current==null)return;viewer=null;
            try{layer.Children.Remove(current.Panel);}finally{current.Dispose();}
            if(!closed)FocusLayer();
        }
        void ViewerInput(string key){
            if(viewer==null)return;
            if(key=="Back"){EndViewer();return;}
            try{viewer.Input(key);}
            catch(Exception){EndViewer();hint.Text="El visor se cerró. Vuelve a abrir esta página.";}
        }
        bool ViewerButton(string key){
            switch(key){
                case "LeftShoulder":ViewerInput("Previous");break;
                case "RightShoulder":ViewerInput("Next");break;
                case "RightStickUp":ViewerInput("PageUp");break;
                case "RightStickDown":ViewerInput("PageDown");break;
                case "RightStickLeft":case "RightStickRight":break;
                case "X":ViewerInput("Precise");break;
                case "Y":ViewerInput("Refresh");break;
                default:return false;
            }
            return true;
        }
        bool ViewerKey(KeyEventArgs e){
            switch(e.Key){
                case System.Windows.Input.Key.X:if(!e.IsRepeat)ViewerInput("Precise");break;
                case System.Windows.Input.Key.Y:case System.Windows.Input.Key.F5:if(!e.IsRepeat)ViewerInput("Refresh");break;
                case System.Windows.Input.Key.Home:ViewerInput("Previous");break;
                case System.Windows.Input.Key.End:ViewerInput("Next");break;
                default:return false;
            }
            return true;
        }
    }
}
