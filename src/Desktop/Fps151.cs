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
    sealed partial class Counter151:Form {
        FpsStyle151 theme;
        Hud155 extra;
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
        internal void Present(FpsStyle151 style,Rectangle area,float scale,int value,bool show=true,Hud155 metrics=null){
            string next=value>0&&value<=10000?value.ToString(CultureInfo.InvariantCulture):"—";
            var box=metrics==null?style.Place(area,scale,next.Length):metrics.Place(style,area,scale);
            if(theme==style&&number==next&&extra==metrics&&Bounds==box&&Visible)return;
            theme=style;number=next;extra=metrics;unit=style.size*scale;
            if(Bounds!=box){
                Bounds=box;
                int radius=(int)Math.Ceiling((metrics==null?unit:box.Width/Hud155.Width)*.39);
                using(var path=Luz.Round(0,0,box.Width,box.Height,radius))Region=new Region(path);
            }
            if(show&&!Visible)Show();
            Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e){
            if(theme==null)return;
            var g=e.Graphics;
            g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            var tone=Color.FromArgb(255,Color.FromArgb(theme.color));
            if(extra!=null){extra.Draw(g,ClientSize,number,tone);return;}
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
    volatile FpsStyle151 fps151=new FpsStyle151();
    Counter151 counter151;
    ToolStripMenuItem fpsToggle151,rtssToggle151,retryRtss151;
    long seen151=DateTime.UtcNow.Ticks,send151,read151;
    int launch151,busyRtss151;
    volatile bool permission151,runningRtss151;
    long probeRtss151;
    string errorRtss151="",publishedInfo151="";
    sealed class RtssReply151 {internal int ticket;internal string status;}
    RtssReply151 reply151;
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
            metricMask155=Hud155.Decode(k.GetValue("Metrics155"));
            allow=1.Equals(k.GetValue("FpsStartRtss151"));
        }}catch{}
        fpsToggle151=new ToolStripMenuItem("Mostrar FPS"){Checked=fps151.on};
        fpsToggle151.Click+=delegate{SetCounter151(fps151.Toggle());};
        rtssToggle151=new ToolStripMenuItem("Abrir RTSS al activar los FPS"){Checked=allow,CheckOnClick=true};
        retryRtss151=new ToolStripMenuItem("Reintentar inicio de RTSS"){Enabled=false};
        retryRtss151.Click+=delegate{TryRtss151();};
        permission151=allow;
        rtssToggle151.CheckedChanged+=delegate{
            permission151=rtssToggle151.Checked;
            if(!permission151){Interlocked.Increment(ref launch151);errorRtss151="";}
            send151=0;
            try{using(var k=Registry.CurrentUser.CreateSubKey(key))k.SetValue("FpsStartRtss151",rtssToggle151.Checked?1:0);}catch{}
        };
        menu.Items.Add(fpsToggle151);menu.Items.Add(rtssToggle151);menu.Items.Add(retryRtss151);
    }
    void SetCounter151(FpsStyle151 next){
        bool starting=!fps151.on&&next.on;
        fps151=next;send151=0;
        fpsToggle151.Checked=next.on;
        try{using(var k=Registry.CurrentUser.CreateSubKey(key))k.SetValue("Fps151",next.Fields);}catch{}
        if(!next.on){
            Interlocked.Increment(ref launch151);display151=null;errorRtss151="";
            trace155=null;hud155=null;
            if(counter151!=null){counter151.Dispose();counter151=null;}
        }
        // A restored preference never starts a second program on login.
        if(starting&&permission151)TryRtss151();
    }
    static string RtssFile151(){
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            @"RivaTuner Statistics Server\RTSS.exe");
    }
    static bool RunningRtss151(){
        var processes=Process.GetProcessesByName("RTSS");
        try{
            if(processes.Length==0)return false;
            using(var self=Process.GetCurrentProcess())
                foreach(var p in processes)if(p.SessionId==self.SessionId)return true;
            return false;
        }finally{foreach(var p in processes)p.Dispose();}
    }
    static ProcessStartInfo VerifyRtss151(){
        // Explicitly bind the inbox security module. A parent pwsh process can
        // export PSModulePath entries incompatible with Windows PowerShell 5.1.
        string root=Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0");
        const string check=@"$ErrorActionPreference='Stop';Import-Module ($PSHOME+'\Modules\Microsoft.PowerShell.Security\Microsoft.PowerShell.Security.psd1');$s=Microsoft.PowerShell.Security\Get-AuthenticodeSignature -LiteralPath $env:LUMA_RTSS_FILE;if($s.Status -eq 'Valid' -and $s.SignerCertificate.GetNameInfo('SimpleName',$false) -ceq 'MICRO-STAR INTERNATIONAL CO., LTD.'){exit 0};exit 1";
        var test=new ProcessStartInfo(Path.Combine(root,"powershell.exe"),
            "-NoProfile -NonInteractive -Command \""+check+"\""){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=root};
        test.EnvironmentVariables["PSModulePath"]=Path.Combine(root,"Modules");
        test.EnvironmentVariables["LUMA_RTSS_FILE"]=RtssFile151();
        return test;
    }
    bool Reading151(){
        var current=display151;
        return current!=null&&current.value>0&&current.window==GetForegroundWindow()&&
            rhythm.ElapsedMilliseconds-current.time<3400;
    }
    bool CurrentRequest151(int ticket){
        return !stop&&ticket==Volatile.Read(ref launch151)&&fps151.on&&permission151&&!Reading151();
    }
    string OpenRtss151(int ticket){
        if(!CurrentRequest151(ticket))return "idle";
        if(RunningRtss151())return "running";
        string file=RtssFile151();
        if(!Path.IsPathRooted(file)||!File.Exists(file))return "missing";
        string folder=Path.GetDirectoryName(file);
        if(((File.GetAttributes(folder)|File.GetAttributes(file))&FileAttributes.ReparsePoint)!=0)return "blocked";
        // Keep the same image read-locked through signature verification and
        // ShellExecute. Windows handles consent according to RTSS's manifest.
        using(var held=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read)){
            try{
                using(var p=Process.Start(VerifyRtss151()))
                    if(p==null||!p.WaitForExit(15000)||p.ExitCode!=0)return "blocked";
            }catch(Exception){return "blocked";}
            if(RunningRtss151())return "running";
            if(!CurrentRequest151(ticket))return "idle";
            using(var p=Process.Start(new ProcessStartInfo(file){UseShellExecute=true,WorkingDirectory=folder,
                WindowStyle=ProcessWindowStyle.Hidden})){}
        }
        // A shell call can return before RTSS is ready or be delegated to an
        // existing instance. Confirm a running process in this session.
        for(int n=0;n<10&&!stop;n++){
            Thread.Sleep(180);
            if(RunningRtss151())return "running";
        }
        return "failed";
    }
    void TryRtss151(){
        if(stop||!fps151.on||!permission151||Reading151()||
            Interlocked.CompareExchange(ref busyRtss151,1,0)!=0)return;
        int ticket=Interlocked.Increment(ref launch151);
        send151=0;errorRtss151="";
        ThreadPool.QueueUserWorkItem(delegate{
            var reply=new RtssReply151{ticket=ticket,status="failed"};
            try{reply.status=OpenRtss151(ticket);}
            catch(System.ComponentModel.Win32Exception ex){reply.status=ex.NativeErrorCode==1223?"consent":"failed";}
            catch(Exception){reply.status="failed";}
            finally{
                // Consume on the tray timer. The main Form can lack a handle
                // when the app was started directly in the notification area.
                Interlocked.Exchange(ref reply151,reply);
                Interlocked.Exchange(ref busyRtss151,0);
            }
        });
    }
    static string FpsInfo151(bool enabled,bool live,bool permitted,bool busy,bool running,string error){
        if(!enabled)return "off";
        if(live)return "live";
        if(running)return "running";
        if(!permitted)return "idle";
        if(busy)return "starting";
        switch(error){
            case "missing":case "blocked":case "consent":case "failed":return error;
            default:return "idle";
        }
    }
    static string FpsTip151(string state){
        switch(state){
            case "missing":return "RTSS no está instalado en la carpeta habitual.";
            case "blocked":return "No se pudo validar la firma de RTSS. Luma canceló el inicio.";
            case "consent":return "Se canceló el permiso de Windows. Puedes reintentar desde la bandeja de Luma.";
            case "failed":return "RTSS no se abrió. Puedes reintentar desde la bandeja de Luma.";
            case "running":return "RTSS activo. Esperando datos de un juego compatible.";
            case "starting":return "Verificando RTSS. Windows puede pedir autorización.";
            case "live":return "Luma está recibiendo los FPS del juego.";
            case "off":return "Activa el contador de FPS para continuar.";
            default:return "Sin datos. Habilita el inicio de RTSS y pulsa Reintentar.";
        }
    }
    string CounterStatus151(){
        var reply=Interlocked.Exchange(ref reply151,null);
        if(reply!=null&&reply.ticket==Volatile.Read(ref launch151)){
            if(reply.status=="running")runningRtss151=true;
            errorRtss151=reply.status;
        }
        string state=FpsInfo151(fps151.on,Reading151(),permission151,
            Volatile.Read(ref busyRtss151)!=0,runningRtss151,errorRtss151);
        if(state=="live"||state=="running")errorRtss151="";
        retryRtss151.Enabled=permission151&&fps151.on&&state!="running"&&state!="live"&&state!="starting";
        retryRtss151.ToolTipText=FpsTip151(state);
        fpsToggle151.ToolTipText=FpsTip151(state);
        if(reply!=null&&state==errorRtss151&&state!="idle"&&tray!=null){
            try{tray.ShowBalloonTip(4500,"Luma · FPS",FpsTip151(state),ToolTipIcon.Warning);}catch{}
        }
        return state;
    }
    void RememberFps151(IntPtr window,int pid,double fps){
        long t=rhythm.ElapsedMilliseconds;
        display151=new Frame151{time=t,window=window,pid=pid,
            value=fps>=.5&&fps<=10000?(int)Math.Round(fps,MidpointRounding.AwayFromZero):0};
        // Already on the metrics worker. Never enumerate system processes on
        // the UI thread. Pick up RTSS opened or closed outside Luma.
        if(fps151.on&&t>=probeRtss151&&Volatile.Read(ref busyRtss151)==0){
            probeRtss151=t+2400;
            try{runningRtss151=RunningRtss151();}catch{runningRtss151=false;}
        }
    }
    void TickCounter151(){
        try{
            long t=rhythm.ElapsedMilliseconds;
            if(t>=read151){
                read151=t+300;
                bool listening=WidgetWants129();
                long now=DateTime.UtcNow.Ticks;
                if(listening)try{
                    string file=Path.Combine(wd,"fps-select151.txt");
                    var req=new FileInfo(file);
                    if(req.Exists&&req.Length<=96&&(req.Attributes&FileAttributes.ReparsePoint)==0){
                        var next=FpsStyle151.Command(File.ReadAllText(file),now,ref seen151);
                        if(next!=null)SetCounter151(next);
                    }
                }catch(IOException){}catch(UnauthorizedAccessException){}
                string state=CounterStatus151();
                if(listening&&(t>=send151||publishedInfo151!=state)){
                    string stamp=now.ToString(CultureInfo.InvariantCulture)+" ";
                    bool infoSent=PadWrite61(wd,"fps-info151.txt",stamp+state);
                    if(PadWrite61(wd,"fps-state151.txt",stamp+fps151.Fields)&&infoSent){
                        send151=t+1800;publishedInfo151=state;
                    }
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
            var area=Screen.FromHandle(h).Bounds;
            if(sheet154!=null&&sheet154.Visible)area=Hud155.ClearPanel(area,sheet154.Bounds);
            counter151.Present(fps151,area,scale,n,true,CurrentHud155());
        }catch(Exception){if(counter151!=null&&!counter151.IsDisposed)counter151.Hide();}
    }
    [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="GetDpiForWindow")]
    static extern uint Dpi151(IntPtr hwnd);
}
