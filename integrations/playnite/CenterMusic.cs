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
        void MusicPage(){
            exploring=false;musicSubpage=false;folderRequest++;musicFolders.Clear();
            var deck=owner.musicDeck;
            var selected=game!=null&&deck!=null?deck.Personal(game.Id):null;
            bool mute=owner.MusicMuted;
            if(deck==null){
                Info("AUDIO","Música","Activa el tema Luma Deck en pantalla completa para usar las bandas sonoras.");
            }else{
                bool recorded=game!=null&&deck.Recorded(game.Id,selected);
                Info("BANDA SONORA",mute?"En silencio":recorded?"Tu grabación":selected==null?"Automática":"Tu canción",
                    selected==null?"Luma busca el álbum del juego en esta PC. Si falta, suena Órbita, el fondo de Luma.":
                        recorded?"Fragmento del menú de este juego.":"Elegiste un archivo local para esta portada.");
                var status=T("",24,accent,true);
                status.SetResourceReference(TextBlock.TextProperty,"LumaMusicStatus");
                status.TextWrapping=TextWrapping.Wrap;status.MaxHeight=106;status.TextTrimming=TextTrimming.CharacterEllipsis;
                status.Margin=new Thickness(0,18,0,8);feature.Children.Add(status);
                string note=game==null?"":deck.clip.Status(game.Id);
                Note(note==""?"Volumen de fondo en Configuración → Audio.":note);
            }
            ClearList("Música de la tarjeta");
            if(deck!=null){
                if(game!=null){
                    Item("\uE93C","Álbum del juego","Explora las pistas detectadas para esta portada.","Ver pistas",AlbumPage118,accent);
                    Item("\uE8E5","Elegir canción","MP3, WAV, FLAC o M4A desde tu biblioteca local.","Examinar",ChooseMusic,Blue);
                    if(game.IsInstalled&&MenuLoopback118.Supported){
                        if(deck.clip.Armed(game.Id))Item("\uE711","Cancelar grabación","Desactiva el atajo para este juego.","Cancelar",
                            delegate{deck.clip.Cancel("Grabación cancelada.");MusicPage();},Gold);
                        else Item("\uE7C8","Grabar música del menú","Prepara un fragmento local de 25 segundos.","Preparar",Prepare118,Gold);
                    }
                    if(selected!=null)Item("\uE72C","Volver a la selección automática",
                        "Conserva el archivo y vuelve a buscar el álbum.","Restablecer",()=>SaveMusic(null),Blue);
                    if(selected==null&&!String.IsNullOrWhiteSpace(game.Name)){
                        Item("\uE774","Buscar álbum en Steam","Solo se envía el título al abrir el catálogo.","Consultar",delegate{
                            OpenViewer("Steam","https://store.steampowered.com/search/?category1=990&l=spanish&term="+Uri.EscapeDataString(game.Name));
                        },Soft);
                    }
                }
                Item(mute?"\uE767":"\uE74F",mute?"Activar música":"Silenciar música",
                    "Toda la biblioteca. Conserva los sonidos del mando.",mute?"Activar":"Silenciar",delegate{
                        owner.ToggleMusic();MusicPage();
                    });
            }
            if(deck==null)Item("\uE72B","Volver a la ficha","Cerrar el centro del juego.","B",Close,Soft);
            Hint62="Se pausa al jugar o cambiar de aplicación.";
            Select(0);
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
            if(musicFolders.Count==0)MusicPage();
            else{
                musicFolders.Pop();
                if(musicFolders.Count==0)ChooseMusic();else OpenAudioFolder(musicFolders.Peek(),false);
            }
            return true;
        }
        void ChooseMusic(){
            musicSubpage=false;exploring=true;folderRequest++;
            musicFolders.Clear();
            Info("MÚSICA LOCAL","Tu biblioteca","Elige una carpeta con el mando y selecciona la pista para esta portada.");
            Note("MP3, WAV, FLAC o M4A en un disco local. El archivo se queda en su carpeta.");
            ClearList("Elige la ubicación");
            Action<string,string> add=(title,folder)=>{
                try{
                    if(!LocalArtFolder(folder))return;
                    Item("\uE8B7",title,"","Abrir",()=>OpenAudioFolder(folder,true),Blue);
                }catch(IOException){}catch(UnauthorizedAccessException){}
            };
            add("Mi música",Environment.GetFolderPath(Environment.SpecialFolder.MyMusic));
            add("Descargas",Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads"));
            if(game!=null&&!String.IsNullOrEmpty(game.InstallDirectory))add("Carpeta del juego",game.InstallDirectory);
            foreach(var drive in DriveInfo.GetDrives())if((drive.DriveType==DriveType.Fixed||drive.DriveType==DriveType.Removable)&&drive.IsReady)add("Unidad "+drive.Name,drive.Name);
            Item("\uE72B","Volver a Música","","B",MusicPage,Soft);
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
            Info("MÚSICA LOCAL",new DirectoryInfo(directory).Name,"A abre una carpeta o asigna la canción seleccionada al juego.");
            Note("B vuelve al nivel anterior. La ruta se guarda solo en este equipo.");
            ClearList("Carpetas y canciones",entries.Count==0?"":(start+1)+"–"+end+"  /  "+entries.Count);
            if(start>0)Item("\uE74A","Página anterior","","Anterior",()=>AudioFolderPage(directory,entries,start-24),Soft);
            foreach(var item in entries.Skip(start).Take(24)){
                var folder=item is DirectoryInfo;
                var path=item.FullName;
                Item(folder?"\uE8B7":"\uE8D6",item.Name,"",folder?"Abrir":"Elegir",()=>{
                    if(folder)OpenAudioFolder(path,true);
                    else if(MusicPaths.AllowedTrack(path))SaveMusic(path);
                    else Hint62="Pista no disponible. Usa un archivo de audio local.";
                },folder?Blue:accent);
            }
            if(end<entries.Count)Item("\uE74B","Página siguiente","","Siguiente",()=>AudioFolderPage(directory,entries,end),Soft);
            Item("\uE72B","Volver",entries.Count==0?"Aquí no hay audio compatible.":"","B",()=>BackFromMusic(),Soft);
            Hint62="A    Elegir      B    Volver      LT / RT    Avanzar";
            Select(start>0?1:0);
        }
    }
}
