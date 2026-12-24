using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using Microsoft.Win32;

partial class Luz {
    // Snapshot published by the existing metrics worker. The counter never starts
    // another sampler, touches the history lock or waits for a sensor on the UI.
    volatile int metricMask155;
    volatile Performance128.Point[] trace155;
    Hud155 hud155;

    bool HasMetric155(string id){return (metricMask155&Hud155.Flag(id))!=0;}
    void ToggleMetric155(string id){
        int flag=Hud155.Flag(id);
        if(flag==0)return;
        metricMask155^=flag;
        hud155=null;
        if(metricMask155==0)trace155=null;
        try{using(var k=Registry.CurrentUser.CreateSubKey(key))k.SetValue("Metrics155",metricMask155);}
        catch(UnauthorizedAccessException){Hint154("El cambio de métricas durará hasta cerrar Luma.");}
        catch(System.IO.IOException){Hint154("No se pudieron guardar las métricas.");}
        catch(System.Security.SecurityException){Hint154("El cambio de métricas durará hasta cerrar Luma.");}
    }
    string MetricLabel155(string id){
        return Hud155.Label(Hud155.Latest(trace155,Utc60()),id);
    }
    Hud155 CurrentHud155(){
        var mask=metricMask155;
        if(mask==0||!fps151.on)return null;
        var trace=trace155;
        var now=Utc60();
        if(Hud155.Latest(trace,now)==null)trace=null;
        if(hud155==null||hud155.mask!=mask||hud155.trace!=trace)hud155=new Hud155(mask,trace);
        return hud155;
    }

    sealed class Hud155 {
        // Stable registry bit order. The separate mask leaves the widget's
        // position, size, colour and enable protocol backwards-compatible.
        static readonly string[] Keys={"cpu","gpu","ram","vram","gpuTemp","watts","cpuTemp"};
        static readonly string[] Names={"CPU","GPU","RAM","VRAM","T GPU","GPU W","T CPU"};
        const int Window=24000;
        internal const float Width=7.65f;
        const float Head=1.71f,Pitch=1.16f;
        internal readonly Performance128.Point[] trace;
        internal readonly int mask;
        readonly int[] rows;
        readonly float height;
        internal Hud155(int selection,Performance128.Point[] data){
            trace=data;mask=selection;
            var active=new List<int>();
            for(int n=0;n<Keys.Length;n++)if((selection&(1<<n))!=0)active.Add(n);
            rows=active.ToArray();height=Head+Pitch*rows.Length+.18f;
        }
        internal static int Flag(string key){
            int index=Array.IndexOf(Keys,key);
            return index<0?0:1<<index;
        }
        internal static int Decode(object saved){
            return saved is int&&(int)saved>=0&&(int)saved<(1<<Keys.Length)?(int)saved:0;
        }
        internal static Performance128.Point Latest(Performance128.Point[] trace,long now){
            if(trace==null||trace.Length==0)return null;
            var p=trace[trace.Length-1];
            return p!=null&&p.at>0&&p.at<=now&&now-p.at<4500?p:null;
        }
        static double Value(Performance128.Point p,string key){
            if(p==null)return -1;
            double v;int cap=100;
            switch(key){
                case "cpu":v=p.cpu;break;
                case "gpu":v=p.gpu;break;
                case "ram":v=p.ram;break;
                case "vram":v=p.vram;break;
                case "cpuTemp":v=p.cpuTemp;cap=175;break;
                case "gpuTemp":v=p.gpuTemp;cap=175;break;
                case "watts":v=p.watts;cap=5000;break;
                default:return -1;
            }
            return v>=0&&v<=cap?v:-1;
        }
        internal static string Label(Performance128.Point p,string id){
            double value=Value(p,id);
            if(value<0)return "—";
            var suffix=id=="watts"?" W":id=="gpuTemp"||id=="cpuTemp"?" °C":" %";
            return Math.Round(value,MidpointRounding.AwayFromZero).ToString("0",CultureInfo.InvariantCulture)+suffix;
        }

        // Keep the overlay visible beside an open sheet instead of covering the
        // very controls being used to move or resize it.
        internal static Rectangle ClearPanel(Rectangle screen,Rectangle sheet){
            var overlap=Rectangle.Intersect(screen,sheet);
            if(overlap.Width<=0||overlap.Height<screen.Height*.75||screen.Width-overlap.Width<260)return screen;
            if(overlap.Left==screen.Left)return Rectangle.FromLTRB(overlap.Right,screen.Top,screen.Right,screen.Bottom);
            if(overlap.Right==screen.Right)return Rectangle.FromLTRB(screen.Left,screen.Top,overlap.Left,screen.Bottom);
            return screen;
        }
        internal Rectangle Place(FpsStyle151 style,Rectangle screen,double scale){
            double dpi=Math.Min(3,Math.Max(1,scale));
            int inset=(int)Math.Round(16*dpi);
            // Preserve the requested size where possible, then fit small monitors
            // and oversized text without losing the last row.
            double u=Math.Min(style.size*dpi,Math.Min((screen.Width-2*inset)/Width,(screen.Height-2*inset)/height));
            int w=(int)Math.Round(Width*u),h=(int)Math.Round(height*u);
            int x=style.corner[1]=='l'?screen.Left+inset:screen.Right-w-inset;
            int y=style.corner[0]=='t'?screen.Top+inset:screen.Bottom-h-inset;
            return new Rectangle(x,y,w,h);
        }

