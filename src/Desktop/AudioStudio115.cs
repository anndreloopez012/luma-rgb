using System;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using NAudio.CoreAudioApi;
using NAudio.Wave;

partial class Luz {
    internal sealed partial class AudioPage113 {
        readonly Button equalizer,timing,action115;
        int view115;
        bool listening115;
        void Tab115(int index){
            previewError115="";view115=index;showApps=index==1;
            rows.AutoScrollPosition=Point.Empty;Rebuild();
        }
        string previewError115="";
        async void Action115(){
            if(draft==null)return;
            if(view115==3){Edit();draft.dsp.automatic=!draft.dsp.automatic;Rebuild();return;}
            using(var guide=new Form{
                Text="Luma · Guía del ecualizador",ClientSize=new Size(884,540),
                AutoScaleMode=AutoScaleMode.None,BackColor=Back,ForeColor=Color.White
            }){
                var banner=Region113(guide,4,6,876,110,Side);
                banner.Paint+=(s,e)=>{
                    var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
                    Ribbon56(g,561,55,278,56,Lilac,Sea,1.25);
                };
                Caption(banner,"AUDIO    /    ECUALIZADOR",24,16,493,23,12,true,Sea);
                Caption(banner,"Cómo viaja el sonido",22,39,489,54,30,true,Color.White);
                string[] titles={"Elige la principal","Duplica la mezcla","Compara el sonido"};
                string[] copy={
                    "En Salidas elige dónde se escucha el sonido original de Windows. El audio de esa salida permanece intacto.",
                    "Pulsa Añadir en las demás salidas. Solo esas copias reciben el ecualizador y el ajuste de sincronía de Luma.",
                    "Oír antes y después reproduce una muestra de dos segundos. Luma ajusta la ganancia para reducir la distorsión."
                };
                int[] glyphs={0xe767,0xe8ab,0xe9d9};
                for(int i=0;i<3;i++){
                    var step=MixView117.Tile(guide,4+296*i,130,284,208,i==1?Lilac:i==0?Sea:C(hues55[2]));
                    Icon113(step,glyphs[i],14,13,i==1?Lilac:Sea);
                    Caption(step,"0"+(i+1),231,13,41,31,16,true,Dim);
                    Caption(step,titles[i],16,49,254,34,18,true,Color.White);
                    Caption(step,copy[i],16,82,250,111,15,false,Dim).TextAlign=ContentAlignment.TopLeft;
                }
                var tip=Region113(guide,4,351,876,114,C(0x1b303e));
                Caption(tip,"¿Solo tienes una salida física?",18,7,838,34,18,true,Sea);
                Caption(tip,"Si ya tienes un cable virtual local sin reenvío, elige su entrada de reproducción como principal y duplica a tus altavoces. Evita devolver la copia al cable o a un dispositivo de transmisión.",18,42,835,63,15,false,Color.White);
                Caption(guide,"Las apps con una salida directa conservan su propio sonido.",6,480,565,47,14,false,Dim);
                Key(guide,"Entendido",669,482,211,43,guide.Close,0xe73e).BackColor=MixView117.Main;
                await Detail57(guide,this);
            }
            if(!IsDisposed&&action115.CanFocus)action115.Focus();
        }

