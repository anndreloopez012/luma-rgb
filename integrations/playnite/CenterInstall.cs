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
        return g!=null&&!g.Hidden&&!g.IsInstalled&&!g.IsRunning&&!g.IsLaunching&&!g.IsInstalling&&!g.IsUninstalling&&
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
                        // Leave other providers' install commands and custom actions intact.
                        if(!busy&&Original.CanExecute(p)){Original.Execute(p);return;}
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
        InstallBackend.Status installStatus;
        InstallBackend.Product offer;
        InstallBackend.Disk[] storage=new InstallBackend.Disk[0];
        string[] clientFolders=new string[0];
        string InstallClient {get{return InstallPointer.Client(game.PluginId);}}
        bool BackFromInstall(){return InstallClient=="Epic"&&BackFromLegendary();}
        bool CurrentInstall(){
            if(closed||InGame154||owner.api==null||!owner.running||tab!=6||game==null)return false;
            var current=owner.api.Database.Games.Get(game.Id);
            return CanOfferInstall(current)&&current.PluginId==game.PluginId&&current.GameId==game.GameId;
        }
        internal static bool CanDelegate(string client,string id){
            return (client=="Steam"&&IsSteamApp(SteamLibraryId,id))||(client=="GOG"&&ShopId(id))||
                (client=="Epic"&&EpicTransfer.SafeId(id))||(client=="Xbox"&&(ShopPattern(id,XboxPfn)||ShopPattern((id??"").ToUpperInvariant(),XboxCode)));
        }
        void NativeAction(){
            string client=InstallClient,id=game.GameId;
            if(Existing90())return;
            if(!CanDelegate(client,id)){
                Item("\uE72B","Ver la ficha en Playnite","La tienda no reconoce el identificador de esta edición. Actualiza la biblioteca antes de volver a intentarlo.",cancelKey,Close,Gold);
                return;
            }
            Item("\uE8A7","Continuar en "+client,"Confirma en la tienda. En el instalador, mantén L3 + R3. RT selecciona y LT vuelve a Playnite.","Abrir",delegate{
                if(!CurrentInstall()||InstallClient!=client||id!=game.GameId){
                    Hint62="La biblioteca cambió. Vuelve a abrir la ficha.";return;
                }
                Handoff90(client);
            });
        }
        void DescribeInstall(){
            if(InstallClient=="Epic"){DescribeLegendary();return;}
            string client=InstallClient;
            var state=installStatus;
            if(state==null){
                Info(client.ToUpperInvariant()+"   /   PC","Preparando","Comprobando la biblioteca y la edición del juego…");
            }else if(state.Title=="Sin transferencia"||state.Title=="Sin copia local"){
                Info(client.ToUpperInvariant()+"   /   PC","Ubicación","El instalador de "+client+" confirma el disco y la ruta.");
                int at=cursor-1;
                if(at>=0&&at<clientFolders.Length){
                    string path=clientFolders[at];
                    var d=storage.FirstOrDefault(disk=>path.StartsWith(disk.Letter,StringComparison.OrdinalIgnoreCase));
                    if(d!=null&&d.Total>0){
                        Note(d.Letter+"   ·   "+InstallBackend.Size(d.Free)+" libres de "+InstallBackend.Size(d.Total));
                        InstallMeter(d.Percent);
                        Note("Espacio libre en esta unidad. Comprueba el destino en el cliente.");
                    }
                }else if(clientFolders.Length>0)Note("Recorre las ubicaciones para consultar el espacio libre. La selección final queda en "+client+".");
            }else{
                Info(client.ToUpperInvariant()+"   /   PC",state.Title,state.Detail);
                if(state.Percent>=0)InstallMeter(state.Percent);
            }
            Hint62=client=="Xbox"?"Windows administra la ruta de las aplicaciones.":
                "Solo se abre "+client+" al elegir Continuar.";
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
            offer=null;installStatus=null;storage=new InstallBackend.Disk[0];clientFolders=new string[0];
            if(InstallClient=="Epic"){LegendaryPage();return;}
            var active=owner.ReceiptFor90(game.Id);
            if(active!=null&&!active.done&&active.Current(game)){Load(11);return;}
            DrawInstall();
            if(owner.api!=null)ObserveInstallation(version,pending.Token);
        }
        void DrawInstall(){
            string client=InstallClient;
            ClearList("Instalar",client=="Xbox"?"Xbox  /  PC":client);
            if(offer!=null){
                Item("\uE896","Instalar",offer.Title,"Windows",SubmitWindowsInstall);
                if(InstallClient=="Xbox"&&offer.Addresses(game.GameId))NativeAction();
            }else if(installStatus!=null){
                if(installStatus.Title=="Sin transferencia"||installStatus.Title=="Sin copia local"||installStatus.Title=="Sin verificar"||installStatus.Title=="Sin completar"||installStatus.Title=="Sin datos"){
                    NativeAction();
                    foreach(var path in clientFolders){
                        var disk=storage.FirstOrDefault(d=>path.StartsWith(d.Letter,StringComparison.OrdinalIgnoreCase));
                        Item("\uEDA2",client=="Steam"?"Biblioteca de Steam":"Ruta detectada",path,disk==null?"Local":InstallBackend.Size(disk.Free)+" libres",()=>{Select(0);Hint62="Confirma la ruta en "+client+". Pulsa de nuevo para continuar.";},Blue);
                    }
                }
                if(installStatus.Title=="Sin completar"||installStatus.Title=="Sin datos")Item("\uE72C","Verificar otra vez","Reintenta la consulta sin abrir otra tienda.","Actualizar",()=>Load(6));
                if(actions.Count==0){
                    bool retry=installStatus.Title=="Sin datos"||installStatus.Title=="Sin completar"||installStatus.Title=="En espera";
                    if(retry)Item("\uE72C","Volver a comprobar",null,"Actualizar",()=>Load(6));
                    else Item("\uE72B","Volver a la biblioteca",null,cancelKey,Close,Blue);
                }
            }
            if(actions.Count==0)DescribeInstall();else Select(0);
        }
        bool SameInstall(int request){return !closed&&tab==6&&version==request&&owner.running;}
        async void ObserveInstallation(int request,CancellationToken token){
            try{
                string client=InstallClient,id=game.GameId;
                var disks=await Task.Run(()=>InstallBackend.Drives(),token);
                if(!SameInstall(request))return;
                storage=disks;
                if(client=="Steam"||client=="GOG"){
                    var paths=await Task.Run(()=>Destinations.ClientLibraries(client),token);
                    if(!SameInstall(request))return;
                    clientFolders=paths;
                }
                if(client=="Xbox"){
                    var job=owner.currentWindowsJob;
                    if(job!=null&&job.Target.Addresses(id)){
                        while(!job.Finished){
                            if(!SameInstall(request))return;
                            installStatus=new InstallBackend.Status("En curso",job.State);
                            if(actions.Count==0)DrawInstall();else DescribeInstall();
                            await Task.Delay(1500,token);
                        }
                        if(!SameInstall(request))return;
                        installStatus=new InstallBackend.Status(job.Installed?"Instalado":"Sin completar",job.State);
                        if(!job.Installed)owner.currentWindowsJob=null;
                        DrawInstall();return;
                    }
                    if(job!=null&&!job.Finished){
                        installStatus=new InstallBackend.Status("En espera","Hay otra instalación de Windows en curso. Comprueba el estado más tarde.");
                        DrawInstall();return;
                    }
                    var installed=await Task.Run(()=>InstallBackend.Registered(id)!=null,token);
                    if(!SameInstall(request))return;
                    if(installed){
                        installStatus=new InstallBackend.Status("Instalado","Windows ya reconoce este paquete. Actualiza la biblioteca de Playnite.");
                        DrawInstall();return;
                    }
                    var product=await InstallBackend.Resolve(id,region,token);
                    if(!SameInstall(request))return;
                    if(product!=null&&!String.Equals(id,product.Family,StringComparison.OrdinalIgnoreCase)&&
                       await Task.Run(()=>InstallBackend.Registered(product.Family)!=null,token)){
                        if(!SameInstall(request))return;
                        installStatus=new InstallBackend.Status("Instalado","Windows ya reconoce la familia del producto. Actualiza tu biblioteca.");
                        DrawInstall();return;
                    }
                    if(product!=null&&await Task.Run(()=>InstallBackend.CanUse(InstallBackend.Winget()),token)){
                        if(!SameInstall(request))return;
                        offer=product;
                        installStatus=new InstallBackend.Status("Disponible","Windows usará la unidad de aplicaciones. Puede requerir una licencia gratuita.");
                    }else{
                        if(!SameInstall(request))return;
                        installStatus=new InstallBackend.Status("Sin verificar","No se confirmó una descarga directa con Windows. Algunos títulos requieren la aplicación Xbox.");
                    }
                    DrawInstall();return;
                }
                do{
                    var result=await Task.Run(()=>InstallBackend.LocalStatus(client,id),token);
                    if(!SameInstall(request))return;
                    bool changed=installStatus==null||installStatus.Title!=result.Title;installStatus=result;if(changed)DrawInstall();else DescribeInstall();
                    if(client!="Steam"&&client!="GOG")return;
                    await Task.Delay(4000,token);
                }while(SameInstall(request));
            }catch(OperationCanceledException){}catch(Exception){
                if(!SameInstall(request))return;
                installStatus=new InstallBackend.Status("Sin datos","No se pudo comprobar el estado. Vuelve a intentarlo.");
                DrawInstall();
            }
        }
        void SubmitWindowsInstall(){
            if(closed||offer==null||owner.api==null||!owner.running||tab!=6)return;
            var current=owner.api.Database.Games.Get(game.Id);
            if(!CanOfferInstall(current)||current.PluginId!=game.PluginId||!offer.Addresses(current.GameId)||
                InstallPointer.Client(current.PluginId)!="Xbox"||
                (owner.currentWindowsJob!=null&&!owner.currentWindowsJob.Finished)){
                Hint62="La biblioteca cambió. Vuelve a comprobar el estado.";return;
            }
            var job=new InstallBackend.Job(offer);
            owner.currentWindowsJob=job;
            owner.Queue70();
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
            if(!CanOfferInstall(g)||InstallPointer.Client(g.PluginId)!="Xbox"||!job.Target.Addresses(g.GameId))return;
            g.IsInstalled=true;api.Database.Games.Update(g);
        }catch(Exception ex){
            if(logger!=null)logger.Warn("Luma · sincronizar paquete de Windows "+ex.GetType().Name);
        }finally{Queue70();}
    }
}
