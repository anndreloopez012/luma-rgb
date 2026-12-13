using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;
using Microsoft.Win32;

partial class Luz
{
    static readonly int[] MouseX53={420,475,84,182,133,133,133,85,181,365,420,475,27,27,365};
    static readonly int[] MouseY53={139,139,60,60,99,61,137,99,99,101,101,101,99,137,139};
    static void MouseBody53(PaintEventArgs e,bool g604)
    {
        var g=e.Graphics;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var skin=new LinearGradientBrush(new Point(20,44),new Point(188,237),C(0x596485),C(0x141725)))
        using(var edge=new Pen(C(0x8d9ebe),1.5f))
        using(var seam=new Pen(C(0x0c0e1d),3))
        using(var top=Round(75,45,156,175,60))
        using(var side=new GraphicsPath()){
            side.AddBezier(286,172,303,91,474,32,550,91);
            side.AddBezier(550,91,573,111,579,155,584,172);
            side.AddBezier(584,172,530,216,351,220,286,172);
            g.FillPath(skin,top);g.DrawPath(edge,top);g.FillPath(skin,side);g.DrawPath(edge,side);
            g.DrawLine(seam,153,46,153,124);g.DrawLine(seam,76,125,229,125);
            using(var groove=new SolidBrush(C(0x0e1221)))
            using(var hub=Round(129,50,48,125,18))
            using(var grip=new Pen(A(76,C(0x929cbc)),1)){
                g.FillPath(groove,hub);
                for(int i=0;i<6;i++)g.DrawLine(grip,141,92+6*i,165,92+6*i);
                g.DrawBezier(grip,313,126,379,86,508,65,561,108);
                for(int i=0;i<6;i++){
                    g.DrawLine(grip,308+i*6,160,325+i*6,141);
                    g.DrawLine(grip,530+i*6,164,545+i*6,146);
                }
                for(int i=0;i<4;i++)g.DrawArc(grip,86+i*6,133,128-i*12,79,109,51);
            }
            Title54(g,g604?"G604   /   PERFIL IZQUIERDO":"HID   /   BOTONES LATERALES",new Rectangle(290,46,282,23),11,C(0xb2bdda));
            Title54(g,g604?"PULGAR":"SI EL RATÓN LOS ADMITE",new Rectangle(322,173,232,20),11,C(0xb2bdda),true);
            if(!g604){
                using(var p=new Pen(A(184,C(0xa7b7d8)),1.4f)){
                    g.DrawArc(p,136,180,32,23,20,118);
                    g.DrawLine(p,139,155,128,157);
                    g.DrawLine(p,166,155,177,157);
                }
                Title54(g,"CTRL + ALT",new Rectangle(11,186,95,22),11,C(0x9feee0),true);
            }
            using(var neon=new Pen(C(0x54e1dc),3)){
                g.DrawArc(neon,140,176,24,24,35,283);
                g.DrawBezier(neon,303,175,380,203,516,198,566,175);
            }
        }
    }
    void IdentifyMouse53(Label status)
    {
        if(detected53!=null)return;
        if(!mouseBound51)mouseBound51=Register53(2,true);
        if(!mouseBound51){status.Text="Sin acceso al ratón";return;}
        status.Text="Pulsa la rueda del G604";
        identify53=DateTime.UtcNow.AddSeconds(12);
        var timer=new Timer{Interval=12000};
        Action end=()=>{timer.Stop();timer.Dispose();detected53=null;Bind51();};
        timer.Tick+=delegate{if(!status.IsDisposed)status.Text="Inténtalo de nuevo";end();};
        status.Disposed+=delegate{if(detected53!=null)end();};
        detected53=pid=>{
            if(pid==0){status.Text="Usa LIGHTSPEED";return;}
            try{
                using(var k=Registry.CurrentUser.CreateSubKey(key))k.SetValue("MouseReceiver53",pid);
                receiver53=(uint)pid;
                status.Text="Receptor identificado";
            }catch{status.Text="No se pudo guardar";}
            end();
        };
        timer.Start();
    }
    void MacroView51(Panel body)
    {
        var canvas=Tile54(body,0,230,C(0x8e74ff));
        var editor=Tile54(body,239,271,C(0x68dacf));
        bool g604=G60460;
        PaintEventHandler mouseDiagram60=(sender,e)=>MouseBody53(e,g604);
        int current=11;
        bool draft=false,loading=false;
        var keys=new Dictionary<int,Button>();
        var steps58=new List<Control[]>();
        var identify58=Btn51(editor,"Identificar",231,219,124,37,()=>{});
        var reset58=Btn51(editor,"Deshacer",231,219,124,37,()=>{});
        var remove58=Btn51(editor,"Quitar",16,219,95,37,()=>{});
        var save58=Btn51(editor,"Guardar asignación",388,219,210,37,()=>{});
        save58.BackColor=C(0x6751bf);
        var badge=Label51(canvas,"",420,8,185,30,12,true);
        badge.ForeColor=C(0x70ebd3);
        var title=Label51(editor,"",16,6,400,31,16,true);
        var summary=Label51(editor,"",402,7,198,30,13,true);
        var hint=Label51(editor,"",16,32,584,36,13,false);
        var flow=Label51(editor,"",18,69,580,25,12,true);
        flow.ForeColor=C(0x77e3dc);
        var names=Steps51.Values.ToArray();var ids=Steps51.Keys.ToArray();
        var picks=new List<ComboBox>();
        Func<string[]> selected=()=>picks.Where(b=>b.SelectedIndex>0).Select(b=>ids[b.SelectedIndex]).ToArray();
        var suggestions=new List<Control>();
        string[] actions58={"mic","play","switch","shot"};
        string[] captions58={"Micrófono","Play / pausa","Cambiar app","Captura"};
        for(int i=0;i<actions58.Length;i++){
            string id=actions58[i];
            var action=Btn51(editor,captions58[i],18+i*147,155,139,37,()=>picks[0].SelectedIndex=Array.IndexOf(ids,id));
            action.BackColor=C(0x2b3d56);suggestions.Add(action);
        }
        Action repaint=()=>{
            var actions=selected();
            flow.Text=actions.Length==0?"Añade hasta seis pasos en orden":actions.Length+" de 6 pasos   ·   "+(actions.Length==1?Steps51[actions[0]]:"Se ejecutan en orden numérico");
            int last=picks.FindLastIndex(b=>b.SelectedIndex>0);
            for(int i=0;i<steps58.Count;i++)foreach(var control in steps58[i])control.Visible=i<=last+1;
            foreach(var shortcut in suggestions)shortcut.Visible=last<0;
            remove58.Enabled=bindings51.ContainsKey(current);
            save58.Enabled=actions.Length>0&&(g604||current<20||current>25);
            reset58.Visible=!g604||current<11||current>25;
            identify58.Visible=g604&&current>=11&&current<=25;
            if(!loading){draft=true;summary.Text="●   Sin guardar";summary.ForeColor=C(0xffce90);}
        };
        for(int i=0;i<6;i++){
            int start=editor.Controls.Count;
            int x=16+i%2*298,y=96+i/2*39;
            Text54(editor,(i+1).ToString("00"),x,y+4,29,12,true,C(0xb7a5ff));
            var b=new ComboBox{Bounds=new Rectangle(x+29,y,253,30),DropDownStyle=ComboBoxStyle.DropDownList};
            editor.Controls.Add(b);b.Items.AddRange(names);picks.Add(b);
            Picker52(editor,b);steps58.Add(editor.Controls.Cast<Control>().Skip(start).Where(c=>c!=b).ToArray());b.SelectedIndexChanged+=delegate{repaint();};
        }
        Action refresh=()=>{
            loading=true;
            var spec=Map53[current];
            title.Text=MouseTitle60(current,g604);hint.Text=spec.hint;
            string[] steps;
            if(!bindings51.TryGetValue(current,out steps))steps=new string[0];
            summary.Text=armed51.Contains(current)?"●   Activa":steps.Length>0?"En conflicto":"Sin asignar";
            summary.ForeColor=armed51.Contains(current)?C(0x70ebd3):C(0xc8bbfe);
            foreach(var pair in keys){
                pair.Value.BackColor=pair.Key==current?C(0x7653db):bindings51.ContainsKey(pair.Key)?C(0x17615e):C(0x303650);
                pair.Value.FlatAppearance.BorderSize=pair.Key==current?1:0;
            }
            for(int i=0;i<6;i++)picks[i].SelectedIndex=i<steps.Length?Array.IndexOf(ids,steps[i]):0;
            repaint();
            if(current>=20&&current<=25&&!g604){
                hint.Text="G604 sin detectar. Puedes quitar la asignación anterior o volver a conectar el ratón.";
                save58.Enabled=false;
            }else if(spec.row>=1&&spec.row<=5){
                hint.Text=Keyboard60()+"   ·   La tecla sola conserva su función. El atajo se aplica a todos los teclados.";
            }
            draft=loading=false;
        };
        Func<bool> leave=()=>!draft||MessageBox.Show(body.FindForm(),"¿Descartar esta edición?","Luma",MessageBoxButtons.YesNo)==DialogResult.Yes;
        Action<int,int,int,int,int> add=(id,x,y,w,h)=>{
            var b=Btn51(canvas,MouseLabel60(id,g604),x,y,w,h,()=>{if(id!=current&&leave()){current=id;refresh();}});
            b.Font=new Font("Segoe UI",w<40?11:13,FontStyle.Bold,GraphicsUnit.Pixel);
            b.AccessibleName=MouseTitle60(id,g604);keys[id]=b;
            Info57(b,()=>MouseTitle60(id,g604));
            b.UseMnemonic=false;
            b.Paint+=(s,e)=>{
                var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
                bool chosen=id==current,assigned=bindings51.ContainsKey(id),hot=b.ClientRectangle.Contains(b.PointToClient(Cursor.Position));
                var tone=C(chosen?0xc9acff:assigned?0x71efda:hot?0x91c7ff:0x78839f);
                g.Clear(C(0x0f1221));
                using(var shape=Round(1,1,w-3,h-5,6))
                using(var fill=new LinearGradientBrush(b.ClientRectangle,C(chosen?0x9866f2:assigned?0x246963:hot?0x455378:0x3d465f),C(chosen?0x5b35af:assigned?0x173946:0x1d2132),90f))
                using(var outline=new Pen(A(chosen||hot?235:105,tone))){
                    g.FillPath(fill,shape);g.DrawPath(outline,shape);
                    if(assigned)using(var led=new SolidBrush(mint))g.FillEllipse(led,w-9,4,4,4);
                }
                Title54(g,MouseLabel60(id,g604),new Rectangle(2,0,w-4,h-3),w<40?11:13,chosen?Color.White:C(0xe7edff),true);
                if(b.Focused&&SystemInformation.MenuAccessKeysUnderlined)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(b.ClientRectangle,-3,-3));
            };
        };
        Action<int> page=null;
        page=n=>{
            if(!leave())return;
            canvas.SuspendLayout();
            canvas.Paint-=mouseDiagram60;
            foreach(Control c in canvas.Controls.Cast<Control>().ToArray())if(c!=badge)c.Dispose();
            keys.Clear();
            var labels=new[]{"Ratón","Teclado","Num y más","F directa"};
            for(int i=0;i<labels.Length;i++){
                int j=i;
                Btn51(canvas,labels[i],10+i*99,7,94,32,()=>page(j)).BackColor=n==i?C(0x63509e):C(0x26293e);
            }
            badge.Text=n==0?(g604?(receiver53>0?"●   LIGHTSPEED":"Identifica el receptor"):"●   Ratón de Windows"):n==3?"Una pulsación":"Ctrl + Alt + tecla";
            if(n==1||n==2)hint.AccessibleDescription=Keyboard60();
            if(n==0){
                canvas.Paint+=mouseDiagram60;
                if(!g604){
                    add(11,365,117,70,40);add(12,440,117,70,40);
                    // Keep old assignments removable when the mouse is disconnected.
                    foreach(int id in Enumerable.Range(20,6).Where(bindings51.ContainsKey))
                        add(id,260+(id-20)*55,198,52,27);
                }
                for(int j=g604?0:2;j<(g604?15:9);j++)add(j+11,MouseX53[j],MouseY53[j],j>=9?50:41,32);
            }else if(n==2){
                for(int r=6;r<=8;r++){
                    int q=0;
                    foreach(int id in Enumerable.Range(0,Map53.Length).Where(k=>Map53[k].row==r)){
                        if(r==6)add(id,19+q%3*68,58+q/3*41,64,38);
                        if(r==8)add(id,238+q%2*85,58+q/2*41,81,38);
                        if(r==7){
                            int[] slots={0,1,2,3,7,4,5,6,8,9,10,12,13,14,16,18};
                            int pos=slots[q];
                            add(id,425+pos%4*44,50+pos/4*35,q==14?85:41,q==4?67:32);
                        }
                        q++;
                    }
                }
                Label51(canvas,"Navegación",25,181,165,29,12,true);
                Label51(canvas,"Multimedia",243,181,140,29,12,true);
            }else{
                int first=n==1?0:9,last=n==1?5:9;
                for(int row=first;row<=last;row++){
                    var entries=Enumerable.Range(0,Map53.Length).Where(k=>Map53[k].row==row).OrderBy(k=>k==26?-1:k).ToArray();
                    int px=12+(row==4?27:row==5?102:0);
                    for(int j=0;j<entries.Length;j++){
                        int w=row==0?43:row==1?(j==13?72:40):row==2?(j==0?62:44):row==3?(j==0||j==13?62:39):row==4?44:row==5?(j==0?324:44):54;
                        if(row==0&&(j==1||j==5||j==9))px+=10;
                        if(row==4&&j==11)px+=30;
                        add(entries[j],px,46+(row-first)*30,w-3,n==1?29:39);
                        px+=w;
                    }
                }
                if(n==3)Label51(canvas,"F1 a F11 sustituyen su función mientras Luma está abierta.\nF12 está reservada por Windows.",22,100,560,88,14,false);
            }
            current=keys.Keys.First();refresh();canvas.ResumeLayout();canvas.Invalidate();
        };
        Action<bool> save=remove=>{
            if(detected53!=null)return;
            var value=selected();
            if(!remove&&!ValidMacro51(current,value)){summary.Text="Elige una acción";return;}
            if(current>=20&&current<=25&&!remove&&!G60460){badge.Text="Reconecta G604";return;}
            if(current>=20&&current<=22&&receiver53==0&&!remove){badge.Text="Pulsa Identificar";return;}
            string[] old;
            bool had=bindings51.TryGetValue(current,out old);
            if(remove)bindings51.Remove(current);else bindings51[current]=value;
            try{
                Bind51();
                if(!remove&&!armed51.Contains(current))throw new Exception("Windows reservó este atajo");
                using(var k=Registry.CurrentUser.CreateSubKey(key))k.SetValue("Hotkeys51",bindings51.Select(p=>p.Key+"|"+string.Join("|",p.Value)).ToArray(),RegistryValueKind.MultiString);
                refresh();
            }catch{
                if(had)bindings51[current]=old;else bindings51.Remove(current);
                Bind51();summary.Text="No disponible";
            }
        };
        remove58.Click+=delegate{save(true);};
        Btn51(editor,"Detener",119,219,102,37,()=>{generation51++;});
        identify58.Click+=delegate{IdentifyMouse53(badge);};reset58.Click+=delegate{refresh();};
        save58.Click+=delegate{save(false);};
        hint.AutoEllipsis=false;hint.BackColor=title.BackColor=flow.BackColor=summary.BackColor=badge.BackColor=Color.Transparent;
        page(0);
    }
}
