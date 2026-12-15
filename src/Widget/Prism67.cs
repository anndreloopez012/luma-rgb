using System;
using Windows.Foundation;
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Media.Animation;
using Windows.UI.Xaml.Shapes;

namespace LumaPanel
{
    // Small XAML primitives keep the widget independent of external imagery,
    // compositing effects and display density. No per-frame timers.
    sealed partial class LightPanel
    {
        readonly Border[] jewels=new Border[10], glints=new Border[10];
        readonly Border[] modePins=new Border[3], padPins=new Border[4], speakerBadges=new Border[4];
        readonly FrameworkElement[] soundLines=new FrameworkElement[4];
        readonly Border rail=new Border {CornerRadius=new CornerRadius(14),IsHitTestVisible=false};
        readonly Border line67=new Border {Height=1,VerticalAlignment=VerticalAlignment.Top,Opacity=.7,IsHitTestVisible=false};
        readonly Border signal67=new Border {Width=6,Height=6,CornerRadius=new CornerRadius(3),Margin=new Thickness(9,0,0,0),VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Left};
        static LinearGradientBrush Prism(int start,int center,int end,double split=.49){
            var brush=new LinearGradientBrush{StartPoint=new Point(0,.08),EndPoint=new Point(.93,1)};
            brush.GradientStops.Add(new GradientStop{Color=ColorOf(start),Offset=0});
            brush.GradientStops.Add(new GradientStop{Color=ColorOf(center),Offset=split});
            brush.GradientStops.Add(new GradientStop{Color=ColorOf(end),Offset=1});
            return brush;
        }
        static SolidColorBrush Glass(int color,int alpha){
            return new SolidColorBrush(Color.FromArgb((byte)alpha,(byte)(color>>16),(byte)(color>>8),(byte)color));
        }
        static void Place(Canvas c,FrameworkElement e,double x,double y){
            Canvas.SetLeft(e,x);Canvas.SetTop(e,y);c.Children.Add(e);
        }
        static FrameworkElement Trace(Brush brush,double size,params double[] points){
            var curve=new Polyline{Stroke=brush,StrokeThickness=size,StrokeLineJoin=PenLineJoin.Round,
                StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round};
            for(int i=0;i<points.Length;i+=2)curve.Points.Add(new Point(points[i],points[i+1]));
            return curve;
        }
        static FrameworkElement ModeIcon67(int mode){
            var canvas=new Canvas{Width=26,Height=24};
            if(mode==0){
                var sun=Blend(0xfff0a8,0xffa364);
                Place(canvas,new Ellipse{Width=12,Height=12,Fill=sun},7,6);
                for(int i=0;i<8;i++){
                    double a=i*Math.PI/4,x=Math.Cos(a),y=Math.Sin(a);
                    canvas.Children.Add(Trace(sun,2,13+x*8.8,12+y*8.8,13+x*10.8,12+y*10.8));
                }
            }else if(mode==1){
                var casing=Blend(0xa8fff8,0xbca8ff);
                Place(canvas,new Border{Width=23,Height=15,CornerRadius=new CornerRadius(3),BorderBrush=casing,
                    BorderThickness=new Thickness(1.7),Padding=new Thickness(1.4),Child=new Border{CornerRadius=new CornerRadius(1.2),
                        Background=Prism(0x8052eb,0x659cf4,0x72ffde,.48)}},1.5,2.5);
                canvas.Children.Add(Trace(casing,1.8,13,18,13,20.8));
                canvas.Children.Add(Trace(casing,1.8,8,21,18,21));
            }else{
                var metal=Blend(0xa3ffe9,0x64ecda);
                canvas.Children.Add(Trace(metal,1.9,9,5.5,6,5.5,4,7.2,1.5,16.2,2.1,18.1,4,19,6,18,9,14.5,17,14.5,20,18,22,19,
                    24,18,24.5,16,22,7.2,20,5.5,9,5.5));
                canvas.Children.Add(Trace(metal,1.7,6.2,10.5,10.4,10.5));
                canvas.Children.Add(Trace(metal,1.7,8.3,8.4,8.3,12.6));
                Place(canvas,new Ellipse{Width=2.7,Height=2.7,Fill=Ink(0xffdda0)},15.3,10.3);
                Place(canvas,new Ellipse{Width=2.7,Height=2.7,Fill=Ink(0xfca9cc)},18.2,7.7);
            }
            return new Viewbox{Child=canvas,Width=22,Height=21,Stretch=Stretch.Uniform,Margin=new Thickness(0,0,6,0)};
        }

