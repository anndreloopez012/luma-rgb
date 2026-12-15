using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using Playnite.SDK.Models;

public sealed partial class LumaCollections {
    // A handoff is not proof of a download. Only SDK state or an exact local
    // record can promote it to a transfer. Never write a client's metadata.
    internal enum Stage90 { Pending, Download, Paused, Local, Installed, Cancelled, Unknown }
    internal sealed class Receipt90 {
        internal Guid game,provider;
        internal string key,source,name,detail,family;
        internal DateTime started;
        internal int percent=-1;
        internal Stage90 stage;
        internal bool download {get{return stage==Stage90.Download||stage==Stage90.Paused;}}
        internal bool done {get{return stage==Stage90.Installed||stage==Stage90.Cancelled||stage==Stage90.Unknown;}}
        internal string caption {
            get{
                switch(stage){
                    case Stage90.Download:return percent>=0?percent+" %":"Descargando";
                    case Stage90.Paused:return "En pausa";
                    case Stage90.Installed:return "Instalado";
                    case Stage90.Local:return "En disco";
                    case Stage90.Cancelled:return "Cancelada";
                    case Stage90.Unknown:return "Por confirmar";
                    default:return "En espera";
                }
            }
        }
        internal bool Current(Game g){
            return g!=null&&!g.Hidden&&g.Id==game&&g.PluginId==provider&&g.GameId==key;
        }
        internal void Observe(bool installed,bool installing,bool cancelled,InstallBackend.Status status,DateTime now){
            if(installed){stage=Stage90.Installed;percent=100;detail="Playnite confirmó la instalación.";return;}
            if(cancelled){stage=Stage90.Cancelled;percent=-1;detail="Playnite notificó la cancelación.";return;}
            if(done)return;
            percent=-1;
            if(now-started>TimeSpan.FromHours(12)){
                stage=Stage90.Unknown;detail="Terminó el seguimiento. Comprueba el estado en la tienda.";return;
            }
            if(status!=null&&status.Title=="En el disco"){
                stage=Stage90.Local;
                detail="Copia local detectada. Actualiza la biblioteca si Playnite todavía no la reconoce.";
                return;
            }
            if(status!=null&&new[]{"Descarga","En pausa","Preparación"}.Contains(status.Title)&&status.Percent>=0&&status.Percent<=100){
                stage=status.Title=="En pausa"?Stage90.Paused:Stage90.Download;
                detail=status.Detail;percent=status.Percent;return;
            }
            if(installing){
                stage=Stage90.Download;
                detail="Playnite está instalando el juego. La tienda aún no informa del progreso.";return;
            }
            stage=now-started>TimeSpan.FromMinutes(3)?Stage90.Unknown:Stage90.Pending;
            detail=stage==Stage90.Unknown?"Sin confirmación. Revisa la biblioteca o las solicitudes de "+source+".":
                "Esperando confirmación de "+source+". Termina la selección de destino en el cliente.";
        }
    }
    List<Receipt90> receipts90=new List<Receipt90>();
    DispatcherTimer deskClock90;
    bool checking90;
    int revision90;
    Receipt90 ReceiptFor90(Guid id){return receipts90==null?null:receipts90.FirstOrDefault(x=>x.game==id);}
    bool TrackingTransfer90(Guid id){var r=ReceiptFor90(id);return r!=null&&r.download;}
    Receipt90 Begin90(Game game,InstallBackend.Product offer){
        if(game==null||game.Hidden||!CanOfferInstall(game))return null;
        var record=ReceiptFor90(game.Id);
        if(record!=null&&record.Current(game)&&!record.done)return null;
        if(record!=null)receipts90.Remove(record);
        if(receipts90.Count>=12){
            var old=receipts90.LastOrDefault(x=>x.done||x.stage==Stage90.Local);
            if(old==null)return null;
            receipts90.Remove(old);
        }
        var item=new Receipt90{game=game.Id,provider=game.PluginId,key=game.GameId,name=Text70(game.Name,130),
            source=InstallPointer.Client(game.PluginId),started=DateTime.UtcNow,
            family=game.PluginId==XboxPlugin&&offer!=null&&offer.Addresses(game.GameId)?offer.Family:null};
        item.Observe(false,false,false,null,DateTime.UtcNow);
        receipts90.Insert(0,item);revision90++;
        if(deskClock90==null){
            deskClock90=new DispatcherTimer(DispatcherPriority.Background,dispatcher){Interval=TimeSpan.FromSeconds(5)};
            deskClock90.Tick+=Poll90;
        }
        deskClock90.Start();
        return item;
    }
    void StopDesk90(){
        if(deskClock90!=null){deskClock90.Stop();deskClock90.Tick-=Poll90;deskClock90=null;}
        if(receipts90!=null)receipts90.Clear();
    }
    void ReceiptResult90(Game game,bool installed){
        if(!running||dispatcher==null||dispatcher.HasShutdownStarted||game==null)return;
        var id=game.Id;
        dispatcher.BeginInvoke(new Action(delegate{
            if(!running)return;
            var r=ReceiptFor90(id);
            if(r!=null&&r.Current(game)){r.Observe(installed,false,!installed,null,DateTime.UtcNow);revision90++;Queue70();}
        }),DispatcherPriority.Background);
    }
    static InstallBackend.Status Probe90(Receipt90 item){
        try{
            if(item.source=="Steam"||item.source=="GOG")return InstallBackend.LocalStatus(item.source,item.key);
            if(item.source=="Xbox"&&InstallBackend.Registered(item.family??item.key)!=null)return new InstallBackend.Status("En el disco","");
        }catch{}
        return null;
    }
    async void Poll90(object sender,EventArgs ignored){
        if(checking90||!running||deskClock90==null)return;
        checking90=true;
        try{
            foreach(var r in receipts90.ToArray()){
                if(!running)return;
                var game=api.Database.Games.Get(r.game);
                if(!r.Current(game)){receipts90.Remove(r);revision90++;Queue70();continue;}
                if(r.done)continue;
                var prior=r.stage;int percent=r.percent;
                var probe=await Task.Run(()=>Probe90(r));
                if(!running||!receipts90.Contains(r))return;
                game=api.Database.Games.Get(r.game);
                if(!r.Current(game)){receipts90.Remove(r);revision90++;Queue70();continue;}
                r.Observe(game.IsInstalled,game.IsInstalling,false,probe,DateTime.UtcNow);
                if(prior!=r.stage){revision90++;Queue70();}
                else if(percent!=r.percent){revision90++;Queue70();}
            }
            if(deskClock90!=null&&receipts90.All(r=>r.done))deskClock90.Stop();
        }catch(Exception ex){if(logger!=null)logger.Warn("Luma · seguimiento de instalación "+ex.GetType().Name);}
        finally{checking90=false;}
    }
    // Only an explicit LT gesture from the armed installer can ask Windows to
    // return to the already running library. No synthetic keypresses, clicks
    // or focus recovery after the player moved to another application.
    internal static bool CanReturn90(IntPtr armed,IntPtr active,string title,string current,string client){
        return armed!=IntPtr.Zero&&armed==active&&title==current&&DialogCursor.InstallerOnly(client,title);
    }
    void Return90(IntPtr target,string title,string client){
        string current;
        if(!running||!artActive||!CanReturn90(target,DialogCursor.Dialog(client,out current),title,current,client))return;
        var app=Application.Current;
        var host=app==null?null:app.MainWindow;
        if(host==null||!host.IsVisible||!host.IsEnabled||GetForegroundWindow()!=target)return;
        if(host.WindowState==WindowState.Minimized)host.WindowState=WindowState.Normal;
        if(GetForegroundWindow()==target)host.Activate();
    }

