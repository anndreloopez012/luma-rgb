using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

partial class Luz {
    // Inline in the native controller hub. No leases, motor requests,
    // profile changes, input injection or persistent player identifiers.
    sealed class PairPanel186:Board62 {
        readonly Luz owner;
        readonly Timer timer=new Timer{Interval=70};
        readonly RoomInput152 input=new RoomInput152();
        readonly Button next,back;
        internal readonly ClassicPair186 proof;
        int usb=-1,xbox=-1;
        string spoken;
        internal PairPanel186(Luz host,ClassicPair186 sample=null){
            owner=host;proof=sample??new ClassicPair186();
            Text="Luma · Prueba en pareja";
            Chip("B    Volver",4,10,104,44,Close);
            back=Chip("LB    Anterior",593,10,137,44,()=>Poll(-1));
            next=Chip("RB    Siguiente",740,10,140,44,()=>Poll(1));
            Chip("Y    Repetir",726,480,154,46,()=>{proof.Restart();Invalidate();});
            back.Visible=next.Visible=proof.Count>2;
            if(owner==null)return;
            timer.Tick+=delegate{Poll(0);};
            VisibleChanged+=delegate{
                if(Visible){timer.Start();Poll(0);}
                else{timer.Stop();proof.Pause();}
            };
        }
        protected override void Dispose(bool disposing){
            if(disposing)timer.Dispose();
            base.Dispose(disposing);
        }
        void Poll(int direction){
            if(!Visible||owner==null)return;
            var frame=owner.GetPads62();
            bool front=PagePad156(this);
            long now=DateTime.UtcNow.Ticks;
            bool valid=ClassicController.Current175(frame,now);
            var cmd=input.Step(valid?frame.pads:new LivePad62[0],front);
            if(!front){
                if(proof.Count!=0){proof.Pause();Invalidate();}
                return;
            }
            if(cmd!=null){
                if(cmd.button==2){Close();return;}
                if(cmd.button==8)proof.Restart();
                if(cmd.button==256)direction=-1;
                if(cmd.button==512)direction=1;
            }
            ClassicPadHealth179.Sample(out usb,out xbox);
            proof.Read(frame,now,usb,xbox,direction);
            back.Visible=next.Visible=proof.Count>2;
            if(spoken!=proof.Hint){spoken=proof.Hint;AccessibleDescription=spoken;}
            Invalidate();
        }
        static string Number(int n){return n<0?"—":n.ToString();}
        void DrawSeat(Graphics g,int slot){
            var p=proof.Pair[slot];
            int x=slot==0?4:449,hue=slot==0?0x65edd5:0xbaadff;
            bool done=proof.Checked[slot],current=!proof.Blocked&&(proof.Step==slot||proof.Step==2);
            Box62(g,x,88,431,197,18,Mix62(Background62,hue,current?12:6),current?hue:Edge);
            string label=p==null?"Mando "+(slot+1):"J"+p.player132+"    ·    "+RoomOrder152.Family(p);
            Label62(g,label,x+20,99,273,34,21,White);
            Label62(g,p==null?"Sin señal":done?"Registrado":current?"Tu turno":"En espera",x+292,101,127,29,15,p==null?Muted:C(hue),true);
            var save=g.Save();
            g.TranslateTransform(x+122,125);g.ScaleTransform(.86f,.86f);
            Lobby152.Device(g,p==null?Edge:hue,p==null?0:p.menu152,current);
            if(p!=null){
                Dot62(g,93+Math.Max(-100,Math.Min(100,p.tx))*.07f,52+Math.Max(-100,Math.Min(100,p.ty))*.07f,4,White);
                if(p.down81)Dot62(g,72,49,5,White);
            }
            g.Restore(save);
            using(var stroke=new Pen(C(Edge)))g.DrawLine(stroke,x+20,205,x+410,205);
            Dot62(g,x+26,228,4,done?C(hue):Muted);
            Label62(g,"Físico",x+42,213,103,30,15,Muted);
            Label62(g,p==null?"Pendiente":done?p.hasDown81?"Un toque":"Movimiento":"Conectado",x+150,213,260,30,15,done?C(hue):White);
            Dot62(g,x+26,257,4,proof.Bus[slot]?C(hue):Muted);
            Label62(g,"Salida",x+42,242,103,30,15,Muted);
            string route=p==null?"Pendiente":proof.Bus[slot]?"La salida aceptó un toque":
                proof.Blocked?"Por verificar":!p.virtualOn?"Directa · sin emulación":p.outputNeutral?"En pausa por el menú":
                !p.hasDown81?"Sin contador de cruceta":"Virtual · esperando toque";
            Label62(g,route,x+150,242,260,30,15,proof.Bus[slot]?C(hue):White);
        }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);var g=e.Graphics;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            Label62(g,"Prueba en pareja",127,1,447,37,25,White);
            Label62(g,"Sesiones   "+proof.Count+"     /     USB Switch   "+Number(usb)+"     /     XInput   "+Number(xbox),128,34,449,25,14,Muted);
            DrawSeat(g,0);DrawSeat(g,1);
            for(int i=0;i<3;i++){
                int x=4+i*295,hue=i==0?0x65edd5:i==1?0xbaadff:0x82d3ff;
                bool done=proof.Step>i;
                Box62(g,x,309,286,7,3,Edge,Edge);
                float fill=done?286:i==2?proof.Overlap*2.86f:0;
                if(fill>7)Box62(g,x,309,fill,7,3,hue,hue);
                string name=i==2?"Ambos a la vez":proof.Pair[i]!=null?"J"+proof.Pair[i].player132+" por separado":"Mando "+(i+1);
                Label62(g,(done?"✓   ":(i+1)+"   ")+name,x,320,285,29,15,done||proof.Step==i?C(hue):Muted,true);
            }
            Box62(g,4,366,876,93,16,Surface,Edge);
            string title=proof.Blocked?"Revisa la conexión":proof.Complete?
                (proof.Bus[0]&&proof.Bus[1]?"Prueba local completada":"Entradas físicas comprobadas"):
                proof.Reason!=""?proof.Reason:"Paso "+(proof.Step+1)+" de 3";
            Label62(g,title,24,376,831,28,16,proof.Blocked?C(0xffcb85):Sea);
            Label62(g,proof.Hint,24,404,831,42,20,White);
            Label62(g,"Luma comprueba la señal local. Verifica dentro del juego",8,477,700,25,15,Muted);
            Label62(g,"que cada jugador controle su personaje sin movimientos duplicados.",8,501,700,25,15,Muted);
        }
    }
}
