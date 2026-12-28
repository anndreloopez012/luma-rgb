using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SteamSample=NativeStores160.SteamSample;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Entry=NativeLibrary159.Entry;
using Library=NativeLibrary159;
using Keys=System.Windows.Forms.Keys;

// Store receipts. Handing control to a client is separate from an
// observed transfer and from an installed package. Only Luma jobs can be stopped.
internal sealed partial class ClassicInstall:IDisposable {
    enum State { Request, Pending, Progress, Paused, Checking, Done, Cancelled, Unknown }
    sealed class Receipt {
        internal Entry game;
        internal string xboxFamily="";
        internal string text;
        internal State state;
        internal DateTime seen,changed;
        internal long requested183;
        internal bool stalled;
        internal Transfer job;
        internal int percent=-1;
        internal bool tracked{get{return state==State.Pending||state==State.Progress||state==State.Paused;}}
        internal bool busy{get{return state==State.Request||state==State.Checking||tracked;}}
        internal bool Matches(Entry installed){
            if(installed==null||installed.start==null)return false;
            if(game.source!="Xbox")return installed.id==game.id;
            return xboxFamily!=""&&String.Equals(xboxFamily,NativeStores160.XboxInstalledFamily(installed),StringComparison.OrdinalIgnoreCase);
        }
        internal string Status{
            get{
                switch(state){
                    case State.Done:return "Instalado";
                    case State.Cancelled:return "Cancelada";
                    case State.Paused:return "En pausa";
                    case State.Checking:return percent>=0?percent+" %":"En curso";
                    case State.Request:return "Solicitando";
                    case State.Progress:return stalled?"Sin cambios":percent<0?"En curso":percent+" %";
                    case State.Pending:return "En espera";
                    default:return "Por confirmar";
                }
            }
        }
        SteamSample previous;
        internal void Update(DateTime now,bool local,SteamSample sample){
            if(!tracked)return;
            if(local){state=State.Done;percent=100;text="Juego reconocido en la biblioteca.";return;}
            if(sample!=null&&(game.source!="Steam"||game.token!=sample.app))sample=null;
            if(sample!=null&&sample.Percent>=0){
                var current=sample.paused?State.Paused:State.Progress;
                if(previous==null||state!=current||previous.done!=sample.done||
                    previous.total!=sample.total||previous.staging!=sample.staging)changed=now;
                previous=sample;
                stalled=current==State.Progress&&now-changed>TimeSpan.FromMinutes(3);
                state=current;percent=Math.Min(99,sample.Percent);seen=now;
                text=sample.Percent==100?"Archivos transferidos. Comprobando la instalación…":sample.label;
                if(stalled)text+=" · Sin cambios desde hace más de tres minutos.";
                return;
            }
            // An atomic manifest replacement can leave one poll with no data.
            // Keep the last confirmed percentage while the next sample arrives.
            if(sample==null&&percent>=0&&now-seen<=TimeSpan.FromSeconds(30))return;
            percent=-1;stalled=false;previous=null;
            if(now-seen>TimeSpan.FromMinutes(3)){
                state=State.Unknown;text="Sin confirmación reciente. Revisa la tienda o actualiza la biblioteca.";return;
            }
            state=State.Pending;
            text=sample==null?"Esperando confirmación de "+game.source+".":sample.label;
        }
    }
    readonly List<Receipt> receipts=new List<Receipt>();
    readonly DispatcherTimer timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(700)};
    readonly Action back,refresh,browse;
    readonly Action<string> notice;
    readonly bool test;
    bool disposed,polling;
    DateTime next;
    int version,drive,cursor,first;
    Entry game;
    Disk[] disks=new Disk[0];
    Plan plan;
    string folder,browsing,info,page="";
    string[] dirs=new string[0];
    Receipt selected;
    internal bool Active{get{return !disposed&&page.Length>0;}}
    internal bool Running{get{return savingList||receipts.Any(r=>r.state==State.Request||r.state==State.Checking);}}
    internal ClassicInstall(Grid host,Action back,Action refresh,Action<string> notice,bool test,Action browse=null){
        this.browse=browse;
        this.back=back;this.refresh=refresh;this.notice=notice;this.test=test;
        Build(host);
        timer.Tick+=Poll;
    }
    void Close(){
        ++version;listReview=null;page="";cover.Source=null;layer.Visibility=Visibility.Collapsed;game=null;disks=new Disk[0];
        browsing=folder=null;dirs=new string[0];selected=null;plan=null;rows.Clear();
        // Detach old buttons as well as hiding the modal. Their automation
        // peers and closures must not outlive the download they represented.
        list.Children.Clear();summary.Children.Clear();lastStamp="";back();
    }
    public void Dispose(){
        if(disposed)return;
        disposed=true;++version;timer.Stop();timer.Tick-=Poll;
        var parent=layer.Parent as Panel;if(parent!=null)parent.Children.Remove(layer);
    }
    internal void Downloads(){
        if(disposed||savingList)return;
        ++version;listReview=null;selected=null;page="desk";game=null;cover.Source=null;cursor=first=0;Paint(true);
        if(!test&&library180!=null)ResumeSteam180(version);
    }
    bool EpicBusy(){return receipts.Any(r=>r.job!=null&&r.busy);}
    internal async void Open(Entry item){
        if(disposed||savingList||item==null||!NativeStores160.IsRemote(item))return;
        var prior=receipts.FirstOrDefault(r=>r.game.id==item.id&&r.busy);
        if(prior!=null){Downloads();return;}
        int token=++version;
        game=item;page="read";selected=null;disks=new Disk[0];drive=cursor=first=0;
        plan=null;folder=browsing=null;info="";cover.Source=null;Paint(true);
        if(test)return;
        try{
            if(item.source=="Steam"&&NativeStores160.CanInstall(item)){
                var progress=await Task.Run(()=>NativeStores160.SteamStatusSample(item.token));
                if(token!=version)return;
                if(AttachSteam(item,progress))return;
            }
            var art=await Task.Run(()=>ClassicArt.Get(item,"background")??ClassicArt.Get(item,"cover"));
            if(token!=version)return;
            cover.Source=art;
            var local=await Task.Run(()=>Disks(item.source,0));
            if(token!=version)return;
            disks=local;
            if(item.source=="Epic"){
                if(EpicBusy())info="Hay otra transferencia de Epic en curso.";
                else if(!Id(item.token))info="Falta confirmar la edición en el catálogo de Epic.";
                else{
                    var found=await Task.Run(()=>NativeStores160.CurrentEpic161(item)?Inspect(item.token,false):null);
                    if(token!=version)return;
                    if(found==null)info="Para elegir destino, verifica la sesión y Legendary 0.21.1. También puedes continuar en Epic.";
                    else{
                        plan=found;
                        disks=disks.OrderByDescending(d=>plan.installed?plan.parent.StartsWith(d.root,StringComparison.OrdinalIgnoreCase):Enough(d.free,plan.size)).ToArray();
                    }
                }
            }
        }catch{info="No se pudo comprobar el almacenamiento. Revisa la tienda.";}
        if(token!=version)return;
        SelectDisk(0);Show("location",0);
    }
    void SelectDisk(int step){
        if(disks.Length==0)return;
        drive=(drive+step+disks.Length)%disks.Length;
        folder=disks[drive].suggested;
    }
    async void Browse(string path){
        if(disks.Length==0||page!="location"&&page!="folders")return;
        string root=disks[drive].root;
        int token=++version;browsing=path;Show("read",0);
        var result=test?new string[0]:await Task.Run(()=>Children(path,root));
        if(token!=version)return;
        dirs=result;Show("folders",0);
    }
    void Up(){
        int n=browsing.LastIndexOf('\\');
        if(n<=2||CI.Equals(browsing,Profile))Browse(disks[drive].root);
        else Browse(browsing.Substring(0,n));
    }
    void Show(string nextPage,int at){
        page=nextPage;first=0;cursor=at;Paint(true);
    }
    Receipt Create(Entry item,Transfer job){
        if(item==null||receipts.Any(r=>r.game.id==item.id&&r.busy))return null;
        if(job==null&&!NativeStores160.CanInstall(item))return null;
        if(job!=null&&(!NativeStores160.IsRemote(item)||item.source!="Epic"||!Id(item.token)||
            item.id!=NativeStores160.KeyOf("Epic",item.token)))return null;
        if(job!=null&&EpicBusy())return null;
        receipts.RemoveAll(r=>r.game.id==item.id);
        if(receipts.Count>=12){
            var old=receipts.LastOrDefault(r=>!r.busy);
            if(old==null)return null;
            receipts.Remove(old);
        }
        var receipt=new Receipt{game=item,job=job,state=State.Request,seen=DateTime.UtcNow,
            xboxFamily=item.source=="Xbox"?NativeStores160.XboxFamily(item.token,null):"",
            text=job!=null?"Verificando edición y destino…":"Consultando "+item.source+"…"};
        receipts.Insert(0,receipt);
        Timer183();
        return receipt;
    }
    // Adopt a live Steam transfer when the user reopens a game after a
    // launcher restart. Never send a new Steam URI or claim job ownership.
    bool AttachSteam(Entry item,SteamSample status,Receipt request=null){
        if(disposed||item==null||item.source!="Steam"||!NativeStores160.CanInstall(item)||
            status==null||status.app!=item.token||status.Percent<0)return false;
        var r=request??Create(item,null);
        if(r==null){Downloads();notice("Revisa las descargas activas.");return true;}
        if(r.game!=item||r.job!=null||!receipts.Contains(r))return false;
        r.state=State.Pending;r.Update(DateTime.UtcNow,false,status);next=DateTime.MinValue;
        if(request==null){Downloads();selected=r;Show("receipt",0);}
        else if(page=="desk"||page=="receipt")Paint(false);
        return true;
    }
    void TrackAgain(Receipt r){
        if(disposed||r==null||r!=selected||!receipts.Contains(r)||r.job!=null||r.state!=State.Unknown)return;
        r.state=State.Pending;r.seen=DateTime.UtcNow;r.percent=-1;r.stalled=false;
        r.text="Buscando la instalación en "+r.game.source+"…";
        next=DateTime.MinValue;
        Timer183();
        Show("receipt",0);
    }
    void Finish(Receipt receipt,bool ok,string error){
        if(disposed)return;
        receipt.state=ok?State.Done:receipt.job!=null&&receipt.job.cancelled?State.Cancelled:State.Unknown;
        receipt.text=ok?"Instalación comprobada.":error;
        receipt.percent=ok?100:-1;
        if(receipt.requested183>0&&ok)SaveWatch183();
        if(ok)refresh();
        notice(receipt.game.name+" · "+(ok?"Instalado":receipt.text));
        if(page=="cancel"&&selected==receipt)Show("receipt",0);
        else if(page=="desk"||page=="receipt")Paint(false);
    }
    internal async void Confirmed(Entry item,bool windows){
        if(disposed||test||item==null||windows&&item.source!="Xbox")return;
        var receipt=Create(item,null);
        Downloads();
        if(receipt==null){notice("Comprueba las solicitudes y la edición del juego.");return;}
        try{
            bool remembered=true,accepted=false;
            string productId=item.token;
            string result=await Task.Run(()=>{
                Action<NativeStores160.Product> bind=product=>{
                    string family=NativeStores160.XboxFamily(productId,product);
                    if(family==""||receipt.xboxFamily!="")return;
                    receipt.xboxFamily=family;
                    remembered=NativeStores160.RememberXbox(productId,product);
                };
                if(windows)return NativeStores160.DownloadXbox(item,bind,()=>accepted=true);
                string error=NativeStores160.Install(item);
                // Opening Microsoft Store only initiates the request. Resolve
                // a commercial code to its PFN for this receipt, not by title.
                if(error==""&&item.source=="Xbox"&&receipt.xboxFamily==""){
                    try{bind(NativeStores160.XboxProduct(productId,NativeStores160.WindowsMarket()));}catch{}
                }
                return error;
            });
            if(disposed)return;
            if(!remembered)notice("La relación del paquete Xbox solo está disponible en esta sesión.");
            if(result!=""&&item.source=="Steam"){
                var progress=await Task.Run(()=>NativeStores160.SteamStatusSample(item.token));
                if(disposed||AttachSteam(item,progress,receipt))return;
            }
            if(windows&&AwaitPackage183(receipt,accepted,result))return;
            if(result!=""||windows){Finish(receipt,result=="",result);return;}
            receipt.state=State.Pending;receipt.seen=DateTime.UtcNow;
            receipt.text="Confirma el destino y las opciones en "+item.source+".";
            Accepted183(receipt);
            next=DateTime.MinValue;
            if(page=="desk")Paint(false);
        }catch{Finish(receipt,false,"La tienda no confirmó la solicitud.");}
    }
    async void Submit(){
        if(test||plan==null||disposed||game==null||page!="direct")return;
        var job=new Transfer();var receipt=Create(game,job);
        var request=plan;var path=plan.installed?plan.parent:folder;
        Downloads();
        if(receipt==null){notice("Epic ya tiene una solicitud o cambió la edición.");return;}
        try{
            string result=await Task.Run(()=>RunEpic(receipt.game,request,path,job));
            Finish(receipt,result=="",result);
        }catch{Finish(receipt,false,"No se pudo completar la instalación. Comprueba el destino y la sesión de Epic.");}
        finally{job.Dispose();}
    }
    void DisplayProgress(){
        foreach(var r in receipts.Where(x=>x.job!=null&&x.busy)){
            if(r.job.percent>=0){r.percent=Math.Min(99,r.job.percent);r.state=State.Checking;}
            if(r.job.CanCancel)r.text="Descargando el juego base · "+(r.percent>=0?r.percent+" %":"Preparando archivos");
            else if(r.job.cancelled)r.text="Cancelando…";
        }
        Timer183();
        if(page=="desk"||page=="receipt"){
            string stamp=String.Join("|",receipts.Select(x=>x.Status+x.text+(x.job!=null&&x.job.CanCancel)));
            if(stamp!=lastStamp){lastStamp=stamp;Paint(false);}
        }
    }
    async void Poll(object sender,EventArgs args){
        if(test||disposed)return;
        DisplayProgress();
        if(polling||DateTime.UtcNow<next)return;
        var waiting=receipts.Where(x=>x.tracked||Passive183(x,DateTime.UtcNow)).ToArray();
        if(waiting.Length==0)return;
        polling=true;next=DateTime.UtcNow.AddSeconds(12);
        try{
            var installed=await Task.Run(()=>Library.Read());
            foreach(var r in waiting){
                if(disposed)return;
                if(!receipts.Contains(r)||!r.tracked&&!Passive183(r,DateTime.UtcNow))continue;
                var item=r.game;
                bool found=installed.Any(r.Matches);
                var change=!found&&item.source=="Steam"?await Task.Run(()=>NativeStores160.SteamStatusSample(item.token)):null;
                if(disposed)return;
                if(!receipts.Contains(r)||!r.tracked&&!Passive183(r,DateTime.UtcNow))continue;
                if(found)Finish(r,true,"");else r.Update(DateTime.UtcNow,false,change);
            }
        }catch{foreach(var r in waiting)r.Update(DateTime.UtcNow,false,null);}
        finally{polling=false;if(!disposed)DisplayProgress();}
    }
}
