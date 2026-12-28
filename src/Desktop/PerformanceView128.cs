using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Linq;
using System.Collections.Generic;
using Sample128=Performance128.Point;
using Run128=Performance128.Run;

partial class Luz {
    async void OpenPerformance128(){
        Reveal();
        if(Current57==128)return;
        BeginRules115();
        try{
            using(var page=new PerformanceView128(this)){
                page.Icon=Icon;
                if(standalone57)page.ShowDialog(this);else await Page57(page,128);
            }
        }catch{MessageBox.Show(this,"No se pudo mostrar el análisis. Puedes abrir Monitor para consultar los sensores.","Luma");}
    }
    sealed class PerformanceView128:Form {
        static Color Ink {get{return Studio117.Paper;}}
        static Color Dim {get{return Studio117.Dim;}}
        static Color Mint {get{return Studio117.Sea;}}
        static Color Lilac {get{return Studio117.Violet;}}
        static Color Mango {get{return C(0xffbf8f);}}
        readonly Luz app;
        readonly Timer clock=new Timer{Interval=1100};
        readonly StudioButton117[] tabs=new StudioButton117[3],charts=new StudioButton117[3],rows=new StudioButton117[4],modes=new StudioButton117[8];
        readonly StudioButton117 earlier,later,edit,filter,erase;
        readonly ToolTip tip=new ToolTip{InitialDelay=350,AutoPopDelay=10000};
        Performance128.View data;
        Sample128 now;
        int tab,graph,selected,offset;
        string scope="",message="",game="";
        string only="";
        long confirmUntil;
        bool fresh;
        static void Txt(Graphics g,string text,int x,int y,int w,int h,int size,Color c,bool bold=false,bool center=false,bool wrap=false){
            Studio117.Text(g,text,new Rectangle(x,y,w,h),size,c,bold,center,wrap);
        }
        static void Box(Graphics g,int x,int y,int w,int h,Color tint){
            Studio117.Plate(g,new Rectangle(x,y,w,h),Studio117.Tint(Studio117.Tile,tint,10),Studio117.Tile,A(89,tint),18);
        }
        static string Num(double value,string unit="",int digits=0){
            return value<0?"—":Math.Round(value,digits).ToString(digits==0?"0":digits==1?"0.#":"0.##")+unit;
        }
        static string Duration(long seconds){
            if(seconds<60)return seconds+" s";
            if(seconds<3600)return seconds/60+" min "+seconds%60+" s";
            return seconds/3600+" h "+(seconds/60)%60+" min";
        }
        static string Time(long stamp){return DateTimeOffset.FromUnixTimeMilliseconds(stamp).LocalDateTime.ToString("dd MMM · HH:mm");}
        static string Limit(Graphics g,string title,int width){
            using(var f=new Font("Segoe UI Semibold",12,GraphicsUnit.Pixel)){
                var bounds=new Size(32767,32767);
                var flags=TextFormatFlags.SingleLine|TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix;
                if(TextRenderer.MeasureText(g,title,f,bounds,flags).Width<=width)return title;
                var indexes=System.Globalization.StringInfo.ParseCombiningCharacters(title);
                for(int i=indexes.Length-1;i>0;i--){
                    string shortened=title.Substring(0,indexes[i])+"…";
                    if(TextRenderer.MeasureText(g,shortened,f,bounds,flags).Width<=width)return shortened;
                }
                return "…";
            }
        }
        internal PerformanceView128(Luz owner){
            app=owner;Text="Luma · Rendimiento";AutoScaleMode=AutoScaleMode.None;
            ClientSize=new Size(884,540);BackColor=Studio117.Base;ForeColor=Ink;
            Font=new Font("Segoe UI",14,GraphicsUnit.Pixel);DoubleBuffered=true;ShowInTaskbar=false;
            string[] labels={"En vivo","Historial","Esta partida"},stats={"Carga","Memoria","Fotogramas"};
            for(int i=0;i<3;i++){
                int n=i;
                tabs[i]=new StudioButton117(this,labels[i],432+152*i,8,146,43,()=>{tab=n;Refresh128();}){TabIndex=i};
                charts[i]=new StudioButton117(this,stats[i],19+130*i,86,122,33,()=>{graph=n;Refresh128();}){TabIndex=i+3};
            }
            filter=new StudioButton117(this,"Solo este juego",0,74,153,37,()=>{
                only=only==""&&selected<data.history.Length?data.history[selected].id:"";
                offset=selected=0;confirmUntil=0;Refresh128();
            });
            erase=new StudioButton117(this,"Borrar análisis",160,74,150,37,()=>{
                if(confirmUntil>Utc60()){
                    if(app.performance128.Erase()){only="";selected=offset=0;}
                    confirmUntil=0;
                }else confirmUntil=Utc60()+8000;
                Refresh128();
            });
            tip.SetToolTip(erase,"Borra el análisis de todos los juegos, incluso los que están fuera del filtro.");
            for(int i=0;i<4;i++){
                int n=i;
                rows[i]=new StudioButton117(this,"",0,121+87*i,310,79,()=>{selected=offset+n;confirmUntil=0;Refresh128();});
                rows[i].RenderContent=(g,hot)=>Row(g,n,hot);
            }
            earlier=new StudioButton117(this,"Anteriores",0,471,151,40,()=>{offset+=4;selected=offset;Refresh128();});
            later=new StudioButton117(this,"Recientes",159,471,151,40,()=>{offset-=4;selected=offset;Refresh128();});
            for(int i=0;i<modes.Length;i++){
                int n=i;
                string caption=i==7?"Restaurar":modes128[i].name;
                modes[i]=new StudioButton117(this,caption,223*(i%4),196+115*(i/4),214,105,()=>{
                    if(n==7){app.Undo128();message="Se retomaron los perfiles guardados.";}
                    else message=app.Preview128(n,scope);
                    Refresh128();
                });
                modes[i].RenderContent=(g,hot)=>Mode(g,n,hot);
                modes[i].AccessibleDescription=i==7?"Quitar el ajuste temporal":modes128[i].detail;
            }
            edit=new StudioButton117(this,"Editar perfiles",678,454,204,43,app.OpenSmart115);
            clock.Tick+=delegate{if(Visible&&Enabled)Refresh128();};
            Shown+=delegate{clock.Start();};
            Disposed+=delegate{clock.Dispose();tip.Dispose();};
            Refresh128();
        }
        protected override bool ProcessCmdKey(ref Message msg,Keys key){
            if(key==Keys.Escape){Close();return true;}
            if(key==Keys.PageDown||key==Keys.PageUp){
                tab=(tab+(key==Keys.PageDown?1:2))%3;Refresh128();tabs[tab].Focus();return true;
            }
            return base.ProcessCmdKey(ref msg,key);
        }
        void Refresh128(){
            data=app.performance128.Snapshot();
            if(scope!=app.scope128){message="";scope=app.scope128;}
            game=scope==""?"Sin juego activo":data.live!=null&&scope==data.live.id?data.live.title:PadName61(app.sessionPath128);
            if(game=="")game="Juego de la biblioteca";
            var p=data.trace.LastOrDefault();
            fresh=p!=null&&p.at<=Utc60()&&Utc60()-p.at<8000;
            now=fresh?p:new Sample128();
            if(tab!=1||confirmUntil<=Utc60())confirmUntil=0;
            if(only!=""&&data.history.Any(r=>r.id==only))data.history=data.history.Where(r=>r.id==only).ToArray();
            else only="";
            int count=data.history.Length;
            filter.Visible=erase.Visible=tab==1&&count>0;
            filter.Text=only==""?"Solo este juego":"Ver todos";
            filter.BackColor=only==""?Studio117.Tile:MixView117.Selected;
            erase.Text=confirmUntil>0?"Confirmar todo":"Borrar análisis";
            erase.ForeColor=confirmUntil>0?Mango:Ink;
            offset=Math.Max(0,Math.Min(offset,Math.Max(0,(count-1)/4*4)));
            selected=Math.Max(0,Math.Min(selected,count-1));
            for(int i=0;i<3;i++){
                tabs[i].BackColor=i==tab?MixView117.Main:Studio117.Tile;
                charts[i].Visible=tab==0;
                charts[i].BackColor=i==graph?MixView117.Selected:Studio117.Base;
            }
            for(int i=0;i<4;i++){
                bool visible=tab==1&&offset+i<count;
                if(visible){
                    var run=data.history[offset+i];string full=run.title+"   ·   "+Time(run.start);
                    if(rows[i].AccessibleName!=full){rows[i].AccessibleName=full;tip.SetToolTip(rows[i],full);}
                }
                rows[i].Visible=visible;
            }
            earlier.Visible=later.Visible=tab==1&&count>4;
            earlier.Enabled=offset+4<count;later.Enabled=offset>0;
            foreach(var mode in modes){mode.Visible=tab==2;mode.Enabled=scope!=""&&app.book115!=null&&app.book115.enabled;}
            modes[7].Enabled=app.temporary128.rule!=null;
            edit.Visible=tab==2;
            Invalidate(true);
        }
        static void Line128(Graphics g,Sample128[] trace,Func<Sample128,double> selector,double max,Color color,Rectangle chart){
            if(trace.Length==0)return;
            double span=Math.Max(20000,trace.Last().at-trace[0].at);
            var points=new List<PointF>();
            Action stroke=()=>{
                if(points.Count>1){
                    var area=points.Concat(new[]{new PointF(points.Last().X,chart.Bottom),new PointF(points[0].X,chart.Bottom)}).ToArray();
                    using(var fill=new LinearGradientBrush(chart,A(65,color),A(2,color),90f))g.FillPolygon(fill,area);
                    using(var path=new Pen(color,2.1f){LineJoin=LineJoin.Round})g.DrawLines(path,points.ToArray());
                }
                if(points.Count>0){
                    var pt=points.Last();
                    using(var dot=new SolidBrush(color))g.FillEllipse(dot,pt.X-3,pt.Y-3,6,6);
                }
                points.Clear();
            };
            foreach(var p in trace){
                var v=selector(p);
                if(v<0){stroke();continue;}
                points.Add(new PointF(chart.Right-(float)((trace.Last().at-p.at)*chart.Width/span),chart.Bottom-(float)(v*chart.Height/max)));
            }
            stroke();
        }
        void Chart(Graphics g){
            var cells=data.trace;
            Func<Sample128,double> first=p=>graph==0?p.cpu:graph==1?p.ram:p.fps;
            Func<Sample128,double> second=p=>graph==0?p.gpu:graph==1?p.vram:p.low;
            string unit=graph==2?" FPS":" %";
            string[] labels=graph==0?new[]{"CPU","GPU"}:graph==1?new[]{"RAM","VRAM"}:new[]{"FPS","1 % low"};
            for(int i=0;i<2;i++){
                int x=22+i*224;
                var value=i==0?first(now):second(now);
                Txt(g,labels[i],x,132,76,33,15,i==0?Lilac:Mint,true);
                Txt(g,Num(value,graph==2?"":unit,1),x+76,127,136,42,28,Ink,true);
            }
            var chart=new Rectangle(62,187,452,121);
            double maximum=graph!=2?100:Math.Max(60,Math.Ceiling(cells.Select(p=>Math.Max(first(p),second(p))).DefaultIfEmpty().Max()/30)*30);
            using(var pen=new Pen(A(43,Dim))){
                for(int n=0;n<5;n++){
                    int y=chart.Top+n*chart.Height/4;
                    g.DrawLine(pen,chart.Left,y,chart.Right,y);
                    if(n%2==0)Txt(g,Num(maximum*(4-n)/4),4,y-11,50,22,12,Dim,false,true);
                }
            }
            if(!cells.Any(p=>first(p)>=0||second(p)>=0)){
                Txt(g,graph==2?"Esperando FPS del juego activo":"Esperando lecturas del equipo",71,223,433,48,16,Ink,true,true);
            }else{
                Line128(g,cells,first,maximum,Lilac,chart);Line128(g,cells,second,maximum,Mint,chart);
            }
            long seconds=cells.Length<2?0:(cells.Last().at-cells.First().at)/1000;
            Txt(g,cells.Length==0?"Sin muestras":seconds<1?"Primera muestra":"Últimos "+seconds+" s",20,322,170,26,13,Dim);
            Txt(g,graph==2?"Cuadro medio  ·  "+Num(now.frame," ms",2):"Última muestra  ·  "+(fresh?DateTimeOffset.FromUnixTimeMilliseconds(now.at).LocalDateTime.ToString("HH:mm:ss"):"en pausa"),256,322,269,26,13,Dim);
        }
        void Live(Graphics g){
            Box(g,0,69,538,291,Lilac);Chart(g);
            Box(g,550,69,333,291,Mint);
            var bat=now.battery;
            string source=now.online==0?"En batería":now.online==1?"Enchufado":"Alimentación";
            string remaining=now.minutes<0?"Sin estimación":now.minutes<1?"Menos de 1 min":Duration((long)now.minutes*60)+" estimados";
            string sub=bat<0?"Energía y sensores":now.online==0?remaining:"Batería del equipo";
            Studio117.Badge(g,bat>=0?0xe945:0xe7f4,570,90,46,Mint);
            Txt(g,source+(bat>=0?"   ·   "+Num(bat," %"):""),628,85,232,33,20,Ink,true);
            Txt(g,sub,628,119,230,26,14,Mint);
            string[] labels={"Temperatura CPU","Temperatura GPU","Potencia GPU","Cuadro medio","1 % low"};
            string[] values={Num(now.cpuTemp," °C",1),Num(now.gpuTemp," °C",1),Num(now.watts," W",1),Num(now.frame," ms",2),Num(now.low," FPS",1)};
            for(int i=0;i<labels.Length;i++){
                int y=158+i*38;
                using(var pen=new Pen(A(42,Mint)))g.DrawLine(pen,569,y,860,y);
                Txt(g,labels[i],570,y+2,182,34,14,Dim);
                Txt(g,values[i],756,y+2,113,34,17,Ink,true);
            }
            var run=data.live;
            Box(g,0,373,883,122,run==null?Lilac:Mint);
            Studio117.Badge(g,0xe9d9,20,390,38,Lilac,18);
            Txt(g,Limit(g,scope==""?"Análisis de partida":game,540),72,384,545,46,21,Ink,true);
            string duration=run!=null&&run.id==scope?Duration(run.seconds)+"   ·   "+run.count+" muestras":"En espera";
            Txt(g,duration,618,386,247,42,14,Mint,true,true);
            string copy=run==null||run.id!=scope?"Abre un juego compatible para guardar sus métricas. El historial se queda en este equipo.":Performance128.Advice(run);
            Txt(g,copy,23,432,836,52,15,Dim,false,false,true);
        }
        void Row(Graphics g,int n,bool hot){
            int index=offset+n;
            if(data==null||index>=data.history.Length)return;
            var run=data.history[index];bool active=selected==index;
            Color color=active?Mint:Lilac;
            var panel=Studio117.Tint(Studio117.Tile,color,active?18:hot?12:4);
            Studio117.Plate(g,rows[n].ClientRectangle,panel,Studio117.Tile,hot?Ink:active?Mint:Studio117.Border,16);
            Studio117.Glyph(g,0xe7fc,new Rectangle(9,13,33,28),18,color);
            Txt(g,Limit(g,run.title,244),46,7,249,38,17,Ink,true);
            Txt(g,Time(run.start)+"    ·    "+Duration(run.seconds),18,46,276,29,14,active?Mint:Dim);
        }
        void History(Graphics g){
            if(data.history.Length==0){
                Box(g,0,72,883,432,Lilac);
                Studio117.Badge(g,0xe81c,407,154,68,Lilac,32);
                Txt(g,"Tu primera comparación",52,237,777,53,26,Ink,true,true);
                Txt(g,"Al cerrar un juego, Luma guarda aquí un resumen de la partida. Juega de nuevo para comparar el rendimiento.",151,295,581,83,16,Dim,false,true,true);
                return;
            }
            var item=data.history[selected];
            var previous=data.history.Skip(selected+1).FirstOrDefault(s=>s.id==item.id);
            Box(g,322,74,561,437,Lilac);
            Txt(g,"PARTIDA   /   "+(selected+1)+" DE "+data.history.Length+"     ·     "+item.count+(item.count==1?" MUESTRA":" MUESTRAS"),344,89,516,28,13,Lilac,true);
            Txt(g,Limit(g,item.title,512),344,115,516,40,22,Ink,true);
            string[] names={"FPS medios","1 % low medio","Carga CPU","Carga GPU","RAM · pico","VRAM · pico","Temp. CPU · pico","Temp. GPU · pico","Consumo GPU"};
            string[] values={Num(item.fps,"",1),Num(item.low," FPS",1),Num(item.cpu," %",1),Num(item.gpu," %",1),
                Num(item.ram," %"),Num(item.vram," %"),Num(item.cpuTemp," °C",1),Num(item.gpuTemp," °C",1),Num(item.watts," W",1)};
            for(int i=0;i<names.Length;i++){
                int x=345+i%3*176,y=163+i/3*68;
                Txt(g,names[i],x,y,157,23,13,Dim);
                Txt(g,values[i],x,y+22,157,33,21,Ink,true);
            }
            string diff="Vuelve a jugar para comparar otra sesión.";
            if(previous!=null){
                double change=Math.Round(item.fps-previous.fps,1);
                diff=(item.fps>0&&previous.fps>0?change.ToString("+0.#;-0.#;0")+" FPS":"Sin FPS comparables")+"   ·   Anterior, "+Time(previous.start);
            }
            Txt(g,diff,344,365,514,36,16,Mint,true);
            Txt(g,Performance128.Advice(item),344,402,512,93,15,Dim,false,false,true);
        }
        void Mode(Graphics g,int index,bool hot){
            bool undo=index==7;
            var m=undo?null:modes128[index];
            bool chosen=!undo&&app.temporary128.rule!=null&&app.temporary128.label==m.name;
            var color=undo?Mint:m.light<0?(index==0?Lilac:Mint):Color.FromArgb(255,Studio117.Tint(Ink,C(m.hue),64));
            var fill=Studio117.Tint(Studio117.Tile,color,chosen?28:hot?19:8);
            Studio117.Plate(g,modes[index].ClientRectangle,fill,Studio117.Tile,hot?Ink:chosen?color:A(100,color),15);
            Studio117.Badge(g,undo?0xe7a7:m.icon,13,11,31,color,16);
            if(chosen)Studio117.Glyph(g,0xe73e,new Rectangle(166,10,36,32),16,color);
            else if(!undo)Ribbon56(g,110,26,82,21,color,Lilac,index*.31);
            Txt(g,undo?"Restaurar":m.name,14,45,187,29,17,Ink,true);
            Txt(g,undo?"Volver al perfil guardado":m.detail,14,73,187,23,13,Dim);
        }
        void Session(Graphics g){
            Box(g,0,73,883,109,Mint);
            Txt(g,"SOLO ESTA PARTIDA",22,87,287,26,13,Mint,true);
            Txt(g,Limit(g,game,490),21,114,495,48,23,Ink,true);
            Txt(g,app.Source128(),526,91,340,34,16,Ink,true);
            string sound=app.deviceRule115!=""?"Audio por dispositivo":"Mantiene tu audio y mando";
            Txt(g,sound,526,124,340,32,14,Dim);
            string copy=message;
            if(copy==""){
                if(scope=="")copy="Abre un juego y regresa a Luma. Elige una plantilla para probarla hasta salir de la partida.";
                else if(!app.book115.enabled)copy="Reanuda los perfiles inteligentes para usar una plantilla.";
                else if(app.powerHint115!="")copy=app.powerHint115;
                else copy="Elige una plantilla para cambiar luz y energía en equipos compatibles. Al salir vuelven tus ajustes. CA significa enchufado.";
            }
            Txt(g,copy,5,433,649,72,15,Dim,false,false,true);
        }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);if(data==null)return;
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            Studio117.Heading(g,0xe9d9,"Rendimiento",248,398);
            if(tab==0)Live(g);else if(tab==1)History(g);else Session(g);
            string footer=tab==0?"El guion indica que falta el dato. Luma calcula el cuadro medio con los FPS de RTSS o una fuente local.":
                tab==1?"Últimas 120 partidas de este equipo. Solo se incluyen lecturas disponibles con el juego al frente.":
                "Una prueba temporal nunca reemplaza los perfiles guardados.";
            if(confirmUntil>0)footer="Esto borra el análisis de TODOS los juegos. Confirma en 8 segundos o espera para cancelar.";
            Txt(g,data.warning!=""?data.warning:footer,3,513,875,25,13,data.warning!=""||confirmUntil>0?Mango:Dim);
        }
    }
}
