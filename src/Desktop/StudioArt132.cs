using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Linq;
using System.Collections.Generic;

partial class Luz {
    sealed partial class Studio132 : Panel {
        static readonly Color Ice=C(0x76f0d9), Lilac=C(0xb79aff), Blue=C(0x8bcaff), Gold=C(0xffc38f),
            Paper=C(0xf0f2ff), Muted=C(0xb0bbd8), Night=C(0x10121d);
        static bool Motion{get{return !quiet129&&SystemInformation.IsMenuAnimationEnabled&&!SystemInformation.HighContrast;}}
        static Color Mix(Color a,Color b,double t){
            t=Math.Max(0,Math.Min(1,t));
            return Color.FromArgb((int)(a.R+(b.R-a.R)*t),(int)(a.G+(b.G-a.G)*t),(int)(a.B+(b.B-a.B)*t));
        }
        static void Box(Graphics g,Rectangle rect,int radius,Color top,Color bottom,Color stroke){
            if(rect.Width<3||rect.Height<3)return;
            using(var path=Round(rect.X+.7f,rect.Y+.7f,rect.Width-1.5f,rect.Height-1.5f,radius))
            using(var brush=new LinearGradientBrush(rect,top,bottom,73f))
            using(var border=new Pen(stroke)){
                g.FillPath(brush,path);g.DrawPath(border,path);
            }
        }
        static void TextAt(Graphics g,string text,int x,int y,int w,int h,int size,Color ink,bool bold=false,bool center=false,bool glyph=false){
            if(w<2||h<2||string.IsNullOrEmpty(text))return;
            // Pixel units keep the keycaps at the same physical size when
            // Windows draws a transition into an offscreen 96 dpi bitmap.
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            using(var format=new StringFormat(StringFormatFlags.NoWrap)){
                format.Alignment=center?StringAlignment.Center:StringAlignment.Near;
                format.LineAlignment=StringAlignment.Center;
                format.Trimming=StringTrimming.EllipsisCharacter;
                for(int px=size;px>=10;px--){
                    using(var f=new Font(glyph?"Segoe MDL2 Assets":"Segoe UI",px,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel)){
                        if(px>10&&!glyph&&g.MeasureString(text,f,10000,format).Width>w)continue;
                        using(var brush=new SolidBrush(ink))g.DrawString(text,f,brush,new RectangleF(x,y,w,h),format);
                        break;
                    }
                }
            }
        }
        static void Glow(Graphics g,float x,float y,float w,float h,Color tone){
            using(var path=new GraphicsPath()){
                path.AddEllipse(x-w/2,y-h/2,w,h);
                using(var brush=new PathGradientBrush(path){CenterColor=tone,SurroundColors=new[]{A(0,tone)}})g.FillPath(brush,path);
            }
        }
        static void Outline(Graphics g,GraphicsPath path,Color a,Color b){
            using(var grad=new LinearGradientBrush(path.GetBounds(),a,b,65f))
            using(var edge=new Pen(C(0x7886a8),1.25f)){
                g.FillPath(grad,path);g.DrawPath(edge,path);
            }
        }
        // Model coordinates match the hit targets. The thumb cluster points left,
        // with G9 at the nose and G4 nearest the heel.
        static void MouseArt(Graphics g,Rectangle area,float energy,bool g604){
            if(area.Height<1)return;
            var saved=g.Save();
            g.TranslateTransform(area.X,area.Y);
            g.ScaleTransform(area.Width/610f,area.Height/210f);
            using(var rail=new Pen(A(64,Blue)))
            using(var cut=new Pen(C(0x090d1c),3))
            using(var light=new Pen(A(110,Color.White),1))
            using(var edge=new Pen(Mix(C(0x3aa3ad),Ice,energy),2.1f)){
                Glow(g,158,115,267,240,A(48+(int)(62*energy),Blue));
                Glow(g,449,144,348,161,A(42+(int)(80*energy),Ice));
                using(var top=new GraphicsPath()){
                    top.AddBezier(155,6,223,5,237,31,237,119);
                    top.AddBezier(237,119,240,173,220,205,156,204);
                    top.AddBezier(156,204,98,205,77,177,82,132);
                    top.AddBezier(82,132,86,92,66,78,77,36);
                    top.AddBezier(77,36,82,15,108,6,155,6);
                    Outline(g,top,C(0x58627d),C(0x161d30));
                }
                using(var thumb=new GraphicsPath()){
                    thumb.AddBezier(84,56,42,73,46,161,88,164);
                    thumb.AddLine(88,164,84,56);Outline(g,thumb,C(0x3c4965),C(0x192038));
                }
                g.DrawLine(cut,155,6,155,123);
                g.DrawBezier(cut,80,88,101,113,202,132,237,96);
                g.DrawBezier(light,90,33,96,13,140,12,151,12);
                g.DrawBezier(light,164,12,215,13,221,28,226,48);
                using(var brush=new SolidBrush(A(76,Blue)))
                    for(int x=0;x<11;x++)for(int y=0;y<5;y++)if(x+y<12)g.FillEllipse(brush,95+x*5+(y%2)*2,143+y*5,1.6f,1.6f);
                Box(g,new Rectangle(129,9,53,136),22,C(0x111623),C(0x080b13),C(0x7783a1));
                for(int i=0;i<15;i++)g.DrawLine(rail,137,20+i*8,174,20+i*8);
                g.DrawBezier(edge,97,175,121,209,203,200,218,167);
                g.DrawArc(edge,148,159,25,25,0,310);g.DrawLine(edge,174,171,162,171);
                g.DrawLine(rail,274,24,274,186);
                using(var side=new GraphicsPath()){
                    side.AddBezier(300,138,313,96,363,61,421,42);
                    side.AddBezier(421,42,483,19,546,32,571,77);
                    side.AddBezier(571,77,589,105,590,137,590,149);
                    side.AddBezier(590,149,545,183,353,179,299,151);
                    side.CloseFigure();Outline(g,side,C(0x53617e),C(0x141827));
                }
                g.DrawBezier(cut,311,128,386,18,542,15,576,104);
                g.DrawBezier(light,367,80,443,20,537,29,569,92);
                g.DrawBezier(edge,306,148,369,176,537,177,583,147);
                g.DrawBezier(rail,306,141,363,166,536,168,583,140);
                for(int i=0;i<7;i++){
                    g.DrawLine(rail,318+i*5,140,331+i*5,120);
                    g.DrawLine(rail,539+i*5,143,551+i*5,124);
                }
                g.DrawLine(edge,306,112,355,70);
                for(int i=0;i<6;i++)g.DrawLine(light,346+i*4,77-i*3,348+i*4,81-i*3);
                g.DrawLine(rail,314,189,365,189);g.DrawLine(rail,316,189,322,184);g.DrawLine(rail,316,189,322,194);
            }
            g.Restore(saved);
            TextAt(g,g604?"LATERAL   /   G604":"LATERAL   /   HID",area.Left+300,area.Top+1,288,18,11,Muted,true,true);
            TextAt(g,"Frente del ratón",area.Left+378,area.Bottom-22,171,21,11,Muted,false,true);
        }
        sealed class Pad : Button {
            public string sub="",symbol="",tag="";
            public int role;
            public bool chosen,assigned,pressed;
            public float heat,hover;
            public Color accent=Lilac;
            public Func<Image> icon;
            public Action wake;
            public Pad(){
                SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.ResizeRedraw,true);
                Cursor=Cursors.Hand;TabStop=true;UseMnemonic=false;FlatStyle=FlatStyle.Flat;
                FlatAppearance.BorderSize=0;BackColor=Night;
            }
            protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);if(wake!=null)wake();}
            protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);if(wake!=null)wake();}
            protected override void OnPaint(PaintEventArgs e){
                var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
                int w=Width,h=Height;
                bool key=role==1,card=role==2;
                bool nav=Focused&&ShowFocusCues;
                float press=pressed?1:heat;
                Color hue=press>0?Ice:chosen?Lilac:assigned?Ice:accent;
                Color ink=!Enabled?C(0x8994b3):press>.42||role==4?Night:Paper;
                Color top=key?C(0x35405b):card?Mix(C(0x20263b),accent,.11):C(0x252b41);
                Color bottom=key?C(0x161b2e):C(0x181c30);
                if(chosen){top=C(0x7358d4);bottom=C(0x48348c);}
                if(role==4){top=Ice;bottom=C(0x5fcac4);}
                if(!Enabled){top=bottom=C(0x1c2234);ink=C(0x8691ac);}
                if(Enabled){top=Mix(top,hue,hover*.21);bottom=Mix(bottom,hue,hover*.12);}
                top=Mix(top,Ice,press);bottom=Mix(bottom,C(0x47c7bb),press);
                int y=(int)(press*2);
                var rect=new Rectangle(0,y,w,h-y-(key?2:0));
                Box(g,rect,card?15:key?7:10,top,bottom,nav?Color.White:Mix(C(0x39415b),hue,chosen||press>0?1:assigned?.74:Math.Max(card?.24:.08,hover*.84)));
                if(card){
                    int k=h<64?33:43,cy=(h-k)/2;
                    Box(g,new Rectangle(14,cy,k,k),10,A(51,hue),A(19,hue),A(82,hue));
                    TextAt(g,symbol,14,cy,k,k,k/2,hue,false,true,true);
                    int tx=26+k;
                    TextAt(g,Text,tx,h/2-22,w-tx-25,23,16,Paper,true);
                    TextAt(g,sub,tx,h/2+1,w-tx-18,21,12,Muted);
                    TextAt(g,"\uE76C",w-29+(int)(hover*3),0,21,h,12,accent,false,true,true);
                }else if(role==3){
                    var bmp=icon==null?null:icon();
                    if(bmp!=null)AppImage102(g,bmp,new Rectangle(10,(h-26)/2,26,26));
                    else TextAt(g,symbol,8,0,27,h,17,chosen?Paper:accent,false,true,true);
                    TextAt(g,Text,43,1,w-51,h-2,13,ink,true);
                }else{
                    int size=key?(w<42||h<27?11:13):13;
                    if(key&&assigned)using(var dot=new SolidBrush(Ice))g.FillEllipse(dot,w-8,4,4,4);
                    if(key&&tag.Length>0&&h>=33){
                        TextAt(g,Text,0,y+1,w,17,13,ink,true,true);
                        TextAt(g,tag,0,y+16,w,h-18-y,10,press>.42?Night:Ice,true,true);
                    }else TextAt(g,Text,2,y,w-4,h-y-(key?2:0),size,ink,true,true);
                    if(key&&h>19)using(var p=new Pen(A(60,Color.White)))g.DrawLine(p,8,y+2,w-8,y+2);
                }
            }
        }

        sealed class Surface:Panel {
            public Surface(){DoubleBuffered=true;BackColor=Night;TabStop=false;}
        }
        sealed class Veil:Control {
            readonly Bitmap snapshot;
            Bitmap incoming;
            public float progress;
            public void Reveal(Control target){
                try{incoming=new Bitmap(Width,Height);target.DrawToBitmap(incoming,target.ClientRectangle);}
                catch{if(incoming!=null)incoming.Dispose();incoming=null;}
            }
            public Veil(Bitmap b){
                snapshot=b;Size=b.Size;
                SetStyle(ControlStyles.OptimizedDoubleBuffer|ControlStyles.SupportsTransparentBackColor|ControlStyles.UserPaint,true);
                BackColor=Night;
            }
            protected override void OnPaint(PaintEventArgs e){
                if(incoming!=null)e.Graphics.DrawImageUnscaled(incoming,(int)(26*(1-progress)),0);
                using(var attr=new ImageAttributes()){
                    var m=new ColorMatrix{Matrix33=1-progress};attr.SetColorMatrix(m);
                    e.Graphics.DrawImage(snapshot,new Rectangle(-(int)(34*progress),0,Width,Height),0,0,Width,Height,GraphicsUnit.Pixel,attr);
                }
            }
            protected override void Dispose(bool disposing){
                if(disposing){snapshot.Dispose();if(incoming!=null)incoming.Dispose();}
                base.Dispose(disposing);
            }
        }
    }
}
