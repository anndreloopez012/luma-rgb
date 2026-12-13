using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Playnite.SDK.Models;

public sealed partial class LumaCollections {
    internal static bool CanOfferInstall(Game g){
        return g!=null&&!g.IsInstalled&&!g.IsRunning&&!g.IsLaunching&&!g.IsInstalling&&!g.IsUninstalling&&
            !String.IsNullOrWhiteSpace(g.GameId)&&InstallPointer.Client(g.PluginId)!="";
    }
    internal static string BigPictureRoute(Game g){
        return CanOfferInstall(g)&&IsSteamApp(g.PluginId,g.GameId)
            ?"steam://open/bigpicture/librarydetails/"+g.GameId:null;
    }
    int storeRequest;
    // Steam can drop the initial library route during the switch from desktop.
    // Open the shell first, then send one navigation request while Steam has focus.
    async void NavigateBigPicture(Game game,string route,int request){
        try{
            var elapsed=Stopwatch.StartNew();
            long front=-1,seen=-1;
            while(elapsed.ElapsedMilliseconds<20000){
                await Task.Delay(220);
                if(request!=storeRequest||!running||!artActive||dispatcher.HasShutdownStarted)return;
                long now=elapsed.ElapsedMilliseconds;
                if(!InstallPointer.SteamFront()){
                    if(seen>=0&&now-seen>1800){logger.Info("Luma · cambio de ventana, navegación cancelada");return;}
                    front=-1;
                    continue;
                }
                seen=now;
                if(front<0)front=now;
                // Big Picture plays an intro before it accepts library routes.
                if(now<10200||now-front<1700)continue;
                if(BigPictureRoute(api.Database.Games.Get(game.Id))!=route||!InstallPointer.SteamFront())return;
                Process.Start(new ProcessStartInfo(route){UseShellExecute=true});
                logger.Info("Luma · ficha solicitada a Big Picture");
                return;
            }
            logger.Info("Luma · espera de Big Picture agotada");
        }catch(Exception ex){logger.Warn("Luma · ficha en Steam "+ex.GetType().Name);}
    }
    // Keep Playnite's own action (play, stop, cancel, emulator, another provider)
    // for every state except an explicit install from an eligible library.
    sealed class Activation : ICommand {
        readonly LumaCollections owner;
        internal readonly ICommand Original;
        internal Activation(LumaCollections o,ICommand c){owner=o;Original=c;}
        public event EventHandler CanExecuteChanged{
            add{Original.CanExecuteChanged+=value;}
            remove{Original.CanExecuteChanged-=value;}
        }
        public bool CanExecute(object p){return Original.CanExecute(p);}
        public void Execute(object p){
            if(owner.running&&owner.artActive){
                if(owner.center!=null)return;
                var games=owner.api.MainView.SelectedGames;
                var selected=games==null?null:games.Take(2).ToList();
                var g=selected!=null&&selected.Count==1?selected.First():null;
                if(CanOfferInstall(g)){owner.OpenCenter(g,6);return;}
            }
            if(Original.CanExecute(p))Original.Execute(p);
        }
    }
    private static readonly DependencyProperty IsObservedProperty=DependencyProperty.RegisterAttached(
        "LumaWatchesInstall",typeof(bool),typeof(LumaCollections),new PropertyMetadata(false));
    private void InstallCommandChanged(object sender,EventArgs args){
        var button=sender as ButtonBase;
        if(button!=null&&button.Command!=null&&!(button.Command is Activation))
            button.SetCurrentValue(ButtonBase.CommandProperty,new Activation(this,button.Command));
    }
    void ConnectInstallButton(ButtonBase button){
        if(button==null)return;
        if(!(bool)button.GetValue(IsObservedProperty)){
            button.SetValue(IsObservedProperty,true);
            var descriptor=DependencyPropertyDescriptor.FromProperty(ButtonBase.CommandProperty,typeof(ButtonBase));
            descriptor.AddValueChanged(button,InstallCommandChanged);
            button.Unloaded+=delegate{
                descriptor.RemoveValueChanged(button,InstallCommandChanged);
                button.ClearValue(IsObservedProperty);
            };
        }
        InstallCommandChanged(button,EventArgs.Empty);
    }
    void ConnectLibrary(ListBox list){
        if(list==null||!running||!artActive)return;
        try{
            // The Enter binding identifies the same command used by Playnite's
            // controller input, including swapped confirm / launch preferences.
            var enter=list.InputBindings.OfType<KeyBinding>().FirstOrDefault(k=>k.Key==System.Windows.Input.Key.Enter);
            if(enter==null||enter.Command==null)return;
            var bound=enter.Command as Activation;
            var original=bound==null?enter.Command:bound.Original;
            var activation=bound??new Activation(this,original);
            int count=0;
            foreach(InputBinding b in list.InputBindings){
                if(!b.IsFrozen&&ReferenceEquals(b.Command,original)){b.Command=activation;count++;}
            }
            if(count>0){
                ConnectInstallButton(FindElement(ConsoleRoot(),"PART_ButtonInstall") as ButtonBase);
                logger.Info("Luma · acciones de instalación conectadas "+count);
            }
        }catch(Exception ex){logger.Warn("Luma · instalación "+ex.GetType().Name);}
    }
    internal sealed partial class GameCenter {
        int TabCount{get{return CanOfferInstall(game)?Titles.Length:Titles.Length-1;}}
        void DescribeInstall(){
            if(cursor==actions.Count-2){Guide();return;}
            var client=InstallPointer.Client(game.PluginId);
            hint.Text="La descarga se gestiona en "+client+".";
            if(cursor==0&&BigPictureRoute(game)!=null){
                Info("STEAM   /   MANDO","Big Picture","Espera unos 10 segundos mientras se abre la ficha en Steam. Elige Instalar con el mando.");
                Note("Revisa el espacio disponible y elige dónde guardar el juego.");
                Note("Para volver, sal de Big Picture o cambia de aplicación.");
                return;
            }
            InstallationIntro(client);
        }
        void InstallationIntro(string client){
            Info(client.ToUpperInvariant()+"   /   INSTALACIÓN","Tú decides",
                "Elige la unidad y las opciones que ofrezca la tienda antes de confirmar.");
            Note("Para usar el cursor en un instalador compatible, mantén L3 + R3 un segundo y suelta ambos.");
            Note("Mueve el stick izquierdo antes de pulsar RT. Con LT vuelves y sales del cursor.");
        }
        void InstallationPage(){
            var client=InstallPointer.Client(game.PluginId);
            var big=BigPictureRoute(game)!=null;
            ClearList("Elige cómo instalar",client=="Xbox"?"Xbox  /  PC":client);
            if(big)Item("\uE7FC","Steam Big Picture","Abre la ficha en Steam. Elige Instalar con el mando.","Recomendado",()=>StartInstall(true));
            var sub=client=="Epic"?"Abre Epic Games. Busca el título en Biblioteca y elige Instalar.":
                client=="GOG"?"Abre GOG GALAXY. Elige Instalar en la ficha del juego.":
                client=="Xbox"?"Continúa en Xbox o Microsoft Store según el juego. El cursor solo funciona en Xbox.":
                "Usa el diálogo de Steam con sus opciones de almacenamiento y accesos directos.";
            Item("\uE896","Instalador de "+client,sub,"Original",()=>StartInstall(false),Blue);
            Item("\uE8A7","Controles del cursor","Stick izquierdo para mover · Derecho para desplazar · RT para hacer clic.","Ver guía",Guide,Gold);
            Item("\uE72B","Volver a Playnite","Cierra esta vista sin abrir la tienda.","B",Close);
            hint.Text="La descarga se gestiona en "+client+".";
        }
        void Guide(){
            Info("CURSOR   /   L3 + R3","Cómo usarlo","Pulsa ambos sticks durante un segundo en la ventana de la tienda. Suéltalos y mueve el izquierdo.");
            Note("RT hace clic. LT envía Esc y termina. Pulsa ambos sticks para salir sin enviar Esc.");
            Note("Se desactiva al cambiar de ventana. Usa ratón o teclado para cuentas y permisos.");
            hint.Text="Solo en ventanas compatibles · 90 s de inactividad";
        }
        void StartInstall(bool big){
            if(closed||owner.api==null||!owner.running)return;
            try{
                var current=owner.api.Database.Games.Get(game.Id);
                if(!CanOfferInstall(current)||current.PluginId!=game.PluginId||current.GameId!=game.GameId){
                    hint.Text="El estado cambió. Vuelve a la biblioteca.";return;
                }
                var route=BigPictureRoute(current);
                if(big&&route==null){hint.Text="Elige el instalador original.";return;}
                owner.StopInstallPointer();
                if(big){
                    Process.Start(new ProcessStartInfo("steam://open/bigpicture"){UseShellExecute=true});
                    Close();
                    owner.NavigateBigPicture(current,route,owner.storeRequest);
                }else{
                    Close();
                    owner.ArmInstallPointer(current.PluginId);
                    owner.api.InstallGame(current.Id);
                }
            }catch(Exception ex){
                owner.StopInstallPointer();
                owner.logger.Warn("Luma · abrir instalador "+ex.GetType().Name);
                if(closed)owner.api.Dialogs.ShowMessage("Comprueba que el cliente está instalado y tu biblioteca está vinculada.");
                else hint.Text="No se pudo abrir Steam. Prueba la otra opción.";
            }
        }
    }
}
