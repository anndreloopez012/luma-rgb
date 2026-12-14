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
        {"scene","Modo RGB"},{"baseColor","Color base"},{"brightness","Brillo"},{"leds","LED activos"},
        {"ramFree","RAM libre"},{"vramFree","VRAM libre"},{"frameMs","Cuadro medio"},{"stability","1 % low / FPS"},
        {"networkTotal","Subida + bajada"},{"micStatus","Micrófono"},{"soundStatus","Audio"},
        {"sleepLeft","Apagado en"},{"cpuPower","Potencia CPU"},{"padsConnected","Mandos"},{"padMode","Modo mando"}
    };
}

partial class Luz
{
    static string DefaultAction102(string id){
        if(id=="micStatus")return "mic";
        if(id=="soundStatus")return "silent";
        if(id=="sleepLeft")return "tools";
        return Group57(id)==4?"lights":"monitor";
    }
    long animatedStamp102=-1;
    readonly System.Diagnostics.Stopwatch transition102=new System.Diagnostics.Stopwatch();
    bool StartWidgetMotion102(){
        if(stale60||stamp60<=0||stamp60==animatedStamp102||
            !SystemInformation.IsMenuAnimationEnabled||SystemInformation.HighContrast)return false;
        animatedStamp102=stamp60;transition102.Restart();return true;
    }
    double Progress102(){
        if(!transition102.IsRunning)return 1;
        double left=1-transition102.ElapsedMilliseconds/285.0;
        return left<=0?1:1-left*left*left;
    }
    static readonly Dictionary<string,string> Units57=new Dictionary<string,string>{
        {"cpu"," %"},{"gpu"," %"},{"ram"," GB"},{"vram"," GB"},{"fps",""},{"low",""},
        {"gpuTemp"," °C"},{"cpuTemp"," °C"},{"watts"," W"},{"fan"," %"},{"down"," Mbps"},{"up"," Mbps"},{"time",""},{"pump"," RPM"},{"rpm"," RPM"},{"download"," %"},
        {"ramFree"," GB"},{"vramFree"," GB"},{"frameMs"," ms"},{"stability"," %"},{"networkTotal"," Mbps"},{"cpuPower"," W"},{"padsConnected",""}
    };
    void Readout57(Graphics canvas,Rectangle r,HubServer.PadKey item,Color shade){
        string action;
        if(!HubServer.Commands.TryGetValue(item.id,out action)){
            var app=library.FirstOrDefault(x=>"app"+x.id==item.id);
            action=app==null?"Abrir juego":app.name;
        }
        if(item.id=="mic"&&Mic60>=0&&!stale60)action=Mic60==1?"Activar mic.":"Silenciar mic.";
        if(item.id=="silent"&&Sound60>=0&&!stale60)action=Sound60==1?"Activar audio":"Silenciar";
        if(item.id=="toggle")action=enabled?"Apagar luz":"Encender luz";
        if(!string.IsNullOrEmpty(item.folder))action=item.folder=="home"?"General":item.folder;
        if(item.steps!=null&&item.steps.Length>0&&string.IsNullOrEmpty(item.folder))action+=" +"+item.steps.Length;
        int footer=r.Height<80?16:22;
        Title54(canvas,"↗  "+action,new Rectangle(6,r.Height-footer-4,r.Width-12,footer),r.Width<120?10:12,lav,true);
        r.Height-=footer+2;
        var id=item.metric;
        string reading=Reading57(id);
        if(string.IsNullOrWhiteSpace(reading))reading="—";
        int mid=r.Height/2;
        bool data=!stale60&&reading!="—"&&history57.ContainsKey(id)&&history57[id].Count>=2;
        int w=r.Width,h=r.Height;
        if((item.wide>1||item.tall>1)&&w>=175&&h>=85){
            bool tall=h>=137;
            int size=Math.Min(w/4,Math.Min(tall?90:54,h/2));
            int space=w-size-43;
            int baseline=tall?(int)(h*.55):h-12;
            WidgetArt57(canvas,w-size-17,(baseline-size)/2+5,size,id,shade,1);
            Title54(canvas,item.title,new Rectangle(17,9,space,Math.Max(22,baseline/3)),16,white);
            Title54(canvas,reading,new Rectangle(15,9+baseline/3,space,baseline*2/3-5),tall?40:25,shade);
            if(tall){
                if(data)Plot57(canvas,id,new Rectangle(19,baseline+4,w-38,Math.Max(10,h-baseline-14)),shade);
                else{
                    double v=Fraction57(id);
                    if(v>=0)using(var b=new SolidBrush(shade))using(var track=new SolidBrush(A(42,shade))){
                        canvas.FillRectangle(track,18,baseline+8,w-36,5);
                        canvas.FillRectangle(b,18,baseline+8,(float)((w-36)*v),5);
                    }else if(Group57(id)==4)using(var rgb=new SolidBrush(C(normal)))canvas.FillRectangle(rgb,18,baseline+8,w-36,6);
                }

            }else if(data)Plot57(canvas,id,new Rectangle(17,h-16,w-35,7),shade);
            return;
        }
        if(h>=145){
            WidgetArt57(canvas,(w-46)/2,12,46,id,shade,1);
            Title54(canvas,reading,new Rectangle(7,61,w-14,32),21,shade,true);
            Title54(canvas,item.title,new Rectangle(6,94,w-12,h-120),13,white,true);
            if(data)Plot57(canvas,id,new Rectangle(12,h-25,w-24,14),shade);
            return;
        }
        if(w>142&&h>=65){
            if(data&&Fraction57(id)<0)Plot57(canvas,id,new Rectangle(13,mid-11,38,22),shade);
            else WidgetArt57(canvas,11,mid-22,44,id,shade,1);
            Title54(canvas,reading,new Rectangle(57,7,r.Width-63,mid-4),22,shade,true);
            Title54(canvas,item.title,new Rectangle(54,mid+2,r.Width-59,mid-8),13,white,true);
            return;
        }
        Title54(canvas,reading,new Rectangle(5,4,r.Width-10,mid),Math.Min(mid-5,25),shade,true);
        Title54(canvas,item.title,new Rectangle(6,mid+2,r.Width-12,Math.Max(14,mid-7)),r.Width<117?12:14,white,true);
        double fraction=Fraction57(id);
        if(r.Height>=66&&fraction>=0){
            using(var bar=new SolidBrush(A(48,shade)))
            using(var active=new SolidBrush(shade)){
                w=r.Width-30;
                canvas.FillRectangle(bar,15,r.Height-9,w,2);
                canvas.FillRectangle(active,15,r.Height-9,(float)(w*fraction),2);
            }
        }
    }
}
