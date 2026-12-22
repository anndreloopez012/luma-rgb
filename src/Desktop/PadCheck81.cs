using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

partial class Luz {
    sealed class PadCheck81:Board62 {
        readonly Luz owner;
        readonly List<PadEvidence81> players=new List<PadEvidence81>();
        readonly Stopwatch elapsed=Stopwatch.StartNew();
        readonly Timer refresh=new Timer{Interval=90};
        readonly Button previous,next,pulse,yes,no,retry,copy;
        PadEvidence81 selected;
        bool lease,steam;
        long copiedUntil;
        readonly string focusId;
        readonly RoomInput152 input=new RoomInput152();
        public PadCheck81(Luz owner,string initialId=""){
            this.owner=owner;
            focusId=initialId;
            Text="Luma · Prueba de mandos";
            Chip(initialId==""?"‹  Mando":"‹  Sala",3,10,99,43,Close);
            previous=Chip("‹  Anterior",602,10,131,43,()=>Cycle(-1));
            next=Chip("Siguiente  ›",743,10,137,43,()=>Cycle(1));
            retry=Chip("Repetir toque",20,396,175,44,()=>{
                if(selected!=null)selected.Reset(owner.GetPads62());
            });
            copy=Chip("Copiar resumen",205,396,184,44,CopyReport);
            pulse=Chip("Probar motores",448,305,167,43,RequestPulse);
            yes=Chip("Lo sentí",627,305,108,43,()=>Confirm(true),()=>selected!=null&&selected.vibration==3);
            no=Chip("No lo sentí",747,305,112,43,()=>Confirm(false),()=>selected!=null&&selected.vibration==4);
            refresh.Tick+=delegate{
                if(!Visible)return;
                Read(true);
                var frame=owner.GetPads62();
                var action=input.Step(frame.pads,TopLevelControl!=null&&GetForegroundWindow()==TopLevelControl.Handle);
                if(action==null)return;
                switch(action.button){
                    case 2:Close();break;
                    case 4:if(pulse.Enabled)RequestPulse();break;
                    case 8:if(retry.Enabled)retry.PerformClick();break;
                    case 256:Cycle(-1);break;
                    case 512:Cycle(1);break;
                    case 64:Confirm(true);break;
                    case 128:Confirm(false);break;
                }
            };
            // Inline pages are reparented by the main shell. VisibleChanged
            // handles both hosting modes, including navigation away and back.
            VisibleChanged+=delegate{
                if(Visible){Read(true);refresh.Start();}
                else{refresh.Stop();StopLease();}
            };
            Read(false);
        }
        void StopLease(){
            if(lease){lease=false;owner.ProbeLease81(null,0);}
        }
        protected override void Dispose(bool disposing){
            if(disposing){refresh.Dispose();StopLease();}
            base.Dispose(disposing);
        }
        void Cycle(int direction){
            if(players.Count==0)return;
            selected=players[(players.IndexOf(selected)+direction+players.Count)%players.Count];
            var snapshot=owner.GetPads62();
            if(!selected.complete)selected.Reset(snapshot);
            Read(true);
        }
        void Read(bool activate){
            var frame=owner.GetPads62();
            foreach(var p in frame.pads){
                if(players.Any(q=>q.id==p.id))continue;
                if(players.Count>=16){
                    var gone=players.FirstOrDefault(q=>!frame.pads.Any(x=>x.id==q.id));
                    if(gone==null)continue;
                    if(selected==gone)selected=null;
                    players.Remove(gone);
                }
                players.Add(new PadEvidence81(p.id));
            }
            if(selected==null)selected=players.FirstOrDefault(q=>q.id==focusId)??players.FirstOrDefault(q=>q.id==owner.Id62)??players.FirstOrDefault();
            var ms=elapsed.ElapsedMilliseconds;long utc=DateTime.UtcNow.Ticks;
            foreach(var p in players)p.Read(frame,ms,utc,selected==p);
            bool valid=selected!=null&&selected.Supported;
            steam=valid&&frame.hideStatus=="steam"&&selected.Emulator&&selected.live.hidden;
            if(activate){
                if(valid){lease=true;owner.ProbeLease81(selected.live,0);}
                else StopLease();
            }
            previous.Enabled=next.Enabled=players.Count>1;
            pulse.Enabled=valid&&selected.live.rumble&&selected.vibration!=1&&utc-selected.pulse>TimeSpan.TicksPerMillisecond*1600;
            yes.Enabled=no.Enabled=valid&&selected.vibration>=2&&selected.vibration<=4;
            retry.Enabled=valid&&selected.live.hasDown81;
            copy.Enabled=players.Count>0;
            Invalidate();
        }
        void RequestPulse(){
            if(selected==null||!selected.Supported||!selected.live.rumble||!Visible)return;
            long now=DateTime.UtcNow.Ticks;
            if(now-selected.pulse<TimeSpan.TicksPerMillisecond*1600)return;
            selected.pulse=now;selected.vibration=1;
            owner.ProbeLease81(selected.live,now);
            Read(true);
        }
        void Confirm(bool felt){
            if(selected!=null&&selected.Supported&&selected.vibration>=2&&selected.vibration<=4)
                selected.vibration=felt?3:4;
        }
        void CopyReport(){
            if(players.Count==0)return;
            string text="Luma · Prueba local de mandos · "+DateTime.Now.ToString("s")+Environment.NewLine+
                String.Join(Environment.NewLine,players.Select((p,i)=>p.Report(Player132(p.live,i))))+Environment.NewLine+
                (steam?"Steam tiene permiso para acceder a los mandos físicos y virtuales. ":"")+
                "El informe describe lo observado por Luma. Comprueba el menú del juego por separado.";
            Clipboard.SetText(text);
            feedback="Resumen copiado · sin identificadores";
            copiedUntil=elapsed.ElapsedMilliseconds+3000;
        }
        static void Cross(Graphics g,bool pressed){
            const int cx=86,cy=256;
            using(var fill=new SolidBrush(C(Edge))){
                g.FillRectangle(fill,cx-46,cy-14,92,28);
                g.FillRectangle(fill,cx-14,cy-46,28,92);
            }
            Box62(g,cx-14,cy+14,28,34,6,pressed?Second62:Accent62,Edge);
            using(var pen=new Pen(C(Background62),2.8f)){
                g.DrawLines(pen,new[]{new Point(cx-7,cy+28),new Point(cx,cy+35),new Point(cx+7,cy+28)});
            }
            Dot62(g,cx,cy,6,Muted);
        }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            var q=selected;
            bool valid=q!=null&&q.Supported;
            var p=valid?q.live:null;
            Color warn=C(0xffc084);
            Label62(g,"Prueba de mandos",120,0,432,36,24,White);
            Label62(g,"LB / RB   Cambiar     X   Vibrar     Y   Repetir     B   Volver",121,35,457,24,14,Muted);
            Box62(g,3,71,877,60,15,Surface,Edge);
            string number=p==null?"—":"J"+Player132(p,players.IndexOf(q));
            Box62(g,17,80,49,42,12,Accent62,Accent62);
            Label62(g,number,17,81,49,39,16,C(0x101322),true);
            Label62(g,p==null?"Conecta o despierta el mando":Fit42(p.name,32),81,75,357,30,16,White);
            Label62(g,q==null?"Sin dispositivos":q.Mode,81,102,360,21,13,Muted);
            Label62(g,"JUGADORES",466,77,145,20,11,Ink);
            Label62(g,players.Count(x=>x.Supported)+" en línea",466,97,136,26,15,White);
            Dot62(g,627,101,5,!steam&&q!=null&&q.Reliable?Sea:warn);
            Label62(g,steam?"Excepción de Steam":Input65(p),641,81,218,39,16,White);

