using System;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Drawing.Imaging;

partial class Luz{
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
            click(684);expect(5);snap("inside0");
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
                    foreach(string tab in new[]{"Teclado","Num y más","F directa","Ratón"}){
                        walk(app.peripherals51).OfType<Button>().First(b=>b.Visible&&b.Text==tab).PerformClick();
                        Application.DoEvents();snap("controls58-"+tab.Split(' ')[0]);
                    }
                }
            }
            click(574);expect(4);snap("tools58");
            click(394);expect(2);snap("edit57");
            var deck=app.Front57.View;
            deck.Controls.OfType<Button>().First(b=>b.Text=="Icono de la acción").PerformClick();
            snap("select57");
            if(app.layers57.Count!=2)throw new Exception("picker");
            click(779);expect(2);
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
            if(app.layers57.Count!=2)throw new Exception("sequence");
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
            click(684);expect(5);click(293);expect(1);
            app.ShowHub();expect(7);snap("pair57");
            app.ConfigurePhone(server.Devices[0]);snap("permissions57");
            click(779);expect(7);click(779);expect(1);
            app.OpenPanel();snap("panel57");expect(6);
            click(187);expect(0);app.OpenModel();snap("model57");expect(8);
            var host=(System.Windows.Forms.Integration.ElementHost)app.Front57.View.Controls[0];
            var box=(System.Windows.Controls.Viewbox)host.Child;
            box.UpdateLayout();
            double factor=904/box.ActualWidth;
            var pic=new System.Windows.Media.Imaging.RenderTargetBitmap(904,585,96*factor,96*factor,System.Windows.Media.PixelFormats.Pbgra32);
            pic.Render(box);
            var enc=new System.Windows.Media.Imaging.PngBitmapEncoder();
            enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(pic));
            using(var stream=File.Create(Path.Combine(folder,"host57.png")))enc.Save(stream);
            click(779);expect(0);
            if(app.layers57.Count>0)throw new Exception("page leak");
            app.hub=null;app.Hide();
            Console.WriteLine("OK shell");
        }
    }
}