    internal sealed partial class GameCenter {
        void Handoff90(string client){
            var record=owner.Begin90(game,offer);
            if(record==null){Hint62="Revisa las operaciones de Mi consola antes de volver a solicitar la instalación.";return;}
            owner.WatchInstaller(client);
            try{
                owner.api.InstallGame(game.Id);
                if(!closed&&owner.running)Load(11);
            }catch{
                owner.StopInstallPointer();owner.receipts90.Remove(record);owner.revision90++;
                throw;
            }
        }
        bool Existing90(){
            var r=game==null?null:owner.ReceiptFor90(game.Id);
            if(r==null||r.done||!r.Current(game))return false;
            Item("\uE896","Seguir la instalación",r.detail,r.caption,()=>Load(11),Mint);
            return true;
        }
        void ShowReceipt90(Receipt90 r){
            Item(r.done?"\uE73E":"\uE896",r.name,r.source+"   ·   "+r.detail,r.caption,()=>{
                if(owner.api==null)return;
                var target=owner.api.Database.Games.Get(r.game);
                if(!r.Current(target)){Hint62="El juego ya no coincide. Actualiza tu biblioteca.";return;}
                if(target.IsInstalled){owner.api.MainView.SelectGame(r.game);Close();return;}
                if(r.done&&CanOfferInstall(target)){Close();owner.OpenCenter(target,6);return;}
                owner.Poll90(null,EventArgs.Empty);
                Hint62="Estado solicitado. Continúa desde el cliente si pide confirmación.";
            },r.stage==Stage90.Installed?Mint:r.download?Blue:Gold);
        }
    }
}
