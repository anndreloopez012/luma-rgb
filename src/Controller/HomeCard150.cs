using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

public partial class Pad {
    static HomeCard150 homeCard150;
    static partial void HomeProgress150(uint id,string app,int elapsedMs){
        try{
            if(homeCard150==null||homeCard150.IsDisposed){
                var card=new HomeCard150(id,app);
                var bounds=Screen.FromHandle(GetForegroundWindow()).WorkingArea;
                card.Location=new Point(bounds.Left+(bounds.Width-card.Width)/2,bounds.Top+Math.Min(44,bounds.Height/18));
                homeCard150=card;
                card.Show();
            }
            if(homeCard150.pad==id)homeCard150.Progress(elapsedMs);
        }catch{ClearCard150();throw;}
    }
    static void ClearCard150(){
        var card=homeCard150;
        homeCard150=null;
        if(card!=null)try{card.Dispose();}catch{}
    }
    static partial void HomeEnd150(uint id,string result){
        if(homeCard150!=null&&homeCard150.pad==id)ClearCard150();
        if(result=="failed"&&tray!=null)try{Balloon("No se pudo finalizar la aplicación. Revisa sus permisos.");}catch{}
        if(result=="protected"&&tray!=null)try{Balloon("Ventana protegida. Mantén Home sobre el juego o la app que quieras finalizar.");}catch{}
    }

    // The warning must never acquire focus or consume a mouse/gamepad action.
    sealed class HomeCard150:Form {
        internal readonly uint pad;
        readonly string name;
        int elapsed;
        internal HomeCard150(uint id,string app){
            pad=id;
            name=app??"";
            ShowInTaskbar=false;FormBorderStyle=FormBorderStyle.None;
            AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.Manual;
            DoubleBuffered=true;BackColor=Color.FromArgb(10,14,26);
            ClientSize=new Size(460,108);Text="Luma · Finalizar tarea";
            using(var path=Capsule(0,0,Width,Height,24))Region=new Region(path);
        }
        protected override bool ShowWithoutActivation {get{return true;}}
        protected override CreateParams CreateParams {
            get {
                var cp=base.CreateParams;
                // WinForms TopMost requests activation while creating the HWND.
                // Apply TOPMOST in the initial style so the game keeps focus.
                cp.ExStyle|=0x8|0x08000000|0x80|0x20|0x80000; // TOPMOST | NOACTIVATE | TOOLWINDOW | TRANSPARENT | LAYERED
                return cp;
            }
        }
        protected override void OnHandleCreated(EventArgs e){
            base.OnHandleCreated(e);Opacity=.98;
        }
        protected override void WndProc(ref Message m){
            if(m.Msg==0x84){m.Result=(IntPtr)(-1);return;}
            if(m.Msg==0x21){m.Result=(IntPtr)3;return;}
            base.WndProc(ref m);
        }
        static GraphicsPath Capsule(float x,float y,float w,float h,float radius){
            var path=new GraphicsPath();
            path.AddArc(x,y,radius,radius,180,90);path.AddArc(x+w-radius,y,radius,radius,270,90);
            path.AddArc(x+w-radius,y+h-radius,radius,radius,0,90);path.AddArc(x,y+h-radius,radius,radius,90,90);
            path.CloseFigure();return path;
        }
        internal void Progress(int ms){
            if(ms-elapsed<32)return;
            elapsed=ms;Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e){Render150(e.Graphics);}
        internal void Render150(Graphics g){
            g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            float f=Math.Min(1,Math.Max(0,elapsed/3000f));
            var warm=elapsed>=2200?Color.FromArgb(255,127,115):Color.FromArgb(255,202,132);
            using(var bg=new LinearGradientBrush(ClientRectangle,Color.FromArgb(33,37,61),BackColor,33))
            using(var rim=Capsule(1,1,Width-2,Height-2,23))
            using(var border=new Pen(Color.FromArgb(94,warm),1.4f))
            using(var ring=new Pen(Color.FromArgb(64,255,255,255),4))
            using(var fill=new Pen(warm,4))
            using(var ink=new SolidBrush(warm))
            using(var sub=new SolidBrush(Color.FromArgb(212,219,236)))
            using(var font=new Font("Segoe UI",14,FontStyle.Regular,GraphicsUnit.Pixel))
            using(var title=new Font("Segoe UI",20,FontStyle.Bold,GraphicsUnit.Pixel))
            using(var small=new Font("Segoe UI",12,FontStyle.Bold,GraphicsUnit.Pixel))
            using(var center=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
            using(var clip=new StringFormat{FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter}){
                g.FillRectangle(bg,ClientRectangle);g.DrawPath(border,rim);
                var dial=new Rectangle(19,23,62,62);
                fill.StartCap=fill.EndCap=LineCap.Round;
                g.DrawEllipse(ring,dial);
                g.DrawArc(fill,dial,-90,Math.Max(.1f,f*360));
                g.DrawString(Math.Max(.1,Math.Ceiling((3000-elapsed)/100d)/10d).ToString("0.0"),title,ink,dial,center);
                g.DrawString("HOME    /    FINALIZAR TAREA",small,ink,99,14);
                g.DrawString(name,title,Brushes.White,new RectangleF(98,34,346,31),clip);
                g.DrawString("Suelta para cancelar. Perderás lo que no guardaste.",font,sub,new RectangleF(99,69,350,26),clip);
            }
        }
    }
}
