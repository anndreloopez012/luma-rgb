using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

public partial class Pad {
    [DllImport("user32.dll")] static extern bool IsWindowEnabled(IntPtr hwnd);
    [DllImport("user32.dll")] static extern IntPtr GetLastActivePopup(IntPtr hwnd);
    [DllImport("user32.dll",EntryPoint="PostMessageW",SetLastError=true)]
    static extern bool Post133(IntPtr hwnd,int msg,IntPtr w,IntPtr l);
    static readonly string[] engines133={
        @"eden\eden.exe",@"retro\RetroArch-Win64\retroarch.exe",@"pcsx\pcsx2-qt.exe",
        @"rpcs\rpcs3.exe",@"shad\shadPS4.exe"
    };
    static string enginesRoot133{get{return Path.Combine(profileDir,@"Modules\EmuData\Engines");}}
    static bool TargetApp133(string name,string path){
        if(String.IsNullOrEmpty(path)||String.IsNullOrEmpty(name))return false;
        if(engines133.Any(rel=>String.Equals(path,Path.Combine(enginesRoot133,rel),StringComparison.OrdinalIgnoreCase)))return true;
        if(XboxAppName(name.ToLowerInvariant())||name.StartsWith("Playnite.",StringComparison.OrdinalIgnoreCase))return false;
        return IsGame(name,path);
    }
    sealed class GameWindow133 {
        internal GameRef item;
        internal string image,name;
        internal bool Eden {get{return name.Equals("eden",StringComparison.OrdinalIgnoreCase);}}
        internal bool Valid(){
            try{
                int id;GetWindowThreadProcessId(item.window,out id);
                if(item.pid!=id||!IsWindowVisible(item.window)||IsIconic(item.window)||!IsWindowEnabled(item.window))return false;
                IntPtr pop=GetLastActivePopup(item.window);
                if(pop!=IntPtr.Zero&&pop!=item.window&&IsWindowVisible(pop))return false;
                using(var p=Process.GetProcessById(id))
                    return item.Matches(p)&&p.MainWindowHandle==item.window&&!p.HasExited&&
                           String.Equals(p.MainModule.FileName,image,StringComparison.OrdinalIgnoreCase);
            }catch{return false;}
        }
    }
    static GameWindow133 barGame133,stopEden133;
    static IntPtr previousTarget133;
    static long targetSeen133,refreshTarget133,dialogLimit133,stopBy133,checkStop133;
    static string edenCaption133;
    static CloseCard133 dialog133;
    static void ObserveTarget133(long now){
        var w=GetForegroundWindow();
        if(w==previousTarget133&&now<refreshTarget133){if(barGame133!=null)targetSeen133=now;return;}
        previousTarget133=w;refreshTarget133=now+1750;
        if(w==IntPtr.Zero)return;
        int id;GetWindowThreadProcessId(w,out id);
        try{using(var p=Process.GetProcessById(id)){
            string name=p.ProcessName;
            if(name.Equals("GameBar",StringComparison.OrdinalIgnoreCase)||name.Equals("GameBarFTServer",StringComparison.OrdinalIgnoreCase))return;
            barGame133=null;
            if(!IsWindowVisible(w)||p.MainWindowHandle!=w)return;
            string image=p.MainModule.FileName;
            if(!TargetApp133(name,image))return;
            barGame133=new GameWindow133{name=name,image=image,item=new GameRef{window=w,pid=id,birth=p.StartTime.ToUniversalTime().Ticks}};
            targetSeen133=now;
        }}catch{barGame133=null;}
    }
    static void ShowClose133(long now){
        var target=barGame133;
        if(target==null||!target.Valid()||GetForegroundWindow()!=target.item.window){
            lastBar133="Sin juego al frente";
            Balloon("Abre la barra desde el juego que quieres cerrar. Y abre tu biblioteca.");
            return;
        }
        ResetKeys133();dialogLimit133=now+25000;
        dialog133=new CloseCard133(target.Eden?"Eden":target.name);
        dialog133.Show();dialog133.Activate();
    }
    static void CancelDialog133(){
        var old=dialog133;dialog133=null;
        if(old!=null)old.Dispose();
        afterBar133=clock.ElapsedMilliseconds+330;ResetKeys133();
    }
    static bool EdenKey133(string exe){
        try{
            var file=new FileInfo(Path.Combine(Path.GetDirectoryName(exe),@"user\config\qt-config.ini"));
            if(!file.Exists||file.Length>2*1024*1024)return false;
            return File.ReadLines(file.FullName).Contains(@"Shortcuts\Main%20Window\Stop%20Emulation\KeySeq=F5");
        }catch{return false;}
    }
    static string Caption133(GameWindow133 target){
        try{using(var p=Process.GetProcessById(target.item.pid))return p.MainWindowTitle;}catch{return "";}
    }
    static void RequestClose133(){
        var game=barGame133;
        bool approved=dialog133!=null&&GetForegroundWindow()==dialog133.Handle;
        CancelDialog133();
        if(!approved||game==null||!game.Valid()){Balloon("Cambió la ventana. Se canceló el cierre.");return;}
        if(game.Eden){
            if(!EdenKey133(game.image)){Balloon("Detén la emulación desde Eden. El atajo F5 no está confirmado.");return;}
            edenCaption133=Caption133(game);
            if(!Bring(game.item.window)||!game.Valid()||GetForegroundWindow()!=game.item.window)return;
            // Stop emulation only in the validated Qt window. A native save prompt belongs to the player.
            if(!Post133(game.item.window,0x100,(IntPtr)0x74,(IntPtr)0x003f0001))return;
            Post133(game.item.window,0x101,(IntPtr)0x74,(IntPtr)unchecked((int)0xc03f0001));
            stopEden133=game;checkStop133=clock.ElapsedMilliseconds+1200;stopBy133=clock.ElapsedMilliseconds+12000;
            return;
        }
        if(!Post133(game.item.window,0x10,IntPtr.Zero,IntPtr.Zero))Balloon("El juego no aceptó la solicitud de cierre.");
    }
    static void ServiceDialog133(long now){
        if(dialog133!=null&&(dialog133.IsDisposed||now>dialogLimit133||
            (now>dialogLimit133-24400&&GetForegroundWindow()!=dialog133.Handle)))CancelDialog133();
        if(stopEden133==null||now<checkStop133)return;
        var target=stopEden133;
        checkStop133=now+320;
        if(!target.Valid()||GetForegroundWindow()!=target.item.window){stopEden133=null;return;}
        string title=Caption133(target);
        if(title!=""&&title!=edenCaption133&&title.StartsWith("Eden",StringComparison.OrdinalIgnoreCase)&&
           !title.Contains("|")&&!title.Contains(" - ")&&title.Length<42){
            stopEden133=null;
            if(target.Valid())Post133(target.item.window,0x10,IntPtr.Zero,IntPtr.Zero);
        }else if(now>=stopBy133){
            stopEden133=null;
            Balloon("Revisa Eden. No se confirmó el fin de la emulación.");
        }
    }
    sealed class CloseCard133 : Form {
        bool confirm;
        readonly string appName;
        readonly Rectangle cancelRect=new Rectangle(32,207,245,60),closeRect=new Rectangle(292,207,245,60);
        internal CloseCard133(string name){
            appName=name;FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;
            StartPosition=FormStartPosition.CenterScreen;ClientSize=new Size(570,300);
            BackColor=Color.FromArgb(9,16,29);TopMost=true;DoubleBuffered=true;KeyPreview=true;
            Text="Luma · Confirmar cierre";
        }
        internal void Pick(bool yes){confirm=yes;Invalidate();}
        internal void AcceptChoice(){if(confirm)RequestClose133();else CancelDialog133();}
        protected override void OnMouseUp(MouseEventArgs e){
            if(e.Button!=MouseButtons.Left)return;
            if(cancelRect.Contains(e.Location))CancelDialog133();
            else if(closeRect.Contains(e.Location)){Pick(true);AcceptChoice();}
        }
        protected override void OnKeyDown(KeyEventArgs e){
            e.Handled=e.SuppressKeyPress=true;
            if(e.KeyCode==Keys.Left)Pick(false);
            else if(e.KeyCode==Keys.Right)Pick(true);
            else if(e.KeyCode==Keys.Escape)CancelDialog133();
            else if(e.KeyCode==Keys.Enter)AcceptChoice();
        }
        static void Label(Graphics g,Rectangle box,string label,int size,Color color,bool centered){
            using(var font=new Font("Segoe UI",size,size>18?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
                TextRenderer.DrawText(g,label,font,box,color,TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|
                    TextFormatFlags.NoPrefix|TextFormatFlags.VerticalCenter|(centered?TextFormatFlags.HorizontalCenter:TextFormatFlags.Left));
        }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var fill=new LinearGradientBrush(ClientRectangle,Color.FromArgb(21,43,60),BackColor,56f))g.FillRectangle(fill,ClientRectangle);
            var mint=Color.FromArgb(96,243,216);
            using(var brush=new LinearGradientBrush(ClientRectangle,mint,Color.FromArgb(92,152,254),0f))g.FillRectangle(brush,0,0,Width,4);
            Label(g,new Rectangle(29,24,510,32),"L U M A     /     SESIÓN DE JUEGO",15,mint,false);
            Label(g,new Rectangle(27,64,516,52),"¿Cerrar "+appName+"?",32,Color.White,false);
            Label(g,new Rectangle(29,119,515,33),"Se perderá el progreso que no hayas guardado.",17,Color.FromArgb(205,221,233),false);
            Label(g,new Rectangle(29,152,515,30),"←  →   Elegir       A   Confirmar       B   Volver al juego",15,Color.LightSteelBlue,false);
            foreach(bool close in new[]{false,true}){
                var rect=close?closeRect:cancelRect;
                bool selected=close==confirm;
                using(var b=new SolidBrush(selected?(close?Color.LightSalmon:mint):Color.FromArgb(38,54,76)))g.FillRectangle(b,rect);
                Label(g,rect,close?"Cerrar juego":"Cancelar",20,selected?BackColor:Color.White,true);
            }
        }
    }
}
