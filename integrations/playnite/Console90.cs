using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Playnite.SDK.Models;

public sealed partial class LumaCollections {
    // Console uses the exact in-memory shelf exported to Luma. It never reads a
    // command line, a ROM path or an executable from the exported JSON.
    internal sealed partial class GameCenter {
        static readonly string[] libraryViews90={"Instalados","Recientes","Favoritos","Logros pendientes","Emulación","Todos",Module110.Remote,
            "Cooperativo local","Multijugador","Pendientes","Terminados"};
        readonly Dictionary<int,Game70> libraryCards90=new Dictionary<int,Game70>();
        int libraryFilter90,libraryPage90,libraryIndex90,posterTicket90;
        string selected90;
        bool fromLibrary90;
        Game initialGame90;
        string loadedPoster90;
        static bool HasProgress90(Game70 x){return x.total>0&&x.unlocked>=0&&x.unlocked<x.total;}
        internal static List<Game70> Filter90(IEnumerable<Game70> list,int index){
            switch(index){
                case 0:return list.Where(x=>x.installed&&!x.remote110).OrderByDescending(x=>x.last,StringComparer.Ordinal).ThenBy(x=>x.name).ToList();
                case 1:return list.Where(x=>!String.IsNullOrEmpty(x.last)).OrderByDescending(x=>x.last,StringComparer.Ordinal).ToList();
                case 2:list=list.Where(x=>x.favorite);break;
                case 3:return list.Where(HasProgress90).OrderBy(x=>x.total-x.unlocked).ThenBy(x=>x.name).ToList();
                case 6:return list.Where(x=>x.remote110).OrderBy(x=>x.name).ToList();
                case 7:case 8:case 9:return list.Where(x=>Match145(x,index)).OrderByDescending(x=>x.installed).ThenBy(x=>x.name).ToList();
                case 10:return list.Where(x=>Match145(x,index)).OrderByDescending(x=>x.last,StringComparer.Ordinal).ThenBy(x=>x.name).ToList();
                case 4:return list.Where(x=>!String.IsNullOrEmpty(x.emulation)).OrderBy(Platform70).ThenBy(x=>x.name).ToList();
            }
            return list.OrderBy(x=>x.name).ToList();
        }
        internal static bool Same90(Game70 row,Game target){
            if(row==null||target==null||target.Hidden||target.Id.ToString("D")!=row.id||target.PluginId!=row.provider)return false;
            if(!String.IsNullOrEmpty(row.storeId)&&row.storeId!=target.GameId)return false;
            return true;
        }
        internal static bool CanStart90(Game70 row,Game target){
            if(!Same90(row,target)||!row.installed||row.downloading||!target.IsInstalled||target.IsInstalling||
               target.IsUninstalling||target.IsRunning||target.IsLaunching)return false;
            if(row.managed110)return Module110.Match(target,row.remote110?Module110.Stream:Module110.Emu);
            return String.IsNullOrEmpty(row.emulation)||row.emulatorReady&&target.GameActions!=null&&
                target.GameActions.Any(a=>a!=null&&a.IsPlayAction&&a.Type==GameActionType.Emulator&&a.EmulatorId!=Guid.Empty);
        }
        Game Find90(Game70 row){
            Guid id;
            if(owner.api==null||!Guid.TryParse(row.id,out id))return null;
            var target=owner.api.Database.Games.Get(id);
            if(Same90(row,target))return target;
            Hint62="El juego cambió de estado. Actualiza la colección antes de continuar.";
            owner.Queue70();return null;
        }
        void Play90(Game70 row){
            if(InGame154){Hint62="Ya hay una partida en curso.";return;}
            var target=Find90(row);
            if(target!=null&&target.IsRunning){
                var ticket=owner.active145;
                if(ticket!=null&&ticket.IsGame(target.Id))ReturnTo145(ticket);
                else Hint62="Este juego ya está abierto. Windows no ha confirmado su ventana.";
                return;
            }
            string issue=Problem160(row,target);
            if(issue!=""){Hint62=issue;return;}
            var shell=host==null?null:Window.GetWindow(host);
            var api=owner.api;
            var id=target.Id;
            try{api.MainView.SelectGame(id);}catch{}
            Close();
            // Yield before starting. The same button press must not reach a
            // confirmation dialog or an optional action picker in Playnite.
            owner.dispatcher.BeginInvoke(new Action(delegate{
                if(!owner.running||owner.center!=null||shell==null||!shell.IsActive)return;
                try{
                    var current=api.Database.Games.Get(id);
                    if(CanStart90(row,current)){
                        owner.GuestRequest160(inGuest160?id:Guid.Empty);
                        api.StartGame(id);
                    }
                    else owner.Queue70();
                }catch(Exception ex){owner.GuestCancel160(target);owner.logger.Warn("Luma · inicio desde colección "+ex.GetType().Name);}
            }),DispatcherPriority.ContextIdle);
        }
        void OpenContext90(Game70 row,int page){
            if(InGame154&&!SafeSection156(page))return;
            var target=Find90(row);
            if(target==null)return;
            if(page==6&&!CanOfferInstall(target)){Hint62="Consulta el estado en Instalaciones.";return;}
            if(!fromLibrary90)initialGame90=game;
            fromLibrary90=true;game=target;store=StoreFor(game,region);
            Load(page);
        }
        bool BackLibrary90(){
            if(BackSmart145())return true;
            if(fromLibrary90){
                fromLibrary90=false;game=initialGame90;initialGame90=null;
                store=StoreFor(game,region);
                Load(14);return true;
            }
            if(tab!=14||selected90==null)return false;
            if(returnRow160>=0){selected90=null;if(!Resume161()){
                if(classic155)Close();else StartSalon160(direct160,false);
            }return true;}
            var returnId=selected90;selected90=null;LibraryPage90(returnId,libraryIndex90);
            return true;
        }
        void NextList90(){
            if(tab!=14||displayed70==null)return;
            selected90=null;libraryPage90=0;libraryIndex90=0;
            libraryFilter90=libraryFilter90==5?7:libraryFilter90==6?0:libraryFilter90==10?(Client110?6:0):libraryFilter90+1;
            LibraryPage90();
        }
        void OpenShelf90(Game70 row){
            if(tab==14&&salon160==null)libraryIndex90=cursor;
            selected90=row.id;
            if(tab==14&&salon160==null)LibraryPage90();else Load(14);
        }
        void LibraryPage90(string focusId=null,int fallback=0){
            libraryCards90.Clear();loadedPoster90=null;++posterTicket90;
            var rows=owner.Rows120(displayed70.games);
            var record=rows.FirstOrDefault(x=>x.id==selected90);
            if(record!=null){GamePage90(record);return;}
            selected90=null;pageTitle.Text="Colección";
            var filtered=Filter90(rows,libraryFilter90);
            int location=focusId==null?-1:filtered.FindIndex(r=>r.id==focusId);
            if(location>=0)libraryPage90=location/18*18;
            if(libraryPage90>=filtered.Count)libraryPage90=0;
            ClearList(libraryViews90[libraryFilter90],filtered.Count==0?"":(libraryPage90+1)+"–"+Math.Min(libraryPage90+18,filtered.Count)+"   /   "+filtered.Count);
            if(libraryPage90>0)Item("\uE74A","Página anterior","","Volver",()=>{libraryPage90-=18;LibraryPage90();});
            foreach(var row in filtered.Skip(libraryPage90).Take(18)){
                libraryCards90[actions.Count]=row;
                string shortStatus=row.remote110?"En streaming":row.downloading?"En curso":row.installed?"Instalado":"En biblioteca";
                string summary=libraryFilter90==3?(row.total-row.unlocked)+" pendientes":libraryFilter90==4?row.emulation:PlayTime70(row.seconds);
                Item(row.remote110?"\uEC15":!String.IsNullOrEmpty(row.emulation)?"\uE7FC":row.favorite?"\uE735":"\uE8F1",row.name,row.source+"   ·   "+shortStatus,summary,()=>OpenShelf90(row),row.favorite?Gold:row.installed?Mint:Blue);
            }
            if(libraryPage90+18<filtered.Count)Item("\uE74B","Página siguiente","","Continuar",()=>{libraryPage90+=18;LibraryPage90();});
            if(actions.Count==0){
                Info("COLECCIÓN","Sin resultados",Empty145(libraryFilter90));
                Item("\uE8B7","Cambiar filtro","Explora la colección por actividad, origen o progreso.","X",NextList90,Mint);
            }
            Hint62="X    Cambiar filtro     ·     Y    Actualizar     ·     A    Abrir ficha";
            Select(location<0?fallback:location%18+(libraryPage90>0?1:0));
        }
        internal static int Together90(IEnumerable friends,string title){
            if(friends==null||String.IsNullOrWhiteSpace(title))return 0;
            return friends.Cast<object>().Where(x=>x!=null).Take(500).Count(f=>
                Convert.ToString(ThemeData(f,"state"))=="ingame"&&
                String.Equals(Convert.ToString(ThemeData(f,"game")).Trim(),title.Trim(),StringComparison.OrdinalIgnoreCase));
        }
        // A title match suggests a second copy. It never links saves or authorizes
        // a launch. Require a single match and let the player review its own card.
        internal static Game70 Alternate127(IEnumerable<Game70> games,Game70 row){
            if(row==null||String.IsNullOrWhiteSpace(row.name))return null;
            var matches=games.Where(x=>x!=null&&!String.IsNullOrWhiteSpace(x.name)&&x.installed&&!x.downloading&&x.remote110!=row.remote110&&
                String.Equals(x.name.Trim(),row.name.Trim(),StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
            return matches.Length==1?matches[0]:null;
        }
        void GamePage90(Game70 row){
            pageTitle.Text=row.name;
            ClearList("Tu juego",row.source);
            ArtCard90(row);
            if(InGame154){
                ReturnItem145(row);
                Item("\uE72B","Volver a la biblioteca",Progress70(row),cancelKey,()=>GoBack(),Mint);
                Hint62="Consulta tu colección durante la partida. Termínala para iniciar otro juego.";
                Select(0);return;
            }
            if(!ReturnItem145(row)){
                if(row.downloading)Item("\uE896","Ver descarga","Entra en el panel de instalaciones.","Seguir",()=>OpenContext90(row,11),Blue);
                else if(row.installed&&(String.IsNullOrEmpty(row.emulation)||row.emulatorReady))
                    Item("\uE768",row.remote110?"Jugar con Moonlight":"Jugar",row.remote110?"Usar la PC de escritorio.":row.emulation??"Abrir con la acción de juego de Playnite.",row.remote110?"Transmitir":"Iniciar",()=>Play90(row),Mint);
                else if(!row.installed&&!String.IsNullOrEmpty(row.storeId))
                    Item("\uE896","Opciones de instalación","Consulta el destino antes de solicitar la descarga.","Ver",()=>OpenContext90(row,6),Mint);
            }
            var other=Client110&&displayed70!=null?Alternate127(displayed70.games,row):null;
            if(row.remote110)StateAction145(row);
            if(other!=null)Item(other.remote110?"\uEC15":"\uE7F4",other.remote110?"Ver copia en el escritorio":"Ver copia local",
                "Mismo título. Verifica la edición y tus partidas antes de jugar.",other.source,()=>OpenShelf90(other),Blue);
            if(row.remote110){
                Item("\uEC15","Transmisión","Consulta la colección disponible y ajusta Moonlight.","Conexión",()=>OpenContext90(row,13),Blue);
                Item("\uE720","Discord","Ajusta el audio en esta portátil.","Abrir panel",()=>OpenContext90(row,8),"#B5B8FF");
                Item("\uE8D6","Música","Personaliza el sonido de esta portada.","Audio",()=>OpenContext90(row,5),"#F7AADB");
                Item("\uE72B","Juegos en streaming","Vuelve a la colección del anfitrión.",cancelKey,()=>BackLibrary90(),Soft);
                Hint62="B    Colección     ·     La partida se guarda en el anfitrión.";
                Select(0);return;
            }
            FavoriteAction120(row);
            StateAction145(row);
            if(Module110.IsSaveStore(row.provider)&&Has110(Module110.Saves))
                Item("\uE8B7","Partidas portátiles","Elige la carpeta de este juego y tu memoria de destino.","Configurar",()=>Configure110(Module110.Saves,row.id),Mint);
            if(!String.IsNullOrEmpty(row.emulation))
                Item("\uE7FC","Emulación",Platform70(row)+"   ·   "+row.emulation,"Consolas",()=>OpenContext90(row,12),"#C7ACFF");
            Item("\uE735","Logros",Progress70(row),HasProgress90(row)?(row.total-row.unlocked)+" pendientes":"Ver lista",()=>OpenContext90(row,0),Gold);
            if(!String.IsNullOrEmpty(row.storeId))Item("\uE719","Tienda","Detalle de la edición asociada a tu biblioteca.",row.source,()=>OpenContext90(row,2),Blue);
            int count=0;
            try{
                var settings=ThemeData(PluginFor(FriendsId),"Settings");
                if(row.source=="Steam"&&true.Equals(ThemeData(settings,"HasWebLoginSession"))&&
                    Convert.ToString(ThemeData(settings,"WebLoginState"))!="Error"&&!true.Equals(ThemeData(settings,"IsStale"))&&String.IsNullOrEmpty(Convert.ToString(ThemeData(settings,"LastError"))))
                    count=Together90(ThemeData(settings,"Friends") as IEnumerable,row.name);
            }catch{}
            Item("\uE716","Amigos",count>0?Number70(count,"amigo jugando a este título","amigos jugando a este título"):"Consulta la actividad disponible de Steam.","Conectados",()=>OpenContext90(row,1),Mint);
            Item("\uE720","Discord","Ajusta la salida o copia el enlace del juego.","Abrir panel",()=>OpenContext90(row,8),"#B5B8FF");
            Item("\uEC15","Juego a distancia","Comprueba el servidor y el acceso de Moonlight.","Transmitir",()=>OpenContext90(row,13),Gold);
            Item("\uE8D6","Música","Personaliza la banda sonora de la portada.","Audio",()=>OpenContext90(row,5),"#F7AADB");
            string back=returnRow160>=0?"Biblioteca":"Colección";
            Item("\uE72B",back,"Vuelve a la misma posición de la lista.",cancelKey,()=>BackLibrary90(),Soft);
            Hint62=cancelKey+"    "+back+"     ·     Y    Actualizar estado";
            Select(0);
        }
        void Preview90(){
            Game70 row;
            if(tab!=14||selected90!=null||!libraryCards90.TryGetValue(cursor,out row)||row.id==loadedPoster90)return;
            ArtCard90(row);
        }
        void ArtCard90(Game70 row){
            int ticket=++posterTicket90;
            loadedPoster90=row.id;
            feature.Children.Clear();
            var tag=Row();tag.Children.Add(Icon(row.favorite?"\uE735":"\uE8F1",30,row.favorite?Gold:accent));
            var name=T(Text70(row.source,40),24,accent,true);name.MaxWidth=357;name.Margin=new Thickness(14,0,0,0);tag.Children.Add(name);feature.Children.Add(tag);
            var art=Box(Icon(row.remote110?"\uEC15":"\uE7FC",62,accent),Blend("#22364C","#152335"),18,0,0);
            art.Width=182;art.Height=224;art.HorizontalAlignment=HorizontalAlignment.Left;art.Margin=new Thickness(0,17,0,15);
            art.Child.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);
            feature.Children.Add(art);
            var heading=T(row.name,31,White,true);
            heading.Width=423;heading.MaxHeight=100;heading.TextWrapping=TextWrapping.Wrap;
            feature.Children.Add(new Viewbox{StretchDirection=StretchDirection.DownOnly,MaxHeight=77,HorizontalAlignment=HorizontalAlignment.Left,Child=heading});
            feature.Children.Add(T(PlayTime70(row.seconds)+"    ·    "+Number70(row.plays,"partida","partidas"),24,Soft));
            if(row.total>0&&row.unlocked>=0){
                var progress=Columns(0);
                progress.Height=8;progress.Margin=new Thickness(0,14,0,9);
                progress.Children.Add(Box(null,B("#524B6785"),4,0,0));
                var fill=Box(null,B(Mint),4,0,0);
                fill.HorizontalAlignment=HorizontalAlignment.Left;fill.Width=Math.Min(1,Math.Max(0,row.unlocked/(double)row.total))*423;
                progress.Children.Add(fill);feature.Children.Add(progress);
            }
            feature.Children.Add(T(row.remote110?"Partida en el anfitrión":Progress70(row),23,Gold,true));
            if(!String.IsNullOrEmpty(row.cover))ReadCover90(art,row.cover,ticket);
        }
        async void ReadCover90(Border frame,string path,int ticket){
            try{
                await Task.Delay(115);
                if(closed||ticket!=posterTicket90||tab!=14&&!Resume120)return;
                var bitmap=await Task.Run(()=>Decode90(files70,path));
                if(bitmap==null||closed||ticket!=posterTicket90||tab!=14&&!Resume120)return;
                frame.Child=new Image{Source=bitmap,Stretch=Stretch.UniformToFill,Clip=new RectangleGeometry(new Rect(0,0,182,224),18,18)};
            }catch{}
        }
        internal static BitmapSource Decode90(string root,string path){return DecodeArtwork154(root,path,440);}
        static BitmapSource DecodeArtwork154(string root,string path,int pixels){
            try{
                string verified=Cover70(root,path);
                if(verified=="")return null;
                using(var stream=File.Open(verified,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete)){
                    var source=BitmapFrame.Create(stream,BitmapCreateOptions.DelayCreation,BitmapCacheOption.None);
                    if(source.PixelWidth<1||source.PixelHeight<1||source.PixelWidth>8192||source.PixelHeight>8192||
                       (long)source.PixelWidth*source.PixelHeight>28000000)return null;
                    stream.Position=0;
                    var img=new BitmapImage();img.BeginInit();img.CacheOption=BitmapCacheOption.OnLoad;img.StreamSource=stream;
                    if(source.PixelWidth>source.PixelHeight)img.DecodePixelWidth=pixels;else img.DecodePixelHeight=pixels;
                    img.EndInit();img.Freeze();return img;
                }
            }catch{return null;}
        }
    }
}
