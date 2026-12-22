using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

partial class Luz {
    internal static void CheckHome153(Action<bool,string> check){
        var old=new Shortcut{source="Steam",last="2025-11-01"};
        var fresh=new Shortcut{game=new ConsoleLibrary80.Entry(),last="2025-12-01"};
        var favorite=new Shortcut{source="Epic",favorite=true};
        var other=new Shortcut{source="Steam",name="Demo"};
        var busy=new Shortcut{source="Steam",last="2026-01-01",downloading=true};
        var missing=new Shortcut{source="Steam",last="2026-01-02",installed=false};
        var utility=new Shortcut{source="Aplicaciones",name="Steam"};
        check(Recent129(new[]{old,missing,utility,fresh,favorite,busy}).SequenceEqual(new[]{fresh,old}),"Recientes ordenados y jugables");
        check(Recent129(new[]{other,busy,utility,favorite}).SequenceEqual(new[]{favorite,other}),"Biblioteca sin historial prioriza favoritos instalados");
        check(Recent129(new[]{missing,busy,utility}).Length==0,"Sin juegos disponibles, mostrar la biblioteca");
        check(Pins129("16,17,18,3").SequenceEqual(new[]{16,17,18,3}),"Accesos guardados a descargas, momentos y partidas");

        string dir=Environment.GetEnvironmentVariable("LUMA_REVIEW110");
        bool previous=large129;
        var measure=Studio117.Measure;
        try{
            Studio117.Measure=(text,r,m)=>{
                if(m.Width>r.Width||m.Height>r.Height)throw new Exception("Inicio recortado "+text);
            };
            using(var app=new Luz(new Size(920,625))){
                check(app.start129,"Inicio es la portada predeterminada");
                app.FormBorderStyle=FormBorderStyle.None;app.ClientSize=new Size(920,625);
                app.StartPosition=FormStartPosition.Manual;app.Location=new Point(-12000,-12000);
                app.standalone57=false;app.ShowInTaskbar=false;app.Show();
                foreach(string modules in new[]{"controllers,playnite,mobile,lighting","mobile,playnite",""}){
                    bool pads=modules.Contains("controllers"),installed=modules.Contains("playnite");
                    large129=!pads;
                    app.edition110=new Edition110("desktop",modules);
                    if(!installed)app.pins129=new[]{11,12,13,14};
                    using(var page=new StartPage129(app,true)){
                        var completed=app.Page57(page,129);
                        Application.DoEvents();app.Refresh();Application.DoEvents();
                        var buttons=page.Controls.OfType<Button>().Where(b=>b.Visible).ToArray();
                        check(buttons.All(b=>page.ClientRectangle.Contains(b.Bounds)&&!buttons.Any(c=>b!=c&&b.Bounds.IntersectsWith(c.Bounds))),"Inicio sin superposición de botones");
                        check(buttons.Any(b=>b.Text=="Preparar partida")&&buttons.Any(b=>b.Text=="Sala de jugadores")==pads,"Preparación y sala según módulos");
                        check(page.ActiveControl!=null&&page.ActiveControl.AccessibleName.StartsWith(installed?"Abrir Inicio Luma":"Añadir Playnite"),"Acción principal según disponibilidad de Playnite");
                        if(installed){
                            app.DispatchPad153(page,Keys.Down);
                            check(page.ActiveControl.AccessibleName=="Jugar a Horizonte de cristal","Bajar de Playnite al juego");
                            app.DispatchPad153(page,Keys.BrowserForward);
                            check(page.ActiveControl.AccessibleName=="Jugar a El regreso al valle de las estrellas","Gatillo cambia el juego");
                            if(pads){
                                app.DispatchPad153(page,Keys.BrowserBack);
                                app.DispatchPad153(page,Keys.Up);
                                check(page.ActiveControl.Text=="Inicio Luma","Subir del juego a Playnite");
                            }
                        }else{
                            check(buttons.Any(b=>b.AccessibleName=="Abrir biblioteca")&&!buttons.Any(b=>b.AccessibleName=="Juego siguiente"),"Biblioteca vacía sin navegación inactiva");
                            check(buttons.Any(b=>b.AccessibleName=="Descargas")&&!buttons.Any(b=>b.AccessibleName=="Mandos")&&app.pins129[1]==12,"Sustitución temporal de módulos ausentes");
                        }
                        using(var image=new Bitmap(920,625)){
                            app.DrawToBitmap(image,app.ClientRectangle);
                            if(!String.IsNullOrEmpty(dir)&&Directory.Exists(dir))
                                image.Save(Path.Combine(dir,pads?"inicio153.png":installed?"inicio153-movil.png":"inicio153-vacio.png"),System.Drawing.Imaging.ImageFormat.Png);
                        }
                        check(app.Back57()&&completed.IsCompleted&&app.Front57==null,"Volver cierra la portada");
                    }
                }
            }
        }finally{Studio117.Measure=measure;large129=previous;}
    }
}