        sealed class Spectrum115:Control {
            readonly Func<int[]> get;
            readonly Action<int,int> change;
            int band=4;
            bool held;
            const int top=36,bottom=134;
            internal Spectrum115(Func<int[]> values,Action<int,int> update){
                get=values;change=update;BackColor=Back;DoubleBuffered=true;
                AccessibleRole=AccessibleRole.Slider;AccessibleName="Bandas de ecualización";
                AccessibleDescription="Izquierda y derecha para elegir frecuencia. Arriba y abajo cambian la ganancia. Inicio la restablece.";
                TabStop=true;Cursor=Cursors.Hand;
                SetStyle(ControlStyles.Selectable|ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);
            }
            int X(int index){return 42+(Width-84)*index/9;}
            int Y(int db){return top+(12-db)*(bottom-top)/24;}
            int Closest(int x){return Math.Min(9,Math.Max(0,(int)Math.Round((x-42)*9.0/(Width-84))));}
            void UpdateBand(int value){
                if(value!=get()[band])change(band,Math.Min(12,Math.Max(-12,value)));
                AccessibleName=Dsp115.Labels[band]+" Hz · "+get()[band]+" dB";Invalidate();
            }
            void DragBand(int y){UpdateBand(12-(int)Math.Round((y-top)*24.0/(bottom-top)));}
            protected override void OnMouseDown(MouseEventArgs e){
                Focus();band=Closest(e.X);
                if(e.Button==MouseButtons.Right||e.Clicks>1){UpdateBand(0);return;}
                if(e.Button==MouseButtons.Left&&e.Y>=top-9&&e.Y<=bottom+9){
                    Capture=held=true;DragBand(e.Y);
                }
                Invalidate();
            }
            protected override void OnMouseMove(MouseEventArgs e){if(held)DragBand(e.Y);}
            protected override void OnMouseCaptureChanged(EventArgs e){if(!Capture)held=false;base.OnMouseCaptureChanged(e);}
            protected override void OnMouseUp(MouseEventArgs e){held=Capture=false;}
            protected override void OnMouseWheel(MouseEventArgs e){
                band=Closest(e.X);UpdateBand(get()[band]+Math.Sign(e.Delta));
            }
            protected override bool IsInputKey(Keys key){
                return (key>=Keys.Left&&key<=Keys.Down)||key==Keys.Home||base.IsInputKey(key);
            }
            protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
            protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
            protected override void OnKeyDown(KeyEventArgs e){
                switch(e.KeyCode){
                    case Keys.Left:band=Math.Max(0,band-1);break;
                    case Keys.Right:band=Math.Min(9,band+1);break;
                    case Keys.Up:UpdateBand(get()[band]+1);break;
                    case Keys.Down:UpdateBand(get()[band]-1);break;
                    case Keys.Home:UpdateBand(0);break;
                    default:base.OnKeyDown(e);return;
                }
                e.Handled=true;UpdateBand(get()[band]);
            }
            protected override void OnPaint(PaintEventArgs e){
                var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
                var levels=get();
                Point[] points=new Point[10];
                Studio117.Plate(g,ClientRectangle,Studio117.Tint(Card,Lilac,11),Studio117.Tint(Card,Sea,8),A(72,Lilac));
                using(var soft=new Pen(A(25,Lilac)))
                using(var mid=new Pen(A(85,Lilac))){
                    for(int k=-12;k<=12;k+=6)g.DrawLine(k==0?mid:soft,12,Y(k),Width-12,Y(k));
                    for(int i=0;i<10;i++){
                        int x=X(i);points[i]=new Point(x,Y(levels[i]));
                        g.DrawLine(soft,x,top,x,bottom);
                    }
                }
                using(var path=new GraphicsPath())
                using(var line=new LinearGradientBrush(ClientRectangle,Lilac,Sea,0f))
                using(var fog=new LinearGradientBrush(ClientRectangle,A(75,Sea),A(0,Lilac),90f))
                using(var edge=new Pen(line,2.4f)){
                    path.AddCurve(points,0.25f);g.DrawPath(edge,path);
                    path.AddLine(points[9],new Point(points[9].X,bottom+6));path.AddLine(X(9),bottom+6,X(0),bottom+6);path.CloseFigure();
                    g.FillPath(fog,path);
                }
                using(var f=new Font("Segoe UI Semibold",13,GraphicsUnit.Pixel))
                using(var selected=new SolidBrush(A(30,Sea)))
                using(var core=new SolidBrush(C(0x182336))){
                    for(int i=0;i<10;i++){
                        int x=points[i].X,y=points[i].Y;
                        bool focus=Focused&&band==i;
                        if(focus)g.FillRectangle(selected,x-25,3,50,Height-6);
                        Color ink=focus||i>=5?Sea:Lilac;
                        using(var p=new Pen(ink,focus?3:2)){
                            g.FillEllipse(core,x-7,y-7,14,14);g.DrawEllipse(p,x-7,y-7,14,14);
                        }
                        var flags=TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding;
                        TextRenderer.DrawText(g,levels[i].ToString("+0;-0;0"),f,new Rectangle(x-26,4,52,22),levels[i]==0?Dim:ink,flags);
                        TextRenderer.DrawText(g,Dsp115.Labels[i],f,new Rectangle(x-25,145,50,22),focus?Sea:Color.White,flags);
                    }
                }
            }
        }

