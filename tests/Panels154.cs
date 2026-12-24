using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

partial class Luz {
    internal static void CheckPanels154(Action<bool,string> check){
        check(PanelArg154(new[]{"--menu-luma"})=="Menu"&&PanelArg154(new[]{"--rapido-luma"})=="Quick"&&
            PanelArg154(new[]{"--bandeja"})==null,"Aperturas del lateral sin ventana duplicada");
        check(Center155(new Rectangle(0,0,1920,1080),625)==new Rectangle(500,227,920,625),"Contenido centrado a 1080p");
        check(Center155(new Rectangle(-1280,0,1280,720),900)==new Rectangle(-1100,4,920,712),"Segundo monitor más pequeño");
        check(Curtain156.Fit156(new Rectangle(-1920,0,1920,1080),new Rectangle(-1920,0,0,1080))==new Rectangle(0,0,1920,1080),"Capa sobre el monitor original");
        check(Curtain156.Fit156(new Rectangle(0,0,1280,720),new Rectangle(10,20,810,620))==new Rectangle(10,20,800,600),"Ventana conserva escala, proporción y posición");
        check(Curtain156.Fit156(new Rectangle(0,0,1280,720),new Rectangle(-860,25,-50,650)).IsEmpty,"No proyectar una ventana de otra pantalla");
        var ids=Assign155(InitialApps155(),0,"xbox");
        check(ids[0]=="xbox"&&ids[3]=="discord"&&ids.Distinct().Count()==4,"Intercambiar sin duplicar");
        check(Assign155(ids,1,"cmd /c")==null&&ReadApps155("a,a,b,c").SequenceEqual(InitialApps155()),"Rechazar órdenes y repetidos");
        using(var app=new Luz(new Size(920,625))){
            int n=0;
            foreach(string id in InitialApps155())app.catalog155.Add(new Shortcut{id=id,name=new[]{"Discord","Steam","Spotify","Xbox"}[n++],source="Aplicaciones",target=id});
            Sheet154.Verify(app,check);
            for(int i=1;i<12;i++)app.catalog155.Add(new Shortcut{id="demo"+i,name="Aplicación "+i,source="Aplicaciones",target="demo"+i});
            app.standalone57=false;app.StartPosition=FormStartPosition.Manual;
            app.Location=new Point(-12000,-12000);app.FormBorderStyle=FormBorderStyle.None;
            app.ShowInTaskbar=false;app.Show();
            using(var view=new AppsPage155(app,1,true)){
                var opened=app.Page57(view,155);Application.DoEvents();
                check(view.Controls.OfType<Button>().Count(x=>x.Visible)==19,"Cuatro posiciones y doce aplicaciones por página");
                check(view.Controls.OfType<Button>().All(x=>view.ClientRectangle.Contains(x.Bounds)),"Los botones de aplicaciones no se recortan");
                using(var img=new Bitmap(920,625)){
                    app.DrawToBitmap(img,app.ClientRectangle);
                    string path=Environment.GetEnvironmentVariable("LUMA_REVIEW110");
                    if(!String.IsNullOrEmpty(path))img.Save(Path.Combine(path,"editar-apps155.png"),System.Drawing.Imaging.ImageFormat.Png);
                }
                app.DispatchPad153(view,Keys.BrowserForward);
                check(view.Controls.OfType<Button>().Count(x=>x.Visible)==10,"Paginación sin celdas de relleno");
                app.DispatchPad153(view,Keys.BrowserBack);
                app.DispatchPad153(view,Keys.Escape);
                check(opened.IsCompleted,"B cierra el selector de aplicaciones");
            }
        }
    }
    sealed partial class Sheet154 {
        internal static void Verify(Luz host,Action<bool,string> check){
            var f=new Feed154();var pad=new LivePad62{session81=2,menu152=512};
            check(f.Sample(pad,0)==Keys.None,"Home + RB espera a soltar");
            pad.menu152=0;f.Sample(pad,100);pad.accept152=1;
            check(f.Sample(pad,130)==Keys.Enter&&f.Sample(pad,180)==Keys.None,"Pulsación corta entre dos lecturas");
            pad.menu152=32;pad.press152=32;pad.sequence152=1;
            check(f.Sample(pad,230)==Keys.Down&&f.Sample(pad,250)==Keys.None&&f.Sample(pad,620)==Keys.Down,"Repetición de cruceta");
            pad.session81=3;check(f.Sample(pad,680)==Keys.None,"No aceptar acciones de un mando reconectado hasta soltar");
            pad.menu152=0;f.Sample(pad,720);pad.press152=2;pad.sequence152++;
            check(f.Sample(pad,770)==Keys.Escape,"Volver aunque se haya soltado B entre lecturas");
            using(var m=new Sheet154(host,new Destination154(IntPtr.Zero),true)){
                m.Inspect(check,"menu");
                check(m.entries[0].id=="Home","Inicio abre el menú de juego");
                m.Navigate(Keys.Right);check(!m.ending,"Derecha no lanza juegos ni abre otra aplicación");
                m.Navigate(Keys.Up);check(m.entries[m.selected].id=="system","Rebobinar el foco al subir");
                m.Navigate(Keys.Enter);m.Inspect(check,"system");m.Navigate(Keys.Down);m.Navigate(Keys.Enter);
                check(m.page=="sleep"&&m.entries[m.selected].id=="cancel","Confirmación segura");m.Inspect(check,"sleep");
                m.Navigate(Keys.Escape);m.Navigate(Keys.Escape);m.Navigate(Keys.Up);m.Navigate(Keys.Up);m.Navigate(Keys.Enter);m.Inspect(check,"more");
                check(m.page=="more","Abre Más en la biblioteca");
                var deep=m.entries.Select(x=>x.id).ToArray();
                m.Navigate(Keys.Escape);check(m.page==""&&m.entries[m.selected].id=="more","Recuperar el foco en Más");
                check(!routes154.Select(LibraryRoute160).Where(x=>x!="Classic").Except(deep.Concat(m.entries.Select(x=>x.id))).Any(),"Todas las rutas del lanzador tienen acceso");
                m.inGame=true;m.Populate("");
                check(m.entries.Count==6&&m.entries[0].id=="resume"&&!m.entries.Any(x=>x.id=="Store"),"Durante una partida ocultar rutas no disponibles");
                m.CheckMatch156(check);
                m.inGame=false;m.Switch(false);m.Populate("");
                m.Navigate(Keys.PageDown);m.Inspect(check,"quick");
                check(m.RightSide&&m.entries[0].id=="level","RB lleva al volumen");
                m.Navigate(Keys.Up);check(m.systemFocus159,"Acceso a conectividad desde volumen");
                m.Navigate(Keys.Up);m.Navigate(Keys.Right);check(m.appFocus&&m.appSlot==1,"Fila de aplicaciones con el mando");
                m.Navigate(Keys.Down);m.Navigate(Keys.Down);check(!m.appFocus&&!m.systemFocus159&&m.selected==0,"De los accesos al volumen");
                m.Navigate(Keys.Down);
                bool clicked=false;
                m.entries[m.selected].run=()=>clicked=true;
                m.Navigate(Keys.Left);m.Navigate(Keys.Right);
                check(!clicked&&m.entries[m.selected].id=="mic","Las flechas nunca encienden el micro");
                m.Navigate(Keys.Enter);check(clicked,"Activación del micrófono solo con confirmación");
                foreach(string side in new[]{"audio","lights","pad","hud"}){
                    m.Choose(m.entries.FindIndex(x=>x.id==side));
                    m.Navigate(Keys.Enter);m.Inspect(check,side);
                    check(m.page==side,"Abrir "+side);
                    m.Navigate(Keys.Escape);
                    check(m.page==""&&m.entries[m.selected].id==side,"B devuelve a "+side);
                }
                m.Navigate(Keys.PageUp);m.Navigate(Keys.Escape);
                check(!m.RightSide&&m.ending&&m.restore,"LB y B devuelven al juego");
            }
        }
        void Inspect(Action<bool,string> check,string file){
            string dir=Environment.GetEnvironmentVariable("LUMA_REVIEW110");
            check(First+Pitch*entries.Count<=753&&entries.Select(x=>x.id).Distinct().Count()==entries.Count,"Sin filas cortadas o duplicadas "+file);
            foreach(int h in new[]{720,1080,1440,2160}){
                int w=(int)(h*.507);ClientSize=MinimumSize=MaximumSize=new Size(w,h);
                for(int i=0;i<entries.Count;i++)
                    check(RowAt(HitPoint(new Point(w/2,(int)((First+Pitch*(i+.5f))*h/H))))==i,"Foco y puntero "+file+" a "+h);
                using(var image=new Bitmap(w,h))
                using(var g=Graphics.FromImage(image)){
                    DrawPanel(g,w,h,true);
                    if(!String.IsNullOrEmpty(dir)&&h==1080){
                        Directory.CreateDirectory(dir);
                        image.Save(Path.Combine(dir,"lateral-"+file+".png"),System.Drawing.Imaging.ImageFormat.Png);
                    }
                }
            }
        }
    }
}
