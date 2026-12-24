using System;
using System.Linq;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

using Microsoft.Win32;

partial class Luz {
    static bool quiet129,large129,tones129;
    bool start129=true,autoTone129=true;
    int boot129;
    // Keep the numeric IDs of saved shortcuts stable across upgrades.
    int[] pins129={16,17,1,3};
    static readonly string[] shortcuts129={"Biblioteca","Rendimiento","Audio","Almacenamiento","Perfiles","Deck","Apariencia","Diagnóstico","Mi equipo","Módulos","Monitor","Acceso móvil","Mandos","Iluminación","Emuladores","Streaming","Descargas","Momentos","Partidas"};
    static readonly int[] marks129={0xe8f1,0xe9d9,0xe767,0xeda2,0xe77b,0xe80a,0xe790,0xe9d9,0xe7f4,0xe74c,0xe9d9,0xe8ea,0xe7fc,0xe793,0xe950,0xe839,0xe896,0xeb9f,0xe74e};
    static readonly string[] modules129={"mobile","controllers","lighting","emulators","stream","","","saves"};
    bool Available129(int n){return n<11||modules129[n-11]==""||edition110.Has(modules129[n-11]);}
    static int[] Pins129(string text){
        var ids=(text??"").Split(',').Select(v=>{int n;return Int32.TryParse(v,out n)?n:-1;}).ToArray();
        return ids.Length==4&&ids.Distinct().Count()==4&&ids.All(n=>n>=0&&n<shortcuts129.Length)?ids:new[]{0,1,2,3};
    }
    void Read129(){
        try{
            using(var r=Registry.CurrentUser.OpenSubKey(key)){
                if(r==null)return;
                int bits=(int)r.GetValue("View129",1);
                start129=(bits&1)!=0;quiet129=(bits&2)!=0;large129=(bits&4)!=0;tones129=(bits&8)!=0;autoTone129=(bits&16)==0;
                boot129=Math.Min(2,((bits>>5)&3));
                var saved=r.GetValue("Pins129") as string;
                if(saved!=null)pins129=Pins129(saved);
            }
        }catch{}
    }
    bool Save129(){
        try{
            using(var r=Registry.CurrentUser.CreateSubKey(key)){
                r.SetValue("View129",(start129?1:0)|(quiet129?2:0)|(large129?4:0)|(tones129?8:0)|(autoTone129?0:16)|(boot129<<5));
                r.SetValue("Pins129",String.Join(",",pins129));
            }
            return true;
        }catch{return false;}
    }
    void Shortcut129(int n){
        Action[] actions={()=>Navigate57(3),OpenPerformance128,OpenAudio113,OpenStorage125,OpenSmart115,EditDeck,Appearance62,ShowHealth80,OpenModules110,Modules123,()=>Navigate57(1),ShowHub,OpenPad61,()=>Navigate57(0),()=>RunModule110("Emulators110"),()=>RunModule110("Stream110"),()=>OpenCentro145(false),()=>OpenCentro145(true),()=>RunModule110("Saves110")};
        if(!Available129(n))return;
        actions[n]();
    }
    static void Tone129(){
        if(tones129)try{System.Media.SystemSounds.Asterisk.Play();}catch{}
    }
    async void HomeScreen129(){
        if(!Start57(129))return;
        using(var view=new StartPage129(this)){
            if(standalone57)view.ShowDialog(this);else await Page57(view,129);
            if(view.go!=null&&!IsDisposed&&!Disposing)BeginInvoke(view.go);
        }
    }

