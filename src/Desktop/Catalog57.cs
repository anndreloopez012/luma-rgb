using System;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;
using System.Threading.Tasks;
using System.Drawing.Drawing2D;

partial class Luz
{
    static readonly string[][] categories57={
        new[]{"Rendimiento","cpu","gpu","ram","vram"},
        new[]{"Partida","fps","low","time","clock"},
        new[]{"Sensores","gpuTemp","cpuTemp","fan","watts","pump","rpm"},
        new[]{"Red","down","up","download"},
        new[]{"Iluminación","brightness","scene","baseColor","leds"}
    };
    static readonly int[] tones57={1,0,4,2,3};
    static int Group57(string id){return Array.FindIndex(categories57,c=>c.Skip(1).Contains(id));}
    readonly System.Collections.Generic.Dictionary<string,System.Collections.Generic.Queue<double>> history57=new System.Collections.Generic.Dictionary<string,System.Collections.Generic.Queue<double>>();
    void Trends57(){
        foreach(string id in new[]{"cpu","gpu","ram","vram","fan","download","fps","low","down","up","watts","gpuTemp","cpuTemp","rpm","pump"}){
            double v=Read42(id);
            if(!history57.ContainsKey(id))history57[id]=new System.Collections.Generic.Queue<double>();
            var samples=history57[id];
            if(v<0){samples.Clear();continue;}
            samples.Enqueue(v);if(samples.Count>18)samples.Dequeue();
        }
    }
    void Plot57(Graphics canvas,string id,Rectangle r,Color ink){
        if(!history57.ContainsKey(id)||history57[id].Count<2)return;
        var values=history57[id].ToArray();
        double min=values.Min(),max=values.Max();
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
        }
        return Value42(id,Units57[id]);
    }
    double Fraction57(string id){
        if(id=="clock")return DateTime.Now.Second/60.0;
        if(id=="brightness")return brightness/100.0;
        if(id=="baseColor"||id=="scene"||id=="leds")return -1;
        double cap=(id=="cpu"||id=="gpu"||id=="fan"||id=="download")?100:(id=="ram"||id=="vram")?Read42(id+"Max"):0;
        return cap>0&&Read42(id)>=0?Math.Min(1,Read42(id)/cap):-1;
    }
    void WidgetArt57(Graphics dc,int x,int y,int size,string id,Color ink,double phase){
        var state=dc.Save();
        dc.SmoothingMode=SmoothingMode.AntiAlias;
        dc.TranslateTransform(x,y);dc.ScaleTransform(size/48f,size/48f);
        double v=Fraction57(id);
        using(var p=new Pen(ink,3){StartCap=LineCap.Round,EndCap=LineCap.Round})
        using(var haze=new SolidBrush(A(22,ink)))
        using(var mutedPen=new Pen(A(58,ink),3)){
            dc.FillEllipse(haze,1,1,46,46);
            if(id=="clock"){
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
                Color hue=C(new[]{0x82ead8,0xc5adff,0xffbb8e,0x8ccaff,0xff9cce}[group]);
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
                filters[i]=Btn51(f,categories57[i][0],20+i*170,75,163,39,()=>show(group));
            }
            Text54(f,"El widget cambia lo que ves. Puedes elegir la acción por separado.",24,493,630,14,false,lav);
            Btn51(f,"Cancelar",716,484,145,40,f.Close);
            motion.Tick+=delegate{if(!f.Visible){phase=1;motion.Stop();return;}phase=Math.Min(1,phase+.12);area.Invalidate(true);if(phase>=1)motion.Stop();};
            refresh.Tick+=delegate{if(f.Visible){Update42();area.Invalidate(true);}};
            Update42();show(0);refresh.Start();
            await Detail57(f,owner);
            return selection;
        }
    }
}
