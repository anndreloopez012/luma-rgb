using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using Entry=NativeLibrary159.Entry;
using Keys=System.Windows.Forms.Keys;

// Port of Luma Deck's Views/GameStatus (integrations/playnite/launch.cjs).
// The owner controls process tracking. Dismissing this view never terminates
// a game or assumes that the game has finished starting.
internal sealed class ClassicLaunch {
    readonly Grid host;
    readonly Action cancel;
    readonly Viewbox surface;
    readonly ContentControl view;
    readonly TextBlock source,status;
    readonly Image scene,mark,coverImage;
    readonly Border sleeve;
    readonly Grid sky;
    readonly Button back;
    Visibility prior;
    int version;
    bool failed;
    string title;
    internal bool Active{get;private set;}

    internal ClassicLaunch(Grid host,Action cancel=null){
        this.host=host;this.cancel=cancel;
        var dictionary=(ResourceDictionary)XamlReader.Parse(Theme);
        view=new ContentControl{Width=1920,Height=1080,Focusable=false,Template=(ControlTemplate)dictionary["Launch"]};
        surface=new Viewbox{Child=view,Stretch=Stretch.Uniform,Visibility=Visibility.Collapsed,Cursor=Cursors.Arrow};
        Panel.SetZIndex(surface,7000);Grid.SetRowSpan(surface,128);Grid.SetColumnSpan(surface,128);
        host.Children.Add(surface);view.ApplyTemplate();
        source=Part<TextBlock>("sourceName");status=Part<TextBlock>("PART_TextStatus");
        scene=Part<Image>("scene");mark=Part<Image>("mark");coverImage=Part<Image>("PART_ImageCover");
        sleeve=Part<Border>("sleeve");sky=Part<Grid>("mountains");
        back=new Button{Style=(Style)dictionary["ButtonGameStatusAction"],Cursor=Cursors.Hand,Focusable=false};
        back.Click+=delegate{Dismiss();};
        Part<StackPanel>("PART_PanelActionButtons").Children.Add(back);
    }
    T Part<T>(string name) where T:FrameworkElement {
        var target=view.Template.FindName(name,view) as T;
        if(target==null)throw new InvalidOperationException("GameStatus · "+name);
        return target;
    }

    // Show is synchronous on the UI thread. The returned ticket makes late art,
    // timeout and process callbacks harmless after a new selection.
    internal int Show(Entry game,ImageSource cover=null,ImageSource logo=null,ImageSource wallpaper=null){
        host.Dispatcher.VerifyAccess();
        if(game==null)throw new ArgumentNullException("game");
        if(!Active)prior=host.Visibility;
        version++;Active=true;failed=false;
        surface.Visibility=Visibility.Collapsed;
        title=String.IsNullOrWhiteSpace(game.name)?"Juego":game.name;
        source.Text=game.source??"";
        status.Text="Abriendo juego   ·   "+title;
        back.Content="B    Volver";
        view.Tag=Equals(host.TryFindResource("LumaScene120"),"still")?"still":"motion";
        Art(version,cover,logo,wallpaper);
        host.Visibility=Visibility.Visible;
        surface.Visibility=Visibility.Visible;
        return version;
    }
    void Update(int ticket,Action change){
        if(host.Dispatcher.HasShutdownStarted)return;
        if(!host.Dispatcher.CheckAccess()){
            host.Dispatcher.BeginInvoke(new Action(()=>Update(ticket,change)));return;
        }
        if(Active&&ticket==version)change();
    }
    internal void Art(int ticket,ImageSource cover,ImageSource logo,ImageSource wallpaper){
        Update(ticket,delegate{
            scene.Source=wallpaper;mark.Source=logo;coverImage.Source=cover;
            sky.Visibility=wallpaper==null?Visibility.Visible:Visibility.Collapsed;
            sleeve.Visibility=logo==null&&cover!=null?Visibility.Visible:Visibility.Collapsed;
        });
    }
    internal void Success(int ticket){Update(ticket,Close);}
    internal void Fail(int ticket,string reason){
        Update(ticket,delegate{
            failed=true;
            string message=(reason??"").Trim();
            if(message.Length>260)message=message.Substring(0,Char.IsHighSurrogate(message[259])?259:260)+"…";
            status.Text="No se pudo abrir "+title+(message==""?"":"\n"+message);
            back.Content="A    Volver";
        });
    }
    internal void Input(Keys key){
        if(!Active)return;
        if(key==Keys.Escape||key==Keys.B||key==Keys.Back||
            (failed&&(key==Keys.Enter||key==Keys.A)))Dismiss();
    }
    void Dismiss(){
        if(!Active)return;
        Close();if(cancel!=null)cancel();
    }
    internal void Close(){
        if(!Active)return;
        Active=false;version++;
        surface.Visibility=Visibility.Collapsed;
        if(prior!=Visibility.Visible)host.Visibility=prior;
        title=source.Text=status.Text="";
        mark.Source=scene.Source=coverImage.Source=null;
    }

