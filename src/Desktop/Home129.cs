using System;
using System.Linq;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Threading.Tasks;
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
    static Color Cover129(Bitmap art,Color fallback){
        if(art==null)return fallback;
        double best=0;Color result=fallback;
        for(int i=1;i<12;i++)for(int j=1;j<12;j++){
            var c=art.GetPixel(art.Width*i/12,art.Height*j/12);
            double score=c.GetSaturation()*(1-Math.Abs(.55-c.GetBrightness())*2);
            if(c.A>210&&score>best){best=score;result=c;}
        }
        return best<.15?fallback:Studio117.Tint(result,Color.White,34);
    }
    static Shortcut[] Recent129(Shortcut[] all){
        var ready=all.Where(a=>a.installed&&!a.downloading&&(a.game!=null||a.source=="Steam"||a.source=="Epic"));
        var recent=ready.Where(a=>!String.IsNullOrEmpty(a.last)).OrderByDescending(a=>a.last,StringComparer.Ordinal).Take(8).ToArray();
        // Newly imported libraries may have no play history yet.
        return recent.Length>0?recent:ready.OrderByDescending(a=>a.favorite).ThenBy(a=>a.name).Take(8).ToArray();
    }
    async void HomeScreen129(){
        if(!Start57(129))return;
        using(var view=new StartPage129(this)){
            if(standalone57)view.ShowDialog(this);else await Page57(view,129);
            if(view.go!=null&&!IsDisposed&&!Disposing)BeginInvoke(view.go);
        }
    }
    sealed class StartPage129:Form{
        readonly Luz app;
        readonly Timer motion=new Timer{Interval=45};
        readonly StudioButton117 console,hero,prev,next,edit;
        readonly StudioButton117[] tiles=new StudioButton117[4];
        readonly int[] pins;
        readonly bool preview;
        readonly Bitmap landscape;
        Shortcut[] games=new Shortcut[0];
        Bitmap art;
        Color ambient;
        bool loaded,editing,scanning,playnite;
        int current,revision;
        double phase;
        public Action go;
        public StartPage129(Luz host,bool mock=false){
            preview=mock;
            app=host;BackColor=Studio117.Base;ForeColor=Studio117.Paper;Text="Luma · Mi inicio";ClientSize=new Size(884,540);
            AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;KeyPreview=true;
            console=new StudioButton117(this,"Inicio Luma",5,5,874,210,()=>{
                if(File.Exists(PlaynitePath))app.Launch42("console");else GoTo129(app.Modules123);
            });
            landscape=HomeLandscape153(console.ClientSize);
            console.RenderContent=PaintConsole;
            ConsoleStatus();
            hero=new StudioButton117(this,"Continuar jugando",5,228,546,168,()=>{
                if(games.Length==0){GoTo129(()=>app.Navigate57(3));return;}
                if(Smart115.ConsoleGames(stream115).Length>0){MessageBox.Show(this,"Hay una sesión en curso. Vuelve al juego o ciérralo antes de lanzar otro.","Luma");return;}
                app.Launch42(games[current].id);
            });
            hero.AccessibleName="Abrir biblioteca";
            hero.RenderContent=PaintHero;
            prev=new StudioButton117(this,"‹",501,228,50,79,()=>Step(-1)){AccessibleName="Juego anterior",Visible=false};
            next=new StudioButton117(this,"›",501,317,50,79,()=>Step(1)){AccessibleName="Juego siguiente",Visible=false};
            prev.RenderContent=(g,hot)=>Arrow(g,prev,0xe76b,hot);
            next.RenderContent=(g,hot)=>Arrow(g,next,0xe76c,hot);
            bool pads=app.edition110.Has("controllers");
            ActionCard(228,"Preparar partida",pads?"Revisa sonido y mandos":"Revisa sonido y perfiles",0xe73e,Studio117.Sea,app.Prepare152);
            if(pads)ActionCard(317,"Sala de jugadores","Ordena y prueba tus mandos",0xe716,Studio117.Violet,app.OpenRoom152);
            else if(app.edition110.Has("mobile"))ActionCard(317,"Conectar móvil","Vincula tu teléfono por QR",0xe8ea,Studio117.Violet,app.ShowHub);
            else ActionCard(317,"Perfiles inteligentes","Ajustes para cada juego",0xe77b,Studio117.Violet,app.OpenSmart115);

            edit=new StudioButton117(this,"Personalizar",732,408,147,38,()=>{
                editing=!editing;edit.AccessibleName=edit.Text=editing?"Terminar edición":"Personalizar";RefreshTiles();
            });
            // Display a usable alternative for a removed module without changing saved pins.
            pins=app.pins129.ToArray();
            for(int i=0;i<tiles.Length;i++){
                if(!app.Available129(pins[i]))pins[i]=new[]{16,17,1,3}.First(id=>!pins.Contains(id));
                int n=i;
                var tile=new StudioButton117(this,"",5+i*221,458,211,76,()=>{
                    if(!editing){GoTo129(()=>app.Shortcut129(pins[n]));return;}
                    int id=pins[n];
                    do{id=(id+1)%shortcuts129.Length;}while(pins.Contains(id)||!app.Available129(id));
                    pins[n]=id;app.pins129=pins.ToArray();
                    if(!app.Save129())MessageBox.Show(this,"El cambio solo se aplicó a esta sesión.","Luma");
                    RefreshTiles();
                });
                tile.RenderContent=(g,hot)=>{
                    int id=pins[n];var hue=glows115[n];
                    Studio117.Plate(g,tile.ClientRectangle,Studio117.Tint(Studio117.Tile,hue,hot?20:6),Studio117.Tile,hot?hue:Studio117.Border,15);
                    Studio117.Glyph(g,editing?0xe72c:marks129[id],new Rectangle(11,18,38,40),22,hue);
                    Studio117.Text(g,shortcuts129[id],new Rectangle(56,12,144,52),17,Studio117.Paper,true);
                };
                tiles[i]=tile;
            }
            KeyDown+=(o,e)=>{if(e.KeyCode==Keys.PageDown||e.KeyCode==Keys.PageUp){Step(e.KeyCode==Keys.PageUp?-1:1);e.Handled=true;}};
            motion.Tick+=delegate{
                if(!Visible||quiet129||SystemInformation.HighContrast||!SystemInformation.IsMenuAnimationEnabled||phase>5){motion.Stop();return;}
                phase+=.1;hero.Invalidate();
            };
            RefreshTiles();
        }
        void GoTo129(Action action){
            // Each embedded destination owns its navigation. Detail pages restore
            // this selection and its focused control through Page57.
            if(!app.standalone57){action();return;}
            go=action;Close();
        }
        void ConsoleStatus(){
            playnite=preview?app.edition110.Has("playnite"):File.Exists(PlaynitePath);
            console.AccessibleName=playnite?"Abrir Inicio Luma en Playnite a pantalla completa":"Añadir Playnite en el centro de módulos";
            console.Invalidate();
        }
        void ActionCard(int y,string title,string sub,int symbol,Color tone,Action action){
            var b=new StudioButton117(this,title,563,y,316,79,()=>GoTo129(action)){AccessibleDescription=sub};
            b.RenderContent=(g,hot)=>{
                Studio117.Plate(g,b.ClientRectangle,Studio117.Tint(Studio117.Tile,tone,hot?20:7),Studio117.Tile,hot?tone:Studio117.Border,15);
                Studio117.Badge(g,symbol,14,18,43,tone,21);
                Studio117.Text(g,title,new Rectangle(70,11,212,30),18,Studio117.Paper,true);
                Studio117.Text(g,sub,new Rectangle(70,41,220,24),14,Studio117.Dim);
                Studio117.Glyph(g,0xe76c,new Rectangle(285,17,23,45),13,hot?tone:Studio117.Dim);
            };
        }
        static void Arrow(Graphics g,Button button,int glyph,bool hot){
            var tone=Studio117.Violet;
            Studio117.Plate(g,button.ClientRectangle,Studio117.Tint(Studio117.Tile,tone,hot?20:6),Studio117.Tile,hot?tone:Studio117.Border,13);
            Studio117.Glyph(g,glyph,button.ClientRectangle,18,hot?tone:Studio117.Paper);
        }
        void RefreshTiles(){
            for(int i=0;i<tiles.Length;i++){
                tiles[i].AccessibleName=(editing?"Cambiar acceso · ":"")+shortcuts129[pins[i]];
                tiles[i].Invalidate();
            }
            Invalidate();
        }
        protected override void OnShown(EventArgs e){
            base.OnShown(e);
            if(preview){
                if(playnite)games=new[]{new Shortcut{name="Horizonte de cristal",source="Steam",last="2026-05-02",seconds=25740,unlocked=8,total=21},
                    new Shortcut{name="El regreso al valle de las estrellas",source="Epic",last="2026-05-01",seconds=1620}};
                loaded=true;Step(0);return;
            }
            app.Activated+=OnReturn;
            LoadGames();
        }
        void OnReturn(object sender,EventArgs e){
            if(Visible&&!IsDisposed&&!Disposing){ConsoleStatus();LoadGames();}
        }
        async void LoadGames(){
            if(scanning)return;
            scanning=true;
            try{
                var shelf=await Task.Run(()=>app.Acquire102(false));
                if(IsDisposed||Disposing)return;
                if(shelf!=null){
                    var prior=games.Length==0?null:games[current].id;
                    var last=games.Length==0?null:games[0].last;
                    games=Recent129(shelf.items.Where(a=>playnite||a.target!=null).ToArray());
                    current=games.Length==0||games[0].last!=last?0:Math.Max(0,Array.FindIndex(games,a=>a.id==prior));
                }
            }catch{}
            finally{scanning=false;}
            if(IsDisposed||Disposing)return;
            loaded=true;Step(0);
        }
        internal async void Step(int delta){
            if(!loaded||delta!=0&&games.Length<2)return;
            int token=++revision;
            if(art!=null){art.Dispose();art=null;}
            ambient=Studio117.Violet;phase=0;
            if(games.Length>0)current=(current+games.Length+delta)%games.Length;
            var title=games.Length==0?null:games[current];
            hero.Width=games.Length>1?486:546;
            prev.Visible=next.Visible=games.Length>1;
            hero.AccessibleName=title==null?"Abrir biblioteca":"Jugar a "+title.name;
            hero.Invalidate();if(!preview&&!quiet129)motion.Start();
            if(title==null||!title.cover)return;
            try{
                var data=await Task.Run(()=>ConsoleLibrary80.Cover(title.game));
                if(data==null||IsDisposed||Disposing||revision!=token)return;
                using(var stream=new MemoryStream(data))using(var img=Image.FromStream(stream))art=new Bitmap(img);
                if(app.autoTone129)ambient=Cover129(art,ambient);
                hero.Invalidate();
            }catch{}
        }
        protected override void Dispose(bool disposing){
            if(disposing){
                app.Activated-=OnReturn;revision++;motion.Dispose();landscape.Dispose();
                if(art!=null){art.Dispose();art=null;}
            }
            base.Dispose(disposing);
        }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);
            Studio117.Text(e.Graphics,editing?"Pulsa un acceso para cambiarlo. Se guarda al instante.":"Accesos rápidos",new Rectangle(7,402,710,49),editing?16:20,editing?Studio117.Sea:Studio117.Paper,true);
        }
        void PaintConsole(Graphics g,bool hot){
            var accent=Studio117.Sea;
            var bounds=console.ClientRectangle;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.DrawImageUnscaled(landscape,0,0);
            using(var frame=Round(1,1,bounds.Width-2,bounds.Height-2,18))
            using(var pen=new Pen(hot?accent:A(115,Studio117.Violet),hot?2:1))g.DrawPath(pen,frame);
            Studio117.Text(g,"Inicio Luma",new Rectangle(28,18,389,63),44,Color.White,true);
            Studio117.Text(g,playnite?"Tu biblioteca de Playnite a pantalla completa.":"Añade Playnite para jugar a pantalla completa.",new Rectangle(31,82,392,33),17,Studio117.Paper);
            var fill=hot?Studio117.Tint(accent,Color.White,14):accent;
            Studio117.Plate(g,new Rectangle(31,135,220,49),fill,fill,fill,13);
            Studio117.Glyph(g,playnite?0xe768:0xe710,new Rectangle(44,136,39,46),18,C(0x101722));
            Studio117.Text(g,playnite?"Abrir Inicio Luma":"Añadir Playnite",new Rectangle(87,135,153,48),17,C(0x101722),true);
        }
        void PaintHero(Graphics g,bool hot){
            var tone=ambient.IsEmpty?Studio117.Violet:ambient;
            var title=games.Length==0?null:games[current];
            var ink=Studio117.Tint(tone,Color.White,20);
            int width=hero.Width-147;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            Studio117.Plate(g,hero.ClientRectangle,Studio117.Tint(Studio117.Tile,tone,hot?26:16),Studio117.Tile,hot?tone:A(95,tone),17);
            var state=g.Save();
            using(var shape=Round(15,14,100,140,11)){
                g.SetClip(shape);
                if(art!=null){
                    float z=Math.Max(100f/art.Width,140f/art.Height),w=art.Width*z,h=art.Height*z;
                    g.DrawImage(art,65-w/2,84-h/2,w,h);
                }else{
                    using(var brush=new LinearGradientBrush(new Point(15,14),new Point(115,154),Studio117.Tint(Studio117.Tile,tone,45),C(0x141328)))g.FillPath(brush,shape);
                    using(var pen=new Pen(A(100,tone),1.5f))
                        for(int i=0;i<9;i++)g.DrawArc(pen,29-i*5,48-i*5,72+i*10,72+i*10,(float)(36+phase*3)+23*i,244);
                    Studio117.Glyph(g,title==null?0xe8f1:0xe7fc,new Rectangle(35,54,60,60),34,Color.White);
                }
            }
            g.Restore(state);
            string tag=title==null?"JUEGOS":String.IsNullOrEmpty(title.last)?"INSTALADOS":"CONTINUAR JUGANDO";
            if(games.Length>1)tag+="     "+(current+1)+" / "+games.Length;
            Studio117.Text(g,tag,new Rectangle(132,10,width,24),13,ink,true);
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            Title54(g,title==null?(loaded?"Tu biblioteca":"Buscando tus juegos…"):title.name,new Rectangle(128,33,width,54),large129?26:24,Color.White);
            string sub=title==null?"Consulta tus juegos instalados y favoritos.":Fit42(title.source??"",22);
            if(title!=null&&title.seconds>0)sub+="    ·    "+(title.seconds<3600?Math.Max(1,title.seconds/60)+" min":(title.seconds/3600d).ToString("0.#")+" h");
            if(title!=null&&title.total>0&&title.unlocked>=0)sub+="    ·    "+title.unlocked+" de "+title.total+" logros";
            Studio117.Text(g,sub,new Rectangle(132,88,width,23),14,Studio117.Dim);
            Studio117.Glyph(g,0xe768,new Rectangle(128,114,26,43),16,ink);
            Studio117.Text(g,title==null?"Abrir biblioteca":title.source=="Streaming"?"Transmitir":"Jugar",new Rectangle(161,114,width-30,43),17,ink,true);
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
        string[] titles={"Al abrir Luma","Movimiento","Tamaño de lectura","Color de portada","Sonido al navegar","Intro de Playnite"};
        string[] desc={"También puedes abrir Mi inicio con la casa de la barra superior.","Las transiciones respetan los ajustes de Windows.","Amplía el texto en paneles adaptables sin cambiar la escala del sistema.","Adapta el fondo de Mi inicio al juego elegido. No modifica las luces.","Usa un sonido breve de Windows al abrir secciones de Luma.","Elige el panorama de Playnite, una aurora con tus colores o inicio directo."};
        int[] marks={0xe80f,0xe768,0xe8d2,0xe790,0xe767,0xe7fc};
        Func<int,string> state=n=>new[]{start129?"Mi inicio":"Panel clásico",quiet129?"Reducido":"Sistema",large129?"Grande":"Normal",autoTone129?"Automático":"Paleta",tones129?"Activado":"Desactivado",new[]{"Cine","Aurora","Sin intro"}[boot129]}[n];
        for(int i=0;i<6;i++){
            int n=i;
            var b=new StudioButton117(page,titles[i],5+440*(i%2),116+116*(i/2),431,108,()=>{});
            b.RenderContent=(g,hot)=>{
                var c=glows115[n%4];
                Studio117.Plate(g,b.ClientRectangle,Studio117.Tint(Studio117.Tile,c,hot?23:10),Studio117.Tile,hot?c:A(99,c),16);
                Studio117.Badge(g,marks[n],15,15,36,c,17);
                Studio117.Text(g,titles[n],new Rectangle(61,13,199,39),17,Studio117.Paper,true);
                Studio117.Plate(g,new Rectangle(269,13,147,38),Studio117.Tint(Studio117.Tile,c,20),Studio117.Tile,A(90,c),12);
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
        new StudioButton117(page,"Ver mi inicio",5,477,430,50,()=>{page.Close();HomeScreen129();});
        new StudioButton117(page,"Paletas y botones",445,477,431,50,Appearance62);
        return page;
    }
}