    // Playnite owns game discovery and history. This panel is for hardware,
    // shortcuts and getting back to Playnite, even on a fresh installation.
    sealed class StartPage129:Form{
        readonly Luz app;
        readonly StudioButton117 console,edit;
        readonly StudioButton117[] cards=new StudioButton117[6],tiles=new StudioButton117[4];
        readonly int[] pins;
        readonly int[] routes=new int[6];
        readonly bool preview;
        readonly Bitmap landscape;
        int count;
        bool editing,playnite;
        public Action go;
        public StartPage129(Luz host,bool mock=false){
            preview=mock;app=host;
            BackColor=Studio117.Base;ForeColor=Studio117.Paper;Text="Luma · Panel";ClientSize=new Size(884,540);
            AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;KeyPreview=true;
            console=new StudioButton117(this,"Biblioteca",5,4,579,146,()=>{
                if(preview)return;
                if(File.Exists(PlaynitePath))app.Route154("Home");else GoTo129(app.Modules123);
            });
            landscape=HomeLandscape153(console.ClientSize,app.autoTone129?C(app.normal):Studio117.Violet);
            console.RenderContent=PaintConsole;
            ConsoleStatus();
            var quick=new StudioButton117(this,"Aplicaciones rápidas",595,4,284,146,()=>{
                if(!preview)GoTo129(app.QuickEditor155);
            });
            quick.TabIndex=1;quick.AccessibleDescription="Elegir las cuatro aplicaciones del lateral derecho";
            quick.RenderContent=(g,hot)=>{
                var accent=PanelAccent154;
                Studio117.Plate(g,quick.ClientRectangle,Studio117.Tint(PanelBase154,accent,hot?20:9),PanelBase154,A(hot?155:45,accent),14);
                Studio117.Text(g,"Aplicaciones rápidas",new Rectangle(16,9,227,35),19,Studio117.Paper,true);
                Studio117.Glyph(g,0xe70f,new Rectangle(233,10,39,34),16,accent);
                for(int i=0;i<4;i++){
                    int x=17+64*i;
                    var a=preview?null:app.catalog155.Find(app.slots155[i]);
                    var art=a==null?null:app.CachedArt102(a,0);
                    Studio117.Plate(g,new Rectangle(x,48,55,52),Studio117.Tile,PanelBase154,A(44,accent),11);
                    if(art!=null)AppImage102(g,art,new Rectangle(x+11,58,33,33));
                    else Studio117.Glyph(g,preview?new[]{0xe8bd,0xe7fc,0xe189,0xe7bf}[i]:0xe710,new Rectangle(x,48,55,52),21,accent);
                }
                Studio117.Text(g,"Editar el menú derecho",new Rectangle(17,104,246,34),15,PanelDim154);
            };
            if(!preview){
                app.WatchArt102(this,quick.Invalidate);
                app.QuickChanged155+=quick.Invalidate;
                Disposed+=delegate{app.QuickChanged155-=quick.Invalidate;};
            }

            // Keep the saved IDs intact if a module is temporarily missing. An
            // existing personalized shortcut takes precedence over the same card.
            pins=app.pins129.ToArray();
            for(int i=0;i<pins.Length;i++)
                if(!app.Available129(pins[i]))pins[i]=new[]{16,17,1,3}.First(id=>!pins.Contains(id));
            BuildCards();

            edit=new StudioButton117(this,"Editar",748,403,131,38,()=>SetEdit(!editing));
            edit.TabIndex=7;edit.AccessibleDescription="Elegir qué accesos aparecen en el panel";
            edit.RenderContent=(g,hot)=>{
                var tone=PanelAccent154;
                Studio117.Plate(g,edit.ClientRectangle,Studio117.Tint(PanelBase154,tone,hot?15:6),PanelBase154,A(hot?134:53,tone),11);
                Studio117.Glyph(g,editing?0xe73e:0xe70f,new Rectangle(10,1,28,36),15,tone);
                Studio117.Text(g,edit.Text,new Rectangle(40,1,78,36),15,tone,true,true);
            };
            for(int i=0;i<tiles.Length;i++){
                int n=i;
                var tile=new StudioButton117(this,"",5+i*221,454,211,80,()=>{
                    if(editing)PickShortcut(n);
                    else if(!preview)GoTo129(()=>app.Shortcut129(pins[n]));
                });
                tile.TabIndex=8+n;tile.RenderContent=(g,hot)=>PaintTile(g,tile,pins[n],hot,editing);
                tiles[i]=tile;
            }
            KeyDown+=(o,e)=>{
                if(e.KeyCode==Keys.PageDown||e.KeyCode==Keys.PageUp){Step(e.KeyCode==Keys.PageUp?-1:1);e.Handled=true;}
            };
            RefreshTiles();
        }
        internal void GoTo129(Action action){
            if(!app.standalone57){
                var target=ActiveControl==null?"":ActiveControl.AccessibleName;
                action();
                if(app.Front57==null&&app.Visible&&!app.Disposing&&!app.IsDisposed)app.panelTarget154=target;
                return;
            }
            go=action;Close();
        }
        void ConsoleStatus(){
            playnite=preview?app.edition110.Has("playnite"):File.Exists(PlaynitePath);
            console.AccessibleName=playnite?"Abrir biblioteca en Playnite a pantalla completa":"Añadir Playnite en el centro de módulos";
            console.Invalidate();
        }
        void BuildCards(){
            SuspendLayout();
            try{
                foreach(var b in cards)if(b!=null)b.Dispose();
                count=0;
                AddCard(12,"Mando","Botones y sensibilidad",0xe7fc,app.OpenPad61);
                AddCard(-1,"Teclado y mouse","Teclas, botones y macros",0xe765,app.Teclado154);
                AddCard(2,"Audio","Salidas y perfiles",0xe767,app.OpenAudio113);
                AddCard(13,"Iluminación","Color, brillo y efectos",0xe793,()=>app.Navigate57(0));
                AddCard(5,"Deck","Botones y widgets",0xe80a,app.EditDeck);
                AddCard(11,"Conectar móvil","Código QR y permisos",0xe8ea,app.ShowHub);
                AddCard(4,"Perfiles","Ajustes por juego",0xe77b,app.OpenSmart115);
                AddCard(-1,"Preparar partida","Sonido y conexión",0xe73e,app.Prepare152);
                AddCard(-1,"Periféricos","Accesorios y micrófonos",0xe772,app.Devices51);
                AddCard(-1,"Modo noche","Pantalla y volumen",0xe708,app.OpenNight145);
                AddCard(-1,"Guía de Luma","Manual sin conexión",0xe8a5,app.Guide116);
                AddCard(-1,"Mantenimiento","Actualizar o reparar",0xe895,app.Maintenance80);
            }finally{ResumeLayout();}
        }
        void AddCard(int id,string title,string detail,int glyph,Action open){
            if(count==cards.Length||id>=0&&(!app.Available129(id)||pins.Contains(id)))return;
            int n=count++;
            var card=new StudioButton117(this,title,5+(n%3)*295,201+(n/3)*102,284,91,()=>{if(!preview)GoTo129(open);});
            card.TabIndex=n+1;card.AccessibleDescription=detail;cards[n]=card;routes[n]=id;
            card.RenderContent=(g,hot)=>{
                var tone=hot?PanelAccent154:Studio117.Tint(PanelAccent154,Studio117.Violet,(n%3)*23);
                Studio117.Plate(g,card.ClientRectangle,Studio117.Tint(PanelBase154,tone,hot?16:6),PanelBase154,A(hot?112:38,tone),13);
                Studio117.Glyph(g,glyph,new Rectangle(11,15,50,60),29,tone);
                Studio117.Text(g,title,new Rectangle(70,14,201,33),19,Studio117.Paper,true);
                Studio117.Text(g,detail,new Rectangle(70,45,201,30),15,hot?Studio117.Paper:Studio117.Dim);
            };
        }
        static void PaintTile(Graphics g,Button b,int id,bool hot,bool change){
            var tone=PanelAccent154;
            Studio117.Plate(g,b.ClientRectangle,Studio117.Tint(PanelBase154,tone,hot?16:change?9:2),PanelBase154,A(hot||change?110:36,tone),13);
            var ink=hot||change?tone:Studio117.Dim;
            Studio117.Glyph(g,change?0xe70f:marks129[id],new Rectangle(8,0,40,b.Height),20,ink);
            Studio117.Text(g,shortcuts129[id],new Rectangle(52,5,b.Width-62,b.Height-10),16,Studio117.Paper,true);
        }
        void SetEdit(bool value){
            editing=value;
            edit.AccessibleName=edit.Text=value?"Listo":"Editar";
            edit.AccessibleDescription=value?"Terminar la personalización":"Elegir qué accesos aparecen en el panel";
            RefreshTiles();
            if(value)tiles[0].Focus();else edit.Focus();
        }
        internal bool CancelEdit154(){
            if(!editing)return false;
            SetEdit(false);return true;
        }
        async void PickShortcut(int slot){
            int chosen=-1;
            using(var chooser=new StudioForm117{Text="Luma · Cambiar acceso",StartPosition=FormStartPosition.CenterParent}){
                chooser.Paint+=(o,e)=>{
                    Studio117.Text(e.Graphics,"Cambiar acceso",new Rectangle(7,3,650,50),27,Studio117.Paper,true);
                    Studio117.Text(e.Graphics,"Elige qué abrir en lugar de «"+shortcuts129[pins[slot]]+"».",new Rectangle(7,55,855,33),16,Studio117.Dim);
                };
                int k=0;
                foreach(int id in Enumerable.Range(0,shortcuts129.Length)
                    .Where(i=>app.Available129(i)&&!pins.Contains(i)&&!routes.Contains(i)).OrderBy(i=>shortcuts129[i])){
                    int n=id;
                    var b=new StudioButton117(chooser,shortcuts129[n],5+(k%3)*295,101+(k/3)*86,284,74,()=>{chosen=n;chooser.Close();});
                    b.RenderContent=(g,hot)=>PaintTile(g,b,n,hot,false);
                    k++;
                }
                new StudioButton117(chooser,"Cancelar",731,7,148,45,chooser.Close);
                if(app.standalone57)chooser.ShowDialog(this);else await app.Page57(chooser,129);
            }
            if(IsDisposed||Disposing||chosen<0)return;
            pins[slot]=chosen;
            if(!preview){
                app.pins129[slot]=chosen;
                if(!app.Save129())MessageBox.Show(this,"El cambio solo se aplicó a esta sesión.","Luma");
            }
            BuildCards();RefreshTiles();tiles[slot].Focus();
        }
        void RefreshTiles(){
            for(int i=0;i<tiles.Length;i++){
                tiles[i].AccessibleName=(editing?"Cambiar acceso · ":"")+shortcuts129[pins[i]];
                tiles[i].Invalidate();
            }
            Invalidate();
        }
        internal void Step(int delta){
            if(delta==0)return;
            // The triggers jump by group. The D-pad always follows the layout.
            int current=ActiveControl==console?0:cards.Any(x=>x==ActiveControl)?1:2;
            var targets=new[]{console,cards[0],tiles[0]};
            targets[(current+delta+targets.Length)%targets.Length].Focus();
        }
        protected override void OnShown(EventArgs e){
            base.OnShown(e);
            if(!preview)app.Activated+=OnReturn;
        }
        void OnReturn(object sender,EventArgs e){
            if(Visible&&!IsDisposed&&!Disposing)ConsoleStatus();
        }
        protected override void Dispose(bool disposing){
            if(disposing){app.Activated-=OnReturn;landscape.Dispose();}
            base.Dispose(disposing);
        }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);
            Studio117.Text(e.Graphics,"Controles del equipo",new Rectangle(7,151,493,48),20,Studio117.Paper,true);
            Studio117.Text(e.Graphics,"LT / RT     Cambiar de grupo",new Rectangle(668,153,209,45),14,PanelDim154,false,true);
            Studio117.Text(e.Graphics,editing?"Elige el acceso que quieres cambiar":"Mis accesos",new Rectangle(7,396,700,49),editing?17:20,editing?PanelAccent154:Studio117.Paper,true);
        }
        void PaintConsole(Graphics g,bool hot){
            var accent=PanelAccent154;
            var bounds=console.ClientRectangle;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.DrawImageUnscaled(landscape,0,0);
            using(var frame=Round(1,1,bounds.Width-2,bounds.Height-2,13))
            using(var pen=new Pen(hot?A(135,accent):A(58,accent)))g.DrawPath(pen,frame);
            using(var disc=new SolidBrush(hot?Studio117.Tint(accent,Color.White,22):accent))
                g.FillEllipse(disc,27,42,62,62);
            if(playnite){
                using(var ink=new SolidBrush(C(0x0c1422)))g.FillPolygon(ink,new[]{new Point(52,60),new Point(72,73),new Point(52,86)});
            }else Studio117.Glyph(g,0xe710,new Rectangle(27,42,62,62),25,C(0x0c1422));
            Studio117.Text(g,playnite?"Biblioteca":"Añadir Playnite",new Rectangle(112,26,338,52),36,Color.White,true);
            Studio117.Text(g,playnite?"Volver a mis juegos":"Prepara la biblioteca a pantalla completa",new Rectangle(114,78,346,34),17,Studio117.Paper);
        }
    }

    async void Preferences129(){
        using(var view=PreferencesPage129()){
            if(standalone57)view.ShowDialog(this);else await Page57(view,130);
        }
    }
    Form PreferencesPage129(){
        var page=new StudioForm117{Text="Luma · Experiencia"};
        page.Paint+=(o,e)=>{
            Studio117.Heading(e.Graphics,0xe790,"Experiencia",216,680);
            Studio117.Text(e.Graphics,"Configura esta PC. El arranque de Playnite se aplicará al abrirlo de nuevo.",new Rectangle(6,68,851,32),15,Studio117.Dim);
        };
        new StudioButton117(page,"Volver",712,9,166,44,page.Close);
        string[] titles={"Al abrir Luma","Movimiento","Tamaño de lectura","Color del panel","Sonido al navegar","Intro de Playnite"};
        bool lights=edition110.Has("lighting")&&!edition110.handheld;
        string[] desc={lights?"Elige entre el panel del equipo y los controles de iluminación.":"Elige entre el panel del equipo y la vista de módulos.","Las transiciones respetan los ajustes de Windows.","Amplía el texto en paneles adaptables sin cambiar la escala del sistema.","Usa tu color de iluminación o la paleta de Luma en el fondo del panel.","Usa un sonido breve de Windows al abrir secciones de Luma.","Elige el panorama de Playnite, una aurora con tus colores o inicio directo."};
        int[] marks={0xe80f,0xe768,0xe8d2,0xe790,0xe767,0xe7fc};
        Func<int,string> state=n=>new[]{start129?"Panel":lights?"Iluminación":"Mi equipo",quiet129?"Reducido":"Sistema",large129?"Grande":"Normal",autoTone129?"Iluminación":"Paleta",tones129?"Activado":"Desactivado",new[]{"Cine","Aurora","Sin intro"}[boot129]}[n];
        for(int i=0;i<6;i++){
            int n=i;
            var b=new StudioButton117(page,titles[i],5+440*(i%2),116+116*(i/2),431,108,()=>{});
            b.RenderContent=(g,hot)=>{
                var c=PanelAccent154;
                Studio117.Plate(g,b.ClientRectangle,Studio117.Tint(PanelBase154,c,hot?15:4),PanelBase154,hot?c:A(42,c),14);
                Studio117.Badge(g,marks[n],15,15,36,c,17);
                Studio117.Text(g,titles[n],new Rectangle(61,13,199,39),17,Studio117.Paper,true);
                Studio117.Plate(g,new Rectangle(269,13,147,38),Studio117.Tint(PanelBase154,c,14),PanelBase154,A(73,c),11);
                Studio117.Text(g,state(n),new Rectangle(276,14,133,36),14,c,true,true);
                Studio117.Text(g,desc[n],new Rectangle(17,54,395,47),14,Studio117.Dim,false,false,true);
            };
            b.AccessibleName=titles[n]+", "+state(n);
            b.Click+=delegate{
                switch(n){
                    case 0:start129=!start129;break;
                    case 1:quiet129=!quiet129;break;
                    case 2:large129=!large129;break;
                    case 3:autoTone129=!autoTone129;break;
                    case 4:tones129=!tones129;Tone129();break;
                    case 5:boot129=(boot129+1)%3;break;
                }
                if(!Save129())MessageBox.Show(page,"Solo se aplicó a esta sesión.","Luma");
                b.AccessibleName=titles[n]+", "+state(n);page.Invalidate(true);
            };
        }
        new StudioButton117(page,"Ver el panel",5,477,430,50,()=>{page.Close();HomeScreen129();});
        new StudioButton117(page,"Paletas y botones",445,477,431,50,Appearance62);
        return page;
    }
}
