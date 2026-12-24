using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;

partial class Luz {
    // Reject a stick being moved or held away from the centre. A two-point
    // margin covers integer rounding and small variations in the SDL report.
    internal static int RestZone68(int x,int y){
        if(Math.Abs((long)x)>20||Math.Abs((long)y)>20)return -1;
        double r=Math.Sqrt(x*x+y*y);
        return r>20?-1:(int)Math.Ceiling(r)+2;
    }
    sealed partial class PadPage61 {
        internal static void RefreshLook62(){
            purple=C(Accent62);sea=C(Second62);dark=C(Background62);
        }
        internal void Connect62(Luz host){
            var verify=ActionKey("verify81","Jugadores",0xe716,247,161,async ()=>{
                using(var page=new Lobby152(host)){
                    await Detail57(page,this);
                    if(!IsDisposed)ReadStatus();
                }
            });
            tips.SetToolTip(verify,"Sala de jugadores · Identifica, ordena y prueba cada mando.");
            var k=Key61("tuning","Ajustes del mando",344,12,159,44,async ()=>{
                using(var view=new Tune62(host,game)){
                    await Detail57(view,this);
                    if(!IsDisposed){SetProfile(game);ReadStatus();}
                }
            },(g,hot,on)=>{
                Tile(g,0,0,158,43,12,hot?0x433969:0x1e2134,0x393d57);
                Glyph(g,0xe9e9,7,2,30,38,18,sea);
                Copy(g,"Sensibilidad",35,0,117,43,15,text,true);
            });
            tips.SetToolTip(k,"Dispositivo, palancas, gatillos, vibración y giroscopio");
            string last=host.Id62;
            pulse.Interval=480;pulse.Tick+=delegate{
                if(!Visible||(!ContainsFocus&&!LogicalPad156(this)))return;
                var id=host.Id62;
                if(id!=last){last=id;SetProfile(game);}
            };
        }
    }
    sealed class Tune62:Board62 {
        readonly Luz owner;
        readonly string game;
        readonly Timer poll=new Timer{Interval=70};
        readonly List<Control> body=new List<Control>();
        Tuning62 model;
        LivePad62 pad;
        string device="",source="";
        int tab,side;
        long awaiting;
        long idleAt68,lastIdle68;
        int idleSamples68,idleZone68;
        bool centering,changed,inherit;
        readonly Button select,save;
        static readonly string[] tabs={"Palancas","Gatillos","Movimiento","Vibración"};
        public Tune62(Luz host,string profile){
            owner=host;game=profile;Text="Luma · Ajustes del mando";
            Chip("‹  Botones",2,10,107,43,Close);
            select=Key("Elegir dispositivo",504,1,377,62,SwitchDevice,(g,hot,enabled)=>{
                Box62(g,0,0,376,61,14,hot?Edge:Surface,hot?Accent62:Edge);
                Label62(g,owner.Prefs62.selected==""?"DISPOSITIVO   /   AUTO":"DISPOSITIVO   /   "+device.Substring(0,Math.Min(6,device.Length)).ToUpperInvariant(),15,5,286,21,11,Ink);
                Label62(g,pad==null?"Sin conexión":pad.name,15,22,303,33,16,White);
                Label62(g,"⌄",325,3,43,47,23,Sea,true);
            });
            for(int i=0;i<4;i++){int n=i;Chip(tabs[n],3+221*n,79,214,42,()=>{tab=n;side=0;Build();},()=>tab==n);}
            Chip("Restablecer",526,484,153,44,Reset);
            save=Chip("Guardar perfil",689,484,192,44,SaveTune,()=>CanSave());
            FormClosing+=delegate(object sender,FormClosingEventArgs e){if(changed&&DialogResult.None==DialogResult&&!Discard())e.Cancel=true;};
            poll.Tick+=delegate{UpdateLive();};Shown+=delegate{poll.Start();};
            LoadDevice();
        }
        bool Discard(){
            return !changed||MessageBox.Show(this,"¿Descartar los ajustes sin guardar?","Luma",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
        }
        protected override void Dispose(bool disposing){if(disposing)poll.Dispose();base.Dispose(disposing);}
        string Storage {get{return Key62(device,game);}}
        bool CanSave(){return idleAt68==0&&pad!=null&&device!=""&&model!=null&&model.Valid()&&changed;}
        void SwitchDevice(){
            var menu=new ContextMenuStrip{ShowImageMargin=false,BackColor=C(Surface),ForeColor=White,Font=new Font("Segoe UI",11)};
            Action<string,string> add=(id,name)=>{
                menu.Items.Add((owner.Prefs62.selected==id?"✓   ":"     ")+name.Replace("&","&&"),null,delegate{
                    if(!Discard())return;
                    try{
                        owner.Prefs62.selected=id;owner.Store62(false);LoadDevice();
                    }catch{feedback="No se pudo cambiar de mando.";}
                });
            };
            add("","Selección automática");
            foreach(var p in owner.GetPads62().pads)add(p.id,p.name+"   ·   "+p.id.Substring(0,6).ToUpperInvariant());
            owner.popup153=menu;
            menu.Closed+=delegate{if(owner.popup153==menu)owner.popup153=null;if(!IsDisposed&&IsHandleCreated)BeginInvoke((Action)delegate{menu.Dispose();});else menu.Dispose();};
            menu.Show(select,new Point(0,select.Height));
        }
        void LoadDevice(){
            device=owner.Id62;pad=owner.CurrentPad62;
            model=Resolve62(owner.Prefs62,device,owner.Reference158(game),pad);source=owner.Prefs62.tuning.ContainsKey(Storage)?"Perfil propio":game==""?"Ajustes de fábrica":"Hereda de General";
            changed=inherit=false;awaiting=0;feedback="";side=0;Build();select.Invalidate();
        }
        void Reset(){
            if(pad==null)return;
            model=game==""?Initial62(pad):Resolve62(owner.Prefs62,device,"",pad);
            inherit=changed=true;feedback=game==""?"Valores de fábrica · pulsa Guardar perfil":"Heredar General · pulsa Guardar perfil";Build();
        }
        void SaveTune(){
            if(!CanSave()||owner.Id62!=device||owner.CurrentPad62==null){feedback="Comprueba el mando seleccionado.";return;}
            owner.ClaimPad158(game);
            if(inherit)owner.Prefs62.tuning.Remove(Storage);else owner.Prefs62.tuning[Storage]=model.Copy();
            owner.Store62(false);changed=inherit=false;
            source=owner.Prefs62.tuning.ContainsKey(Storage)?"Perfil propio":game==""?"Ajustes de fábrica":"Hereda de General";
            feedback="Guardado · "+(game==""?"General":owner.GameLabel68(game));
            save.Enabled=false;
        }
        void Rest68(){
            if(pad==null)return;
            if(idleAt68!=0){idleAt68=0;feedback="Medición cancelada";save.Enabled=CanSave();Invalidate(true);return;}
            idleAt68=DateTime.UtcNow.Ticks;lastIdle68=0;idleSamples68=idleZone68=0;
            save.Enabled=false;feedback="Suelta la palanca durante dos segundos.";Invalidate(true);
        }
        void ReadRest68(Pads62 data){
            if(idleAt68==0||pad==null)return;
            long elapsed=DateTime.UtcNow.Ticks-idleAt68;
            if(elapsed<0||elapsed>TimeSpan.TicksPerSecond*5){
                feedback="Sin muestras recientes. Vuelve a medir.";idleAt68=0;
            }else if(elapsed>TimeSpan.TicksPerSecond/2&&data.sample68>lastIdle68&&data.sample68>=idleAt68){
                lastIdle68=data.sample68;
                int zone=side==0?RestZone68(pad.lx,pad.ly):RestZone68(pad.rx,pad.ry);
                if(zone<0){idleAt68=0;feedback="Se detectó movimiento. Repite con la palanca en reposo.";}
                else{
                    idleZone68=Math.Max(zone,idleZone68);
                    idleSamples68++;
                    if(elapsed>=2*TimeSpan.TicksPerSecond&&idleSamples68>=4){
                        idleAt68=0;
                        if(side==0)model.deadL=idleZone68;else model.deadR=idleZone68;
                        Dirty();feedback="Zona sugerida · "+idleZone68+" %   /   Guarda para aplicarla.";
                    }
                }
            }
            if(idleAt68==0){save.Enabled=CanSave();Invalidate(true);}
        }
        void UpdateLive(){
            string id=owner.Id62;
            if(id!=device&&!changed){LoadDevice();return;}
            var data=owner.GetPads62();
            var next=id==device?owner.CurrentPad62:null;
            bool reload=(pad==null)!=(next==null);pad=next;
            if(reload){Build();select.Invalidate();}
            ReadRest68(data);
            if(awaiting!=0){
                bool ack=(centering?data.center:data.test)==awaiting;
                if(ack||DateTime.UtcNow.Ticks-awaiting>65000000){
                    feedback=ack?((centering?data.centerOk:data.result)?(centering?"Giroscopio centrado":"Señal enviada. ¿Sentiste el pulso?"):"El dispositivo rechazó la prueba"):"El mando no respondió. Revisa la conexión.";
                    awaiting=0;Invalidate();
                }
            }
            if(pad!=null)Invalidate(new Rectangle(8,186,403,223));
        }
        void Dirty(){idleAt68=0;changed=true;inherit=false;feedback="← →   Ajustar     ·     Guarda para aplicar";save.Enabled=CanSave();Invalidate(true);}
        void Axis(string label,int y,int min,int max,Func<int> read,Action<int> write){
            const int w=388;
            Action<int> update=v=>{write(Math.Max(min,Math.Min(max,v)));Dirty();};
            var b=Key(label,464,y,w,83,()=>{},(g,hot,en)=>{
                Label62(g,label,0,0,284,34,16,White);
                Label62(g,read()+" %",302,0,85,34,18,Ink,true);
                float pos=10+366f*(read()-min)/(max-min);
                Box62(g,10,52,368,8,4,Edge,Edge);
                if(pos>17)Box62(g,10,52,pos-8,8,4,Second62,Second62);
                Dot62(g,pos,56,hot?11:9,White);Dot62(g,pos,56,5,Ink);
            });
            ((PadKey61)b).adjust158=step=>update(read()+step);
            Action<int> drag=x=>update((int)Math.Round(min+(max-min)*(x-10)/366.0));
            b.MouseDown+=(o,e)=>{if(e.Button==MouseButtons.Left){b.Capture=true;drag(e.X);}};
            b.MouseMove+=(o,e)=>{if(b.Capture&&e.Button==MouseButtons.Left)drag(e.X);};
            b.PreviewKeyDown+=(o,e)=>{if(e.KeyCode==Keys.Left||e.KeyCode==Keys.Right)e.IsInputKey=true;};
            b.KeyDown+=(o,e)=>{if(e.KeyCode==Keys.Left||e.KeyCode==Keys.Right){update(read()+(e.KeyCode==Keys.Left?-1:1));e.Handled=true;}};
            body.Add(b);
        }
        void Build(){
            if(idleAt68!=0){idleAt68=0;feedback="Medición cancelada";}
            foreach(var c in body){Controls.Remove(c);c.Dispose();}body.Clear();save.Enabled=CanSave();
            if(pad==null){Invalidate(true);return;}
            if(tab<2){
                bool left=tab==0?pad.leftStick:pad.lt,right=tab==0?pad.rightStick:pad.rt;
                if(!left&&right)side=1;if(!right&&left)side=0;
                if(left||right){
                    var b1=Chip(tab==0?"Izquierda":"LT  /  L2",463,159,190,41,()=>{side=0;Build();},()=>side==0);
                    var b2=Chip(tab==0?"Derecha":"RT  /  R2",661,159,190,41,()=>{side=1;Build();},()=>side==1);
                    body.Add(b1);body.Add(b2);b1.Enabled=left;b2.Enabled=right;
                    if(tab==0){
                        body.Add(Chip("Medir zona en reposo",34,402,355,42,Rest68,()=>idleAt68!=0));
                        Axis("Sensibilidad",223,25,200,()=>side==0?model.left:model.right,v=>{if(side==0)model.left=v;else model.right=v;});
                        Axis("Zona muerta",325,0,45,()=>side==0?model.deadL:model.deadR,v=>{if(side==0)model.deadL=v;else model.deadR=v;});
                    }else{
                        Axis("Inicio del recorrido",223,0,90,()=>side==0?model.triggerL:model.triggerR,v=>{
                            if(side==0){model.triggerL=v;model.maxL=Math.Max(model.maxL,v+10);}
                            else{model.triggerR=v;model.maxR=Math.Max(model.maxR,v+10);}
                        });
                        Axis("Pulsación completa",325,10,100,()=>side==0?model.maxL:model.maxR,v=>{
                            if(side==0){model.maxL=v;model.triggerL=Math.Min(model.triggerL,v-10);}
                            else{model.maxR=v;model.triggerR=Math.Min(model.triggerR,v-10);}
                        });
                    }
                }
            }else if(tab==2&&pad.gyro){
                body.Add(Chip("Apuntar con ZL / LT",464,156,387,43,()=>{model.useGyro=!model.useGyro;Dirty();},()=>model.useGyro));
                Axis("Sensibilidad de giro",210,0,200,()=>model.gyro,v=>model.gyro=v);
                body.Add(Chip("Invertir X",464,306,187,42,()=>{model.invertX=!model.invertX;Dirty();},()=>model.invertX));
                body.Add(Chip("Invertir Y",662,306,189,42,()=>{model.invertY=!model.invertY;Dirty();},()=>model.invertY));
                body.Add(Chip("Centrar · deja el mando quieto",464,362,387,43,()=>Pulse(true)));
            }else if(tab==3&&pad.rumble){
                Axis("Intensidad",203,0,100,()=>model.rumble,v=>model.rumble=v);
                body.Add(Chip("Probar un pulso",464,322,387,50,()=>Pulse(false)));
            }
            Invalidate(true);
        }
        void Pulse(bool center){
            if(awaiting!=0||pad==null||device!=owner.Id62)return;
            if(!center&&model.rumble==0){feedback="Sube la intensidad para probar.";return;}
            owner.SendPulse62(center,model.rumble);centering=center;
            awaiting=center?owner.center62:owner.test62;feedback=center?"No muevas el mando durante tres segundos…":"Probando vibración…";
        }
        static void Dial(Graphics g,int x,int y,int dead,int gain,int rawX,int rawY,bool hot){
            int r=73;Color ink=hot?Sea:Ink;
            Dot62(g,x,y,r,C(Background62));
            using(var pen=new Pen(A(103,ink),1.3f)){
                g.DrawEllipse(pen,x-r,y-r,r*2,r*2);g.DrawLine(pen,x-r,y,x+r,y);g.DrawLine(pen,x,y-r,x,y+r);
                for(int i=0;i<40;i++){var a=i*Math.PI/20;int d=i%5==0?7:3;
                    g.DrawLine(pen,x+(int)(Math.Cos(a)*(r-d)),y+(int)(Math.Sin(a)*(r-d)),x+(int)(Math.Cos(a)*r),y+(int)(Math.Sin(a)*r));}
            }
            Dot62(g,x,y,r*dead/100f,A(72,Ink));
            double mag=Math.Sqrt(rawX*rawX+rawY*rawY);
            double edge=mag>0?100*mag/Math.Max(Math.Abs(rawX),Math.Abs(rawY)):100;
            double scale=mag<=dead?0:Math.Min(1.0,(mag-dead)/(edge-dead)*gain/100)*edge/mag;
            float cx=x+(float)(rawX*scale*r/100),cy=y+(float)(rawY*scale*r/100);
            Dot62(g,x+rawX*r/100,y+rawY*r/100,4,White);
            Dot62(g,cx,cy,14,A(64,ink));Dot62(g,cx,cy,7,ink);
        }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            Label62(g,"Ajustes del mando",125,1,374,38,24,White);
            Label62(g,(game==""?"General":owner.GameLabel68(game))+"   ·   "+source,125,35,368,24,14,Ink);
            Box62(g,3,138,420,326,18,Surface,Edge);Box62(g,436,138,445,326,18,Surface,Edge);
            if(body.Count==0){
                Label62(g,pad==null?"Elige un mando conectado":"Función no disponible",16,227,393,63,22,White,true);
                Label62(g,pad==null?"Conéctalo por cable, receptor o Bluetooth.":"Este mando no informa esa capacidad.",19,289,386,48,15,Muted,true);
                Label62(g,pad==null?"Usa el selector superior.":"Prueba otro modo de conexión.",446,247,424,67,17,Ink,true);
            }else{
                Label62(g,"LECTURA EN DIRECTO",27,151,300,30,12,Sea);
                Dot62(g,390,166,4,Sea);
                if(tab==0){
                    if(pad.leftStick)Dial(g,115,281,model.deadL,model.left,pad.lx,pad.ly,side==0);
                    if(pad.rightStick)Dial(g,310,281,model.deadR,model.right,pad.rx,pad.ry,side==1);
                    Label62(g,"L    "+pad.lx+"   ·   "+pad.ly,23,364,183,30,15,White,true);
                    Label62(g,"R    "+pad.rx+"   ·   "+pad.ry,217,364,183,30,15,White,true);
                }else if(tab==1){
                    for(int i=0;i<2;i++){
                        int raw=i==0?pad.l:pad.r,low=i==0?model.triggerL:model.triggerR,high=i==0?model.maxL:model.maxR;
                        int value=Math.Max(0,Math.Min(100,(raw-low)*100/(high-low))),y=205+i*102;
                        Label62(g,(i==0?"LT":"RT")+"     "+raw+" %   →   "+value+" %",27,y,342,34,18,White);
                        Box62(g,29,y+42,365,20,10,Background62,Background62);
                        if(value>2)Box62(g,29,y+42,value*3.65f,20,8,i==side?Second62:Accent62,Surface);
                    }
                }else if(tab==2){
                    Dial(g,212,278,0,100,pad.gx,pad.gy,true);
                    Label62(g,"X  "+pad.gx+" °/s       Y  "+pad.gy+" °/s",14,361,399,35,15,White,true);
                }else{
                    using(var pen=new Pen(Sea,2.6f)){
                        var points=Enumerable.Range(0,360).Select(i=>new PointF(34+i,(float)(285+model.rumble*.72*Math.Sin(i*.21)*Math.Sin(i*Math.PI/359)))).ToArray();
                        g.DrawLines(pen,points);
                    }
                    Label62(g,"Intensidad elegida    "+model.rumble+" %",18,369,393,32,15,White,true);
                }
                if(tab!=0)Label62(g,new[]{"","Entrada física   →   salida ajustada","El centrado se aplica a esta conexión.","Pulso corto para localizar el mando."}[tab],14,412,396,35,14,Muted,true);
                Label62(g,new[]{"Los ajustes se aplican a Xbox o PS virtual.","Los gatillos digitales solo envían 0 o 100 %.","Actívalo en el perfil del juego para apuntar.","El juego debe enviar vibración al mando virtual."}[tab],449,412,419,35,13,Muted,true);
            }
            Label62(g,feedback!=""?feedback:pad==null?"Sin señal":pad.outputStatus=="fallback"?"Salida física por seguridad · revisa HidHide":owner.wide154!=null?"← →   Ajustar     ·     Guarda para aplicar al volver":pad.outputNeutral?"Salida en pausa · revisa Salida en Windows":pad.virtualOn?owner.Actual63()+" · salida virtual":"Salida física · los ajustes de ejes requieren emulación",5,480,508,51,14,Sea);
        }
    }
}
