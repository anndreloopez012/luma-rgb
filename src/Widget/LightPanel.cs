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
    sealed partial class LightPanel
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
        internal readonly Button[] PadKeys = new Button[4];
        static readonly string[] Profiles={"xbox","ps","switch","auto"};
        static readonly string[] PadNames={"Xbox","PS","Switch","Auto"};
        static readonly string[] PadHelp={
            "Xbox · Arriba Y, derecha B, abajo A, izquierda X.",
            "PlayStation · Arriba triángulo, derecha círculo, abajo cruz, izquierda cuadrado.",
            "Switch · Arriba X, derecha A, abajo B, izquierda Y.",
            "Auto · Usar la configuración de cada juego."
        };
        readonly Grid pads=new Grid();
        readonly Border[] padTiles=new Border[4];
        readonly TextBlock[] padLabels=new TextBlock[4];
        readonly FrameworkElement[] padSymbols=new FrameworkElement[4];
        readonly TextBlock padHint=Text("",12);
        readonly Border chipBox=new Border{Background=Ink(0x222539),CornerRadius=new CornerRadius(14),VerticalAlignment=VerticalAlignment.Center};
        readonly Viewbox mark=new Viewbox{Width=26,Height=19,Margin=new Thickness(0,0,7,0)};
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
        readonly string state, command, padState, padCommand, lookFile,device63;
        string current63="";
        DateTime lookStamp;
        int panelAccent=0xbdaaff,panelSecond=0x81f4e1,panelBase=0x121423;
        readonly Action<string> log;
        string last;
        DateTime pending, stamp;
        int hue=0x6755ff, mode=2;
        bool offline=true, compact;
        bool hasPad,padError;
        string activePad,requested;
        DateTime padStamp,padSent,invalidSince;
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
            Col(header,0);Col(header);Col(header,0);Col(header,0);
            var brand=new StackPanel{Orientation=Orientation.Horizontal};
            var logo=new Canvas{Width=29,Height=18};
            for(int i=0;i<3;i++){
                var slash=new Border{Width=5.5,Height=18,Background=Blend(0xaffff4,i==2?0x64adff:0x47ead4),
                    RenderTransform=new SkewTransform{AngleX=-21}};
                Canvas.SetLeft(slash,7+i*8);logo.Children.Add(slash);
            }
            mark.Child=logo;brand.Children.Add(mark);
            brand.Children.Add(word);
            Add(header,brand,0);
            Add(header,Ribbon(),1);
            var swatch=new StackPanel{Orientation=Orientation.Horizontal};
            dot.Margin=new Thickness(0,0,7,0);
            swatch.Children.Add(dot);swatch.Children.Add(chip);
            padHint.Margin=new Thickness(0,0,10,0);padHint.Visibility=Visibility.Collapsed;
            Add(header,padHint,2);
            chipBox.Child=swatch;Add(header,chipBox,3);
            AutomationProperties.SetLiveSetting(chip,Windows.UI.Xaml.Automation.Peers.AutomationLiveSetting.Polite);
            AutomationProperties.SetLiveSetting(padHint,Windows.UI.Xaml.Automation.Peers.AutomationLiveSetting.Polite);
        }

        internal LightPanel(string dir,Action<string> report) {
            lookFile=Path.Combine(dir,"look62.txt");device63=Path.Combine(dir,"device63.txt");
            state=Path.Combine(dir,"state.txt");command=Path.Combine(dir,"click.txt");log=report;
            padState=Path.Combine(dir,"pad61.txt");padCommand=Path.Combine(dir,"padclick61.txt");
            Root.Background=Blend(0x132637,0x0c1120);
            Root.XYFocusKeyboardNavigation=Windows.UI.Xaml.Input.XYFocusKeyboardNavigationMode.Enabled;
            Row(Root,0.85);Row(Root,1);Row(Root,1);Row(Root,0);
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
            PadRow();
            BuildAudio113(dir);
            Root.SizeChanged+=(s,e)=>Resize(e.NewSize.Width,e.NewSize.Height);
            Resize(430,170);
            Paint();
            Poll();
        }
        void Resize(double width,double height) {
            compact=height<139;
            double pad=width<380?6:10;
            double top=hasPad?(compact?1:4):(compact?4:6);
            double bottom=hasPad?(compact?1:6):(compact?4:9);
            Root.Padding=new Thickness(pad,top,pad,bottom);
            header.Margin=new Thickness(6,0,6,0);
            header.Visibility=audioOpen?Visibility.Collapsed:Visibility.Visible;
            ResizeAudio113(width,height);
            bool tiny=hasPad&&compact;
            double cap=hasPad?Math.Max(20,Math.Min(34,Math.Floor(height*0.19))):0;
            if(tiny)cap=Math.Min(cap,Math.Max(20,height-92));
            Root.RowDefinitions[0].Height=hasPad?new GridLength(cap):new GridLength(compact?0.68:0.85,GridUnitType.Star);
            Root.RowDefinitions[3].Height=new GridLength(hasPad?1:0,GridUnitType.Star);
            word.FontSize=tiny?14:hasPad?17:19;mark.Width=tiny?19:26;mark.Height=tiny?13:19;
            chipBox.Padding=new Thickness(tiny?6:10,tiny?1:3,tiny?6:10,tiny?1:3);
            chip.FontSize=padHint.FontSize=tiny?11:12;
            if(hasPad){
                chipBox.Measure(new Size(1000,100));
                word.Measure(new Size(1000,100));
                padHint.MaxWidth=Math.Max(48,width-2*pad-12-mark.Width-7-word.DesiredSize.Width-10-chipBox.DesiredSize.Width-AudioOpen.Width-8);
                padHint.TextTrimming=TextTrimming.CharacterEllipsis;
            }
            double row=hasPad?(height-top-bottom-cap)/3:(height-top-bottom)/(compact?2.68:2.85);
            double size=Math.Min(39,Math.Min((width-2*pad)/10-2,row-(tiny?2:5)));
            foreach(var r in rings) r.Width=r.Height=Math.Max(19,Math.Floor(size));
            for(int i=0;i<13;i++){
                double h=i<10?0:3;
                Keys[i].Margin=new Thickness(h,tiny?0:2,h,tiny?0:2);
                if(i>=10)tiles[i-10].Margin=tiny?new Thickness(0,1,0,1):new Thickness(0);
            }
            for(int i=0;i<3;i++) {
                // Keep room for system text scaling and the full mode label.
                double available=(width-2*pad)*(i==2?1.44:i==1?1.12:1)/3.56-14;
                labels[i].FontSize=width<390?12:14;
                labels[i].Measure(new Size(1000,100));
                icons[i].Visibility=labels[i].DesiredSize.Width+23<=available?Visibility.Visible:Visibility.Collapsed;
                if(labels[i].DesiredSize.Width>available) labels[i].FontSize=Math.Max(10,labels[i].FontSize*available/labels[i].DesiredSize.Width);
            }
            if(hasPad)for(int i=0;i<4;i++){
                PadKeys[i].Margin=new Thickness(3,tiny?0:2,3,tiny?0:2);
                padTiles[i].Margin=tiny?new Thickness(0,1,0,1):new Thickness(0);
                padLabels[i].FontSize=width<400?12:13;
                padLabels[i].Measure(new Size(1000,100));
                double available=(width-2*pad)*(i==1?0.84:i==2?1.16:1)/4-13;
                double h=Math.Min(35,Math.Max(22,row-(tiny?8:12)));
                padSymbols[i].Height=h;
                padSymbols[i].Width=Math.Min(i==3?18:h*1.07,Math.Max(21,available-padLabels[i].DesiredSize.Width-4));
            }
        }
        static FrameworkElement PadSymbol(int index) {
            if(index==3)return new Viewbox{Child=new FontIcon{FontFamily=new FontFamily("Segoe MDL2 Assets"),
                Glyph="\uE895",FontSize=20,Foreground=Ink(0x91eadb)}};
            // Top, right, bottom, left. Draw the four PS marks with geometry so
            // they do not depend on the machine's emoji or fallback fonts.
            var face=new Canvas{Width=36,Height=34};
            string letters=index==2?"XABY":"YBAX";
            int[] ink=index==0?new[]{0xffd875,0xff898c,0x87f0ac,0x86caff}:
                index==1?new[]{0x71ffdb,0xff898c,0x90caff,0xf5a8ff}:new[]{0xf3f6ff,0xff9296,0xf3f6ff,0x92e2ff};
            for(int n=0;n<4;n++){
                FrameworkElement symbol;
                if(index==1){
                    if(n==1)symbol=new Ellipse{Height=9,Width=9,Stroke=Ink(ink[n]),StrokeThickness=1.9};
                    else if(n==3)symbol=new Border{Width=9,Height=9,BorderThickness=new Thickness(1.9),BorderBrush=Ink(ink[n])};
                    else if(n==0){
                        var t=new Polyline{Stroke=Ink(ink[n]),StrokeThickness=1.8};
                        t.Points.Add(new Point(5,1));t.Points.Add(new Point(10,10));
                        t.Points.Add(new Point(0,10));t.Points.Add(new Point(5,1));symbol=t;
                    }else{
                        var cross=new Grid{Width=10,Height=10};
                        for(int k=0;k<2;k++)cross.Children.Add(new Border{Height=2.2,Width=12,Background=Ink(ink[n]),
                            RenderTransformOrigin=new Point(.5,.5),RenderTransform=new RotateTransform{Angle=k==0?45:-45}});
                        symbol=cross;
                    }
                }else{
                    var glyph=Text(letters[n].ToString(),13);
                    glyph.IsTextScaleFactorEnabled=false;glyph.FontWeight=Windows.UI.Text.FontWeights.Bold;
                    glyph.Foreground=Ink(ink[n]);glyph.HorizontalAlignment=HorizontalAlignment.Center;
                    symbol=glyph;
                }
                var cell=new Grid{Width=14,Height=16};
                cell.Children.Add(symbol);
                Canvas.SetLeft(cell,n==1?22:n==3?0:11);Canvas.SetTop(cell,n==0?-2:n==2?20:9);
                face.Children.Add(cell);
            }
            return new Viewbox{Child=face,Stretch=Stretch.Uniform};
        }
        void PadRow(){
            Add(Root,pads,0,3);
            pads.Visibility=Visibility.Collapsed;
            for(int i=0;i<4;i++){
                int index=i;
                Col(pads,i==1?0.84:i==2?1.16:1);
                var key=PadKeys[i]=new Button{Padding=new Thickness(0),BorderThickness=new Thickness(0),
                    CornerRadius=new CornerRadius(10),MinHeight=0,MinWidth=0,TabIndex=13+i,UseSystemFocusVisuals=true,
                    HorizontalAlignment=HorizontalAlignment.Stretch,VerticalAlignment=VerticalAlignment.Stretch,
                    HorizontalContentAlignment=HorizontalAlignment.Stretch,VerticalContentAlignment=VerticalAlignment.Stretch,
                    FocusVisualMargin=new Thickness(-1),FocusVisualPrimaryBrush=Ink(0xffffff),FocusVisualSecondaryBrush=Ink(0x16253b),
                    Background=new SolidColorBrush(Windows.UI.Colors.Transparent)};
                string help=PadHelp[i]+(i==3?"":" Hasta Auto.");
                AutomationProperties.SetName(key,help);
                ToolTipService.SetToolTip(key,help);
                var line=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center,
                    HorizontalAlignment=HorizontalAlignment.Center};
                padSymbols[i]=PadSymbol(i);
                padLabels[i]=Text(PadNames[i],13);
                padLabels[i].Margin=new Thickness(4,0,0,0);
                line.Children.Add(padSymbols[i]);line.Children.Add(padLabels[i]);
                key.Content=padTiles[i]=new Border{BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(10),
                    Child=line,IsHitTestVisible=false};
                Add(pads,key,i);
                key.XYFocusUp=Keys[Math.Min(12,10+i)];
                if(i>0){key.XYFocusLeft=PadKeys[i-1];PadKeys[i-1].XYFocusRight=key;}
                key.Click+=(s,e)=>ChoosePad(index);
                key.PointerEntered+=(s,e)=>key.Opacity=.83;
                key.PointerExited+=(s,e)=>key.Opacity=1;
                key.PointerCaptureLost+=(s,e)=>key.Opacity=1;
            }
        }
        void DisplayPad(bool visible){
            if(hasPad==visible)return;
            hasPad=visible;
            if(!visible){
                foreach(var key in PadKeys)if(key.FocusState!=FocusState.Unfocused){FocusMode();break;}
                requested=activePad=null;padError=false;
            }
            pads.Visibility=visible&&!audioOpen?Visibility.Visible:Visibility.Collapsed;
            padHint.Visibility=visible?Visibility.Visible:Visibility.Collapsed;
            for(int i=0;i<3;i++)Keys[i+10].XYFocusDown=visible?PadKeys[i]:null;
            Resize(Root.ActualWidth>0?Root.ActualWidth:442,Root.ActualHeight>0?Root.ActualHeight:176);
        }
        void ChoosePad(int index){
            if(!hasPad||index<0||index>=Profiles.Length)return;
            try{
                var now=DateTime.UtcNow;
                padStamp=File.GetLastWriteTimeUtc(padState);
                File.WriteAllText(padCommand,now.Ticks.ToString(CultureInfo.InvariantCulture)+" "+Profiles[index]);
                requested=Profiles[index];padSent=now;padError=false;
            }catch(Exception ex){log(ex.GetType().Name);requested=null;padError=true;}
            PaintPad();
        }
        internal static bool ValidPad(string id){
            return id=="xbox"||id=="ps"||id=="switch"||id=="custom";
        }
        void PollPad(){
            var now=DateTime.UtcNow;
            try{
                var file=new FileInfo(padState);
                if(file.Exists&&file.Length>=2&&file.Length<=16){
                    var updated=file.LastWriteTimeUtc;
                    if(hasPad&&updated==padStamp){
                        invalidSince=default(DateTime);
                        if(requested!=null&&(now-padSent).TotalSeconds>=2.5){
                            requested=null;padError=true;PaintPad();
                        }
                        return;
                    }
                    var profile=File.ReadAllText(padState).Trim();
                    if(ValidPad(profile)){
                        invalidSince=default(DateTime);
                        DisplayPad(true);
                        padStamp=updated;activePad=profile;
                        if(requested==null||requested=="auto"||requested==profile){requested=null;padError=false;}
                        else if((now-padSent).TotalSeconds>=2.5){requested=null;padError=true;}
                        PaintPad();return;
                    }
                }
            }catch(IOException){}catch(UnauthorizedAccessException){}
            // Ignore a partially written update, but don't expose these
            // controls with an old or incompatible desktop application.
            if(!hasPad)return;
            if(invalidSince==default(DateTime))invalidSince=now;
            if((now-invalidSince).TotalSeconds>=2.5)DisplayPad(false);
        }
        void PaintPad(){
            string layout=activePad=="xbox"?"Xbox":activePad=="ps"?"PS":activePad=="switch"?"Switch":"Propio";
            bool single=current63.EndsWith("-one",StringComparison.Ordinal);
            bool shared=current63.EndsWith("-two",StringComparison.Ordinal);
            string device=single||shared?current63.Substring(0,current63.Length-4):current63;
            string live=device=="forced"?"Xbox · auto":device=="xbox"?"Xbox · XInput":device=="ps"?"DualShock 4":device=="switch"?"Nintendo":device=="native"?"Original":device=="none"?"Sin mando":device=="wait"?"Cambiando…":device=="error"?"Revisar mando":"";
            if(single||shared)live=(device=="ps"?"PS":"Xbox")+(shared?" · Doble":" · Única");
            padHint.Text=padError?"Sin respuesta":requested!=null?"Aplicando mando…":live==""?"Mando · "+layout:live;
            padHint.Foreground=Ink(padError||shared?0xffc483:panelSecond);
            AutomationProperties.SetName(padHint,padHint.Text+(padError||requested!=null?"":(device=="forced"?" · Automático":"")+(shared?" · El juego puede ver dos entradas":single?" · HidHide confirmó una entrada":"")));
            for(int i=0;i<4;i++){
                bool on=!padError&&requested==null&&Profiles[i]==activePad;
                bool wait=Profiles[i]==requested;
                var tile=padTiles[i];
                tile.BorderBrush=Ink(on?panelSecond:wait?0xffc483:0x39445b);
                tile.Background=on?Blend(Tint62(panelSecond,panelBase,34),Tint62(panelSecond,panelBase,16)):Blend(0x1a2839,0x151e30);
                padLabels[i].Foreground=Ink(on?Tint62(panelSecond,0xffffff,59):0xedf3ff);
                AutomationProperties.SetItemStatus(PadKeys[i],on?"En uso":wait?"Aplicando":"");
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
        static int Tint62(int color,int mix,int weight){
            int value=0;
            for(int n=0;n<=16;n+=8)value|=((((color>>n)&255)*weight+((mix>>n)&255)*(100-weight))/100)<<n;
            return value;
        }
        void ReadLook62(){
            try{
                var f=new FileInfo(lookFile);
                if(!f.Exists||f.Length<20||f.Length>120||lookStamp==f.LastWriteTimeUtc)return;
                var parts=File.ReadAllText(lookFile).Trim().Split(' ');
                int[] parsed=new int[3];
                if(parts.Length!=6)return;
                for(int n=0;n<3;n++)if(parts[n].Length!=6||!int.TryParse(parts[n],NumberStyles.HexNumber,CultureInfo.InvariantCulture,out parsed[n]))return;
                panelAccent=parsed[0];panelSecond=parsed[1];panelBase=parsed[2];lookStamp=f.LastWriteTimeUtc;
                Root.Background=Blend(Tint62(panelAccent,panelBase,8),panelBase);
                Paint();if(hasPad)PaintPad();PaintAudio113();
            }catch(IOException){}catch(UnauthorizedAccessException){}
        }
        internal void Poll() {
            ReadLook62();
            try{var info=new FileInfo(device63);if(info.Exists&&info.Length<=16){var next=File.ReadAllText(device63).Trim();if(next!=current63){current63=next;if(hasPad)PaintPad();}}}catch(IOException){}catch(UnauthorizedAccessException){}
            PollPad();
            if(audioOpen)PollAudio113();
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
            light.GradientStops[1].Color=ColorOf(mode==2?panelSecond:mode==1?Tint62(panelAccent,panelSecond,50):panelAccent);
            if(Root.ActualWidth>0)Resize(Root.ActualWidth,Root.ActualHeight);
            for(int i=0;i<13;i++) {
                bool on=(!offline||pending!=default(DateTime))&&(i<10?Colors[i]==hue:i-10==mode);
                AutomationProperties.SetItemStatus(Keys[i],on?(confirmed?"Seleccionado":"Aplicando"):"");
                if(i<10) {
                    rings[i].BorderBrush=Ink(on?0xffffff:0x22253a);
                    ticks[i].Visibility=on?Visibility.Visible:Visibility.Collapsed;
                } else {
                    int k=i-10;
                    tiles[k].Background=on?Blend(Tint62(panelAccent,panelBase,58),Tint62(panelAccent,panelBase,36)):Blend(0x292b43,0x1f2334);
                    tiles[k].BorderBrush=Ink(on?panelAccent:0x383e57);
                    labels[k].Foreground=Ink(on?0xffffff:0xdbe0f1);
                    ((FontIcon)icons[k]).Foreground=Ink(on?0xffffff:new[]{0xffcd93,0x8fcdff,0x87edd9}[k]);
                }
            }
        }
    }
}
