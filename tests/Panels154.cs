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
                m.TestAudio183(check);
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
        internal void TestAudio183(Action<bool,string> check){
            var store=new AudioProfiles113.Store{saved=Enumerable.Range(1,11).Select(i=>new AudioProfiles113.Scene{
                id=i.ToString("x32"),name="Mezcla de salón "+i,main="speakers",targets=new[]{"tv"}}).ToArray()};
            var outputs=new[]{
                new MirrorAudio113.Endpoint{Id="tv",Name="Televisor",Volume=22},
                new MirrorAudio113.Endpoint{Id="phones",Name="Auriculares (Aurora Pro)",Muted=true,Volume=42},
                new MirrorAudio113.Endpoint{Id="speakers",Name="Altavoces (Realtek Audio)",Default=true,Volume=61},
                new MirrorAudio113.Endpoint{Id="steam",Name="Steam Streaming Speakers",Volume=95}
            };
            audio183=new AudioProfiles113.View{outputs=outputs,profiles=AudioProfiles113.Choices(store,outputs),
                active="all",links=new[]{new Dsp115.Link("tv",10,20,false),new Dsp115.Link("phones",15,15,false)}};
            Choose(entries.FindIndex(x=>x.id=="audio"));Navigate(Keys.Enter);
            check(entries.Count(x=>x.output!=null)==3&&entries.All(x=>x.output!=outputs[3])&&
                entries.Single(x=>x.id=="audio.all").active,"Audio muestra cada salida física y Todas");
            check(entries.Single(x=>x.output==outputs[2]).sub=="Principal"&&entries.Single(x=>x.output==outputs[0]).sub=="Copia",
                "Distinguir salida principal y copia activa");
            Inspect(check,"mezcla183");
            Choose(entries.FindIndex(x=>x.output==outputs[0]));
            int delta=0;
            entries[selected].adjust=n=>delta=n;
            Navigate(Keys.Left);
            check(delta==-1&&entries[selected].output==outputs[0]&&page=="audio","El volumen no cambia el destino");
            entries[selected].adjust=n=>delta=n;
            Navigate(Keys.Right);
            check(delta==1&&entries[selected].output==outputs[0]&&page=="audio","Derecha conserva la salida y el panel");
            Navigate(Keys.Y);
            check(entries[selected].output==outputs[0]&&page=="audio","Silencio individual conserva el foco");
            var at=new PointF(audioX183+audioWidth183/2,First+selected*Pitch+(Pitch-7)/2+12);
            check(AudioHit183(at,selected)&&entries[selected].output==outputs[0],"La barra ajusta su propia salida");
            check(AudioHit183(new PointF(54,at.Y),selected)&&entries[selected].output==outputs[0],"El icono controla el silencio sin elegir la salida");
            bool chosen=false;
            entries[selected].run=()=>chosen=true;Navigate(Keys.Enter);
            check(chosen&&entries[selected].output==outputs[0],"A selecciona solo el dispositivo indicado");
            Choose(entries.FindIndex(x=>x.id=="audio.all"));chosen=false;
            entries[selected].run=()=>chosen=true;Navigate(Keys.Enter);
            check(chosen&&entries[selected].id=="audio.all","Confirmar Todas mantiene abiertas las salidas");
            Choose(entries.FindIndex(x=>x.id=="audioProfiles"));Navigate(Keys.Enter);
            check(page=="audioProfiles"&&entries.Any(x=>x.id=="audio.system"),"Seguir Windows disponible en Perfiles");
            Inspect(check,"audio-perfiles183");
            Choose(entries.FindIndex(x=>x.id=="moreProfiles"));Navigate(Keys.Enter);
            check(entries[0].title==store.saved[5].name,"Avanzar a los perfiles restantes");
            Navigate(Keys.Escape);
            check(page=="audio"&&entries[selected].id=="audioProfiles","B regresa a la selección de salidas");
            var extra=Enumerable.Range(0,6).Select(i=>new MirrorAudio113.Endpoint{Id="headset"+i,
                Name="Auriculares (Dispositivo de alta fidelidad)",Volume=i==2?-1:i*20}).ToArray();
            audio183.outputs=outputs.Concat(extra).ToArray();audio183.profiles=AudioProfiles113.Choices(store,audio183.outputs);
            audio183.active="system";
            Populate("");Inspect(check,"audio-varios183");
            var ids=entries.Where(e=>e.output!=null).Select(e=>e.output.Id).ToList();
            for(int p=0;p<2;p++){
                Choose(entries.FindIndex(x=>x.id=="moreOutputs"));Navigate(Keys.Enter);
                ids.AddRange(entries.Where(e=>e.output!=null).Select(e=>e.output.Id));
            }
            check(ids.Count==9&&ids.Distinct().Count()==9,"Paginación sin perder dispositivos homónimos");
            var removed=entries[0];
            audio183.outputs=audio183.outputs.Where(d=>d.Id!=removed.output.Id).ToArray();
            audio183.profiles=AudioProfiles113.Choices(store,audio183.outputs);
            Populate(removed.id);
            check(entries[selected].id=="audioFull"&&entries[selected].adjust==null,"Desconexión no ajusta otra salida");
            audio183.outputs=new[]{extra[2]};
            audio183.profiles=AudioProfiles113.Choices(store,audio183.outputs);Populate("");
            check(!entries.Any(x=>x.id=="audio.all")&&entries[0].output.Volume<0,"Sin opción Todas con una salida sin control de volumen");
            Navigate(Keys.Y);check(note.Length>0,"Control de volumen no disponible");
            audio183=null;Populate("");
            check(entries.Any(x=>x.id=="audioFull")&&entries.All(x=>x.output==null),"Sin dispositivo queda disponible el editor");
            Navigate(Keys.Escape);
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
