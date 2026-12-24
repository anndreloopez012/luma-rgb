using System;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Drawing.Imaging;

partial class Luz{
    [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="PrintWindow")]
    static extern bool Capture59(IntPtr window,IntPtr dc,uint flags);
    public static void Review57(string folder){
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        string dir=Path.Combine(folder,"private-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir,"phones-192.168.10.10.json"),"[{\"Name\":\"Teléfono de prueba\",\"Id\":\"demo\",\"Rgb\":true,\"Media\":true,\"Access\":255,\"End\":900000000000000000}]");
        using(var app=new Luz(new Size(920,625)))
        using(var server=new HubServer(System.Net.IPAddress.Parse("192.168.10.10"),dir,null,null)){
            app.Icon=SystemIcons.Application;
            app.hub=server;
            app.report=Json4(new {cpu=37,gpu=86,ram=12.4,ramMax=32,vram=6.2,vramMax=12,watts=149,fan=61,fps=124,low=87,gpuTemp=66,down=5.8,up=1.4,pad="Mando conectado",history=Enumerable.Range(1,8).Select(i=>"Sesión "+i+"    ·    38 min    ·    124 FPS").ToArray()});
            app.Update42();
            app.AddApp("El regreso al valle de las estrellas","Steam","qa-a","three");
            app.AddApp("Neon Horizon","Epic","qa-b","four");
            app.FormBorderStyle=FormBorderStyle.None;app.ClientSize=new Size(920,625);
            app.standalone57=false;
            app.StartPosition=FormStartPosition.Manual;app.Location=new Point(-2100,5);app.ShowInTaskbar=false;
            app.Show();
            Action<string> snap=name=>{
                Application.DoEvents();app.Refresh();Application.DoEvents();
                Console.WriteLine(name+" : "+app.Current57+" depth "+app.layers57.Count);
                if(app.Front57!=null&&(!app.Front57.View.Visible||app.Front57.View.TopLevel))throw new Exception(name);
                Capture55(app,Path.Combine(folder,name));
            };
            Action<int> click=x=>{
                app.Refresh();app.OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,x,29,0));Application.DoEvents();
            };
            Action<int> expect=i=>{if(app.Current57!=i)throw new Exception("Navigation "+i);};
            app.Devices51();expect(5);snap("inside0");
            app.Hide();app.Devices51();expect(5);snap("reopen");
            var menu=app.peripherals51.Controls[0];
            var buttons=menu.Controls.OfType<Button>().ToArray();
            for(int i=1;i<6;i++){
                buttons[i].PerformClick();Application.DoEvents();
                if(i==5)for(int wait=0;wait<30;wait++){Application.DoEvents();System.Threading.Thread.Sleep(55);}
                snap("inside"+i);
                if(i==4){
                    Func<Control,System.Collections.Generic.IEnumerable<Control>> walk=null;
                    walk=c=>c.Controls.Cast<Control>().SelectMany(child=>new[]{child}.Concat(walk(child)));
                    foreach(string tab in new[]{"Teclado","Num y más","F directas","Ratón"}){
                        walk(app.peripherals51).OfType<Button>().First(b=>b.Visible&&b.Text==tab).PerformClick();
                        Application.DoEvents();snap("controls58-"+tab.Split(' ')[0]);
                    }
                }
            }
            app.Navigate57(4);expect(4);snap("tools58");
            app.Navigate57(0);expect(0);snap("lights153");click(420);expect(MenuTab115);snap("menu153");app.Back57();app.Navigate57(4);
            app.ShowHealth80();expect(4);snap("diagnostico80");
            app.Prepare152();expect(4);snap("individual152");app.preflight152=1;snap("cooperativo152");app.preflight152=2;snap("stream152");
            app.Maintenance80();expect(4);snap("taller80");
            app.Tour80();expect(4);snap("inicio80");
            app.Navigate57(4);
            app.desktopTab=3;app.nextLibrary80=DateTime.MaxValue;
            app.library[0].seconds=7350;app.library[0].favorite=true;app.library[0].total=64;app.library[0].unlocked=8;
            app.library[1].installed=false;snap("biblioteca80");app.Navigate57(4);
            click(300);expect(129);app.Front57.View.Controls.OfType<Button>().Single(b=>b.Text=="Deck").PerformClick();Application.DoEvents();expect(2);snap("edit57");
            var deck=app.Front57.View;
            if(app.layers57.Count!=2||!(app.layers57[0].View is StartPage129))throw new Exception("Panel debe seguir detrás del editor");
            var entry=LocalDeck60(Path.Combine(dir,"pc.json"));
            var hist=new History60(Path.Combine(dir,"draft-test.json"),entry);
            entry.panels[0].keys[0].title="Uno";hist.Push(entry);
            entry.panels[0].keys[0].title="Dos";hist.Push(entry);hist.Store();
            if(Decode60(File.ReadAllText(hist.path)).panels[0].keys[0].title!="Dos"||hist.Step(false).panels[0].keys[0].title!="Uno")throw new Exception("Draft recovery");
            hist.SaveConflict();hist.Step(true);hist.SaveConflict();
            if(Directory.GetFiles(dir,"Conflicto-*.json").Length!=2||hist.Redo||!hist.Undo)throw new Exception("Conflict copies");
            deck.Controls.OfType<Button>().First(b=>b.Text=="Organizar").PerformClick();snap("manage60");app.Back57();Application.DoEvents();
            int pn,pg;
            var copy60=ImportDeck60(Export60(entry),entry,0,out pn,out pg);
            var newPad=HubServer.DefaultPad("Viajes");copy60.panels.Add(newPad);
            copy60.panels[0].keys[0].folder="Viajes";ChangePanel60(copy60,newPad,"Juegos",false);
            if(copy60.panels[0].keys[0].folder!="Juegos")throw new Exception("Links");
            try{ChangePanel60(copy60,newPad,"",true);throw new Exception("Orphan");}catch(InvalidDataException){}
            EditPage60(newPad,0,1,"Otra");if(newPad.keys.Count!=24||Pages60(newPad)!=2)throw new Exception("Duplicate");
            EditPage60(newPad,0,2,"");if(Pages60(newPad)!=1||PageLabel60(newPad,0)!="Otra")throw new Exception("Delete");
            var sofaTask=app.SofaView60(LocalDeck60(Path.Combine(dir,"pc.json")));
            snap("sofa60");((Sofa60)app.Front57.View).Go(Keys.Right);snap("sofa60-focus");
            app.Back57();Application.DoEvents();if(app.Front57.View!=deck)throw new Exception("Volver al editor");

            deck.Controls.OfType<Button>().First(b=>b.Text=="Icono de la acción").PerformClick();
            snap("select57");
            if(app.layers57.Count!=3)throw new Exception("picker");
            app.Back57();expect(2);
            var grid57=deck.Controls.OfType<Panel>().First(c=>c.Controls.Count>=12);
            deck.Controls.OfType<Button>().First(b=>b.Text=="Widgets").PerformClick();
            var gallery=app.Front57.View;
            foreach(var group in categories57){
                gallery.Controls.OfType<Button>().First(b=>b.Text==group[0]).PerformClick();
                for(int frame=0;frame<12;frame++){Application.DoEvents();System.Threading.Thread.Sleep(28);}
                snap("group57-"+Array.IndexOf(categories57,group));
            }
            gallery.Controls.OfType<Panel>().First().Controls.OfType<Button>().First().PerformClick();
            expect(2);
            deck.Controls.OfType<Button>().First(b=>b.Text=="Deshacer").PerformClick();
            var selector=deck.Controls.OfType<ComboBox>().First(c=>c.Name=="Widget57");
            foreach(int pos in new[]{0,1,2}){
                ((Button)grid57.Controls[pos]).PerformClick();
                selector.SelectedIndex=new[]{1,7,5}[pos];
                deck.Controls.OfType<Button>().First(b=>b.Text=="Asignar").PerformClick();
            }
            snap("widgets57");
            deck.Controls.OfType<Button>().First(b=>b.Text=="Favoritos").PerformClick();snap("fav57");
            deck.Controls.OfType<Button>().First(b=>b.Text.StartsWith("Tecla ")).PerformClick();
            deck.Controls.OfType<Button>().First(b=>b.Text=="Secuencia").PerformClick();snap("seq57");
            if(app.layers57.Count!=3)throw new Exception("sequence");
            app.Front57.View.Controls.OfType<Button>().First(b=>b.Text=="Aplicar").PerformClick();
            expect(2); // discard prompt is not part of this fixture
            deck.Controls.OfType<Button>().First(b=>b.Text=="Guardar en el móvil").PerformClick();
            var saved57=server.ReadLayout("demo").panels[0].keys;
            if(saved57[0].metric!="cpu"||saved57[1].metric!="gpuTemp"||saved57[2].metric!="fps"||saved57[0].id!="mic")throw new Exception("Widget roundtrip");
            ((Button)grid57.Controls[0]).PerformClick();
            deck.Controls.OfType<Button>().First(b=>b.Text.StartsWith("Tamaño")).PerformClick();
            var sizes58=app.Front57.View.Controls.OfType<Button>();
            sizes58.First(b=>b.AccessibleName=="2 × 2").PerformClick();snap("size58");
            sizes58.First(b=>b.Text=="Vista previa").PerformClick();snap("draft58");
            deck.Controls.OfType<Button>().First(b=>b.Text=="Asignar").PerformClick();
            deck.Controls.OfType<Button>().First(b=>b.Text=="Guardar en el móvil").PerformClick();
            var stored=server.ReadLayout("demo").panels[0];
            if(stored.keys.Count!=15||stored.keys[0].wide!=2||stored.keys[0].tall!=2||stored.keys[12].metric!="gpuTemp")throw new Exception("Resize");
            snap("layout58");
            Func<int,Button> cell59=i=>grid57.Controls.OfType<Button>().First(b=>b.Tag is int&&(int)b.Tag==i);
            Action<Button,int,int,int> mouse59=(b,m,x,y)=>SendMessage(b.Handle,m,(IntPtr)(m==514?0:1),(IntPtr)((x&65535)|((y&65535)<<16)));
            Action<int,int,int,int,int,string> drag59=(at,x,y,dx,dy,name)=>{
                var b=cell59(at);
                mouse59(b,513,x,y);
                mouse59(b,512,x+dx,y+dy);
                var overlay=grid57.Controls["Direct59"];
                if(overlay==null||!overlay.Visible)throw new Exception("Missing live layout "+name);
                if(name!=""){
                    if(grid57.Controls.GetChildIndex(overlay)!=0)throw new Exception("Overlay obscured");
                    Application.DoEvents();app.Refresh();Application.DoEvents();
                    using(var image=new Bitmap(app.Width,app.Height))
                    using(var graphics=Graphics.FromImage(image)){
                        var dc=graphics.GetHdc();
                        try{if(!Capture59(app.Handle,dc,2))throw new Exception("PrintWindow");}
                        finally{graphics.ReleaseHdc(dc);}
                        image.Save(Path.Combine(folder,name+"-native.png"),ImageFormat.Png);
                    }
                    using(var tile=new Bitmap(overlay.Width,overlay.Height)){
                        overlay.DrawToBitmap(tile,overlay.ClientRectangle);
                        tile.Save(Path.Combine(folder,name+"-surface.png"),ImageFormat.Png);
                    }
                }
                mouse59(b,514,x+dx,y+dy);
                Application.DoEvents();
                if(grid57.Controls["Direct59"]!=null)throw new Exception("Overlay retained");
            };
            Action undo59=()=>deck.Controls.OfType<Button>().First(b=>b.Text=="Deshacer"&&b.Visible).PerformClick();
            int stepX=cell59(2).Width+8,stepY=cell59(2).Height+8;
            for(int i=0;i<4;i++){
                bool left=i%2==0,top=i<2;
                drag59(0,left?8:cell59(0).Width-8,top?8:cell59(0).Height-8,left?stepX:-stepX,top?stepY:-stepY,i==0?"corner59":"");
                if(cell59((left?1:0)+(top?3:0)).Text!="CPU")throw new Exception("Opposite anchor "+i);
                undo59();
            }
            drag59(0,51,50,stepX,stepY,"motion59");
            if(cell59(4).Text!="CPU")throw new Exception("Move failed");
            undo59();
            if(cell59(0).Text!="CPU")throw new Exception("Undo");
            mouse59(cell59(0),513,10,10);mouse59(cell59(0),512,stepX,stepY);cell59(0).Capture=false;
            if(grid57.Controls["Direct59"]!=null||cell59(0).Text!="CPU")throw new Exception("Cancel");
            drag59(0,cell59(0).Width-7,cell59(0).Height-7,stepX,stepY,"expand59");
            deck.Controls.OfType<Button>().First(b=>b.Text=="Guardar en el móvil").PerformClick();
            stored=server.ReadLayout("demo").panels[0];
            if(stored.keys[0].wide!=3||stored.keys[0].tall!=3||stored.keys[0].id!="mic"||stored.keys.Count(k=>k!=null)!=12)throw new Exception("Resize persistence");
            Console.WriteLine("Corner drag, body, cancel, undo and saved reflow OK");
            app.Devices51();expect(5);app.Navigate57(1);expect(1);
            app.ShowHub();expect(7);snap("pair57");
            app.ConfigurePhone(server.Devices[0]);snap("permissions57");
            app.Back57();expect(7);app.Back57();expect(1);
            app.OpenPanel();snap("panel57");expect(6);
            app.Navigate57(0);expect(0);app.OpenModel();snap("model57");expect(8);
            var host=(System.Windows.Forms.Integration.ElementHost)app.Front57.View.Controls[0];
            var box=(System.Windows.Controls.Viewbox)host.Child;
            box.UpdateLayout();
            double factor=904/box.ActualWidth;
            var pic=new System.Windows.Media.Imaging.RenderTargetBitmap(904,585,96*factor,96*factor,System.Windows.Media.PixelFormats.Pbgra32);
            pic.Render(box);
            var enc=new System.Windows.Media.Imaging.PngBitmapEncoder();
            enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(pic));
            using(var stream=File.Create(Path.Combine(folder,"host57.png")))enc.Save(stream);
            app.Back57();expect(0);
            if(app.layers57.Count>0)throw new Exception("page leak");
            app.hub=null;app.Hide();
            Console.WriteLine("OK shell");
        }
    }
}
