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

        static readonly int[] colors =
        {
            0x6755ff,
            0x237bff,
            0x00dcff,
            0x22efaa,
            0xaff34e,
            0xffb243,
            0xff593e,
            0xff489e,
            0xcc79ff,
            0xffffff
        };
        static readonly string[] names =
        {
            "Violeta",
            "Azul",
            "Cian",
            "Turquesa",
            "Lima",
            "Naranja",
            "Rojo",
            "Rosa",
            "Lila",
            "Blanco"
        };
        static readonly string[] modes =
        {
            "Fijo",
            "Pantalla",
            "Solo en juegos"
        };
        Button[] b = new Button[13];
        int hue = 0x6755ff, mode = 2;
        DispatcherTimer tick;
        string old = "";
        static SolidColorBrush Ink(int v)
        {
            return new SolidColorBrush(Color.FromArgb(255, (byte)(v >> 16), (byte)(v >> 8), (byte)v));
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
            var view = new Viewbox
            {
                Stretch = Stretch.Uniform
            };
            var panel = new StackPanel
            {
                Width = 410,
                Padding = new Thickness(9, 9, 9, 9)
            };
            view.Child = panel;
            frame.Content = view;
            frame.Background = Ink(0x101117);
            var top = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            var low = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 7, 0, 0)
            };
            panel.Children.Add(top);
            panel.Children.Add(low);
            for (int j = 0; j < 13; j++)
            {
                int i = j;
                bool col = i < 10;
                var t = b[i] = new Button
                {
                    Height = col ? 33 : 41,
                    Width = col ? 33 : i == 12 ? 148 : 112,
                    Margin = new Thickness(3),
                    Padding = new Thickness(0),
                    CornerRadius = new CornerRadius(col ? 17 : 9),
                    FontSize = 15,
                    UseSystemFocusVisuals = true,
                    BorderThickness = new Thickness(2)
                };
                AutomationProperties.SetName(t, col ? names[i] : modes[i - 10]);
                t.Click += (s, e) =>
                {
                    if (i < 10)
                    {
                        hue = colors[i];
                        mode = 0;
                    }
                    else
                        mode = i - 10;
                    try
                    {
                        File.WriteAllText(Path.Combine(Dir, "click.txt"), DateTime.UtcNow.Ticks + " " + hue + " " + mode + " " + (i < 10 ? "C" : "M"));
                        Paint();
                    }
                    catch (Exception ex)
                    {
                        Mark(ex.Message);
                    }
                };
                (col ? top : low).Children.Add(t);
            }

            Read();
            Paint();
            win.Activate();
            b[10 + mode].Focus(FocusState.Programmatic);
            win.Closed += (s, e) =>
            {
                if (tick != null)
                    tick.Stop();
                widget = null;
            };
            tick = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(550)
            };
            tick.Tick += (s, e) =>
            {
                if (win.Visible)
                    Read();
            };
            tick.Start();
            if (args == null)
                File.WriteAllText(Path.Combine(Dir, "standalone.txt"), "ok");
            else
                Mark("Game Bar conectada");
        }

        void Read()
        {
            try
            {
                string value = File.ReadAllText(Path.Combine(Dir, "state.txt"));
                if (old == value)
                    return;
                var parts = value.Split(' ');
                int m = int.Parse(parts[1]);
                if (m < 0 || m > 2)
                    return;
                hue = int.Parse(parts[0]);
                mode = m;
                old = value;
                Paint();
            }
            catch
            {
            }
        }

        void Paint()
        {
            for (int i = 0; i < 13; i++)
            {
                bool col = i < 10, on = col ? colors[i] == hue : i - 10 == mode;
                var t = b[i];
                t.Content = col ? (on ? "✓" : "") : modes[i - 10];
                t.Background = Ink(col ? colors[i] : on ? 0x7454ea : 0x242635);
                t.Foreground = Ink(col && i >= 2 ? 0x101117 : 0xffffff);
                t.BorderBrush = Ink(on ? (col && i == 9 ? 0x9987ff : 0xffffff) : col ? colors[i] : 0x363749);
            }
        }
    }
}
