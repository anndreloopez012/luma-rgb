using System;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Linq;

internal sealed partial class HubServer
{
    internal static readonly Dictionary<string,string> Indicators57=new Dictionary<string,string>{
        {"cpu","CPU"},{"gpu","GPU"},{"ram","RAM"},{"vram","VRAM"},{"fps","FPS"},{"low","1 % low"},
        {"gpuTemp","Temp. GPU"},{"cpuTemp","Temp. CPU"},{"watts","Potencia GPU"},{"fan","Ventilador GPU"},
        {"down","Descarga"},{"up","Subida"},{"time","Sesión"},
        {"clock","Reloj"},{"rpm","Ventilador"},{"pump","Bomba"},{"download","Descarga Steam"},
        {"scene","Modo RGB"},{"baseColor","Color base"},{"brightness","Brillo"},{"leds","LED activos"}
    };
}

partial class Luz
{
    static readonly Dictionary<string,string> Units57=new Dictionary<string,string>{
        {"cpu"," %"},{"gpu"," %"},{"ram"," GB"},{"vram"," GB"},{"fps",""},{"low",""},
        {"gpuTemp"," °C"},{"cpuTemp"," °C"},{"watts"," W"},{"fan"," %"},{"down"," Mbps"},{"up"," Mbps"},{"time",""},{"pump"," RPM"},{"rpm"," RPM"},{"download"," %"}
    };
    void Readout57(Graphics canvas,Rectangle r,HubServer.PadKey item,Color shade){
        var id=item.metric;
        string reading=Reading57(id);
        if(string.IsNullOrWhiteSpace(reading))reading="—";
        int mid=r.Height/2;
        if(r.Width>142&&r.Height>=76){
            if(history57.ContainsKey(id)&&history57[id].Count>=2)Plot57(canvas,id,new Rectangle(13,mid-11,38,22),shade);
            else WidgetArt57(canvas,11,mid-22,44,id,shade,1);
            Title54(canvas,reading,new Rectangle(57,7,r.Width-63,mid-4),22,shade,true);
            Title54(canvas,item.title,new Rectangle(54,mid+2,r.Width-59,mid-8),13,white,true);
            return;
        }
        Title54(canvas,reading,new Rectangle(5,4,r.Width-10,mid),Math.Min(mid-5,25),shade,true);
        Title54(canvas,item.title,new Rectangle(6,mid+2,r.Width-12,mid-10),r.Width<117?12:14,white,true);
        double cap=(id=="cpu"||id=="gpu"||id=="fan")?100:(id=="ram"||id=="vram")?Read42(id+"Max"):0;
        if(cap>0&&Read42(id)>=0){
            using(var bar=new SolidBrush(A(48,shade)))
            using(var active=new SolidBrush(shade)){
                int w=r.Width-30;
                canvas.FillRectangle(bar,15,r.Height-9,w,2);
                canvas.FillRectangle(active,15,r.Height-9,(float)(w*Math.Min(1,Read42(id)/cap)),2);
            }
        }
    }
}
