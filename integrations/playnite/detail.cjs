'use strict';

// Fullscreen 10.67 assigns the image bindings, the context label and both
// commands to the named controls. Leave these seven parts in the host scope.
module.exports = function detail(read, write) {
    const path = 'Views/GameDetails';
    const original = read(path);
    const start = original.indexOf('<Grid.ColumnDefinitions>');
    const end = original.lastIndexOf('</Grid>');
    if (start < 0 || end < start || !original.includes('x:Name="PART_ViewHost"'))
        throw Error('GameDetails necesita la plantilla original de Playnite 10.67.');

    const gradient = (colors, direction='1,0') =>
      '<LinearGradientBrush StartPoint="0,0" EndPoint="'+direction+'">'+
      colors.map(([offset,color])=>'<GradientStop Offset="'+offset+'" Color="#'+color+'"/>').join('')+'</LinearGradientBrush>';
    const veil = brush => '<Border Grid.RowSpan="5" IsHitTestVisible="False"><Border.Background>'+brush+'</Border.Background></Border>';
    const key = id => '<ContentControl ContentTemplate="{DynamicResource ButtonPrompt'+id+'}" Focusable="False" VerticalAlignment="Center" Height="32"/>';
    const prompt = label => '<TextBlock FontSize="23" Foreground="#E6F0F6" Margin="13,0,0,0" VerticalAlignment="Center" Text="'+label+'"/>';
    const glyph = (icon,size,tint) => '<TextBlock Text="&#x'+icon+';" FontFamily="Segoe MDL2 Assets" FontSize="'+size+'" Foreground="#'+tint+'" VerticalAlignment="Center"/>';
    const stat = (row,icon,name,value) => `
        <Grid Grid.Row="${row}" Margin="0,5">
          <Grid.ColumnDefinitions><ColumnDefinition Width="39"/><ColumnDefinition Width="Auto"/><ColumnDefinition Width="*"/></Grid.ColumnDefinitions>
          ${glyph(icon,26,'75EEEC')}
          <TextBlock Grid.Column="1" VerticalAlignment="Center" Text="${name}" FontSize="25" Foreground="#BED1E3" Margin="3,0,19,0"/>
          <Viewbox Grid.Column="2" StretchDirection="DownOnly" HorizontalAlignment="Right">
            <TextBlock Text="${value}" Foreground="#F6FBFF" FontFamily="Segoe UI Semibold" FontSize="27"/>
          </Viewbox>
        </Grid>`;
    const button = primary => `
        <ButtonEx x:Name="${primary?'PART_ButtonContext':'PART_ButtonOptions'}" Grid.Column="${primary?0:1}"
                ${primary?'':'Content="{DynamicResource LOCGameOptions}"'} Margin="0,0,32,0"
                FocusVisualStyle="{x:Null}" Cursor="Hand" HorizontalContentAlignment="Center" FontWeight="SemiBold">
            <ButtonEx.Style>
                <Style TargetType="ButtonEx">
                    <Setter Property="Foreground" Value="${primary?'#051C22':'#F1FAFF'}"/>
                    <Setter Property="Background"><Setter.Value>
                        ${gradient(primary?[[0,'59F8DC'],[.62,'64F4EC'],[1,'79EAFF']]:[[0,'DF263544'],[1,'CB142431']])}
                    </Setter.Value></Setter>
                    <Setter Property="Template"><Setter.Value>
                        <ControlTemplate TargetType="ButtonEx">
                            <Grid RenderTransformOrigin=".5,.5" UseLayoutRounding="True">
                                <Grid.RenderTransform><ScaleTransform x:Name="zoom"/></Grid.RenderTransform>
                                <Border Background="{TemplateBinding Background}" CornerRadius="15" BorderThickness="1" BorderBrush="#42D0EDFC"/>
                                <Border x:Name="sheen" CornerRadius="15">
                                    <Border.Background>
                                        <LinearGradientBrush StartPoint="0,0" EndPoint="1,.3">
                                            <GradientStop Color="#00FFFFFF" Offset="-.52"/>
                                            <GradientStop Color="#60FFFFFF" Offset="-.3"/>
                                            <GradientStop Color="#00FFFFFF" Offset="-.15"/>
                                        </LinearGradientBrush>
                                    </Border.Background>
                                </Border>
                                <Border x:Name="wash" CornerRadius="15" Background="#FFFFFF" Opacity="0"/>
                                <Border x:Name="ring" BorderThickness="4" CornerRadius="22" Margin="-8" Opacity="0" BorderBrush="#F6FBFF"/>
                                <Viewbox StretchDirection="DownOnly" Margin="17,7" HorizontalAlignment="Center">
                                    <StackPanel Orientation="Horizontal" VerticalAlignment="Center">
                                        <TextBlock x:Name="symbol" Text="${primary?'&#xE768;':'&#xE713;'}" FontSize="34" FontFamily="Segoe MDL2 Assets"
                                            Foreground="{TemplateBinding Foreground}" VerticalAlignment="Center" Margin="0,2,17,0"/>
                                        <ContentPresenter VerticalAlignment="Center" TextElement.FontSize="${primary?39:31}"
                                            TextElement.FontWeight="SemiBold" TextElement.Foreground="{TemplateBinding Foreground}"/>
                                    </StackPanel>
                                </Viewbox>
                            </Grid>
                            <ControlTemplate.Triggers>
                                ${primary?[
                                   ['IsInstalled','False','E896'],['IsInstalling','True','E895'],['IsUninstalling','True','E895'],
                                   ['IsLaunching','True','E895'],['IsRunning','True','E7F8']
                                ].map(([prop,val,icon])=>'<DataTrigger Binding="{Binding '+prop+'}" Value="'+val+'"><Setter TargetName="symbol" Property="Text" Value="&#x'+icon+';"/></DataTrigger>').join('\n'):''}
                                <Trigger Property="IsKeyboardFocusWithin" Value="True">
                                    <Setter TargetName="ring" Property="Opacity" Value="1"/>
                                    <Setter TargetName="wash" Property="Opacity" Value=".10"/>
                                    <Trigger.EnterActions><BeginStoryboard><Storyboard>
                                        <DoubleAnimation Storyboard.TargetName="sheen" Storyboard.TargetProperty="(Border.Background).(GradientBrush.GradientStops)[0].(GradientStop.Offset)" From="-.52" To="1.06" Duration="0:0:0.65" FillBehavior="Stop"/>
                                        <DoubleAnimation Storyboard.TargetName="sheen" Storyboard.TargetProperty="(Border.Background).(GradientBrush.GradientStops)[1].(GradientStop.Offset)" From="-.30" To="1.28" Duration="0:0:0.65" FillBehavior="Stop"/>
                                        <DoubleAnimation Storyboard.TargetName="sheen" Storyboard.TargetProperty="(Border.Background).(GradientBrush.GradientStops)[2].(GradientStop.Offset)" From="-.15" To="1.43" Duration="0:0:0.65" FillBehavior="Stop"/>
                                        <DoubleAnimation Storyboard.TargetName="zoom" Storyboard.TargetProperty="ScaleX" To="1.027" Duration="0:0:0.135" DecelerationRatio=".93"/>
                                        <DoubleAnimation Storyboard.TargetName="zoom" Storyboard.TargetProperty="ScaleY" To="1.055" Duration="0:0:0.135" DecelerationRatio=".93"/>
                                    </Storyboard></BeginStoryboard></Trigger.EnterActions>
                                    <Trigger.ExitActions><BeginStoryboard><Storyboard>
                                        <DoubleAnimation Storyboard.TargetName="zoom" Storyboard.TargetProperty="ScaleX" To="1" Duration="0:0:0.11"/>
                                        <DoubleAnimation Storyboard.TargetName="zoom" Storyboard.TargetProperty="ScaleY" To="1" Duration="0:0:0.11"/>
                                    </Storyboard></BeginStoryboard></Trigger.ExitActions>
                                </Trigger>
                                <Trigger Property="IsMouseOver" Value="True">
                                    <Setter TargetName="ring" Property="Opacity" Value=".86"/>
                                    <Setter TargetName="wash" Property="Opacity" Value=".16"/>
                                </Trigger>
                                <Trigger Property="IsPressed" Value="True"><Setter Property="Opacity" Value=".68"/></Trigger>
                                <Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value=".55"/></Trigger>
                            </ControlTemplate.Triggers>
                        </ControlTemplate>
                    </Setter.Value></Setter>
                    ${primary?`<Style.Triggers>
                        <DataTrigger Binding="{Binding IsInstalled}" Value="False">
                            <Setter Property="Background"><Setter.Value>${gradient([[0,'79EAFF'],[1,'76B8FF']])}</Setter.Value></Setter>
                        </DataTrigger>
                        <DataTrigger Binding="{Binding IsRunning}" Value="True"><Setter Property="Background" Value="#82E7FA"/></DataTrigger>
                    </Style.Triggers>`:''}
                </Style>
            </ButtonEx.Style>
        </ButtonEx>`;
    const states = [
        ['IsInstalled','Instalado','59F8DC'],
        ['IsInstalling','Instalando','8EE4FF'],
        ['IsUninstalling','Desinstalando','FFD598'],
        ['IsLaunching','Iniciando','59F8DC'],
        ['IsRunning','En ejecución','59F8DC']
    ];
    const xaml = `
    <Grid.RowDefinitions>
      <RowDefinition Height="113"/>
      <RowDefinition Height="46*"/>
      <RowDefinition Height="147"/>
      <RowDefinition Height="54*"/>
      <RowDefinition Height="85"/>
    </Grid.RowDefinitions>

    ${veil(gradient([[0,'060B12'],[.52,'17394D'],[1,'0A172D']],'1,1'))}
    ${require('./horizon.cjs')(true)}
    <FadeImage Grid.RowSpan="5" x:Name="PART_ImageBackground" HorizontalAlignment="Center" VerticalAlignment="Top" IsHitTestVisible="False"/>
    <Image x:Name="posterWide" Source="{DynamicResource LumaHero}" Stretch="UniformToFill" HorizontalAlignment="Stretch"
           VerticalAlignment="Stretch" Grid.RowSpan="3" IsHitTestVisible="False" RenderOptions.BitmapScalingMode="HighQuality"/>
    ${veil(gradient([[0,'BD060B12'],[.16,'01060B12'],[.32,'07060B12'],[.48,'AD060B12'],[.57,'F4060B12'],[.79,'FF060B12']],'0,1'))}
    ${veil(gradient([[0,'D7060B12'],[.37,'95060B12'],[.66,'28030D1C'],[1,'10060815']]))}
    <DockPanel Margin="88,0" VerticalAlignment="Center" LastChildFill="False">
      <Path VerticalAlignment="Center" Data="M0,34 L13,0 24,0 11,34Z M17,34 L30,0 41,0 28,34Z M34,34 L47,0 58,0 45,34Z">
          <Path.Fill>${gradient([[0,'59F8DC'],[.59,'79EAFF'],[1,'5089FF']])}</Path.Fill>
      </Path>
      <TextBlock Margin="17,0,0,1" Text="L U M A" FontSize="30" FontWeight="Bold" Foreground="#F4FCFF" VerticalAlignment="Center"/>
      <Path Stroke="#B2C6D9" Opacity=".76" StrokeThickness="2" Margin="29,0" VerticalAlignment="Center" Data="M 0,0 L 7,7 0,14"/>
      <TextBlock Text="Biblioteca" FontSize="27" Foreground="#DEEBF4" VerticalAlignment="Center"/>
      <Border DockPanel.Dock="Right" Background="#9D09131D" BorderBrush="#40A1C1D1" BorderThickness="1" CornerRadius="31" Padding="22,11">
         <StackPanel Orientation="Horizontal" VerticalAlignment="Center">
            <Image Height="31" Margin="0,0,12,0" Source="{Binding LibraryPlugin.LibraryIcon}" RenderOptions.BitmapScalingMode="HighQuality"/>
            <TextBlock Text="{Binding Source.Name, TargetNullValue='Local', FallbackValue='Local'}" FontSize="24" Foreground="#EAF6FF" MaxWidth="420" TextTrimming="CharacterEllipsis" VerticalAlignment="Center"/>
            <Border Width="1" Height="24" Margin="22,0" Background="#58ADCEE2"/>
            <Ellipse Width="11" Height="11" Margin="0,0,14,0" Fill="{Binding Foreground,ElementName=statusLabel}"/>
            <TextBlock x:Name="statusLabel" FontSize="23" FontWeight="SemiBold">
                <TextBlock.Style><Style TargetType="TextBlock">
                    <Setter Property="Text" Value="Sin instalar"/>
                    <Setter Property="Foreground" Value="#86D9FF"/>
                    <Style.Triggers>
                      ${states.map(([prop,label,color])=>'<DataTrigger Binding="{Binding '+prop+'}" Value="True"><Setter Property="Text" Value="'+label+'"/><Setter Property="Foreground" Value="#'+color+'"/></DataTrigger>').join('\n')}
                    </Style.Triggers>
                </Style></TextBlock.Style>
            </TextBlock>
         </StackPanel>
      </Border>
    </DockPanel>

    <Grid Grid.Row="1" Margin="88,4,112,36" x:Name="headline">
        <Grid.RenderTransform><TranslateTransform x:Name="lift"/></Grid.RenderTransform>
        <DockPanel VerticalAlignment="Bottom" HorizontalAlignment="Left">
            <Viewbox DockPanel.Dock="Top" HorizontalAlignment="Left" StretchDirection="DownOnly">
                <StackPanel Orientation="Horizontal" Margin="5,0,0,12">
                    <Border Height="5" Width="55" CornerRadius="2.5" Margin="0,0,21,0" VerticalAlignment="Center">
                        <Border.Background>${gradient([[0,'59F8DC'],[1,'79EAFF']])}</Border.Background>
                    </Border>
                    <TextBlock x:Name="heart" Text="&#xEB52;" FontFamily="Segoe MDL2 Assets" FontSize="29" VerticalAlignment="Center" Margin="0,0,18,0" Foreground="#FFA8C0"/>
                    <TextBlock Text="{Binding Game.Genres[0].Name, TargetNullValue='Juego', FallbackValue='Juego'}" FontSize="28" Foreground="#8AFFF0" FontWeight="SemiBold"/>
                    <TextBlock Text="{Binding ReleaseYear, StringFormat='    ·    {0}', TargetNullValue='', FallbackValue=''}" FontSize="28" FontWeight="SemiBold" Foreground="#E6F4FF"/>
                </StackPanel>
            </Viewbox>
            <Viewbox StretchDirection="DownOnly" HorizontalAlignment="Left">
                <Grid HorizontalAlignment="Left">
                <Image Source="{DynamicResource LumaLogo}" x:Name="logoArt" MaxHeight="232" MaxWidth="780" HorizontalAlignment="Left" Stretch="Uniform" RenderOptions.BitmapScalingMode="HighQuality"/>
                <TextBlock x:Name="title" Visibility="Collapsed" Text="{Binding DisplayName, NotifyOnTargetUpdated=True}" FontFamily="Segoe UI" FontWeight="Bold"
                   TextWrapping="Wrap" MaxWidth="1250" FontSize="94" Foreground="White" LineStackingStrategy="BlockLineHeight" LineHeight="110">
                   <TextBlock.Effect><DropShadowEffect ShadowDepth="3" BlurRadius="18" Opacity=".48" Color="#030816"/></TextBlock.Effect>
                </TextBlock>
                </Grid>
            </Viewbox>
        </DockPanel>
    </Grid>
    <Grid x:Name="actions" Grid.Row="2">
      <Grid.RenderTransform><TranslateTransform x:Name="rise"/></Grid.RenderTransform>
      <Border IsHitTestVisible="False" Width="640" Margin="-40,-70,0,-24" HorizontalAlignment="Left">
         <Border.Background><RadialGradientBrush><GradientStop Color="#5459F8DC" Offset="0"/><GradientStop Color="#0059F8DC" Offset="1"/></RadialGradientBrush></Border.Background>
      </Border>
      <Grid Margin="92,0,88,55" HorizontalAlignment="Left" Width="740">
        <Grid.ColumnDefinitions><ColumnDefinition Width="*"/><ColumnDefinition Width=".95*"/></Grid.ColumnDefinitions>
        ${button(true)}
        ${button(false)}
      </Grid>
    </Grid>

    <Grid Grid.Row="3" x:Name="summary">
      <Grid.RenderTransform><TranslateTransform x:Name="reveal"/></Grid.RenderTransform>
      <Border Background="#EE0A111B"/>
      <Rectangle IsHitTestVisible="False">
         <Rectangle.Fill><RadialGradientBrush Center=".09,.2" GradientOrigin=".09,.2" RadiusX=".52" RadiusY="1.2">
            <GradientStop Color="#3869DEEF" Offset="0"/><GradientStop Color="#155089FF" Offset=".53"/><GradientStop Color="#005089FF" Offset="1"/>
         </RadialGradientBrush></Rectangle.Fill>
      </Rectangle>
      <Rectangle Height="2" VerticalAlignment="Top" IsHitTestVisible="False">
        <Rectangle.Fill>${gradient([[0,'0025506A'],[.09,'A459F8DC'],[.37,'735DABFA'],[.8,'105089FF'],[1,'005089FF']])}</Rectangle.Fill>
      </Rectangle>
      <Grid Margin="88,36,88,36">
        <Grid.ColumnDefinitions>
          <ColumnDefinition Width="1.55*" MaxWidth="248"/>
          <ColumnDefinition Width="6.3*"/>
          <ColumnDefinition Width="3.2*" MaxWidth="540"/>
        </Grid.ColumnDefinitions>
      <Viewbox HorizontalAlignment="Left" VerticalAlignment="Center" StretchDirection="DownOnly">
        <Border Width="246" Height="328" BorderBrush="#30496B81" BorderThickness="1" CornerRadius="11" ClipToBounds="True">
           <Border.Background>${gradient([[0,'276687'],[1,'0D1D31']],'1,1')}</Border.Background>
           <Grid>
               <Grid>
                   <Grid.Style><Style TargetType="Grid"><Setter Property="Visibility" Value="Collapsed"/><Style.Triggers>
                       <DataTrigger Binding="{Binding CoverImage}" Value="{x:Null}"><Setter Property="Visibility" Value="Visible"/></DataTrigger>
                       <DataTrigger Binding="{Binding CoverImage}" Value=""><Setter Property="Visibility" Value="Visible"/></DataTrigger>
                   </Style.Triggers></Style></Grid.Style>
                   <Ellipse Margin="0,51,0,0" HorizontalAlignment="Center" VerticalAlignment="Top" Width="108" Height="108" StrokeThickness="15" Stroke="#36BBF2FF"/>
                   <Path Fill="#55113657" Stroke="#6F86DDFF" StrokeThickness="2" Data="M0,187 L42,146 102,209 196,104 246,162 246,330 0,330Z"/>
                   <TextBlock Text="{Binding DisplayName}" TextWrapping="Wrap" VerticalAlignment="Bottom" Margin="15,0,15,21" Foreground="White" FontWeight="SemiBold" FontSize="22" MaxHeight="93" TextTrimming="CharacterEllipsis"/>
               </Grid>
               <Image x:Name="PART_ImageCover" Width="244" Height="326" Stretch="Uniform" RenderOptions.BitmapScalingMode="HighQuality"/>
           </Grid>
        </Border>
      </Viewbox>


        <Grid Grid.Column="1" Margin="39,0,53,0">
           <Grid.RowDefinitions><RowDefinition Height="49"/><RowDefinition Height="52"/><RowDefinition Height="*"/></Grid.RowDefinitions>
           <TextBlock Text="Acerca del juego" FontSize="34" FontWeight="SemiBold" Foreground="#F2F8FF"/>
           <Viewbox Grid.Row="1" StretchDirection="DownOnly" HorizontalAlignment="Left" VerticalAlignment="Top">
             <TextBlock Text="{Binding Game.Developers[0].Name, FallbackValue='Biblioteca', TargetNullValue='Biblioteca'}" Foreground="#8BF3E5" FontSize="24" FontWeight="SemiBold"/>
           </Viewbox>
         <Border Grid.Row="2" CornerRadius="13" BorderThickness="2" Padding="12,10,12,6" Margin="-14,-3,-8,0" x:Name="wrapDescription">
            <ScrollViewerEx CustomScrollAmount="64" x:Name="PART_ScrollHtmlDescription" FocusVisualStyle="{x:Null}"
                            VerticalScrollBarVisibility="Auto" HorizontalScrollBarVisibility="Disabled" Focusable="True" Background="Transparent">
                <HtmlTextView x:Name="PART_HtmlDescription" Margin="0,0,12,0" HtmlFontSize="23"
                              HtmlForeground="{DynamicResource TextColor}" LinkForeground="{DynamicResource GlyphColor}" FocusVisualStyle="{x:Null}"/>
            </ScrollViewerEx>
         </Border>
         <TextBlock Grid.Row="2" TextWrapping="Wrap" Text="Todavía no hay una descripción en la biblioteca."
                    Foreground="#AAC3D7" FontSize="24" Visibility="Collapsed" x:Name="missingDescription"/>
      </Grid>

        <Border Grid.Column="2" BorderThickness="1,0,0,0" BorderBrush="#373D7493" Padding="49,0,0,0">
          <Grid>
            <Grid.RowDefinitions>
              <RowDefinition Height="58"/>
              <RowDefinition Height="*"/><RowDefinition Height="*"/><RowDefinition Height="*"/><RowDefinition Height="*"/>
            </Grid.RowDefinitions>
            <TextBlock Text="Tu actividad" FontSize="34" FontWeight="SemiBold" Foreground="#F2F8FF"/>
            ${stat(1,'E916','Tiempo de juego','{Binding Playtime, Converter={StaticResource PlayTimeToStringConverter}}')}
            ${stat(2,'E823','Última partida','{Binding LastActivity, Converter={StaticResource DateTimeToLastPlayedConverter}}')}
            ${stat(3,'E7FC','Sesiones','{Binding PlayCount}')}
            ${stat(4,'E7F4','Plataforma',"{Binding Game.Platforms[0].Name, TargetNullValue='—', FallbackValue='—'}")}
          </Grid>
        </Border>
      </Grid>
    </Grid>
    <Grid Grid.Row="4" Background="#050A10">
       <Grid Margin="84,0,84,6">
         <Viewbox HorizontalAlignment="Left" StretchDirection="DownOnly">
            <StackPanel Orientation="Horizontal">${key('LB')}<Border Width="12"/>${key('RB')}${prompt('Cambiar de juego')}</StackPanel>
         </Viewbox>
         <Viewbox HorizontalAlignment="Right" StretchDirection="DownOnly">
            <StackPanel Orientation="Horizontal">${key('A')}${prompt('Seleccionar')}<Border Width="36"/>${key('B')}${prompt('Volver')}</StackPanel>
         </Viewbox>
       </Grid>
    </Grid>
    </Grid>
    <ControlTemplate.Triggers>
        <Trigger SourceName="logoArt" Property="Source" Value="{x:Null}">
            <Setter TargetName="title" Property="Visibility" Value="Visible"/>
            <Setter TargetName="logoArt" Property="Visibility" Value="Collapsed"/>
        </Trigger>
        <Trigger SourceName="PART_ScrollHtmlDescription" Property="IsKeyboardFocusWithin" Value="True">
            <Setter TargetName="wrapDescription" Property="BorderBrush" Value="#CC59F8DC"/>
            <Setter TargetName="wrapDescription" Property="Background" Value="#26156F73"/>
        </Trigger>
        <DataTrigger Binding="{Binding Favorite}" Value="False"><Setter TargetName="heart" Property="Visibility" Value="Collapsed"/></DataTrigger>
        ${['{x:Null}',''].map(value=>`<DataTrigger Binding="{Binding Description}" Value="${value}">
            <Setter TargetName="wrapDescription" Property="Visibility" Value="Collapsed"/>
            <Setter TargetName="missingDescription" Property="Visibility" Value="Visible"/>
        </DataTrigger>`).join('\n')}
        <Trigger Property="IsVisible" Value="True">
            <Trigger.EnterActions><BeginStoryboard><Storyboard>
                <DoubleAnimation Storyboard.TargetName="actions" Storyboard.TargetProperty="Opacity" From=".25" To="1" Duration="0:0:0.19" FillBehavior="Stop"/>
                <DoubleAnimation Storyboard.TargetName="rise" Storyboard.TargetProperty="Y" From="19" To="0" DecelerationRatio=".91" Duration="0:0:0.24" FillBehavior="Stop"/>
                <DoubleAnimation Storyboard.TargetName="summary" Storyboard.TargetProperty="Opacity" From="0" To="1" Duration="0:0:0.285" FillBehavior="Stop"/>
                <DoubleAnimation Storyboard.TargetName="reveal" Storyboard.TargetProperty="Y" From="27" To="0" DecelerationRatio=".93" Duration="0:0:0.31" FillBehavior="Stop"/>
            </Storyboard></BeginStoryboard></Trigger.EnterActions>
        </Trigger>
        <EventTrigger RoutedEvent="Binding.TargetUpdated" SourceName="title">
            <BeginStoryboard><Storyboard>
                <DoubleAnimation Storyboard.TargetName="headline" Storyboard.TargetProperty="Opacity" From="0" To="1" Duration="0:0:0.27" AccelerationRatio=".8" FillBehavior="Stop"/>
                <DoubleAnimation Storyboard.TargetName="lift" Storyboard.TargetProperty="Y" From="27" To="0" DecelerationRatio=".9" Duration="0:0:0.24" FillBehavior="Stop"/>
            </Storyboard></BeginStoryboard>
        </EventTrigger>
    </ControlTemplate.Triggers>`;
    write(path, original.slice(0,start) + xaml + original.slice(end+'</Grid>'.length));
};
// Only the selected title is rendered. Playnite controls the live data.
