using System;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

partial class Luz {
    sealed partial class Studio132 : Panel {
        const int W=620;
        readonly Luz app;
        readonly Timer motion=new Timer{Interval=16},status=new Timer{Interval=460};
        readonly System.Diagnostics.Stopwatch clock=System.Diagnostics.Stopwatch.StartNew();
        readonly ToolTip tips=new ToolTip{InitialDelay=450,AutoPopDelay=7000};
        readonly Dictionary<int,Pad> physical=new Dictionary<int,Pad>();
        readonly Dictionary<string,Pad> options=new Dictionary<string,Pad>();
        readonly List<string> sequence=new List<string>();
        readonly List<Pad> tracking=new List<Pad>();
        Surface page;
        Label live,assignHint,heading,summary,device;
        Pad confirm,clear,capture,forget,edit,deviceControl;
        Veil veil;
        long transition,pulseUntil;
        float power;
        bool g604,capturing,small;
        int source,tab,group,stepAt=-1;
        string candidate="",last="",message="",lastStatus="",filter="";
        Rectangle map;
        enum View{Home,Setup,Keys,Actions,Apps,Macro,Step,Wait}
        View screen;
        public Studio132(Luz owner,int height){
            app=owner;Bounds=new Rectangle(5,0,W,height);DoubleBuffered=true;
            small=height<551;BackColor=Night;TabStop=false;
            AccessibleName="Asignación de botones";
            motion.Tick+=Animate;
            status.Tick+=CheckStatus;
        }
        public void Start(bool keyboard=false){
            g604=app.G60460;
            SelectTab(keyboard?1:0);
            app.WatchPulses131(this,Pulse,()=>screen==View.Home||capturing,CaptureKey);
            app.ProgramsReady131+=Available;
            app.WatchArt102(this,()=>{if(screen==View.Apps&&page!=null)page.Invalidate(true);});
            status.Start();
        }
        protected override void Dispose(bool disposing){
            if(disposing){motion.Dispose();status.Dispose();tips.Dispose();app.ProgramsReady131-=Available;}
            base.Dispose(disposing);
        }
        void Wake(){if(!IsDisposed&&!Disposing&&Motion)motion.Start();}
        void Animate(object sender,EventArgs args){
            if(!Visible){motion.Stop();if(veil!=null){veil.Dispose();veil=null;}return;}
            long now=clock.ElapsedMilliseconds;
            bool playing=false;
            if(veil!=null){
                float p=Math.Min(1,(now-transition)/175f);
                veil.progress=1-(1-p)*(1-p);veil.Invalidate();
                if(p>=1){veil.Dispose();veil=null;}else playing=true;
            }
            foreach(var b in tracking){
                if(b.IsDisposed)continue;
                float target=b.Enabled&&b.ClientRectangle.Contains(b.PointToClient(Cursor.Position))?1:0;
                float hot=b.pressed?1:Math.Max(0,b.heat-.065f);
                if(Math.Abs(target-b.hover)<.02&&Math.Abs(b.heat-hot)<.001)continue;
                b.heat=hot;b.hover+=(target-b.hover)*.35f;b.Invalidate();playing=true;
            }
            float next=Math.Min(1,Math.Max(0,(pulseUntil-now)/480f));
            if(next!=power&&screen==View.Home){
                power=next;page.Invalidate(map);playing=true;
            }
            if(!playing)motion.Stop();
        }
        void Pulse(int id,bool down){
            if(IsDisposed||screen!=View.Home)return;
            Pad b;if(!physical.TryGetValue(id,out b))return;
            b.pressed=down;b.heat=Motion?1:0;b.Invalidate();
            if(down){
                last=MouseLabel60(id,g604);
                live.Text=last+"   ·   Pulsado";live.ForeColor=Ice;
                pulseUntil=clock.ElapsedMilliseconds+490;
            }else if(!physical.Values.Any(p=>p.pressed)){
                live.Text=last+"   ·   Soltado";live.ForeColor=Muted;
            }
            Wake();
        }
        bool CaptureKey(int vk){
            if(!capturing||screen!=View.Keys)return false;
            if(vk==27){Arm(false);return true;}
            if(vk==9){Arm(false);return false;}
            string id="k"+vk;
            if(!KeyChoices131.ContainsKey(id))return false;
            Arm(false);Pick(id);
            return true;
        }
        void Arm(bool active){
            capturing=active;
            capture.Text=active?"Cancelar lectura":"Pulsar tecla física";
            capture.chosen=active;capture.Invalidate();
            if(active){capture.Focus();summary.Text="Pulsa una tecla ahora. Esc cancela la lectura.";}
            else Preview();
        }
        void Begin(View view,bool animate){
            if(veil!=null){veil.Dispose();veil=null;}
            Bitmap snapshot=null;
            if(animate&&Motion&&page!=null&&Visible&&IsHandleCreated){
                try{snapshot=new Bitmap(W,Height);page.DrawToBitmap(snapshot,page.ClientRectangle);}
                catch{if(snapshot!=null)snapshot.Dispose();snapshot=null;}
            }
            SuspendLayout();screen=view;capturing=false;
            if(page!=null)page.Dispose();
            physical.Clear();tracking.Clear();options.Clear();power=0;pulseUntil=0;
            page=new Surface{Bounds=ClientRectangle};
            Controls.Add(page);page.SuspendLayout();
            if(snapshot!=null)veil=new Veil(snapshot);
        }
        void End(){
            page.ResumeLayout();
            if(veil!=null){
                veil.Reveal(page);
                Controls.Add(veil);veil.BringToFront();transition=clock.ElapsedMilliseconds;Wake();
            }
            ResumeLayout();
        }
        Pad ButtonAt(string text,int x,int y,int w,int h,Action run,int role=0,Color? hue=null,string glyph="",string sub=""){
            var b=new Pad{Text=text,AccessibleName=text,AccessibleDescription=sub,role=role,symbol=glyph,sub=sub,
                Bounds=new Rectangle(x,y,w,h),accent=hue??Lilac,wake=Wake};
            b.Click+=delegate{
                try{run();}catch(Exception ex){if(!IsDisposed)MessageBox.Show(FindForm(),"No se pudo completar el cambio. "+ex.Message,"Luma");}
            };
            Radius53(b,role==1?7:role==2?15:10);page.Controls.Add(b);tracking.Add(b);
            if(text.Length>12)tips.SetToolTip(b,text);
            b.Disposed+=delegate{tips.SetToolTip(b,null);};
            return b;
        }
        Label Line(string text,int x,int y,int w,int h,int size,bool strong,Color color){
            var label=Label51(page,text,x,y,w,h,size,strong);
            label.BackColor=Night;label.ForeColor=color;label.AutoEllipsis=false;
            FitLabel57(label);return label;
        }
        void SelectTab(int n){
            tab=n;source=n==0?(g604?20:11):Array.FindIndex(Map53,t=>t.row==(n==1?2:n==2?6:9));
            last="";Home(true);
        }
        void CheckStatus(object sender,EventArgs args){
            if(!Visible||IsDisposed)return;
            string code=app.SpecialStatus53+"|"+app.SpecialReady53+"|"+app.G60460+"|"+app.SpecialEnabled53+"|"+String.Join(",",Saved);
            if(code==lastStatus)return;lastStatus=code;
            if(screen==View.Home){
                if(tab==0&&g604!=app.G60460){g604=app.G60460;SelectTab(0);return;}
                UpdateHome();
            }else if(screen==View.Setup){UpdateSetup();}
            else if(screen!=View.Step&&!capturing)Preview();
        }
        string[] Saved {get{string[] result;return app.bindings51.TryGetValue(source,out result)?result:new string[0];}}
        string LabelOfSource {get{
            var t=Map53[source];
            if(t.row<0)return t.hint.StartsWith("Mantén Ctrl")?"Ctrl + Alt + "+MouseLabel60(source,g604):MouseLabel60(source,g604);
            return t.direct?t.label:t.title;
        }}
        static string Describe(string[] value){
            if(value.Length==0)return "Sin asignar";
            return value.Length==1?StepLabel131(value[0]):"Macro de "+value.Length+" pasos";
        }
        string DefaultAction {
            get{
                if(source>=20&&source<=22&&app.SpecialReady53)return "F"+(source-7)+" para juegos";
                if(source==11||source==12)return source==11?"Atrás":"Adelante";
                if(source>=23&&source<=25)return Map53[source].title.Split('·').Last().Trim();
                return "Sin asignar";
            }
        }
        void Home(bool animate){
            Begin(View.Home,animate);
            var titles=new[]{"Ratón","Teclado","Num y más","F directas"};
            for(int i=0;i<titles.Length;i++){
                int n=i;var t=ButtonAt(titles[i],i*116,1,110,35,()=>SelectTab(n));t.chosen=n==tab;
            }
            deviceControl=ButtonAt("Dispositivos",469,1,150,35,Setup,3,Blue,"\uE713");
            int cut=Height-(small?183:255), panelH=cut-52;
            map=new Rectangle(0,44,W,panelH);
            bool compact=map.Height<224;
            int top=map.Top+(compact?29:39),bottom=map.Bottom-(compact?21:32);
            var inner=new Rectangle(5,top,610,bottom-top);
            page.Paint+=delegate(object s,PaintEventArgs e){
                var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
                Box(g,map,19,C(0x202a45),C(0x101626),C(0x383d61));
                using(var p=new SolidBrush(A(41,Blue)))
                    for(int x=15;x<612;x+=16)for(int y=map.Top+14;y<map.Bottom-4;y+=16)g.FillEllipse(p,x,y,1.3f,1.3f);
                if(tab==0&&!Extra53(source))MouseArt(g,inner,power,g604);
                if(tab==3){
                    Glow(g,302,map.Top+54,491,146,A(39,Lilac));
                    TextAt(g,"Una pulsación sustituye la función de la tecla mientras Luma esté abierta.",18,inner.Bottom-34,584,34,13,Muted,false,true);
                }
                if(tab==2){
                    TextAt(g,"Navegación",15,inner.Bottom-26,177,24,12,Muted,false,true);
                    TextAt(g,"Multimedia",217,inner.Bottom-26,170,24,12,Muted,false,true);
                }
                TextAt(g,tab==0?(Extra53(source)?"Botones adicionales":g604?"Logitech G604":"Ratón HID"):tab==3?"Funciones directas":KeyboardLabel(),18,map.Top+3,318,compact?23:31,14,Paper,true);
                TextAt(g,tab==0?(Extra53(source)?"HID   /   B6 – B17":MouseState):tab==3?"F1 a F11":"Ctrl + Alt + tecla",347,map.Top+3,255,compact?23:31,12,tab==0&&!app.SpecialReady53?Gold:Ice,true,true);
                TextAt(g,"●   Asignado",18,map.Bottom-(compact?23:31),114,22,11,Ice,true);
                TextAt(g,"●   Selección",140,map.Bottom-(compact?23:31),118,22,11,Lilac,true);
            };
            live=Line("Prueba un botón",309,map.Bottom-(compact?23:31),283,22,12,true,Muted);
            live.BackColor=Color.Transparent;live.TextAlign=ContentAlignment.MiddleRight;
            if(tab==0&&Extra53(source)){
                for(int j=0;j<12;j++){
                    int id=ExtraFirst53+j;
                    SourcePad(id,10+j%6*101,inner.Top+inner.Height/2-53+j/6*56,94,51);
                    physical[id].Enabled=app.extraLinks53.ContainsKey(id)||app.bindings51.ContainsKey(id);
                }
            }else if(tab==0)MouseKeys(inner);
            else if(tab==3){
                for(int j=0;j<11;j++)SourcePad(Array.FindIndex(Map53,t=>t.direct&&t.vk==112+j),15+j*54,inner.Top+7,49,Math.Min(60,inner.Height-46));
            }else Keyboard(inner,false,tab==2?1:0);
            heading=Line("",4,cut,405,small?28:34,small?17:20,true,Paper);
            clear=ButtonAt("Quitar",525,cut,94,31,()=>Remove(),0,Gold);
            edit=ButtonAt("Editar",429,cut,89,31,Edit);
            assignHint=Line("",5,cut+(small?29:34),610,small?24:31,13,false,Muted);
            int start=cut+(small?57:72),h=(Height-start-12)/2;
            ButtonAt("Tecla",0,start,305,h,()=>Choose(View.Keys),2,Ice,"\uE765","Usar el teclado visual");
            ButtonAt("Acción",314,start,305,h,()=>Choose(View.Actions),2,Lilac,"\uE945","Audio, ventanas y luces");
            ButtonAt("Programa",0,start+h+9,305,h,()=>Choose(View.Apps),2,Blue,"\uE8A9","Abrir una aplicación");
            ButtonAt("Macro",314,start+h+9,305,h,()=>Choose(View.Macro),2,Gold,"\uE8FD","Combinar varios pasos");
            UpdateHome();End();
            Pad focus;if(physical.TryGetValue(source,out focus)&&focus.CanFocus)focus.Focus();
        }
        string MouseState {get{return app.SpecialReady53?"●   G604 activo":app.SpecialEnabled53?app.SpecialStatus53:"Configurar en Dispositivos";}}
        string KeyboardLabel(){return app.Keyboard60();}
        void UpdateHome(){
            string[] value=Saved;bool assigned=value.Length>0;
            foreach(var pair in physical){
                var b=pair.Value;int id=pair.Key;
                b.chosen=id==source;b.assigned=app.armed51.Contains(id);
                b.tag=id>=20&&id<=22&&app.SpecialReady53&&!app.bindings51.ContainsKey(id)?"F"+(id-7):"";
                b.Invalidate();
            }
            heading.Text=LabelOfSource+"   ·   ¿Qué quieres asignar?";
            string action=assigned?Describe(value):DefaultAction;
            assignHint.Text=message!=""?message:!app.SpecialAvailable53(source)?
                "Activa o vincula este botón en Dispositivos. "+(assigned?"Guardado · "+action:""):
                (assigned?(app.armed51.Contains(source)?"Actual":"En pausa"):"Ahora")+"   ·   "+action+
                (source>=13&&source<=19?"   ·   El gesto original se conserva.":"");
            assignHint.ForeColor=message!=""?Ice:!app.SpecialAvailable53(source)?Gold:Muted;
            clear.Visible=edit.Visible=assigned;
            page.Invalidate(map);
        }
        void Remove(){
            if(app.SaveAssignment131(source,null)){
                message="Asignación quitada. Se recuperó la función original.";UpdateHome();
            }else{assignHint.Text="No se pudo quitar. La asignación anterior sigue guardada.";assignHint.ForeColor=Gold;}
        }
        void Edit(){
            string[] v=Saved;
            if(v.Length==0)return;
            Choose(v.Length>1?View.Macro:KeyChoices131.ContainsKey(v[0])?View.Keys:ProgramId131(v[0])?View.Apps:View.Actions);
        }
        void SourcePad(int id,int x,int y,int w,int h){
            if(id<0)return;
            var b=ButtonAt(MouseLabel60(id,g604),x,y,w,h,delegate{
                source=id;message="";UpdateHome();
                if(Motion){pulseUntil=clock.ElapsedMilliseconds+320;Wake();}
            },1);
            b.AccessibleName=MouseTitle60(id,g604);tips.SetToolTip(b,b.AccessibleName);
            physical[id]=b;
        }
        void MouseKeys(Rectangle inner){
            int[] x={446,390,103,208,155,155,155,103,208,502,446,390,49,49,502};
            int[] y={134,134,57,57,79,38,120,97,97,93,93,93,60,102,134};
            for(int i=g604?0:2;i<(g604?15:9);i++){
                int h=Math.Min(i>8?38:35,(int)(inner.Height*.19f)),w=i>8?51:43;
                SourcePad(i+11,inner.Left+x[i]-w/2,inner.Top+(int)(y[i]*inner.Height/210.0)-h/2,w,h);
            }
            if(!g604){
                SourcePad(11,453,inner.Top+inner.Height/2,66,32);
                SourcePad(12,381,inner.Top+inner.Height/2,66,32);
            }
        }
        void Keyboard(Rectangle area,bool destination,int section){
            var data=Map53;
            for(int r=0;r<=(section==2?2:8);r++){
                if(section==0&&r>5||section==1&&r<6)continue;
                int row=r;
                var ids=Enumerable.Range(0,data.Length).Where(i=>data[i].row==row).OrderBy(i=>i==26?-1:i).ToArray();
                if(section==2)ids=new int[12];
                int dy=Math.Min(44,area.Height/6);
                int x=area.X+6,y=area.Top+row*dy;
                for(int j=0;j<ids.Length;j++){
                    int id=ids[j],w=42,h=dy-1;
                    string code="k"+data[id].vk;
                    if(section==2){
                        code="k"+(124+j);w=50;y=area.Top+20;h=51;
                    }else if(r==6){x=area.Left+9+j%3*64;y=area.Top+j/3*dy;w=64;}
                    else if(r==7){
                        int[] pos={0,1,2,3,7,4,5,6,8,9,10,12,13,14,16,18};
                        int stride=Math.Min(55,area.Height/5);
                        x=area.Left+408+pos[j]%4*49;y=area.Top+pos[j]/4*stride;w=j==14?98:49;h=j==4?stride*2-2:stride-1;
                    }else if(r==8){x=area.Left+212+j%2*92;y=area.Top+j/2*dy;w=92;}
                    else{
                        w=r==0?43:r==1?(j==13?78:40):r==2?(j==0?68:44):r==3?(j==0||j==13?63:39):r==4?44:r==5?(j==0?(destination?188:322):44):42;
                        if(r==0&&(j==1||j==5||j==9))x+=11;
                        if(r==4&&j==0)x+=26;
                        if(r==4&&j==11)x+=40;
                        if(r==5&&j==0){
                            if(destination){
                                foreach(int vk in new[]{17,91,18,16}){DestKey("k"+vk,x,y,53,h);x+=56;}
                            }else x+=67;
                        }
                    }
                    if(destination)DestKey(code,x,y,w-3,h);else SourcePad(id,x,y,w-3,h);
                    x+=w;
                }
                if(section==2)break;
            }
        }
        void DestKey(string code,int x,int y,int w,int h){
            string label=KeyChoices131[code];
            var b=ButtonAt(code=="k91"?"Win":label,x,y,w,h,()=>Pick(code),1,Ice);
            b.AccessibleName=label;options[code]=b;
        }
    }
}
