using System;
using System.Linq;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Diagnostics;

partial class Luz {
    async void OpenCentro145(bool shots){
        int slot=shots?146:145;
        if(!Start57(slot))return;
        using(var page=new Centro145(shots)){
            if(standalone57)page.ShowDialog(this);else await Page57(page,slot);
            if(page.storage&&!IsDisposed&&!Disposing)OpenStorage125();
        }
    }

    sealed class Centro145:Form {
        internal bool storage;
        readonly Timer pad=new Timer{Interval=85},refresh=new Timer{Interval=8000};
        readonly ToolTip tips=new ToolTip{InitialDelay=350,AutoPopDelay=12000};
        readonly Color violet=Studio117.Violet,sea=Studio117.Sea,tile=Studio117.Tile,edge=Studio117.Border,
            paper=Studio117.Paper,muted=Studio117.Dim,amber=C(0xffbe85);
        readonly Dictionary<string,Bitmap> art=new Dictionary<string,Bitmap>();
        readonly Func<Actividad145> readTransfers;
        readonly Func<Momentos145> readShots;
        Actividad145 transfers;
        Momentos145 gallery;
        Momentos145.Shot detail;
        int page,mode,previous=-1,epoch,groupPage;
        bool shots,busy;
        string game="",error="";
        internal Centro145(bool media,Func<Actividad145> activity=null,Func<Momentos145> photos=null){
            shots=media;
            readTransfers=activity??Actividad145.Scan;
            readShots=photos??Momentos145.Scan;
            Text="Centro de juegos";ClientSize=new Size(884,540);ShowInTaskbar=false;
            AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;BackColor=Studio117.Base;ForeColor=paper;
            Shown+=delegate{LoadBoard();pad.Start();refresh.Start();};
            refresh.Tick+=delegate{
                if(!shots&&mode==0&&!busy&&Visible&&Form.ActiveForm==TopLevelControl&&Control.MouseButtons==MouseButtons.None)LoadBoard(true);
            };
            pad.Tick+=delegate{
                if(!PagePad156(this)||(!ContainsFocus&&!LogicalPad156(this))){previous=-1;return;}
                int state;
                try{state=PadInput60(false,TopLevelControl as Luz);}catch{pad.Stop();return;}
                int tap=state&~previous;previous=state;
                if((tap&8192)!=0){Back();return;}
                if((tap&4096)!=0&&ActiveControl is Button){((Button)ActiveControl).PerformClick();return;}
                if((tap&768)!=0&&detail==null){Flip((tap&256)!=0?-1:1);return;}
                if((tap&15)!=0)MoveTo((tap&1)!=0?Keys.Up:(tap&2)!=0?Keys.Down:(tap&4)!=0?Keys.Left:Keys.Right);
            };
        }
        protected override void Dispose(bool closing){
            if(closing){epoch++;pad.Dispose();refresh.Dispose();tips.Dispose();DropImages();}
            base.Dispose(closing);
        }
        void DropImages(){foreach(var item in art.Values)item.Dispose();art.Clear();}
        void MoveTo(Keys key){
            var active=ActiveControl;
            var keys=Controls.OfType<Button>().Where(c=>c.CanFocus&&c.Enabled);
            if(active==null){var first=keys.FirstOrDefault();if(first!=null)first.Focus();return;}
            bool x=key==Keys.Left||key==Keys.Right,forward=key==Keys.Down||key==Keys.Right;
            Func<Control,int> along=b=>x?b.Left+b.Width/2:b.Top+b.Height/2;
            Func<Control,int> cross=b=>x?b.Top+b.Height/2:b.Left+b.Width/2;
            var next=keys.Where(c=>(along(c)-along(active))*(forward?1:-1)>0)
                .OrderBy(c=>Math.Abs(along(c)-along(active))+4*Math.Abs(cross(c)-cross(active))).FirstOrDefault();
            if(next!=null)next.Focus();
        }
        protected override bool ProcessCmdKey(ref Message msg,Keys key){
            if(key==Keys.Escape){Back();return true;}
            if(key==Keys.Enter&&ActiveControl is Button){((Button)ActiveControl).PerformClick();return true;}
            if(key==Keys.Up||key==Keys.Down||key==Keys.Left||key==Keys.Right){MoveTo(key);return true;}
            if(key==Keys.PageDown||key==Keys.PageUp){Flip(key==Keys.PageUp?-1:1);return true;}
            return base.ProcessCmdKey(ref msg,key);
        }
        void Back(){
            if(detail!=null){
                int i=VisibleShots().IndexOf(detail);
                detail=null;error="";Rebuild("shot"+i);
            }else if(game!=""){
                game="";page=groupPage;Rebuild("shot"+page*4);
            }else Close();
        }
        void Choose(bool media){
            if(media==shots||busy)return;
            shots=media;page=mode=groupPage=0;detail=null;game="";
            LoadBoard();
        }
        void ChangeMode(int selected){
            mode=selected;page=0;game="";detail=null;error="";
            Rebuild("mode"+selected);
        }
        void Flip(int delta){
            int n=Math.Max(0,Math.Min((Count()-1)/4,page+delta));
            if(n==page||detail!=null)return;
            page=n;Rebuild(shots?"shot"+page*4:delta<0?"prev":"next");
        }
        void OnPage(Action paint){
            if(IsDisposed||Disposing||!IsHandleCreated)return;
            if(!InvokeRequired){paint();return;}
            try{BeginInvoke(new Action(()=>{if(!IsDisposed&&!Disposing)paint();}));}
            catch(InvalidOperationException){} // Page closed while loading.
        }
        async void LoadBoard(bool quiet=false){
            if(busy||IsDisposed||Disposing)return;
            var focus=quiet&&ActiveControl!=null?ActiveControl.Name:shots?"media":"files";
            busy=true;error="";
            if(!quiet){detail=null;page=0;game="";groupPage=0;Rebuild(focus);}
            Momentos145 photos=null;
            Actividad145 files=null;
            try{
                if(shots)photos=await Task.Run(readShots).ConfigureAwait(false);
                else files=await Task.Run(readTransfers).ConfigureAwait(false);
            }catch(Exception){}
            OnPage(()=>{
                if(photos!=null)gallery=photos;
                else if(files!=null)transfers=files;
                else error="Lectura incompleta. Intenta actualizar.";
                busy=false;Rebuild(focus);
            });
        }
        List<Actividad145.Item> Transfers(){
            return transfers==null?new List<Actividad145.Item>():mode==0?transfers.queue:transfers.log;
        }
        List<Momentos145.Shot> VisibleShots(){
            if(gallery==null)return new List<Momentos145.Shot>();
            if(game!="")return gallery.shots.Where(s=>s.game==game).ToList();
            if(mode==1)return gallery.shots.GroupBy(s=>s.game).OrderBy(g=>g.Key).Select(g=>g.First()).ToList();
            if(mode==2)return gallery.shots.Where(s=>s.video).ToList();
            return gallery.shots;
        }
        int Count(){return shots?VisibleShots().Count:Transfers().Count;}
        bool Albums {get{return shots&&game==""&&mode==1;}}
        bool Ready {get{return !busy&&(shots?gallery!=null:transfers!=null);}}
        StudioButton117 Key(string id,string label,int x,int y,int w,int h,Action click,bool selected=false){
            var b=new StudioButton117(this,label,x,y,w,h,click){Name=id,TabIndex=Controls.Count};
            if(selected){b.BackColor=Studio117.Tint(tile,violet,32);b.ForeColor=paper;}
            return b;
        }
        void Rebuild(string focus){
            if(IsDisposed||Disposing)return;
            epoch++;DropImages();tips.RemoveAll();
            SuspendLayout();
            while(Controls.Count>0)Controls[0].Dispose();
            Key("files","Descargas",320,9,137,43,()=>Choose(false),!shots).Enabled=!busy;
            Key("media","Momentos",465,9,137,43,()=>Choose(true),shots).Enabled=!busy;
            Key("disks","Discos",610,9,115,43,()=>{storage=true;Close();});
            Key("reload",busy?"Leyendo…":"Actualizar",733,9,146,43,()=>LoadBoard()).Enabled=!busy;
            if(Ready){
                page=Math.Min(page,Math.Max(0,(Count()-1)/4));
                var labels=shots?new[]{"Recientes","Por juego","Vídeos"}:new[]{"En cola","Instalados"};
                for(int i=0;i<labels.Length;i++){
                    int choice=i;
                    var b=Key("mode"+i,labels[i],19,249+i*52,212,44,()=>ChangeMode(choice),mode==i);
                    b.RenderContent=(g,hot)=>{
                        var col=choice==mode?sea:violet;
                        Studio117.Plate(g,b.ClientRectangle,Studio117.Tint(tile,col,choice==mode?19:8),tile,hot?paper:choice==mode?sea:edge,11);
                        Studio117.Glyph(g,shots?new[]{0xe823,0xe8b7,0xe714}[choice]:choice==0?0xe896:0xe73e,new Rectangle(8,4,38,36),17,col);
                        Label(g,b.Text,52,3,144,38,16,choice==mode?paper:muted,true);
                    };
                }
                if(detail!=null){
                    Key("goBack","Volver",262,469,120,54,Back);
                    Key("folder","Ver en carpeta",392,469,193,54,()=>Open(true));
                    Key("view",detail.video?"Reproducir vídeo":"Abrir captura",595,469,283,54,()=>Open(false),true);
                    LoadThumbnails(new[]{detail},epoch);
                }else{
                    if(game!="")Key("albums","Álbumes",261,72,112,41,Back);
                    Key("prev","‹",766,72,52,41,()=>Flip(-1)).Enabled=page>0;
                    Key("next","›",826,72,52,41,()=>Flip(1)).Enabled=(page+1)*4<Count();
                    if(shots)ShotButtons();
                }
            }
            ResumeLayout();
            Control next=Controls[focus];
            if(next==null||!next.CanFocus)next=Controls.OfType<Button>().FirstOrDefault(k=>k.CanFocus);
            if(next!=null)next.Focus();
            Invalidate();
        }
        void Open(bool folder){
            error=detail.Open(folder)?"":"El archivo cambió o no se puede abrir. Actualiza la galería.";
            Invalidate();
        }
        void ShotButtons(){
            var list=VisibleShots().Skip(page*4).Take(4).ToArray();
            for(int i=0;i<list.Length;i++){
                var s=list[i];
                var b=Key("shot"+(page*4+i),s.game,261+i%2*315,128+i/2*204,303,194,()=>{
                    if(Albums){game=s.game;groupPage=page;page=0;Rebuild("shot0");}
                    else{detail=s;Rebuild("view");}
                });
                int count=Albums?gallery.shots.Count(q=>q.game==s.game):0;
                b.AccessibleDescription=Albums?count+" archivos":s.Caption+" · "+s.origin;
                tips.SetToolTip(b,s.game+" · "+b.AccessibleDescription);
                b.RenderContent=(g,hot)=>{
                    Studio117.Plate(g,b.ClientRectangle,Studio117.Tint(tile,sea,hot?20:4),tile,hot?sea:edge,15);
                    Preview(g,new Rectangle(6,6,291,121),s);
                    Label(g,s.game,14,130,275,31,17,paper,true);
                    Label(g,Albums?count+(count==1?" archivo":" archivos"):s.Caption,14,160,208,25,13,muted);
                    Label(g,Albums?"Álbum":s.origin,220,160,72,25,13,sea,true,true);
                };
            }
            LoadThumbnails(list,epoch);
        }
        async void LoadThumbnails(IEnumerable<Momentos145.Shot> photos,int stamp){
            foreach(var s in photos){
                Bitmap bitmap;
                try{bitmap=await Task.Run(()=>s.Thumbnail()).ConfigureAwait(false);}catch(Exception){continue;}
                if(IsDisposed||Disposing||stamp!=epoch){if(bitmap!=null)bitmap.Dispose();return;}
                if(bitmap==null)continue;
                try{
                    Invoke(new Action(()=>{
                        if(stamp==epoch&&!IsDisposed&&!Disposing){
                            art.Add(s.file,bitmap);bitmap=null;Invalidate(true);
                        }
                    }));
                }catch(InvalidOperationException){}
                finally{if(bitmap!=null)bitmap.Dispose();}
            }
        }
        static void Label(Graphics g,string value,int x,int y,int w,int h,int size,Color ink,bool strong=false,bool center=false,bool wrap=false){
            StoragePage125.TextAt(g,value,x,y,w,h,size,ink,strong,center,wrap);
        }
        void Preview(Graphics g,Rectangle box,Momentos145.Shot s){
            var save=g.Save();
            using(var path=Round(box.X,box.Y,box.Width,box.Height,12)){
                g.SetClip(path,CombineMode.Intersect);
                Bitmap pic;
                if(art.TryGetValue(s.file,out pic)){
                    float scale=Math.Max((float)box.Width/pic.Width,(float)box.Height/pic.Height);
                    g.DrawImage(pic,box.X+(box.Width-pic.Width*scale)/2,box.Y+(box.Height-pic.Height*scale)/2,pic.Width*scale,pic.Height*scale);
                }else{
                    using(var gradient=new LinearGradientBrush(box,Studio117.Tint(tile,violet,30),Studio117.Tint(tile,sea,18),35f))
                        g.FillRectangle(gradient,box);
                    Ribbon56(g,box.X,box.Y+box.Height/2,box.Width,Math.Min(box.Height/2,70),violet,sea,0.44);
                    Studio117.Badge(g,s.video?0xe768:0xeb9f,box.X+box.Width/2-24,box.Y+box.Height/2-24,48,paper);
                }
                if(s.video){
                    Studio117.Plate(g,new Rectangle(box.X+9,box.Y+9,73,27),tile,tile,edge,9);
                    Label(g,"VÍDEO",box.X+10,box.Y+9,72,27,12,sea,true,true);
                }
            }
            g.Restore(save);
        }
        void Summary(Graphics g){
            Studio117.Plate(g,new Rectangle(4,67,242,460),Studio117.Tint(tile,violet,18),tile,edge,18);
            int n=shots?gallery.shots.Count:transfers.queue.Count;
            string sub=shots?n==1?"archivo":"archivos":"en cola";
            Label(g,shots?"MI GALERÍA":"ACTIVIDAD",19,76,212,30,13,violet,true,true);
            var state=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
            int metric=shots?gallery.shots.Count(s=>s.video):transfers.queue.Count(i=>i.percent>=0);
            using(var track=new Pen(Studio117.Tint(tile,violet,29),7))
            using(var fill=new Pen(sea,7){StartCap=LineCap.Round,EndCap=LineCap.Round}){
                var arc=new Rectangle(67,113,116,116);g.DrawArc(track,arc,145,250);
                if(n>0&&metric>0)g.DrawArc(fill,arc,145,250f*metric/n);
            }
            g.Restore(state);
            Label(g,n.ToString(),79,124,92,48,32,paper,true,true);
            Label(g,sub,78,166,94,22,14,muted,false,true);
            string hint=shots?metric+(metric==1?" vídeo":" vídeos"):n==0?"Sin tareas":metric==0?"Sin porcentaje":metric+" con progreso";
            Label(g,hint,13,205,224,32,14,sea,true,true);
            if(!shots)Label(g,"Steam, Epic y Playnite",15,358,220,32,14,violet,true,true);
            string info=shots?gallery.partial?"Galería parcial. Revisa las carpetas de captura.":"Capturas de Game Bar y de la cuenta activa de Steam en esta PC.":
                "Xbox y GOG usan Playnite. La cola puede incluir tareas pausadas. El progreso depende de cada tienda.";
            Label(g,info,18,shots?412:391,214,shots?96:115,14,muted,false,true,true);
        }
        void TransferCards(Graphics g){
            int index=0;
            foreach(var row in Transfers().Skip(page*4).Take(4)){
                int y=128+index++*100;
                Color tone=mode==1?sea:row.percent<0?amber:violet;
                Studio117.Plate(g,new Rectangle(261,y,618,91),Studio117.Tint(tile,tone,10),tile,edge,15);
                Studio117.Badge(g,mode==1?0xe73e:row.percent<0?0xe823:0xe896,275,y+19,47,tone);
                Label(g,row.title,337,y+5,431,34,17,paper,true);
                Label(g,row.store+"    ·    "+row.stage+"    ·    "+row.detail,337,y+39,494,26,14,muted);
                if(row.percent>=0){
                    Label(g,row.percent+" %",775,y+5,87,34,19,sea,true,true);
                    using(var track=new SolidBrush(Studio117.Tint(tile,violet,23)))
                    using(var fill=new LinearGradientBrush(new Point(338,y),new Point(852,y),violet,sea)){
                        g.FillRectangle(track,338,y+70,515,5);
                        if(row.percent>0)g.FillRectangle(fill,338,y+70,515*row.percent/100,5);
                    }
                }
            }
        }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);
            Graphics g=e.Graphics;
            Studio117.Heading(g,0xe7fc,"Centro de juegos",254,309);
            if(!Ready){
                Ribbon56(g,270,230,340,39,violet,sea,.38);
                Label(g,busy?shots?"Buscando momentos…":"Consultando instalaciones…":error,48,280,788,62,20,paper,true,true,true);
                return;
            }
            Summary(g);
            if(detail!=null){
                Label(g,detail.game,263,65,612,58,23,paper,true,false,true);
                Preview(g,new Rectangle(262,127,616,260),detail);
                Label(g,detail.origin+"   ·   "+detail.Caption+"   ·   "+Storage125.Bytes(detail.bytes),263,393,608,32,16,sea,true);
                Label(g,error!=""?error:Path.GetFileName(detail.file),263,426,610,32,14,error==""?muted:amber);
                return;
            }
            int x=game==""?263:386,count=Count();
            string title=shots?game!=""?game:mode==1?"Mis álbumes":mode==2?"Vídeos":"Últimos momentos":
                mode==1?"Instalaciones recientes":transfers.incomplete?"Lectura parcial":"Cola   ·   "+transfers.read.ToString("HH:mm:ss");
            Label(g,error==""?title:error,x,67,654-x,53,19,error==""?paper:amber,true,false,true);
            if(count>0){
                Label(g,(page+1)+" / "+((count+3)/4),665,72,91,42,15,sea,true,true);
                if(!shots)TransferCards(g);
                return;
            }
            Studio117.Plate(g,new Rectangle(261,128,618,396),Studio117.Tint(tile,violet,7),tile,edge,21);
            Ribbon56(g,304,238,532,43,violet,sea,.6);
            Studio117.Badge(g,shots?0xeb9f:0xe896,532,197,76,paper,28);
            Label(g,shots?mode==2?"Aún no hay vídeos":"Tu galería está vacía":mode==0?"No hay tareas registradas":"Sin instalaciones recientes",287,287,565,50,23,paper,true,true);
            Label(g,shots?"Usa Game Bar para grabar o capturar un juego. Después vuelve aquí y pulsa Actualizar.":
                mode==1?"Las instalaciones detectadas por Playnite aparecerán en este historial.":"Este panel consulta la cola cada ocho segundos mientras está visible. Abre Playnite para renovar los datos de la consola.",
                313,340,515,102,16,muted,false,true,true);
        }
    }
}
