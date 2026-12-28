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
    static readonly string[] shelves115={"Jugar","Controles","Ambiente","Personalizar","Mi PC","Sistema"};
    static readonly int[] symbols115={0xe7fc,0xe772,0xe793,0xe790,0xe7f4,0xe713};
    static readonly Color[] glows115={C(0x86eadd),C(0xb5adff),C(0xffaecc),C(0xffc785),C(0x83caff),C(0x9cd4b0)};
    Link115[] Sections115(){
        var all=new List<Link115>();
        Action<int,int,string,string,string,Action> add=(g,i,title,copy,terms,go)=>
            all.Add(new Link115{group=g,glyph=i,name=title,detail=copy,words=terms,open=go});
        bool rgb=edition110.Has("lighting"),mobile=edition110.Has("mobile"),pad=edition110.Has("controllers");
        #if !LUMA_PARITY
        bool console=System.IO.File.Exists(PlaynitePath);
        #endif
        add(0,0xe7fc,"Biblioteca","Jugar a pantalla completa en Luma","consola jugar amigos logros tienda sofa salón nativa",OpenNative159);
        #if !LUMA_PARITY
        if(console)add(5,0xe8f1,"Playnite","Abrir el lanzador clásico","alternativa compatibilidad clásico",()=>Route154("Classic"));
        #endif
        add(3,0xe8f1,"Mis juegos","Buscar en la biblioteca y favoritos","steam epic gog xbox recientes instalados juegos playnite",()=>Navigate57(3));
        add(0,0xe73e,"Preparar partida","Revisar mandos, sonido y conexión","chequeo jugadores amigos local streaming prueba antes",Prepare152);
        add(0,0xe839,"Streaming",edition110.handheld?"Recibir juegos del escritorio":"Compartir juegos con Moonlight","transmision sunshine winpollo",()=>RunModule110("Stream110"));
        add(0,0xe950,"Emuladores","Consolas, mandos e idioma","juegos switch eden firmware actualizaciones llaves",()=>RunModule110("Emulators110"));
        add(0,0xe74e,"Partidas guardadas","Carpetas y copias portátiles","saves usb guardadas disco",()=>RunModule110("Saves110"));
        add(0,0xe896,"Descargas","Progreso de tus instalaciones","steam epic gog xbox cola actividad actualizaciones pendientes",()=>OpenCentro145(false));
        add(0,0xeb9f,"Momentos","Capturas y vídeos de tus juegos","galeria historial clips grabaciones imagenes fotos steam game bar",()=>OpenCentro145(true));

        add(1,0xe71d,"Aplicaciones rápidas","Cuatro apps en el menú derecho","programas acceso directo atajos favoritos menú derecho",QuickEditor155);
        add(1,0xe765,"Teclado y mouse","Asignar botones, teclas y macros","raton configurar atajos acciones",Teclado154);
        if(pad)add(1,0xe7fc,"Mando","Botones, vibración y calibración","sensibilidad xbox playstation nintendo giroscopio",OpenPad61);
        if(pad)add(1,0xe716,"Sala de jugadores","Identificar y ordenar los mandos","mando mandos jugador multijugador cooperativo puestos vibracion localizar",OpenRoom152);
        add(1,0xe767,"Audio","Salidas, perfiles y ecualizador","sonido sincronía latencia altavoces bluetooth auriculares volumen",OpenAudio113);
        add(1,0xe772,"Periféricos","Accesorios, luces y micrófonos","raton teclado dispositivos microfonos auriculares",Devices51);
        add(1,0xe80a,"Deck","Diseñar botones y widgets","editar favoritos aplicaciones telefono accesos",EditDeck);
        if(mobile)add(1,0xe8ea,"Conectar móvil","Código QR, vínculos y permisos","telefono celular dispositivos app red pwa",ShowHub);

        if(rgb){
            add(2,0xe793,"Iluminación","Color, brillo y sincronización","rgb luces intensidad pantalla",()=>Navigate57(0));
            add(2,0xe790,"Galería de escenas","Probar y compartir paletas","compartir comunidad luz paleta colores plantilla escena galeria importar exportar",OpenGallery152);
            add(2,0xe7f4,"Vista 3D","Personalizar zonas del equipo","personalizar gabinete",OpenModel);
            add(2,0xe734,"Efectos","Color y movimiento","animaciones ondas arcoiris",EffectsMenu);
            add(2,0xe71d,"Luz reactiva","Sonido, sensores y eventos","escenas musica panel rapido",OpenPanel);
            add(2,0xe772,"Hardware RGB","Controladores de iluminación","openrgb memoria ram",HardwareMenu);
        }
        add(2,0xe708,"Modo noche","Luz, pantalla y volumen","noche brillo horario silencioso nocturno automático",OpenNight145);
        if(edition110.handheld&&rgb)add(2,0xe793,"Luz de la consola","Iluminación compatible","rgb portatil",()=>RunModule110("Lamp110"));

        add(3,0xe77b,"Perfiles inteligentes","Reglas por juego o dispositivo","energia automatizaciones perfiles auriculares inmersion",OpenSmart115);
        add(3,0xe8a7,"Modos rápidos","Juego, cine y trabajo","herramientas presets programacion nocturno competitivo",()=>Navigate57(4));
        add(3,0xe790,"Apariencia","Colores e iconos del mando","tema paletas interfaz",Appearance62);
        add(3,0xe713,"Experiencia","Inicio, lectura y movimiento","accesibilidad animar audio sonido intro arranque",Preferences129);
        add(3,0xe80f,"Panel","Configurar el equipo y los accesos","inicio portada escritorio atajos personalizar",HomeScreen129);
        add(3,0xe8f1,"Catálogo","Recursos de Luma","coleccion plantillas",Catalog80);

        add(4,0xe9d9,"Monitor","Rendimiento en tiempo real","fps memoria cpu gpu temperaturas temperatura monitor",()=>Navigate57(1));
        add(4,0xe9d2,"Rendimiento","Historial de sesiones y consejos","analisis fps tiempos de fotograma historial batería",OpenPerformance128);
        add(4,0xeda2,"Almacenamiento","Discos, juegos y versiones","espacio mover duplicados copias conflictos partidas memoria usb",OpenStorage125);
        add(4,0xe7f4,"Mi equipo","Edición y módulos instalados","pc hardware portatil",OpenModules110);
        add(4,0xe701,"Wi-Fi","Conexión y redes guardadas","wifi red inalambrica internet",()=>QuickSystem159("wifi"));
        add(4,0xe702,"Bluetooth","Vincular y consultar dispositivos","inalambrico accesorios mando",()=>QuickSystem159("bluetooth"));
        add(4,0xe7f4,"Proyectar","Pantallas y conexión inalámbrica","miracast tv duplicar extender hdmi",()=>QuickSystem159("cast"));
        add(4,0xe945,"Energía","Modos y perfiles por juego","rendimiento portatil bateria watts vatios tdp",OpenEnergy110);

        add(5,0xe9d9,"Diagnóstico","Estado y recomendaciones","fallos reparar logs salud",ShowHealth80);
        add(5,0xe895,"Mantenimiento","Actualizaciones y copias","actualizar update version ayuda restaurar respaldo seguridad",Maintenance80);
        add(5,0xe74c,"Centro de módulos","Añadir o reparar componentes","instalar desactivar quitar complementos",Modules123);
        add(5,0xe9d5,"Pruebas de equipo","Mando, widget y emulación","verificar compatibilidad game bar generar informe",OpenVerify115);
        add(5,0xe8b7,"Cambiar de PC","Exportar o importar tus ajustes","migrar copiar portatil respaldo transferir",Transfer125);
        add(5,0xe713,"Tu primera partida","Asistente de configuración","configurar instalar bienvenida inicio configuracion inicial",Tour80);
        add(5,0xe8a5,"Guía de Luma","Manual local sin conexión","documentacion instrucciones ayuda",Guide116);
        return all.ToArray();
    }
    int lastShelf115;
    void Explore115(){Explore153(false);}
    async void Explore153(bool focusSearch){
        Reveal();
        if(Current57==MenuTab115){
            var shown=Front57.View as ExplorePage115;if(shown!=null)shown.FocusSearch();return;
        }
        using(var page=new ExplorePage115(Sections115(),lastShelf115)){
            page.Icon=Icon;
            if(focusSearch)page.Shown+=delegate{page.BeginInvoke(new Action(()=>{if(!page.IsDisposed)page.FocusSearch();}));};
            if(standalone57)page.ShowDialog(this);else await Page57(page,MenuTab115);
            lastShelf115=page.shelf;
            if(page.action!=null&&!IsDisposed&&!Disposing){
                BeginInvoke(new Action(()=>{
                    try{
                        var panel=Front57==null?null:Front57.View as StartPage129;
                        if(panel!=null){panel.GoTo129(page.action);return;}
                        if(page.action!=OpenAudio113&&page.action!=OpenSmart115&&!Home57())return;
                        Reveal();page.action();
                    }catch(Exception){MessageBox.Show(this,"Revisa si el módulo está instalado y disponible.","Luma");}
                }));
            }
        }
    }
    void MenuTray115(ContextMenuStrip ctx){
        ctx.Items.Add("Abrir Luma",null,delegate{OpenWindow153();});
        ctx.Items.Add("Luma · Biblioteca nativa",null,delegate{OpenNative159();});
        ctx.Items.Add("Buscar en Luma   ·   Ctrl + K",null,delegate{Explore153(true);});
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
    internal sealed partial class ExplorePage115:Form {
        const int size153=8;
        readonly Link115[] links;
        readonly Button[] nav=new Button[shelves115.Length];
        readonly TextBox search;
        readonly Panel body;
        readonly Label title,hint,legend153;
        readonly StudioButton117 less153,more153,clear153;
        internal Action action;
        internal int shelf,page153,pages153;
        void BackExplore154(){
            var app=TopLevelControl as Luz;
            if(app!=null&&app.Front57!=null&&app.Front57.View==this)app.Back57();
            else Close();
        }
        internal void FocusSearch(){if(keys153!=null)DismissSearch153();search.Focus();search.SelectAll();}
        internal void SelectGroup153(int group){
            if(keys153!=null)DismissSearch153();
            shelf=(group+nav.Length)%nav.Length;page153=0;
            if(search.TextLength>0)search.Clear();else ShowLinks();
        }
        internal void ChangePage153(int delta){
            var next=Math.Max(0,Math.Min(pages153-1,page153+delta));
            if(next==page153)return;
            page153=next;ShowLinks();
        }
        internal void Ready153(){
            var first=body.Controls.OfType<Button>().FirstOrDefault();
            if(first!=null)first.Focus();
        }
        internal ExplorePage115(Link115[] links,int first){
            this.links=links;shelf=Math.Max(0,Math.Min(first,shelves115.Length-1));
            BackColor=Studio117.Base;ForeColor=Studio117.Paper;ClientSize=new Size(884,540);Text="Luma · Explorar";
            DoubleBuffered=true;AutoScaleMode=AutoScaleMode.None;Font=new Font("Segoe UI",14,GraphicsUnit.Pixel);
            var rail=new Panel{Bounds=new Rectangle(1,1,206,538),BackColor=PanelBase154};Controls.Add(rail);
            Radius53(rail,17);
            rail.Paint+=(o,e)=>{
                var g=e.Graphics;
                Studio117.Plate(g,rail.ClientRectangle,Studio117.Tint(PanelBase154,PanelAccent154,7),PanelBase154,Studio117.Border,17);
                Studio117.Text(g,"Explorar",new Rectangle(20,13,158,39),23,Studio117.Paper,true);
                using(var rule=new Pen(A(58,PanelAccent154)))g.DrawLine(rule,20,65,184,65);
                Studio117.Text(g,"LB  /  RB",new Rectangle(15,457,175,24),15,Studio117.Sea,true,true);
                Studio117.Text(g,"Cambiar categoría",new Rectangle(12,485,182,30),14,Studio117.Dim,false,true);
            };
            for(int i=0;i<nav.Length;i++){
                int group=i;
                var b=new StudioButton117(rail,shelves115[i],10,86+i*60,186,51,()=>{SelectGroup153(group);Ready153();});
                b.RenderContent=(g,hot)=>{
                    var tone=PanelAccent154;bool selected=search.Text.Trim()==""&&shelf==group;
                    var wash=Studio117.Tint(PanelBase154,tone,selected?17:hot?12:3);
                    Studio117.Plate(g,b.ClientRectangle,wash,Studio117.Tint(PanelBase154,tone,selected?8:2),hot?tone:selected?A(95,tone):A(20,tone),12);
                    Studio117.Glyph(g,symbols115[group],new Rectangle(8,5,34,40),19,selected||hot?tone:PanelDim154);
                    Studio117.Text(g,b.Text,new Rectangle(48,3,131,44),16,selected?Color.White:Studio117.Dim,true);
                };nav[i]=b;
            }
            var input=new Panel{Bounds=new Rectangle(226,2,655,52),BackColor=Studio117.Tile};
            Controls.Add(input);Radius53(input,14);
            input.Paint+=(o,e)=>{
                Studio117.Plate(e.Graphics,input.ClientRectangle,input.BackColor,input.BackColor,input.ContainsFocus?Studio117.Sea:Studio117.Border,14);
                Studio117.Glyph(e.Graphics,0xe721,new Rectangle(9,3,36,46),19,Studio117.Sea);
                Studio117.Text(e.Graphics,"Buscar",new Rectangle(47,5,72,42),15,Studio117.Sea,true);
            };
            search=new TextBox{Bounds=new Rectangle(119,14,413,25),AccessibleName="Buscar en todo Luma",BorderStyle=BorderStyle.None,BackColor=input.BackColor,ForeColor=Color.White,Font=new Font("Segoe UI",17,GraphicsUnit.Pixel)};
            input.Controls.Add(search);
            var cue=Label51(input,"Juegos, controles, ajustes…",119,5,407,42,16,false);
            cue.BackColor=input.BackColor;cue.BringToFront();
            cue.Click+=delegate{search.Focus();cue.Hide();};
            search.GotFocus+=delegate{cue.Hide();input.Invalidate();};
            search.LostFocus+=delegate{cue.Visible=search.TextLength==0;input.Invalidate();};
            clear153=new StudioButton117(input,"Ctrl + K",548,7,98,38,()=>{search.Clear();FocusSearch();}){BackColor=C(0x292d40)};
            title=Label51(this,"",226,59,319,42,22,true);
            hint=Label51(this,"",548,62,333,35,14,false);hint.TextAlign=ContentAlignment.MiddleRight;
            body=new Panel{Bounds=new Rectangle(226,105,658,378),BackColor=BackColor};Controls.Add(body);
            legend153=Label51(this,"",229,492,461,42,14,false);
            less153=new StudioButton117(this,"Anterior",693,494,90,38,()=>ChangePage153(-1));
            more153=new StudioButton117(this,"Siguiente",791,494,90,38,()=>ChangePage153(1));
            search.TextChanged+=delegate{cue.Visible=search.TextLength==0&&!search.Focused;page153=0;ShowLinks();};
            search.KeyDown+=(o,e)=>{
                if(e.KeyCode!=Keys.Enter&&e.KeyCode!=Keys.Down)return;
                var b=body.Controls.OfType<Button>().FirstOrDefault();if(b==null)return;
                e.Handled=true;e.SuppressKeyPress=true;if(e.KeyCode==Keys.Enter)b.PerformClick();else b.Focus();
            };
            Shown+=delegate{Ready153();};
            ShowLinks();
        }
        protected override bool ProcessCmdKey(ref Message msg,Keys key){
            if(key==(Keys.Control|Keys.K)){FocusSearch();return true;}
            if(keys153!=null&&HandleSearch153(key))return true;
            if(key==Keys.Escape&&search.TextLength>0){search.Clear();Ready153();return true;}
            if(key==Keys.PageDown||key==Keys.PageUp){ChangePage153(key==Keys.PageDown?1:-1);Ready153();return true;}
            return base.ProcessCmdKey(ref msg,key);
        }
        internal void ShowLinks(){
            string term=search.Text.Trim();
            foreach(var b in nav)b.Invalidate();
            var result=links.Where(l=>term.Length==0?l.group==shelf:l.Matches(term))
                .OrderBy(l=>term.Length==0?0:String.Equals(l.name,term,StringComparison.OrdinalIgnoreCase)?0:l.name.StartsWith(term,StringComparison.OrdinalIgnoreCase)?1:2).ToArray();
            pages153=Math.Max(1,(result.Length+size153-1)/size153);
            page153=Math.Max(0,Math.Min(page153,pages153-1));
            var visible=result.Skip(page153*size153).Take(size153).ToArray();
            title.Text=term==""?shelves115[shelf]:"Resultados";
            title.ForeColor=term==""?PanelAccent154:Studio117.Paper;
            hint.Text=term==""?new[]{"Biblioteca y partidas","Mandos, audio y móvil","Iluminación y escenas","Tu estilo y tus perfiles","Rendimiento y espacio","Configuración y ayuda"}[shelf]:
                result.Length==0?"Sin coincidencias":result.Length==1?"1 resultado":result.Length+" resultados"+(pages153>1?"   ·   "+(page153+1)+" / "+pages153:"");
            clear153.Text=search.TextLength>0?"Limpiar":"Ctrl + K";clear153.AccessibleName=clear153.Text;
            less153.Visible=more153.Visible=pages153>1;less153.Enabled=page153>0;more153.Enabled=page153+1<pages153;
            legend153.Text=pages153>1?"A   Abrir       B   Volver       LT / RT   Página":"A   Abrir       B   Volver       X   Buscar";
            if(keys153!=null){less153.Visible=more153.Visible=false;legend153.Text="A   Escribir       B   Volver       X   Ver resultados";}
            body.SuspendLayout();
            while(body.Controls.Count>0)body.Controls[0].Dispose();
            if(result.Length==0)Label51(body,"Prueba con «sonido», «mando» o «actualizar».",7,20,612,60,16,false);
            const int w=323;
            for(int i=0;i<visible.Length;i++){
                var link=visible[i];var tint=PanelAccent154;
                var b=new StudioButton117(body,"",(i%2)*333,(i/2)*96,w,87,()=>{action=link.open;Close();});
                b.AccessibleName=link.name;b.AccessibleDescription=link.detail;b.TabIndex=i;
                b.RenderContent=(g,hot)=>{
                    var start=Studio117.Tint(PanelBase154,tint,hot?15:4);
                    Studio117.Plate(g,b.ClientRectangle,start,PanelBase154,hot?tint:A(35,tint),14);
                    Studio117.Badge(g,link.glyph,13,23,41,tint,19);
                    Studio117.Text(g,link.name,new Rectangle(66,10,w-96,32),17,Studio117.Paper,true);
                    Studio117.Text(g,link.detail,new Rectangle(66,40,w-77,37),14,Studio117.Dim,false,false,true);
                    Studio117.Glyph(g,0xe76c,new Rectangle(w-29,10,19,32),12,hot?tint:Studio117.Dim);
                };
            }
            body.ResumeLayout();
        }
    }
}