        // A restrained contour echoes the desktop spectrum and profile graph.
        static FrameworkElement Contour67(Brush brush,int waves,double alpha){
            var canvas=new Canvas{Width=256,Height=68};
            for(int n=0;n<waves;n++){
                var curve=new Polyline{Stroke=brush,StrokeThickness=n==0?1.5:1.0,Opacity=alpha*(1-.74*n/waves)};
                for(int p=0;p<=64;p++){
                    double t=(double)p/64;
                    double y=34+Math.Sin(t*Math.PI)*(23*Math.Sin(8.8*t+.19*n+.2)+
                        (n-waves*.5)*1.65*Math.Cos(3.1*t));
                    curve.Points.Add(new Point(4*p,y));
                }
                canvas.Children.Add(curve);
            }
            return new Viewbox{Child=canvas,Stretch=Stretch.Fill,IsHitTestVisible=false};
        }
        void Base67(){
            Grid.SetRowSpan(line67,4);
            Root.Children.Add(line67);
            var sky=Contour67(light,9,.75);
            wave129=sky;
            sky.Margin=new Thickness(6,0,7,0);
            Add(header,sky,1);
            Grid.SetColumnSpan(rail,4);
            Add(pads,rail,0);
        }
        void Palette67(){
            int tint=offline?panelAccent:hue;
            Root.Background=Prism(Tint62(panelAccent,panelBase,17),Tint62(panelBase,0x050815,73),
                Tint62(panelSecond,panelBase,10),.54);
            line67.Background=Prism(Tint62(panelSecond,panelBase,33),Tint62(tint,panelAccent,63),Tint62(panelAccent,panelBase,15));
            rail.Background=Blend(Tint62(panelBase,0x00030c,48),Tint62(panelBase,0x010510,80));
            chipBox.Background=Blend(Tint62(tint,panelBase,17),Tint62(tint,panelBase,7));
            chipBox.BorderThickness=new Thickness(1);
            chipBox.BorderBrush=Ink(Tint62(tint,panelBase,34));
            chip.Foreground=Ink(Tint62(tint,0xffffff,18));
        }
        static Brush Lacquer67(int color){
            return Prism(Tint62(color,0xffffff,70),color,Tint62(color,0x050c20,78),.43);
        }
        static Grid Layer67(FrameworkElement line,out Border indicator){
            var content=new Grid();
            var pin=indicator=new Border{Width=17,Height=2,CornerRadius=new CornerRadius(1),
                VerticalAlignment=VerticalAlignment.Bottom,HorizontalAlignment=HorizontalAlignment.Center,
                IsHitTestVisible=false,Margin=new Thickness(0,0,0,1)};
            content.Children.Add(line);content.Children.Add(pin);
            return content;
        }
        static DoubleAnimation Animate67(Storyboard sb,DependencyObject element,string property,
            double from,double to,int ms,bool transient=false) {
            var movement=new DoubleAnimation{From=from,To=to,Duration=new Duration(TimeSpan.FromMilliseconds(ms)),
                EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut},FillBehavior=transient?FillBehavior.Stop:FillBehavior.HoldEnd};
            Storyboard.SetTarget(movement,element);Storyboard.SetTargetProperty(movement,property);
            sb.Children.Add(movement);return movement;
        }
        // Motion stays inside the interactive bounds. Honor reduced motion and
        // animate child visuals only, never the navigation and hit-test boxes.
        void Respond67(Button button,FrameworkElement surface,double growth=1.015){
            var transform=new ScaleTransform();
            surface.RenderTransformOrigin=new Point(.5,.5);
            surface.RenderTransform=transform;
            Storyboard response=null;
            bool hover=false,pressed=false;
            Action update=()=>{
                var x=transform.ScaleX;
                if(response!=null){response.Stop();response=null;}
                if(!settings.AnimationsEnabled)return;
                double target=pressed ? .94 : (hover||button.FocusState==FocusState.Keyboard ? growth : 1);
                response=new Storyboard();
                int ms=pressed?65:150;
                Animate67(response,transform,"ScaleX",x,target,ms);
                Animate67(response,transform,"ScaleY",x,target,ms);
                response.Begin();
            };
            button.PointerEntered+=(s,e)=>{hover=true;update();};
            button.PointerExited+=(s,e)=>{hover=pressed=false;update();};
            button.PointerPressed+=(s,e)=>{pressed=true;update();};
            button.PointerReleased+=(s,e)=>{pressed=false;update();};
            button.PointerCaptureLost+=(s,e)=>{pressed=false;update();};
            button.GotFocus+=(s,e)=>update();
            button.LostFocus+=(s,e)=>{pressed=false;update();};
        }
        Storyboard slide67;
        void Reveal67(Grid surface,int direction){
            if(slide67!=null){slide67.Stop();slide67=null;}
            if(!settings.AnimationsEnabled)return;
            var motion=new TranslateTransform();
            surface.RenderTransform=motion;
            slide67=new Storyboard();
            Animate67(slide67,motion,"X",direction*8,0,165,true);
            Animate67(slide67,surface,"Opacity",.69,1,145,true);
            slide67.Begin();
        }
        void Emphasize67(FrameworkElement control){
            if(motion!=null){motion.Stop();motion=null;}
            if(!settings.AnimationsEnabled)return;
            motion=new Storyboard();
            Animate67(motion,control,"Opacity",.62,1,155,true);
            motion.Begin();
        }
    }
}
