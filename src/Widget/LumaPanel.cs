using System;
using System.IO;
using Windows.ApplicationModel.Activation;
using Windows.Storage;
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Automation;
using Microsoft.Gaming.XboxGameBar;

namespace LumaPanel
{
    sealed class App : Application
    {
        static void Main(string[] args)
        {
            Application.Start(_ => new App());
        }

        App()
        {
            UnhandledException += (s, e) => Panel.Mark(e.Exception.ToString());
        }

        protected override void OnLaunched(LaunchActivatedEventArgs args)
        {
            new Panel().Open(null);
        }

        protected override void OnActivated(IActivatedEventArgs args)
        {
            try
            {
                var activation = args as XboxGameBarWidgetActivatedEventArgs;
                if (activation != null && activation.IsLaunchActivation)
                    new Panel().Open(activation);
                else if (activation != null)
                    Window.Current.Activate();
            }
            catch (Exception e)
            {
                Panel.Mark(e.ToString());
            }
        }
    }

    sealed class Panel
    {
        XboxGameBarWidget widget;
        LightPanel surface;
        int sizingPass;
        bool resizing,centered;
        double requestedWidth,requestedHeight;
        double fitWidth=500,fitHeight=520;
        void SetHostedSize(){
            if(widget==null)return;
            try{
                var monitor=Windows.Graphics.Display.DisplayInformation.GetForCurrentView();
                double scale=monitor.RawPixelsPerViewPixel;
                if(scale>0&&monitor.ScreenWidthInRawPixels>0&&monitor.ScreenHeightInRawPixels>0){
                    fitWidth=Math.Max(352,Math.Min(500,Math.Floor(monitor.ScreenWidthInRawPixels/scale)-64));
                    fitHeight=Math.Max(365,Math.Min(520,Math.Floor(monitor.ScreenHeightInRawPixels/scale)-112));
                }
            }catch(Exception){}
            try{
                widget.MaxWindowSize=new Windows.Foundation.Size(640,690);
                widget.MinWindowSize=new Windows.Foundation.Size(fitWidth,fitHeight);
                widget.HorizontalResizeSupported=true;
                widget.VerticalResizeSupported=true;
            }catch(Exception e){RecordSize("bounds-"+e.HResult.ToString("X8"));}
        }
        string lastSize;
        // Record dimension changes only. No controls, game titles or device information.
        void RecordSize(string status){
            if(surface==null)return;
            string message=String.Format(System.Globalization.CultureInfo.InvariantCulture,
                "{0} content={1:0}x{2:0} requested={3:0}x{4:0} overflow={5:0}x{6:0}",
                status,surface.Root.ActualWidth,surface.Root.ActualHeight,requestedWidth,requestedHeight,
                surface.HomeScroll151.ScrollableWidth,surface.HomeScroll151.ScrollableHeight);
            if(lastSize==message)return;
            lastSize=message;
            try{File.WriteAllText(Path.Combine(Dir,"layout151.txt"),message);}catch{}
        }
        async void FitDashboard(){
            if(widget==null||surface==null||resizing||sizingPass>=6)return;
            var ui=surface.Root;
            double w=ui.ActualWidth,h=ui.ActualHeight;
            if(w<1||h<1)return;
            double excess=surface.HomeScroll151.Visibility==Visibility.Visible?surface.HomeScroll151.ScrollableHeight:0;
            bool staging=w>642||h>692;
            if(staging){RecordSize("screen");return;}
            if(w>=fitWidth-1&&h>=fitHeight-1&&excess<=1){RecordSize("fit");sizingPass=6;return;}
            resizing=true;
            try{
                sizingPass++;
                double width=Math.Min(640,Math.Max(fitWidth,w));
                double height=Math.Min(680,Math.Max(fitHeight,h+(sizingPass>1?Math.Ceiling(excess):0)));
                requestedWidth=width;requestedHeight=height;
                bool ok=await widget.TryResizeWindowAsync(new Windows.Foundation.Size(width,height));
                if(widget==null||surface==null)return;
                // An old low anchor can leave the bottom outside the screen.
                if(!centered&&(w<fitWidth||h<fitHeight||excess>1)){
                    try{await widget.CenterWindowAsync();centered=true;}catch(Exception){}
                }
                RecordSize(ok?"resized":"limited");
            }catch(Exception e){RecordSize("resize-"+e.HResult.ToString("X8"));}
            finally{resizing=false;}
        }
        static string Dir
        {
            get
            {
                return ApplicationData.Current.LocalFolder.Path;
            }
        }

        public static void Mark(string msg)
        {
            try
            {
                File.WriteAllText(Path.Combine(Dir, "widget.txt"), msg);
            }
            catch
            {
            }
        }

        public void Open(XboxGameBarWidgetActivatedEventArgs args)
        {
            var win = Window.Current;
            var frame = new Frame();
            win.Content = frame;
            if (args != null)
                widget = new XboxGameBarWidget(args, win.CoreWindow, frame);
            var view=new LightPanel(Dir,Mark);
            surface=view;
            SetHostedSize();
            view.Root.Loaded+=(s,e)=>FitDashboard();
            view.Root.SizeChanged+=async (s,e)=>{
                RecordSize("layout");
                if(e.PreviousSize.Width>642&&e.NewSize.Width<=642)sizingPass=0;
                // Wait for the ScrollViewer's extent to reflect the hosted size.
                await view.Root.Dispatcher.RunAsync(Windows.UI.Core.CoreDispatcherPriority.Low,()=>{
                    RecordSize("settled");
                    FitDashboard();
                });
            };
            frame.Content=view.Root;
            win.Activate();
            view.FocusMode();
            var tick=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(500)};
            tick.Tick+=(s,e)=>{view.Poll();FitDashboard();};
            win.VisibilityChanged+=(s,e)=>{
                if(e.Visible){view.Poll();sizingPass=0;FitDashboard();tick.Start();}
                else tick.Stop();
            };
            if(win.Visible)tick.Start();
            win.Closed+=(s,e)=>{tick.Stop();widget=null;surface=null;};
            if(args==null)File.WriteAllText(Path.Combine(Dir,"standalone.txt"),"ok");
            else Mark("Game Bar conectada · 6.7");
        }
    }
}
