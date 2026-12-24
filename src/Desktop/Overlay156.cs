using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// A single overlay session owns the side menu and the expanded control panel.
// The compositor keeps the initiating window behind both. Luma never captures
// desktop pixels or changes another process's parent, size or visibility.
partial class Luz {
    Curtain156 curtain156;
    bool changing156,priorTop156;
    Form priorOwner156;
    protected override CreateParams CreateParams {
        get {
            var p=base.CreateParams;
            if(!ShowInTaskbar)p.ExStyle=(p.ExStyle&~0x40000)|0x80;
            return p;
        }
    }
    sealed class Curtain156:Form {
        [StructLayout(LayoutKind.Sequential)]
        struct Thumb156 {
            public int flags,left,top,right,bottom,sx,sy,sr,sb;
            public byte opacity;
            public int show,client;
        }
        [DllImport("dwmapi.dll")] static extern int DwmRegisterThumbnail(IntPtr target,IntPtr source,out IntPtr token);
        [DllImport("dwmapi.dll")] static extern int DwmUpdateThumbnailProperties(IntPtr token,ref Thumb156 properties);
        [DllImport("dwmapi.dll")] static extern int DwmUnregisterThumbnail(IntPtr token);
        protected override bool ShowWithoutActivation {get{return true;}}
        protected override CreateParams CreateParams {
            get{var p=base.CreateParams;p.ExStyle|=0x08000080;return p;}
        }
        readonly Rectangle area;
        readonly Destination154 origin;
        readonly Timer shade=new Timer{Interval=16};
        readonly bool animate;
        Rectangle frame;
        int current,from,to;
        long start;
        IntPtr token;
        internal Curtain156(Destination154 source,Rectangle screen,bool motion){
            area=screen;origin=source;animate=motion;
            FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;
            StartPosition=FormStartPosition.Manual;AutoScaleMode=AutoScaleMode.None;
            MaximizeBox=MinimizeBox=false;DoubleBuffered=true;
            BackColor=Color.FromArgb(5,10,19);Text="Luma";TopMost=true;
            MinimumSize=MaximumSize=area.Size;Bounds=area;
            shade.Tick+=delegate {
                double t=Math.Min(1,Math.Max(0,(DateTime.UtcNow.Ticks-start)/1860000d));
                Paint156((int)Math.Round(to+(from-to)*Math.Pow(1-t,3)));
                if(t>=1)shade.Stop();
            };
        }
        internal static Rectangle Fit156(Rectangle screen,Rectangle edges){
            // GetWindowRect stores the last two fields as right and bottom.
            var r=Rectangle.FromLTRB(edges.X,edges.Y,edges.Width,edges.Height);
            if(r.Width<=0||r.Height<=0||!screen.IntersectsWith(r))return Rectangle.Empty;
            r.Offset(-screen.X,-screen.Y);return r;
        }
        internal void Prepare156(){
            // DWM requires a shown destination here. Start clipped until the live surface is bound.
            Region=new Region(Rectangle.Empty);
            Show();
        }
        internal void Open156(){
            var old=Region;Region=null;
            if(old!=null)old.Dispose();
        }
        internal bool Attach156(){
            Rectangle r;
            if(!origin.Alive||Iconic154(origin.previous)||!GetWindowRect(origin.previous,out r))return false;
            frame=Fit156(area,r);
            if(frame.Width<80||frame.Height<60)return false;
            if(DwmRegisterThumbnail(Handle,origin.previous,out token)!=0||token==IntPtr.Zero)return false;
            return Paint156(animate?248:184);
        }
        bool Paint156(int alpha){
            if(token==IntPtr.Zero)return false;
            current=alpha;
            var p=new Thumb156{flags=1|4|8,left=frame.Left,right=frame.Right,top=frame.Top,bottom=frame.Bottom,
                show=1,opacity=(byte)alpha};
            return DwmUpdateThumbnailProperties(token,ref p)==0;
        }
        internal void Dim156(bool wide){
            from=current;to=wide?103:184;
            if(!animate){Paint156(to);return;}
            start=DateTime.UtcNow.Ticks;shade.Start();
        }
        protected override void OnPaintBackground(PaintEventArgs e){
            if(ClientSize.Width<=0||ClientSize.Height<=0)return;
            using(var brush=new LinearGradientBrush(ClientRectangle,Color.FromArgb(12,28,43),Color.FromArgb(4,7,14),55f))
                e.Graphics.FillRectangle(brush,ClientRectangle);
        }
        protected override void Dispose(bool disposing){
            if(disposing)shade.Dispose();
            if(token!=IntPtr.Zero){DwmUnregisterThumbnail(token);token=IntPtr.Zero;}
            base.Dispose(disposing);
        }
    }
    static bool SameApp156(IntPtr a,IntPtr b){
        int p,q;
        return a!=IntPtr.Zero&&b!=IntPtr.Zero&&GetWindowThreadProcessId(a,out p)!=0&&GetWindowThreadProcessId(b,out q)!=0&&p==q;
    }
    void BeginCurtain156(Destination154 origin){
        if(!origin.Alive||SameApp156(origin.previous,Handle))return;
        var surface=new Curtain156(origin,Screen.FromHandle(origin.previous).Bounds,
            !quiet129&&SystemInformation.IsMenuAnimationEnabled&&!SystemInformation.HighContrast);
        try {
            // A non-composited or inaccessible source must not prevent access to the menus.
            surface.Prepare156();
            if(!surface.Attach156())return;
            surface.MouseDown+=delegate(object s,MouseEventArgs e){
                if(e.Button!=MouseButtons.Left||changing156||!Enabled)return;
                if(wide154!=null)LeaveWide156(true);
                else if(sheet154!=null)sheet154.End(true);
            };
            surface.Open156();surface.Dim156(false);curtain156=surface;
        }finally{if(curtain156!=surface)surface.Dispose();}
    }
    void DropCurtain156(){
        var c=curtain156;curtain156=null;
        if(c!=null){
            if(Owner==c)Owner=null;
            c.Dispose();
        }
    }
    void Side156(bool right){
        if(wide154==null){Panel154(right);return;}
        if(changing156||!Enabled||!Home57())return;
        if(ReturnWide154()&&sheet154!=null&&sheet154.RightSide!=right)sheet154.Switch(right);
    }
    void WideClosed156(){
        if(changing156||wide154==null||Visible)return;
        LeaveWide156(true);
    }
    void LeaveWide156(bool restore){
        if(changing156||wide154==null||!Enabled)return;
        var origin=wide154;
        changing156=true;
        try{
            if(restore)origin.Focus();
            if(Visible)Hide();
            RestoreHost156();
            if(sheet154!=null)sheet154.End(false);
        }finally{changing156=false;}
    }
    void RestoreHost156(){
        wide154=null;wideFocused156=false;
        Owner=priorOwner156!=null&&!priorOwner156.IsDisposed?priorOwner156:null;
        priorOwner156=null;
        TopMost=priorTop156;
    }
    sealed partial class Sheet154 {
        long away156;
        internal void Expand156(){
            // Retain all navigation state, including the selected app, for B.
            away156=0;app.Pulse154();Hide();feeds.Clear();tick.Interval=95;
        }
        internal void Resume156(){
            feeds.Clear();focusedOnce=false;away156=0;ignoreUntil=clock.ElapsedMilliseconds+170;
            Read();Place();Populate(origin.key);Animate();Entrance155();
            tick.Interval=16;app.Pulse154();Show();Activate();Focus154(Handle);
        }
        void WideStep156(long now){
            if(app.changing156)return;
            if(!app.Visible){app.WideClosed156();return;}
            var fg=app.foreground156();
            bool owned=fg!=origin.previous&&SameApp156(fg,app.Handle);
            if(owned||app.PassiveWide156()){
                if(owned)app.wideFocused156=true;
                away156=0;
                if(now>=heartbeat){app.Pulse154();heartbeat=now+230;}
            }else{
                // Yield to a deliberate Alt+Tab. No focus polling loop that
                // drags the user back to Playnite after choosing another app.
                if(away156==0)away156=now;
                else if(now-away156>=230&&app.Enabled)app.LeaveWide156(false);
            }
        }
    }
}
