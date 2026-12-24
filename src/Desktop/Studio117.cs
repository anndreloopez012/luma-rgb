using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

partial class Luz {
    // The surface and its text are measured in the same device pixels as Header42.
    static class Studio117 {
        internal static Action<string,Rectangle,Size> Measure=null;
        [System.Runtime.InteropServices.DllImport("uxtheme.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
        static extern int SetWindowTheme(IntPtr handle,string app,string items);
        internal static void Scroll(Control c){
            c.HandleCreated+=delegate{if(!SystemInformation.HighContrast&&Environment.OSVersion.Version.Major>=10)SetWindowTheme(c.Handle,"DarkMode_Explorer",null);};
        }
        internal static Color Base { get{return C(Background62);} }
        internal static Color Violet { get{return C(Accent62);} }
        internal static Color Sea { get{return C(Second62);} }
        internal static readonly Color Paper=C(0xf4f6ff),Dim=C(0xbfc2d5);
        internal static Color Tile {get{return C(KeyColor62(0x1c1e29));}}
        internal static Color Border {get{return C(KeyColor62(0x2e3041));}}
        internal static Color Tint(Color surface,Color ink,int percent){
            return Color.FromArgb((surface.R*(100-percent)+ink.R*percent)/100,(surface.G*(100-percent)+ink.G*percent)/100,(surface.B*(100-percent)+ink.B*percent)/100);
        }
        internal static void Plate(Graphics g,Rectangle r,Color start,Color end,Color edge,int radius=16){
            if(r.Width<3||r.Height<3)return;
            var state=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var path=Round(r.X+.7f,r.Y+.7f,r.Width-1.5f,r.Height-1.5f,radius))
            using(var brush=new LinearGradientBrush(r,start,end,22f))
            using(var pen=new Pen(edge)){g.FillPath(brush,path);g.DrawPath(pen,path);}
            g.Restore(state);
        }
        internal static void Text(Graphics g,string text,Rectangle r,int size,Color ink,bool strong=false,bool center=false,bool wrap=false){
            if(String.IsNullOrEmpty(text))return;
            var style=TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding|TextFormatFlags.PreserveGraphicsClipping|
                (center?TextFormatFlags.HorizontalCenter:TextFormatFlags.Left)|
                (wrap?TextFormatFlags.WordBreak:TextFormatFlags.SingleLine);
            for(int n=size+(large129&&size>=13?2:0);n>=12;n--){
                using(var f=new Font(strong?"Segoe UI Semibold":"Segoe UI",n,GraphicsUnit.Pixel)){
                    var measured=TextRenderer.MeasureText(g,text,f,new Size(wrap?r.Width:32767,32767),style);
                    if(n>12&&(measured.Width>r.Width||measured.Height>r.Height))continue;
                    if(Measure!=null)Measure(text,r,measured);
                    if(measured.Height<r.Height)r.Y+=(r.Height-measured.Height)/2;
                    r.Height=Math.Min(measured.Height,r.Height);
                    TextRenderer.DrawText(g,text,f,r,ink,style);return;
                }
            }
        }
        internal static void Glyph(Graphics g,int code,Rectangle r,int size,Color ink){
            using(var f=new Font("Segoe MDL2 Assets",size,GraphicsUnit.Pixel))
                TextRenderer.DrawText(g,((char)code).ToString(),f,r,ink,TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding|TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
        }
        internal static void Badge(Graphics g,int code,int x,int y,int width,Color ink,int size=20){
            var s=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var fill=new SolidBrush(A(27,ink)))
            using(var edge=new Pen(A(76,ink))){g.FillEllipse(fill,x,y,width-1,width-1);g.DrawEllipse(edge,x,y,width-1,width-1);}
            g.Restore(s);
            Glyph(g,code,new Rectangle(x,y,width,width),size,ink);
        }
        internal static void Heading(Graphics g,int code,string title,int waveAt,int end){
            Badge(g,code,6,10,42,Violet,21);
            Text(g,title,new Rectangle(59,5,waveAt-69,50),24,Paper,true);
            if(end-waveAt>42)Ribbon56(g,waveAt,31,end-waveAt,30,Violet,Sea,.65);
        }
    }
    sealed class StudioButton117:Button {
        internal Action<Graphics,bool> RenderContent;
        bool hover,held;
        internal StudioButton117(Control owner,string label,int x,int y,int w,int h,Action run){
            Text=label;UseMnemonic=false;AccessibleName=label;Bounds=new Rectangle(x,y,w,h);
            Font=new Font("Segoe UI Semibold",14,GraphicsUnit.Pixel);
            BackColor=Studio117.Tile;ForeColor=Studio117.Paper;
            FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;UseVisualStyleBackColor=false;
            Cursor=Cursors.Hand;DoubleBuffered=true;SetStyle(ControlStyles.UserPaint,true);
            if(h>=32)Radius53(this,Math.Min(12,h/3));
            Click+=delegate{run();};owner.Controls.Add(this);
        }
        protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=held=false;Invalidate();}
        protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);held=true;Invalidate();}
        protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);held=false;Invalidate();}
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.Clear(Parent==null?Studio117.Base:Parent.BackColor);
            bool hot=(hover||Focused||LogicalRing156(this))&&Enabled;
            if(RenderContent!=null){RenderContent(g,hot);FocusRing153(g);return;}
            var bg=Enabled?BackColor:Studio117.Tile;
            Studio117.Plate(g,ClientRectangle,Studio117.Tint(bg,Studio117.Violet,held?27:hot?18:0),bg,
                hot?Studio117.Violet:Studio117.Tint(bg,Studio117.Paper,12),11);
            Studio117.Text(g,Text,Rectangle.Inflate(ClientRectangle,-8,-3),14,Enabled?ForeColor:C(0x9699ac),true,true,true);
            FocusRing153(g);
        }
        void FocusRing153(Graphics g){
            if((!Focused&&!LogicalRing156(this))||Width<10||Height<10)return;
            using(var line=new Pen(Studio117.Sea,2))
            using(var shape=Round(2,2,Width-5,Height-5,Math.Min(10,(Height-6)/2)))g.DrawPath(line,shape);
        }
    }
    sealed class StudioForm117:Form{
        public StudioForm117(){
            DoubleBuffered=true;AutoScaleMode=AutoScaleMode.None;ClientSize=new Size(884,540);
            ShowInTaskbar=false;BackColor=Studio117.Base;ForeColor=Studio117.Paper;
            Font=new Font("Segoe UI",14,GraphicsUnit.Pixel);
        }
    }
}
