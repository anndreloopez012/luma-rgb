using System;
using System.ComponentModel;
using System.Threading;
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
    InstallBackend.Job currentWindowsJob;
    // The details command can check or cancel an operation already in progress.
    // In contrast, the library would start another installer for any absent game.
    sealed class Activation : ICommand {
        readonly LumaCollections owner;
        internal readonly ICommand Original;
        readonly Window menu;
        readonly Game target;
        readonly bool details;
        internal Activation(LumaCollections o,ICommand c,Window modal=null,Game game=null,bool detail=false){
            owner=o;Original=c;menu=modal;target=game;details=detail;
        }
        public event EventHandler CanExecuteChanged{
            add{Original.CanExecuteChanged+=value;}
            remove{Original.CanExecuteChanged-=value;}
        }
        public bool CanExecute(object p){return Original.CanExecute(p);}
        public void Execute(object p){
            if(owner.running&&owner.artActive){
                if(owner.center!=null)return;
                var selection=target==null?owner.api.MainView.SelectedGames:null;
                var entries=selection==null?null:selection.Take(2).ToArray();
                var g=target??(entries!=null&&entries.Length==1?entries[0]:null);
                if(g==null)return;
                bool busy=g.IsInstalling||g.IsUninstalling||g.IsRunning||g.IsLaunching;
                if(menu!=null||(!g.IsInstalled&&!(details&&busy))){
                    if(!CanOfferInstall(g)){
                        owner.api.Dialogs.ShowMessage(busy?"Hay una operación en curso. Consulta la ficha del juego.":"No hay una instalación integrada para esta ficha.");return;
                    }
                    if(menu!=null)menu.Close();
                    owner.OpenCenter(g,6);return;
                }
            }
            if(Original.CanExecute(p))Original.Execute(p);
        }
    }
    private static readonly DependencyProperty IsObservedProperty=DependencyProperty.RegisterAttached(
        "LumaWatchesInstall",typeof(bool),typeof(LumaCollections),new PropertyMetadata(false));
    private void InstallCommandChanged(object sender,EventArgs args){
        var button=sender as ButtonBase;
        if(button!=null&&button.Command!=null&&!(button.Command is Activation))
            button.SetCurrentValue(ButtonBase.CommandProperty,new Activation(this,button.Command,detail:button.Name=="PART_ButtonContext"));
    }
    bool watchingGameMenu;
    // Start → Install has its own command in GameMenuViewModel. The item's
    // template distinguishes Install from Uninstall, Favorites and custom actions.
    void InstallMenuLoaded(object sender,RoutedEventArgs args){
        if(!running||!artActive)return;
        var b=sender as Button;
        if(b==null||b.Command==null||b.Command is Activation||b.ContentTemplate==null||
            !ReferenceEquals(b.ContentTemplate,b.TryFindResource("GameMenuInstallButtonTemplate")))return;
        var win=Window.GetWindow(b);
        if(win==null||win.GetType().FullName!="Playnite.FullscreenApp.Windows.GameMenuWindow")return;
        var target=MusicDeck.Property(win.DataContext,"Game") as Game;
        if(target!=null&&!target.IsInstalled)
            b.SetCurrentValue(ButtonBase.CommandProperty,new Activation(this,b.Command,win,target));
    }
    void ConnectInstallButton(ButtonBase button){
        if(!watchingGameMenu){
            EventManager.RegisterClassHandler(typeof(Button),FrameworkElement.LoadedEvent,new RoutedEventHandler(InstallMenuLoaded),true);
            watchingGameMenu=true;
        }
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
        bool confirmInstall,showingDrives;
        InstallBackend.Status installStatus;
        InstallBackend.Product offer;
        InstallBackend.Disk[] storage=new InstallBackend.Disk[0];
        string InstallClient {get{return InstallPointer.Client(game.PluginId);}}
        bool BackFromInstall(){
            if(InstallClient=="Epic")return BackFromLegendary();
            if(!confirmInstall&&!showingDrives)return false;
            confirmInstall=false;showingDrives=false;
            DrawInstall();return true;
        }
        void DescribeInstall(){
            if(InstallClient=="Epic"){DescribeLegendary();return;}
            string client=InstallClient;
            if(confirmInstall){
                Info("XBOX   /   PC","Confirmar","Windows usará la unidad configurada para aplicaciones.");
                Note("Microsoft Store puede solicitar una licencia gratuita. No se harán compras.");
                Note("Producto   ·   "+offer.Id);
                hint.Text=cancelKey+"    Cancelar      ·      No se aceptarán contratos por ti.";
                return;
            }
            if(showingDrives||cursor==1){
                if(showingDrives&&cursor>0&&cursor<=storage.Length){
                    var disk=storage[cursor-1];
                    Info("UNIDAD   /   "+disk.Letter,InstallBackend.Size(disk.Free),"Disponibles de "+InstallBackend.Size(disk.Total)+".");
                    InstallMeter(disk.Percent);
                    Note("Espacio libre en este disco.");
                }else{
                    Info("ALMACENAMIENTO","Espacio libre","Unidades locales de este equipo.");
                    foreach(var disk in storage.Take(4))Note(disk.Description);
                }
                hint.Text="El destino depende del proveedor del juego.";
                return;
            }
            var state=installStatus??new InstallBackend.Status("Comprobando","Buscando información de este juego.");
            Info(client.ToUpperInvariant()+"   /   PC",state.Title,state.Detail);
            if(state.Percent>=0)InstallMeter(state.Percent);
            if(client=="Steam")Note("Steam requiere confirmar las nuevas instalaciones en su cliente.");
            if(client=="GOG")Note("Galaxy requiere iniciar la descarga en su cliente.");
            hint.Text=client=="Xbox"?"Solo paquetes de PC verificados en el catálogo de Windows.":"Consulta local. Luma no abrirá la tienda.";
        }
        void InstallMeter(int percent){
            var meter=new Grid{Height=12,Margin=new Thickness(0,26,0,6)};
            meter.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(percent,GridUnitType.Star)});
            meter.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(100-percent,GridUnitType.Star)});
            var track=new Border{Background=B("#40678096"),CornerRadius=new CornerRadius(6)};
            Grid.SetColumnSpan(track,2);meter.Children.Add(track);
            meter.Children.Add(new Border{Background=B(accent),CornerRadius=new CornerRadius(6)});
            feature.Children.Add(meter);Note(percent+" %");
        }
        void InstallationPage(){
            if(InstallClient=="Epic"){LegendaryPage();return;}
            confirmInstall=false;showingDrives=false;offer=null;installStatus=null;
            DrawInstall();
            if(owner.api!=null)ObserveInstallation(version,pending.Token);
        }
        void DrawInstall(){
            string client=InstallClient;
            ClearList("Instalación",client=="Xbox"?"Xbox  /  PC":client);
            if(confirmInstall){
                ClearList("Revisar instalación","Xbox  /  PC");
                Item("\uE72B","Cancelar","Regresa sin iniciar la descarga.",cancelKey,()=>BackFromInstall(),Blue);
                Item("\uE896","Instalar con Windows",offer.Title,offer.Id,SubmitWindowsInstall);
            }else if(showingDrives){
                ClearList("Almacenamiento","Solo lectura");
                Item("\uE72B","Volver","Regresa a la ficha de instalación.",cancelKey,()=>BackFromInstall());
                foreach(var disk in storage)Item("\uEDA2",disk.Description,"Disco local",disk.Percent+" % libre",()=>DescribeInstall(),Blue);
            }else{
                if(client=="Xbox"&&offer!=null){
                    Item("\uE896","Revisar instalación",offer.Title,"Windows",()=>{confirmInstall=true;DrawInstall();});
                }else{
                    Item("\uE72C","Comprobar estado",client=="Xbox"?"Verifica la edición y la disponibilidad para PC.":
                        client=="Steam"?"Consulta los datos de descarga de Steam.":"Busca una copia instalada de GOG.","Actualizar",()=>Load(6));
                }
                Item("\uEDA2","Almacenamiento","Consulta el espacio libre en cada unidad.","Discos",()=>{showingDrives=true;DrawInstall();},Blue);
                Item("\uE72B","Volver al juego","Cierra el panel. Las descargas en curso continúan.",cancelKey,Close);
            }
            Select(0);
        }
        bool SameInstall(int request){return !closed&&tab==6&&version==request&&owner.running;}
        async void ObserveInstallation(int request,CancellationToken token){
            try{
                string client=InstallClient,id=game.GameId;
                var disks=await Task.Run(()=>InstallBackend.Drives(),token);
                if(!SameInstall(request))return;
                storage=disks;
                if(showingDrives)DrawInstall();
                if(client=="Xbox"){
                    var job=owner.currentWindowsJob;
                    if(job!=null&&job.Target.Family==id){
                        while(!job.Finished){
                            if(!SameInstall(request))return;
                            installStatus=new InstallBackend.Status("En curso",job.State);
                            DescribeInstall();
                            await Task.Delay(1500,token);
                        }
                        if(!SameInstall(request))return;
                        installStatus=new InstallBackend.Status(job.Installed?"Instalado":"Sin completar",job.State);
                        if(!job.Installed)owner.currentWindowsJob=null;
                        DescribeInstall();return;
                    }
                    if(job!=null&&!job.Finished){
                        installStatus=new InstallBackend.Status("En espera","Hay otra instalación de Windows en curso. Comprueba el estado más tarde.");
                        DescribeInstall();return;
                    }
                    var installed=await Task.Run(()=>InstallBackend.Registered(id)!=null,token);
                    if(!SameInstall(request))return;
                    if(installed){
                        installStatus=new InstallBackend.Status("Instalado","Windows ya reconoce este paquete. Actualiza la biblioteca de Playnite.");
                        DescribeInstall();return;
                    }
                    var product=await InstallBackend.Resolve(id,region,token);
                    if(!SameInstall(request))return;
                    if(product!=null&&await Task.Run(()=>InstallBackend.CanUse(InstallBackend.Winget()),token)){
                        if(!SameInstall(request))return;
                        offer=product;
                        installStatus=new InstallBackend.Status("Disponible","Paquete de Microsoft Store verificado para PC. Revisa la edición antes de confirmar.");
                        if(!showingDrives){int i=cursor;DrawInstall();Select(i);}
                    }else{
                        if(!SameInstall(request))return;
                        installStatus=new InstallBackend.Status("Sin verificar","No se confirmó una descarga directa con Windows. Algunos títulos requieren la aplicación Xbox.");
                    }
                    DescribeInstall();return;
                }
                do{
                    var result=await Task.Run(()=>InstallBackend.LocalStatus(client,id),token);
                    if(!SameInstall(request))return;
                    installStatus=result;DescribeInstall();
                    if(client!="Steam")return;
                    await Task.Delay(4000,token);
                }while(SameInstall(request));
            }catch(OperationCanceledException){}catch(Exception){
                if(!SameInstall(request))return;
                installStatus=new InstallBackend.Status("Sin datos","No se pudo comprobar el estado. Vuelve a intentarlo.");
                DescribeInstall();
            }
        }
        void SubmitWindowsInstall(){
            if(closed||!confirmInstall||offer==null||owner.api==null||!owner.running||tab!=6)return;
            var current=owner.api.Database.Games.Get(game.Id);
            if(!CanOfferInstall(current)||current.PluginId!=game.PluginId||current.GameId!=offer.Family||
                InstallPointer.Client(current.PluginId)!="Xbox"||
                (owner.currentWindowsJob!=null&&!owner.currentWindowsJob.Finished)){
                hint.Text="La biblioteca cambió. Vuelve a comprobar el estado.";return;
            }
            var job=new InstallBackend.Job(offer);
            owner.currentWindowsJob=job;
            owner.RunWindowsInstall(job,game.Id,region);
            Load(6);
        }
    }
    // The transfer outlives the panel. Only register a game when Windows
    // confirms that exact package and the user's original library entry survives.
    async void RunWindowsInstall(InstallBackend.Job job,Guid gameId,string marketCode){
        try{
            await Task.Run(()=>job.Download(marketCode));
            if(!job.Installed||!running||dispatcher.HasShutdownStarted)return;
            var g=api.Database.Games.Get(gameId);
            if(!CanOfferInstall(g)||InstallPointer.Client(g.PluginId)!="Xbox"||g.GameId!=job.Target.Family)return;
            g.IsInstalled=true;api.Database.Games.Update(g);
        }catch(Exception ex){
            if(logger!=null)logger.Warn("Luma · sincronizar paquete de Windows "+ex.GetType().Name);
        }
    }
}
