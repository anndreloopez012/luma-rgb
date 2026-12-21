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
    bool start129,autoTone129=true;
    int boot129;
    int[] pins129={0,1,2,3};
    static readonly string[] shortcuts129={"Biblioteca","Rendimiento","Audio","Almacenamiento","Perfiles","Deck","Apariencia","Diagnóstico","Mi equipo","Módulos","Monitor","Acceso móvil","Mandos","Iluminación","Emuladores","Streaming"};
    static readonly int[] marks129={0xe8f1,0xe9d9,0xe767,0xeda2,0xe77b,0xe80a,0xe790,0xe9d9,0xe7f4,0xe74c,0xe9d9,0xe8ea,0xe7fc,0xe793,0xe950,0xe839};
    static int[] Pins129(string text){
        var ids=(text??"").Split(',').Select(v=>{int n;return Int32.TryParse(v,out n)?n:-1;}).ToArray();
        return ids.Length==4&&ids.Distinct().Count()==4&&ids.All(n=>n>=0&&n<shortcuts129.Length)?ids:new[]{0,1,2,3};
    }
    void Read129(){
        try{
            using(var r=Registry.CurrentUser.OpenSubKey(key)){
                if(r==null)return;
                int bits=(int)r.GetValue("View129",0);
                start129=(bits&1)!=0;quiet129=(bits&2)!=0;large129=(bits&4)!=0;tones129=(bits&8)!=0;autoTone129=(bits&16)==0;
                boot129=Math.Min(2,((bits>>5)&3));pins129=Pins129(r.GetValue("Pins129") as string);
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
        Action[] actions={()=>Navigate57(3),OpenPerformance128,OpenAudio113,OpenStorage125,OpenSmart115,EditDeck,Appearance62,ShowHealth80,OpenModules110,Modules123,()=>Navigate57(1),ShowHub,OpenPad61,()=>Navigate57(0),()=>RunModule110("Emulators110"),()=>RunModule110("Stream110")};
        if(n>=11&&!Require110(new[]{"mobile","controllers","lighting","emulators","stream"}[n-11]))return;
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
        return all.Where(a=>a.game!=null&&a.installed&&!a.downloading&&!String.IsNullOrEmpty(a.last))
            .OrderByDescending(a=>a.last,StringComparer.Ordinal).Take(8).ToArray();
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
        readonly StudioButton117 hero;
        readonly StudioButton117[] tiles=new StudioButton117[4];
        readonly StudioButton117 prev,next,edit;
        Shortcut[] games=new Shortcut[0];
        Bitmap art;
        Color ambient;
        bool loaded,editing;
        int current,revision;
        double phase;
        public Action go;
        readonly bool preview;
        public StartPage129(Luz host,bool mock=false){
            preview=mock;
            app=host;BackColor=Studio117.Base;ForeColor=Studio117.Paper;Text="Luma · Mi inicio";ClientSize=new Size(884,540);
            AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;KeyPreview=true;
            hero=new StudioButton117(this,"Continuar jugando",5,70,874,280,()=>{
                if(games.Length==0){GoTo129(()=>app.Navigate57(3));return;}
                var title=games[current];
                if(Smart115.ConsoleGames(stream115).Length>0){MessageBox.Show(this,"Hay una sesión en curso. Vuelve al juego o ciérralo antes de lanzar otro.","Luma");return;}
                GoTo129(()=>app.Launch42(title.id));
            });
            hero.RenderContent=PaintHero;
            prev=new StudioButton117(this,"‹",516,9,52,44,()=>Step(-1)){AccessibleName="Juego anterior"};
            next=new StudioButton117(this,"›",573,9,52,44,()=>Step(1)){AccessibleName="Juego siguiente"};
            prev.Enabled=next.Enabled=false;
            edit=new StudioButton117(this,"Personalizar",639,9,240,44,()=>{editing=!editing;edit.Text=editing?"Terminar edición":"Personalizar";RefreshTiles();});
            for(int i=0;i<tiles.Length;i++){
                int n=i;
                var tile=new StudioButton117(this,"",5+i*220,414,214,118,()=>{
                    if(!editing){GoTo129(()=>app.Shortcut129(app.pins129[n]));return;}
                    int id=app.pins129[n];
                    do{id=(id+1)%shortcuts129.Length;}while(app.pins129.Contains(id));
                    app.pins129[n]=id;app.Save129();RefreshTiles();
                });
                tile.RenderContent=(g,hot)=>{
                    int id=app.pins129[n];var hue=glows115[n];
                    Studio117.Plate(g,tile.ClientRectangle,Studio117.Tint(Studio117.Tile,hue,hot?28:13),Studio117.Tile,hot?hue:A(100,hue),17);
                    Studio117.Badge(g,marks129[id],16,15,41,hue);
                    Studio117.Glyph(g,editing?0xe72c:0xe76c,new Rectangle(166,16,34,33),16,hue);
                    Studio117.Text(g,shortcuts129[id],new Rectangle(17,64,181,36),18,Studio117.Paper,true);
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
        void GoTo129(Action action){go=action;Close();}
        void RefreshTiles(){
            for(int i=0;i<4;i++){
                tiles[i].AccessibleName=(editing?"Cambiar acceso · ":"")+shortcuts129[app.pins129[i]];
                tiles[i].Invalidate();
            }
            Invalidate();
        }
        protected override async void OnShown(EventArgs e){
            base.OnShown(e);
            if(preview){games=new[]{new Shortcut{name="Horizonte de cristal",source="Steam",seconds=25740,unlocked=8,total=21}};loaded=true;Step(0);motion.Stop();return;}
            try{
                var shelf=await Task.Run(()=>app.Acquire102(false));
                if(IsDisposed||Disposing)return;
                if(shelf!=null)games=Recent129(shelf.items.ToArray());
            }catch{}
            if(IsDisposed||Disposing)return;
            loaded=true;prev.Enabled=next.Enabled=games.Length>1;Step(0);
        }
        async void Step(int delta){
            if(!loaded)return;
            int token=++revision;
            if(art!=null){art.Dispose();art=null;}
            ambient=Studio117.Violet;phase=0;
            if(games.Length>0)current=(current+games.Length+delta)%games.Length;
            var title=games.Length==0?null:games[current];
            hero.AccessibleName=title==null?"Abrir biblioteca":"Jugar a "+title.name;
            Invalidate(true);if(!quiet129)motion.Start();
            if(title==null||!title.cover)return;
            try{
                var data=await Task.Run(()=>ConsoleLibrary80.Cover(title.game));
                if(data==null||IsDisposed||revision!=token)return;
                using(var stream=new MemoryStream(data))using(var img=Image.FromStream(stream))art=new Bitmap(img);
                if(app.autoTone129)ambient=Cover129(art,ambient);
                hero.Invalidate();
            }catch{}
        }
        protected override void Dispose(bool disposing){
            if(disposing){revision++;motion.Dispose();if(art!=null){art.Dispose();art=null;}}
            base.Dispose(disposing);
        }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);
            var g=e.Graphics;
            Studio117.Heading(g,0xe80f,"Mi inicio",207,386);
            Studio117.Text(g,games.Length==0?"":(current+1).ToString("00")+"   /   "+games.Length.ToString("00"),new Rectangle(391,7,115,46),15,Studio117.Dim,true,true);
            Studio117.Text(g,editing?"Pulsa una tarjeta para cambiar su función. Se guarda al instante.":"Accesos rápidos",new Rectangle(7,359,865,48),editing?16:20,editing?Studio117.Sea:Studio117.Paper,true);
        }
        void PaintHero(Graphics g,bool hot){
            var tone=ambient.IsEmpty?Studio117.Violet:ambient;
            var title=games.Length==0?null:games[current];
            g.SmoothingMode=SmoothingMode.AntiAlias;
            Studio117.Plate(g,hero.ClientRectangle,C(0x10131d),Studio117.Tint(C(0x111321),tone,48),hot?Studio117.Sea:A(134,tone),21);
            var state=g.Save();
            using(var shape=Round(2,2,870,276,20)){
                g.SetClip(shape);
                for(int i=0;i<16;i++){
                    var points=new PointF[54];
                    for(int j=0;j<54;j++){
                        double t=j/53.0;
                        points[j]=new PointF(302+600*(float)t, (float)(221-98*t+62*Math.Cos(t*6+phase*.14+i*.072)+i*4.3));
                    }
                    using(var p=new Pen(A(48+i*4,tone),1.15f))g.DrawLines(p,points);
                }
                using(var fade=new LinearGradientBrush(new Point(231,0),new Point(590,0),C(0x10131d),A(0,C(0x10131d))))g.FillRectangle(fade,231,2,357,276);
                using(var bg=new SolidBrush(C(0x10131d)))g.FillRectangle(bg,2,2,230,276);
                if(art!=null){
                    using(var clip=Round(656,20,174,240,15)){
                        g.SetClip(clip);
                        float z=Math.Max(174f/art.Width,240f/art.Height),w=art.Width*z,h=art.Height*z;
                        g.DrawImage(art,743-w/2,140-h/2,w,h);
                    }
                }else{
                    using(var pen=new Pen(A(155,tone),4))for(int i=0;i<5;i++)g.DrawArc(pen,640+i*9,41+i*9,198-i*18,198-i*18,36+23*i,244);
                    Studio117.Glyph(g,0xe7fc,new Rectangle(687,87,104,104),53,Color.White);
                }
            }
            g.Restore(state);
            Studio117.Text(g,title==null?"LUMA    /    TU BIBLIOTECA":"CONTINUAR JUGANDO    /    "+title.source.ToUpperInvariant(),new Rectangle(35,24,535,29),14,tone,true);
            Studio117.Text(g,title==null?(loaded?"Elige tu primera aventura":"Buscando tus juegos…"):title.name,new Rectangle(33,55,539,92),34,Color.White,true,false,true);
            string sub=title==null?"Encuentra tus juegos instalados y favoritos.":(title.seconds<3600?Math.Max(1,title.seconds/60)+" min":(title.seconds/3600d).ToString("0.#")+" h")+" jugados";
            if(title!=null&&title.total>0&&title.unlocked>=0)sub+="     ·     "+title.unlocked+" de "+title.total+" logros";
            Studio117.Text(g,sub,new Rectangle(35,149,532,33),16,Studio117.Dim);
            Studio117.Plate(g,new Rectangle(33,201,218,52),tone,Studio117.Tint(tone,Color.White,18),tone,13);
            Studio117.Glyph(g,0xe768,new Rectangle(45,205,45,42),18,C(0x111422));
            Studio117.Text(g,title==null?"Abrir biblioteca":title.source=="Streaming"?"Transmitir":"Jugar",new Rectangle(91,205,149,42),17,C(0x111422),true);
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
    // D-pad navigation is confined to Luma's active embedded pages. Leave games,
    // text fields, confirmations and custom pad readers entirely alone.
    void PadNavigation129(){
        var tick=new Timer{Interval=45};int before=-1;
        tick.Tick+=delegate{
            if(!Visible||Front57==null||!(Current57==123||Current57==125||Current57==128||Current57==129||Current57==130||Current57==MenuTab115)||GetForegroundWindow()!=Handle){before=-1;return;}
            var form=Front57.View;
            int now;
            try{now=PadInput60();}catch{tick.Stop();return;}
            int prior=before;before=now;
            if(prior<0||now==0||now==prior)return;
            if((now&8192)!=0){Back57();return;}
            if((now&4096)!=0){
                var button=form.ActiveControl as Button;
                if(button!=null&&button.Enabled)button.PerformClick();
                return;
            }
            if((now&15)!=0)form.SelectNextControl(form.ActiveControl,(now&10)!=0,true,true,true);
        };
        VisibleChanged+=delegate{if(Visible){before=-1;tick.Start();}else tick.Stop();};
        Disposed+=delegate{tick.Dispose();};
    }
}
