using System;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;
using System.Threading.Tasks;
using System.Drawing.Drawing2D;

partial class Luz
{
    static readonly string[][] categories57={
        new[]{"Rendimiento","cpu","gpu","ram","vram","ramFree","vramFree"},
        new[]{"Partida","fps","low","frameMs","stability","time","clock"},
        new[]{"Sensores","gpuTemp","cpuTemp","fan","watts","pump","rpm"},
        new[]{"Red","down","up","networkTotal","download"},
        new[]{"Iluminación","brightness","scene","baseColor","leds"},
        new[]{"Equipo","micStatus","soundStatus","padsConnected","padMode","sleepLeft","cpuPower"}
    };
    static readonly int[] tones57={1,0,4,2,3,5};
    static int Group57(string id){return Array.FindIndex(categories57,c=>c.Skip(1).Contains(id));}
    readonly System.Collections.Generic.Dictionary<string,System.Collections.Generic.Queue<double>> history57=new System.Collections.Generic.Dictionary<string,System.Collections.Generic.Queue<double>>();
    // Never derive a measurement from absent counters. In particular, zero FPS
    // is not a frame time, and absent VRAM is not a free-memory indication.
    double Measurement102(string id){
        double a,b;
        switch(id){
            case "ramFree":case "vramFree":
                string key=id=="ramFree"?"ram":"vram";
                a=Read42(key+"Max");b=Read42(key);
                return a>0&&b>=0&&b<=a?a-b:-1;
            case "frameMs":
                a=Read42("fps");return a>0?1000/a:-1;
            case "stability":
                a=Read42("fps");b=Read42("low");return a>0&&b>=0?100*b/a:-1;
            case "networkTotal":
                a=Read42("down");b=Read42("up");return a>=0&&b>=0?a+b:-1;
            default:return Read42(id);
        }
    }
    void Trends57(){
        foreach(string id in new[]{"cpu","gpu","ram","vram","fan","download","fps","low","down","up","watts","gpuTemp","cpuTemp","rpm","pump","cpuPower","ramFree","vramFree","frameMs","stability","networkTotal"}){
            double v=Measurement102(id);
            if(!history57.ContainsKey(id))history57[id]=new System.Collections.Generic.Queue<double>();
            var samples=history57[id];
            if(v<0){samples.Clear();continue;}
            samples.Enqueue(v);if(samples.Count>18)samples.Dequeue();
        }
    }
    void Plot57(Graphics canvas,string id,Rectangle r,Color ink){
        if(stale60||!history57.ContainsKey(id)||history57[id].Count<2)return;
        var values=history57[id].ToArray();
        double min=values.Min(),max=values.Max();
        int last=values.Length-1;
        values[last]=values[last-1]+(values[last]-values[last-1])*Progress102();
        var points=values.Select((v,i)=>new PointF(r.X+i*r.Width/(float)(values.Length-1),
            r.Bottom-(float)(r.Height*(max>min?(v-min)/(max-min):.5)))).ToArray();
        using(var pen=new Pen(A(185,ink),2))
        using(var dot=new SolidBrush(ink)){
            using(var gradient=new LinearGradientBrush(r,A(52,ink),A(1,ink),90f))
            using(var grid=new Pen(A(24,ink))){
                canvas.FillPolygon(gradient,points.Concat(new[]{new PointF(r.Right,r.Bottom+2),new PointF(r.Left,r.Bottom+2)}).ToArray());
                for(int i=0;i<=2;i++)canvas.DrawLine(grid,r.Left,r.Top+i*r.Height/2,r.Right,r.Top+i*r.Height/2);
            }
            pen.LineJoin=LineJoin.Round;
            canvas.DrawLines(pen,points);
            var end=points.Last();canvas.FillEllipse(dot,end.X-3,end.Y-3,6,6);
        }
    }
    string Reading57(string id){
        if(stale60&&id!="clock"&&Group57(id)!=4)return "En pausa";
        switch(id){
            case "clock":return DateTime.Now.ToString("HH:mm");
            case "scene":return !enabled?"Apagado":mode==0?"Fijo":mode==1?"Pantalla":"Juegos";
            case "brightness":return brightness+" %";
            case "baseColor":return "#"+normal.ToString("X6");
            case "leds":return LedTotal51.ToString();
            case "time":return string.IsNullOrEmpty(Value42(id))?"Sin juego":Value42(id);
            case "padsConnected":return Read42(id)>=0?Value42(id):"—";
            case "micStatus":case "soundStatus":
                int state=id=="micStatus"?Mic60:Sound60;
                return state==1?"Silenciado":state==0?"Activo":"—";
            case "padMode":
                switch(Value42("padMode")){
                    case "xbox":return "Xbox";
                    case "ps":return "PS4";
                    case "switch":return "Switch";
                    case "ns2pro":return "Switch 2";
                    case "mixed":return "Mixto";
                    case "none":return "Sin mando";
                    default:return "—";
                }
            case "sleepLeft":
                double seconds=Read42("timer");
                if(seconds<0)return "—";
                if(seconds==0)return "Inactivo";
                var time=TimeSpan.FromSeconds(seconds);
                return ((int)time.TotalHours).ToString("00")+":"+time.ToString(@"mm\:ss");
            case "ramFree":case "vramFree":case "frameMs":case "stability":case "networkTotal":
                double value=Measurement102(id);
                return value>=0?value.ToString("0.#")+Units57[id]:"—";
        }
        return Value42(id,Units57[id]);
    }
    double Fraction57(string id){
        if(id=="clock")return DateTime.Now.Second/60.0;
        if(id=="brightness")return brightness/100.0;
        if(id=="baseColor"||id=="scene"||id=="leds")return -1;
        if(stale60)return -1;
        double cap=(id=="cpu"||id=="gpu"||id=="fan"||id=="download"||id=="stability")?100:
            id=="ram"||id=="ramFree"?Read42("ramMax"):id=="vram"||id=="vramFree"?Read42("vramMax"):0;
        if(cap<=0)return -1;
        double value=Measurement102(id);
        if(value<0)return -1;
        double phase=Progress102();
        if(phase<1&&history57.ContainsKey(id)&&history57[id].Count>1){
            var values=history57[id].ToArray();double previous=values[values.Length-2];
            value=previous+(value-previous)*phase;
        }
        return Math.Min(1,value/cap);
    }
    void WidgetArt57(Graphics dc,int x,int y,int size,string id,Color ink,double phase){
        var state=dc.Save();
        dc.SmoothingMode=SmoothingMode.AntiAlias;
        dc.TranslateTransform(x,y);dc.ScaleTransform(size/48f,size/48f);
        double v=Fraction57(id);
        using(var p=new Pen(ink,3){StartCap=LineCap.Round,EndCap=LineCap.Round})
        using(var solid=new SolidBrush(ink))
        using(var haze=new SolidBrush(A(22,ink)))
        using(var mutedPen=new Pen(A(58,ink),3)){
            dc.FillEllipse(haze,1,1,46,46);
            p.LineJoin=LineJoin.Round;
            if(id=="micStatus"||id=="soundStatus"){
                int status=id=="micStatus"?Mic60:Sound60;
                if(id=="micStatus"){
                    dc.DrawArc(p,19,8,10,10,180,180);dc.DrawArc(p,19,15,10,10,0,180);
                    dc.DrawLine(p,19,13,19,20);dc.DrawLine(p,29,13,29,20);
                    dc.DrawArc(p,13,10,22,22,0,180);dc.DrawLine(p,24,32,24,38);dc.DrawLine(p,18,38,30,38);
                }else{
                    dc.DrawLines(p,new[]{new Point(9,20),new Point(15,20),new Point(24,13),new Point(24,35),
                        new Point(15,28),new Point(9,28),new Point(9,20)});
                    if(status==0&&!stale60){
                        dc.DrawArc(p,18,17,14,14,-53,106);
                        dc.DrawArc(p,14,12,24,24,-49,98);
                    }
                }
                if(status==1&&!stale60)dc.DrawLine(p,10,38,38,10);
            }else if(id=="padsConnected"||id=="padMode"){
                using(var outline=new GraphicsPath()){
                    outline.AddBezier(18,13,7,10,7,28,7,33);
                    outline.AddBezier(7,33,7,41,14,34,18,30);
                    outline.AddLine(18,30,30,30);outline.AddBezier(30,30,34,34,41,41,41,33);
                    outline.AddBezier(41,33,41,28,41,10,30,13);outline.CloseFigure();
                    dc.DrawPath(p,outline);
                }
                dc.DrawLine(p,13,22,21,22);dc.DrawLine(p,17,18,17,26);
                dc.FillEllipse(solid,27,21,4,4);dc.FillEllipse(solid,32,17,4,4);
            }else if(id=="sleepLeft"){
                dc.DrawArc(p,10,10,28,28,-32,244);dc.DrawLine(p,24,7,24,23);
                if(!stale60&&Read42("timer")>0)dc.DrawArc(p,4,4,40,40,-90,(float)(6*(Read42("timer")%60)));
            }else if(id=="cpuPower"||id=="watts"){
                dc.DrawLines(p,new[]{new Point(27,8),new Point(12,26),new Point(22,26),new Point(20,40),
                    new Point(36,20),new Point(25,20),new Point(27,8)});
            }else if(id=="networkTotal"||id=="up"||id=="down"){
                var rise=id=="down"?mutedPen:p;var fall=id=="up"?mutedPen:p;
                dc.DrawLine(rise,17,10,17,32);
                dc.DrawLines(rise,new[]{new Point(10,17),new Point(17,10),new Point(24,17)});
                dc.DrawLine(fall,31,16,31,38);
                dc.DrawLines(fall,new[]{new Point(24,31),new Point(31,38),new Point(38,31)});
            }else if(id=="frameMs"||id=="fps"||id=="low"){
                dc.DrawLines(p,new[]{new Point(7,25),new Point(14,25),new Point(19,12),new Point(26,36),
                    new Point(31,21),new Point(34,25),new Point(41,25)});
            }else if(id=="ramFree"||id=="vramFree"){
                for(int i=0;i<10;i++){
                    dc.DrawArc(mutedPen,6,6,36,36,-90+36*i,20);
                    float sweep=(float)Math.Min(1,Math.Max(0,v*phase*10-i))*20;
                    if(sweep>0)dc.DrawArc(p,6,6,36,36,-90+36*i,sweep);
                }
                dc.DrawLine(p,18,24,30,24);dc.DrawLine(p,24,18,24,30);
            }else if(id=="clock"){
                double m=DateTime.Now.Minute*Math.PI/30-Math.PI/2,h=DateTime.Now.TimeOfDay.TotalHours*Math.PI/6-Math.PI/2;
                dc.DrawEllipse(mutedPen,4,4,40,40);
                dc.DrawLine(p,24,24,24+(float)Math.Cos(m)*14,24+(float)Math.Sin(m)*14);
                dc.DrawLine(p,24,24,24+(float)Math.Cos(h)*10,24+(float)Math.Sin(h)*10);
            }else if(id=="baseColor"||id=="leds"||id=="scene"){
                using(var b=new SolidBrush(C(normal)))dc.FillEllipse(b,9,9,30,30);
                dc.DrawArc(p,4,4,40,40,215,206);
            }else if(v>=0){
                dc.DrawArc(mutedPen,5,5,38,38,135,270);
                if(v>0)dc.DrawArc(p,5,5,38,38,135,(float)(270*v*phase));
                double a=(.75+1.5*v*phase)*Math.PI;
                dc.DrawLine(p,24,24,24+(float)Math.Cos(a)*12,24+(float)Math.Sin(a)*12);
            }else Emblem55(dc,Group57(id)==2?3:Group57(id)==1?6:0,2,2,44);
        }
        dc.Restore(state);
    }
    async Task<string> Catalog57(Form owner,int index){
        using(var f=new Form{Text="Catálogo de widgets",ClientSize=new Size(884,545),Font=owner.Font,AutoScaleMode=AutoScaleMode.None})
        using(var refresh=new Timer{Interval=1000})
        using(var motion=new Timer{Interval=24}){
            string selection=null;
            Window53(f);Decor55(f,8,21,15,44);Band56(f,354,38,220,0x84eddd);
            Text54(f,"Catálogo de widgets",78,18,265,22,true,white);
            Text54(f,"Tecla "+(index+1).ToString("00")+"   ·   Vista previa",635,27,235,14,true,lav);
            var area=new Panel{Bounds=new Rectangle(16,130,851,345),BackColor=f.BackColor};f.Controls.Add(area);
            var filters=new Button[categories57.Length];
            double phase=1;
            Action<int> show=group=>{
                while(area.Controls.Count>0)area.Controls[0].Dispose();
                for(int i=0;i<filters.Length;i++)filters[i].BackColor=i==group?accent:card;
                Color hue=C(new[]{0x82ead8,0xc5adff,0xffbb8e,0x8ccaff,0xff9cce,0xacf5ac}[group]);
                int n=0;
                foreach(string key in categories57[group].Skip(1)){
                    string id=key;
                    string name=HubServer.Indicators57[id];
                    int columns=categories57[group].Length==5?2:3;
                    int w=area.Width/columns-9;
                    var tile=Btn51(area,"",n%columns*(w+9)+3,n/columns*166+3,w,155,()=>{
                        selection=id;f.DialogResult=DialogResult.OK;f.Close();
                    });
                    tile.AccessibleName=name;tile.BackColor=C(0x1c2034);
                    tile.Paint+=(o,e)=>{
                        var dc=e.Graphics;
                        using(var wash=new LinearGradientBrush(tile.ClientRectangle,A(38,hue),A(0,hue),54f))dc.FillRectangle(wash,tile.ClientRectangle);
                        WidgetArt57(dc,w-76,17,55,id,hue,phase);
                        Plot57(dc,id,new Rectangle(w-125,100,102,33),hue);
                        Title54(dc,name,new Rectangle(16,13,175,32),16,white);
                        string text=Reading57(id);
                        Title54(dc,text=="—"?"Sin señal":text,new Rectangle(14,50,191,55),text=="—"?18:29,hue);
                        Title54(dc,text=="—"?"Sin lectura":"Usar en tecla   ›",new Rectangle(16,113,129,26),13,C(0xd9d9f5));
                    };
                    n++;
                }
                if(SystemInformation.IsMenuAnimationEnabled&&!SystemInformation.HighContrast){phase=0;motion.Start();}
            };
            for(int i=0;i<filters.Length;i++){
                int group=i;
                filters[i]=Btn51(f,categories57[i][0],20+i*142,75,135,39,()=>show(group));
            }
            Text54(f,"El widget cambia lo que ves. Puedes elegir la acción por separado.",24,493,630,14,false,lav);
            Btn51(f,"Cancelar",716,484,145,40,f.Close);
            motion.Tick+=delegate{if(!f.Visible){phase=1;motion.Stop();return;}phase=Math.Min(1,phase+.12);area.Invalidate(true);if(phase>=1&&Progress102()>=1)motion.Stop();};
            refresh.Tick+=delegate{if(f.Visible){Update42();if(StartWidgetMotion102())motion.Start();area.Invalidate(true);}};
            Update42();show(0);refresh.Start();
            await Detail57(f,owner);
            return selection;
        }
    }
}
