using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

partial class Luz {
    internal static void CheckPanels154(Action<bool,string> check){
        check(PanelArg154(new[]{"--menu-luma"})=="Menu"&&PanelArg154(new[]{"--rapido-luma"})=="Quick"&&
            PanelArg154(new[]{"--bandeja"})==null,"Aperturas del lateral sin ventana duplicada");
        using(var app=new Luz(new Size(920,625)))Sheet154.Verify(app,check);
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
                m.Navigate(Keys.Up);check(m.entries[m.selected].id=="panel","Rebobinar el foco al subir");
                m.Navigate(Keys.Up);m.Navigate(Keys.Enter);m.Inspect(check,"more");
                check(m.page=="more","Abre Más en Playnite");
                var deep=m.entries.Select(x=>x.id).ToArray();
                m.Navigate(Keys.Escape);check(m.page==""&&m.entries[m.selected].id=="more","Recuperar el foco en Más");
                check(!routes154.Except(deep.Concat(m.entries.Select(x=>x.id))).Any(),"Todas las rutas de Playnite tienen acceso");
                m.inGame=true;m.Populate("");
                check(m.entries.Count==6&&m.entries[0].id=="resume"&&!m.entries.Any(x=>x.id=="Store"),"Durante una partida ocultar rutas no disponibles");
                m.Navigate(Keys.PageDown);m.Inspect(check,"quick");
                check(m.RightSide&&m.entries[0].id=="level","RB lleva al volumen");
                m.Navigate(Keys.Down);
                bool clicked=false;
                m.entries[m.selected].run=()=>clicked=true;
                m.Navigate(Keys.Left);m.Navigate(Keys.Right);
                check(!clicked&&m.entries[m.selected].id=="mic","Las flechas nunca encienden el micro");
                m.Navigate(Keys.Enter);check(clicked,"Activación del micrófono solo con confirmación");
                foreach(string side in new[]{"audio","lights","pad"}){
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
