using System;
using System.IO;
using System.Runtime.InteropServices;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Hosting;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media.Imaging;
using System.Runtime.InteropServices.WindowsRuntime;
using Forms=System.Windows.Forms;
using System.Threading.Tasks;
class Review {
  [ComImport,InterfaceType(ComInterfaceType.InterfaceIsIUnknown),Guid("3cbcf1bf-2f76-4e9c-96ab-e84b37972554")]
  interface IHost {
    void AttachToWindow(IntPtr h);
    IntPtr get_WindowHandle();
  }
  [DllImport("user32.dll")]static extern bool MoveWindow(IntPtr h,int x,int y,int w,int height,bool repaint);
  static int result=1;
  [STAThread] static int Main() {
    try{
      using(var win=new Forms.Form{ShowInTaskbar=false,Left=-6000,Top=-3000,StartPosition=Forms.FormStartPosition.Manual,ClientSize=new System.Drawing.Size(800,320)})
      using(var manager=WindowsXamlManager.InitializeForCurrentThread())
      using(var source=new DesktopWindowXamlSource()){
        var host=(IHost)(object)source;
        host.AttachToWindow(win.Handle);
        var hwnd=host.get_WindowHandle();
        MoveWindow(hwnd,0,0,800,320,true);
        win.Shown+=async (s,e)=>{
          try {
            var root=new Grid{HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top,Width=430,Height=176};
            source.Content=root;
            var dir=Path.Combine(Path.GetFullPath("build"),"widget-test-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            var state=Path.Combine(dir,"state.txt");
            var cmd=Path.Combine(dir,"click.txt");
            var ui=new LumaPanel.LightPanel(dir,m=>{throw new Exception(m);});
            root.Children.Add(ui.Root);
            await Shot(root,"widget-offline");
            File.WriteAllText(state,"7950847 2");
            ui.Poll();
            await Shot(root,"widget-on");
            int count=0;
            foreach(var b in ui.Keys) {
              var peer=new Windows.UI.Xaml.Automation.Peers.ButtonAutomationPeer(b);
              ((Windows.UI.Xaml.Automation.Provider.IInvokeProvider)peer.GetPattern(Windows.UI.Xaml.Automation.Peers.PatternInterface.Invoke)).Invoke();
              await Task.Delay(110);
              var parts=File.ReadAllText(cmd).Split(' ');
              int expected=count<10?LumaPanel.LightPanel.Colors[count]:0xffffff;
              int m=count<10?0:count-10;
              if(parts.Length!=4||parts[1]!=expected.ToString()||parts[2]!=m.ToString()||parts[3]!=(count<10?"C":"M")||Math.Abs(DateTime.UtcNow.Ticks-long.Parse(parts[0]))>TimeSpan.TicksPerSecond*2)throw new Exception("command "+count);
              File.WriteAllText(state,parts[1]+" "+parts[2]);ui.Poll();
              if(Windows.UI.Xaml.Automation.AutomationProperties.GetItemStatus(b)!="Seleccionado")throw new Exception("sync "+count);
              count++;
            }
            Console.WriteLine(count+" controls acknowledged");
            int n=0;
            foreach(var size in new[]{new[]{352,112},new[]{420,126},new[]{442,176},new[]{540,204},new[]{352,176},new[]{540,112}}) {
              root.Width=size[0];root.Height=size[1];
              File.WriteAllText(state,LumaPanel.LightPanel.Colors[3+n]+" "+n%3);ui.Poll();
              await Shot(root,"widget-view"+n++);
              foreach(var b in ui.Keys){
                var p=b.TransformToVisual(root).TransformPoint(new Windows.Foundation.Point(0,0));
                if(b.ActualWidth<28||b.ActualHeight<30||p.X<0||p.Y<0||p.X+b.ActualWidth>root.Width+1||p.Y+b.ActualHeight>root.Height+1)throw new Exception("layout");
              }
            }
            File.WriteAllText(state,"99999999 -1");ui.Poll();
            await Shot(root,"widget-invalid");
            File.WriteAllText(state,"255 2");ui.Poll();
            if(Windows.UI.Xaml.Automation.AutomationProperties.GetItemStatus(ui.Keys[12])!="Seleccionado") throw new Exception("recover");
            var again=new Windows.UI.Xaml.Automation.Peers.ButtonAutomationPeer(ui.Keys[2]);
            ((Windows.UI.Xaml.Automation.Provider.IInvokeProvider)again.GetPattern(Windows.UI.Xaml.Automation.Peers.PatternInterface.Invoke)).Invoke();
            await Task.Delay(2700);ui.Poll();
            if(Windows.UI.Xaml.Automation.AutomationProperties.GetItemStatus(ui.Keys[2])!="")throw new Exception("timeout");
            await Shot(root,"widget-timeout");
            File.Delete(cmd);File.Delete(state);Directory.Delete(dir);
            Console.WriteLine("Recovery/timeout OK");
            result=0;
          }catch(Exception ex){Console.WriteLine(ex);}
          win.Close();
        };
        Forms.Application.Run(win);
        source.Content=null;
      }
    }catch(Exception ex){Console.WriteLine(ex);return 2;}
    return result;
  }
  static async Task Shot(FrameworkElement root,string name){
    root.UpdateLayout();
    await Task.Delay(180);
    var bmp=new RenderTargetBitmap();
    await bmp.RenderAsync(root);
    var arr=(await bmp.GetPixelsAsync()).ToArray();
    using(var pic=new System.Drawing.Bitmap(bmp.PixelWidth,bmp.PixelHeight,System.Drawing.Imaging.PixelFormat.Format32bppPArgb)){
      var data=pic.LockBits(new System.Drawing.Rectangle(0,0,pic.Width,pic.Height),System.Drawing.Imaging.ImageLockMode.WriteOnly,pic.PixelFormat);
      Marshal.Copy(arr,0,data.Scan0,arr.Length);
      pic.UnlockBits(data);
      pic.Save("build/"+name+".png",System.Drawing.Imaging.ImageFormat.Png);
      Console.WriteLine(name+" "+pic.Size);
    }
  }
}
