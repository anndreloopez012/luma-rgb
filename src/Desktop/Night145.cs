using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Globalization;
using Microsoft.Win32;
using NAudio.CoreAudioApi;

partial class Luz {
    // Night is a temporary ceiling, never a rewrite of the user's gaming profiles.
    internal sealed class NightPlan145 {
        public int mode,from=22,to=7,rgb=15,sound=25,panel=35;
        internal bool Active(int hour){
            return mode==1||mode==2&&(from<to?hour>=from&&hour<to:hour>=from||hour<to);
        }
        internal string Encode(){return String.Join(",",new[]{mode,from,to,rgb,sound,panel});}
        internal static NightPlan145 Read(string text){
            var parts=(text??"").Split(',');
            int[] n=new int[6];
            if(parts.Length!=6)return new NightPlan145();
            for(int i=0;i<6;i++)
                if(!Int32.TryParse(parts[i],NumberStyles.None,CultureInfo.InvariantCulture,out n[i])||
                   n[i]>(i==0?2:i<3?23:100)||i>=3&&n[i]<5)return new NightPlan145();
            if(n[1]==n[2])return new NightPlan145();
            return new NightPlan145{mode=n[0],from=n[1],to=n[2],rgb=n[3],sound=n[4],panel=n[5]};
        }
    }
    NightPlan145 plan145=new NightPlan145();
    volatile bool night145;
    volatile int cap145=100;
    long nextNight145;
    string output145="",display145="";
    float volumeBefore145,volumeAfter145;
    int screenBefore145,screenAfter145;
    static bool RestoreNight145(string before,string now,double applied,double reading){
        return !String.IsNullOrEmpty(before)&&before==now&&Math.Abs(reading-applied)<.0001;
    }
    void ApplyNight145(bool enable){
        night145=enable;
        cap145=enable?plan145.rgb:100;
        try{
            using(var devices=new MMDeviceEnumerator())
            using(var speaker=devices.GetDefaultAudioEndpoint(DataFlow.Render,Role.Multimedia)){
                var volume=speaker.AudioEndpointVolume;
                float value=volume.MasterVolumeLevelScalar;
                if(enable){
                    // Editing an active limit must not restore the louder daytime level even for a frame.
                    if(!RestoreNight145(output145,speaker.ID,volumeAfter145,value))volumeBefore145=value;
                    float target=Math.Min(volumeBefore145,plan145.sound/100f);
                    if(Math.Abs(value-target)>.0001)volume.MasterVolumeLevelScalar=target;
                    volumeAfter145=volume.MasterVolumeLevelScalar;
                    output145=speaker.ID;
                }else if(!enable&&RestoreNight145(output145,speaker.ID,volumeAfter145,value)){
                    volume.MasterVolumeLevelScalar=volumeBefore145;
                }
            }
        }catch{ /* HDMI and Bluetooth endpoints can disappear between calls. */ }
        try{
            string id=Screen.PrimaryScreen.DeviceName;
            int reading=MonitorLevel(-1);
            if(enable&&reading>=0){
                if(!RestoreNight145(display145,id,screenAfter145,reading))screenBefore145=reading;
                int target=Math.Min(screenBefore145,plan145.panel);
                display145="";
                if(reading==target||MonitorLevel(target)>=0){
                    screenAfter145=MonitorLevel(-1);
                    if(screenAfter145>=0)display145=id;
                }
            }else if(!enable&&RestoreNight145(display145,id,screenAfter145,reading))MonitorLevel(screenBefore145);
        }catch{ /* No DDC/CI on this display. */ }
        if(!enable)output145=display145="";
        wake.Set();
    }
    void LoadNight145(){
        try{plan145=NightPlan145.Read(Registry.GetValue(@"HKEY_CURRENT_USER\"+key,"Night145","") as string);}catch{}
    }
    void TickNight145(){
        long now=rhythm.ElapsedMilliseconds;
        if(now<nextNight145)return;
        nextNight145=now+15000;
        bool activeNow=plan145.Active(DateTime.Now.Hour);
        if(night145!=activeNow)ApplyNight145(activeNow);
    }
    int NightCap145(int raw){return Math.Min(raw,cap145);}
    async void OpenNight145(){
        if(!Start57(147))return;
        using(var page=NightView145()){
            if(standalone57)page.ShowDialog(this);else await Page57(page,147);
        }
    }
    Form NightView145(){
        var view=new StudioForm117{Text="Luma · Modo noche"};
        var settings=NightPlan145.Read(plan145.Encode());
        var sea=Studio117.Sea;var lilac=Studio117.Violet;var dim=Studio117.Dim;
        var moon=C(0xffd9aa);
        string note=night145?"En uso · Se respetan los cambios manuales.":"Guarda para aplicar el horario en esta PC.";
        var modes=new StudioButton117[3];
        var edits=new StudioButton117[10];
        Action sync=()=>{
            for(int i=0;i<3;i++){
                bool chosen=settings.mode==i;
                modes[i].BackColor=chosen?Studio117.Tint(Studio117.Tile,lilac,40):Studio117.Tile;
                modes[i].ForeColor=chosen?Color.White:dim;
            }
            for(int i=0;i<4;i++)edits[i].Enabled=settings.mode==2;
            view.Invalidate();
        };
        new StudioButton117(view,"Volver",739,10,136,42,view.Close);
        for(int i=0;i<3;i++){
            int k=i;
            modes[i]=new StudioButton117(view,new[]{"Apagado","Siempre","Por horario"}[i],385+i*166,76,158,49,
                ()=>{settings.mode=k;note="Cambios sin guardar";sync();});
        }
        var names=new[]{"Desde","Hasta","Iluminación RGB","Volumen principal","Brillo de pantalla"};
        for(int i=0;i<5;i++)for(int j=0;j<2;j++){
            int row=i,step=j==1?1:-1;
            int x=i<2?387+i*251+j*185:696+j*124;
            int y=i<2?184:252+(i-2)*59;
            edits[i*2+j]=new StudioButton117(view,j==1?"+":"−",x,y,45,40,()=>{
                if(row<2){
                    int a=((row==0?settings.from:settings.to)+step+24)%24;
                    if(a==(row==0?settings.to:settings.from))a=(a+step+24)%24;
                    if(row==0)settings.from=a;else settings.to=a;
                }else{
                    int old=row==2?settings.rgb:row==3?settings.sound:settings.panel;
                    int n=Math.Max(5,Math.Min(100,old+5*step));
                    if(row==2)settings.rgb=n;else if(row==3)settings.sound=n;else settings.panel=n;
                }
                note="Cambios sin guardar";sync();
            }){AccessibleName=(j==1?"Aumentar ":"Reducir ")+names[i]};
        }
        new StudioButton117(view,"Guardar y aplicar",682,465,186,55,()=>{
            try{Registry.SetValue(@"HKEY_CURRENT_USER\"+key,"Night145",settings.Encode());}
            catch{note="No se guardó. Revisa los permisos.";sync();return;}
            plan145=NightPlan145.Read(settings.Encode());
            if(night145)ApplyNight145(plan145.Active(DateTime.Now.Hour));
            nextNight145=0;TickNight145();
            note=night145?(display145==""?"Activo · Pantalla sin control de brillo.":output145==""?"Activo · Sin salida de audio disponible.":"Activo · Se respetan cambios manuales."):settings.mode==2?"Horario guardado. Se activará automáticamente.":"Apagado · Se han retirado los límites de Luma.";
            sync();
        }){BackColor=Studio117.Tint(Studio117.Tile,sea,30)};
        view.Paint+=(sender,e)=>{
            var g=e.Graphics;
            Studio117.Heading(g,0xe708,"Modo noche",253,672);
            var sky=C(0x1c2444);
            Studio117.Plate(g,new Rectangle(5,75,355,449),sky,C(0x140f24),C(0x404268),23);
            var state=g.Save();g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            for(int i=0;i<52;i++){
                int x=22+i*139%316,y=94+i*i*7%138;
                using(var brush=new SolidBrush(A(60+i%5*30,Color.White)))g.FillEllipse(brush,x,y,i%3+1,i%3+1);
            }
            for(int i=6;i>=1;i--)using(var fill=new SolidBrush(A(9,moon)))g.FillEllipse(fill,136-i*8,137-i*8,88+i*16,88+i*16);
            using(var fill=new SolidBrush(moon))g.FillEllipse(fill,136,137,88,88);
            using(var mask=new SolidBrush(C(0x1e2241)))g.FillEllipse(mask,162,124,77,77);
            g.Restore(state);
            Ribbon56(g,30,250,306,52,lilac,sea,.67);
            Studio117.Text(g,new[]{"A tu ritmo","Luz tenue","Al caer la noche"}[settings.mode],new Rectangle(26,295,312,47),26,Color.White,true,true);
            Studio117.Text(g,"Se suavizan los efectos y se limita el brillo de las luces, la pantalla compatible y el volumen. Si ya están más bajos, se conservan.",new Rectangle(31,350,304,141),16,dim,false,false,true);
            for(int i=0;i<2;i++){
                int x=387+i*251;
                Studio117.Text(g,names[i],new Rectangle(x,137,230,37),14,dim,true,true);
                Studio117.Text(g,(i==0?settings.from:settings.to).ToString("00")+":00",new Rectangle(x+50,179,130,49),24,settings.mode==2?moon:dim,true,true);
            }
            for(int i=0;i<3;i++){
                int y=252+i*59,value=i==0?settings.rgb:i==1?settings.sound:settings.panel;
                Studio117.Text(g,names[i+2],new Rectangle(388,y-5,290,30),16,Color.White,true);
                Studio117.Plate(g,new Rectangle(389,y+30,282,8),sky,sky,sky,4);
                Studio117.Plate(g,new Rectangle(389,y+30,282*value/100,8),lilac,sea,sea,4);
                Studio117.Text(g,value+" %",new Rectangle(741,y,79,40),16,sea,true,true);
            }
            Studio117.Text(g,note,new Rectangle(388,453,275,73),14,dim,false,false,true);
        };
        sync();return view;
    }
}
