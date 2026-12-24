using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Forms.Integration;
using System.Windows.Threading;

partial class Luz {
    internal static void WorkspaceCheck116(){
        string dir=AppDomain.CurrentDomain.BaseDirectory;
        if(!File.Exists(Path.Combine(dir,"sample-116"))||!File.Exists(Path.Combine(dir,"Modules","Stream110.ps1")))throw new Exception("Stage fixture before testing");
        SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        using(var app=new Luz(new Size(920,625))){
            app.Icon=SystemIcons.Application;
            app.standalone57=false;
            app.FormBorderStyle=FormBorderStyle.None;app.ClientSize=new Size(920,625);
            app.StartPosition=FormStartPosition.Manual;app.Location=new Point(-4100,20);app.ShowInTaskbar=false;
            app.edition110=new Edition110("desktop","lighting,controllers,mobile,emulators,stream,saves");
            app.Show();app.Refresh();
            Action<int> click=x=>{app.Refresh();app.OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,x,29,0));Application.DoEvents();};
            app.Guide116();if(app.Current57!=GuideTab116)throw new Exception("guide");
            click(754);if(app.Front57!=null)throw new Exception("back");
            click(420);if(app.Current57!=MenuTab115)throw new Exception("menu");click(754);
            click(300);if(app.Current57!=129)throw new Exception("panel");
            app.Front57.View.Controls.OfType<Button>().Single(b=>b.Text=="Iluminación").PerformClick();if(app.Current57!=0)throw new Exception("luces");
            var key=new Message();
            if(!app.ProcessCmdKey(ref key,Keys.Escape)||app.Current57!=129||app.Front57==null)
                throw new Exception("B from lights must return to Panel");
            if(!app.Back57()||app.Front57!=null)throw new Exception("Panel should close once");
            foreach(int i in new[]{0,1,2,3,0}){
                bool mobile=i==0&&app.edition110.handheld;
                string label=names116[i]+(mobile?"-portable":"");
                int step=0;
                Exception failure=null;
                var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(270)};
                timer.Tick+=delegate{
                    try{
                        if(app.Current57!=ModuleTab116+i||app.Front57.View.TopLevel||Application.OpenForms.OfType<Form>().Any(f=>f!=app&&f.Visible&&f.TopLevel))
                            throw new Exception("Unexpected top-level view");
                        if(i<2){
                            var host=app.Front57.View.Controls.OfType<ElementHost>().Single();
                            var box=(System.Windows.Controls.Viewbox)host.Child;
                            if(i==1&&step==0){
                                var content=((System.Windows.Controls.Border)box.Child).Child as System.Windows.Controls.Grid;
                                var library=content.Children.OfType<System.Windows.Controls.Grid>().SelectMany(g=>g.Children.OfType<System.Windows.Controls.Border>()).Select(b=>b.Child).OfType<System.Windows.Controls.ListBox>().Single(list=>list.Name=="Platforms");
                                if(library.Items.Count!=14)throw new Exception("platform count");
                                int was=library.SelectedIndex;library.SelectedIndex=(was+1)%library.Items.Count;
                                if(library.SelectedIndex==was)throw new Exception("selection");library.SelectedIndex=was;
                            }
                            if(host.Width<820||host.Height<490||box.ActualWidth<1||box.Child==null)throw new Exception("layout");
                        }
                        if(step++==0){
                            Console.WriteLine("OK nested "+label+" "+app.Front57.View.Size);
                            if(i<2){
                                var host=app.Front57.View.Controls.OfType<ElementHost>().Single();
                                var box=host.Child;
                                var img=new System.Windows.Media.Imaging.RenderTargetBitmap(892,542,96*System.Windows.Media.VisualTreeHelper.GetDpi(box).DpiScaleX,96*System.Windows.Media.VisualTreeHelper.GetDpi(box).DpiScaleY,System.Windows.Media.PixelFormats.Pbgra32);
                                img.Render(host.Child);
                                var enc=new System.Windows.Media.Imaging.PngBitmapEncoder();enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(img));
                                using(var file=File.Create(Path.Combine(dir,label+".png")))enc.Save(file);
                            }
                            return;
                        }
                        timer.Stop();
                        if(!app.Back57()||app.Front57!=null)throw new Exception("Back refused");
                    }catch(Exception e){failure=e;timer.Stop();if(app.Front57!=null)app.Front57.View.Dispose();}
                };
                timer.Start();
                try{app.InvokePanel116(i,Path.Combine(dir,"Modules",names116[i]+".ps1"));}
                finally{timer.Stop();}
                if(failure!=null)throw failure;
                if(step<2||app.Front57!=null)throw new Exception("early close");
                app.edition110=new Edition110("handheld","lighting,controllers,mobile,emulators,stream,saves");
            }
            Console.WriteLine("PASS workspace back/guide/menu/panel/luces and 5 embedded panels");
        }
    }
}
