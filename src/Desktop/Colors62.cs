using System;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using System.Text.RegularExpressions;
using Microsoft.Win32;
partial class Luz {
    internal sealed class Palette62 {
        public string id,name,accent,secondary,background;
        public Palette62(string code,string title,string a,string b,string bg){
            id=code;name=title;accent="#"+a;secondary="#"+b;background="#"+bg;
        }
    }
    static readonly Palette62[] Looks62={
        new Palette62("aurora","Aurora","B7A9FF","60E6BA","101117"),
        new Palette62("ocean","Abisal","72BFFF","5AF2ED","081521"),
        new Palette62("ember","Brasa","FF956A","FFD687","1B1012"),
        new Palette62("orchid","Orquídea","FF94D0","ADABFF","1A0E20"),
        new Palette62("forest","Bosque","7CE6A1","D7F87C","0B1918"),
        new Palette62("solar","Eclipse","FFDA60","FF9475","171513")
    };
    static Palette62 look62=Looks62[0];
    static string icons62="auto";
    static string effective62="xbox";
    static int Rgb62(string value){return Convert.ToInt32(value.Substring(1),16);}
    static int Accent62 {get{return Rgb62(look62.accent);}}
    static int Second62 {get{return Rgb62(look62.secondary);}}
    static int Background62 {get{return Rgb62(look62.background);}}
    static int Mix62(int a,int b,int percent){
        int result=0;
        for(int i=0;i<24;i+=8)result|=((((a>>i)&255)*(100-percent)+((b>>i)&255)*percent)/100)<<i;
        return result;
    }
    static int KeyColor62(int value){
        if(look62==null||look62.id=="aurora")return value;
        switch(value){
            case 0x101117:case 0x101320:case 0x111522:return Background62;
            case 0x1c1e29:case 0x191d2c:case 0x1b1e30:return Mix62(Background62,Accent62,9);
            case 0x222737:case 0x23263c:case 0x242941:case 0x1e2134:return Mix62(Background62,Accent62,15);
            case 0x2e3041:case 0x393d57:case 0x33374c:return Mix62(Background62,Accent62,24);
            case 0x7454ea:case 0x6853bc:return Mix62(Background62,Accent62,51);
            case 0x433969:case 0x30284f:case 0x524883:return Mix62(Background62,Accent62,33);
            case 0xb7a9ff:case 0xbbaaff:case 0xb399ff:case 0xb49dff:case 0xa897f8:return Accent62;
            case 0x60e6ba:case 0x70efdd:case 0x72e9d2:return Second62;
            default:return value;
        }
    }
    // Use contrast-adjusted UI colors without ever rewriting a physical LED color.
    static string Readable62(string hex){
        int value=Convert.ToInt32(hex,16);
        for(int n=0;n<12;n++){
            var c=C(value);if(c.R*299+c.G*587+c.B*114>=156000)break;
            value=Mix62(value,0xffffff,12);
        }
        return value.ToString("X6");
    }
    internal static Palette62 ParseLook62(string value){
        if(value==null)return null;
        if(Regex.IsMatch(value,@"\Acustom:[0-9a-fA-F]{6}:[0-9a-fA-F]{6}\z")){
            var parts=value.Split(':');
            return new Palette62("custom","Personalizada",Readable62(parts[1]),Readable62(parts[2]),"101117");
        }
        return Looks62.FirstOrDefault(x=>"palette:"+x.id==value);
    }
    static bool IconOk62(string s){return s=="auto"||s=="xbox"||s=="ps"||s=="switch";}
    static string IconMode62(string mode){return mode=="switch"||mode=="ps"?mode:"xbox";}
    static string LookCode62(Palette62 p){return p.id!="custom"?"palette:"+p.id:"custom:"+p.accent.Substring(1)+":"+p.secondary.Substring(1);}
    static object Summary62(){return new{look62.id,look62.accent,look62.secondary,look62.background,icons=icons62,effective=effective62};}
    void ReadLook62(){
        try{
            using(var k=Registry.CurrentUser.OpenSubKey(key)){
                if(k!=null){
                    var pair=Convert.ToString(k.GetValue("Look62","")).Split('|');
                    if(pair.Length==2&&IconOk62(pair[1])){
                        look62=ParseLook62(pair[0])??Looks62[0];icons62=pair[1];
                    }
                }
            }
        }catch{}
        ApplyLook62();
    }
    void ApplyLook62(){
        bg=C(KeyColor62(0x101117));lav=C(Accent62);mint=C(Second62);accent=C(KeyColor62(0x7454ea));
        card=C(KeyColor62(0x1c1e29));stroke=C(KeyColor62(0x2e3041));surface=C(KeyColor62(0x222737));
        BackColor=C(KeyColor62(0x111522));
        PadPage61.RefreshLook62();
    }
    string MobileLook62(string change){
        if(change!=""){
            var theme=ParseLook62(change);
            string icons=change.StartsWith("icons:",StringComparison.Ordinal)?change.Substring(6):null;
            if(theme==null&&!IconOk62(icons))return null;
            if(theme==null)theme=look62;
            if(icons==null)icons=icons62;
            using(var k=Registry.CurrentUser.CreateSubKey(key))k.SetValue("Look62",LookCode62(theme)+"|"+icons);
            icons62=icons;look62=theme;
            ApplyLook62();PadTick61();
            foreach(var layer in layers57){layer.View.BackColor=bg;layer.View.Invalidate(true);}
            Render();
        }
        return Json4(new{look62.id,look62.accent,look62.secondary,look62.background,palettes=Looks62,icons=icons62,effective=effective62});
    }
    void PublishLook62(string mode,LivePad62 pad){
        effective62=icons62=="auto"?IconMode62(mode):icons62;
        string guid=pad==null?"":(pad.guid??"");
        if(!Regex.IsMatch(guid,@"\A[0-9a-fA-F]{32}\z"))guid="-";
        string next=String.Join(" ",new[]{look62.accent.Substring(1),look62.secondary.Substring(1),look62.background.Substring(1),effective62,look62.id,guid});
        if(next!=published62&&PadWrite61(PadFolder61,"look62.txt",next))published62=next;
        if(display62!=next&&PadWrite61(wd,"look62.txt",next))display62=next;
    }
    async void Appearance62(){
        try{
            using(var form=new LookPage62(this)){
                if(standalone57)form.ShowDialog(this);else await Page57(form,4);
            }
        }catch{MessageBox.Show(this,"No se pudo mostrar la configuración de apariencia.","Luma");}
    }
    class Board62:Form {
        protected static Color Ink {get{return C(Accent62);}}
        protected static Color Sea {get{return C(Second62);}}
        protected static Color Muted {get{return C(0xbfc3da);}}
        protected static Color White {get{return C(0xf6f7ff);}}
        protected static int Surface {get{return Mix62(Background62,Accent62,9);}}
        protected static int Edge {get{return Mix62(Background62,Accent62,22);}}
        protected string feedback="";
        public Board62(){
            AutoScaleMode=AutoScaleMode.None;ShowInTaskbar=false;DoubleBuffered=true;KeyPreview=true;
            ClientSize=new Size(884,542);BackColor=C(Background62);ForeColor=White;
            KeyDown+=delegate(object sender,KeyEventArgs e){if(e.KeyCode==Keys.Escape){e.Handled=true;Close();}};
        }
        protected static void Label62(Graphics g,string text,int x,int y,int w,int h,int size,Color c,bool center=false){
            using(var f=new Font(size>=14?"Segoe UI Semibold":"Segoe UI",size,GraphicsUnit.Pixel))
            using(var b=new SolidBrush(c))
            using(var sf=new StringFormat{FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter,
                LineAlignment=StringAlignment.Center,Alignment=center?StringAlignment.Center:StringAlignment.Near})
                g.DrawString(text,f,b,new RectangleF(x,y,w,h),sf);
        }
        protected static void Box62(Graphics g,float x,float y,float w,float h,int r,int fill,int stroke){
            using(var shape=Round(x+.6f,y+.6f,w-1.4f,h-1.4f,r))
            using(var brush=new SolidBrush(C(fill)))
            using(var p=new Pen(C(stroke))){g.FillPath(brush,shape);g.DrawPath(p,shape);}
        }
        protected static void Dot62(Graphics g,float x,float y,float r,Color color){
            using(var b=new SolidBrush(color))g.FillEllipse(b,x-r,y-r,2*r,2*r);
        }
        protected Button Key(string name,int x,int y,int w,int h,Action fn,Action<Graphics,bool,bool> paint){
            var button=new PadKey61(paint){AccessibleName=name,Name=name,Bounds=new Rectangle(x,y,w,h)};
            button.Click+=delegate{try{fn();}catch{feedback="No se pudo aplicar. Revisa el dispositivo y vuelve a probar.";}Invalidate(true);};
            Controls.Add(button);return button;
        }
        protected Button Chip(string label,int x,int y,int w,int h,Action fn,Func<bool> selected=null){
            return Key(label,x,y,w,h,fn,(g,hot,enabled)=>{
                bool on=selected!=null&&selected();
                Box62(g,0,0,w,h,11,on?Accent62:hot?Edge:Surface,hot?Accent62:Edge);
                Label62(g,label,3,0,w-6,h,14,!enabled?C(0x86899e):on?C(0x101322):White,true);
            });
        }
    }
    sealed class LookPage62:Board62 {
        readonly Luz owner;
        readonly Timer clock=new Timer{Interval=360};
        string last="";
        public LookPage62(Luz host){
            owner=host;Text="Luma · Apariencia";
            Chip("‹  Volver",0,10,98,40,Close);
            Chip("Galería de escenas",660,10,216,42,async ()=>{
                using(var gallery=new Gallery152(owner))await Detail57(gallery,this);
            });
            for(int i=0;i<Looks62.Length;i++){
                var p=Looks62[i];int x=10+148*(i%3),y=121+109*(i/3);
                Key(p.name,x,y,138,99,()=>Apply("palette:"+p.id),(g,hot,on)=>{
                    bool check=p.id==look62.id;
                    Box62(g,0,0,138,99,14,Rgb62(p.background),check?Accent62:hot?Second62:Edge);
                    using(var b=new LinearGradientBrush(new Rectangle(10,9,118,43),C(Rgb62(p.accent)),C(Rgb62(p.secondary)),28f))
                    using(var pill=Round(10,9,118,43,9))g.FillPath(b,pill);
                    Label62(g,p.name,10,57,102,34,15,White);
                    if(check)Dot62(g,117,74,5,Sea);
                });
            }
            Chip("Color principal",10,344,208,42,()=>Pick(false));
            Chip("Color secundario",228,344,216,42,()=>Pick(true));
            for(int i=0;i<4;i++){
                int k=i;string id=new[]{"auto","xbox","ps","switch"}[k];
                Chip(new[]{"Sincronizar","Xbox","PlayStation","Nintendo"}[k],10+k*218,454,208,42,()=>Apply("icons:"+id),()=>icons62==id);
            }
            clock.Tick+=delegate{var next=look62.id+look62.accent+look62.secondary+icons62+effective62;if(last!=next){last=next;Invalidate(true);}};
            Shown+=delegate{clock.Start();};
        }
        protected override void Dispose(bool disposing){if(disposing)clock.Dispose();base.Dispose(disposing);}
        void Apply(string value){if(owner.MobileLook62(value)!=null)feedback="Guardado en este equipo";}
        void Pick(bool second){
            using(var d=new ColorDialog{Color=second?Sea:Ink,FullOpen=true}){
                if(d.ShowDialog(this)!=DialogResult.OK)return;
                string c=(d.Color.ToArgb()&0xffffff).ToString("X6");
                Apply("custom:"+(second?look62.accent.Substring(1):c)+":"+(second?c:look62.secondary.Substring(1)));
            }
        }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            Label62(g,"Apariencia",116,1,310,37,26,White);
            Label62(g,"Luma en Windows, móvil, Game Bar y Playnite",117,34,490,22,14,Muted);
            Label62(g,"PALETA DE LA INTERFAZ",10,75,426,36,13,Ink);
            Box62(g,461,77,416,310,20,Surface,Edge);
            Label62(g,look62.name,484,91,260,43,24,White);
            Label62(g,"VISTA PREVIA",727,96,133,34,12,Sea,true);
            var bounds=new Rectangle(483,148,371,148);
            using(var clip=Round(483,148,371,148,13))
            using(var fill=new LinearGradientBrush(bounds,Ink,Sea,36f)){
                var before=g.Save();g.SetClip(clip);g.FillPath(fill,clip);
                Dot62(g,748,215,46,A(195,White));
                for(int j=0;j<5;j++){
                    var pts=new PointF[29];for(int i=0;i<=26;i++)pts[i]=new PointF(480+i*15,(float)(219+17*j+25*Math.Cos(i*.25+j*1.6)-i*.77));
                    pts[27]=new PointF(880,306);pts[28]=new PointF(480,306);
                    using(var brush=new SolidBrush(A(94+j*28,C(Background62))))g.FillPolygon(brush,pts);
                }
                g.Restore(before);
            }
            Label62(g,"Horizonte",485,309,180,35,20,White);
            Label62(g,"Biblioteca   /   Favoritos",485,342,217,22,13,Muted);
            Box62(g,706,315,148,45,13,Accent62,Accent62);
            Label62(g,effective62=="ps"?"✕   Jugar":"A   Jugar",709,315,141,45,17,C(0x101322),true);
            Label62(g,"SÍMBOLOS DE PLAYNITE",10,407,260,37,13,Ink);
            Label62(g,icons62=="auto"?"Siguen la distribución activa del mando":"Se mantienen al cambiar de mando",300,407,560,37,14,Muted);
            Label62(g,feedback==""?"Los colores de la interfaz no cambian las luces físicas del equipo.":feedback,10,503,850,31,14,Sea);
        }
    }
}