        void Trace(Graphics g,string key,float x,float y,float w,float h,Color tone){
            if(trace==null||trace.Length<2)return;
            long end=trace[trace.Length-1].at;
            double max=key=="watts"?0:100;
            if(max==0||key=="gpuTemp"||key=="cpuTemp")
                foreach(var p in trace)if(end-p.at<=Window)max=Math.Max(max,Value(p,key));
            if(max==0)max=1;
            PointF last=new PointF();
            bool connected=false;
            long prior=0;
            using(var pen=new Pen(Color.FromArgb(205,tone),Math.Max(1,h*.095f))){
                pen.StartCap=pen.EndCap=LineCap.Round;
                foreach(var p in trace){
                    long age=end-p.at;
                    var value=Value(p,key);
                    if(age<0||age>Window||value<0){connected=false;continue;}
                    var point=new PointF(x+w*(1-age/(float)Window),y+h*(1-(float)(value/max)));
                    if(connected&&p.at>prior&&p.at-prior<=4200)g.DrawLine(pen,last,point);
                    last=point;prior=p.at;connected=true;
                }
                if(connected){
                    float radius=Math.Max(1.5f,h*.12f);
                    using(var dot=new SolidBrush(tone))g.FillEllipse(dot,last.X-radius,last.Y-radius,radius*2,radius*2);
                }
            }
        }

        internal void Draw(Graphics g,Size size,string fps,Color tone){
            float u=size.Width/Width;
            bool light=(tone.R*299+tone.G*587+tone.B*114)/1000<104;
            Color top=light?Color.FromArgb(232,243,251):Color.FromArgb(19,33,51);
            Color bottom=light?Color.FromArgb(247,249,253):Color.FromArgb(8,15,27);
            Color text=light?Color.FromArgb(23,38,58):Color.FromArgb(241,247,255);
            Color subtle=light?Color.FromArgb(55,77,106):Color.FromArgb(182,202,227);
            using(var gradient=new LinearGradientBrush(new Point(0,0),new Point(0,size.Height),top,bottom))
            using(var ink=new SolidBrush(tone))
            using(var bright=new SolidBrush(text))
            using(var caption=new SolidBrush(subtle))
            using(var rule=new Pen(Color.FromArgb(56,subtle),Math.Max(1,u*.033f)))
            using(var face=new Font("Segoe UI",u,FontStyle.Bold,GraphicsUnit.Pixel))
            using(var label=new Font("Segoe UI Semibold",u*.52f,FontStyle.Regular,GraphicsUnit.Pixel))
            using(var value=new Font("Segoe UI Semibold",u*.64f,FontStyle.Regular,GraphicsUnit.Pixel))
            using(var fmt=new StringFormat(StringFormat.GenericTypographic){LineAlignment=StringAlignment.Center,
                FormatFlags=StringFormatFlags.NoWrap|StringFormatFlags.NoClip}){
                g.FillRectangle(gradient,0,0,size.Width,size.Height);
                float left=u*.42f,right=size.Width-left;
                g.DrawString(fps,face,ink,new RectangleF(left,0,3.42f*u,Head*u),fmt);
                float after=left+g.MeasureString(fps,face,Int32.MaxValue,fmt).Width;
                g.DrawString("FPS",label,caption,new RectangleF(after+.24f*u,.10f*u,1.44f*u,Head*u),fmt);
                for(int n=0;n<3;n++){
                    float x=right-(1.30f-.41f*n)*u,y=.53f*u;
                    using(var slash=new SolidBrush(Color.FromArgb(244-59*n,tone)))
                        g.FillPolygon(slash,new[]{new PointF(x,y+.64f*u),new PointF(x+.28f*u,y),new PointF(x+.52f*u,y),new PointF(x+.24f*u,y+.64f*u)});
                }
                g.DrawLine(rule,left,Head*u,right,Head*u);
                var point=trace==null?null:trace[trace.Length-1];
                for(int n=0;n<rows.Length;n++){
                    int index=rows[n];string id=Keys[index];
                    float y=(Head+n*Pitch)*u;
                    fmt.Alignment=StringAlignment.Near;
                    g.DrawString(Names[index],label,caption,new RectangleF(left,y,1.85f*u,Pitch*u),fmt);
                    string reading=Label(point,id);
                    if(reading!="—")Trace(g,id,u*2.38f,y+u*.32f,u*2.31f,u*.54f,tone);
                    fmt.Alignment=StringAlignment.Far;
                    g.DrawString(reading,value,reading=="—"?caption:bright,new RectangleF(right-u*2.46f,y,u*2.46f,Pitch*u),fmt);
                }
            }
        }
    }
}
