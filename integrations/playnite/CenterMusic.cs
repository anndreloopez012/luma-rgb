using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;

public sealed partial class LumaCollections{
    internal sealed partial class GameCenter{
        void MusicPage(){
            exploring=false;folderRequest++;musicFolders.Clear();
            var deck=owner.musicDeck;
            var selected=game!=null&&deck!=null?deck.Personal(game.Id):null;
            bool mute=owner.MusicMuted;
            if(deck==null){
                Info("AUDIO","Música","Para activar el sonido por tarjeta, usa el tema Luma Deck en pantalla completa.");
            }else{
                Info("AL ELEGIR UN JUEGO",mute?"En silencio":selected==null?"Automática":"Tu canción",
                    selected==null?"Usa la banda sonora local del juego o crea un ambiente estéreo para su portada.":"");
                if(selected!=null){
                    var title=T(Path.GetFileNameWithoutExtension(selected),26,Soft);
                    title.TextWrapping=TextWrapping.Wrap;title.LineHeight=36;title.MaxHeight=72;
                    feature.Children.Add(title);
                }
                var status=T("",25,accent,true);
                status.SetResourceReference(TextBlock.TextProperty,"LumaMusicStatus");
                status.Margin=new Thickness(0,20,0,8);feature.Children.Add(status);
                Note("Ajusta el volumen de fondo en Configuración → Audio.");
            }
            ClearList("Música de la tarjeta");
            if(deck!=null){
                Item(mute?"\uE767":"\uE74F",mute?"Activar música":"Silenciar música",
                    "Se aplica a la biblioteca. Conserva los sonidos del mando.",mute?"Activar":"Silenciar",delegate{
                        owner.ToggleMusic();MusicPage();
                    });
                if(game!=null){
                    Item("\uE8E5","Elegir canción","Selecciona un MP3, WAV, FLAC o M4A de este equipo.","Examinar",ChooseMusic,Blue);
                    if(selected!=null)Item("\uE72C","Volver a la selección automática",
                        "Conserva el archivo de sonido en su ubicación original.","Restablecer",delegate{
                            SaveMusic(null);
                        },Gold);
                }
            }
            Item("\uE72B","Volver a la ficha","Cerrar el centro del juego.","B",Close,Soft);
            hint.Text="La música se pausa al iniciar una partida o salir de Playnite.";
            Select(0);
        }
        void SaveMusic(string path){
            try{
                owner.musicDeck.Assign(game.Id,path);
                MusicPage();
                hint.Text=path==null?"Se restauró la selección automática.":"Se guardó la ruta de la canción en este equipo.";
            }catch(IOException){hint.Text="No se pudo guardar la selección. Comprueba el archivo y los permisos.";}
            catch(UnauthorizedAccessException){hint.Text="Luma no tiene permiso para guardar la selección.";}
        }
        int folderRequest;
        readonly Stack<string> musicFolders=new Stack<string>();
        bool exploring;
        bool BackFromMusic(){
            if(!exploring)return false;
            if(musicFolders.Count==0)MusicPage();
            else{
                musicFolders.Pop();
                if(musicFolders.Count==0)ChooseMusic();else OpenAudioFolder(musicFolders.Peek(),false);
            }
            return true;
        }
        void ChooseMusic(){
            exploring=true;folderRequest++;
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
            foreach(var drive in DriveInfo.GetDrives())if(drive.DriveType==DriveType.Fixed&&drive.IsReady)add("Unidad "+drive.Name,drive.Name);
            Item("\uE72B","Volver a Música","","B",MusicPage,Soft);
            hint.Text="A    Abrir carpeta      B    Volver";
            Select(0);
        }
        async void OpenAudioFolder(string directory,bool push){
            int current=++folderRequest;
            int page=version;
            if(push)musicFolders.Push(directory);
            ClearList("Buscando audio…");
            hint.Text="B    Carpeta anterior";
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
                    else hint.Text="Pista no disponible. Usa un archivo de audio local.";
                },folder?Blue:accent);
            }
            if(end<entries.Count)Item("\uE74B","Página siguiente","","Siguiente",()=>AudioFolderPage(directory,entries,end),Soft);
            Item("\uE72B","Volver",entries.Count==0?"Aquí no hay audio compatible.":"","B",()=>BackFromMusic(),Soft);
            hint.Text="A    Elegir      B    Volver      LT / RT    Avanzar";
            Select(start>0?1:0);
        }
    }
}