        void Bands115(){
            var strip=new Button[Dsp115.Names.Length];
            var display=new Spectrum115(()=>draft.dsp.bands,delegate(int i,int value){
                Edit();draft.dsp.bands[i]=value;titleRefresh();
                int choice=draft.dsp.Selected;
                for(int k=0;k<strip.Length;k++)strip[k].BackColor=k==choice?SelectTone:Card;
            });
            display.Bounds=new Rectangle(0,40,645,173);rows.Controls.Add(display);
            int selected=draft.dsp.Selected;
            for(int i=0;i<strip.Length;i++){
                int n=i;
                strip[i]=Key(rows,Dsp115.Names[i],i*109,0,100,32,()=>{
                    Edit();draft.dsp.bands=Dsp115.Preset(n);Rebuild();
                });
                strip[i].BackColor=i==selected?SelectTone:Card;
            }
            Caption(rows,"Hz  ·  ±12 dB   /   Arrastra los puntos o usa las flechas.",2,215,401,27,13,true,Dim);
            string main=draft.main==""?AudioProfiles113.Default(snapshot.outputs):draft.main;
            var destination=snapshot.outputs.FirstOrDefault(o=>draft.targets.Contains(o.Id)&&AudioProfiles113.Physical(o.Name))??
                snapshot.outputs.FirstOrDefault(o=>o.Id==main&&AudioProfiles113.Physical(o.Name));
            string label=destination==null?"Elige una salida física para escuchar el ejemplo.":"Muestra en "+AudioProfiles113.ShortName(destination.Name)+"   ·   2 s";
            Caption(rows,label,2,240,403,23,12,false,Lilac,destination==null?label:destination.Name);
            var preview=Key(rows,listening115?"Reproduciendo…":"Oír antes y después",427,223,218,38,()=>{
                if(destination!=null)Preview115(destination.Id);
            });
            preview.BackColor=MixView117.Active;preview.Enabled=destination!=null&&!listening115;
        }

        async void Preview115(string id){
            if(listening115||testing184!=""||draft==null)return;
            previewError115="";listening115=true;var settings=draft.dsp.Copy();Rebuild();
            try{
                await System.Threading.Tasks.Task.Run(()=>{
                    byte[] tone=Dsp115.Preview(settings);
                    using(var mm=new MMDeviceEnumerator())
                    using(var target=mm.GetDevice(id)){
                        if(target.DataFlow!=DataFlow.Render||target.State!=DeviceState.Active||target.ID!=id)
                            throw new InvalidOperationException();
                        using(var stream=new RawSourceWaveStream(tone,0,tone.Length,WaveFormat.CreateIeeeFloatWaveFormat(48000,1)))
                        using(var player=new WasapiOut(target,AudioClientShareMode.Shared,false,60)){
                            player.Init(stream);player.Play();
                            for(int k=0;k<140&&player.PlaybackState==PlaybackState.Playing;k++)System.Threading.Thread.Sleep(20);
                            player.Stop();
                        }
                    }
                });
            }catch{
                previewError115="No se pudo reproducir la muestra. Comprueba la salida de audio.";
            }finally{
                listening115=false;
                if(!IsDisposed&&view115==2)Rebuild();
            }
        }

