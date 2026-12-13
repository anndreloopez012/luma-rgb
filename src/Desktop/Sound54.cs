using System;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;
using NAudio.CoreAudioApi;

partial class Luz
{
    static string MainAudio54(MMDeviceEnumerator audio,DataFlow flow){
        try{using(var dev=audio.GetDefaultAudioEndpoint(flow,Role.Multimedia))return dev.ID;}catch{return "";}
    }
    internal static string Kind54(string name,bool capture){
        string s=Model54(name);
        if(s.Contains("STEAM STREAMING")||s.Contains("VIRTUAL")||s.Contains("SONAR")||s.Contains("VOICE MEETER")||s.Contains("VOICEMEETER")||s.Contains("CABLE INPUT")||s.Contains("CABLE OUTPUT"))return "Virtual";
        if(capture)return "Micrófono";
        if(s.Contains("NVIDIA")||s.Contains("HDMI")||s.Contains("DISPLAY AUDIO"))return "Pantalla";
        if(s.Contains("HEAD")||s.Contains("AURIC")||s.Contains("AUDÍF")||s.Contains("AUDIF")||s.Contains("EARBUD")||s.Contains("EARPHON"))return "Auriculares";
        return "Altavoces";
    }
    static void Fill54(Graphics g,int x,int y,int w,int h,int r,Color a,Color b,Color edge){
        using(var path=Round(x,y,w,h,r))
        using(var gradient=new LinearGradientBrush(new Point(x-2,y-2),new Point(x+w+2,y+h+2),a,b))
        using(var pen=new Pen(edge,1.3f)){g.FillPath(gradient,path);g.DrawPath(pen,path);}
    }
    static void Artwork54(Graphics g,bool mic,Color tone,string kind,bool projector){
        g.SmoothingMode=SmoothingMode.AntiAlias;
        var save=g.Save();g.TranslateTransform(98,89);
        using(var aura=new GraphicsPath()){
            aura.AddEllipse(-95,-92,190,184);
            using(var glow=new PathGradientBrush(aura){CenterColor=A(95,tone),SurroundColors=new[]{A(0,tone)}})g.FillPath(glow,aura);
        }
        for(int k=0;k<3;k++)using(var p=new Pen(A(22+k*8,tone),1)){
            p.DashPattern=new float[]{1,4};
            g.DrawEllipse(p,-91+k*7,-91+k*7,182-k*14,182-k*14);
        }
        for(int i=-22;i<=22;i++){
            int h=3+(int)(Math.Pow(Math.Sin(i*.57),2)*16+5*Math.Cos(i*.21));
            using(var p=new Pen(A(96,tone),1.6f))g.DrawLine(p,i*4,-h+9,i*4,h+9);
        }
        g.RotateTransform(mic?14:kind=="Pantalla"?-7:-13);
        Color dark=C(0x0a1022),rim=C(0xaebae0);
        if(kind=="Pantalla"&&projector){
            using(var beam=new LinearGradientBrush(new Point(10,27),new Point(95,-78),A(115,tone),A(0,tone)))
                {beam.WrapMode=WrapMode.TileFlipXY;g.FillPolygon(beam,new[]{new Point(18,1),new Point(78,-75),new Point(88,-15),new Point(32,29)});}
            Fill54(g,-67,-38,134,84,18,C(0xe1e9fa),C(0x657295),rim);
            Fill54(g,-69,-19,138,68,14,C(0x677994),dark,rim);
            Fill54(g,-62,-12,124,54,11,C(0x252e4c),dark,dark);
            for(int i=0;i<8;i++)Fill54(g,-55+i*7,-2,4,33,2,C(0x647795),C(0x27324d),dark);
            foreach(int size in new[]{53,44,35,23}){
                Fill54(g,30-size/2,14-size/2,size,size,size/2,size==23?tone:C(0x475775),dark,size==35?tone:rim);
            }
            g.FillEllipse(Brushes.White,26,7,6,6);
            using(var dot=new SolidBrush(tone))g.FillEllipse(dot,-47,-31,7,5);
        }else if(kind=="Pantalla"){
            Fill54(g,-9,28,18,32,4,rim,dark,dark);
            Fill54(g,-36,53,72,7,3,rim,dark,rim);
            Fill54(g,-76,-53,152,94,9,C(0x5a7298),dark,rim);
            Fill54(g,-70,-47,140,79,5,C(0x2c3859),dark,tone);
            for(int i=-13;i<=13;i++){
                int h=4+(int)(18*Math.Pow(Math.Cos(i*.47),2));
                using(var p=new Pen(tone,2))g.DrawLine(p,i*4,-6-h,i*4,-6+h);
            }
        }else if(kind=="Altavoces"){
            foreach(int x in new[]{-33,33}){
                Fill54(g,x-29,-54,58,108,12,rim,C(0x414770),rim);
                Fill54(g,x-26,-51,52,101,10,C(0x3e4c75),dark,dark);
                using(var edge=new Pen(tone,2)){
                    g.DrawEllipse(edge,x-9,-39,18,18);
                    g.DrawEllipse(edge,x-21,-6,42,42);
                    g.DrawEllipse(edge,x-7,8,14,14);
                    g.DrawLine(edge,x-4,42,x+4,42);
                }
                using(var inner=new Pen(A(100,tone),3))g.DrawEllipse(inner,x-16,-1,32,32);
            }
        }else if(mic){
            Fill54(g,-5,19,10,48,5,rim,dark,dark);
            Fill54(g,-31,61,62,8,4,rim,dark,dark);
            using(var arc=new Pen(dark,9))g.DrawArc(arc,-38,-50,76,89,0,180);
            using(var arc=new Pen(tone,3))g.DrawArc(arc,-38,-50,76,89,0,180);
            Fill54(g,-29,-67,58,92,28,C(0xbec4eb),dark,rim);
            Fill54(g,-24,-62,48,60,22,C(0x515b83),dark,dark);
            for(int i=-4;i<=4;i++){
                int dx=20-Math.Abs(i)*2;
                using(var pen=new Pen(A(135,tone),2))g.DrawLine(pen,-dx,-32+5*i,dx,-32+5*i);
            }
            using(var p=new SolidBrush(tone))g.FillEllipse(p,-4,7,8,8);
        }else{
            using(var p=new Pen(dark,20))g.DrawArc(p,-57,-66,114,142,157,226);
            using(var b=new LinearGradientBrush(new Point(-65,-40),new Point(65,-5),rim,C(0x272a47)))
            using(var p=new Pen(b,12))g.DrawArc(p,-58,-68,116,142,160,220);
            using(var p=new Pen(tone,2))g.DrawArc(p,-64,-74,128,148,172,196);
            using(var p=new Pen(C(0x393953),6))g.DrawArc(p,-49,-56,98,110,211,117);
            foreach(int sign in new[]{-1,1}){
                var t=g.Save();g.TranslateTransform(51*sign,30);g.RotateTransform(12*sign);
                Fill54(g,-16,-45,32,78,15,C(0x373f67),dark,dark);
                Fill54(g,-21,-28,42,69,20,C(0x52587e),dark,dark);
                Fill54(g,-18+sign*6,-29,36,66,17,rim,C(0x171a38),rim);
                Fill54(g,-15+sign*7,-26,30,60,15,C(0x363554),dark,tone);
                using(var p=new Pen(tone,3))g.DrawArc(p,sign*7-7,-5,14,16,35,283);
                g.Restore(t);
            }
        }
        g.Restore(save);
    }
    static string[] AudioNames54(string name){
        int split=name.IndexOf(" (",StringComparison.Ordinal);
        if(split>0&&name.EndsWith(")"))return new[]{name.Substring(split+2,name.Length-split-3),name.Substring(0,split)};
        return new[]{name,""};
    }
    static Action Sound51(Panel body,bool capture)
    {
        var audio=new MMDeviceEnumerator();
        var flow=capture?DataFlow.Capture:DataFlow.Render;
        var handles=new List<MMDevice>();
        var ticks=new List<Action>();
        var timer=new Timer{Interval=145};
        Action cleanup=()=>{timer.Stop();timer.Dispose();foreach(var d in handles)d.Dispose();audio.Dispose();};
        int y=0;
        try{
            string main=MainAudio54(audio,flow);
            handles.AddRange(audio.EnumerateAudioEndPoints(flow,DeviceState.Active));
            bool secondary=false;
            foreach(var d in handles.GroupBy(v=>v.ID).Select(a=>a.First()).OrderByDescending(v=>v.ID==main).ThenBy(v=>Kind54(v.FriendlyName,capture)=="Virtual")){
                var dev=d;
                bool primary=dev.ID==main;
                string kind=Kind54(dev.FriendlyName,capture);
                Color tone=primary?(capture?C(0xffa1c8):C(0x73efe1)):kind=="Virtual"?C(0xb29aff):C(0x82bcff);
                if(!primary&&!secondary){
                    secondary=true;
                    Text54(body,main==""?"DISPOSITIVOS DISPONIBLES":capture?"OTRAS ENTRADAS":"OTRAS SALIDAS",10,y+3,520,12,true,C(0xb9bfdc));y+=34;
                }
                string[] parts=AudioNames54(dev.FriendlyName);
                if(kind=="Pantalla"&&parts[1]!="")Array.Reverse(parts);
                bool projector=Model54(dev.FriendlyName).Contains("EPSON PJ");
                if(projector)kind="Proyector";
                bool compact=!primary&&body.Height<=610;
                int x=primary?207:compact?18:68,w=primary?384:compact?225:370,font=primary?23:compact?14:16;
                int head=Height54(parts[0],w,font,true);
                string note=kind+(parts[1].Length>0&&parts[1]!=kind?"   /   "+parts[1]:"");
                int line=Height54(note,w,13,false);
                int extra=Math.Max(0,head+line-(primary?58:compact?57:47));
                int h=(primary?246:compact?79:117)+extra;
                var card=Tile54(body,y,h,tone);
                y+=h+(compact?7:12);
                if(primary){
                    var art=new Canvas54{Bounds=new Rectangle(8,12,196,185)};
                    art.BackColor=Color.Transparent;
                    art.Paint+=(s,e)=>Artwork54(e.Graphics,capture,tone,projector?"Pantalla":kind,projector);
                    card.Controls.Add(art);
                    Text54(card,capture?"ENTRADA PREDETERMINADA":"SALIDA PREDETERMINADA",x,15,w,11,true,tone);
                }else if(!compact)Mark53(card,kind=="Virtual"?0xe968:(kind=="Pantalla"||projector)?0xe7f4:capture?0xe720:0xe7f6,16);
                Text54(card,parts[0],x,primary?39:10,w,font,true,Color.White);
                Text54(card,note,x,(primary?40:11)+head,w,13,false,C(0xc6cce3));
                try{
                    var v=dev.AudioEndpointVolume;
                    int fy=compact?(h-36)/2:(primary?104:62)+extra;
                    var fader=Fader(card,dev.FriendlyName,primary?x:compact?250:20,fy,primary?384:compact?215:570,(int)Math.Round(100*v.MasterVolumeLevelScalar),tone,n=>v.MasterVolumeLevelScalar=n/100f);
                    var toggle=Btn51(card,"Silenciar",primary?463:compact?480:460,primary?152+extra:compact?(h-38)/2:14,compact?119:134,38,()=>v.Mute=!v.Mute);
                    toggle.AccessibleName="Silenciar o activar "+dev.FriendlyName;
                    var peak=new Canvas54{Bounds=primary?new Rectangle(x,155+extra,179,30):compact?new Rectangle(257,h-17,151,5):new Rectangle(25,102+extra,564,6),BackColor=Color.Transparent};
                    card.Controls.Add(peak);
                    var meterText=primary?Label51(card,"",x+182,154+extra,70,30,13,true):null;
                    var steps100=new List<Button>();
                    if(primary){
                        meterText.TextAlign=ContentAlignment.MiddleCenter;meterText.BackColor=Color.Transparent;meterText.ForeColor=tone;
                        foreach(int option in new[]{-5,20,40,60,5}){
                            int step=option;
                            string label=step==-5?"−5":step==5?"+5":step+" %";
                            var b=Btn51(card,label,x+78*steps100.Count,198+extra,72,35,()=>{
                                try{
                                    int original=(int)Math.Round(v.MasterVolumeLevelScalar*100);
                                    int target=Math.Abs(step)==5?Math.Min(100,Math.Max(0,original+step)):step;
                                    v.MasterVolumeLevelScalar=target/100f;fader.Level=target;
                                }catch{fader.Enabled=false;}
                            });
                            b.AccessibleName=(capture?"Nivel del micrófono ":"Volumen de salida ")+label;
                            steps100.Add(b);
                        }
                    }
                    float level=0;
                    peak.Paint+=(s,e)=>{
                        int steps=primary?29:compact?26:71;
                        for(int i=0;i<steps;i++){
                            int height=primary?4+(int)(18*Math.Abs(Math.Sin(.43*i)*Math.Cos(i*.15))):4;
                            using(var b=new SolidBrush(i<level*steps?tone:C(0x404963)))e.Graphics.FillRectangle(b,i*peak.Width/steps,(peak.Height-height)/2,primary||compact?4:6,height);
                        }
                    };
                    Action update=()=>{
                        try{
                            bool mute=v.Mute;
                            toggle.Text=mute?"Activar":"Silenciar";
                            toggle.BackColor=mute?C(0x853e60):C(0x373c58);
                            if(!fader.Capture)fader.Level=(int)Math.Round(100*v.MasterVolumeLevelScalar);
                            float next=0;
                            bool signal=true;
                            try{next=mute?0:dev.AudioMeterInformation.MasterPeakValue;}catch{signal=false;}
                            if(primary){
                                string state=mute?"Silencio":signal?"Pico "+(int)Math.Round(next*100)+"%":"Sin dato";
                                if(meterText.Text!=state)meterText.Text=state;
                                for(int i=0;i<steps100.Count;i++){
                                    var step=steps100[i];
                                    step.Enabled=i==0?fader.Level>0:i==4?fader.Level<100:true;
                                    step.BackColor=i>=1&&i<=3&&fader.Level==i*20?C(0x5946a4):C(0x303550);
                                }
                            }
                            if(Math.Abs(level-next)>.003||next==0&&level!=0){level=next;peak.Invalidate();}
                        }catch{toggle.Enabled=fader.Enabled=false;toggle.Text="Sin conexión";foreach(var b in steps100)b.Enabled=false;if(meterText!=null)meterText.Text="—";}
                    };
                    ticks.Add(update);update();
                }catch{Text54(card,"Volumen no disponible",x,h-45,w,14,false,C(0xffc09c));}
            }
        }catch{Text54(body,"No se pudo leer el audio de Windows. Pulsa Actualizar.",12,y,566,14,false,Color.White);y+=50;}
        if(y==0)Text54(body,capture?"Conecta un micrófono y pulsa Actualizar.":"Conecta unos altavoces o audífonos y pulsa Actualizar.",10,30,574,15,true,Color.White);
        timer.Tick+=(o,e)=>{if(body.Visible&&body.Enabled)foreach(var update in ticks)update();};timer.Start();
        return cleanup;
    }
}
