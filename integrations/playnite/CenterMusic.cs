using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;

public sealed partial class LumaCollections{
    internal sealed partial class GameCenter{
        bool musicSubpage;
        // A scope belongs to one visit to the Music tab. A late folder
        // callback must never assign a global track to the current game.
        int backgroundVersion118=-1;
        bool BackgroundScope118 {get{return tab==5&&backgroundVersion118==version;}}
        void MusicPage(){
            bool fromBackground=BackgroundScope118;
            backgroundVersion118=-1;
            exploring=false;musicSubpage=false;folderRequest++;musicFolders.Clear();
            var deck=owner.musicDeck;
            var selected=game!=null&&deck!=null?deck.Personal(game.Id):null;
            bool mute=owner.MusicMuted;
            if(deck==null){
                Info("AUDIO","Música","Activa el tema Luma Deck en pantalla completa para usar las bandas sonoras.");
            }else{
                bool recorded=game!=null&&deck.Recorded(game.Id,selected);
                Info("BANDA SONORA",mute?"En silencio":recorded?"Tu grabación":selected==null?"Automática":"Tu canción",
                    selected==null?"Luma busca el álbum en esta PC. Si falta, suena el fondo compartido.":
                        recorded?"Fragmento del menú de este juego.":"Elegiste un archivo local para esta portada.");
                var status=T("",24,accent,true);
                status.SetResourceReference(TextBlock.TextProperty,"LumaMusicStatus");
                status.TextWrapping=TextWrapping.Wrap;status.MaxHeight=106;status.TextTrimming=TextTrimming.CharacterEllipsis;
                status.Margin=new Thickness(0,18,0,8);feature.Children.Add(status);
                string note=game==null?"":deck.clip.Status(game.Id);
                Note(note==""?"Volumen de fondo en Configuración → Audio.":note);
            }
            ClearList("Música de la biblioteca");
            int focus=0;
            if(deck!=null){
                if(game!=null){
                    Item("\uE93C","Álbum del juego","Explora las pistas detectadas para esta portada.","Ver pistas",AlbumPage118,accent);
                    Item("\uE8E5",selected==null?"Elegir canción":"Cambiar canción",
                        selected==null?"Asigna una pista solo a este juego.":"Elige otra pista o vuelve al modo automático.","Examinar",ChooseMusic,Blue);
                    if(game.IsInstalled&&MenuLoopback118.Supported){
                        if(deck.clip.Armed(game.Id))Item("\uE711","Cancelar grabación","Desactiva el atajo para este juego.","Cancelar",
                            delegate{deck.clip.Cancel("Grabación cancelada.");MusicPage();},Gold);
                        else Item("\uE7C8","Grabar música del menú","Prepara un fragmento local de 25 segundos.","Preparar",Prepare118,Gold);
                    }
                }
                if(fromBackground)focus=actions.Count;
                Item("\uE8D6","Fondo sin álbum","Una canción para todos los juegos sin música propia.","Configurar",BackgroundPage118,Mint);
                Item(mute?"\uE767":"\uE74F",mute?"Activar música":"Silenciar música",
                    "Toda la biblioteca. Conserva los sonidos del mando.",mute?"Activar":"Silenciar",delegate{
                        owner.ToggleMusic();MusicPage();
                    });
            }
            if(deck==null)Item("\uE72B","Volver","Regresa a la pantalla anterior.",cancelKey,GoBack,Soft);
            Hint62="Se pausa al jugar o cambiar de aplicación.";
            Select(focus);
        }
        void BackgroundPage118(){
            var deck=owner.musicDeck;
            if(deck==null||tab!=5)return;
            backgroundVersion118=version;
            exploring=false;musicSubpage=true;folderRequest++;musicFolders.Clear();
            string path=deck.BackgroundTrack118();
            Info("FONDO COMPARTIDO","Sin álbum","Tu elección solo se usa cuando el juego no tiene música propia.");
            var track=T(path==null?"Órbita  ·  Luma":MusicPaths.Pretty(path),28,Mint,true);
            track.TextWrapping=TextWrapping.Wrap;track.TextTrimming=TextTrimming.CharacterEllipsis;
            track.MaxHeight=110;track.Margin=new Thickness(0,19,0,6);feature.Children.Add(track);
            Note("En automático se usa la primera pista por orden alfabético de Música → Luma → Fondo. Si falta, suena Órbita.");
            ClearList("Fondo sin álbum");
            Item("\uE8E5","Elegir fondo","Tu archivo tendrá prioridad sobre la carpeta automática.","Examinar",()=>MusicPicker118(true),Mint);
            Item("\uE72C","Volver al fondo automático","Usa la carpeta Fondo u Órbita. Conserva tus archivos.","Restablecer",()=>SaveBackground118(null),Blue);
            Item("\uE72B","Volver a Música","","B",MusicPage,Soft);
            Hint62="Los álbumes y las canciones de cada juego tienen prioridad.";
            Select(0);
        }
        void SaveBackground118(string path){
            if(!BackgroundScope118||owner.musicDeck==null)return;
            try{
                owner.musicDeck.AssignBackground118(path);
                BackgroundPage118();
                Hint62=path==null?"Fondo automático activado.":"Fondo guardado para los juegos sin música propia.";
            }catch(IOException){Hint62="No se pudo guardar el fondo. Comprueba el archivo y los permisos.";}
            catch(UnauthorizedAccessException){Hint62="Luma no tiene permiso para guardar el fondo.";}
        }
        async void AlbumPage118(){
            musicSubpage=true;
            int token=++folderRequest,here=version;
            var deck=owner.musicDeck;
            var album=new Album118(game);
            ClearList("Buscando pistas…");
            Hint62="B    Volver";
            string[] tracks;
            try{tracks=await Task.Run(()=>deck.AlbumTracks(album));}
            catch{tracks=new string[0];}
            if(token!=folderRequest||here!=version||closed||!musicSubpage)return;
            ShowAlbum118(tracks,0);
        }
        void ShowAlbum118(string[] tracks,int start){
            int end=Math.Min(tracks.Length,start+20);
            if(tracks.Length==0){
                Info("MÚSICA LOCAL","Sin álbum","No encontré una banda sonora para este juego. Puedes asignar una canción o guardar su álbum en Música → Luma, en una carpeta con el nombre exacto del juego.");
                ClearList("Más opciones");
                Item("\uE8E5","Elegir canción","Busca una pista en esta PC.","Examinar",ChooseMusic,Blue);
            }else{
                Info("MÚSICA LOCAL",tracks.Length==1?"Una pista":tracks.Length+" pistas",
                    "La primera es la selección automática. Elige una pista para que suene siempre en esta portada.");
                ClearList("Álbum del juego",(start+1)+"–"+end+"  /  "+tracks.Length);
                if(start>0)Item("\uE74A","Página anterior","","Atrás",()=>ShowAlbum118(tracks,start-20),Soft);
                for(int i=start;i<end;i++){
                    string file=tracks[i];
                    Item("\uE8D6",MusicPaths.Pretty(file),i==0?"Selección automática":Path.GetFileName(Path.GetDirectoryName(file)),
                        Path.GetExtension(file).Substring(1).ToUpperInvariant(),()=>SaveMusic(file),i==0?Mint:Blue);
                }
                if(end<tracks.Length)Item("\uE74B","Página siguiente","","Siguiente",()=>ShowAlbum118(tracks,end),Soft);
            }
            if(game!=null&&!String.IsNullOrWhiteSpace(game.Name)){
                Item("\uE774","Buscar álbum en Steam","Solo se envía el título al abrir el catálogo.","Consultar",delegate{
                    OpenViewer("Steam","https://store.steampowered.com/search/?category1=990&l=spanish&term="+Uri.EscapeDataString(game.Name));
                },Soft);
            }
            Item("\uE72B","Volver a Música","","B",MusicPage,Soft);
            Hint62="A    Elegir canción       B    Volver";Select(start>0?1:0);
        }
        void Prepare118(){
            musicSubpage=true;
            Info("GRABACIÓN LOCAL","25 segundos","Solo se graba el audio del juego y sus procesos. Puede incluir voces y efectos. El micrófono queda fuera.");
            Note("Si sales del juego o cambias de ventana, se cancela. Una toma válida sustituye a la anterior.");
            ClearList("Grabar música del menú");
            Item("\uE768","1   ·   Inicia el juego","Vuelve a la ficha y abre este juego en los próximos 10 minutos.","",()=>Select(1),Blue);
            Item("\uE7FC","2   ·   Espera a escuchar la música","En el menú, mantén ambos gatillos y ↓ durante 2 segundos. También sirve Ctrl + Mayús + F10.","",()=>Select(2),Mint);
            Item("\uE916","3   ·   Suelta y espera 25 segundos","Activa el atajo durante los 5 primeros minutos. El juego puede responder a esos botones.","",()=>Select(3),Blue);
            Item("\uE7C8","Preparar una grabación","Usa solo música que tengas derecho a guardar. El archivo queda en esta PC.","Preparar",delegate{
                owner.musicDeck.clip.Arm(game.Id);MusicPage();
                Hint62="Abre el juego y mantén LT + RT + ↓ en su menú durante 2 segundos.";
            },Gold);
            Item("\uE72B","Cancelar","","B",MusicPage,Soft);
            Hint62="A    Preparar una vez       B    Cancelar";Select(3);
        }
        void SaveMusic(string path){
            if(BackgroundScope118||tab!=5||game==null||owner.musicDeck==null)return;
            try{
                owner.musicDeck.Assign(game.Id,path);
                MusicPage();
                Hint62=path==null?"Se restauró la selección automática.":"Se guardó la ruta de la canción en este equipo.";
            }catch(IOException){Hint62="No se pudo guardar la selección. Comprueba el archivo y los permisos.";}
            catch(UnauthorizedAccessException){Hint62="Luma no tiene permiso para guardar la selección.";}
        }
        int folderRequest;
        readonly Stack<string> musicFolders=new Stack<string>();
        bool exploring;
        bool BackFromMusic(){
            if(!exploring){if(!musicSubpage)return false;MusicPage();return true;}
            if(musicFolders.Count==0)ExitPicker118();
            else{
                musicFolders.Pop();
                if(musicFolders.Count==0)MusicPicker118(BackgroundScope118);else OpenAudioFolder(musicFolders.Peek(),false);
            }
            return true;
        }
        void ExitPicker118(){if(BackgroundScope118)BackgroundPage118();else MusicPage();}
        void ChooseMusic(){MusicPicker118(false);}
        void MusicPicker118(bool background){
            backgroundVersion118=background?version:-1;
            musicSubpage=false;exploring=true;folderRequest++;
            musicFolders.Clear();
            if(background)Info("FONDO COMPARTIDO","Elegir fondo","Elige una canción para todos los juegos sin música propia.");
            else Info("MÚSICA DEL JUEGO","Tu biblioteca","Elige una carpeta con el mando y selecciona la pista para esta portada.");
            Note("MP3, WAV, FLAC o M4A en un disco local. El archivo se queda en su carpeta.");
            ClearList("Elige la ubicación");
            if(!background&&game!=null&&owner.musicDeck!=null&&owner.musicDeck.Personal(game.Id)!=null)
                Item("\uE72C","Volver a la selección automática","Vuelve a buscar el álbum de este juego.","Restablecer",()=>SaveMusic(null),Blue);
            Action<string,string> add=(title,folder)=>{
                try{
                    if(!LocalArtFolder(folder))return;
                    Item("\uE8B7",title,"","Abrir",()=>OpenAudioFolder(folder,true),Blue);
                }catch(IOException){}catch(UnauthorizedAccessException){}
            };
            add("Mi música",Environment.GetFolderPath(Environment.SpecialFolder.MyMusic));
            add("Descargas",Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads"));
            if(!background&&game!=null&&!String.IsNullOrEmpty(game.InstallDirectory))add("Carpeta del juego",game.InstallDirectory);
            foreach(var drive in DriveInfo.GetDrives())if((drive.DriveType==DriveType.Fixed||drive.DriveType==DriveType.Removable)&&drive.IsReady)add("Unidad "+drive.Name,drive.Name);
            Item("\uE72B",background?"Volver al fondo":"Volver a Música","","B",ExitPicker118,Soft);
            Hint62="A    Abrir carpeta      B    Volver";
            Select(0);
        }
        async void OpenAudioFolder(string directory,bool push){
            int current=++folderRequest;
            int page=version;
            if(push)musicFolders.Push(directory);
            ClearList("Buscando audio…");
            Hint62="B    Carpeta anterior";
            try{
                var entries=await Task.Run(()=>{
                    if(!LocalArtFolder(directory))throw new IOException();
                    return new DirectoryInfo(directory).EnumerateFileSystemInfos()
                        .Where(i=>(i.Attributes&(FileAttributes.Hidden|FileAttributes.System|FileAttributes.ReparsePoint))==0)
                        .Where(i=>i is DirectoryInfo||MusicPaths.AllowedTrack(i.FullName))
                        .OrderByDescending(i=>i is DirectoryInfo).ThenBy(i=>i.Name,StringComparer.CurrentCultureIgnoreCase).ToList();
                });
                if(closed||version!=page||current!=folderRequest||!exploring)return;
                AudioFolderPage(directory,entries,0);
            }catch(Exception){
                if(closed||version!=page||current!=folderRequest||!exploring)return;
                ClearList("Carpeta no disponible");
                Item("\uE72B","Volver","No hay acceso a esta ubicación.","B",()=>BackFromMusic(),Soft);Select(0);
            }
        }
        void AudioFolderPage(string directory,List<FileSystemInfo> entries,int start){
            int end=Math.Min(entries.Count,start+24);
            bool background=BackgroundScope118;
            int request=folderRequest,visit=version;
            Info(background?"FONDO COMPARTIDO":"MÚSICA DEL JUEGO",new DirectoryInfo(directory).Name,
                background?"Elige el fondo para todos los juegos sin música propia.":"Elige la canción para esta portada.");
            Note("B vuelve al nivel anterior. La ruta se guarda solo en este equipo.");
            ClearList("Carpetas y canciones",entries.Count==0?"":(start+1)+"–"+end+"  /  "+entries.Count);
            if(start>0)Item("\uE74A","Página anterior","","Anterior",()=>AudioFolderPage(directory,entries,start-24),Soft);
            foreach(var item in entries.Skip(start).Take(24)){
                var folder=item is DirectoryInfo;
                var path=item.FullName;
                Item(folder?"\uE8B7":"\uE8D6",item.Name,"",folder?"Abrir":"Elegir",()=>{
                    if(closed||tab!=5||visit!=version||request!=folderRequest||background!=BackgroundScope118)return;
                    if(folder)OpenAudioFolder(path,true);
                    else if(!MusicPaths.AllowedTrack(path))Hint62="Pista no disponible. Usa un archivo de audio local.";
                    else if(background)SaveBackground118(path);
                    else SaveMusic(path);
                },folder?Blue:accent);
            }
            if(end<entries.Count)Item("\uE74B","Página siguiente","","Siguiente",()=>AudioFolderPage(directory,entries,end),Soft);
            Item("\uE72B","Volver",entries.Count==0?"Aquí no hay audio compatible.":"","B",()=>BackFromMusic(),Soft);
            Hint62="A    Elegir      B    Volver      LT / RT    Avanzar";
            Select(start>0?1:0);
        }
    }
}
