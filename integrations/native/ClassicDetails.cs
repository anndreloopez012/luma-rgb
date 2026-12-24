using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Keys=System.Windows.Forms.Keys;
using Game=NativeLibrary159.Entry;
using Item=NativeCommunity160.Item;
using Result=NativeCommunity160.Result;
using Guide=Luz.Community156;

// Native adaptation of integrations/playnite/detail.cjs. A single scrolling
// surface owns the illustration and text. The command dock stays in view.
internal sealed partial class ClassicDetails {
    readonly Grid host;
    readonly Func<Game,string,ImageSource> art;
    readonly Action<Game,string> pick;
    readonly Action back;
    readonly Stack<Place> trail=new Stack<Place>();
    sealed class Place {
        internal string page;
        internal int at,filter;
        internal double top;
    }
    Place current;
    Game game;
    Luz.NativeOrder159 order;
    ClassicMetadata meta;
    Result awards,social;
    ImageSource wall,cover,logo;
    string notice="",article="",headline="",installStatus="";
    Guide[] guides;
    ClassicReader gallery;
    ClassicReader.SteamGuide guidePage;
    ClassicReader.OfflinePage guideFixture;
    ScrollViewer scroll;
    readonly System.Diagnostics.Stopwatch glide=new System.Diagnostics.Stopwatch();
    double fromOffset;
    CancellationTokenSource pending;
    int epoch;
    internal bool Active{get{return current!=null;}}
    bool Installed{get{return game!=null&&game.start!=null;}}
    bool Starred{get{return game!=null&&order!=null&&order.favorites.Contains(game.id);}}
    bool HasGuides{get{return game!=null&&game.source=="Steam"&&NativeCommunity160.SteamId(game.token);}}
    static readonly Brush Ink=ColorOf(0x060b12),Paper=ColorOf(0xf5fbff),Ice=ColorOf(0x84dfff),
        Mint=ColorOf(0x59f8dc),Muted=ColorOf(0xb8cfe1),Gold=ColorOf(0xffd888);
    internal ClassicDetails(Grid host,Func<Game,string,ImageSource> art,Action<Game,string> pick,Action back){
        this.host=host;this.art=art;this.pick=pick;this.back=back;
        host.Visibility=Visibility.Collapsed;
        host.PreviewMouseDown+=delegate{StopGlide();};
        host.Unloaded+=delegate{StopGlide();};
        host.PreviewMouseWheel+=delegate(object s,MouseWheelEventArgs e){
            if(!Active||gallery!=null||e.Delta==0||Keyboard.Modifiers!=ModifierKeys.None)return;
            e.Handled=true;
            if(scroll!=null)MoveScroll(-e.Delta*1.12);
            else Input(e.Delta>0?Keys.Up:Keys.Down);
        };
    }
    internal void Open(Game game,string page,Luz.NativeOrder159 order){
        Close();
        if(game==null&&page!="friends")return;
        this.game=game;this.order=order;
        if(page!="friends"&&page!="awards"&&page!="guides"&&page!="install")page="game";
        if(page=="install"&&(Installed||ClassicArchive.Info(game))||page=="guides"&&!HasGuides)page="game";
        host.Visibility=Visibility.Visible;
        host.Background=Ink;
        Show(new Place{page=page});
    }
    internal void Close(){
        StopGlide();
        Cancel();
        if(gallery!=null){gallery.Dispose();gallery=null;}
        guidePage=null;guideFixture=null;
        trail.Clear();current=null;game=null;order=null;scroll=null;
        awards=social=null;meta=null;guides=null;cover=wall=logo=null;icons.Clear();
        rows.Clear();listFor=null;Array.Clear(dockButtons,0,dockButtons.Length);
        article=headline=notice=installStatus="";guideHeadings.Clear();
        host.Children.Clear();host.Visibility=Visibility.Collapsed;
    }
    void Cancel(){
        epoch++;invoking=false;
        if(pending!=null){pending.Cancel();pending.Dispose();pending=null;}
    }
    void Go(string page){
        SaveScroll();trail.Push(current);
        Show(new Place{page=page});
    }
    void Back(){
        if(current.page=="article"){guidePage=null;article=headline="";guideHeadings.Clear();}
        if(trail.Count>0){Show(trail.Pop());return;}
        Close();if(back!=null)back();
    }
    void Choose(string action){
        var saved=game;
        if(action=="play"||action=="install-confirmed"||action=="xbox-confirmed")Close();
        if(pick!=null)pick(saved,action);
    }
    void SaveScroll(){if(scroll!=null&&current!=null&&!glide.IsRunning)current.top=scroll.VerticalOffset;}
    void StopGlide(){
        if(!glide.IsRunning)return;
        glide.Stop();CompositionTarget.Rendering-=GlideFrame;
    }
    void GlideFrame(object sender,EventArgs e){
        if(scroll==null||!scroll.IsVisible||current==null){StopGlide();return;}
        double remaining=Math.Max(0,1-glide.Elapsed.TotalMilliseconds/180.0);
        scroll.ScrollToVerticalOffset(current.top+(fromOffset-current.top)*remaining*remaining*remaining);
        if(remaining==0)StopGlide();
    }
    void MoveScroll(double n){
        if(scroll==null||scroll.ScrollableHeight<=0)return;
        fromOffset=scroll.VerticalOffset;
        // Same 180 ms cubic glide as DetailsInput. Queue repeated steps,
        // reverse immediately, and never animate behind a different page.
        var start=glide.IsRunning&&(current.top-fromOffset)*n>0?current.top:fromOffset;
        current.top=Math.Max(0,Math.Min(scroll.ScrollableHeight,start+n));
        if(current.page!="game"||Preview||!scroll.IsVisible||!SystemParameters.ClientAreaAnimation||
           SystemParameters.HighContrast||Math.Abs(current.top-fromOffset)<1){
            StopGlide();scroll.ScrollToVerticalOffset(current.top);return;
        }
        if(!glide.IsRunning)CompositionTarget.Rendering+=GlideFrame;
        glide.Restart();
    }
    void Show(Place place){
        Cancel();
        current=place;notice="";scroll=null;
        pending=new CancellationTokenSource();
        Draw(true);
        if(!Preview){
            int ticket=epoch;
            host.Dispatcher.BeginInvoke(new Action(()=>{
                if(ticket==epoch&&Active)Fetch(ticket,place,pending.Token);
            }));
        }
    }
    static ImageSource Frozen(ImageSource img){
        if(img==null||img.IsFrozen)return img;
        if(!img.CanFreeze)return null;
        img.Freeze();return img;
    }
    // Worker results are committed only to the page that requested them.
    // In particular, rapidly switching games cannot replace a newer header.
    async void Fetch(int ticket,Place place,CancellationToken token){
        var entry=game;
        bool needArt=entry!=null&&wall==null&&cover==null&&logo==null&&art!=null;
        string page=place.page;
        try{
            if(needArt){
                var pics=await Task.Run(()=>{
                    var result=new ImageSource[3];
                    int n=0;
                    foreach(string kind in new[]{"background","cover","logo"}){
                        token.ThrowIfCancellationRequested();
                        try{result[n]=Frozen(art(entry,kind));}catch{}
                        n++;
                    }
                    return result;
                },token);
                if(ticket!=epoch)return;
                wall=pics[0];cover=pics[1];logo=pics[2];Redraw();
            }
            if(page=="game"&&meta==null){
                var value=await Task.Run(()=>ClassicMetadata.Read(entry),token);
                if(ticket!=epoch)return;
                meta=value;Redraw();
            }
            if((page=="game"||page=="awards")&&awards==null){
                var data=await Task.Run(()=>ClassicCommunity.Awards(entry),token);
                if(ticket!=epoch)return;
                awards=data;
            }else if(page=="friends"&&social==null){
                var data=await Task.Run(()=>NativeCommunity160.Social(),token);
                if(ticket!=epoch)return;
                social=data;
            }else if(page=="install"&&installStatus==""){
                var status=await Task.Run(()=>NativeStores160.Status(entry),token);
                if(ticket!=epoch)return;
                installStatus=status;
            }else if(page=="guides"&&guides==null&&HasGuides){
                string id=entry.token;
                var data=await Task.Run(()=>{
                    var list=Guide.List(id,Guide.Fetch(id,"",true,token));
                    if(list.Count==0)list=Guide.List(id,Guide.Fetch(id,"",false,token));
                    return list.ToArray();
                },token);
                if(ticket!=epoch)return;
                guides=data;
            }else if(page=="article"){
                string id=entry.token;
                var guide=guides[trail.Peek().at];
                var value=await Task.Run(()=>new ClassicReader.SteamGuide(id,guide.id,guide.title,Guide.Fetch(id,guide.id,true,token)),token);
                if(ticket!=epoch)return;
                LoadGuide(value);
            }
            if(ticket==epoch)Redraw();
        }catch(OperationCanceledException){}
        catch(Exception){
            if(ticket!=epoch)return;
            notice="No se pudieron leer los datos. Vuelve a intentarlo con Y.";
            Redraw();
        }
    }
    void LoadGuide(ClassicReader.SteamGuide guide){
        if(!HasGuides||current==null||current.page!="article"||guides==null||trail.Count==0||trail.Peek().page!="guides"||
           trail.Peek().at>=guides.Length||guide.Id!=guides[trail.Peek().at].id||guide.App!=game.token)
            throw new InvalidOperationException("La guía no corresponde a la selección");
        guidePage=guide;
        article=!String.IsNullOrWhiteSpace(guide.Text)?guide.Text:guide.Pictures>0?
            "Esta guía usa imágenes. Pulsa "+Skin62.Button("X")+" para ver las ilustraciones.":
            "Esta guía no contiene texto ni imágenes que Luma pueda mostrar.";
    }
    bool HasGallery{get{return guidePage!=null&&guidePage.Pictures>0&&current!=null&&current.page=="article";}}
    void Illustrations(){
        if(!HasGallery||gallery!=null||Preview&&guideFixture==null)return;
        SaveScroll();
        gallery=ClassicReader.Illustrations(host,guidePage,()=>{gallery=null;},guideFixture);
    }
    void Redraw(){SaveScroll();Draw(false);}
    // Same three clocks as the original detail template. Preserve the timeline
    // across asynchronous artwork and progress changes, including a late redraw.
    readonly System.Diagnostics.Stopwatch reveal177=new System.Diagnostics.Stopwatch();
    void Rise177(FrameworkElement element,int distance,int travel,double braking,int fade,double start,double accel=0){
        if(!reveal177.IsRunning)return;
        var elapsed=reveal177.Elapsed;
        if(elapsed.TotalMilliseconds>=Math.Max(travel,fade))return;
        var transform=new TranslateTransform();
        element.RenderTransform=transform;
        transform.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(distance,0,TimeSpan.FromMilliseconds(travel)){
            BeginTime=-elapsed,DecelerationRatio=braking,FillBehavior=FillBehavior.Stop});
        element.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(start,1,TimeSpan.FromMilliseconds(fade)){
            BeginTime=-elapsed,AccelerationRatio=accel,FillBehavior=FillBehavior.Stop});
    }
    void Draw(bool enter){
        if(!Active)return;
        StopGlide();
        host.Children.Clear();scroll=null;
        var layer=new Grid{ClipToBounds=true,Background=Ink};
        host.Children.Add(layer);
        bool animated=SystemParameters.ClientAreaAnimation&&!SystemParameters.HighContrast;
        if(!animated||current.page!="game")reveal177.Reset();
        else if(enter)reveal177.Restart();
        if(enter&&animated&&current.page!="game"){
            var shift=new TranslateTransform();layer.RenderTransform=shift;
            shift.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(18,0,TimeSpan.FromMilliseconds(212)){DecelerationRatio=.9});
            layer.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.28,1,TimeSpan.FromMilliseconds(158)));
        }
        if(current.page=="game")Details(layer);
        else if(current.page=="article")Article(layer);
        else Menu(layer);
        if(scroll!=null&&current.top>0)scroll.ScrollToVerticalOffset(current.top);
    }

    internal void Input(Keys k){
        if(!Active)return;
        if(gallery!=null){gallery.Input(k);return;}
        if(k==Keys.Escape||k==Keys.Back||k==Keys.B){Back();return;}
        if(k==Keys.A)k=Keys.Enter;
        if(k==Keys.X&&current.page=="article"){Illustrations();return;}
        if(current.page=="game"&&(k==Keys.F7||k==Keys.F9)){MoveScroll(k==Keys.F7?-72:72);return;}
        if(k==Keys.F7)k=Keys.Up;
        if(k==Keys.F9)k=Keys.Down;
        var place=current;
        if(k==Keys.Y&&place.page=="friends"&&place.filter!=3){
            place.filter=3;place.at=0;notice="";Draw(false);return;
        }
        if(k==Keys.Y&&place.page!="game"){
            if(place.page=="awards")awards=null;
            else if(place.page=="friends")social=null;
            else if(place.page=="guides")guides=null;
            else if(place.page=="article"){SaveScroll();guidePage=null;}
            else return;
            Show(place);return;
        }
        if(scroll!=null){
            if(place.page=="article"&&(k==Keys.PageUp||k==Keys.PageDown)){JumpSection(k==Keys.PageDown?1:-1);return;}
            if(k==Keys.Up||k==Keys.Down){MoveScroll(k==Keys.Up?-92:92);return;}
            if(k==Keys.BrowserBack||k==Keys.BrowserForward){MoveScroll(scroll.ViewportHeight*(k==Keys.BrowserBack?-.82:.82));return;}
            if(k==Keys.End){MoveScroll(scroll.ScrollableHeight);return;}
        }
        if(place.page=="article")return;
        if(place.page!="game"){MenuInput(k);return;}
        if(k==Keys.Home){Go("options");return;}
        if(k==Keys.F10||k==Keys.F11){Choose(k==Keys.F10?"store":"music");return;}
        if(k==Keys.PageUp||k==Keys.PageDown){Choose(k==Keys.PageUp?"previous":"next");return;}
        if(k==Keys.Y){Go("awards");return;}
        if(k==Keys.X){Choose("favorite");if(Active)Redraw();return;}
        if(k==Keys.Left||k==Keys.Right){
            FocusCommand((place.at+(k==Keys.Right?1:2))%3);
        }
        if(k==Keys.Enter||k==Keys.Space)DockSelect(place.at);
    }
    void DockSelect(int n){
        current.at=n;
        if(n==0&&ClassicArchive.Info(game)){Go("options");return;}
        if(n==0&&Installed){Choose("play");return;}
        Go(n==0?"install":n==1?"awards":"options");
    }

    static Brush ColorOf(int rgb,byte alpha=255){
        var b=new SolidColorBrush(Color.FromArgb(alpha,(byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb));b.Freeze();return b;
    }
    static Brush Fade(int rgb,byte from,byte to,double angle){
        return new LinearGradientBrush(((SolidColorBrush)ColorOf(rgb,from)).Color,((SolidColorBrush)ColorOf(rgb,to)).Color,angle);
    }
    static Brush Sea(){return new LinearGradientBrush(Color.FromRgb(0x59,0xf8,0xdc),Color.FromRgb(0x79,0xcc,0xff),12);}
    static TextBlock Label(string s,double size,Brush ink,bool bold=false,bool wrap=false){
        return new TextBlock{Text=s??"",FontFamily=new FontFamily("Segoe UI"),FontSize=size,Foreground=ink,
            TextWrapping=wrap?TextWrapping.Wrap:TextWrapping.NoWrap,TextTrimming=wrap?TextTrimming.None:TextTrimming.CharacterEllipsis,
            FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center};
    }
    static FrameworkElement Glyph(int code,double size,Brush ink){
        // Trophy from detail.cjs. The MDL2 fallback at E7C1 is a flag.
        if(code==0xe7c1){
            return new System.Windows.Shapes.Path{
                Data=Geometry.Parse("M6,2 H24 V8 C24,22 6,22 6,8 Z M6,5 H1 Q1,14 8,14 M24,5 H29 Q29,14 22,14 M15,19 V26 M8,27 H22"),
                Stroke=ink,Stretch=Stretch.Uniform,StrokeThickness=Math.Max(1.5,size*.079),
                StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,
                MaxWidth=size,MaxHeight=size,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center
            };
        }
        var t=Label(((char)code).ToString(),size,ink);t.FontFamily=new FontFamily("Segoe MDL2 Assets");
        t.TextAlignment=TextAlignment.Center;return t;
    }
    static Image Photo(ImageSource image,Stretch stretch=Stretch.UniformToFill){
        var p=new Image{Source=image,Stretch=stretch,IsHitTestVisible=false};
        RenderOptions.SetBitmapScalingMode(p,BitmapScalingMode.HighQuality);return p;
    }
    static void Tap(FrameworkElement el,string name,Action run){
        el.Cursor=Cursors.Hand;
        System.Windows.Automation.AutomationProperties.SetName(el,name);
        el.MouseLeftButtonUp+=delegate(object sender,MouseButtonEventArgs e){e.Handled=true;run();};
    }
    static T At<T>(Panel parent,T child,double x,double y,double w,double h) where T:FrameworkElement{
        child.HorizontalAlignment=HorizontalAlignment.Left;
        child.VerticalAlignment=VerticalAlignment.Top;
        child.Width=w;child.Height=h;child.Margin=new Thickness(x,y,0,0);
        parent.Children.Add(child);return child;
    }
    static Border Tag(UIElement child,Brush bg,double r=16,Brush line=null){
        return new Border{Child=child,Background=bg,CornerRadius=new CornerRadius(r),
            BorderBrush=line,BorderThickness=new Thickness(line==null?0:2)};
    }
    static Border Chip(string text,Brush ink){
        var t=Label(text,23,ink,true);t.TextAlignment=TextAlignment.Center;
        return Tag(t,ColorOf(0x0c1826,220),29,ColorOf(0x8dbad8,70));
    }
    // Adapted from the DockPanel and ButtonEx ControlTemplate generated by
    // integrations/playnite/detail.cjs. The substitutions are the platform
    // label, the content slot and our explicit controller focus. No user
    // string is included in this compiled-in markup.
    const string HeadingMarkup=@"<DockPanel Margin=""88,0"" VerticalAlignment=""Center"" LastChildFill=""False"">
      <Path VerticalAlignment=""Center"" Data=""M0,34 L13,0 24,0 11,34Z M17,34 L30,0 41,0 28,34Z M34,34 L47,0 58,0 45,34Z"">
          <Path.Fill><LinearGradientBrush StartPoint=""0,0"" EndPoint=""1,0""><GradientStop Offset=""0"" Color=""#59F8DC""/><GradientStop Offset=""0.59"" Color=""#79EAFF""/><GradientStop Offset=""1"" Color=""#5089FF""/></LinearGradientBrush></Path.Fill>
      </Path>
      <TextBlock Margin=""17,0,0,1"" Text=""L U M A"" FontSize=""30"" FontWeight=""Bold"" Foreground=""#F4FCFF"" VerticalAlignment=""Center""/>
      <Path Stroke=""#B2C6D9"" Opacity="".76"" StrokeThickness=""2"" Margin=""29,0"" VerticalAlignment=""Center"" Data=""M 0,0 L 7,7 0,14""/>
      <TextBlock Text=""Biblioteca"" FontSize=""27"" Foreground=""#DEEBF4"" VerticalAlignment=""Center""/>
      <Border DockPanel.Dock=""Right"" Background=""#9D09131D"" BorderBrush=""#40A1C1D1"" BorderThickness=""1"" CornerRadius=""31"" Padding=""22,11"">
         <StackPanel Orientation=""Horizontal"" VerticalAlignment=""Center"">
            <Path Data=""{Binding Brand}"" Fill=""#EAF6FF"" Width=""31"" Height=""31"" Stretch=""Uniform"" Margin=""0,0,12,0"" VerticalAlignment=""Center""/>
            <TextBlock Text=""{Binding Store, TargetNullValue='Local', FallbackValue='Local'}"" FontSize=""24"" Foreground=""#EAF6FF"" MaxWidth=""420"" TextTrimming=""CharacterEllipsis"" VerticalAlignment=""Center""/>
            <Border Width=""1"" Height=""24"" Margin=""22,0"" Background=""#58ADCEE2""/>
            <Ellipse Width=""11"" Height=""11"" Margin=""0,0,14,0"" Fill=""{Binding Foreground,ElementName=statusLabel}""/>
            <TextBlock x:Name=""statusLabel"" FontSize=""23"" FontWeight=""SemiBold"" Text=""{Binding Status}"" Foreground=""{Binding Tint}""/>
         </StackPanel>
      </Border>
    </DockPanel>";
    const string ButtonMarkup=@"<ControlTemplate TargetType=""Button"">
     <Grid RenderTransformOrigin="".5,.5"" UseLayoutRounding=""True"">
         <Grid.RenderTransform><ScaleTransform x:Name=""zoom""/></Grid.RenderTransform>
         <Border Background=""{TemplateBinding Background}"" CornerRadius=""15"" BorderThickness=""1"" BorderBrush=""#42D0EDFC""/>
         <Border x:Name=""sheen"" CornerRadius=""15"">
             <Border.Background>
                 <LinearGradientBrush StartPoint=""0,0"" EndPoint=""1,.3"">
                     <GradientStop Color=""#00FFFFFF"" Offset=""-.52""/>
                     <GradientStop Color=""#60FFFFFF"" Offset=""-.3""/>
                     <GradientStop Color=""#00FFFFFF"" Offset=""-.15""/>
                 </LinearGradientBrush>
             </Border.Background>
         </Border>
         <Border x:Name=""wash"" CornerRadius=""15"" Background=""#FFFFFF"" Opacity=""0""/>
         <Border x:Name=""ring"" BorderThickness=""4"" CornerRadius=""22"" Margin=""-8"" Opacity=""0"" BorderBrush=""#F6FBFF""/>
         <Viewbox StretchDirection=""DownOnly"" Margin=""17,7"" HorizontalAlignment=""Center""><ContentPresenter VerticalAlignment=""Center""/></Viewbox>
     </Grid>
     <ControlTemplate.Triggers>
         <Trigger Property=""Tag"" Value=""Current"">
             <Setter TargetName=""ring"" Property=""Opacity"" Value=""1""/>
             <Setter TargetName=""wash"" Property=""Opacity"" Value="".10""/>
             <Trigger.EnterActions><BeginStoryboard><Storyboard>
                 <DoubleAnimation Storyboard.TargetName=""sheen"" Storyboard.TargetProperty=""(Border.Background).(GradientBrush.GradientStops)[0].(GradientStop.Offset)"" From=""-.52"" To=""1.06"" Duration=""0:0:0.65"" FillBehavior=""Stop""/>
                 <DoubleAnimation Storyboard.TargetName=""sheen"" Storyboard.TargetProperty=""(Border.Background).(GradientBrush.GradientStops)[1].(GradientStop.Offset)"" From=""-.30"" To=""1.28"" Duration=""0:0:0.65"" FillBehavior=""Stop""/>
                 <DoubleAnimation Storyboard.TargetName=""sheen"" Storyboard.TargetProperty=""(Border.Background).(GradientBrush.GradientStops)[2].(GradientStop.Offset)"" From=""-.15"" To=""1.43"" Duration=""0:0:0.65"" FillBehavior=""Stop""/>
                 <DoubleAnimation Storyboard.TargetName=""zoom"" Storyboard.TargetProperty=""ScaleX"" To=""1.027"" Duration=""0:0:0.135"" DecelerationRatio="".93""/>
                 <DoubleAnimation Storyboard.TargetName=""zoom"" Storyboard.TargetProperty=""ScaleY"" To=""1.055"" Duration=""0:0:0.135"" DecelerationRatio="".93""/>
             </Storyboard></BeginStoryboard></Trigger.EnterActions>
             <Trigger.ExitActions><BeginStoryboard><Storyboard>
                 <DoubleAnimation Storyboard.TargetName=""zoom"" Storyboard.TargetProperty=""ScaleX"" To=""1"" Duration=""0:0:0.11""/>
                 <DoubleAnimation Storyboard.TargetName=""zoom"" Storyboard.TargetProperty=""ScaleY"" To=""1"" Duration=""0:0:0.11""/>
             </Storyboard></BeginStoryboard></Trigger.ExitActions>
         </Trigger>
         <Trigger Property=""IsMouseOver"" Value=""True"">
             <Setter TargetName=""ring"" Property=""Opacity"" Value="".86""/>
             <Setter TargetName=""wash"" Property=""Opacity"" Value="".16""/>
         </Trigger>
         <Trigger Property=""IsPressed"" Value=""True""><Setter Property=""Opacity"" Value="".68""/></Trigger>
         <Trigger Property=""IsEnabled"" Value=""False""><Setter Property=""Opacity"" Value="".55""/></Trigger>
     </ControlTemplate.Triggers>
 </ControlTemplate>";
    [ThreadStatic] static ResourceDictionary shapes;
    static ResourceDictionary Shapes(){
        if(shapes!=null)return shapes;
        string button=ButtonMarkup;
        if(!SystemParameters.ClientAreaAnimation||SystemParameters.HighContrast)
            button=button.Remove(button.IndexOf("<Trigger.EnterActions>",StringComparison.Ordinal),
                button.IndexOf("</Trigger.ExitActions>",StringComparison.Ordinal)+"</Trigger.ExitActions>".Length-
                button.IndexOf("<Trigger.EnterActions>",StringComparison.Ordinal));
        string markup=@"<ResourceDictionary xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
                    xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml""><DataTemplate x:Key=""Head"">"+
                    HeadingMarkup+"</DataTemplate>"+button.Replace("<ControlTemplate TargetType","<ControlTemplate x:Key=\"Action\" TargetType")+
                    "</ResourceDictionary>";
        shapes=(ResourceDictionary)System.Windows.Markup.XamlReader.Parse(markup);
        return shapes;
    }
    readonly Button[] dockButtons=new Button[3];
    void FocusCommand(int index){
        current.at=index;
        for(int i=0;i<dockButtons.Length;i++)if(dockButtons[i]!=null)dockButtons[i].Tag=i==index?"Current":"";
    }
    static LinearGradientBrush Veil(double angle,double[] offsets,params string[] colors){
        var stops=new GradientStopCollection();
        for(int i=0;i<colors.Length;i++)stops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#"+colors[i]),offsets[i]));
        var gradient=new LinearGradientBrush(stops,angle);gradient.Freeze();return gradient;
    }
    void HeroImage(Grid parent,ImageSource image){
        if(image==null)image=host.TryFindResource("LumaCosmos") as ImageSource;
        parent.Background=new LinearGradientBrush(Color.FromRgb(18,67,87),Color.FromRgb(12,23,48),31);
        if(image!=null)parent.Children.Add(Photo(image));
        parent.Children.Add(new Border{Background=Veil(90,new[]{0d,.25,.54,.82,1},"BC060B12","11060B12","0B060B12","8E060B12","FF060B12")});
        parent.Children.Add(new Border{Background=Veil(0,new[]{0d,.37,.68,1},"D7060B12","98060B12","13030D1C","08060815")});
    }
    static void Fact(StackPanel parent,int icon,string name,string value){
        if(String.IsNullOrWhiteSpace(value))return;
        var row=new DockPanel{Margin=new Thickness(0,5,0,5)};
        var glyph=Glyph(icon,27,icon==0xe7c1?Gold:ColorOf(0x75eeec));
        row.Children.Add(new Grid{Width=40,Children={glyph}});
        var label=Label(name,27,Muted);label.Margin=new Thickness(5,0,18,0);row.Children.Add(label);
        var data=Label(value,27,ColorOf(0xf3f8fd),true,true);data.TextAlignment=TextAlignment.Right;
        row.Children.Add(data);parent.Children.Add(row);
    }
    static string Duration(long seconds){
        return seconds<60?"Menos de 1 min":seconds<3600?seconds/60+" min":seconds/3600+" h "+seconds%3600/60+" min";
    }
    void SelectBadge177(Item badge){
        if(!Active||current.page!="game"||awards==null||badge==null||badge.hidden||badge.action!="")return;
        int index=Array.IndexOf(awards.items,badge);
        if(index<0)return;
        SaveScroll();trail.Push(current);
        Show(new Place{page="awards",at=index});
    }
    void Details(Grid layer){
        var body=new StackPanel();
        scroll=At(layer,new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden,
            HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,CanContentScroll=false,Focusable=false},0,0,1920,870);
        ScrollPosition(layer,1894,95,698);
        var hero=new Grid{Height=440,ClipToBounds=true};
        body.Children.Add(hero);
        HeroImage(hero,wall);
        var top=At(hero,new Button{ContentTemplate=(DataTemplate)Shapes()["Head"],Focusable=false,
            Template=new ControlTemplate(typeof(Button)){VisualTree=new FrameworkElementFactory(typeof(ContentPresenter))},
            Cursor=Cursors.Hand,
            HorizontalContentAlignment=HorizontalAlignment.Stretch,VerticalContentAlignment=VerticalAlignment.Stretch,
            Content=new {Store=game.source,Brand=ClassicRail.Brand(game.source),Status=ClassicArchive.Info(game)?"Herramienta":Installed?"Instalado":"Sin instalar",
                Tint=Installed?Mint:Ice}},0,0,1920,106);
        System.Windows.Automation.AutomationProperties.SetName(top,"Volver a Biblioteca");
        System.Windows.Automation.AutomationProperties.SetAutomationId(top,"DetailsBack");
        top.Click+=delegate{Back();};
        string genre=meta==null||String.IsNullOrWhiteSpace(meta.genre)?"Juego":meta.genre;
        string release=meta==null?"":meta.year;
        var headline=new StackPanel{HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Bottom,
            Margin=new Thickness(88,110,112,39)};
        var tags=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(5,0,0,12)};
        tags.Children.Add(new Border{Width=55,Height=5,CornerRadius=new CornerRadius(2.5),Background=Veil(0,new[]{0d,1},"59F8DC","79EAFF"),Margin=new Thickness(0,0,21,0)});
        if(Starred){
            var heart=Glyph(0xeb52,29,ColorOf(0xffa8c0));heart.Margin=new Thickness(0,0,18,0);
            Tap(heart,"Quitar de Favoritos",()=>Input(Keys.X));tags.Children.Add(heart);
        }
        var type=Label(genre,28,ColorOf(0x8afff0),true);type.MaxWidth=1220;tags.Children.Add(type);
        if(!String.IsNullOrWhiteSpace(release))tags.Children.Add(Label("    ·    "+release,28,ColorOf(0xe6f4ff),true));
        headline.Children.Add(tags);
        if(logo!=null){
            var brand=Photo(logo,Stretch.Uniform);brand.HorizontalAlignment=HorizontalAlignment.Left;
            brand.Effect=ClassicArt.LogoShadow(logo);
            brand.MaxWidth=780;brand.MaxHeight=232;headline.Children.Add(brand);
        }else{
            var title=Label(game.name,94,Brushes.White,true,true);title.MaxWidth=2410;title.LineHeight=110;
            title.FontWeight=FontWeights.Bold;title.LineStackingStrategy=LineStackingStrategy.BlockLineHeight;
            title.Effect=new System.Windows.Media.Effects.DropShadowEffect{
                ShadowDepth=3,BlurRadius=18,Opacity=.48,Color=Color.FromRgb(3,8,22)};
            headline.Children.Add(new Viewbox{Child=title,StretchDirection=StretchDirection.DownOnly,
                MaxWidth=1320,MaxHeight=232,HorizontalAlignment=HorizontalAlignment.Left});
        }
        hero.Children.Add(headline);
        Rise177(headline,27,240,.9,270,0,.8);
        var split=new Grid{Margin=new Thickness(88,23,72,42)};
        split.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1.85,GridUnitType.Star)});
        split.ColumnDefinitions.Add(new ColumnDefinition());
        var main=new StackPanel{Margin=new Thickness(0,0,75,0)};
        var stats=new StackPanel();
        var divider=new Border{Child=stats,BorderBrush=ColorOf(0x3d7493,73),BorderThickness=new Thickness(1,0,0,0),
            Padding=new Thickness(48,0,0,0),VerticalAlignment=VerticalAlignment.Top};
        Grid.SetColumn(divider,1);split.Children.Add(main);split.Children.Add(divider);
        var aura=new RadialGradientBrush{Center=new Point(.25,0),GradientOrigin=new Point(.25,0),RadiusX=.69,RadiusY=1,
            GradientStops={new GradientStop(Color.FromArgb(41,21,145,183),0),new GradientStop(Color.FromArgb(23,80,137,255),.48),
                new GradientStop(Color.FromArgb(0,80,137,255),1)}};
        var summary=new Grid{Children={new Border{Height=562,Margin=new Thickness(0,0,0,-562),
            VerticalAlignment=VerticalAlignment.Top,Background=aura},split}};
        body.Children.Add(summary);
        Rise177(summary,27,310,.93,285,0);
        if(meta!=null&&!String.IsNullOrWhiteSpace(meta.description)){
            main.Children.Add(Label("Acerca del juego",39,Paper,true));
            var text=Label(meta.description,30,ColorOf(0xd3dfec),false,true);
            text.LineHeight=41;text.Margin=new Thickness(0,18,0,34);main.Children.Add(text);
        }else{
            var heading=Label(ClassicArchive.Info(game)?"Información de la herramienta":"Información del juego",39,Paper,true);
            heading.Margin=new Thickness(0,0,0,18);main.Children.Add(heading);
            Fact(main,0xe7bf,"Biblioteca",game.source);
        }
        Fact(main,0xe7f4,"Plataforma",game.id.StartsWith("emu_",StringComparison.Ordinal)?game.source:"PC (Windows)");
        if(meta!=null){
            Fact(main,0xe821,"Desarrollo",meta.developer);
            Fact(main,0xe8f1,"Distribución",meta.publisher);
            Fact(main,0xe787,"Año de lanzamiento",meta.year);
            Fact(main,0xeeda,"Espacio en disco",meta.size);
            Fact(main,0xe735,"Crítica en Galaxy",meta.rating);
        }
        var activity=Label("Tu actividad",36,ColorOf(0xf5faff),true);
        activity.Margin=new Thickness(0,2,0,9);stats.Children.Add(activity);
        Luz.History159 past=null;long played=0;string last="";DateTime date;
        if(order!=null){
            order.history.TryGetValue(game.id,out past);
            order.played160.TryGetValue(game.id,out played);
            order.last160.TryGetValue(game.id,out last);
        }
        bool live=awards!=null&&awards.unlocked>=0&&awards.total>0;
        int total=live?awards.total:past==null?0:past.total;
        int wins=live?awards.unlocked:past==null?0:past.wins;
        if(total>0&&wins>=0&&wins<=total){
            Fact(stats,0xe7c1,live?"Logros":"Al importar",wins+" de "+total);
            stats.Children.Add(Meter(wins,total));
        }else Fact(stats,0xe7c1,"Logros",awards==null&&!Preview?"Consultando…":awards!=null&&awards.total>0?awards.total+" registrados":"Sin datos");
        if(awards!=null){
            var sample=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,8,0,10)};
            foreach(var medal in awards.items.Where(x=>!x.hidden&&x.action==""&&x.image!="").Take(6)){
                var badge=TileImage(medal,66,false);
                badge.Margin=new Thickness(0,0,13,0);badge.ToolTip=medal.title;
                Tap(badge,medal.title,()=>SelectBadge177(medal));sample.Children.Add(badge);
            }
            stats.Children.Add(sample);
        }
        if(played>0)Fact(stats,0xe916,"En Luma",Duration(played));
        if(past!=null&&past.seconds>0)Fact(stats,0xe823,"Antes de importar",Duration(past.seconds));
        if(DateTime.TryParseExact(last,"o",CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out date))
            Fact(stats,0xe787,"Última partida",date.ToLocalTime().ToString("d MMM yyyy",CultureInfo.GetCultureInfo("es-ES")));
        else if(played==0&&past==null)Fact(stats,0xe823,"Partidas","Sin registro local");
        if(notice!="")stats.Children.Add(Label(notice,21,Gold,false,true));
        var fade=At(layer,new Border{Background=Fade(0x060b12,0,235,90),IsHitTestVisible=false},0,838,1920,32);
        var hints=Dock(layer);
        var reader=scroll;
        fade.Visibility=hints.Visibility=Visibility.Collapsed;
        reader.ScrollChanged+=delegate{
            fade.Visibility=hints.Visibility=reader.ScrollableHeight>0?Visibility.Visible:Visibility.Collapsed;
        };
    }
    static FrameworkElement Meter(int wins,int total){
        var grid=new Grid{Height=9,Margin=new Thickness(0,8,0,14)};
        grid.Children.Add(Tag(null,ColorOf(0x3f769d,51),4.5));
        if(wins>0&&total>=wins){
            var bar=Tag(null,Veil(0,new[]{0d,.57,1},"5089FF","79EAFF","59F8DC"),4.5);
            bar.RenderTransform=new ScaleTransform((double)wins/total,1);grid.Children.Add(bar);
        }
        return grid;
    }
    void ScrollPosition(Grid root,int x,int y,int height){
        var viewer=scroll;
        var track=At(root,Tag(null,ColorOf(0x213f56),4),x,y,6,height);
        var thumb=At(root,Tag(null,Sea(),4),x,y,6,40);
        track.Visibility=thumb.Visibility=Visibility.Collapsed;
        viewer.ScrollChanged+=delegate{
            if(viewer.ScrollableHeight<=0){track.Visibility=thumb.Visibility=Visibility.Collapsed;return;}
            double h=Math.Max(40,height*viewer.ViewportHeight/viewer.ExtentHeight);
            track.Visibility=thumb.Visibility=Visibility.Visible;
            thumb.Height=h;
            thumb.Margin=new Thickness(x,y+(height-h)*viewer.VerticalOffset/viewer.ScrollableHeight,0,0);
        };
    }
    FrameworkElement Hints(params string[] labels){
        var bar=new StackPanel{Orientation=Orientation.Horizontal};
        for(int i=0;i<labels.Length;i+=2){
            if(labels[i]=="")continue;
            foreach(var key in labels[i].Split('/')){
                var template=host.TryFindResource("ButtonPrompt"+key) as DataTemplate;
                if(template!=null){
                    var p=new ContentControl{Focusable=false,Height=32,VerticalAlignment=VerticalAlignment.Center,
                        Margin=new Thickness(0,0,8,0)};
                    p.SetResourceReference(ContentControl.ContentTemplateProperty,"ButtonPrompt"+key);
                    bar.Children.Add(p);
                }else{
                    var t=Label(key,20,Mint,true);t.TextAlignment=TextAlignment.Center;
                    var b=Tag(t,Ink,10,ColorOf(0x436780));
                    b.Margin=new Thickness(0,0,8,0);b.MinWidth=37;b.Height=36;b.Padding=new Thickness(5,0,5,0);bar.Children.Add(b);
                }
            }
            var description=Label(labels[i+1],23,Paper,true);
            description.Margin=new Thickness(4,0,29,0);bar.Children.Add(description);
        }
        return new Viewbox{Child=bar,StretchDirection=StretchDirection.DownOnly};
    }
    FrameworkElement Dock(Grid layer){
        var dock=At(layer,new Grid{Background=Veil(11,new[]{0d,.65,1},"132331","0C1621","070E18")},0,870,1920,210);
        At(dock,Tag(null,Veil(0,new[]{0d,.09,.37,.8,1},"0025506A","A459F8DC","735DABFA","105089FF","005089FF")),0,0,1920,2);
        At(dock,new Border{Background=new RadialGradientBrush(Color.FromArgb(83,89,248,220),Colors.Transparent)},-84,0,685,250);
        var actions=At(dock,new Grid(),0,0,1920,210);
        Rise177(actions,19,240,.91,190,.25);
        string[] titles={ClassicArchive.Info(game)?"Herramienta":Installed?"Jugar":"Instalar","Logros","Opciones"};
        int[] icons={ClassicArchive.Info(game)?0xe946:Installed?0xe768:0xe896,0xe7c1,0xe713};
        int[] starts={90,443,856},widths={321,381,391};
        for(int i=0;i<3;i++){
            int n=i;bool on=i==current.at;
            var row=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
            var fg=i==0?ColorOf(0x051c22):ColorOf(0xf1faff);
            var prompt=host.TryFindResource("ButtonPromptY") as DataTemplate;
            FrameworkElement symbol=i==1&&prompt!=null?(FrameworkElement)new ContentControl{
                ContentTemplate=prompt,Height=32,Focusable=false,VerticalAlignment=VerticalAlignment.Center}:Glyph(icons[i],34,fg);
            symbol.Margin=new Thickness(0,2,17,0);
            row.Children.Add(symbol);row.Children.Add(Label(titles[i],i==0?39:31,fg,true));
            var button=At(actions,new Button{Content=row,Focusable=false,Cursor=Cursors.Hand,Tag=on?"Current":"",
                Template=(ControlTemplate)Shapes()["Action"],Background=i==0?
                    !Installed&&!ClassicArchive.Info(game)?Veil(0,new[]{0d,1},"79EAFF","76B8FF"):
                    Veil(0,new[]{0d,.62,1},"59F8DC","64F4EC","79EAFF"):
                    Veil(0,new[]{0d,1},"DF263544","CB142431")},starts[i],28,widths[i],92);
            dockButtons[i]=button;
            System.Windows.Automation.AutomationProperties.SetName(button,titles[i]);
            button.Click+=delegate{DockSelect(n);};
        }
        var sleeve=new DockPanel{LastChildFill=true,VerticalAlignment=VerticalAlignment.Center};
        if(cover!=null){
            var image=Photo(cover,Stretch.Uniform);image.Width=67;image.Height=89;
            image.Margin=new Thickness(0,0,21,0);sleeve.Children.Add(image);
        }
        var title=Label(game.name,29,Paper,true,true);title.MaxWidth=752;
        sleeve.Children.Add(new Viewbox{Child=title,HorizontalAlignment=HorizontalAlignment.Left,StretchDirection=StretchDirection.DownOnly});
        At(actions,new Grid{Children={sleeve}},1295,28,537,92);
        var keys=At(actions,new DockPanel(),88,142,1744,56);
        var first=Hints("LB/RB","Cambiar de juego");keys.Children.Add(first);
        var last=Hints("A","Seleccionar","B","Volver");DockPanel.SetDock(last,System.Windows.Controls.Dock.Right);keys.Children.Add(last);
        var middle=Hints("RS","Desplazar","LT/RT","Pasar página");middle.HorizontalAlignment=HorizontalAlignment.Center;
        middle.Name="ScrollHints";keys.Children.Add(middle);return middle;
    }
}
