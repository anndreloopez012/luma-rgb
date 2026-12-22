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
        add(0,0xe80f,"Mi inicio","Continuar jugando y accesos","inicio continuar portada recientes",HomeScreen129);
        add(0,0xe73e,"Preparar partida","Sonido, puestos y conexión","chequeo mandos amigos local streaming prueba antes",Prepare152);
        add(0,0xe8f1,"Mis juegos","Biblioteca y favoritos","steam epic gog xbox recientes instalados juegos playnite",()=>Navigate57(3));
        add(0,0xe896,"Descargas","Progreso y actualizaciones","steam epic gog xbox cola actividad instalaciones pendientes",()=>OpenCentro145(false));
        add(0,0xeb9f,"Momentos","Capturas y vídeos por juego","galeria historial clips grabaciones imagenes fotos steam game bar",()=>OpenCentro145(true));
        add(0,0xe7fc,"Consola","Playnite a pantalla completa","tiendas amigos logros mando",()=>Launch42("console"));
        add(0,0xe80a,"Deck","Botones, widgets y acciones","editar favoritos aplicaciones",EditDeck);
        add(0,0xe77b,"Perfiles inteligentes","Por juego o al conectar audio","energia automatizaciones perfiles auriculares inmersion",OpenSmart115);
        add(0,0xe950,"Emuladores","Consolas, mandos e idioma","juegos switch eden firmware actualizaciones llaves",()=>RunModule110("Emulators110"));
        add(0,0xe839,"Streaming",edition110.handheld?"Recibir juegos en esta PC":"Compartir con Moonlight","transmision sunshine winpollo",()=>RunModule110("Stream110"));
        add(0,0xe74e,"Partidas","Carpetas y copias portátiles","saves usb guardadas disco",()=>RunModule110("Saves110"));
        add(0,0xeda2,"Almacenamiento","Discos, juegos y versiones","espacio mover duplicados copias conflictos partidas memoria usb",OpenStorage125);
        add(0,0xe9d9,"Rendimiento","Sesiones, batería y consejos","analisis fps tiempos de fotograma historial",OpenPerformance128);
        add(0,0xe9d9,"Monitor","Rendimiento en tiempo real","fps memoria cpu gpu temperaturas temperatura monitor",()=>Navigate57(1));
        add(1,0xe713,"Experiencia","Inicio, lectura y movimiento","accesibilidad animar audio sonido intro arranque",Preferences129);
        add(1,0xe708,"Modo noche","Luz, pantalla y volumen","noche brillo horario silencioso nocturno automático",OpenNight145);
        add(1,0xe790,"Apariencia","Paletas e iconos del mando","tema colores interfaz",Appearance62);
        add(1,0xe8a7,"Modos rápidos","Juego, cine, trabajo y más","herramientas presets programacion nocturno competitivo",()=>Navigate57(4));
        if(rgb){
            add(1,0xe790,"Galería de escenas","Probar, guardar e importar","compartir comunidad luz paleta colores plantilla escena galeria",OpenGallery152);
            add(1,0xe793,"Iluminación","Color, intensidad y pantalla","rgb luces sincronizar",()=>Navigate57(0));
            add(1,0xe7f4,"Vista 3D","Zonas del equipo","personalizar gabinete",OpenModel);
            add(1,0xe734,"Efectos","Color y movimiento","animaciones ondas arcoiris",EffectsMenu);
            add(1,0xe71d,"Luz reactiva","Sonido, sensores y eventos","escenas musica",OpenPanel);
            add(1,0xe772,"Hardware RGB","Controladores de iluminación","openrgb memoria ram",HardwareMenu);
        }
        add(1,0xe8f1,"Catálogo","Recursos de Luma","coleccion plantillas",Catalog80);
        add(2,0xe767,"Audio","Perfiles, ecualizador y sincronía","sonido salidas latencia altavoces bluetooth auriculares volumen",OpenAudio113);
        if(edition110.Has("controllers"))add(2,0xe7fc,"Mando","Botones, vibración y calibración","sensibilidad xbox playstation nintendo giroscopio",OpenPad61);
        if(edition110.Has("controllers"))add(2,0xe716,"Sala de jugadores","Orden, prueba e identificación","mando mandos jugador multijugador cooperativo puestos vibracion localizar",OpenRoom152);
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
        add(3,0xe713,"Tu primera partida","Asistente del equipo","configurar instalar bienvenida inicio configuracion inicial",Tour80);
        add(3,0xe74c,"Centro de módulos","Elegir, añadir o reparar","instalar desactivar quitar complementos",Modules123);
        add(3,0xe8b7,"Cambiar de PC","Exportar e importar tu espacio","migrar copiar portatil respaldo transferir",Transfer125);
        add(3,0xe8a5,"Guía de Luma","Manual local sin conexión","documentacion instrucciones",Guide116);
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
                        if(page.action!=OpenAudio113&&page.action!=OpenSmart115&&!Home57())return;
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
            this.links=links;shelf=Math.Max(0,Math.Min(first,shelves115.Length-1));
            BackColor=Studio117.Base;ForeColor=Studio117.Paper;ClientSize=new Size(884,540);Text="Luma · Menú";
            DoubleBuffered=true;AutoScaleMode=AutoScaleMode.None;Font=new Font("Segoe UI",14,GraphicsUnit.Pixel);
            var rail=new Panel{Bounds=new Rectangle(1,1,207,538),BackColor=Studio117.Tile};Controls.Add(rail);
            Radius53(rail,17);
            rail.Paint+=(o,e)=>{
                var g=e.Graphics;
                Studio117.Plate(g,rail.ClientRectangle,Studio117.Tint(Studio117.Tile,Studio117.Violet,11),Studio117.Tile,Studio117.Border,17);
                Studio117.Glyph(g,0xe700,new Rectangle(15,20,31,36),21,Studio117.Violet);
                Studio117.Text(g,"Explorar",new Rectangle(53,12,144,49),23,Studio117.Paper,true);
                Ribbon56(g,20,78,165,26,Studio117.Violet,Studio117.Sea,.4);
                Studio117.Plate(g,new Rectangle(16,411,96,36),C(0x29293b),C(0x202234),C(0x47435b),10);
                Studio117.Text(g,"Ctrl + K",new Rectangle(16,411,96,36),15,Studio117.Violet,true,true);
                Studio117.Text(g,"Busca desde cualquier pantalla de Luma.",new Rectangle(18,450,171,66),14,Studio117.Dim,false,false,true);
            };
            for(int i=0;i<4;i++){
                int group=i;
                var b=new StudioButton117(rail,shelves115[i],10,109+i*65,187,54,()=>{shelf=group;search.Clear();ShowLinks();});
                b.RenderContent=(g,hot)=>{
                    var tone=glows115[group];bool selected=search.Text.Trim()==""&&shelf==group;
                    var wash=Studio117.Tint(Studio117.Tile,tone,selected?26:hot?13:3);
                    Studio117.Plate(g,b.ClientRectangle,wash,Studio117.Tint(Studio117.Tile,tone,selected?10:1),hot?tone:selected?A(128,tone):Studio117.Border,12);
                    Studio117.Glyph(g,symbols115[group],new Rectangle(8,7,34,40),19,tone);
                    Studio117.Text(g,b.Text,new Rectangle(48,5,132,44),15,selected?Color.White:Studio117.Dim,true);
                };nav[i]=b;
            }
            var input=new Panel{Bounds=new Rectangle(226,2,655,54),BackColor=Studio117.Tile};
            Controls.Add(input);Radius53(input,14);
            input.Paint+=(o,e)=>{
                Studio117.Plate(e.Graphics,input.ClientRectangle,input.BackColor,input.BackColor,input.ContainsFocus?C(0x685c99):Studio117.Border,14);
                Studio117.Glyph(e.Graphics,0xe721,new Rectangle(12,4,36,46),19,Studio117.Sea);
                Studio117.Text(e.Graphics,"Buscar",new Rectangle(51,6,71,42),15,Studio117.Sea,true);
            };
            search=new TextBox{Bounds=new Rectangle(125,15,408,26),AccessibleName="Buscar por nombre o función",BorderStyle=BorderStyle.None,BackColor=input.BackColor,ForeColor=Color.White,Font=new Font("Segoe UI",17,GraphicsUnit.Pixel)};
            input.Controls.Add(search);
            var cue=Label51(input,"Escribe una función, dispositivo o ajuste",124,6,409,42,16,false);
            cue.BackColor=input.BackColor;cue.BringToFront();
            cue.Click+=delegate{search.Focus();cue.Hide();};
            search.GotFocus+=delegate{cue.Hide();input.Invalidate();};
            search.LostFocus+=delegate{cue.Visible=search.TextLength==0;input.Invalidate();};
            new StudioButton117(input,"Limpiar",548,8,98,38,()=>{search.Clear();FocusSearch();}){BackColor=C(0x292d40)};
            title=Label51(this,"",226,65,340,46,23,true);
            hint=Label51(this,"",574,71,305,34,14,false);hint.TextAlign=ContentAlignment.MiddleRight;
            body=new Panel{Bounds=new Rectangle(226,120,658,418),AutoScroll=true,BackColor=BackColor};Studio117.Scroll(body);Controls.Add(body);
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
            foreach(var b in nav)b.Invalidate();
            var result=links.Where(l=>term.Length==0?l.group==shelf:l.Matches(term)).ToArray();
            title.Text=term==""?shelves115[shelf]:"Resultados";
            hint.Text=term==""?result.Length+" opciones":result.Length==0?"Sin coincidencias":result.Length==1?"1 resultado    ·    Enter para abrir":result.Length+" resultados    ·    Enter para abrir";
            body.SuspendLayout();body.AutoScrollPosition=Point.Empty;
            while(body.Controls.Count>0)body.Controls[0].Dispose();
            if(result.Length==0)Label51(body,"Prueba con «sonido», «mando» o «actualizar».",6,18,612,60,16,false);
            int w=(body.Width-12-(result.Length>8?SystemInformation.VerticalScrollBarWidth+3:0))/2;
            for(int i=0;i<result.Length;i++){
                var link=result[i];
                var tint=glows115[link.group];
                var b=new StudioButton117(body,"",(i%2)*(w+10),(i/2)*106,w,96,()=>{action=link.open;Close();});
                b.AccessibleName=link.name;b.AccessibleDescription=link.detail;b.TabIndex=i;
                b.RenderContent=(g,hot)=>{
                    var start=Studio117.Tint(Studio117.Tile,tint,hot?24:11);
                    Studio117.Plate(g,b.ClientRectangle,start,Studio117.Tile,hot?tint:A(75,tint),16);
                    Studio117.Badge(g,link.glyph,14,26,44,tint);
                    Studio117.Text(g,link.name,new Rectangle(70,11,w-98,34),17,Studio117.Paper,true);
                    Studio117.Text(g,link.detail,new Rectangle(70,42,w-84,41),14,Studio117.Dim,false,false,true);
                    Studio117.Glyph(g,0xe76c,new Rectangle(w-28,12,19,30),12,tint);
                };
            }
            body.ResumeLayout();
        }
    }
}
