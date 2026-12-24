using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

partial class Luz {
    internal static void CheckHome153(Action<bool,string> check){
        check(Pins129("16,17,18,3").SequenceEqual(new[]{16,17,18,3}),"Accesos guardados a descargas, momentos y partidas");
        string dir=Environment.GetEnvironmentVariable("LUMA_REVIEW110");
        bool previous=large129;
        var measure=Studio117.Measure;
        try{
            Studio117.Measure=(text,r,m)=>{
                if(m.Width>r.Width||m.Height>r.Height)throw new Exception("Panel recortado "+text);
            };
            using(var app=new Luz(new Size(920,625))){
                check(app.start129,"El panel es la portada de escritorio");
                app.FormBorderStyle=FormBorderStyle.None;app.ClientSize=new Size(920,625);
                app.StartPosition=FormStartPosition.Manual;app.Location=new Point(-12000,-12000);
                app.standalone57=false;app.ShowInTaskbar=false;app.Show();
                foreach(string modules in new[]{"controllers,playnite,mobile,lighting","mobile,playnite","","playnite"}){
                    bool pads=modules.Contains("controllers"),installed=modules.Contains("playnite");
                    large129=!pads;
                    app.edition110=new Edition110("desktop",modules);
                    if(!installed)app.pins129=new[]{11,12,13,14};
                    if(modules=="playnite")app.pins129=new[]{2,4,5,8};
                    var initial=app.pins129.ToArray();
                    using(var page=new StartPage129(app,true)){
                        var completed=app.Page57(page,129);
                        Application.DoEvents();app.Refresh();Application.DoEvents();
                        Action<string> snap=name=>{
                            using(var image=new Bitmap(920,625)){
                                app.DrawToBitmap(image,app.ClientRectangle);
                                if(!String.IsNullOrEmpty(dir)&&Directory.Exists(dir))
                                    image.Save(Path.Combine(dir,name+".png"),System.Drawing.Imaging.ImageFormat.Png);
                            }
                        };
                        Action<Form> fit=view=>{
                            var active=view.Controls.OfType<Button>().Where(b=>b.Visible).ToArray();
                            check(active.All(b=>view.ClientRectangle.Contains(b.Bounds)&&!active.Any(c=>b!=c&&b.Bounds.IntersectsWith(c.Bounds))),"Panel sin superposición de botones");
                        };
                        fit(page);
                        var buttons=page.Controls.OfType<Button>().Where(b=>b.Visible).ToArray();
                        check(buttons.Length==12&&buttons.Select(b=>b.AccessibleName).Distinct().Count()==12,"Un lanzador, seis controles y cuatro accesos editables únicos");
                        check(buttons.Any(b=>b.Text=="Teclado y mouse")&&buttons.Any(b=>b.Text=="Mando")==pads,"Controles según módulos");
                        check(buttons.Any(b=>b.Text=="Iluminación")==modules.Contains("lighting")&&buttons.Any(b=>b.Text=="Conectar móvil")==modules.Contains("mobile"),"Sin accesos a componentes ausentes");
                        check(page.ActiveControl!=null&&page.ActiveControl.AccessibleName.StartsWith(installed?"Abrir Inicio Luma":"Añadir Playnite"),"Acción principal según disponibilidad de Playnite");
                        snap(pads?"inicio153":modules=="playnite"?"panel154-personalizado":installed?"inicio153-movil":"inicio153-vacio");
                        app.DispatchPad153(page,Keys.Down);
                        check(page.ActiveControl.Top==201,"Bajar a los controles del equipo");
                        app.DispatchPad153(page,Keys.BrowserForward);
                        check(page.ActiveControl.Top==454,"RT pasa a los accesos");
                        app.DispatchPad153(page,Keys.BrowserBack);
                        app.DispatchPad153(page,Keys.Up);
                        check(page.ActiveControl.Text=="Inicio Luma","Subir a Inicio Luma");
                        if(!installed)check(buttons.Any(b=>b.AccessibleName=="Descargas")&&!buttons.Any(b=>b.AccessibleName=="Mandos")&&app.pins129[1]==12,"Sustitución temporal de módulos ausentes");
                        var edit=buttons.Single(b=>b.Text=="Editar");
                        edit.PerformClick();Application.DoEvents();
                        check(page.ActiveControl.AccessibleName.StartsWith("Cambiar acceso"),"Al editar se selecciona el primer acceso");
                        var selected=(Button)page.ActiveControl;
                        var before=selected.AccessibleName;
                        selected.PerformClick();Application.DoEvents();
                        var choice=app.Front57.View;
                        check(choice!=page&&app.layers57.Count==2,"Selector integrado en el panel");
                        fit(choice);
                        if(pads)snap("panel154-elegir");
                        check(app.Back57(),"Cancelar el selector");
                        Application.DoEvents();
                        check(selected.AccessibleName==before&&page.ActiveControl==selected,"Volver mantiene el acceso y el foco");
                        selected.PerformClick();Application.DoEvents();
                        choice=app.Front57.View;
                        var option=choice.Controls.OfType<Button>().First(b=>b.Text!="Cancelar");
                        var choiceName=option.Text;
                        option.PerformClick();Application.DoEvents();
                        app.DispatchPad153(page,Keys.Escape);Application.DoEvents();
                        check(app.Front57.View==page&&page.ActiveControl==edit,"B termina la edición sin cerrar el panel");
                        check(selected.AccessibleName==choiceName&&app.pins129.SequenceEqual(initial),"Editar en modo de prueba sin guardar en el equipo");
                        selected.Focus();app.Guide116();Application.DoEvents();
                        check(app.layers57.Count==2&&app.Current57==GuideTab116,"Una sección integrada conserva el panel");
                        app.DispatchPad153(app.Front57.View,Keys.Escape);Application.DoEvents();
                        check(app.Front57.View==page&&page.ActiveControl==selected,"B vuelve al control original de la sección");
                        check(app.Back57()&&completed.IsCompleted&&app.Front57==null,"Volver cierra el panel");
                    }
                }
                app.edition110=new Edition110("desktop","lighting,controllers,playnite,mobile");
                app.pins129=new[]{16,17,1,3};app.HomeScreen129();Application.DoEvents();
                var lights=app.Front57.View.Controls.OfType<Button>().Single(b=>b.Text=="Iluminación");
                lights.Focus();lights.PerformClick();Application.DoEvents();
                check(app.Front57==null&&app.Current57==0,"Iluminación dispone de toda la pantalla");
                app.DispatchPad153(null,Keys.Escape);Application.DoEvents();
                check(app.Visible&&app.Current57==129&&app.Front57.View.ActiveControl.Text=="Iluminación","B desde iluminación restaura el panel y el foco");
                app.Guide116();Application.DoEvents();
                app.HomeScreen129();Application.DoEvents();
                check(app.Current57==129&&app.layers57.Count==1,"El botón Panel vuelve a la instancia existente");
                var root=(StartPage129)app.Front57.View;
                root.GoTo129(()=>check(app.Start57(ModuleTab116)&&app.Front57==null,"Espacio libre para cargar un módulo"));
                using(var module=new StudioForm117()){
                    var task=app.Page57(module,ModuleTab116);Application.DoEvents();
                    app.DispatchPad153(module,Keys.Escape);Application.DoEvents();
                    check(task.IsCompleted&&app.Current57==129&&app.layers57.Count==1,"B desde un módulo vuelve directamente al panel");
                }
                check(app.Home57()&&app.layers57.Count==0,"Cambiar de sección limpia las capas");
            }
        }finally{Studio117.Measure=measure;large129=previous;}
    }
}
