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
            frame.Content=view.Root;
            win.Activate();
            view.FocusMode();
            var tick=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(500)};
            tick.Tick+=(s,e)=>view.Poll();
            win.VisibilityChanged+=(s,e)=>{
                if(e.Visible){view.Poll();tick.Start();}
                else tick.Stop();
            };
            if(win.Visible)tick.Start();
            win.Closed+=(s,e)=>{tick.Stop();widget=null;};
            if(args==null)File.WriteAllText(Path.Combine(Dir,"standalone.txt"),"ok");
            else Mark("Game Bar conectada · 5.7");
        }
    }
}
