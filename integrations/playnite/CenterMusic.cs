using System;
using System.IO;
using System.Windows;
using Microsoft.Win32;

public sealed partial class LumaCollections{
    internal sealed partial class GameCenter{
        void MusicPage(){
            var deck=owner.musicDeck;
            var selected=game!=null&&deck!=null?deck.Personal(game.Id):null;
            bool mute=owner.MusicMuted;
            if(deck==null){
                Info("AUDIO","Música","Para activar el sonido por tarjeta, usa el tema Luma Deck en pantalla completa.");
            }else{
                Info("AL ELEGIR UN JUEGO",mute?"En silencio":selected==null?"Automática":"Tu canción",
                    selected==null?"Primero se busca la banda sonora local de este juego. Si falta, se crea una pieza instrumental propia.":Path.GetFileNameWithoutExtension(selected));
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
                            deck.Assign(game.Id,null);MusicPage();
                        },Gold);
                }
            }
            Item("\uE72B","Volver a la ficha","Cerrar el centro del juego.","B",Close,Soft);
            hint.Text="La música se pausa al iniciar una partida o salir de Playnite.";
            Select(0);
        }
        void ChooseMusic(){
            if(owner.musicDeck==null||game==null)return;
            var dialog=new OpenFileDialog{Title="Elegir música para la tarjeta",CheckFileExists=true,Multiselect=false,
                RestoreDirectory=true,Filter="Audio local|*.mp3;*.wav;*.flac;*.m4a"};
            if(dialog.ShowDialog(Window.GetWindow(layer))==true){
                if(!MusicPaths.AllowedTrack(dialog.FileName)){
                    hint.Text="Elige audio en un disco local, de menos de 512 MB.";
                }else{
                    owner.musicDeck.Assign(game.Id,dialog.FileName);
                    MusicPage();
                    hint.Text="Se guardó la ruta de la canción en este equipo.";
                }
            }
            if(!closed)layer.Focus();
        }
    }
}
