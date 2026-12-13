using System;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Drawing.Imaging;

partial class Luz{
    static void Capture55(Form f,string path){
        using(var image=new Bitmap(f.Width,f.Height)){
            f.DrawToBitmap(image,new Rectangle(0,0,image.Width,image.Height));
            image.Save(path+".png",ImageFormat.Png);
        }
    }
    public static void Review55(string folder){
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
            for(int i=0;i<45;i++)app.curves.Add(new[]{25+Math.Sin(i*.4)*8,70+Math.Cos(i*.59)*12});
            foreach(int id in new[]{0,1,2,3,4,5,6}){
                app.desktopTab=id==6?0:id==2||id==5?1:id;
                app.metricsPage=id==2?1:id==5?2:0;
                app.zone=id==6?1:-1;
                using(var image=new Bitmap(920,625))
                using(var canvas=Graphics.FromImage(image)){
                    app.OnPaint(new PaintEventArgs(canvas,app.ClientRectangle));
                    image.Save(Path.Combine(folder,"screen"+id+".png"),ImageFormat.Png);
                }
            }
            app.zone=-1;
            var phone=server.Devices.First();
            Action<string,Action> modal=(name,run)=>{
                using(var timer=new Timer{Interval=260}){
                    timer.Tick+=delegate{
                        var d=Application.OpenForms.Cast<Form>().LastOrDefault(v=>v!=app&&v.Visible);
                        if(d==null)return;
                        timer.Stop();
                        try{Capture55(d,Path.Combine(folder,name));}finally{d.DialogResult=DialogResult.Cancel;d.Close();}
                    };
                    timer.Start();run();
                }
            };
            modal("permissions",()=>app.ConfigurePhone(phone));
            modal("hub",app.ShowHub);
            modal("deck",app.EditDeck);
            var pad=HubServer.DefaultPad("home");
            var layout=new HubServer.Layout{panels=new List<HubServer.Pad>{pad},favorites=new List<string>()};
            modal("sequence",()=>EditSequence(app,pad.keys[0],new Dictionary<string,string>(HubServer.Commands),layout,pad).GetAwaiter().GetResult());
            modal("screen",()=>{using(var d=ConfirmScreen55("1920 × 1080 a 144 Hz"))d.ShowDialog();});
            using(var root=new Form{Font=new Font("Segoe UI",14,GraphicsUnit.Pixel)}){
                var pick=new ComboBox{Width=245};root.Controls.Add(pick);
                pick.Items.AddRange(new[]{"Micrófono","Luz de ambiente","Grabación de pantalla"});
                Picker52(root,pick);root.StartPosition=FormStartPosition.Manual;root.Location=new Point(-2100,-1200);root.Show();
                modal("filter",()=>root.Controls.OfType<Button>().First().PerformClick());root.Close();
            }
            var keys="Esc F1 F2 F3 F4 F5 F6 F7 F8 F9 F10 F11 F12 1 2 3 4 5 6 7 8 9 0 Tab Q W E R T Y U I O P Caps A S D F G H J K L Enter Z X C V B N M Space".Split(' ');
            modal("led",()=>app.Map51(new Motor.Accessory{Direct=true,Name="Teclado de prueba",Count=keys.Length,Key="demo",Labels=keys,Initial=new int[keys.Length]}));
            app.OpenPanel();Application.DoEvents();
            Capture55(app.pcPanel,Path.Combine(folder,"panel"));app.pcPanel.Close();
            app.hub=null;
            var ch=new Chassis(zones,i=>Color.MediumPurple,i=>{},(i,rgb)=>{});
            ch.WindowStartupLocation=System.Windows.WindowStartupLocation.Manual;ch.Left=-2300;ch.Show();ch.UpdateLayout();
            var pic=new System.Windows.Media.Imaging.RenderTargetBitmap(910,574,96,96,System.Windows.Media.PixelFormats.Pbgra32);
            pic.Render(ch);var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();
            encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(pic));
            using(var stream=File.Create(Path.Combine(folder,"model.png")))encoder.Save(stream);
            ch.Close();
        }
    }
}
