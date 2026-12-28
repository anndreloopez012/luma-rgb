using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Windows.Forms;

partial class Luz {
    async void OpenRoom152(){
        if(!Require110("controllers")||!Start57(9))return;
        using(var room=new Lobby152(this)){
            if(standalone57)room.ShowDialog(this);
            else await Page57(room,9);
        }
    }

    // Read the exact physical connection in the snapshot, never XInput as
    // well as SDL. Ignore held buttons and any edge seen while unfocused.
    sealed class RoomInput152 {
        internal sealed class Action152 {internal long session;internal int button;}
        readonly Dictionary<long,int> last=new Dictionary<long,int>(),accept=new Dictionary<long,int>(),sequence=new Dictionary<long,int>();
        internal Action152 Step(LivePad62[] pads,bool front){
            Action152 chosen=null;
            foreach(long id in last.Keys.ToArray())if(!pads.Any(p=>p.session81==id)){last.Remove(id);accept.Remove(id);sequence.Remove(id);}
            foreach(var p in pads){
                long id=p.session81;
                if(id<=0)continue;
                int prior=0;
                if(last.TryGetValue(id,out prior)&&front&&prior!=-1){
                    bool join=accept[id]!=p.accept152;
                    int key=join?1:sequence[id]!=p.sequence152?p.press152:prior!=0?0:p.menu152&2046;
                    if(key!=0&&(key&(key-1))==0&&(chosen==null||join))
                        chosen=new Action152{session=id,button=key};
                }
                last[id]=front?p.menu152:-1;accept[id]=p.accept152;sequence[id]=p.sequence152;
            }
            return chosen;
        }
    }

    sealed class RoomOrder152 {
        internal readonly List<LivePad62> rows=new List<LivePad62>();
        internal readonly HashSet<long> joined=new HashSet<long>();
        internal int index;
        internal bool dirty;
        internal LivePad62 Active {get{return rows.Count>index?rows[index]:null;}}
        internal bool Stable {get{return rows.Count>0&&rows.All(p=>p.remember152&&p.session81>0)&&
            rows.Select(p=>p.session81).Distinct().Count()==rows.Count&&rows.Select(p=>p.id).Distinct().Count()==rows.Count;}}
        internal static string Family(LivePad62 p){
            if(p.virtualOn)return p.activeOutput=="xbox"?"Xbox":p.activeOutput=="ps"?"DualShock 4":p.activeOutput=="ns2pro"?"Switch 2":"Virtual";
            return p.family=="switch"?"Nintendo":p.family=="xbox"?"Xbox":p.family=="ps"?"PlayStation":"Original";
        }
        internal bool Refresh(Pads62 frame){
            var available=frame.pads.OrderBy(p=>p.player132).Take(8).ToArray();
            long prior=Active==null?0:Active.session81;
            bool changed=rows.Count!=available.Length||rows.Any(row=>!available.Any(p=>p.session81==row.session81&&p.id==row.id));
            if(changed){
                dirty=false;rows.Clear();
                rows.AddRange(available.OrderBy(p=>p.preferred152>0?p.preferred152:p.player132));
                joined.RemoveWhere(id=>!available.Any(p=>p.session81==id));
                index=Math.Max(0,rows.FindIndex(p=>p.session81==prior));
            }else{
                for(int i=0;i<rows.Count;i++)rows[i]=available.First(p=>p.session81==rows[i].session81&&p.id==rows[i].id);
            }
            return changed;
        }
        internal bool Join(long id){
            int n=rows.FindIndex(p=>p.session81==id);
            if(id<=0||n<0)return false;
            index=n;joined.Add(id);return true;
        }
        internal bool Shift(int delta){
            int to=index+delta;
            if(to<0||to>=rows.Count||Math.Abs(delta)!=1)return false;
            var held=rows[index];rows[index]=rows[to];rows[to]=held;
            dirty=true;index=to;return true;
        }
        internal long[] Order(){return rows.Select(p=>p.session81).ToArray();}
    }

