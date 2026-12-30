// Render the real WPF library into an opaque HWND on DesktopLab's private desktop.
// Keep the standard offscreen test. Transparent RenderTargetBitmap weakens
// ClearType, so this second pass measures window text in its own rendering path.
// PrintWindow reads this test's own client, never the user's visible desktop.
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Drawing=System.Drawing;

internal static class Window188 {
    const BindingFlags Instance=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
    const BindingFlags Static=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static;
    [StructLayout(LayoutKind.Sequential)] struct Area { public int left,top,right,bottom; }
    [DllImport("user32")] static extern bool GetClientRect(IntPtr window,out Area r);
    [DllImport("user32")] static extern bool PrintWindow(IntPtr window,IntPtr dc,uint flags);

    static object Field(object target,string name){
        return target.GetType().GetField(name,Instance).GetValue(target);
    }
    static object Call(object target,string name,params object[] args){
        var t=target as Type;
        var method=(t??target.GetType()).GetMethods(t==null?Instance:Static)
            .Single(m=>m.Name==name&&m.GetParameters().Length==args.Length);
        return method.Invoke(t==null?target:null,args);
    }
    static BitmapSource Frame(Window window){
        var hwnd=new WindowInteropHelper(window).Handle;
        Area r;
        if(!GetClientRect(hwnd,out r)||r.right!=1920||r.bottom!=1080)
            throw new InvalidOperationException("Expected a 1920 x 1080 client surface without scaling.");
        using(var bmp=new Drawing.Bitmap(r.right,r.bottom,Drawing.Imaging.PixelFormat.Format24bppRgb))
        using(var g=Drawing.Graphics.FromImage(bmp)){
            var dc=g.GetHdc();
            try{
                if(!PrintWindow(hwnd,dc,3))throw new InvalidOperationException("No WPF surface.");
            }finally{g.ReleaseHdc(dc);}
            using(var stream=new MemoryStream()){
                bmp.Save(stream,Drawing.Imaging.ImageFormat.Png);
                stream.Position=0;
                return BitmapFrame.Create(stream,BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.OnLoad);
            }
        }
    }
    internal static int Run(Assembly engine){
        var host=engine.GetType("ClassicHost",true);
        if(!(bool)Call(host,"LabDesktop"))return 7;
        // Offscreen desktops may have no DWM surface. Force software for
        // this probe process only. Never set a rendering mode on the app.
        RenderOptions.ProcessRenderMode=RenderMode.SoftwareOnly;
        var art=engine.GetType("ClassicArt",true);
        Call(engine.GetType("ClassicArchive",true),"Load");
        var entries=(Array)Call(host,"Recover");
        using(var h=(IDisposable)Activator.CreateInstance(host,Instance,null,new object[]{true},null)){
            var view=(Viewbox)Call(h,"Canvas");
            Call(Field(h,"sky"),"Reference");
            Call(h,"LoadPlayer");
            Call(h,"Bind",entries,"Steam",null);
            var visible=(Array)Field(h,"visible");
            var item=visible.Cast<object>().Take(10).Single(g=>(string)Field(g,"token")=="226840");
            Call(h,"Select",Array.IndexOf(visible,item),false);
            var covers=(IDictionary)Field(h,"covers");
            foreach(object game in visible.Cast<object>().Take(10))
                covers[Field(game,"id")]=Call(art,"Thumbnail",game);
            Call(h,"Cards");
            Call(h,"ShowIdentity",item,Call(art,"Get",item,"logo"),null,Call(engine.GetType("ClassicMetadata",true),"Header",item));
            var root=(FrameworkElement)view.Child;
            ((TextBlock)root.FindName("Clock")).Text="12:14";
            ((Button)root.FindName("Notifications")).Tag=true;
            var window=new Window{WindowStyle=WindowStyle.None,ShowInTaskbar=false,ResizeMode=ResizeMode.NoResize,
                WindowStartupLocation=WindowStartupLocation.Manual,Left=0,Top=0,Content=view};
            try{
                var handle=new WindowInteropHelper(window).EnsureHandle();
                var dpi=HwndSource.FromHwnd(handle).CompositionTarget.TransformToDevice;
                window.Width=1920/dpi.M11;window.Height=1080/dpi.M22;
                window.Show();
                var frame=new DispatcherFrame();
                var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(1100)};
                timer.Tick+=delegate{timer.Stop();frame.Continue=false;};
                timer.Start();Dispatcher.PushFrame(frame);
                Console.WriteLine("WPF private client. Scale {0:F2}, library={1}.",dpi.M11,entries.Length);
                var frameImage=Frame(window);
                var directory=AppDomain.CurrentDomain.BaseDirectory;
                Call(host,"Compare",frameImage,Path.Combine(directory,"Window188.png"));
                if(File.Exists(Path.Combine(directory,"SaveWindow188.flag"))){
                    var png=new PngBitmapEncoder();
                    png.Frames.Add(BitmapFrame.Create(frameImage));
                    using(var stream=new FileStream(Path.Combine(directory,"Client188.png"),FileMode.CreateNew,FileAccess.Write))
                        png.Save(stream);
                }
            }finally{window.Close();}
        }
        return 0;
    }
}
