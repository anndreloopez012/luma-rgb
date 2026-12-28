using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Windows.Forms;

partial class Luz
{
    void OpenPad61(){
        if(wide154!=null&&wide154.Alive){OpenGamePad158(null,wide154.previous,false);return;}
        OpenPadPage158(null);
    }
    async void OpenPadPage158(PadScope158 scope){
        if(!Require110("controllers")||!Start57(9))return;
        editingPad158=scope;
        try{
            using(var page=new PadPage61(()=>PadGames61(),s=>Layout62(Reference158(s)),(s,v)=>ChangeMap62(s,v),
                s=>Virtual62(Reference158(s)),(s,v)=>ChangeVirtual62(s,v),()=>PadStatus61(),()=>PadCalibrate61(""))){
                page.Connect62(this);page.Setup63(this);
                if(scope!=null)page.Bind158(scope);
                if(standalone57)page.ShowDialog(this);else await Page57(page,9);
            }
        }catch(Exception){MessageBox.Show(this,"No se pudo abrir la configuración del mando.","Luma");}
        finally{if(editingPad158==scope)editingPad158=null;}
    }

    // Face positions are always south, east, west, north. PlayStation is a
    // visual legend over the same logical positions, not a virtual HID driver.
    internal static string PadLayout61(string value){
        if(value=="switch")return "BAYX";
        if(value!=null&&value.Length==4&&"ABXY".All(c=>value.Contains(c)))return value;
        return "ABXY";
    }
    internal static string PadSwap61(string value,int position,char target){
        string map=PadLayout61(value);
        int other=map.IndexOf(target);
        if(position<0||position>3||other<0)throw new ArgumentException();
        var keys=map.ToCharArray();
        keys[other]=keys[position];keys[position]=target;
        return new string(keys);
    }
    internal static string PadFile61(string file){
        if(String.IsNullOrWhiteSpace(file)||!String.Equals(Path.GetExtension(file),".exe",StringComparison.OrdinalIgnoreCase))return "";
        string name=Path.GetFileNameWithoutExtension(file);
        return String.IsNullOrWhiteSpace(name)||name.Length>253||name.IndexOfAny(Path.GetInvalidFileNameChars())>=0?"":name;
    }
    sealed class PadKey61:Button {
        readonly Action<Graphics,bool,bool> draw;
        internal Action<int> adjust158;
        bool hover,down;
        public PadKey61(Action<Graphics,bool,bool> renderer){
            draw=renderer;
            SetStyle(ControlStyles.UserPaint|ControlStyles.SupportsTransparentBackColor|
                ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);
            UseVisualStyleBackColor=false;BackColor=Color.Transparent;
            FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;
            Cursor=Cursors.Hand;UseMnemonic=false;
        }
        protected override void OnMouseEnter(EventArgs e){hover=true;base.OnMouseEnter(e);Invalidate();}
        protected override void OnMouseLeave(EventArgs e){hover=down=false;base.OnMouseLeave(e);Invalidate();}
        protected override void OnMouseDown(MouseEventArgs e){down=true;base.OnMouseDown(e);Invalidate();}
        protected override void OnMouseUp(MouseEventArgs e){down=false;base.OnMouseUp(e);Invalidate();}
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            if(down)g.TranslateTransform(0,1);
            bool ring=LogicalRing156(this)||Focused;
            draw(g,Enabled&&(hover||ring),Enabled);
            if(ring){
                using(var line=new Pen(Color.White,1.3f))
                using(var path=Round(2,2,Width-5,Height-5,Math.Min(10,(Height-6)/2f)))g.DrawPath(line,path);
            }
        }
    }

    sealed partial class PadPage61:Form {
        static readonly string[] positions={"Abajo","Derecha","Izquierda","Arriba"};
        static readonly string[] codes={"xbox","ps","switch"};
        static readonly string[] names={"Xbox","PlayStation","Nintendo"};
        static readonly int[] tones={0x78efd0,0xff879d,0x77c6ff,0xffd785};
        static readonly int[] psTones={0x81baff,0xff8b96,0xf8a1d7,0x7df4ce};
        static readonly Point[] face={new Point(371,246),new Point(409,208),new Point(333,208),new Point(371,170)};
        static Color text=C(0xf4f5ff),sub=C(0xb6bdd9),sea=C(0x70efdd),purple=C(0xbbaaff),dark=C(0x101117);
        readonly Func<string[]> titles;
        readonly Func<string,string> read;
        readonly Action<string,string> write;
        readonly Func<string,bool> getVirtual;
        readonly Action<string,bool> setVirtual;
        readonly Func<string> status;
        readonly Timer pulse=new Timer{Interval=2400};
        readonly ToolTip tips=new ToolTip{InitialDelay=400,AutoPopDelay=10000};
        readonly PadKey61[] presets=new PadKey61[3],buttons=new PadKey61[4],outputs=new PadKey61[4];
        PadKey61 picker,restore,undo,virtualKey;
        Bitmap illustration;
        string game="",local="",general="xbox",notice="",connection="";
        bool virtualOn,failed,canUndo,undoToggle,previousVirtual;
        string previous;
        int selected;
        Panel chooser;
        TextBox query;
        ListBox options;
        string[] games;
        string Effective {get{return local==""?general:local;}}
        string Map {get{return PadLayout61(Effective);}}
        bool General {get{return game=="";}}
        bool PS {get{return Effective=="ps";}}
        string Legend {
            get{int n=Array.IndexOf(codes,Effective);return n<0?"Personalizado":names[n];}
        }
        public PadPage61(Func<string[]> list,Func<string,string> reader,Action<string,string> writer,
            Func<string,bool> virtualReader,Action<string,bool> virtualWriter,Func<string> report,Action calibrate){
            titles=list;read=reader;write=writer;getVirtual=virtualReader;setVirtual=virtualWriter;status=report;
            AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;BackColor=dark;ForeColor=text;
            ClientSize=new Size(884,542);Text="Luma · Mando";ShowInTaskbar=false;Name="Mando61";
            illustration=new Bitmap(503,367);
            using(var g=Graphics.FromImage(illustration))DrawPad(g);
            picker=Key61("profile","Elegir perfil",519,5,364,62,ShowPicker,(g,hot,on)=>{
                DrawProfile158(g,hot);
            });
            for(int i=0;i<3;i++){
                int n=i,w=i==1?118:94;
                presets[i]=Key61("preset"+i,names[i],new[]{537,639,765}[i],127,w,55,()=>EditMap(codes[n]),(g,hot,on)=>{
                    bool active=Effective==codes[n];
                    Tile(g,0,0,w-1,54,11,active?0x433969:hot?0x343656:0x23263c,active?0xb49dff:hot?0x737198:0x3b405c);
                    for(int j=0;j<4;j++){
                        int x=w/2-19+13*j;
                        Color tone=n==1?C(psTones[j]):C(tones["ABXY".IndexOf(PadLayout61(codes[n])[j])]);
                        if(n==1)Shape(g,j,x,16,3.9f,tone,1.35f);
                        else Circle(g,x,16,3.4f,tone);
                    }
                    Copy(g,names[n],2,24,w-4,24,14,active?text:sub,true);
                });
            }
            for(int i=0;i<4;i++){
                int n=i;
                buttons[i]=Key61("face"+i,positions[i],face[i].X-21,face[i].Y-21,42,42,()=>Choose(n),(g,hot,on)=>{
                    int mark="ABXY".IndexOf(Map[n]);Color tone=C(PS?psTones[mark]:tones[mark]);
                    Circle(g,21,21,20.3f,C(0x101326));
                    if(n==selected||hot)Ring61(g,21,21,19.2f,n==selected?tone:text,2);
                    Disk(g,21,21,16,n==selected?A(255,tone):C(0x454d69),n==selected?Dim(tone,.76):C(0x1a1d2e));
                    Ring61(g,21,21,15.6f,A(93,text),1);
                    var ink=n==selected?dark:tone;
                    if(PS)Shape(g,mark,21,21,7,ink,2.3f);
                    else Copy(g,Map[n].ToString(),2,0,38,41,17,ink,true);
                });
            }
            for(int i=0;i<4;i++){
                int n=i;
                outputs[i]=Key61("output"+i,"Enviar "+"ABXY"[i],537+i*82,251,76,48,
                    ()=>{if(Map[selected]!="ABXY"[n])EditMap(PadSwap61(Effective,selected,"ABXY"[n]));},(g,hot,on)=>{
                    bool current=Map[selected]=="ABXY"[n];
                    Color tone=C(PS?psTones[n]:tones[n]);
                    Tile(g,0,0,75,47,11,current?tone.ToArgb():hot?0x393a55:0x242941,current?tone.ToArgb():hot?0x777c9a:0x3a405a);
                    if(PS){
                        Shape(g,n,25,23,7,current?dark:tone,2);
                        Copy(g,"ABXY"[n].ToString(),38,0,22,46,15,current?dark:sub,true);
                    }else Copy(g,"ABXY"[n].ToString(),0,0,76,46,19,current?dark:tone,true);
                });
            }
            virtualKey=Key61("virtual","Salida Xbox virtual",536,346,327,37,OutputDialog63,(g,hot,on)=>{
                if(host63!=null){RenderOutput63(g,hot);return;}
                Copy(g,"Salida Xbox virtual",0,0,208,36,16,hot?sea:text);
                Copy(g,virtualOn?"Activa":"Inactiva",204,0,68,36,13,virtualOn?sea:sub,true);
                Tile(g,276,6,48,24,12,virtualOn?0x72e9d2:0x3b415a,hot?0xffffff:virtualOn?0x75e9d2:0x505674);
                Circle(g,virtualOn?312:288,18,8.4f,virtualOn?dark:text);
            });
            ActionKey("calibrate","Calibrar",0xe7fc,418,164,()=>{
                try{if(host63!=null)host63.PadCalibrate61(game);else calibrate();ReadStatus();}catch(Exception){Feedback("No se pudo iniciar la calibración.",true);}
            });
            undo=ActionKey("undo","Deshacer",0xe7a7,592,125,Undo);
            restore=ActionKey("reset","Restablecer",0xe72c,727,155,()=>EditMap(General?"xbox":""));
            SetProfile("");
            ReadStatus();
            pulse.Tick+=delegate{if(Visible&&Enabled&&(ContainsFocus||LogicalPad156(this)))ReadStatus();};
            Shown+=delegate{pulse.Start();};
        }
        PadKey61 Key61(string id,string label,int x,int y,int w,int h,Action action,Action<Graphics,bool,bool> draw){
            var button=new PadKey61(draw){Name=id,Text=label,AccessibleName=label,Bounds=new Rectangle(x,y,w,h),TabIndex=Controls.Count};
            button.Click+=delegate{
                if(chooser!=null&&chooser.Visible){DismissPicker();return;}
                action();
            };
            Controls.Add(button);return button;
        }
        PadKey61 ActionKey(string id,string label,int icon,int x,int w,Action action){
            return Key61(id,label,x,483,w,42,action,(g,hot,on)=>{
                Tile(g,0,0,w-1,41,11,hot?0x423c66:0x1e2134,hot?0xa28bff:0x363951);
                Glyph(g,icon,8,0,25,42,15,on?purple:C(0x787d93));
                Copy(g,label,31,0,w-38,41,14,on?text:C(0x868ba1),true);
            });
        }
        void ReadStatus(){
            string value;
            try{value=status();}catch{value=null;}
            if(String.IsNullOrWhiteSpace(value))value="Estado del mando no disponible";
            if(value==connection)return;
            connection=value;Invalidate(new Rectangle(0,0,513,74));
        }
        void Feedback(string value,bool problem){notice=value;failed=problem;Invalidate(new Rectangle(0,464,410,78));}
        void SetProfile(string key){
            try{
                string basic=read("")??"";
                if(basic=="")basic="xbox";
                string detail=key==""?"":read(key)??"";
                bool use=key!=""&&getVirtual(key);
                general=basic;local=detail;game=key;virtualOn=use;canUndo=false;selected=0;
                Feedback(General?"Perfil general":Context158?(local==""?"Elige un modo para guardar":"Perfil de juego activo"):local==""?"Usa el perfil general":"Perfil propio del juego",false);
                RefreshUI();
            }catch{Feedback("No se pudo leer el perfil.",true);}
        }
        void RefreshUI(){
            picker.AccessibleName="Perfil · "+DisplayKey(game);
            tips.SetToolTip(picker,picker.AccessibleName+"  ·  Ctrl + F");
            for(int i=0;i<4;i++){
                buttons[i].AccessibleName=positions[i]+" · envía "+Map[i];
                tips.SetToolTip(buttons[i],buttons[i].AccessibleName);
                outputs[i].AccessibleName=positions[selected]+" · asignar "+"ABXY"[i];
                int other=Map.IndexOf("ABXY"[i]);
                tips.SetToolTip(outputs[i],other==selected?"Ya está asignado":"Intercambiar con "+positions[other].ToLowerInvariant());
            }
            virtualKey.Visible=host63!=null||!General;
            virtualKey.AccessibleName=host63!=null?"Salida en Windows":"Salida Xbox virtual "+(virtualOn?"activa":"inactiva");
            restore.Enabled=General?general!="xbox":local!="";
            tips.SetToolTip(restore,General?"Recuperar la distribución Xbox":"Usar la distribución general en este juego");
            undo.Enabled=canUndo;
            Invalidate(true);
        }
        void Choose(int index){
            selected=index;RefreshUI();
            if(Context158&&host63!=null&&host63.wide154!=null)
                PadFocus153(outputs["ABXY".IndexOf(Map[index])]);
        }
        void EditMap(string next){
            string before=General?general:local;
            if(next==before&&(!Context158||host63==null||host63.Reference158(game)==game))return;
            try{
                write(game,next);
                previous=before;undoToggle=false;canUndo=true;
                if(General)general=next;else local=next;
                Feedback(next==""?"Usa el perfil general":General?"Perfil general guardado":"Distribución del juego guardada",false);
                RefreshUI();
            }catch{Feedback("No se guardó la distribución. Vuelve a intentarlo.",true);}
        }
        void WriteVirtual(bool next){
            if(General||virtualOn==next)return;
            try{
                setVirtual(game,next);
                previousVirtual=virtualOn;undoToggle=true;canUndo=true;virtualOn=next;
                Feedback(next?"Salida virtual activada para el juego":"Salida virtual desactivada para el juego",false);
                RefreshUI();
            }catch{Feedback("No se guardó la salida virtual.",true);}
        }
        void Undo(){
            if(!canUndo)return;
            if(undoToggle)WriteVirtual(previousVirtual);else EditMap(previous);
            if(!failed){canUndo=false;undo.Enabled=false;Feedback("Se deshizo el último cambio.",false);}
        }
        protected override void Dispose(bool disposing){
            if(disposing){
                pulse.Dispose();tips.Dispose();
                if(illustration!=null){illustration.Dispose();illustration=null;}
                if(thumbnail158!=null){thumbnail158.Dispose();thumbnail158=null;}
            }
            base.Dispose(disposing);
        }

        // Search remains part of this page, above the editor, with focus
        // returning to the source when the picker is dismissed.
        void ShowPicker(){
            try{
                games=new[]{""}.Concat((titles()??new string[0]).Concat(new[]{game}).Where(s=>!String.IsNullOrWhiteSpace(s))
                    .Distinct(StringComparer.CurrentCultureIgnoreCase).OrderBy(s=>s,StringComparer.CurrentCultureIgnoreCase)).ToArray();
            }catch{Feedback("No se pudo cargar la lista de juegos.",true);return;}
            if(chooser==null){
                chooser=new Panel{Name="profiles",Bounds=new Rectangle(519,5,364,440),BackColor=C(0x1b1e30),Visible=false};
                Radius53(chooser,15);Controls.Add(chooser);
                var heading=Label51(chooser,"Elegir perfil",16,10,126,27,17,true);
                heading.ForeColor=text;
                Btn51(chooser,"Elegir .exe",149,9,111,32,BrowseGame);
                Btn51(chooser,"Cerrar",268,9,80,32,DismissPicker);
                var search=new Panel{Bounds=new Rectangle(15,52,333,38),BackColor=C(0x292e46)};
                Radius53(search,8);chooser.Controls.Add(search);
                search.Paint+=(o,e)=>Glyph(e.Graphics,0xe721,3,0,32,36,14,purple);
                query=new TextBox{BorderStyle=BorderStyle.None,Bounds=new Rectangle(36,7,288,24),AccessibleName="Buscar juego",
                    BackColor=search.BackColor,ForeColor=text,Font=new Font("Segoe UI",16,GraphicsUnit.Pixel),MaxLength=120};
                search.Controls.Add(query);
                options=new ListBox{BorderStyle=BorderStyle.None,IntegralHeight=false,BackColor=chooser.BackColor,ForeColor=text,
                    Bounds=new Rectangle(12,100,340,279),DrawMode=DrawMode.OwnerDrawVariable,AccessibleName="Perfiles disponibles",
                    Font=new Font("Segoe UI Semibold",14,GraphicsUnit.Pixel)};
                options.MeasureItem+=(o,e)=>{
                    if(e.Index>=0&&e.Index<options.Items.Count)
                        e.ItemHeight=Math.Min(195,Row57(DisplayKey((string)options.Items[e.Index]),268,options.Font,43));
                };
                options.DrawItem+=(o,e)=>{
                    if(e.Index<0||e.Index>=options.Items.Count)return;
                    string key=(string)options.Items[e.Index];
                    var r=e.Bounds;
                    e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
                    if((e.State&DrawItemState.Selected)!=0)Tile(e.Graphics,r.Left+1,r.Top+1,r.Width-3,r.Height-3,9,0x443971,0x73609e);
                    else using(var fill=new SolidBrush(options.BackColor))e.Graphics.FillRectangle(fill,r);
                    Glyph(e.Graphics,key==""?0xe77b:0xe7fc,r.X+6,r.Y,27,r.Height,15,purple);
                    Copy(e.Graphics,DisplayKey(key),r.X+39,r.Y+2,r.Width-73,r.Height-4,14,text);
                    if(key==game)Glyph(e.Graphics,0xe73e,r.Right-29,r.Y,23,r.Height,14,sea);
                };
                chooser.Controls.Add(options);
                var help=Label51(chooser,"",16,389,324,42,13,false);
                Action filter=()=>{
                    string find=query.Text.Trim();
                    options.BeginUpdate();
                    try{
                        options.Items.Clear();
                        foreach(string key in games)
                            if(DisplayKey(key).IndexOf(find,StringComparison.CurrentCultureIgnoreCase)>=0)options.Items.Add(key);
                        if(options.Items.Count>0)options.SelectedIndex=Math.Max(0,options.Items.IndexOf(game));
                    }finally{options.EndUpdate();}
                    help.Text=options.Items.Count==0?"Sin coincidencias. Usa «Elegir .exe» para añadir el juego.":games.Length==1?
                        "Usa «Elegir .exe» para crear el perfil de un juego.":"Escribe para buscar. Pulsa Intro para elegir.";
                };
                query.TextChanged+=delegate{filter();};
                options.MouseClick+=(o,e)=>{int i=options.IndexFromPoint(e.Location);if(e.Button==MouseButtons.Left&&i>=0)ChooseProfile(i);};
                chooser.Tag=filter;
            }
            picker.Hide();virtualKey.Hide();
            foreach(var key in presets.Concat(outputs))key.Hide();
            chooser.Visible=true;chooser.BringToFront();
            query.Clear();((Action)chooser.Tag)();query.Focus();
        }
        void BrowseGame(){
            using(var dialog=new OpenFileDialog{Title="Selecciona el ejecutable del juego",Filter="Ejecutables de juegos (*.exe)|*.exe",
                CheckFileExists=true,CheckPathExists=true,Multiselect=false,DereferenceLinks=false,RestoreDirectory=true}){
                if(dialog.ShowDialog(TopLevelControl)!=DialogResult.OK)return;
                string key;
                try{key=host63==null?PadFile61(dialog.FileName):host63.BindPath68(dialog.FileName,true);}
                catch{Feedback("No se pudo guardar el perfil del juego.",true);return;}
                DismissPicker();
                if(key==""){Feedback("Selecciona un archivo de juego .exe válido.",true);return;}
                SetProfile(key);
                if(!failed&&local==""&&!virtualOn)Feedback("Elige una distribución para guardar el perfil.",false);
            }
        }
        string DisplayKey(string key){return key==""?"General":key=="General"?"General  ·  Juego":host63==null?key:host63.GameLabel68(key);}
        void ChooseProfile(int index){
            if(index<0||index>=options.Items.Count)return;
            string key=(string)options.Items[index];DismissPicker();SetProfile(key);
        }
        void DismissPicker(){
            chooser.Hide();picker.Show();virtualKey.Visible=host63!=null||!General;
            foreach(var key in presets.Concat(outputs))key.Show();
            picker.Focus();
        }
        protected override bool ProcessCmdKey(ref Message msg,Keys key){
            if(chooser!=null&&chooser.Visible){
                if(key==Keys.Escape){DismissPicker();return true;}
                if(key==Keys.Enter&&options.SelectedIndex>=0&&(options.Focused||query.Focused)){ChooseProfile(options.SelectedIndex);return true;}
                if(query.Focused&&(key==Keys.Down||key==Keys.Up)&&options.Items.Count>0){
                    options.SelectedIndex=Math.Max(0,Math.Min(options.Items.Count-1,options.SelectedIndex+(key==Keys.Up?-1:1)));return true;
                }
            }else{
                if(key==(Keys.Control|Keys.F)){ShowPicker();return true;}
                if(key==(Keys.Control|Keys.Z)){Undo();return true;}
                if(buttons.Any(b=>b.Focused)){
                    int n=key==Keys.Down?0:key==Keys.Right?1:key==Keys.Left?2:key==Keys.Up?3:-1;
                    if(n>=0){buttons[n].Focus();Choose(n);return true;}
                }
            }
            return base.ProcessCmdKey(ref msg,key);
        }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);var g=e.Graphics;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            Tile(g,2,10,48,48,15,0x30284f,0x5a4b87);
            Glyph(g,0xe7fc,2,10,48,48,24,purple);
            Copy(g,"Mando",64,1,190,34,25,text);
            Copy(g,connection,65,33,271,32,14,sub);
            if(illustration!=null)g.DrawImageUnscaled(illustration,0,78);
            Copy(g,"BOTONES FRONTALES",21,91,216,25,12,sub);
            Tile(g,352,90,132,27,13,0x1c2139,0x4b527b);
            Copy(g,Legend,353,90,130,27,13,sea,true);
            Copy(g,"Elige un botón de color sobre el mando.",12,398,479,28,15,text,true);
            Tile(g,519,78,363,366,17,0x191d2c,0x33374c);
            Copy(g,"Distribución",537,90,160,29,19,text);
            Copy(g,General?"General":local==""?"Heredada":"Del juego",720,91,139,26,13,purple,false,true);
            Rule(g,538,196,862,196,0x34384d);
            Copy(g,"Botón seleccionado",537,204,185,25,14,sub);
            Copy(g,positions[selected],537,222,158,27,17,text);
            Copy(g,"Envía",693,212,93,29,14,sub,false,true);
            Glyph(g,0xe72a,788,210,34,32,15,sub);
            Copy(g,Map[selected].ToString(),823,208,34,35,21,C(tones["ABXY".IndexOf(Map[selected])]),true);
            Copy(g,"Elige otra salida para intercambiar los botones.",538,299,323,35,13,sub);
            Rule(g,538,338,862,338,0x34384d);
            if(host63!=null){
                var policy=host63.Policy63(game);
                Copy(g,policy=="follow"?"Sigue el modo elegido. Xbox tiene prioridad al jugar en su aplicación.":policy=="auto"?"Automática según la aplicación. Abre Salida en Windows para seguir el modo.":"Se usa el mando físico. Xbox tiene prioridad en su aplicación.",538,382,324,57,13,sub);
            }else if(General){
                Glyph(g,0xe73e,535,350,22,24,14,sea);
                Copy(g,"Biblioteca y Xbox",564,347,292,29,16,text);
                Copy(g,"Los juegos sin distribución propia también usan este perfil.",538,377,317,51,14,sub);
            }else{
                Copy(g,"Activa solo si el juego necesita XInput. Combinar con Steam Input puede duplicar pulsaciones.",538,382,324,56,13,sub);
            }
            Rule(g,1,462,882,462,0x303448);
            Copy(g,notice,2,476,238,25,15,failed?C(0xffaba7):sea);
            Copy(g,Context158?"Se aplica al iniciar este juego.":"Elige el modo antes de jugar.",2,500,239,31,13,sub);
        }

        static void Copy(Graphics g,string value,int x,int y,int w,int h,int size,Color color,bool center=false,bool right=false){
            if(!right){Title54(g,value,new Rectangle(x,y,w,h),size,color,center);return;}
            using(var font=new Font("Segoe UI Semibold",size,GraphicsUnit.Pixel))
            using(var ink=new SolidBrush(color))
            using(var fmt=new StringFormat{Alignment=StringAlignment.Far,LineAlignment=StringAlignment.Center})
                g.DrawString(value,font,ink,new Rectangle(x,y,w,h),fmt);
        }
        static void Glyph(Graphics g,int icon,int x,int y,int w,int h,int size,Color color){
            using(var font=new Font("Segoe MDL2 Assets",size,GraphicsUnit.Pixel))
            using(var ink=new SolidBrush(color))
            using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
                g.DrawString(((char)icon).ToString(),font,ink,new Rectangle(x,y,w,h),fmt);
        }
        static Color Dim(Color tone,double factor){
            return Color.FromArgb((int)(tone.R*factor),(int)(tone.G*factor),(int)(tone.B*factor));
        }
        static void Tile(Graphics g,float x,float y,float width,float height,float radius,int fill,int border){
            using(var path=Round(x+.5f,y+.5f,width-1,height-1,radius))
            using(var brush=new SolidBrush(C(KeyColor62(fill))))
            using(var pen=new Pen(C(KeyColor62(border)))){g.FillPath(brush,path);g.DrawPath(pen,path);}
        }
        static void Rule(Graphics g,float x,float y,float right,float bottom,int rgb,float width=1){
            using(var pen=new Pen(C(rgb),width){StartCap=LineCap.Round,EndCap=LineCap.Round})g.DrawLine(pen,x,y,right,bottom);
        }
        static void Circle(Graphics g,float x,float y,float r,Color color){
            using(var b=new SolidBrush(color))g.FillEllipse(b,x-r,y-r,r*2,r*2);
        }
        static void Ring61(Graphics g,float x,float y,float r,Color color,float width){
            using(var line=new Pen(color,width))g.DrawEllipse(line,x-r,y-r,2*r,2*r);
        }
        static void Disk(Graphics g,float x,float y,float r,Color top,Color bottom){
            using(var b=new LinearGradientBrush(new PointF(x,y-r),new PointF(x,y+r),top,bottom))
                g.FillEllipse(b,x-r,y-r,r*2,r*2);
        }
        static void Shape(Graphics g,int n,float x,float y,float r,Color color,float width){
            using(var p=new Pen(color,width){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round}){
                r*=.84f;
                if(n==0){g.DrawLine(p,x-r,y-r,x+r,y+r);g.DrawLine(p,x+r,y-r,x-r,y+r);}
                if(n==1)g.DrawEllipse(p,x-r*1.2f,y-r*1.2f,r*2.4f,r*2.4f);
                if(n==2)g.DrawRectangle(p,x-r,y-r,2*r,2*r);
                if(n==3)g.DrawPolygon(p,new[]{new PointF(x,y-r*1.4f),new PointF(x-r*1.3f,y+r),new PointF(x+r*1.3f,y+r)});
            }
        }

        // A single cached vector render keeps pointer movement inexpensive.
        static void Glow61(Graphics g,float x,float y,float w,float h,Color tone){
            using(var path=new GraphicsPath()){
                path.AddEllipse(x-w/2,y-h/2,w,h);
                using(var b=new PathGradientBrush(path){CenterColor=tone,SurroundColors=new[]{A(0,tone)}})g.FillPath(b,path);
            }
        }
        static GraphicsPath Shell61(){
            var p=new GraphicsPath();
            p.AddBezier(250,72,205,72,174,66,140,64);
            p.AddBezier(140,64,111,63,94,73,82,96);
            p.AddBezier(82,96,62,140,43,234,51,278);
            p.AddBezier(51,278,57,312,90,317,111,292);
            p.AddBezier(111,292,128,273,143,252,162,238);
            p.AddBezier(162,238,182,239,191,254,217,242);
            p.AddBezier(217,242,238,232,266,232,286,242);
            p.AddBezier(286,242,309,254,326,238,342,238);
            p.AddBezier(342,238,360,252,374,275,391,292);
            p.AddBezier(391,292,412,317,445,312,452,278);
            p.AddBezier(452,278,461,234,441,141,421,96);
            p.AddBezier(421,96,409,73,391,63,363,64);
            p.AddBezier(363,64,328,66,299,72,250,72);
            p.CloseFigure();return p;
        }
        static void DrawPad(Graphics g){
            g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            using(var backdrop=Round(.5f,.5f,501,365,18))
            using(var bg=new LinearGradientBrush(new Point(0,0),new Point(503,367),C(0x22223f),C(0x121727)))
            using(var edge=new Pen(C(0x393850))){
                g.FillPath(bg,backdrop);g.DrawPath(edge,backdrop);
                g.SetClip(backdrop);
            }
            Glow61(g,123,174,441,394,A(112,C(0x795deb)));
            Glow61(g,390,145,352,330,A(86,C(0x44cfd6)));
            for(int y=48;y<320;y+=14)for(int x=13;x<499;x+=14)Circle(g,x,y,.85f,A(50,purple));
            for(int i=0;i<4;i++)Ring61(g,251,216,157+22*i,A(29,sub),1);
            Glow61(g,251,276,471,96,A(212,C(0x050819)));
            for(int side=0;side<2;side++){
                var state=g.Save();
                if(side==1){g.TranslateTransform(503,0);g.ScaleTransform(-1,1);}
                g.TranslateTransform(90,62);g.RotateTransform(-10);
                Tile(g,9,-7,61,27,9,0x373d56,0x8a93b8);
                Tile(g,0,0,86,22,9,0x1a1c2a,0x5d698f);
                Rule(g,8,4,73,4,0x667397,1.4f);
                g.Restore(state);
            }
            using(var silhouette=Shell61()){
                using(var body=new LinearGradientBrush(new Point(227,64),new Point(301,296),C(0x666c8b),C(0x1a2138))){
                    body.InterpolationColors=new ColorBlend{
                        Positions=new[]{0f,.15f,.49f,.8f,1f},
                        Colors=new[]{C(0x657094),C(0x404961),C(0x33384b),C(0x262b40),C(0x171b2e)}
                    };
                    g.FillPath(body,silhouette);
                }
                var clipped=g.Save();g.SetClip(silhouette,CombineMode.Intersect);
                Glow61(g,112,110,265,182,A(73,purple));Glow61(g,375,115,196,166,A(52,sea));
                for(int side=0;side<2;side++){
                    var s=g.Save();
                    if(side==1){g.TranslateTransform(503,0);g.ScaleTransform(-1,1);}
                    using(var grip=new GraphicsPath()){
                        grip.AddBezier(69,116,92,199,144,194,143,257);
                        grip.AddLine(143,257,109,322);grip.AddLine(109,322,22,322);grip.CloseFigure();
                        using(var fill=new LinearGradientBrush(new Point(46,229),new Point(128,250),C(0x333852),C(0x101429)))
                            g.FillPath(fill,grip);
                        using(var pen=new Pen(C(0x566282),1))g.DrawPath(pen,grip);
                        g.SetClip(grip,CombineMode.Intersect);
                        for(int j=0;j<32;j++)for(int i=0;i<15;i++)Circle(g,47+i*6+(j%2)*3,145+j*5,1,A(70,C(0x8991b5)));
                    }
                    g.Restore(s);
                }
                g.Restore(clipped);
                using(var rim=new LinearGradientBrush(new Point(63,84),new Point(435,249),C(0xb7a7ff),C(0x4f9aaa)))
                using(var edge=new Pen(rim,1.35f))g.DrawPath(edge,silhouette);
            }
            // Stippled rubber, recessed stick wells and directional pad.
            Stick(g,130,129,36,purple);Stick(g,308,209,33,sea);
            Disk(g,190,207,34,C(0x171b30),C(0x454f69));
            Circle(g,190,207,32,C(0x12152a));
            using(var cross=new GraphicsPath()){
                cross.AddPolygon(new[]{new Point(181,180),new Point(199,180),new Point(199,198),new Point(217,198),
                    new Point(217,216),new Point(199,216),new Point(199,234),new Point(181,234),new Point(181,216),
                    new Point(163,216),new Point(163,198),new Point(181,198)});
                using(var pen=new Pen(C(0x707995),1.1f){LineJoin=LineJoin.Round})
                using(var fill=new LinearGradientBrush(new Point(188,180),new Point(192,236),C(0x535d77),C(0x23283c))){
                    g.FillPath(fill,cross);g.DrawPath(pen,cross);
                }
            }
            foreach(var p in new[]{new Point(190,188),new Point(190,226),new Point(170,207),new Point(210,207)})
                Circle(g,p.X,p.Y,2,C(0x8895ab));
            // Compact display with a lit waveform and the four system keys.
            Tile(g,206,94,91,50,10,0x191c2a,0x737e9f);Tile(g,211,99,81,40,7,0x0f1528,0x2b3850);
            Ribbon56(g,217,118,68,24,purple,sea,.9);
            for(int i=0;i<4;i++){
                int x=new[]{187,221,282,316}[i],y=i==0||i==3?106:163;
                Disk(g,x,y,10,C(0x737e98),C(0x1c2233));Circle(g,x,y,8.4f,C(0x242a41));
                Glyph(g,new[]{0xe72b,0xe739,0xe80f,0xe700}[i],x-8,y-8,16,16,9,sub);
            }
            for(int i=0;i<4;i++)Circle(g,242+6*i,184,1.6f,i==0?sea:C(0x626e8d));
            Tile(g,240,68,23,4,2,0x91ffee,0x68e2dc);
            Glow61(g,251,70,83,25,A(88,sea));
            Circle(g,371,130,59,A(81,C(0x101428)));
            Ring61(g,371,130,60,A(68,sea),1);
        }
        static void Stick(Graphics g,int x,int y,int r,Color tone){
            Circle(g,x,y+2,r+3,C(0x1c2032));Ring61(g,x,y,r+2,C(0x697490),1.4f);
            Disk(g,x,y,r,C(0x101329),C(0x373e5a));
            Ring61(g,x,y,r-3,A(176,tone),1.6f);Circle(g,x,y,r-6,C(0x090c1a));
            Disk(g,x,y-2,r-8,C(0x56607b),C(0x191c2a));Ring61(g,x,y-2,r-8,C(0x7886a8),1);
            Disk(g,x,y-2,r-13,C(0x171c2c),C(0x383e53));
            for(int i=0;i<36;i++){
                double a=i*Math.PI/18;
                Circle(g,x+(float)Math.Cos(a)*(r-10),y-2+(float)Math.Sin(a)*(r-10),.85f,A(70,sub));
            }
        }
    }
}
