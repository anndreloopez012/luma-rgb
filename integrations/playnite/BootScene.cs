using System;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using WpfPath=System.Windows.Shapes.Path;

public sealed partial class LumaCollections {
    bool bootRequested;
    BootScene intro160;
    bool skipped163;
    int skipTick163;
    bool SkippingIntro163{get{return skipped163&&unchecked((uint)(Environment.TickCount-skipTick163))<150;}}
    bool SkipIntro163(){
        if(intro160==null)return SkippingIntro163;
        skipped163=true;skipTick163=Environment.TickCount;
        intro160.Stop();return true;
    }
    internal static int Intro129(int bits){
        if((bits&2)!=0)return 2;
        return Math.Min(2,(bits>>5)&3);
    }
    static int SelectedIntro129(){
        try{return Intro129((int)Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\LumaPC","View129",0));}
        catch{return 0;}
    }
    void StartBootScene(){
        if(bootRequested||!artActive||!running)return;
        bootRequested=true;
        if(!SystemParameters.ClientAreaAnimation||SystemParameters.HighContrast)return;
        if(SelectedIntro129()==2||LowPower160)return;
        intro160=new BootScene(this);
        intro160.Begin();
    }

    // All artwork is local and drawn once. WPF animates the transforms and
    // opacity of the resulting layers. No render-loop handlers or disk reads.
    sealed class BootScene {
        readonly LumaCollections owner;
        readonly Stopwatch age=new Stopwatch();
        readonly DispatcherTimer guard=new DispatcherTimer(DispatcherPriority.Background);
        Window window;
        Grid host,view;
        InputManager input;
        bool stopped;
        System.Media.SoundPlayer chime;
        FrameworkElement glow;
        internal Grid layer;
        internal readonly Storyboard story=new Storyboard();
        internal BootScene(LumaCollections plugin){owner=plugin;}
        internal void Begin(){
            try{
                input=InputManager.Current;
                input.PreProcessInput+=OnInput;
                guard.Interval=TimeSpan.FromMilliseconds(80);
                guard.Tick+=Check;
                age.Start();guard.Start();
                Check(null,EventArgs.Empty);
            }catch{Stop();}
        }
        void Check(object sender,EventArgs args){
            try{
                if(stopped||!owner.running||!owner.artActive||owner.center!=null&&!owner.center.InHome160||owner.banner!=null||
                    owner.launchGame!=Guid.Empty||!SystemParameters.ClientAreaAnimation||SystemParameters.HighContrast){
                    Stop();return;
                }
                if(view!=null){
                    if(!view.IsVisible||!window.IsActive||!window.IsEnabled||age.ElapsedMilliseconds>2100)Stop();
                    return;
                }
                // Briefly allow a lazy fullscreen template to finish loading.
                // Never start a delayed intro during an already active session.
                if(age.ElapsedMilliseconds>480){Stop();return;}
                var root=owner.ConsoleRoot();
                if(root==null||!root.IsVisible)return;
                if(owner.skies120==null&&age.ElapsedMilliseconds<340)return;
                var win=Window.GetWindow(root);
                if(win==null||!win.IsActive||!win.IsEnabled)return;
                var library=root.Children.OfType<Grid>().FirstOrDefault(x=>x.Name=="PART_ViewHost");
                if(library==null||!library.IsVisible||FindElement(library,"LumaFriends")==null)return;
                if(root.Children.OfType<FrameworkElement>().Any(x=>x!=library&&x.IsVisible&&
                    (owner.center==null||!owner.center.OwnLayer163(x)))){Stop();return;}
                window=win;host=root;view=library;
                window.Deactivated+=End;
                // Playnite raises controller keys as routed events, including
                // handled events that bypass the usual keyboard input pipeline.
                window.AddHandler(Keyboard.KeyDownEvent,new KeyEventHandler(OnKey),true);
                view.Unloaded+=OnUnload;
                view.IsVisibleChanged+=VisibilityChanged;
                foreach(var sibling in root.Children.OfType<FrameworkElement>())
                    if(sibling!=view)sibling.IsVisibleChanged+=VisibilityChanged;
                Build();
                // The home screen is prepared below this short-lived overlay.
                // It owns input while the intro remains non-interactive.
                host.Children.Add(layer);
                story.Completed+=End;
                age.Restart();
                story.Begin(layer,true);
                owner.bootGlow120=glow;
                PlayChime();
            }catch{Stop();}
        }
        void PlayChime(){
            try{
                if(owner.roster120!=null&&owner.roster120.Current.quietIntro160)return;
                var app=Type.GetType("Playnite.PlayniteApplication, Playnite").GetProperty("Current").GetValue(null,null);
                var opts=MusicDeck.Property(MusicDeck.Property(app,"AppSettings"),"Fullscreen");
                double gain=ChimeLevel120(opts,owner.MusicMuted,owner.skyBits120);
                if(gain<=0||window==null||!window.IsActive)return;
                chime=new System.Media.SoundPlayer(new System.IO.MemoryStream(Chime120(gain),false));
                chime.Play();
            }catch(Exception){/* Missing audio devices do not affect the scene. */}
        }
        void OnInput(object sender,PreProcessInputEventArgs args){
            var e=args.StagingItem.Input;
            if(e is MouseButtonEventArgs||e is MouseWheelEventArgs||
                e.RoutedEvent==UIElement.PreviewTouchDownEvent||e.RoutedEvent==Stylus.PreviewStylusDownEvent){
                owner.SkipIntro163();
                if(owner.center!=null&&owner.center.InHome160)e.Handled=true;
            }
        }
        void OnKey(object sender,KeyEventArgs args){
            if(NavigationKey163(args.Key,Pad(args)))owner.SkipIntro163();
        }
        void OnUnload(object sender,RoutedEventArgs args){Stop();}
        void VisibilityChanged(object sender,DependencyPropertyChangedEventArgs args){Stop();}
        void End(object sender,EventArgs args){Stop();}
        internal void Stop(){
            if(stopped)return;
            stopped=true;
            if(owner!=null){
                owner.bootGlow120=null;
                if(owner.intro160==this)owner.intro160=null;
            }
            if(chime!=null){
                try{if(age.ElapsedMilliseconds<1550)chime.Stop();chime.Dispose();}catch(Exception){}
                chime=null;
            }
            guard.Stop();guard.Tick-=Check;
            if(input!=null)input.PreProcessInput-=OnInput;
            if(window!=null){
                window.Deactivated-=End;
                window.RemoveHandler(Keyboard.KeyDownEvent,new KeyEventHandler(OnKey));
            }
            if(view!=null){
                view.Unloaded-=OnUnload;
                view.IsVisibleChanged-=VisibilityChanged;
                if(host!=null)foreach(var sibling in host.Children.OfType<FrameworkElement>())
                    if(sibling!=view)sibling.IsVisibleChanged-=VisibilityChanged;
            }
            story.Completed-=End;
            if(layer!=null){
                if(host!=null)host.Children.Remove(layer);
                story.Remove(layer);
            }
        }

        static Color C(string hex){return (Color)ColorConverter.ConvertFromString("#"+hex);}
        static SolidColorBrush Solid(string hex){return new SolidColorBrush(C(hex));}
        static LinearGradientBrush Ramp(string start,string end,double angle){
            return new LinearGradientBrush(C(start),C(end),angle);
        }
        static void Shape(DrawingContext dc,string points,Brush fill){
            dc.DrawGeometry(fill,null,Geometry.Parse(points));
        }
        static void Glow(DrawingContext dc,double x,double y,double rx,double ry,string color){
            var c=C(color);
            dc.DrawEllipse(new RadialGradientBrush(c,Color.FromArgb(0,c.R,c.G,c.B)),null,new Point(x,y),rx,ry);
        }
        static Image Plane(Canvas sky,Action<DrawingContext> paint){
            var group=new DrawingGroup{ClipGeometry=new RectangleGeometry(new Rect(0,0,1920,1080))};
            using(var dc=group.Open()){
                dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,1920,1080));
                paint(dc);
            }
            var image=new DrawingImage(group);image.Freeze();
            var plane=new Image{Source=image,Width=1920,Height=1080};
            sky.Children.Add(plane);return plane;
        }
        static void Night(DrawingContext dc){
            var sky=Ramp("030916","0D314B",90);
            sky.GradientStops.Add(new GradientStop(C("08152B"),.39));
            sky.GradientStops.Add(new GradientStop(C("14527A"),.70));
            dc.DrawRectangle(sky,null,new Rect(0,0,1920,1080));
            Glow(dc,408,340,820,490,"2D23DDDC");
            Glow(dc,1480,430,720,530,"4C7555E3");
            var random=new Random(719);
            for(int i=0;i<215;i++){
                var size=.55+random.NextDouble()*1.23;
                var dot=Color.FromArgb((byte)random.Next(45,182),190,233,255);
                var point=new Point(random.Next(0,1920),random.Next(0,675));
                dc.DrawEllipse(new SolidColorBrush(dot),null,point,size,size);
            }
            // Upper edge of a distant planet.
            dc.DrawEllipse(Ramp("041427","1007192D",90),null,new Point(960,1130),916,916);
            var rim=Ramp("055CEADA","103D8EEE",0);
            rim.GradientStops.Add(new GradientStop(C("8EA9FFFC"),.34));
            rim.GradientStops.Add(new GradientStop(C("4D79BCFF"),.61));
            dc.DrawEllipse(null,new Pen(rim,1.4),new Point(960,1130),916,916);
            Glow(dc,748,239,136,30,"1F80F8FF");
            Glow(dc,748,239,20,20,"799BFFFF");
            dc.DrawEllipse(Solid("E8FFFF"),null,new Point(748,239),2.8,2.8);
        }
        static void Aurora(DrawingContext dc){
            Glow(dc,652,252,486,240,"1B52FBFF");
            Glow(dc,1134,685,990,300,"539B68FA");
            Glow(dc,786,730,960,305,"6304D6D5");
            Glow(dc,960,754,735,122,"A6B0FFFF");
            var green=Ramp("0017FFDB","6F42FFF0",82);
            green.GradientStops.Add(new GradientStop(C("0320EAF1"),.52));
            Shape(dc,"M0,90 C272,163 430,189 794,91 C511,210 405,388 0,460 Z",green);
            Shape(dc,"M0,112 Q317,34 693,148 C424,126 323,458 0,497 Z",Ramp("0042EFE2","3140E0D6",83));
            var blue=Ramp("005A70F0","6B5F93FF",110);
            blue.GradientStops.Add(new GradientStop(C("008075FF"),.35));
            Shape(dc,"M1920,26 C1730,87 1431,171 1240,84 C1490,218 1590,404 1920,448 Z",blue);
            Shape(dc,"M1920,40 L1920,489 C1605,400 1519,154 1252,125 C1490,125 1768,182 1920,40 Z",Ramp("00B290FF","36C183FF",99));
            Glow(dc,960,772,1040,24,"96DCFDFE");
            Glow(dc,961,441,285,239,"1A3BD9FE");
        }
        static void Valley(DrawingContext dc){
            // Low, layered ridgelines converge on the inlet. Each plane uses a
            // different light temperature to keep the landscape legible at 720p.
            Shape(dc,"M0,556 L252,638 320,609 422,673 538,628 576,656 632,643 705,704 770,687 848,735 915,748 960,775 1024,742 1095,731 1150,687 1190,701 1290,626 1340,653 1425,599 1600,672 1920,560 V825 H0 Z",Ramp("225482","489DB1",90));
            Shape(dc,"M0,540 L204,612 274,584 361,673 415,670 459,639 610,750 694,708 804,757 945,779 1020,767 1124,758 1226,688 1304,721 1450,605 1554,677 1722,571 1920,535 V810 H0 Z",Ramp("102643","22557B",90));
            Shape(dc,"M459,639 L610,750 575,737 503,674 532,710 Z M694,708 L804,757 776,754 748,735 755,744 Z M1226,688 L1124,758 1166,739 1195,712 1190,723 Z M1450,605 L1304,721 1378,676 1395,651 1394,658 Z",Solid("416DF3FF"));
            Shape(dc,"M0,656 L260,731 378,684 534,769 652,740 790,777 902,790 1139,783 1281,740 1365,751 1511,683 1740,675 1920,580 V820 H0 Z",Ramp("091729","153A53",90));
            dc.DrawRectangle(Ramp("4693A8","081226",90),null,new Rect(0,789,1920,291));
            Glow(dc,962,792,168,255,"8CCCFEFF");
            var rng=new Random(22);
            var light=Solid("56C2FFFF");
            for(int i=0;i<86;i++){
                double f=rng.NextDouble();
                double w=6+rng.NextDouble()*(42+f*92);
                dc.DrawRectangle(light,null,new Rect(960+(rng.NextDouble()-.5)*(90+f*242)-w/2,790+f*f*222,w,.6+f*1.6));
            }
            Shape(dc,"M0,403 L124,498 173,490 325,622 399,602 504,688 527,677 696,782 823,802 632,814 0,859 Z",Ramp("071223","143A4C",60));
            Shape(dc,"M1920,380 L1734,545 1708,515 1510,677 1446,651 1326,758 1243,751 1103,810 1396,816 1920,906 Z",Ramp("121835","0E2B43",130));
            Shape(dc,"M399,602 L504,688 443,659 462,678 Z M527,677 L696,782 585,737 Z M1446,651 L1326,758 1395,708 1385,727 Z M1708,515 L1510,677 1594,624 1618,604 1615,616 Z",Solid("253394AC"));
            Shape(dc,"M0,510 L126,568 312,726 398,698 525,772 627,810 730,831 451,866 0,942 Z",Solid("081726"));
            Shape(dc,"M1920,535 L1802,624 1711,631 1610,730 1547,695 1441,756 1350,814 1204,852 1644,910 1920,918 Z",Solid("081528"));
            Shape(dc,"M0,666 L156,772 256,793 345,839 792,921 0,969 Z M1920,699 L1697,817 1515,846 1256,917 1920,977 Z",Solid("050F1B"));
            Shape(dc,"M0,848 L366,912 770,1007 1181,986 1652,913 1920,819 V1080 H0 Z",Solid("040A14"));
            dc.DrawRectangle(Ramp("00030A15","E3020711",90),null,new Rect(0,871,1920,209));
        }
        static WpfPath Glyph(Canvas parent,string geometry,Brush fill,double x,double y){
            var path=new WpfPath{Data=Geometry.Parse(geometry),Fill=fill};
            Canvas.SetLeft(path,x);Canvas.SetTop(path,y);parent.Children.Add(path);
            return path;
        }
        static TimeSpan Ms(int value){return TimeSpan.FromMilliseconds(value);}
        void Tween(UIElement target,DependencyProperty property,int fromMs,int toMs,double from,double to){
            var a=new DoubleAnimation(from,to,new Duration(Ms(toMs-fromMs))){
                BeginTime=Ms(fromMs),EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}
            };
            Storyboard.SetTarget(a,target);
            Storyboard.SetTargetProperty(a,property==UIElement.OpacityProperty?new PropertyPath(property):
                new PropertyPath("(0).(1)",UIElement.RenderTransformProperty,property));
            story.Children.Add(a);
        }
        void Show(UIElement element,int at,int length,double opacity){
            element.Opacity=0;
            Tween(element,UIElement.OpacityProperty,at,at+length,0,opacity);
        }
        internal void Build(){
            layer=new Grid{ClipToBounds=true,IsHitTestVisible=false,Focusable=false,Background=Solid("040A15")};
            Grid.SetRowSpan(layer,128);Grid.SetColumnSpan(layer,128);Panel.SetZIndex(layer,3100);
            var sky=new Canvas{Width=1920,Height=1080};
            layer.Children.Add(new Viewbox{Child=sky,Stretch=Stretch.UniformToFill,
                HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center});
            bool custom=SelectedIntro129()==1;
            string primary=Skin62.accent.Substring(1),secondary=Skin62.second.Substring(1);
            var art=owner==null||owner.skies120==null?null:owner.skies120[owner.skyBits120&3];
            if(custom&&art!=null&&(owner.skyBits120&3)!=0)art=null;
            if(art!=null){
                int n=owner.skyBits120&3;
                string hue=new[]{"FFB66F","60FFE0","FF8470"}[n];
                // Keep the logo over the dark side, with a real panoramic horizon at right.
                var universe=Plane(sky,delegate(DrawingContext dc){
                    dc.DrawImage(art,new Rect(-87,148,2180,823));
                    dc.DrawRectangle(Ramp("040A15","00040A15",90),null,new Rect(0,140,1920,210));
                    dc.DrawRectangle(Ramp("00040A15","FD040A15",90),null,new Rect(0,786,1920,194));
                    Glow(dc,930,490,427,435,"DD030815");
                });
                Show(universe,0,630,1);
                if(n==0){
                    var matter=owner.plasma151;
                    if(matter!=null){
                        // Register to the projected centre of the lens in the panoramic plane.
                        var maskGas=new Grid{Width=675,Height=675};
                        var falloff=Ramp("FFFFFF","00FFFFFF",90);
                        falloff.GradientStops.Add(new GradientStop(C("FFFFFF"),.31));
                        falloff.GradientStops.Add(new GradientStop(C("00FFFFFF"),.54));
                        maskGas.OpacityMask=falloff;
                        var gas=new Image{Width=675,Height=675,Source=matter,RenderTransform=new RotateTransform(0,337.5,337.5)};
                        Canvas.SetLeft(maskGas,1179.7);Canvas.SetTop(maskGas,194.2);
                        maskGas.Children.Add(gas);sky.Children.Add(maskGas);Show(gas,0,440,.9);
                        Tween(gas,RotateTransform.AngleProperty,0,1760,-36,19);
                    }
                    // Perspective expansion in screen space: the nearest specks
                    // describe longer arcs of travel from the same vanishing point.
                    var rng=new Random(151);
                    for(int z=0;z<3;z++){
                        var dust=Plane(sky,delegate(DrawingContext dc){
                            var pen=new Pen(Solid(z==0?"6DD2E8FF":z==1?"9FC1FFFF":"ADFBD59E"),.68+z*.38);
                            for(int j=0;j<120-z*36;j++){
                                var x=rng.Next(-1450,510);var y=rng.Next(-518,557);
                                if(x*x+y*y<60500)continue;
                                var stretch=1+(.001+z*z*.003)*rng.NextDouble();
                                dc.DrawLine(pen,new Point(1517+x,532+y),new Point(1517+x*stretch,532+y*stretch));
                            }
                        });
                        dust.RenderTransform=new ScaleTransform(1,1,1517,532);
                        Tween(dust,ScaleTransform.ScaleXProperty,0,1700,.82,1.03+.17*z);
                        Tween(dust,ScaleTransform.ScaleYProperty,0,1700,.82,1.03+.17*z);
                        Show(dust,0,435,.88);
                    }
                    if(custom){
                        var aurora=Plane(sky,delegate(DrawingContext dc){
                            Glow(dc,371,217,732,281,"65"+primary);
                            Glow(dc,604,894,797,224,"6F"+secondary);
                        });
                        aurora.RenderTransform=new TranslateTransform();
                        Tween(aurora,TranslateTransform.XProperty,0,1690,-274,0);
                        Show(aurora,75,712,.93);
                    }
                }
                var sweep=Plane(sky,delegate(DrawingContext dc){
                    Glow(dc,1160,532,820,7,"CC"+hue);
                    Glow(dc,1110,530,600,130,"55"+hue);
                    Glow(dc,1230,530,340,3,"E8FFFFEF");
                });
                glow=sweep;
                sweep.RenderTransform=new TranslateTransform(-490,0);
                Tween(sweep,TranslateTransform.XProperty,70,1380,-490,330);
                Show(sweep,70,565,.92);
                Tween(sweep,UIElement.OpacityProperty,635,1500,.92,.05);
            }else{
            Plane(sky,Night);
            var lights=Plane(sky,custom?(Action<DrawingContext>)delegate(DrawingContext dc){
                Glow(dc,530,484,808,600,"99"+primary);
                Glow(dc,1380,594,760,491,"85"+secondary);
                for(int j=0;j<13;j++){
                    var path=new StreamGeometry();
                    using(var ctx=path.Open()){
                        ctx.BeginFigure(new Point(-120,527+j*32),false,false);
                        ctx.BezierTo(new Point(660,62+j*11),new Point(1340,1140-j*10),new Point(2090,240+j*26),true,false);
                    }
                    path.Freeze();
                    dc.DrawGeometry(null,new Pen(Ramp("63"+primary,"91"+secondary,28),2),path);
                }
            }:Aurora);
            lights.RenderTransform=new TranslateTransform(0,72);
            Tween(lights,TranslateTransform.YProperty,0,1400,72,0);
            Tween(lights,UIElement.OpacityProperty,0,935,.13,1);
            if(!custom)Plane(sky,Valley);
            glow=lights;
            }
            var brand=new Canvas{Width=1920,Height=1080};
            if(art!=null){Canvas.SetLeft(brand,-400);Canvas.SetTop(brand,64);}
            sky.Children.Add(brand);
            brand.RenderTransform=new TranslateTransform(0,34);
            Tween(brand,TranslateTransform.YProperty,302,825,34,0);
            string[] top={"CBFFFA","AAFFF6","A1F6FF"},bottom={"2AF2CE","33DCDD","62A6FF"};
            for(int i=0;i<3;i++){
                int delay=32+i*92;
                var face=Ramp(top[i],custom?(i==2?primary:secondary):bottom[i],98);
                face.GradientStops.Add(new GradientStop(C(i==2?"66D3FF":"48FFE3"),.54));
                var slat=new Canvas{RenderTransform=new TranslateTransform(-55,135)};
                brand.Children.Add(slat);
                var bar=Glyph(slat,"M0,192 L78,0 H138 L60,192 Z",face,795+i*96,316);
                Tween(slat,TranslateTransform.XProperty,delay,delay+485,-55,0);
                Tween(slat,TranslateTransform.YProperty,delay,delay+485,135,0);
                Show(bar,delay,310,1);
                var shine=Glyph(slat,"M0,192 L78,0 H138 L135,5 H81 Z",Solid("BDFFFFFF"),795+i*96,316);
                Show(shine,delay+120,310,1);
            }
            // A soft travelling highlight is clipped to the three settled bars.
            var mask=new Canvas{Width=330,Height=192,Clip=Geometry.Parse(
                "M0,192 L78,0 H138 L60,192 Z M96,192 L174,0 H234 L156,192 Z M192,192 L270,0 H330 L252,192 Z")};
            Canvas.SetLeft(mask,795);Canvas.SetTop(mask,316);brand.Children.Add(mask);
            var band=Ramp("00FFFFFF","00FFFFFF",21);
            band.GradientStops.Add(new GradientStop(C("70FFFFFF"),.55));
            var glint=new Border{Width=195,Height=192,Background=band,RenderTransform=new TranslateTransform(-197,0)};
            mask.Children.Add(glint);
            Tween(glint,TranslateTransform.XProperty,704,1320,-197,338);
            // Original geometric wordmark, independent of fonts and locale.
            const string word="M0,0 H11 V51 H46 V61 H0 Z "+
                "M86,0 H97 V35 C97,59 131,59 131,35 V0 H142 V35 C142,73 86,73 86,35 Z "+
                "M186,61 V0 H198 L220,34 L242,0 H254 V61 H243 V18 L220,52 L197,18 V61 Z "+
                "M291,61 L317,0 H330 L356,61 H344 L338,46 H309 L303,61 Z M313,36 H334 L323.5,11 Z";
            var title=Glyph(brand,word,Solid("F3FFFF"),782,566);
            title.RenderTransform=new TranslateTransform(0,29);
            Tween(title,TranslateTransform.YProperty,410,880,29,0);
            Show(title,410,448,1);
            Tween(brand,UIElement.OpacityProperty,1270,1590,1,0);
            Tween(layer,UIElement.OpacityProperty,1350,1760,1,0);
        }
    }
}