    // Only literal, project-owned XAML. Game names, source labels, errors
    // and image data are assigned to typed properties after parsing.
    const string Theme=@"<ResourceDictionary xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation"" xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">
  <Style x:Key=""ButtonGameStatusAction"" TargetType=""Button"">
    <Setter Property=""MinWidth"" Value=""216""/>
    <Setter Property=""MinHeight"" Value=""74""/>
    <Setter Property=""Margin"" Value=""6""/>
    <Setter Property=""Padding"" Value=""32,12""/>
    <Setter Property=""Foreground"" Value=""#F0FAFF""/>
    <Setter Property=""FontFamily"" Value=""Segoe UI Semibold""/>
    <Setter Property=""FontSize"" Value=""27""/>
    <Setter Property=""Template"">
      <Setter.Value>
        <ControlTemplate TargetType=""Button"">
          <Border Name=""ring"" BorderBrush=""Transparent"" BorderThickness=""3"" Padding=""4"" CornerRadius=""22"">
            <Border Name=""pill"" CornerRadius=""16"" BorderThickness=""1"" BorderBrush=""#6989AC"" Background=""#233950""
                    Padding=""{TemplateBinding Padding}"">
              <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center"" RecognizesAccessKey=""True""/>
            </Border>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property=""IsMouseOver"" Value=""True"">
              <Setter TargetName=""pill"" Property=""Background"" Value=""#315576""/>
              <Setter TargetName=""ring"" Property=""BorderBrush"" Value=""#8DE5FF""/>
            </Trigger>
            <Trigger Property=""IsKeyboardFocusWithin"" Value=""True"">
              <Setter Property=""Foreground"" Value=""#051825""/>
              <Setter TargetName=""ring"" Property=""BorderBrush"" Value=""#ADFFF2""/>
              <Setter TargetName=""pill"" Property=""BorderBrush"" Value=""#90FFF1""/>
              <Setter TargetName=""pill"" Property=""Background"">
                <Setter.Value>
                  <LinearGradientBrush StartPoint=""0,0"" EndPoint=""1,.7"">
                    <GradientStop Color=""#ADFFEA"" Offset=""0""/>
                    <GradientStop Color=""#66FFE0"" Offset="".5""/>
                    <GradientStop Color=""#7DDEFF"" Offset=""1""/>
                  </LinearGradientBrush>
                </Setter.Value>
              </Setter>
            </Trigger>
            <Trigger Property=""IsPressed"" Value=""True"">
              <Setter TargetName=""pill"" Property=""Background"" Value=""#50D6CF""/>
              <Setter Property=""Foreground"" Value=""#051825""/>
            </Trigger>
            <Trigger Property=""IsEnabled"" Value=""False"">
              <Setter TargetName=""ring"" Property=""Opacity"" Value="".55""/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
  <ControlTemplate x:Key=""Launch"" TargetType=""ContentControl"">
  <Grid x:Name=""PART_ViewHost"" Background=""#060D19"" ClipToBounds=""True""
      KeyboardNavigation.DirectionalNavigation=""Contained""
      KeyboardNavigation.TabNavigation=""Cycle"" KeyboardNavigation.ControlTabNavigation=""Cycle"">
    <Grid IsHitTestVisible=""False"" ClipToBounds=""True"">
      <Grid Name=""mountains"" Visibility=""Collapsed""><Image Source=""{DynamicResource LumaCosmos}"" Stretch=""UniformToFill""/></Grid>

