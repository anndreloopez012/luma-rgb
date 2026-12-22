using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

partial class Luz {
    // Only this fixed schema crosses the widget boundary. No executable,
    // process name, coordinates, PID or command-line switches are accepted.
    internal sealed class FpsStyle151 {
        internal readonly bool on;
        internal readonly string corner;
        internal readonly int color,size;
        internal FpsStyle151(bool enabled=false,string position="tl",int rgb=0x69ffdb,int dip=24){
            on=enabled;corner=position;color=rgb;size=dip;
        }
        internal string Fields {
            get {return (on?"1 ":"0 ")+corner+" "+color.ToString("X6",CultureInfo.InvariantCulture)+" "+size.ToString(CultureInfo.InvariantCulture);}
        }
        internal FpsStyle151 Toggle(){return new FpsStyle151(!on,corner,color,size);}
        internal static FpsStyle151 Parse(string fields){
            var a=(fields??"").Split(' ');int rgb,n;
            if(a.Length!=4||(a[0]!="1"&&a[0]!="0")||
               (a[1]!="tl"&&a[1]!="tr"&&a[1]!="bl"&&a[1]!="br")||a[2].Length!=6||
               !Int32.TryParse(a[2],NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture,out rgb)||
               !Int32.TryParse(a[3],NumberStyles.None,CultureInfo.InvariantCulture,out n)||(n!=16&&n!=24&&n!=32))return null;
            return new FpsStyle151(a[0]=="1",a[1],rgb,n);
        }
        internal static FpsStyle151 Command(string line,long now,ref long seen){
            if(String.IsNullOrEmpty(line)||line.Length>72)return null;
            line=line.Trim();int space=line.IndexOf(' ');long tick;
            if(space<1||!Int64.TryParse(line.Substring(0,space),NumberStyles.None,CultureInfo.InvariantCulture,out tick)||
                tick<=seen||tick<now-8*TimeSpan.TicksPerSecond||tick>now+TimeSpan.TicksPerSecond)return null;
            var choice=Parse(line.Substring(space+1));
            if(choice!=null)seen=tick;
            return choice;
        }
        internal Rectangle Place(Rectangle display,double scale,int digits){
            double unit=size*Math.Min(3,Math.Max(1,scale));
            int w=(int)Math.Ceiling((2.2+Math.Min(5,Math.Max(3,digits))*.69)*unit);
            int h=(int)Math.Ceiling(1.58*unit);
            int inset=(int)Math.Round(16*scale);
            int x=corner[1]=='l'?display.Left+inset:display.Right-w-inset;
            int y=corner[0]=='t'?display.Top+inset:display.Bottom-h-inset;
            return new Rectangle(x,y,w,h);
        }
    }
    sealed class Counter151:Form {
        FpsStyle151 theme;
        string number;
        float unit;
        internal Counter151(){
            ShowInTaskbar=false;FormBorderStyle=FormBorderStyle.None;
            BackColor=Color.FromArgb(10,15,24);AutoScaleMode=AutoScaleMode.None;
            StartPosition=FormStartPosition.Manual;DoubleBuffered=true;Opacity=.94;
            Text="Luma · FPS";
        }
        protected override bool ShowWithoutActivation {get{return true;}}
        protected override CreateParams CreateParams{
            get{var cp=base.CreateParams;cp.ExStyle|=0x8|0x08000000|0x80|0x20|0x80000;return cp;}
        }
        protected override void WndProc(ref Message m){
            if(m.Msg==0x84){m.Result=(IntPtr)(-1);return;}
            if(m.Msg==0x21){m.Result=(IntPtr)3;return;}
            base.WndProc(ref m);
        }
        internal void Present(FpsStyle151 style,Rectangle area,float scale,int value,bool show=true){
            string next=value>0&&value<=10000?value.ToString(CultureInfo.InvariantCulture):"—";
            var box=style.Place(area,scale,next.Length);
            if(theme==style&&number==next&&Bounds==box&&Visible)return;
            theme=style;number=next;unit=style.size*scale;
            if(Bounds!=box){
                Bounds=box;
                using(var path=Luz.Round(0,0,box.Width,box.Height,(int)Math.Ceiling(unit*.39)))Region=new Region(path);
            }
            if(show&&!Visible)Show();
            Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e){
            if(theme==null)return;
            var g=e.Graphics;
            g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            var tone=Color.FromArgb(255,Color.FromArgb(theme.color));
            var luma=(tone.R*299+tone.G*587+tone.B*114)/1000;
            if(luma<92){g.Clear(Color.FromArgb(235,242,247));}
            using(var ink=new SolidBrush(tone))
            using(var caption=new SolidBrush(luma<92?Color.FromArgb(45,51,67):Color.FromArgb(217,225,236)))
            using(var face=new Font("Segoe UI",unit,FontStyle.Bold,GraphicsUnit.Pixel))
            using(var label=new Font("Segoe UI",Math.Max(8f,unit*.45f),FontStyle.Bold,GraphicsUnit.Pixel))
            using(var center=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap}){
                g.FillEllipse(ink,.29f*unit,Height*.5f-.08f*unit,.16f*unit,.16f*unit);
                g.DrawString(number,face,ink,new RectangleF(unit*.39f,0,Width-unit*1.85f,Height-unit*.08f),center);
                g.DrawString("FPS",label,caption,new RectangleF(Width-unit*1.51f,0,1.32f*unit,Height),center);
            }
        }
    }
    FpsStyle151 fps151=new FpsStyle151();
    Counter151 counter151;
    ToolStripMenuItem fpsToggle151,rtssToggle151;
    long seen151=DateTime.UtcNow.Ticks,send151,read151;
    int launch151;
    volatile bool permission151;
    sealed class Frame151 {
        internal long time;
        internal IntPtr window;
        internal int pid,value;
    }
    volatile Frame151 display151;
    void StartCounter151(ContextMenuStrip menu){
        bool allow=false;
        try{using(var k=Registry.CurrentUser.OpenSubKey(key))if(k!=null){
            fps151=FpsStyle151.Parse(k.GetValue("Fps151") as string)??fps151;
            allow=1.Equals(k.GetValue("FpsStartRtss151"));
        }}catch{}
        fpsToggle151=new ToolStripMenuItem("Mostrar FPS"){Checked=fps151.on};
        fpsToggle151.Click+=delegate{SetCounter151(fps151.Toggle());};
        rtssToggle151=new ToolStripMenuItem("Abrir RTSS al activar los FPS"){Checked=allow,CheckOnClick=true};
        permission151=allow;
        rtssToggle151.CheckedChanged+=delegate{
            permission151=rtssToggle151.Checked;
            if(!permission151)Interlocked.Increment(ref launch151);
            try{using(var k=Registry.CurrentUser.CreateSubKey(key))k.SetValue("FpsStartRtss151",rtssToggle151.Checked?1:0);}catch{}
        };
        menu.Items.Add(fpsToggle151);menu.Items.Add(rtssToggle151);
    }
    void SetCounter151(FpsStyle151 next){
        bool starting=!fps151.on&&next.on;
        fps151=next;send151=0;
        fpsToggle151.Checked=next.on;
        try{using(var k=Registry.CurrentUser.CreateSubKey(key))k.SetValue("Fps151",next.Fields);}catch{}
        if(!next.on){
            Interlocked.Increment(ref launch151);display151=null;
            if(counter151!=null){counter151.Dispose();counter151=null;}
        }
        // A restored preference never starts a second program on login.
        if(starting&&rtssToggle151.Checked)TryRtss151();
    }
    static string RtssFile151(){
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            @"RivaTuner Statistics Server\RTSS.exe");
    }
    bool NeedsRtss151(){
        var processes=Process.GetProcessesByName("RTSS");
        foreach(var running in processes)running.Dispose();
        if(processes.Length>0)return false;
        var current=display151;
        return current==null||current.value==0||current.window!=GetForegroundWindow()||rhythm.ElapsedMilliseconds-current.time>=3200;
    }
    void TryRtss151(){
        int ticket=Interlocked.Increment(ref launch151);
        ThreadPool.QueueUserWorkItem(delegate{
            try{
                string file=RtssFile151();
                if(!Path.IsPathRooted(file)||!File.Exists(file))return;
                if(!NeedsRtss151())return;
                string folder=Path.GetDirectoryName(file);
                if(((File.GetAttributes(folder)|File.GetAttributes(file))&FileAttributes.ReparsePoint)!=0)return;
                // Verify the installed vendor image first. The shell honours its
                // manifest (including a possible Windows consent prompt).
                using(var held=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read)){
                    const string check=@"$s=Microsoft.PowerShell.Security\Get-AuthenticodeSignature -LiteralPath $env:LUMA_RTSS_FILE -ErrorAction Stop;if($s.Status -eq 'Valid' -and $s.SignerCertificate.GetNameInfo('SimpleName',$false) -ceq 'MICRO-STAR INTERNATIONAL CO., LTD.'){exit 0};exit 1";
                    var test=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe"),
                        "-NoProfile -NonInteractive -Command \""+check+"\""){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=folder};
                    test.EnvironmentVariables["LUMA_RTSS_FILE"]=file;
                    using(var p=Process.Start(test))if(!p.WaitForExit(15000)||p.ExitCode!=0)return;
                    if(stop||ticket!=Volatile.Read(ref launch151)||!fps151.on||!permission151||!NeedsRtss151())return;
                    using(var p=Process.Start(new ProcessStartInfo(file){UseShellExecute=true,WorkingDirectory=folder,
                        WindowStyle=ProcessWindowStyle.Hidden})){}
                }
            }catch(Exception){
                try{BeginInvoke((Action)delegate{
                    if(!stop&&fps151.on&&tray!=null)tray.ShowBalloonTip(3500,"Luma · FPS",
                        "RTSS no se abrió. El contador espera una lectura compatible.",ToolTipIcon.Info);
                });}catch(InvalidOperationException){}
            }
        });
    }
    void RememberFps151(IntPtr window,int pid,double fps){
        display151=new Frame151{time=rhythm.ElapsedMilliseconds,window=window,pid=pid,
            value=fps>=.5&&fps<=10000?(int)Math.Round(fps,MidpointRounding.AwayFromZero):0};
    }
    void TickCounter151(){
        try{
            long t=rhythm.ElapsedMilliseconds;
            if(t>=read151){
                read151=t+300;
                if(WidgetWants129()){
                    long now=DateTime.UtcNow.Ticks;
                    string file=Path.Combine(wd,"fps-select151.txt");
                    var req=new FileInfo(file);
                    if(req.Exists&&req.Length<=96&&(req.Attributes&FileAttributes.ReparsePoint)==0){
                        var next=FpsStyle151.Command(File.ReadAllText(file),now,ref seen151);
                        if(next!=null)SetCounter151(next);
                    }
                    if(t>=send151&&PadWrite61(wd,"fps-state151.txt",now.ToString(CultureInfo.InvariantCulture)+" "+fps151.Fields))
                        send151=t+1800;
                }
            }
            if(!fps151.on)return;
            IntPtr h=GetForegroundWindow();
            if(h==IntPtr.Zero){if(counter151!=null)counter151.Hide();return;}
            int pid;GetWindowThreadProcessId(h,out pid);
            var data=display151;
            int n=data!=null&&data.pid==pid&&data.window==h&&t-data.time<3400?data.value:0;
            if(counter151==null||counter151.IsDisposed)counter151=new Counter151();
            float scale=1;
            try{scale=Math.Max(1,Math.Min(3,Dpi151(h)/96f));}catch(EntryPointNotFoundException){}
            counter151.Present(fps151,Screen.FromHandle(h).Bounds,scale,n);
        }catch(Exception){if(counter151!=null&&!counter151.IsDisposed)counter151.Hide();}
    }
    [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="GetDpiForWindow")]
    static extern uint Dpi151(IntPtr hwnd);
}
