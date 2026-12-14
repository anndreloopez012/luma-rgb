using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;

partial class Luz {
    const int MenuTab115=118;
    internal sealed class Link115 {
        internal string name,detail,words;
        internal int group,glyph;
        internal Action open;
        internal bool Matches(string query){
            var search=CultureInfo.GetCultureInfo("es").CompareInfo;
            string label=name+" "+detail+" "+words;
            return query.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries).All(word=>
                search.IndexOf(label,word,CompareOptions.IgnoreNonSpace|CompareOptions.IgnoreCase)>=0);
        }
    }
    static readonly string[] shelves115={"Jugar","Personalizar","Dispositivos","Sistema"};
    static readonly int[] symbols115={0xe7fc,0xe790,0xe772,0xe713};
    static readonly Color[] glows115={C(0xb3a6ff),C(0xff9dcb),C(0x73efd9),C(0x86bfff)};
    Link115[] Sections115(){
        var all=new List<Link115>();
        Action<int,int,string,string,string,Action> add=(g,i,title,copy,terms,go)=>
            all.Add(new Link115{group=g,glyph=i,name=title,detail=copy,words=terms,open=go});
        bool rgb=edition110.Has("lighting"),mobile=edition110.Has("mobile");
        add(0,0xe8f1,"Mis juegos","Biblioteca y favoritos","steam epic gog xbox recientes instalados juegos playnite",()=>Navigate57(3));
        add(0,0xe7fc,"Consola","Playnite a pantalla completa","tiendas amigos logros mando",()=>Launch42("console"));
        add(0,0xe80a,"Deck","Botones, widgets y acciones","editar favoritos aplicaciones",EditDeck);
        add(0,0xe77b,"Perfiles inteligentes","Por juego o al conectar audio","energia automatizaciones perfiles auriculares inmersion",OpenSmart115);
        add(0,0xe950,"Emuladores","Consolas, mandos e idioma","juegos switch eden firmware actualizaciones llaves",()=>RunModule110("Emulators110"));
        add(0,0xe839,"Streaming",edition110.handheld?"Recibir juegos en esta PC":"Compartir con Moonlight","transmision sunshine winpollo",()=>RunModule110("Stream110"));
        add(0,0xe74e,"Partidas","Carpetas y copias portátiles","saves usb guardadas disco",()=>RunModule110("Saves110"));
        add(0,0xe9d9,"Monitor","Rendimiento en tiempo real","fps memoria cpu gpu temperaturas temperatura monitor",()=>Navigate57(1));
        add(1,0xe790,"Apariencia","Paletas e iconos del mando","tema colores interfaz",Appearance62);
        add(1,0xe8a7,"Modos rápidos","Juego, cine, trabajo y más","herramientas presets programacion nocturno competitivo",()=>Navigate57(4));
        if(rgb){
            add(1,0xe793,"Iluminación","Color, intensidad y pantalla","rgb luces sincronizar",()=>Navigate57(0));
            add(1,0xe7f4,"Vista 3D","Zonas del equipo","personalizar gabinete",OpenModel);
            add(1,0xe734,"Efectos","Color y movimiento","animaciones ondas arcoiris",EffectsMenu);
            add(1,0xe71d,"Luz reactiva","Sonido, sensores y eventos","escenas musica",OpenPanel);
            add(1,0xe772,"Hardware RGB","Controladores de iluminación","openrgb memoria ram",HardwareMenu);
        }
        add(1,0xe8f1,"Catálogo","Recursos de Luma","coleccion plantillas",Catalog80);
        add(2,0xe767,"Audio","Perfiles, ecualizador y sincronía","sonido salidas latencia altavoces bluetooth auriculares volumen",OpenAudio113);
        if(edition110.Has("controllers"))add(2,0xe7fc,"Mando","Botones, vibración y calibración","sensibilidad xbox playstation nintendo giroscopio",OpenPad61);
        add(2,0xe765,"Periféricos","Teclado, mouse y micrófono","raton macros botones microfonos auriculares",Devices51);
        if(mobile)add(2,0xe8ea,"Conectar móvil","Vínculos, QR y permisos","telefono celular dispositivos app red pwa",ShowHub);
        add(2,0xe7f4,"Mi equipo","Edición y módulos instalados","pc hardware portatil",OpenModules110);
        if(edition110.handheld){
            add(2,0xe945,"Energía","Batería y cargador","rendimiento portatil",()=>{OpenModules110();OpenEnergy110();});
            add(2,0xe793,"Luz de la consola","Iluminación compatible","rgb portatil",()=>RunModule110("Lamp110"));
        }
        add(3,0xe9d9,"Diagnóstico","Estado y recomendaciones","fallos reparar logs salud",ShowHealth80);
        add(3,0xe9d5,"Pruebas de equipo","Mando, widget y emulación","verificar compatibilidad game bar generar informe",OpenVerify115);
        add(3,0xe895,"Mantenimiento","Actualizaciones y copias","actualizar update version ayuda restaurar respaldo seguridad",Maintenance80);
        add(3,0xe713,"Configuración inicial","Asistente del equipo","configurar instalar bienvenida inicio",Tour80);
        add(3,0xe8a5,"Guía de Luma","Manual local sin conexión","documentacion instrucciones",()=>{
            string file=System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Guia-Luma.txt");
            if(System.IO.File.Exists(file))System.Diagnostics.Process.Start(file);
            else Maintenance80();
        });
        return all.ToArray();
    }
    int lastShelf115;
    async void Explore115(){
        Reveal();
        if(Current57==MenuTab115){
            var shown=Front57.View as ExplorePage115;if(shown!=null)shown.FocusSearch();return;
        }
        using(var page=new ExplorePage115(Sections115(),lastShelf115)){
            page.Icon=Icon;
            if(standalone57)page.ShowDialog(this);else await Page57(page,MenuTab115);
            lastShelf115=page.shelf;
            if(page.action!=null&&!IsDisposed&&!Disposing){
                BeginInvoke(new Action(()=>{
                    try{
                        if(!Home57())return;
                        Reveal();page.action();
                    }catch(Exception){MessageBox.Show(this,"Revisa si el módulo está instalado y disponible.","Luma");}
                }));
            }
        }
    }
    void MenuTray115(ContextMenuStrip ctx){
        ctx.Items.Add("Abrir Luma",null,delegate{Reveal();});
        ctx.Items.Add("Explorar Luma   ·   Ctrl + K",null,delegate{Explore115();});
        ctx.Items.Add(new ToolStripSeparator());
        ctx.Items.Add("Perfiles inteligentes…",null,delegate{OpenSmart115();});
        ctx.Items.Add("Audio…",null,delegate{OpenAudio113();});
        if(edition110.Has("mobile"))ctx.Items.Add("Conectar móvil…",null,delegate{ShowHub();});
        var items=Sections115();
        for(int i=0;i<shelves115.Length;i++){
            var group=new ToolStripMenuItem(shelves115[i]);
            var menu=DarkMenu();
            foreach(var item in items.Where(it=>it.group==i&&it.open!=OpenAudio113&&it.open!=OpenSmart115&&it.open!=ShowHub)){
                var chosen=item;
                menu.Items.Add(item.name,null,delegate{Reveal();if(Home57())chosen.open();});
            }
            group.DropDown=menu;ctx.Items.Add(group);
        }
        if(edition110.Has("lighting"))ctx.Items.Add("Personalizar zonas…",null,delegate{Reveal();if(Home57())Edit(0);});
    }
    internal sealed class ExplorePage115:Form {
        readonly Link115[] links;
        readonly Button[] nav=new Button[4];
        readonly TextBox search;
        readonly Panel body;
        readonly Label title,hint;
        internal Action action;
        internal int shelf;
        internal void FocusSearch(){search.Focus();search.SelectAll();}
        internal ExplorePage115(Link115[] links,int first){
            this.links=links;shelf=first;
            BackColor=C(0x101423);ForeColor=Color.White;ClientSize=new Size(884,540);Text="Luma · Menú";
            DoubleBuffered=true;AutoScaleMode=AutoScaleMode.None;Font=new Font("Segoe UI",14,GraphicsUnit.Pixel);
            var rail=new Panel{Bounds=new Rectangle(0,4,212,530),BackColor=C(0x191e31)};Controls.Add(rail);
            Label51(rail,"Explorar",16,11,184,48,26,true);
            Label51(rail,"TODO LUMA",18,62,172,26,12,true).ForeColor=glows115[2];
            for(int i=0;i<4;i++){
                int group=i;
                var b=Btn51(rail,shelves115[i],10,107+i*65,191,54,()=>{shelf=group;search.Clear();ShowLinks();});
                b.Padding=new Padding(37,0,0,0);b.TextAlign=ContentAlignment.MiddleLeft;
                b.Paint+=(o,e)=>{
                    using(var f=new Font("Segoe MDL2 Assets",19,GraphicsUnit.Pixel))
                    using(var ink=new SolidBrush(glows115[group]))e.Graphics.DrawString(((char)symbols115[group]).ToString(),f,ink,10,16);
                };nav[i]=b;
            }
            Label51(rail,"Ctrl + K",19,420,170,28,17,true).ForeColor=glows115[0];
            Label51(rail,"Busca desde cualquier pantalla de Luma.",19,453,169,61,14,false);
            var input=new Panel{Bounds=new Rectangle(228,4,652,55),BackColor=C(0x222b44)};
            Controls.Add(input);
            var lens=Label51(input,((char)0xe721).ToString(),15,6,36,42,18,false);
            lens.Font=new Font("Segoe MDL2 Assets",20,GraphicsUnit.Pixel);lens.ForeColor=glows115[2];
            Label51(input,"Buscar",48,5,75,44,15,true).ForeColor=glows115[2];
            search=new TextBox{Bounds=new Rectangle(122,16,425,31),AccessibleName="Buscar por nombre o función",BorderStyle=BorderStyle.None,BackColor=input.BackColor,ForeColor=Color.White,Font=new Font("Segoe UI",17,GraphicsUnit.Pixel)};
            input.Controls.Add(search);
            var cue=Label51(input,"Escribe una función, un dispositivo o un ajuste",121,6,420,43,15,false);
            cue.BringToFront();cue.Click+=delegate{search.Focus();cue.Hide();};
            search.GotFocus+=delegate{cue.Hide();};
            search.LostFocus+=delegate{cue.Visible=search.TextLength==0;};
            Btn51(input,"Limpiar",562,11,80,33,()=>{search.Clear();FocusSearch();});
            title=Label51(this,"",230,70,386,41,23,true);
            hint=Label51(this,"",614,74,263,32,13,false);hint.TextAlign=ContentAlignment.MiddleRight;
            body=new Panel{Bounds=new Rectangle(228,120,656,416),AutoScroll=true,BackColor=BackColor};Controls.Add(body);
            search.TextChanged+=delegate{cue.Visible=search.TextLength==0&&!search.Focused;ShowLinks();};
            search.KeyDown+=(o,e)=>{
                if(e.KeyCode!=Keys.Enter&&e.KeyCode!=Keys.Down)return;
                var b=body.Controls.OfType<Button>().FirstOrDefault();if(b==null)return;
                e.Handled=true;e.SuppressKeyPress=true;if(e.KeyCode==Keys.Enter)b.PerformClick();else b.Focus();
            };
            Shown+=delegate{FocusSearch();};
            ShowLinks();
        }
        void ShowLinks(){
            string term=search.Text.Trim();
            for(int i=0;i<4;i++)nav[i].BackColor=term==""&&shelf==i?C(0x4b407f):C(0x20273c);
            var result=links.Where(l=>term.Length==0?l.group==shelf:l.Matches(term)).ToArray();
            title.Text=term==""?shelves115[shelf]:"Resultados";
            hint.Text=term==""?"Selecciona una opción":result.Length+" coincidencias   ·   Enter para abrir";
            body.SuspendLayout();body.AutoScrollPosition=Point.Empty;
            while(body.Controls.Count>0)body.Controls[0].Dispose();
            if(result.Length==0)Label51(body,"Prueba con «sonido», «mando» o «actualizar».",6,18,612,60,16,false);
            int w=result.Length>8?309:320;
            for(int i=0;i<result.Length;i++){
                var link=result[i];
                var tint=glows115[link.group];
                var b=Btn51(body,"",(i%2)*(w+10),(i/2)*105,w,94,()=>{action=link.open;Close();});
                b.BackColor=C(0x1c2339);b.AccessibleName=link.name;b.AccessibleDescription=link.detail;
                b.TabIndex=i;
                b.Paint+=(sender,e)=>{
                    var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
                    using(var left=new LinearGradientBrush(b.ClientRectangle,A(b.Focused?64:30,tint),A(0,tint),0f))g.FillRectangle(left,b.ClientRectangle);
                    using(var ink=new SolidBrush(A(30,tint)))g.FillEllipse(ink,11,25,42,42);
                    using(var f=new Font("Segoe MDL2 Assets",21,GraphicsUnit.Pixel))
                    using(var ink=new SolidBrush(tint))g.DrawString(((char)link.glyph).ToString(),f,ink,18,36);
                    Title54(g,link.name,new Rectangle(62,12,w-81,34),16,Color.White,false);
                    Title54(g,link.detail,new Rectangle(62,43,w-75,40),13,C(0xc9d4e8));
                    using(var pen=new Pen(A(156,tint),1.6f))g.DrawLines(pen,new[]{new Point(w-20,19),new Point(w-16,23),new Point(w-20,27)});
                };
            }
            body.ResumeLayout();
        }
    }
}
