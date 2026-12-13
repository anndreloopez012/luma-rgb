using System;
using System.IO;
using System.Globalization;
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Automation;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;
using Ellipse=Windows.UI.Xaml.Shapes.Ellipse;
using Polyline=Windows.UI.Xaml.Shapes.Polyline;
using Windows.UI.Xaml.Media.Animation;
using Windows.Foundation;
using Windows.UI.ViewManagement;
using Path = System.IO.Path;

namespace LumaPanel
{
    // This file also runs inside the unpackaged XAML test host.
    sealed class LightPanel
    {
        internal static readonly int[] Colors = {
            0x6755ff, 0x237bff, 0x00dcff, 0x22efaa, 0xaff34e,
            0xffb243, 0xff593e, 0xff489e, 0xcc79ff, 0xffffff
        };
        static readonly string[] Names = {
            "Violeta","Azul","Cian","Turquesa","Lima","Naranja","Rojo","Rosa","Lila","Blanco",
            "Fijo","Pantalla","Solo en juegos"
        };
        internal readonly Grid Root = new Grid { RequestedTheme = ElementTheme.Dark };
        internal readonly Button[] Keys = new Button[13];
        readonly Border[] rings = new Border[10];
        readonly TextBlock[] ticks = new TextBlock[10], labels = new TextBlock[3];
        readonly FrameworkElement[] icons = new FrameworkElement[3];
        readonly Border[] tiles = new Border[3];
        readonly Grid header = new Grid();
        readonly Grid palette = new Grid(), modes = new Grid();
        readonly TextBlock chip = Text("",12), word = Text("Luma",19);
        readonly Ellipse dot = new Ellipse{Width=10,Height=10};
        readonly LinearGradientBrush light = Blend(0x63eddb,0xb997ff);
        readonly UISettings settings = new UISettings();
        readonly string state, command;
        readonly Action<string> log;
        string last;
        DateTime pending, stamp;
        int hue=0x6755ff, mode=2;
        bool offline=true, compact;
        Storyboard motion;

        static Color ColorOf(int c) { return Color.FromArgb(255,(byte)(c>>16),(byte)(c>>8),(byte)c); }
        static SolidColorBrush Ink(int c) { return new SolidColorBrush(ColorOf(c)); }
        static LinearGradientBrush Blend(int a,int b) {
            var brush=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(1,0.85)};
            brush.GradientStops.Add(new GradientStop{Color=ColorOf(a),Offset=0});
            brush.GradientStops.Add(new GradientStop{Color=ColorOf(b),Offset=1});
            return brush;
        }
        static TextBlock Text(string s,double size) {
            return new TextBlock { Text=s,FontSize=size,FontWeight=Windows.UI.Text.FontWeights.SemiBold,
                VerticalAlignment=VerticalAlignment.Center,Foreground=Ink(0xf6f6ff) };
        }
        static void Add(Grid g,FrameworkElement e,int col,int row=0) {
            Grid.SetColumn(e,col); Grid.SetRow(e,row); g.Children.Add(e);
        }
        static void Col(Grid g,double weight=1) {
            g.ColumnDefinitions.Add(new ColumnDefinition{Width=weight==0 ? GridLength.Auto : new GridLength(weight,GridUnitType.Star)});
        }
        static void Row(Grid g,double weight) {
            g.RowDefinitions.Add(new RowDefinition{Height=new GridLength(weight,GridUnitType.Star)});
        }
        FrameworkElement Ribbon() {
            var canvas=new Canvas{Width=182,Height=32};
            for(int n=0;n<7;n++) {
                var trace=new Polyline{Stroke=light,StrokeThickness=n==3?1.7:1,Opacity=0.96-Math.Abs(n-3)*0.21};
                for(int i=0;i<=91;i++) {
                    double x=i/91.0;
                    double y=Math.Sin(x*Math.PI)*(7*Math.Sin(9*x+n*0.44)+(n-3)*2.4);
                    trace.Points.Add(new Point(i*2,16+y));
                }
                canvas.Children.Add(trace);
            }
            return new Viewbox{Child=canvas,Stretch=Stretch.Fill,Margin=new Thickness(12,3,12,3),IsHitTestVisible=false};
        }
        void Header() {
            Col(header,0);Col(header);Col(header,0);
            var brand=new StackPanel{Orientation=Orientation.Horizontal};
            brand.Children.Add(new Ellipse{Stroke=Blend(0x67edef,0x9675ff),StrokeThickness=3.7,Width=22,Height=22,Margin=new Thickness(0,0,7,0)});
            brand.Children.Add(word);
            Add(header,brand,0);
            Add(header,Ribbon(),1);
            var swatch=new StackPanel{Orientation=Orientation.Horizontal};
            dot.Margin=new Thickness(0,0,7,0);
            swatch.Children.Add(dot);swatch.Children.Add(chip);
            Add(header,new Border{Background=Ink(0x222539),CornerRadius=new CornerRadius(14),
                VerticalAlignment=VerticalAlignment.Center,Padding=new Thickness(10,4,10,4),Child=swatch},2);
            AutomationProperties.SetLiveSetting(chip,Windows.UI.Xaml.Automation.Peers.AutomationLiveSetting.Polite);
        }

