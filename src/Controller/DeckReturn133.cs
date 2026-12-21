using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

public partial class Pad {
    // Cosmetic only. No key handling, activation, screenshot, click target
    // or dependency on the foreground Playnite instance responding.
    sealed class DeckReturn133 : Form {
        [DllImport("user32.dll",EntryPoint="SystemParametersInfoW")]
        static extern bool ReadAnimation(uint action,uint size,out int enabled,uint flags);
        readonly Timer tick=new Timer{Interval=24};
        readonly long start;
        long fade;
        protected override bool ShowWithoutActivation{get{return true;}}
        protected override CreateParams CreateParams{
            get{
                var p=base.CreateParams;
                p.ExStyle|=0x08000000|0x80|0x20|0x80000; // NOACTIVATE, TOOLWINDOW, TRANSPARENT, LAYERED
                return p;
            }
        }
        internal static bool Allowed(bool reduced,bool contrast,int w,int h){
            return !reduced&&!contrast&&w>=640&&h>=360;
        }
        internal static bool MotionAllowed(Rectangle area){
            int on;
            return ReadAnimation(0x1042,0,out on,0)&&Allowed(on==0,SystemInformation.HighContrast,area.Width,area.Height);
        }
        internal DeckReturn133(Rectangle area){
            start=clock.ElapsedMilliseconds;
            FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;
            StartPosition=FormStartPosition.Manual;AutoScaleMode=AutoScaleMode.None;
            Bounds=area;BackColor=Color.FromArgb(5,11,22);TopMost=true;
            Opacity=.998;DoubleBuffered=true;
            tick.Tick+=Advance;
        }
        protected override void OnShown(EventArgs e){base.OnShown(e);tick.Start();}
        protected override void Dispose(bool disposing){if(disposing)tick.Dispose();base.Dispose(disposing);}
        void Advance(object sender,EventArgs e){
            try{
                long now=clock.ElapsedMilliseconds;
                if(now-start>1450||barActive133||dialog133!=null||pads.Count==0){Dispose();return;}
                if(fade==0&&(focusedSince133!=0||focusBy133==0||now-start>=1200))
                    fade=Math.Max(start+155,now);
                if(fade>0&&now>=fade){
                    double t=Math.Min(1,(now-fade)/190.0);
                    if(t>=1){Dispose();return;}
                    Opacity=.998*(1-t*t*(3-2*t));
                }
            }catch{Dispose();}
        }
        protected override void OnPaint(PaintEventArgs e){
            try{Draw(e.Graphics,ClientSize.Width,ClientSize.Height);}catch{Dispose();}
        }
        internal static void Draw(Graphics g,int w,int h){
            g.Clear(Color.FromArgb(5,11,22));
            g.SmoothingMode=SmoothingMode.AntiAlias;
            float s=Math.Min(w/1280f,h/720f);
            g.TranslateTransform(w*.5f,h*.5f);g.ScaleTransform(s,s);
            using(var shape=new GraphicsPath()){
                shape.AddEllipse(-620,-330,1240,660);
                using(var glow=new PathGradientBrush(shape)){
                    glow.CenterColor=Color.FromArgb(14,49,64);
                    glow.SurroundColors=new[]{Color.FromArgb(5,11,22)};
                    g.FillPath(glow,shape);
                }
            }
            using(var arc=new Pen(Color.FromArgb(45,86,224,249),1.2f))
            using(var edge=new Pen(Color.FromArgb(124,116,246,223),2f))
            using(var mint=new SolidBrush(Color.FromArgb(99,243,220))){
                g.DrawArc(arc,-262,-91,524,182,186,168);
                g.DrawArc(arc,-262,-91,524,182,6,168);
                g.DrawArc(edge,-262,-91,524,182,243,20);
                g.FillEllipse(mint,-35,-94,7,7);
                g.DrawArc(edge,-262,-91,524,182,65,13);
                g.FillEllipse(mint,48,86,5,5);
            }
            using(var light=new LinearGradientBrush(new Rectangle(-148,-30,90,60),Color.FromArgb(95,255,213),Color.FromArgb(72,175,255),14)){
                for(int i=0;i<3;i++){
                    int left=-147+i*24;
                    g.FillPolygon(light,new[]{new Point(left,25),new Point(left+19,-25),new Point(left+34,-25),new Point(left+15,25)});
                }
            }
            using(var font=new Font("Segoe UI",53,FontStyle.Bold,GraphicsUnit.Pixel))
            using(var sf=new StringFormat{LineAlignment=StringAlignment.Center,Alignment=StringAlignment.Center})
                g.DrawString("L U M A",font,Brushes.White,new RectangleF(-58,-47,222,90),sf);
        }
    }
    static DeckReturn133 transition133;
    static void BeginReturn133(IntPtr app){
        try{
            if(transition133!=null&&!transition133.IsDisposed)return;
            var area=Screen.FromHandle(app).Bounds;
            if(!DeckReturn133.MotionAllowed(area)||app!=GetForegroundWindow())return;
            transition133=new DeckReturn133(area);
            transition133.Show();
            transition133.Update();
        }catch{if(transition133!=null)transition133.Dispose();}
    }
}
