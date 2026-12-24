using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

partial class Luz {
    // Opt-in companion to OverlayCheck156. Simulate a foreground lock without
    // taking control of, or sending input to, any other application.
    static void PumpPassive156(int milliseconds){
        var time=Stopwatch.StartNew();
        do{Thread.Sleep(8);Application.DoEvents();}while(time.ElapsedMilliseconds<milliseconds);
    }
    internal static void PassiveCheck156(){
        using(var target=new Form{Text="Luma · Aplicación de prueba",BackColor=Color.FromArgb(18,48,75),
            FormBorderStyle=FormBorderStyle.None,StartPosition=FormStartPosition.Manual,Bounds=Screen.PrimaryScreen.Bounds})
        using(var app=new Luz(new Size(920,625)))
        using(var shown=new EventWaitHandle(false,EventResetMode.ManualReset))
        using(var beat=new EventWaitHandle(false,EventResetMode.AutoReset)){
            target.Show();target.Activate();Application.DoEvents();
            IntPtr foreground=target.Handle;
            var pad=new LivePad62{id="manba",session81=1,player132=1,outputNeutral=true,
                family="switch",activeOutput="xbox",virtualOn=true,hidden=true};
            var frame=new Pads62{pads=new[]{pad},outputNeutral=true};
            app.foreground156=()=>foreground;
            app.padFeed62=()=>{frame.sample68=DateTime.UtcNow.Ticks;return frame;};
            app.standalone57=false;app.ShowInTaskbar=false;app.FormBorderStyle=FormBorderStyle.None;
            app.ClientSize=new Size(920,625);app.InitStage155();app.PadNavigation153();
            app.edition110=new Edition110("desktop","lighting,controllers,mobile");
            app.VisibleChanged+=delegate{app.WideClosed156();};
            app.panelEvents154[2]=shown;app.panelEvents154[3]=beat;
            Action<int> tap=bits=>{
                pad.menu152=bits;PumpPassive156(125);
                pad.menu152=0;PumpPassive156(125);
            };
            try{
                foreach(bool right in new[]{false,true}){
                    foreground=target.Handle;
                    var at=new Destination154(target.Handle){right=right};
                    app.ShowSheet154(at);
                    var sheet=app.sheet154;
                    Require156(sheet!=null&&shown.WaitOne(0),"abrir sin transferencia de foco");
                    sheet.TestDeactivate156();
                    PumpPassive156(1300);
                    Require156(app.sheet154==sheet&&sheet.Visible&&shown.WaitOne(0),
                        "el origen conserva el foco más de 1150 ms sin expulsar el menú");
                    tap(32); // D-pad down, via the physical controller frame.
                    Require156(sheet.PassiveChoice156==(right?"mic":"Library"),"una dirección, un movimiento");
                    beat.WaitOne(0);
                    sheet.TestFull156(right);
                    PumpPassive156(480);
                    Require156(app.wide154==at&&app.Current57==129&&app.Visible&&beat.WaitOne(0)&&shown.WaitOne(0),
                        "transferencia y pulso con el origen aún en primer plano");
                    Require156(app.PassiveWide156(),"el mando sigue en la vista amplia sin apropiarse del foco");
                    var home=app.Front57.View;
                    var initial=home.ActiveControl;
                    tap(32);
                    Require156(home.ActiveControl!=null&&initial!=home.ActiveControl,"mover el foco lógico del panel completo");
                    tap(2); // B must go through the wide view's own reader.
                    PumpPassive156(300);
                    Require156(app.wide154==null&&app.sheet154==sheet&&sheet.Visible&&sheet.RightSide==right&&
                        sheet.PassiveChoice156==(right?"options":"panel")&&shown.WaitOne(0),
                        "B conserva el lado y la opción al volver al menú");
                    tap(16);
                    Require156(app.sheet154==sheet&&sheet.PassiveChoice156!=(right?"options":"panel"),
                        "navegación tras volver de los ajustes");
                    if(right)sheet.TestFull156(true);
                    foreground=new IntPtr(-3); // unrelated HWND sentinel, no window enumeration
                    PumpPassive156(650);
                    Require156(!shown.WaitOne(0)&&app.active154==null&&app.sheet154==null&&app.wide154==null&&!app.Visible,
                        "Alt+Tab libera el mando y cierra el menú o el panel ampliado");
                    app.Home57();
                }
                Console.WriteLine("PASS Overlay 15.6 · retained foreground, two sides, D-pad, wide panel, B and Alt+Tab");
            }finally{app.StopPanels154();}
        }
    }
    sealed partial class Sheet154 {
        internal string PassiveChoice156 {get{return entries[selected].id;}}
        internal void TestDeactivate156(){OnDeactivate(EventArgs.Empty);}
    }
}
