using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

// Opt-in interactive regression. Only a generated local form is projected,
// never the user's desktop, and the controller test events are anonymous.
partial class Luz {
    static void Require156(bool condition,string reason){if(!condition)throw new Exception("Overlay 15.6 · "+reason);}
    internal static void OverlayCheck156(){
        SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        using(var target=new Form{Text="Luma · Prueba de superposición",BackColor=Color.FromArgb(25,56,78),FormBorderStyle=FormBorderStyle.None,
            StartPosition=FormStartPosition.Manual,ShowInTaskbar=true,Bounds=Screen.PrimaryScreen.Bounds})
        using(var app=new Luz(new Size(920,625))){
            target.Show();target.Activate();Application.DoEvents();
            if(GetForegroundWindow()!=target.Handle){
                // An interactive test launched in the background must actually
                // start from its own target, never from an unrelated app.
                using(var info=new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter,
                    Font=new Font("Segoe UI",18),ForeColor=Color.White,
                    Text="Luma   /   Prueba del menú con foco\n\nHaz clic aquí para empezar. La ventana se cerrará sola."}){
                    target.Controls.Add(info);target.TopMost=true;
                    var wait=System.Diagnostics.Stopwatch.StartNew();
                    while(GetForegroundWindow()!=target.Handle&&target.Visible&&wait.ElapsedMilliseconds<25000){
                        Thread.Sleep(20);Application.DoEvents();
                    }
                    target.TopMost=false;
                    Require156(target.Visible&&GetForegroundWindow()==target.Handle,"la ventana de prueba necesita estar activa");
                }
            }
            app.Icon=SystemIcons.Application;app.Text="Luma · Control";
            app.standalone57=false;app.ShowInTaskbar=false;app.FormBorderStyle=FormBorderStyle.None;
            app.ClientSize=new Size(920,625);app.InitStage155();
            app.edition110=new Edition110("desktop","lighting,controllers,mobile,emulators,stream,saves");
            app.VisibleChanged+=delegate{app.WideClosed156();};
            using(var shown=new EventWaitHandle(false,EventResetMode.ManualReset))
            using(var beat=new EventWaitHandle(false,EventResetMode.AutoReset)){
                app.panelEvents154[2]=shown;app.panelEvents154[3]=beat;
                try{
                    foreach(bool right in new[]{false,true}){
                        var at=new Destination154(target.Handle){right=right};
                        var c=new Curtain156(at,target.Bounds,false);
                        c.Prepare156();app.curtain156=c;
                        Require156(c.Attach156(),"registro DWM del fondo");
                        c.Open156();
                        app.ShowSheet154(at);
                        var s=app.sheet154;
                        Require156(s!=null&&s.Visible&&shown.WaitOne(0),"abrir lateral");
                        s.TestFull156(right);
                        Application.DoEvents();
                        Require156(app.wide154==at&&app.Visible&&app.TopMost&&!app.ShowInTaskbar&&!s.Visible&&app.Owner==c,"panel completo sin otra aplicación");
                        Require156(shown.WaitOne(0)&&app.ProfileWindow154(app.Handle)==target.Handle,"misma sesión y perfil");
                        Require156(app.Current57==129&&app.Bounds==Center155(target.Bounds,app.Height),"panel de control centrado");
                        beat.WaitOne(0);
                        for(int i=0;i<38;i++){
                            Thread.Sleep(10);Application.DoEvents();

                        }
                        Require156(beat.WaitOne(0)&&shown.WaitOne(0),"pulso del mando en vista amplia");
                        app.DispatchPad153(app.Front57.View,Keys.Escape);
                        for(int i=0;i<32;i++){Thread.Sleep(10);Application.DoEvents();}
                        Application.DoEvents();
                        Require156(app.wide154==null&&!app.Visible&&app.sheet154==s&&s.Visible&&s.RightSide==right&&shown.WaitOne(0),"B vuelve sin recrear el menú");
                        s.TestFull156(right);
                        app.Side156(!right);Application.DoEvents();
                        Require156(app.sheet154==s&&s.RightSide!=right&&s.Visible&&shown.WaitOne(0),"abrir el lateral opuesto desde la cabecera");
                        s.TestFull156(!right);
                        app.Panel154(false);Application.DoEvents();
                        Require156(!shown.WaitOne(0)&&app.active154==null&&app.curtain156==null&&c.IsDisposed&&!app.TopMost&&!app.Visible&&app.Owner==null&&target.Visible,"Home libera la superposición");
                        app.Home57();
                    }
                    Console.WriteLine("PASS Overlay 15.6 · 2 sides, 6 transfers, centered, DWM, bridge pulse, B, Home and release");
                }finally{app.StopPanels154();}
            }
        }
        PassiveCheck156();
    }
    sealed partial class Sheet154{
        internal void TestFull156(bool side){
            Choose(entries.FindIndex(x=>x.id==(side?"options":"panel")));
            Navigate(Keys.Enter);
        }
    }
}
