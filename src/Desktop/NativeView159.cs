using System;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using System.IO;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using Title159=NativeLibrary159.Entry;

partial class Luz {
#if LUMA_PARITY
    WpfLibrary161 native159;
#else
    NativeView159 native159;
#endif
    internal static string NativePrefs159{get{return Path.Combine(DataDir,"biblioteca-local159.json");}}
    internal sealed class NativeOrder159 {
        public List<string> favorites=new List<string>(),recent=new List<string>();
        public bool migrated,catalog160;
        public Dictionary<string,string> last160=new Dictionary<string,string>();
        public Dictionary<string,long> played160=new Dictionary<string,long>();
        public Dictionary<string,History159> history=new Dictionary<string,History159>();
        internal void Push(string id){
            last160[id]=DateTime.UtcNow.ToString("o");recent.Remove(id);recent.Insert(0,id);if(recent.Count>256)recent.RemoveRange(256,recent.Count-256);
        }
        internal void Star(string id){if(!favorites.Remove(id))favorites.Insert(0,id);}
        internal Title159[] Filter(IEnumerable<Title159> all,string group,string term){
            var query=all.Where(x=>String.IsNullOrWhiteSpace(term)||
                System.Globalization.CultureInfo.CurrentCulture.CompareInfo.IndexOf(x.name,term.Trim(),
                    System.Globalization.CompareOptions.IgnoreCase|System.Globalization.CompareOptions.IgnoreNonSpace)>=0);
            if(group=="Favoritos"||group=="Recientes"){
                var list=group=="Favoritos"?favorites:recent;
                return query.Where(x=>list.Contains(x.id)).OrderBy(x=>list.IndexOf(x.id)).ToArray();
            }
            return query.Where(x=>group=="Instalados"||group=="Todos"||group=="Por instalar"||x.source==group).OrderBy(x=>x.name,StringComparer.CurrentCultureIgnoreCase).ToArray();
        }
        internal static NativeOrder159 Read(string path){
            if(!File.Exists(path))return new NativeOrder159();
            if(new FileInfo(path).Length>1048576)throw new InvalidDataException();
            return Decode181(File.ReadAllText(path));
        }
        internal static NativeOrder159 Decode181(string json){
            var data=new JavaScriptSerializer().Deserialize<NativeOrder159>(json);
            if(data==null||data.last160==null||data.last160.Count>20000||data.last160.Any(p=>p.Value==null||p.Value.Length>36)||data.favorites==null||data.recent==null||data.recent.Count>256||
                data.played160==null||data.played160.Count>20000||data.played160.Any(p=>p.Key.Length>144||p.Value<0||p.Value>3155760000L)||
                data.history==null||data.history.Count>20000||data.history.Any(p=>p.Value==null||p.Key.Length>144)||
                data.favorites.Concat(data.recent).Any(x=>String.IsNullOrEmpty(x)||x.Length>144))throw new InvalidDataException();
            return data;
        }
    }
    bool HasNative159{get{return native159!=null&&!native159.IsDisposed&&native159.Visible;}}
    void OpenNative159(){
        if(Disposing||IsDisposed)return;
        if(wide154!=null)LeaveWide156(false);
        if(sheet154!=null)sheet154.End(false);
        if(!HasNative159){
#if LUMA_PARITY
            native159=new WpfLibrary161(this);
            native159.Show();
#else
            native159=new NativeView159(this,false);
            native159.Icon=Icon;native159.Show();
#endif
        }
        Focus154(native159.Handle);
    }
    sealed partial class NativeView159:Form{
        readonly bool preview;
        readonly Luz app;
        readonly Stopwatch watch=Stopwatch.StartNew();
        readonly Timer frame=new Timer{Interval=28};
        readonly PadGesture153 gesture=new PadGesture153();
        NativeOrder159 order=new NativeOrder159();
        Title159[] all=new Title159[0],visible=new Title159[0];
        string[] groups={"Instalados","Recientes","Favoritos"};
        int group,at,keyboardAt,hoverTop=-1;
        bool grid,keyboard,detail,busy,dispatch160,invalidPrefs;
        long changed,alertUntil;
        string alert="",term="",typed="";
        const string letters="ABCDEFGHIJKLMNÑOPQRSTUVWXYZ0123456789 -<";
        const int cols=8,capacity=16;
        Title159 Selected{get{return at>=0&&at<visible.Length?visible[at]:null;}}
        bool More{get{return !grid&&visible.Length>10&&at==10;}}
        int Slots{get{return grid?visible.Length:Math.Min(11,visible.Length);}}
        internal NativeView159(Luz host,bool test){
            app=host;preview=test;
            AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;KeyPreview=true;
            FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
            Bounds=preview?new Rectangle(0,0,1600,900):Screen.FromHandle(app.Handle).Bounds;
            BackColor=Color.FromArgb(7,14,27);Text="Luma · Biblioteca nativa";
            if(!preview){
                ReadPlayer160();
                Shown+=delegate{frame.Start();Scan();};
                Activated+=delegate{gesture.Reset();Invalidate();};
                Deactivate+=delegate{gesture.Reset();MediaTick160(false);};
                frame.Tick+=delegate{
                    bool foreground=GetForegroundWindow()==Handle&&app.sheet154==null&&Enabled&&WindowState!=FormWindowState.Minimized;
                    bool motion=MediaTick160(foreground&&!grid&&!busy&&!keyboard&&!More&&migration159==null&&page160==""&&!working160);
                    if(!foreground){gesture.Reset();frame.Interval=160;return;}
                    frame.Interval=!quiet129&&watch.ElapsedMilliseconds-changed<330?16:35;
                    try{
                        Keys key=gesture.Step(PadInput60(true,app),watch.ElapsedMilliseconds);
                        if(key!=Keys.None)Input(key);
                    }catch{gesture.Reset();}
                    if(IsDisposed)return;
                    if(alert!=""&&watch.ElapsedMilliseconds> alertUntil){alert="";Invalidate();}
                    bool pageMotion=TickPage160();
                    if(frame.Interval==16||motion||pageMotion||DateTime.Now.Minute!=timeMinute)Invalidate();
                };
            }
        }
        protected override void Dispose(bool disposing){
            if(disposing){Time160(true);frame.Stop();frame.Dispose();FreeMedia160();ReleasePage160();FreeArt159();}
            base.Dispose(disposing);
        }
        void Say(string text){alert=text??"";alertUntil=watch.ElapsedMilliseconds+3900;Invalidate();}
        void Store(){
            if(preview)return;
            if(invalidPrefs){Say("Lista en modo de lectura.");return;}
            try{Smart115.Atomic(PlayerFile160(member160),new JavaScriptSerializer().Serialize(order));AnnounceShelf160();}catch{Say("No se pudo guardar tu lista.");}
        }
        void SetItems(Title159[] source){
            var old=groups[group];all=source;
            var stores=new[]{"Steam","Epic","GOG","Xbox","Local"};
            var sources=all.Select(x=>x.source).Distinct().ToArray();
            groups=new[]{"Instalados","Recientes","Favoritos"}.Concat(stores.Where(sources.Contains)).Concat(sources.Except(stores).OrderBy(x=>x)).ToArray();
            if(pending160.Count>0)groups=groups.Concat(new[]{"Todos","Por instalar"}).ToArray();
            group=Math.Max(0,Array.IndexOf(groups,old));Filter();
        }
        async void Scan(){
            if(busy||preview)return;
            busy=true;Invalidate();
            try{
                var items=await Task.Run(()=>NativeLibrary159.Read());
                if(IsDisposed)return;
                app.nativeList159=items;
                Combine160(items,all.Where(Remote160).ToArray());
                AnnounceShelf160();
                ReadStores160(items);
                offerImport159=member160==0&&!invalidPrefs&&(!order.migrated||!order.catalog160)&&File.Exists(ConsoleLibrary80.FileName);
            }catch{if(!IsDisposed)Say("No se pudo actualizar la biblioteca.");}
            finally{if(!IsDisposed){busy=false;AfterScan160();Invalidate();}}
        }
        void Filter(){
            var key=groups[group];
            var subset=key=="Instalados"?all.Where(x=>!Remote160(x)):key=="Por instalar"?all.Where(Remote160):all;
            visible=order.Filter(subset,key,term);
            at=0;hoverTop=-1;detail=false;Change();
        }
        void Change(){
            changed=watch.ElapsedMilliseconds;
            if(!preview)WarmArt159();
            Invalidate();
        }
        void PointAt(int index){
            hoverTop=-1;
            index=Math.Max(0,Math.Min(Slots-1,index));
            if(index==at)return;
            at=index;if(More)detail=false;Change();
        }
        void Tab(int index){
            group=(index+groups.Length)%groups.Length;
            Filter();
        }
        void Star(){
            if(Selected==null||More)return;
            var id=Selected.id;order.Star(id);Store();
            if(groups[group]=="Favoritos"){
                int old=at;Filter();PointAt(old);
            }
            if(!invalidPrefs)Say(order.favorites.Contains(id)?"Añadido a Favoritos":"Eliminado de Favoritos");
        }
        void FullGrid(){
            if(More)at=0;
            grid=!grid;detail=false;
            if(!grid&&at>=10)at=10;
            Change();
        }
        internal void Find(){
            keyboard=true;detail=false;typed=term;keyboardAt=0;hoverTop=-1;Change();
        }
        void NewSearch(){
            term=typed.Trim();keyboard=false;grid=term!="";group=term==""?0:Math.Max(0,Array.IndexOf(groups,"Todos"));Filter();
        }
        void Character(int index){
            if(index<0||index>=letters.Length)return;
            char ch=letters[index];
            if(ch=='<'){if(typed.Length>0)typed=typed.Substring(0,typed.Length-1);}
            else if(typed.Length<32)typed+=ch;
            Invalidate();
        }
        async void AddLocal(){
            if(preview||busy)return;
            using(var dialog=new OpenFileDialog{Filter="Juego de PC (*.exe)|*.exe",Title="Añadir juego instalado",RestoreDirectory=true,CheckFileExists=true}){
                if(dialog.ShowDialog(this)!=DialogResult.OK)return;
                string file=dialog.FileName;
                busy=true;
                string result;
                try{result=await Task.Run(()=>NativeLibrary159.AddLocal(file));}catch{result="No se pudo añadir el juego.";}
                if(IsDisposed)return;
                busy=false;
                if(result==""){term="";group=0;Scan();}else Say(result);
            }
        }
        internal void Played159(string id){
            Time160(true);timedGame160=id;tick160=watch.ElapsedMilliseconds;order.Push(id);Store();
            if(groups[group]=="Recientes")Filter();else Invalidate();
        }
        async void Launch(){
            var item=Selected;
            if(item==null||More||busy)return;
            if(Remote160(item)){OpenPage160("install");return;}
            if(preview)return;
            if(app.nativePid159>0||app.nativeRequest159!=""&&DateTime.UtcNow<app.nativeDeadline159){Say("Hay una partida en curso o en preparación.");return;}
            dispatch160=busy=true;Say("Abriendo "+item.name);
            string msg;
            try{msg=await Task.Run(()=>NativeLibrary159.Launch(item));}catch{msg="No se pudo iniciar el juego.";}
            if(msg==""){
                app.nativeDeadline159=DateTime.UtcNow.AddMinutes(3);app.nativeRequest159=item.id;app.scan115=app.next115=0;
            }
            if(IsDisposed)return;
            dispatch160=busy=false;gesture.Reset();
            if(msg=="")detail=false;else Say(msg);
            Invalidate();
        }
        void TopAction159(int index){
            if(index==6){ReadImport159();return;}
            if(index==0)Find();else if(index==1)FullGrid();
            else if(index==2)Scan();else if(index==3)AddLocal();
            else if(index==4)OpenPage160("friends");
            else if(index==5)OpenPage160("options");
        }
        internal void Input(Keys k){
            if(ending159||IsDisposed||dispatch160)return;
            bool ok=k==Keys.Enter||k==Keys.Space;
            if(page160!=""){PageInput160(k);return;}
            if(migration159!=null){
                if(ok||k==Keys.Escape||k==Keys.Back)EndImport159(ok);
                return;
            }
            if(keyboard){
                if(k==Keys.Escape){keyboard=false;Invalidate();return;}
                if(k==Keys.Y){NewSearch();return;}
                if(k==Keys.X||k==Keys.Back)Character(letters.Length-1);
                else if(k==Keys.Left||k==Keys.Right)keyboardAt=(keyboardAt+letters.Length+(k==Keys.Left?-1:1))%letters.Length;
                else if(k==Keys.Up||k==Keys.Down)keyboardAt=(keyboardAt+letters.Length+(k==Keys.Up?-10:10))%letters.Length;
                else if(ok)Character(keyboardAt);
                Invalidate();return;
            }
            if(k==Keys.Escape||k==Keys.Back){
                if(hoverTop>=0){hoverTop=-1;Invalidate();}
                else if(detail){detail=false;Change();}
                else if(term!=""){term="";grid=false;Filter();}
                else if(grid)FullGrid();
                else if(!preview){ending159=true;Close();}
                return;
            }
            if(busy)return;
            if(k==Keys.Home){if(Selected!=null&&!More)OpenPage160("game");else OpenPage160("options");return;}
            if(k==Keys.X){Star();return;}
            if(k==Keys.Y){Find();return;}
            if(k==Keys.PageUp||k==Keys.PageDown){Tab(group+(k==Keys.PageUp?-1:1));return;}
            if(k==Keys.BrowserForward||k==Keys.BrowserBack){FullGrid();return;}
            if(hoverTop>=0){
                if(ok)TopAction159(hoverTop);
                else if(k==Keys.Down)hoverTop=-1;
                else if(k==Keys.Left||k==Keys.Right){
                    int count=offerImport159?7:6;
                    hoverTop=(hoverTop+count+(k==Keys.Left?-1:1))%count;
                }
                Invalidate();return;
            }
            if(detail){
                if(k==Keys.Up||k==Keys.Down)detail=false;
                else if(k==Keys.Left||k==Keys.Right)action159=(action159+ActionCount160+(k==Keys.Right?1:-1))%ActionCount160;
                else if(ok){if(action159==0)Launch();else if(action159==1)Star();else if(action159==2)OpenPage160("game");else OpenEnergyForSelected159();}
                Invalidate();return;
            }
            if(k==Keys.Left||k==Keys.Right){PointAt(at+(k==Keys.Right?1:-1));return;}
            if(k==Keys.Up){
                if(grid&&at>=cols&&!detail)PointAt(at-cols);
                else{hoverTop=0;Invalidate();}
            }else if(k==Keys.Down&&grid&&!detail)PointAt(at+cols);
            else if(k==Keys.Down&&Selected!=null&&!More){detail=true;action159=0;Change();}
            else if(ok){
                if(More)FullGrid();
                else if(Selected!=null)Launch();
                else if(group!=0||term!=""){term="";Tab(0);}
                else AddLocal();
            }
        }
        bool ending159;
        protected override bool ProcessCmdKey(ref Message msg,Keys key){
            if(key==Keys.Home||page160!=""||migration159!=null){Input(key);return true;}
            if(keyboard&&(key>=Keys.A&&key<=Keys.Z||key>=Keys.D0&&key<=Keys.D9||key==Keys.Space)){
                if(typed.Length<32)typed+=(char)(int)key;
                Invalidate();return true;
            }
            if(keyboard&&key==Keys.Enter){NewSearch();return true;}
            if(busy&&key!=Keys.Escape)return true;
            if(key==Keys.F5){Scan();return true;}
            if(key==Keys.Tab){FullGrid();return true;}
            if(key==Keys.Escape||key==Keys.Back||key==Keys.Enter||key==Keys.Space||
                key==Keys.Y||key==Keys.X||key==Keys.PageUp||key==Keys.PageDown||key>=Keys.Left&&key<=Keys.Down){
                Input(key);return true;
            }
            return base.ProcessCmdKey(ref msg,key);
        }
    }
}