            Box62(g,3,144,404,316,19,Surface,Edge);
            Label62(g,"01    /    CRUCETA",22,157,288,26,12,Ink);
            Cross(g,p!=null&&p.down81);
            Label62(g,"FÍSICO",158,209,100,22,12,Muted,true);
            Label62(g,"VIRTUAL",272,209,106,22,12,Muted,true);
            Label62(g,valid?q.physical.ToString():"—",158,232,100,58,37,White,true);
            Label62(g,valid&&q.Emulator?q.sent.ToString():"—",272,232,106,58,37,Ink,true);
            Label62(g,q==null?"Esperando un mando":q.Reading,22,317,368,33,19,q!=null&&q.Risk?warn:White);
            Label62(g,q==null?"Conéctalo por cable o Bluetooth.":q.Detail,22,351,368,32,14,Muted);

            Box62(g,425,144,455,96,18,Surface,Edge);
            Label62(g,"02    /    GIROSCOPIO",446,155,245,23,12,Ink);
            bool gyro=p!=null&&p.gyro;
            Label62(g,!gyro?"Sin sensor activo":q.peak>=20?"Giro detectado":"Inclina el mando",446,180,249,32,17,White);
            Label62(g,gyro?"Pico  "+(q.peak>=100?"≥100":q.peak.ToString())+" °/s":"—",701,172,154,37,15,Sea,true);
            for(int i=0;i<28;i++)
                Box62(g,447+i*14.7f,217,11,8,3,gyro&&q.peak*28>100*i?Second62:Edge,Edge);

            Box62(g,425,251,455,112,18,Surface,Edge);
            Label62(g,"03    /    VIBRACIÓN",446,258,180,36,12,Ink);
            Label62(g,q==null?"Sin conexión":q.PulseText,610,258,250,36,14,White,true);
            Box62(g,425,374,455,86,18,Surface,Edge);
            Label62(g,"04    /    RECONEXIÓN",446,383,220,25,12,Ink);
            Label62(g,q==null?"—":q.reconnects+" observadas",669,382,185,26,15,Sea,true);
            Label62(g,p==null?"Vuelve a conectar el mismo dispositivo.":"Opcional · desconecta y vuelve al mismo puerto.",446,412,415,32,14,White);
            Label62(g,copiedUntil>elapsed.ElapsedMilliseconds?feedback:steam?"Steam puede recibir las dos entradas. Revisa sus excepciones en HidHide.":"Prueba local · el bus informa de los envíos. El juego puede procesarlos de otra manera.",5,474,870,25,14,steam?warn:Sea);
            Label62(g,yes.Enabled&&q!=null&&q.vibration==2?"¿Sentiste ambos pulsos?  ←  Sí         →  No":valid?q.MotorPath:"En el menú del juego, un toque de la cruceta debe avanzar una sola opción.",5,503,870,26,14,Muted);
        }
    }
}