      <Image Name=""scene"" Stretch=""UniformToFill""
             HorizontalAlignment=""Center"" VerticalAlignment=""Center"" RenderOptions.BitmapScalingMode=""LowQuality""/>
      <Border>
        <Border.Background>
          <LinearGradientBrush StartPoint=""0,.5"" EndPoint=""1,.5"">
            <GradientStop Color=""#D707101D"" Offset=""0""/>
            <GradientStop Color=""#9E091322"" Offset="".21""/>
            <GradientStop Color=""#120A1628"" Offset="".64""/>
            <GradientStop Color=""#2007111F"" Offset=""1""/>
          </LinearGradientBrush>
        </Border.Background>
      </Border>
      <Border>
        <Border.Background>
          <LinearGradientBrush StartPoint=""0,0"" EndPoint=""0,1"">
            <GradientStop Color=""#E507101D"" Offset=""0""/>
            <GradientStop Color=""#1807101D"" Offset="".22""/>
            <GradientStop Color=""#0007101D"" Offset="".46""/>
            <GradientStop Color=""#AC07111E"" Offset="".76""/>
            <GradientStop Color=""#F8050C18"" Offset="".88""/>
            <GradientStop Color=""#050B14"" Offset=""1""/>
          </LinearGradientBrush>
        </Border.Background>
      </Border>
    </Grid>
    <Grid Margin=""92,56,92,58"">
      <Grid.RowDefinitions>
        <RowDefinition Height=""Auto""/>
        <RowDefinition Height=""*""/>
        <RowDefinition Height=""Auto""/>
      </Grid.RowDefinitions>
      <DockPanel IsHitTestVisible=""False"">
        <Path VerticalAlignment=""Center"" Data=""M0,34 L13,0 24,0 11,34Z M17,34 L30,0 41,0 28,34Z M34,34 L47,0 58,0 45,34Z"">
          <Path.Fill>
            <LinearGradientBrush StartPoint=""0,1"" EndPoint=""1,0"">
              <GradientStop Color=""#70FBD4"" Offset=""0""/><GradientStop Color=""#74C9FF"" Offset=""1""/>
            </LinearGradientBrush>
          </Path.Fill>
        </Path>
        <TextBlock Text=""L U M A"" Foreground=""#FAFCFF"" FontFamily=""Segoe UI Bold"" FontSize=""29"" Margin=""16,0,24,0""/>
        <Viewbox HorizontalAlignment=""Right"" MaxHeight=""44"" StretchDirection=""DownOnly"">
          <TextBlock Name=""sourceName"" Foreground=""#DCEFFF"" FontFamily=""Segoe UI Semibold"" FontSize=""28""/>
        </Viewbox>
      </DockPanel>
      <Grid Grid.Row=""1"" Name=""identity"" IsHitTestVisible=""False"" Margin=""0,44,0,60"">
        <Grid.RenderTransform><TranslateTransform/></Grid.RenderTransform>
        <Grid.ColumnDefinitions><ColumnDefinition Width=""46*""/><ColumnDefinition Width=""54*""/></Grid.ColumnDefinitions>
        <Image Name=""mark"" MaxWidth=""690"" MaxHeight=""302""
               VerticalAlignment=""Bottom"" HorizontalAlignment=""Left"" Stretch=""Uniform"" RenderOptions.BitmapScalingMode=""Fant""/>
        <Border Name=""sleeve"" Visibility=""Collapsed"" Padding=""7"" VerticalAlignment=""Bottom"" HorizontalAlignment=""Left""
                Background=""#B20B1727"" CornerRadius=""10"" BorderBrush=""#678ACED9"" BorderThickness=""1"">
          <Image Name=""PART_ImageCover"" MaxWidth=""590"" MaxHeight=""470"" Stretch=""Uniform"" RenderOptions.BitmapScalingMode=""Fant""/>
        </Border>
      </Grid>
      <Grid Grid.Row=""2"">
        <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""Auto""/></Grid.ColumnDefinitions>
        <Grid.RowDefinitions><RowDefinition Height=""Auto""/><RowDefinition Height=""Auto""/></Grid.RowDefinitions>
        <Border Grid.ColumnSpan=""2"" Height=""2"" Margin=""0,0,0,26"" IsHitTestVisible=""False"">
          <Border.Background>
            <LinearGradientBrush StartPoint=""0,0"" EndPoint=""1,0"">
              <GradientStop Color=""#69FCD9"" Offset=""0""/><GradientStop Color=""#7288E5FE"" Offset="".18""/>
              <GradientStop Color=""#39547392"" Offset="".57""/><GradientStop Color=""#4F7A99AF"" Offset=""1""/>
            </LinearGradientBrush>
          </Border.Background>
        </Border>
        <Border Name=""launchPulse"" Grid.ColumnSpan=""2"" Height=""4"" Margin=""0,0,0,26"" Opacity="".82"" IsHitTestVisible=""False"" ClipToBounds=""True"">
          <Border.Background>
            <LinearGradientBrush StartPoint=""0,0"" EndPoint=""1,0"" SpreadMethod=""Pad"">
              <GradientStop Offset=""0"" Color=""#0051CFDE""/>
              <GradientStop Offset="".22"" Color=""#A456E6FF""/>
              <GradientStop Offset="".33"" Color=""#F1CCFFEC""/>
              <GradientStop Offset="".72"" Color=""#0056E6FF""/>
            </LinearGradientBrush>
          </Border.Background>
        </Border>
        <DockPanel Grid.Row=""1"" Margin=""0,0,42,0"" IsHitTestVisible=""False"">
          <Grid Width=""44"" Height=""44"" VerticalAlignment=""Center"" Margin=""0,0,20,0"">
            <Ellipse Name=""signal"" Stroke=""#A25EFFE0"" StrokeThickness=""2"" Opacity="".72""/>
            <Ellipse Width=""16"" Height=""16"" Fill=""#70FFE0""/>
          </Grid>
          <Viewbox HorizontalAlignment=""Left"" MaxHeight=""162"" StretchDirection=""DownOnly"">
            <TextBlock Name=""PART_TextStatus""
                       TextWrapping=""Wrap"" MaxWidth=""1250"" FontFamily=""Segoe UI Semibold"" FontSize=""36"" Foreground=""#F3FAFF""/>
          </Viewbox>
        </DockPanel>
        <StackPanel Grid.Column=""1"" Grid.Row=""1"" Name=""PART_PanelActionButtons"" Orientation=""Horizontal"" VerticalAlignment=""Center""/>
      </Grid>
    </Grid>
  </Grid>
  <ControlTemplate.Triggers>
    <MultiDataTrigger>
      <MultiDataTrigger.Conditions>
        <Condition Binding=""{Binding IsVisible, RelativeSource={RelativeSource Self}}"" Value=""True""/>
        <Condition Binding=""{Binding Source={x:Static SystemParameters.ClientAreaAnimation}}"" Value=""True""/>
        <Condition Binding=""{Binding Source={x:Static SystemParameters.HighContrast}}"" Value=""False""/>
        <Condition Binding=""{Binding Tag,RelativeSource={RelativeSource Self}}"" Value=""motion""/>
      </MultiDataTrigger.Conditions>
      <MultiDataTrigger.EnterActions>
        <BeginStoryboard>
          <Storyboard FillBehavior=""Stop"">
            <DoubleAnimation Storyboard.TargetName=""identity"" Storyboard.TargetProperty=""Opacity""
                             From="".3"" To=""1"" Duration=""0:0:0.18""/>
            <DoubleAnimation Storyboard.TargetName=""identity"" Storyboard.TargetProperty=""(UIElement.RenderTransform).(TranslateTransform.Y)""
                             From=""20"" To=""0"" Duration=""0:0:0.46"" DecelerationRatio="".9""/>
            <DoubleAnimation Storyboard.TargetName=""launchPulse"" Storyboard.TargetProperty=""Opacity""
                             From="".24"" To=""1"" Duration=""0:0:0.75"" RepeatBehavior=""3x"" AutoReverse=""True""/>
            <DoubleAnimation Storyboard.TargetName=""signal"" Storyboard.TargetProperty=""Opacity""
                             From="".22"" To="".95"" Duration=""0:0:0.48"" RepeatBehavior=""3x"" AutoReverse=""True""/>
          </Storyboard>
        </BeginStoryboard>
      </MultiDataTrigger.EnterActions>
    </MultiDataTrigger>
  </ControlTemplate.Triggers>
  </ControlTemplate>
</ResourceDictionary>";
}