        void AlignRows115(){
            if(draft.targets.Length==0){
                var card=Region113(rows,0,2,644,167,Card);
                Icon113(card,0xe767,19,20,Sea);
                Caption(card,"Elige otra salida para sincronizar",67,18,550,36,19,true,Color.White);
                Caption(card,"En Salidas, pulsa Añadir en el dispositivo que recibirá el audio.",67,58,557,28,14,false,Dim);
                Key(card,"Elegir salidas",67,105,169,38,()=>Tab115(0));
                return;
            }
            int y=0,extra=draft.targets.Length<=2?22:Math.Min(0,rows.Width-SystemInformation.VerticalScrollBarWidth-628);
            foreach(string id in draft.targets){
                string current=id;
                var device=snapshot.outputs.FirstOrDefault(o=>o.Id==current);
                var info=snapshot.active==draft.id?snapshot.links.FirstOrDefault(p=>p.id==current):null;
                var card=MixView117.Tile(rows,0,y,624+extra,79,C(hues55[2]));y+=86;
                string label=device==null?"Salida desconectada":device.Name;
                Caption(card,label,14,2,364+extra,30,14,true,Color.White);
                string live=device==null?"Se recupera al conectar":info==null?"Guarda para ver la estimación":
                    (info.driver<0?"Sin estimación":"Windows "+info.driver+" ms")+"   ·   "+(info.limited?"Límite ":"Retardo ")+info.delay+" ms";
                Caption(card,live,14,38,280+extra,24,12,false,info==null?Dim:info.limited?C(0xffc28e):Sea);
                var value=Caption(card,"",400+extra,35,84,29,14,true,Lilac);
                value.TextAlign=ContentAlignment.MiddleCenter;
                var meter=Region113(card,16,65,260,4,C(0x3e455e));
                meter.Paint+=(sender,e)=>{
                    int v=draft.dsp.Delay(current);
                    int middle=meter.Width/2,extent=(int)Math.Round(Math.Sqrt(Math.Abs(v)/250.0)*middle);
                    using(var bar=new SolidBrush(v<0?Lilac:Sea)){
                        e.Graphics.FillRectangle(bar,v<0?middle-extent:middle,0,extent,meter.Height);
                        e.Graphics.FillRectangle(Brushes.White,middle-1,0,2,meter.Height);
                    }
                };
                Action paint=()=>{value.Text=draft.dsp.Delay(current).ToString("+0;-0;0")+" ms";meter.Invalidate();};
                Action<int> move=increment=>{
                    int t=increment==0?0:Math.Min(250,Math.Max(-250,draft.dsp.Delay(current)+increment));
                    if(t==draft.dsp.Delay(current))return;
                    Edit();if(t==0)draft.dsp.trim.Remove(current);else draft.dsp.trim[current]=t;
                    paint();titleRefresh();
                };
                paint();
                Caption(card,"AJUSTE MANUAL",389+extra,3,151,25,11,true,Dim);
                Key(card,"−10",296+extra,33,49,34,()=>move(-10)).AccessibleName="Restar 10 ms en "+label;
                Key(card,"−1",350+extra,33,44,34,()=>move(-1)).AccessibleName="Restar 1 ms en "+label;
                Key(card,"+1",488+extra,33,44,34,()=>move(1)).AccessibleName="Añadir 1 ms en "+label;
                Key(card,"+10",537+extra,33,50,34,()=>move(10)).AccessibleName="Añadir 10 ms en "+label;
                Key(card,"Cero",548+extra,3,61,26,()=>move(0)).AccessibleName="Quitar ajuste de "+label;
            }
            if(draft.targets.Length==1){
                string source=draft.main==""?AudioProfiles113.Default(snapshot.outputs):draft.main;
                string copy=draft.targets[0];
                var origin=snapshot.outputs.FirstOrDefault(o=>o.Id==source&&AudioProfiles113.Physical(o.Name));
                var other=snapshot.outputs.FirstOrDefault(o=>o.Id==copy&&AudioProfiles113.Physical(o.Name));
                if(origin!=null&&other!=null){
                    var tip=Region113(rows,0,y+2,624+extra,105,C(0x1a2d3b));
                    Icon113(tip,0xe8ab,12,21,Sea);
                    Caption(tip,"¿Oyes la principal antes que la copia?",54,10,377,28,16,true,Sea);
                    Caption(tip,"Invierte el orden para poder retrasar la primera.",54,39,391,23,13,false,Color.White);
                    Caption(tip,"Principal actual   ·   "+AudioProfiles113.ShortName(origin.Name),54,65,383,23,13,false,Dim,origin.Name);
                    var flip=Key(tip,"Intercambiar",461+extra,31,145,39,()=>{
                        Edit();draft.main=copy;draft.targets=new[]{source};
                        draft.dsp.trim.Clear();Rebuild();
                    });
                    Info57(flip,()=>"La principal pasará a ser la copia y se restablecerá el ajuste manual al guardar.");
                    y+=115;
                }
            }
            Caption(rows,"El retardo total va de 0 a 250 ms. Bluetooth puede añadir latencia fuera de Windows.",3,y+1,617,29,13,false,Dim);
        }
    }
}
