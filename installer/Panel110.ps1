# Shared WinForms drawing for the two optional pages. Only loaded by Configure.
# Use the shell's pixel grid when embedded and scale the standalone window once.
if (-not ('Luma.Modules.Page117' -as [type])) {
    Add-Type -ReferencedAssemblies System.Windows.Forms,System.Drawing -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Luma.Modules {
    static class Ink {
        internal static Color C(int rgb){return Color.FromArgb(255,Color.FromArgb(rgb));}
        internal static readonly Color Back=C(0x101117), White=C(0xf5f5ff), Pale=C(0xc6cee1),
            Lilac=C(0xbcaaff), Mint=C(0x77efcf), Slate=C(0x1d2030), Muted=C(0xaeb5ca);
        internal static void Box(Graphics g,float x,float y,float w,float h,float r,Color a,Color b,Color edge){
            float d=Math.Min(2*r,Math.Min(w,h));
            using(var path=new GraphicsPath()){
                path.AddArc(x,y,d,d,180,90);path.AddArc(x+w-d,y,d,d,270,90);
                path.AddArc(x+w-d,y+h-d,d,d,0,90);path.AddArc(x,y+h-d,d,d,90,90);
                path.CloseFigure();
                using(var brush=new LinearGradientBrush(new RectangleF(x,y,w,h),a,b,24f))g.FillPath(brush,path);
                if(edge.A!=0)using(var pen=new Pen(edge))g.DrawPath(pen,path);
            }
        }
        internal static void Label(Graphics g,string text,int size,float x,float y,float w,float h,Color fg,bool bold=false,bool center=false,bool icon=false){
            using(var font=new Font(icon?"Segoe MDL2 Assets":bold?"Segoe UI Semibold":"Segoe UI",size,GraphicsUnit.Pixel))
            using(var brush=new SolidBrush(fg))
            using(var fmt=new StringFormat{LineAlignment=StringAlignment.Center,Alignment=center?StringAlignment.Center:StringAlignment.Near,
                Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap})
                g.DrawString(text,font,brush,new RectangleF(x,y,w,h),fmt);
        }
        internal static void Title(Graphics g,string text,float x,float y,float w,float h,Color color){
            using(var font=new Font("Segoe UI Semibold",15,GraphicsUnit.Pixel)){
                if(g.MeasureString(text,font).Width<=w){
                    Label(g,text,15,x,y,w,h,color,true);
                    return;
                }
            }
            using(var font=new Font("Segoe UI Semibold",13,GraphicsUnit.Pixel))
            using(var brush=new SolidBrush(color))
            using(var fmt=new StringFormat{LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.LineLimit})
                g.DrawString(text,font,brush,new RectangleF(x,y,w,h),fmt);
        }
        internal static void Icon(Graphics g,int glyph,int size,float x,float y,int d,Color fg){
            if(glyph==0xe8d5){
                float dx=x+(d-16)*.5f,dy=y+(d-12)*.5f;
                using(var pen=new Pen(fg,1.2f))
                    g.DrawPolygon(pen,new[]{new PointF(dx,dy),new PointF(dx+6,dy),new PointF(dx+8,dy+2),
                        new PointF(dx+16,dy+2),new PointF(dx+16,dy+12),new PointF(dx,dy+12)});
                return;
            }
            Label(g,((char)glyph).ToString(),size,x,y,d,d,fg,false,true,true);
        }
        internal static void Ring(Graphics g,Color c,float x,float y,float r){
            using(var fill=new SolidBrush(c))g.FillEllipse(fill,x-r,y-r,2*r,2*r);
        }
        internal static void Ribbon(Graphics g,int x,int y,int width,Color a,Color b){
            using(var brush=new LinearGradientBrush(new Rectangle(x,y-20,width,40),a,b,0f)){
                for(int j=-3;j<=3;j++)using(var pen=new Pen(brush,j==0?1.1f:0.72f)){
                    float d=j*7;
                    var points=new PointF[44];
                    for(int k=0;k<points.Length;k++){
                        float t=k/(float)(points.Length-1);
                        points[k]=new PointF(x+t*width, y+(float)Math.Sin(t*Math.PI)*((float)Math.Sin(t*Math.PI*2)*d*.57f+(float)Math.Cos(t*Math.PI*2)*2));
                    }
                    g.DrawLines(pen,points);
                }
            }
        }
    }

    // Real buttons keep keyboard, focus, accessibility and PerformClick semantics.
    public sealed class Key117 : Button {
        public int Glyph;
        public bool Primary,Picked;
        public Color Swatch {get;set;}
        bool hover;
        public Key117(){
            FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;
            SetStyle(ControlStyles.SupportsTransparentBackColor,true);
            BackColor=Color.Transparent;DoubleBuffered=true;UseVisualStyleBackColor=false;
        }
        protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
        protected override void OnMouseLeave(EventArgs e){hover=false;Invalidate();base.OnMouseLeave(e);}
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            float scale=Height/44f;g.ScaleTransform(scale,scale);
            float w=Width/scale;
            bool hot=Enabled&&(hover||Focused&&ShowFocusCues);
            Color edge=hot?Ink.Mint:Ink.C(0x3b4058);
            if(!Swatch.IsEmpty){
                if(Picked||hot)Ink.Box(g,1,1,w-2,42,12,Ink.Slate,Ink.Slate,hot?Ink.Mint:Ink.White);
                Color fill=Enabled?Swatch:Color.FromArgb(80,Swatch);
                Ink.Box(g,4,4,w-8,36,9,fill,fill,Color.FromArgb(55,Color.White));
                if(Picked||Swatch.ToArgb()==Color.Black.ToArgb())
                    Ink.Icon(g,Picked?0xe73e:0xe7e8,17,(w-30)/2,7,30,Swatch.GetBrightness()>.69f?Ink.Back:Color.White);
                return;
            }
            Color fg=!Enabled?Ink.Muted:Ink.White;
            var a=!Enabled?Ink.C(0x232634):Primary?Ink.C(0x8268f5):Ink.C(0x292d41);
            var b=!Enabled?Ink.C(0x232634):Primary?Ink.C(0x6045ce):Ink.C(0x222637);
            Ink.Box(g,1,1,w-2,42,11,a,b,Primary&&Enabled&&!hot?Ink.C(0x9d89ff):edge);
            Ink.Icon(g,Glyph,16,7,6,32,Enabled?(Primary?Color.White:Ink.Lilac):Ink.Muted);
            Ink.Label(g,Text,14,31,0,w-39,44,fg,true,true);
        }
    }

    // Preserve the native searchable list and keyboard input. Render the face
    // independently so the arrow and the focus ring match both panels.
    public sealed class Choice117 : ComboBox {
        readonly ToolTip tips;
        public Choice117(ToolTip tt){
            tips=tt;DrawMode=DrawMode.OwnerDrawFixed;DropDownStyle=ComboBoxStyle.DropDownList;
            SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer,true);
            ForeColor=Ink.White;BackColor=Ink.Slate;FlatStyle=FlatStyle.Flat;
            MaxDropDownItems=7;Cursor=Cursors.Hand;
        }
        protected override void OnSelectedIndexChanged(EventArgs e){
            string label=GetItemText(SelectedItem);
            tips.SetToolTip(this,label);AccessibleDescription=label;Invalidate();
            base.OnSelectedIndexChanged(e);
        }
        protected override void OnDrawItem(DrawItemEventArgs e){
            if(e.Index<0||e.Index>=Items.Count)return;
            bool active=(e.State&DrawItemState.Selected)!=0;
            using(var brush=new SolidBrush(active?Ink.C(0x514685):Ink.Slate))e.Graphics.FillRectangle(brush,e.Bounds);
            var state=e.Graphics.Save();
            float scale=ItemHeight/38f;
            e.Graphics.TranslateTransform(e.Bounds.Left,e.Bounds.Top);e.Graphics.ScaleTransform(scale,scale);
            Ink.Title(e.Graphics,GetItemText(Items[e.Index]),12,0,e.Bounds.Width/scale-24,38,ForeColor);
            e.Graphics.Restore(state);
        }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;float s=Height/44f;
            g.ScaleTransform(s,s);float w=Width/s;
            Ink.Box(g,1,1,w-2,42,10,Ink.C(0x151724),Ink.C(0x141722),Focused?Ink.Lilac:Ink.C(0x41455e));
            Ink.Title(g,GetItemText(SelectedItem),14,2,w-65,40,Enabled?Ink.White:Ink.Muted);
            if(Enabled)Ink.Icon(g,0xe70d,14,w-40,6,32,Ink.Lilac);
        }
        protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
        protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
    }

    // Long paths keep the drive and final folder visible. Focus restores the
    // original string so keyboard users can inspect or copy it without loss.
    sealed class Route117 : TextBox {
        readonly ToolTip tips;
        string full="";
        bool internalUpdate;
        public Route117(ToolTip tt){tips=tt;ReadOnly=true;WordWrap=false;BorderStyle=BorderStyle.None;}
        protected override void OnTextChanged(EventArgs e){
            base.OnTextChanged(e);
            if(internalUpdate)return;
            full=Text;AccessibleDescription=full;tips.SetToolTip(this,full);UpdateDisplay();
        }
        protected override void OnEnter(EventArgs e){base.OnEnter(e);UpdateDisplay();SelectAll();}
        protected override void OnLeave(EventArgs e){base.OnLeave(e);UpdateDisplay(false);}
        void UpdateDisplay(){UpdateDisplay(Focused);}
        void UpdateDisplay(bool reveal){
            string display=full;
            if(!reveal&&full.Length>8&&TextRenderer.MeasureText(full,Font).Width>Width){
                string head=full.Substring(0,3);
                int pos=3;
                while(pos<full.Length-1){
                    int slash=full.IndexOf('\\',pos);
                    if(slash<0)break;
                    pos=slash+1;display=head+"…\\"+full.Substring(pos);
                    if(TextRenderer.MeasureText(display,Font).Width<=Width)break;
                }
                if(TextRenderer.MeasureText(display,Font).Width>Width){
                    int keep=Math.Min(100,full.Length/2);
                    do{
                        display=full.Substring(0,keep)+"…"+full.Substring(full.Length-keep);
                    }while(--keep>0&&TextRenderer.MeasureText(display,Font).Width>Width);
                }
            }
            internalUpdate=true;
            try{Text=display;Select(0,0);ScrollToCaret();}finally{internalUpdate=false;}
        }
    }

    public sealed class Page117 : Form {
        readonly bool lamp;
        readonly float scale;
        readonly ToolTip tips=new ToolTip{AutoPopDelay=20000,InitialDelay=300,ReshowDelay=100};
        public Choice117 Choice;
        public Color Preview=Ink.Lilac;
        public bool Available,Linked;
        public string StateText="";
        public string Hint="";
        public string Details="";
        public Page117(bool lights,bool embedded){
            lamp=lights;AutoScaleMode=AutoScaleMode.None;
            Text=lights?"Luma   /   Luz de consola":"Luma   /   Partidas";
            BackColor=Ink.Back;ForeColor=Ink.White;DoubleBuffered=true;
            StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;
            scale=1;
            if(!embedded){
                var area=Screen.FromPoint(Cursor.Position).WorkingArea;
                using(var g=Graphics.FromHwnd(IntPtr.Zero))scale=Math.Max(.8f,Math.Min(g.DpiX/96f,Math.Min((area.Width-32)/884f,(area.Height-68)/540f)));
            }
            ClientSize=new Size(P(884),P(540));Font=new Font("Segoe UI",P(15),GraphicsUnit.Pixel);
            Choice=new Choice117(tips){Name="choice",AccessibleName=lights?"Dispositivo de iluminación":"Juego instalado de Epic o GOG",ItemHeight=P(38)};
            Choice.Bounds=lights?Rect(332,122,513,44):Rect(32,281,820,44);
            Choice.DropDownWidth=P(lights?513:820);
            Controls.Add(Choice);
        }
        int P(int n){return (int)Math.Round(n*scale);}
        Rectangle Rect(int x,int y,int w,int h){return new Rectangle(P(x),P(y),P(w),P(h));}
        public Key117 Key(string name,string text,int glyph,int x,int y,int w,bool primary){
            var b=new Key117{Name=name,Text=text,AccessibleName=text,Glyph=glyph,Primary=primary,Bounds=Rect(x,y,w,44)};
            Controls.Add(b);return b;
        }
        public Key117 Tile(string name,int i,Color c){
            var k=Key("color"+i,"",0,29+i*92,324,90,false);
            k.Swatch=c;k.AccessibleName=name;tips.SetToolTip(k,name);return k;
        }
        public void ShowColor(Color color){
            Preview=color;
            foreach(Control control in Controls){
                var k=control as Key117;
                if(k!=null&&!k.Swatch.IsEmpty){
                    k.Picked=color.ToArgb()==k.Swatch.ToArgb();
                    k.AccessibleDescription=k.Picked?"Seleccionado":"";
                    k.Invalidate();
                }
            }
            Invalidate();
        }
        // Read-only native fields retain selection and horizontal scrolling for
        // long paths; hovering also reveals the whole path without losing context.
        public TextBox Field(string name,string label,int x,int y,int w){
            var t=new Route117(tips){Name=name,AccessibleName=label,ReadOnly=true,BackColor=Ink.C(0x171b29),ForeColor=Ink.White,
                BorderStyle=BorderStyle.None,Bounds=Rect(x,y,w,23),WordWrap=false};
            Controls.Add(t);return t;
        }
        public void Message(string message){
            Hint=message;
            tips.SetToolTip(this,message);AccessibleDescription=message;Invalidate();
        }
        protected override void Dispose(bool closing){if(closing)tips.Dispose();base.Dispose(closing);}
        static void Folder(Graphics g,int x,int y){
            var state=g.Save();g.TranslateTransform(x,y);
            for(int i=4;i>=0;i--)using(var p=new Pen(Color.FromArgb(45-i*7,Ink.Mint)))g.DrawEllipse(p,15-i*10,12-i*10,110+i*20,110+i*20);
            Ink.Box(g,21,36,99,69,10,Ink.C(0x7f70da),Ink.C(0x433f89),Ink.Lilac);
            Ink.Box(g,22,29,40,15,7,Ink.C(0x9e8cff),Ink.C(0x9584ef),Ink.Lilac);
            Ink.Box(g,28,43,85,34,5,Ink.C(0xb2a3ff),Ink.C(0x9389db),Color.Transparent);
            Ink.Box(g,32,48,77,30,5,Ink.White,Ink.C(0x94cac8),Color.Transparent);
            Ink.Box(g,18,55,105,54,10,Ink.C(0x3e727b),Ink.C(0x254455),Ink.Mint);
            Ink.Icon(g,0xe74e,24,51,62,40,Ink.Mint);
            Ink.Ring(g,Ink.C(0x26364b),113,100,18);
            Ink.Icon(g,0xe895,18,95,82,36,Ink.Mint);
            g.Restore(state);
        }
        static void ConsoleArt(Graphics g,int x,int y,Color tint){
            var state=g.Save();g.TranslateTransform(x,y);
            for(int i=0;i<4;i++)using(var p=new Pen(Color.FromArgb(48-i*10,tint)))g.DrawEllipse(p,16-i*17,14-i*12,238+i*34,138+i*24);
            Ink.Box(g,10,29,250,114,28,Ink.C(0x383856),Ink.C(0x151b2a),Ink.C(0x6b6689));
            Ink.Box(g,53,29,164,114,7,Ink.C(0x111623),Ink.Back,Ink.C(0x494d63));
            Ink.Box(g,59,36,152,99,5,Ink.C(0x2e2454),Ink.C(0x12374b),Color.Transparent);
            Ink.Ring(g,Color.FromArgb(28,tint),150,78,36);
            Ink.Ring(g,Color.FromArgb(54,tint),150,78,26);
            Ink.Ring(g,tint,150,78,18);
            using(var b=new SolidBrush(Ink.C(0x242d49)))
                g.FillPolygon(b,new[]{new Point(59,86),new Point(104,62),new Point(154,100),new Point(184,82),new Point(211,97),new Point(211,125),new Point(59,125)});
            using(var b=new SolidBrush(Ink.C(0x151b2a)))
                g.FillPolygon(b,new[]{new Point(59,102),new Point(80,87),new Point(109,103),new Point(127,92),new Point(151,99),new Point(199,68),new Point(211,80),new Point(211,133),new Point(59,133)});
            Ink.Ribbon(g,64,113,143,Ink.Mint,tint);
            for(int i=0;i<2;i++){
                int a=i==0?32:238,b=i==0?62:108;
                Ink.Ring(g,Color.FromArgb(45,tint),a,b,20);Ink.Ring(g,tint,a,b,15);
                Ink.Ring(g,Ink.Back,a,b,12);Ink.Ring(g,Ink.C(0x3b4158),a,b,9);
                Ink.Ring(g,Ink.C(0x292d42),a,b,7);
                Ink.Ring(g,Ink.Muted,a,i==0?130:42,2);
            }
            Ink.Box(g,28,91,8,28,2,Ink.Back,Ink.Back,Color.Transparent);
            Ink.Box(g,18,101,28,8,2,Ink.Back,Ink.Back,Color.Transparent);
            for(int i=0;i<4;i++){
                float a=238+11*(float)Math.Cos(i*Math.PI/2),b=66+11*(float)Math.Sin(i*Math.PI/2);
                Ink.Ring(g,Ink.Back,a,b,6);Ink.Ring(g,tint,a,b,2);
            }
            g.Restore(state);
        }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(scale,scale);
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            Ink.Ring(g,Ink.C(0x343049),29,28,20);
            Ink.Icon(g,lamp?0xe793:0xe74e,22,9,8,40,Ink.Lilac);
            Ink.Label(g,lamp?"Luz de consola":"Partidas portátiles",24,59,4,292,46,Ink.White,true);
            Ink.Ribbon(g,358,27,184,Ink.Lilac,Ink.Mint);
            Ink.Box(g,8,62,868,lamp?188:144,18,Ink.C(0x22263d),Ink.C(0x1d323d),Ink.C(0x375466));
            Ink.Box(g,8,lamp?262:218,868,lamp?205:249,18,Ink.C(0x202438),Ink.C(0x29263d),Ink.C(0x433e5e));
            var clip=g.Save();
            g.SetClip(new Rectangle(9,63,317,lamp?186:142));
            if(lamp)ConsoleArt(g,31,70,Preview);else Folder(g,24,68);
            g.Restore(clip);
            if(lamp){
                Ink.Label(g,"Iluminación dinámica",20,330,80,498,34,Ink.White,true);
                Ink.Label(g,Available?"Selecciona un dispositivo y elige un color.":"Conecta una luz compatible y pulsa Actualizar.",15,331,178,520,25,Ink.Pale);
                Ink.Label(g,Available?"Windows gestiona la prioridad entre aplicaciones.":"Para las luces de OpenRGB, abre Luces en Luma.",14,331,204,520,24,Ink.Muted);
                Ink.Label(g,"Color de la consola",20,30,278,338,34,Ink.White,true);
                Ink.Label(g,StateText,14,398,278,450,34,Ink.Mint,true,false);
                Ink.Icon(g,0xe946,17,27,390,30,Ink.Lilac);
                Ink.Title(g,Hint,63,374,572,39,Ink.Pale);
                Ink.Label(g,Details,14,63,408,572,24,Ink.Muted);
            }else{
                Ink.Label(g,"Carpeta de destino",19,182,75,440,30,Ink.White,true);
                Ink.Box(g,182,111,451,40,9,Ink.C(0x171b29),Ink.C(0x171b29),Ink.C(0x414b61));
                Ink.Label(g,"Usa la misma carpeta en ambos equipos. Conecta la unidad antes de jugar.",14,182,158,672,30,Ink.Pale);
                Ink.Label(g,"Partidas sin nube",20,30,234,211,35,Ink.White,true);
                Ink.Label(g,"Epic Games y GOG  ·  Sincronización al abrir y cerrar en Playnite",14,245,234,607,35,Ink.Pale);
                Ink.Box(g,32,337,820,42,9,Ink.C(0x171b29),Ink.C(0x171b29),Ink.C(0x413d59));
                Ink.Icon(g,0xe8d5,16,37,342,31,Ink.Lilac);
                Ink.Label(g,Details,14,563,397,284,42,Linked?Ink.Mint:Ink.Muted,true,true);
                Ink.Icon(g,0xe946,17,12,498,28,Ink.Lilac);
                Ink.Label(g,Hint,14,47,488,647,48,Ink.Pale);
            }
            using(var p=new Pen(Ink.C(0x313344)))g.DrawLine(p,8,479,876,479);
            string badge=lamp?(Available?"Dispositivo disponible":"Sin dispositivo") : StateText;
            Ink.Box(g,645,9,230,38,18,Ink.C(0x1b202f),Ink.C(0x1e2530),Ink.C(0x333b4e));
            Ink.Ring(g,Available?Ink.Mint:Ink.Muted,667,28,4);
            Ink.Label(g,badge,14,680,9,189,38,Available?Ink.Mint:Ink.Pale,true);
        }
    }
}
'@
}