        internal LightPanel(string dir,Action<string> report) {
            state=Path.Combine(dir,"state.txt");command=Path.Combine(dir,"click.txt");log=report;
            Root.Background=Blend(0x1d1c35,0x0e111c);
            Root.XYFocusKeyboardNavigation=Windows.UI.Xaml.Input.XYFocusKeyboardNavigationMode.Enabled;
            Row(Root,0.85);Row(Root,1);Row(Root,1);
            Header();
            Add(Root,header,0);Add(Root,palette,0,1);Add(Root,modes,0,2);
            for(int i=0;i<13;i++) {
                int index=i;
                bool color=i<10;
                var grid=color?palette:modes;
                Col(grid,i==12?1.44:i==11?1.12:1);
                var b=Keys[i]=new Button{Padding=new Thickness(0),BorderThickness=new Thickness(0),
                    CornerRadius=new CornerRadius(11),Margin=new Thickness(color?0:3,2,color?0:3,2),
                    HorizontalAlignment=HorizontalAlignment.Stretch,VerticalAlignment=VerticalAlignment.Stretch,
                    HorizontalContentAlignment=HorizontalAlignment.Stretch,VerticalContentAlignment=VerticalAlignment.Stretch,
                    Background=Ink(0),UseSystemFocusVisuals=true,FocusVisualMargin=new Thickness(-1),
                    FocusVisualPrimaryBrush=Ink(0xffffff),FocusVisualSecondaryBrush=Ink(0x191d35),
                    TabIndex=i,MinWidth=0,MinHeight=0};
                b.Background.Opacity=0;
                AutomationProperties.SetName(b,Names[i]);
                if(color) {
                    var fill=new Border{CornerRadius=new CornerRadius(20),Background=Ink(Colors[i]),Margin=new Thickness(2)};
                    ticks[i]=Text("✓",16);
                    ticks[i].Foreground=Ink(i<2?0xffffff:0x11131d);
                    ticks[i].HorizontalAlignment=HorizontalAlignment.Center;
                    fill.Child=ticks[i];
                    rings[i]=new Border{CornerRadius=new CornerRadius(22),BorderThickness=new Thickness(2),Child=fill,
                        HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
                    b.Content=rings[i];
                } else {
                    int k=i-10;
                    var line=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
                    var icon=new FontIcon{FontFamily=new FontFamily("Segoe MDL2 Assets"),Glyph=new[]{"\uE706","\uE7F4","\uE7FC"}[k],
                        FontSize=15,Margin=new Thickness(0,0,6,0)};
                    icons[k]=icon;labels[k]=Text(Names[i],14);
                    line.Children.Add(icon);line.Children.Add(labels[k]);
                    tiles[k]=new Border{CornerRadius=new CornerRadius(11),BorderThickness=new Thickness(1),Child=line,IsHitTestVisible=false};
                    b.Content=tiles[k];
                }
                Add(grid,b,color?i:i-10);
                b.Click+=(s,e)=>Choose(index);
                b.PointerEntered+=(s,e)=>b.Opacity=0.83;
                b.PointerExited+=(s,e)=>b.Opacity=1;
                b.PointerCaptureLost+=(s,e)=>b.Opacity=1;
            }
            for(int i=0;i<10;i++) Keys[i].XYFocusDown=Keys[i<3?10:i<6?11:12];
            for(int i=10;i<13;i++) Keys[i].XYFocusUp=Keys[(i-10)*3+1];
            Root.SizeChanged+=(s,e)=>Resize(e.NewSize.Width,e.NewSize.Height);
            Resize(430,170);
            Paint();
            Poll();
        }
        void Resize(double width,double height) {
            compact=height<139;
            double pad=width<380?6:10;
            Root.Padding=new Thickness(pad,compact?4:6,pad,compact?4:9);
            header.Margin=new Thickness(6,0,6,0);
            bool hideHeader=compact&&!offline;
            header.Visibility=hideHeader?Visibility.Collapsed:Visibility.Visible;
            Root.RowDefinitions[0].Height=new GridLength(hideHeader?0:compact?0.68:0.85,GridUnitType.Star);
            double size=Math.Min(39,Math.Min((width-2*pad)/10-2,(height-(compact?8:15))/(hideHeader?2:compact?2.68:2.85)-5));
            foreach(var r in rings) r.Width=r.Height=Math.Max(19,Math.Floor(size));
            for(int i=0;i<3;i++) {
                // Keep room for system text scaling and the full mode label.
                double available=(width-2*pad)*(i==2?1.44:i==1?1.12:1)/3.56-14;
                labels[i].FontSize=width<390?12:14;
                labels[i].Measure(new Size(1000,100));
                icons[i].Visibility=labels[i].DesiredSize.Width+23<=available?Visibility.Visible:Visibility.Collapsed;
                if(labels[i].DesiredSize.Width>available) labels[i].FontSize=Math.Max(10,labels[i].FontSize*available/labels[i].DesiredSize.Width);
            }
        }
        internal void FocusMode() { Keys[10+mode].Focus(FocusState.Programmatic); }
        void Choose(int i) {
            try {
                var time=DateTime.UtcNow;
                int next=i<10?Colors[i]:hue, selected=i<10?0:i-10;
                stamp=File.GetLastWriteTimeUtc(state);
                File.WriteAllText(command,string.Format(CultureInfo.InvariantCulture,"{0} {1} {2} {3}",time.Ticks,next,selected,i<10?"C":"M"));
                pending=time;
                hue=next;mode=selected;
                Paint();
                Pulse(i);
            } catch(Exception ex) { log(ex.Message);Unavailable(); }
        }
        void Pulse(int i) {
            if(!settings.AnimationsEnabled)return;
            if(motion!=null) motion.Stop();
            motion=new Storyboard();
            var flash=new DoubleAnimation{From=0.53,To=1,Duration=new Duration(TimeSpan.FromMilliseconds(185)),
                EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop};
            Storyboard.SetTarget(flash,i<10?(DependencyObject)rings[i]:tiles[i-10]);
            Storyboard.SetTargetProperty(flash,"Opacity");
            motion.Children.Add(flash);motion.Begin();
        }
        void Unavailable() {
            if(offline&&pending==default(DateTime))return;
            offline=true;pending=default(DateTime);Paint();
        }
        internal void Poll() {
            try {
                var modified=File.GetLastWriteTimeUtc(state);
                if(!offline&&pending==default(DateTime)&&modified==stamp)return;
                bool waiting=pending!=default(DateTime);
                if(waiting&&modified==stamp) {
                    if((DateTime.UtcNow-pending).TotalSeconds<2.5)return;
                    Unavailable();return;
                }
                if(offline&&last!=null&&modified==stamp)return;
                var value=File.ReadAllText(state);
                var parts=value.Split(' ');
                int m,c;
                if(parts.Length!=2||!int.TryParse(parts[0],out c)||!int.TryParse(parts[1],out m)||m<0||m>2||c<0||c>0xffffff){
                    Unavailable();return;
                }
                last=value;stamp=modified;pending=default(DateTime);
                hue=c;mode=m;offline=false;Paint();
            } catch(IOException) { if((DateTime.UtcNow-pending).TotalSeconds>=2.5)Unavailable(); }
              catch(UnauthorizedAccessException) { Unavailable(); }
        }
        void Paint() {
            bool confirmed=!offline&&pending==default(DateTime);
            string status=pending!=default(DateTime)?"Aplicando…":offline?"Abre Luma":"#"+hue.ToString("X6");
            chip.Text=status;
            dot.Fill=Ink(offline?0xffc483:hue);
            light.GradientStops[0].Color=ColorOf(hue);
            light.GradientStops[1].Color=ColorOf(mode==2?0x80f2d7:mode==1?0x89caff:0xd1a8ff);
            if(Root.ActualWidth>0)Resize(Root.ActualWidth,Root.ActualHeight);
            for(int i=0;i<13;i++) {
                bool on=(!offline||pending!=default(DateTime))&&(i<10?Colors[i]==hue:i-10==mode);
                AutomationProperties.SetItemStatus(Keys[i],on?(confirmed?"Seleccionado":"Aplicando"):"");
                if(i<10) {
                    rings[i].BorderBrush=Ink(on?0xffffff:0x22253a);
                    ticks[i].Visibility=on?Visibility.Visible:Visibility.Collapsed;
                } else {
                    int k=i-10;
                    tiles[k].Background=on?Blend(0x8057f3,0x5531ca):Blend(0x292b43,0x1f2334);
                    tiles[k].BorderBrush=Ink(on?0xbdaaff:0x383e57);
                    labels[k].Foreground=Ink(on?0xffffff:0xdbe0f1);
                    ((FontIcon)icons[k]).Foreground=Ink(on?0xffffff:new[]{0xffcd93,0x8fcdff,0x87edd9}[k]);
                }
            }
        }
    }
}