    sealed class Lobby152:Board62 {
        readonly Luz owner;
        readonly Timer timer=new Timer{Interval=70};
        readonly Button[] seats=new Button[8];
        readonly Button pulse,test,before,after,save;
        readonly RoomInput152 input=new RoomInput152();
        readonly RoomOrder152 lobby=new RoomOrder152();
        readonly System.Diagnostics.Stopwatch watch=System.Diagnostics.Stopwatch.StartNew();
        static readonly int[] colors={0x63efd4,0xbfa1ff,0x72c8ff,0xffc97c,0xff90b0,0x9dde8b,0xa6aeff,0xf6af75};
        long pending,lastPulse,glowUntil,feedbackUntil;
        bool leasing,failed,connected,steam;
        int count;
        string latest="",hideStatus="";
        LivePad62 Active {get{return lobby.Active;}}
        public Lobby152(Luz host){
            owner=host;Text="Luma · Sala de jugadores";
            Chip("‹  Volver",3,11,99,43,Close);
#if LUMA_PARITY
            Chip("↑   Prueba en pareja",465,10,195,45,PairTest186);
#endif
            for(int n=0;n<8;n++){
                int k=n;
                seats[n]=Key("Jugador "+(n+1),3+(n%4)*221,77+(n/4)*139,213,131,
                    ()=>SelectSeat(k),(g,hot,enabled)=>PaintSeat(g,k,hot));
                seats[n].Enabled=false;
            }
            pulse=Chip("X   Vibrar",3,439,125,46,Vibrate);
            test=Chip("Y   Probar mando",137,439,170,46,Inspect);
            before=Chip("LB   Adelantar",316,439,148,46,()=>MoveBy(-1));
            after=Chip("RB   Atrasar",473,439,138,46,()=>MoveBy(1));
            save=Chip("Start   Guardar orden",620,439,259,46,Save,()=>save!=null&&save.Enabled);
            timer.Tick+=delegate{if(Visible)RefreshRoom(true);};
            VisibleChanged+=delegate{
                if(Visible){RefreshRoom(false);timer.Start();}
                else{timer.Stop();StopPulse();}
            };
            RefreshRoom(false);
        }
        void StopPulse(){if(leasing){owner.ProbeLease81(null,0);leasing=false;}}
        protected override void Dispose(bool disposing){
            if(disposing){timer.Dispose();StopPulse();}
            base.Dispose(disposing);
        }
        void Say(string s,bool warning=false){
            feedback=s;failed=warning;feedbackUntil=watch.ElapsedMilliseconds+4500;
            Invalidate(true);
        }
        void SelectSeat(int n){
            if(n<0||n>=lobby.rows.Count)return;
            lobby.index=n;glowUntil=watch.ElapsedMilliseconds+430;
            feedbackUntil=0;
            EnableActions();Invalidate(true);
        }
        void MoveBy(int delta){
            if(!connected||pending>0||count>8||!lobby.Stable||!lobby.Shift(delta))return;
            SelectSeat(lobby.index);
        }
#if LUMA_PARITY
        async void PairTest186(){
            if(!Visible||pending!=0)return;
            using(var view=new PairPanel186(owner))await Detail57(view,this);
            if(!IsDisposed)RefreshRoom(false);
        }
#endif
        async void Inspect(){
            if(!test.Enabled)return;
            using(var p=new PadCheck81(owner,Active==null?"":Active.id))await Detail57(p,this);
            if(!IsDisposed)RefreshRoom(false);
        }
        void Vibrate(){
            if(Active==null||!pulse.Enabled||!Visible)return;
            long stamp=DateTime.UtcNow.Ticks;
            owner.ProbeLease81(Active,stamp);leasing=true;lastPulse=stamp;
            Say("Dos pulsos de prueba · "+Active.name);EnableActions();
        }
        void Save(){
            if(!save.Enabled||!Visible||owner.padFeed62!=null||pending!=0)return;
            var order=lobby.Order();
            try{
                using(var bus=MemoryMappedFile.OpenExisting(@"Local\Luma.Room152",MemoryMappedFileRights.Write))
                using(var v=bus.CreateViewAccessor(0,80,MemoryMappedFileAccess.Write)){
                    long tick=DateTime.UtcNow.Ticks;
                    v.Write(0,0L);
                    System.Threading.Thread.MemoryBarrier();
                    v.Write(8,order.Length);v.WriteArray(16,order,0,order.Length);
                    System.Threading.Thread.MemoryBarrier();
                    v.Write(0,tick);pending=tick;
                }
                Say("Esperando al puente de mandos…");
            }catch(Exception){Say("No se pudo guardar. Comprueba el puente de mandos.",true);}
            EnableActions();
        }
        void EnableActions(){
            bool sortable=connected&&pending==0&&lobby.Stable&&count<=8;
            pulse.Enabled=Active!=null&&Active.session81>0&&Active.rumble&&DateTime.UtcNow.Ticks-lastPulse>TimeSpan.TicksPerMillisecond*1600;
            test.Enabled=Active!=null;
            before.Enabled=sortable&&lobby.index>0;
            after.Enabled=sortable&&lobby.index+1<lobby.rows.Count;
            save.Enabled=sortable&&(lobby.dirty||lobby.rows.Where((p,i)=>p.preferred152!=i+1).Any());
        }
        void RefreshRoom(bool read){
            var f=owner.GetPads62();
            count=f.pads.Length;hideStatus=f.hideStatus;steam=hideStatus=="steam";connected=f.roomOnline152;
            bool dirty=lobby.dirty;
            if(lobby.Refresh(f)){
                for(int i=0;i<8;i++){
                    seats[i].Enabled=i<lobby.rows.Count;
                    seats[i].AccessibleName=seats[i].Enabled?"Jugador "+(i+1)+" · "+lobby.rows[i].name:"Sin mando";
                }
                if(dirty)Say("Cambió la conexión. Comprueba los jugadores antes de reordenar.",true);
            }
            long utc=DateTime.UtcNow.Ticks;
            if(pending>0){
                if(f.roomAck152==pending){
                    if(f.roomSaved152){lobby.dirty=false;Say("Orden guardado. Se aplica al volver a conectar el grupo.");}
                    else Say("No se guardó. Verifica los mandos y vuelve a intentarlo.",true);
                    pending=0;
                }else if(utc-pending>TimeSpan.TicksPerSecond*6){pending=0;Say("El puente no confirmó el orden.",true);}
            }
            if(leasing&&utc-lastPulse>TimeSpan.TicksPerMillisecond*1500){
                StopPulse();
                if(f.pulseAck81!=lastPulse||!f.pulseAccepted81)Say("El mando no confirmó los pulsos de prueba.",true);
            }
            EnableActions();
            var command=input.Step(lobby.rows.ToArray(),read&&owner.padFeed62==null&&PagePad156(this));
            if(command!=null){
                switch(command.button){
                    case 1:if(lobby.Join(command.session))SelectSeat(lobby.index);break;
                    case 2:Close();return;
                    case 4:Vibrate();break;
                    case 8:Inspect();return;
                    case 16:
#if LUMA_PARITY
                        if(lobby.index<4){PairTest186();return;}
#endif
                        SelectSeat(lobby.index-4);break;
                    case 32:SelectSeat(Math.Min(lobby.index+4,lobby.rows.Count-1));break;
                    case 64:SelectSeat(lobby.index-1);break;
                    case 128:SelectSeat(lobby.index+1);break;
                    case 256:MoveBy(-1);break;
                    case 512:MoveBy(1);break;
                    case 1024:Save();break;
                }
            }
            long now=watch.ElapsedMilliseconds;
            var key=String.Join(";",lobby.rows.Select(p=>p.session81+"|"+p.menu152+"|"+p.battery152+"|"+p.outputStatus+"|"+p.outputNeutral+"|"+p.preferred152+"|"+p.activeOutput+"|"+p.hidden+"|"+p.virtualOn))+
                count+"|"+connected+"|"+steam+"|"+(now<feedbackUntil)+"|"+(now<glowUntil);
            if(key!=latest||now<glowUntil){latest=key;Invalidate(true);}
        }
        internal static void Device(Graphics g,int color,int face,bool active){
            // A vector gamepad keeps button feedback crisp even on the small
            // cards. The four lamps correspond to A, B, X and Y after mapping.
            using(var pad=new GraphicsPath()){
                pad.AddBezier(57,30,60,19,75,17,89,26);
                pad.AddLine(89,26,123,26);
                pad.AddBezier(123,26,136,17,152,18,155,30);
                pad.AddBezier(155,30,162,42,173,72,164,77);
                pad.AddBezier(164,77,154,86,140,65,133,61);
                pad.AddLine(133,61,79,61);
                pad.AddBezier(79,61,72,65,59,86,48,77);
                pad.AddBezier(48,77,39,72,50,42,57,30);pad.CloseFigure();
                using(var light=new LinearGradientBrush(new Rectangle(41,18,131,65),C(Mix62(Background62,color,active?39:22)),C(Mix62(Background62,color,7)),79f))
                using(var edge=new Pen(A(active?218:100,C(color)),1.25f)){g.FillPath(light,pad);g.DrawPath(edge,pad);}
            }
            using(var cross=new Pen(C(color),3.3f)){cross.StartCap=cross.EndCap=LineCap.Round;g.DrawLine(cross,65,42,80,42);g.DrawLine(cross,72.5f,34,72.5f,50);}
            Dot62(g,93,52,5,C(Background62));Dot62(g,119,52,5,C(Background62));
            Dot62(g,93,52,3,A(110,C(color)));Dot62(g,119,52,3,A(110,C(color)));
            for(int n=0;n<4;n++){
                int x=n==1?148:n==2?132:140,y=n==0?50:n==3?34:42;
                bool held=(face&(1<<n))!=0;
                if(held)Dot62(g,x,y,6,A(94,C(color)));
                Dot62(g,x,y,held?3.9f:2.8f,held?White:C(color));
            }
        }
        void PaintSeat(Graphics g,int i,bool hot){
            bool used=i<lobby.rows.Count;
            var p=used?lobby.rows[i]:null;
            int hue=used?colors[i]:Edge;
            int tone=used?Mix62(Background62,hue,i==lobby.index?17:8):Mix62(Background62,Accent62,4);
            bool focus=used&&i==lobby.index;
            Box62(g,0,0,213,131,15,tone,focus?hue:hot?Accent62:Edge);
            string seat="J"+(used&&!lobby.dirty?Player132(p,i):i+1);
            Label62(g,seat,13,7,38,24,16,used?C(hue):Muted);
            if(!used){
                using(var ring=new Pen(C(Edge),1.4f)){g.DrawEllipse(ring,88,35,37,37);g.DrawLine(ring,106,45,106,62);g.DrawLine(ring,98,54,115,54);}
                Label62(g,"Disponible",5,82,203,29,14,Muted,true);
                return;
            }
            if(p.battery152>=0&&p.battery152<=100)Label62(g,p.battery152+" %",155,8,53,21,12,Muted,true);
            if(focus&&watch.ElapsedMilliseconds<glowUntil){
                float k=(glowUntil-watch.ElapsedMilliseconds)/430f;
                using(var line=new Pen(A(Math.Max(0,Math.Min(220,(int)(k*220))),C(hue)),2.4f))
                using(var outline=Round(3,3,206,124,13))g.DrawPath(line,outline);
            }
            Device(g,hue,p.menu152,focus);
            string display=p.name.Replace("Nintendo Switch Pro Controller","Switch Pro Controller")
                .Replace("Xbox Wireless Controller","Xbox Wireless").Replace("Sony Interactive Entertainment ","");
            int size=15;
            while(size>12){
                using(var font=new Font("Segoe UI Semibold",size,GraphicsUnit.Pixel))
                    if(g.MeasureString(display,font).Width<195)break;
                size--;
            }
            Label62(g,display,8,80,197,24,size,White,true);
            var state=Input65(p);
            bool risk=state!="Única"&&state!="Física"||steam&&p.hidden;
            string tag=risk?(steam&&p.hidden?"Revisar Steam":state):lobby.joined.Contains(p.session81)?"Listo":"Pulsa A";
            Label62(g,RoomOrder152.Family(p)+"  ·  "+tag,5,102,203,23,13,risk?C(0xffc47b):C(hue),true);
        }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);var g=e.Graphics;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            Label62(g,"Sala de jugadores",120,1,497,37,25,White);
#if LUMA_PARITY
            Label62(g,"Pulsa A en cada mando para identificarlo.",121,35,335,25,14,Muted);
#else
            Label62(g,"Pulsa A en cada mando para identificarlo. Usa la cruceta para elegir.",121,35,564,25,14,Muted);
#endif
            Box62(g,676,10,203,45,13,Surface,Edge);
            Dot62(g,694,32,4,count==0?Muted:Sea);
            Label62(g,count==0?"Sin mandos":lobby.joined.Count+" de "+count+" identificados",706,11,163,42,15,White,true);
            Box62(g,3,358,876,69,15,Surface,Edge);
            var p=Active;
            if(p==null){
                Label62(g,"Conecta un mando o despiértalo",21,362,836,30,17,White);
                Label62(g,"Cuando Luma reciba señal se iluminará su tarjeta.",21,390,836,30,14,Muted);
            }else{
                bool risk=steam&&p.hidden||Input65(p)!="Única"&&Input65(p)!="Física";
                string title="J"+Player132(p,lobby.index)+" actual   ·   "+RoomOrder152.Family(p)+"   ·   "+Input65(p);
                if(lobby.dirty)title+="    /    Borrador J"+(lobby.index+1);
                else if(p.preferred152>0&&p.preferred152!=p.player132)title+="    /    Próxima conexión J"+p.preferred152;
                Label62(g,title,21,363,835,29,17,risk?C(0xffc47b):White);
                string hint=risk?Hint65(p,hideStatus):p.outputNeutral?"Suelta los botones para reanudar la salida.":
                    !p.remember152?"Identidad temporal. Este mando no ofrece una referencia estable.":
                    count>4?"XInput admite hasta 4 mandos. Para más jugadores comprueba si el juego acepta HID.":
                    "La prueba individual comprueba la cruceta, el giro, la vibración y la reconexión.";
                Label62(g,hint,21,391,838,28,14,Muted);
            }
            string footer=count>8?"Vista de los primeros ocho puestos. Usa Probar mando para recorrer el resto.":
                count>0&&!connected?"El puente de mandos no admite guardar el orden. Comprueba la instalación.":
                count>0&&!lobby.Stable?"Se necesita una identidad por mando para guardar el orden. Puedes probarlos por separado.":
                lobby.dirty?"Start  Guarda la prioridad al reconectar todos los mandos. El juego decide los puestos finales.":
                "B   Volver     ·     El orden se aplica al reconectar el grupo. Cada juego decide los puestos finales.";
            bool message=feedbackUntil>watch.ElapsedMilliseconds;
            Label62(g,message?feedback:footer,6,493,870,36,14,message&&failed?C(0xffc47b):message||lobby.dirty?Sea:Muted);
        }
    }
}
