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
    const field = (col, label, binding) => `
        <StackPanel Grid.Column="${col}" Margin="16,0,12,0" VerticalAlignment="Center">
            <TextBlock Text="${label}" Foreground="#99BFD6" FontSize="18" FontWeight="SemiBold"/>
            <Viewbox StretchDirection="DownOnly" HorizontalAlignment="Left" Margin="0,6,0,0">
                <TextBlock Text="${binding}" Foreground="#F8FCFF" FontSize="26" FontWeight="SemiBold"/>
            </Viewbox>
        </StackPanel>`;
    const labels = (row, label, binding) => `
        <StackPanel Grid.Row="${row}" VerticalAlignment="Center">
            <TextBlock Text="${label}" Foreground="#98BDD5" FontSize="18" FontWeight="SemiBold"/>
            <Viewbox HorizontalAlignment="Left" StretchDirection="DownOnly" Margin="0,4,0,0">
                <TextBlock Text="{Binding ${binding}, TargetNullValue='—', FallbackValue='—'}" TextWrapping="Wrap"
                    MaxWidth="420" FontSize="24" Foreground="#E2F0F9"/>
            </Viewbox>
        </StackPanel>`;
    const button = primary => `
        <ButtonEx x:Name="${primary?'PART_ButtonContext':'PART_ButtonOptions'}" Grid.Column="${primary?0:1}"
                ${primary?'':'Content="{DynamicResource LOCGameOptions}"'} Margin="0,0,24,0"
                FocusVisualStyle="{x:Null}" Cursor="Hand" HorizontalContentAlignment="Center" FontWeight="SemiBold">
            <ButtonEx.Style>
                <Style TargetType="ButtonEx">
                    <Setter Property="Foreground" Value="#FFFFFF"/>
                    <Setter Property="Background"><Setter.Value>
                        ${gradient(primary?[[0,'66AD2D'],[1,'388615']]:[[0,'334957'],[1,'2C4051']])}
                    </Setter.Value></Setter>
                    <Setter Property="Template"><Setter.Value>
                        <ControlTemplate TargetType="ButtonEx">
                            <Grid RenderTransformOrigin=".5,.5" UseLayoutRounding="True">
                                <Grid.RenderTransform><ScaleTransform x:Name="zoom"/></Grid.RenderTransform>
                                <Border Background="{TemplateBinding Background}" CornerRadius="5" BorderThickness="1" BorderBrush="#30FFFFFF"/>
                                <Border x:Name="wash" CornerRadius="5" Background="#FFFFFF" Opacity="0"/>
                                <Border x:Name="ring" BorderThickness="4" CornerRadius="9" Margin="-6" Opacity="0" BorderBrush="#F6FBFF"/>
                                <Viewbox StretchDirection="DownOnly" Margin="17,7" HorizontalAlignment="Center">
                                    <StackPanel Orientation="Horizontal" VerticalAlignment="Center">
                                        <TextBlock x:Name="symbol" Text="${primary?'&#xE768;':'&#xE713;'}" FontSize="29" FontFamily="Segoe MDL2 Assets"
                                            Foreground="White" VerticalAlignment="Center" Margin="0,1,15,0"/>
                                        <ContentPresenter VerticalAlignment="Center" TextElement.FontSize="${primary?35:27}"
                                            TextElement.FontWeight="SemiBold" TextElement.Foreground="White"/>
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
                            <Setter Property="Background"><Setter.Value>${gradient([[0,'139EDA'],[1,'166AC4']])}</Setter.Value></Setter>
                        </DataTrigger>
                        <DataTrigger Binding="{Binding IsRunning}" Value="True"><Setter Property="Background" Value="#087798"/></DataTrigger>
                    </Style.Triggers>`:''}
                </Style>
            </ButtonEx.Style>
        </ButtonEx>`;
    const states = [
        ['IsInstalled','Instalado','A4E883'],
        ['IsInstalling','Instalando','8EE4FF'],
        ['IsUninstalling','Desinstalando','FFD598'],
        ['IsLaunching','Iniciando','A4E883'],
        ['IsRunning','En ejecución','A4E883']
    ];
    const xaml = `
    <Grid.RowDefinitions>
        <RowDefinition Height="78"/>
        <RowDefinition Height="46*"/>
        <RowDefinition Height="128"/>
        <RowDefinition Height="54*"/>
        <RowDefinition Height="78"/>
    </Grid.RowDefinitions>

    ${veil(gradient([[0,'102D46'],[.53,'244B68'],[1,'171F39']],'1,.9'))}
    ${require('./horizon.cjs')(true)}
    <FadeImage Grid.RowSpan="5" x:Name="PART_ImageBackground" HorizontalAlignment="Center" VerticalAlignment="Top" IsHitTestVisible="False"/>
    ${veil(gradient([[0,'470A1621'],[.28,'050A1621'],[.49,'CC0B1723'],[.62,'FA0F1B26'],[1,'FF0B131C']],'0,1'))}
    ${veil(gradient([[0,'CC0A141C'],[.43,'700C1825'],[.8,'00101B25']]))}

    <Grid Background="#BA0C161F">
      <DockPanel Margin="84,0" LastChildFill="False" VerticalAlignment="Center">
        <Path Fill="#E8F6FD" VerticalAlignment="Center" Margin="0,0,18,0" Data="M 1 0 L 10 0 10 31 1 31 Z M 14 0 L 21 0 21 31 14 31 Z M 24 2 L 31 0 39 29 32 31 Z"/>
        <TextBlock Text="Biblioteca" FontSize="29" FontWeight="SemiBold" Foreground="White" VerticalAlignment="Center"/>
        <Path Stroke="#96B8CC" StrokeThickness="2" Margin="22,0" VerticalAlignment="Center" Data="M 0,0 L 7,7 0,14"/>
        <Image Height="31" Margin="0,0,12,0" Source="{Binding LibraryPlugin.LibraryIcon}" RenderOptions.BitmapScalingMode="Fant"/>
        <TextBlock Text="{Binding Source.Name, TargetNullValue='Local', FallbackValue='Local'}" FontSize="24" Foreground="#CCE0EE" VerticalAlignment="Center"/>
        <StackPanel DockPanel.Dock="Right" Orientation="Horizontal" VerticalAlignment="Center">
            <Ellipse x:Name="statusDot" Width="11" Height="11" Margin="0,0,13,0" Fill="{Binding Foreground,ElementName=statusLabel}"/>
            <TextBlock x:Name="statusLabel" FontSize="23" FontWeight="SemiBold">
                <TextBlock.Style><Style TargetType="TextBlock">
                    <Setter Property="Text" Value="Sin instalar"/>
                    <Setter Property="Foreground" Value="#A4D8FA"/>
                    <Style.Triggers>
                        ${states.map(([prop,label,color])=>'<DataTrigger Binding="{Binding '+prop+'}" Value="True"><Setter Property="Text" Value="'+label+'"/><Setter Property="Foreground" Value="#'+color+'"/></DataTrigger>').join('\n')}
                    </Style.Triggers>
                </Style></TextBlock.Style>
            </TextBlock>
        </StackPanel>
      </DockPanel>
    </Grid>

    <Grid Grid.Row="1" Margin="84,22,84,32" x:Name="headline">
        <Grid.RenderTransform><TranslateTransform x:Name="lift"/></Grid.RenderTransform>
        <Viewbox HorizontalAlignment="Left" StretchDirection="DownOnly" VerticalAlignment="Bottom">
            <StackPanel>
                <StackPanel Orientation="Horizontal" Margin="3,0,0,9">
                    <TextBlock x:Name="heart" Text="&#xEB52;" FontFamily="Segoe MDL2 Assets" FontSize="27" Margin="0,1,18,0" Foreground="#89DCFF"/>
                    <TextBlock Text="{Binding Game.Genres[0].Name, TargetNullValue='Juego', FallbackValue='Juego'}" FontSize="25" Foreground="#B6E6FF" FontWeight="SemiBold"/>
                    <TextBlock Text="{Binding ReleaseYear, StringFormat='   ·   {0}', TargetNullValue='', FallbackValue=''}" FontSize="25" Foreground="#DDE7EF"/>
                </StackPanel>
                <TextBlock x:Name="title" Text="{Binding DisplayName, NotifyOnTargetUpdated=True}" FontFamily="Segoe UI Semibold" TextWrapping="Wrap"
                    MaxWidth="1340" FontSize="74" Foreground="White" LineStackingStrategy="BlockLineHeight" LineHeight="92"/>
            </StackPanel>
        </Viewbox>
    </Grid>

    <Grid Grid.Row="2" x:Name="actions" Background="#D31A2935">
        <Grid.RenderTransform><TranslateTransform x:Name="rise"/></Grid.RenderTransform>
        <Border Height="1" Background="#2EFFFFFF" VerticalAlignment="Top"/>
        <Grid Margin="84,26">
            <Grid.ColumnDefinitions>
                <ColumnDefinition Width="1.13*"/><ColumnDefinition Width="1.13*"/>
                <ColumnDefinition Width="1.17*"/><ColumnDefinition Width="1.2*"/>
                <ColumnDefinition Width=".89*"/><ColumnDefinition Width=".7*"/>
            </Grid.ColumnDefinitions>
            ${button(true)}
            ${button(false)}
            ${field(2,'TIEMPO DE JUEGO','{Binding Playtime, Converter={StaticResource PlayTimeToStringConverter}}')}
            ${field(3,'ÚLTIMA PARTIDA','{Binding LastActivity, Converter={StaticResource DateTimeToLastPlayedConverter}}')}
            ${field(4,'LANZAMIENTO',"{Binding ReleaseDate, TargetNullValue='—', FallbackValue='—'}")}
            ${field(5,'SESIONES','{Binding PlayCount}')}
        </Grid>
    </Grid>

    <Grid Grid.Row="3" Margin="84,34,84,33" x:Name="summary">
      <Grid.RenderTransform><TranslateTransform x:Name="reveal"/></Grid.RenderTransform>
      <Grid.ColumnDefinitions>
        <ColumnDefinition Width="1.6*" MaxWidth="256"/>
        <ColumnDefinition Width="6.5*"/>
        <ColumnDefinition Width="2.6*" MaxWidth="448"/>
      </Grid.ColumnDefinitions>

      <Viewbox HorizontalAlignment="Left" VerticalAlignment="Top" StretchDirection="DownOnly">
        <Border Width="246" Height="328" BorderBrush="#30496B81" BorderThickness="1" CornerRadius="4" ClipToBounds="True">
           <Border.Background>${gradient([[0,'276687'],[1,'0D1D31']],'1,1')}</Border.Background>
           <Grid>
               <Grid>
                   <Grid.Style><Style TargetType="Grid"><Setter Property="Visibility" Value="Collapsed"/><Style.Triggers>
                       <DataTrigger Binding="{Binding CoverImage}" Value="{x:Null}"><Setter Property="Visibility" Value="Visible"/></DataTrigger>
                       <DataTrigger Binding="{Binding CoverImage}" Value=""><Setter Property="Visibility" Value="Visible"/></DataTrigger>
                   </Style.Triggers></Style></Grid.Style>
                   <Ellipse Margin="0,51,0,0" HorizontalAlignment="Center" VerticalAlignment="Top" Width="108" Height="108" StrokeThickness="15" Stroke="#36BBF2FF"/>
                   <Path Fill="#55113657" Stroke="#6F86DDFF" StrokeThickness="2" Data="M0,187 L42,146 102,209 196,104 246,162 246,330 0,330Z"/>
                   <TextBlock Text="{Binding Name}" TextWrapping="Wrap" VerticalAlignment="Bottom" Margin="15,0,15,21" Foreground="White" FontWeight="SemiBold" FontSize="22" MaxHeight="93" TextTrimming="CharacterEllipsis"/>
               </Grid>
               <Image x:Name="PART_ImageCover" Width="244" Height="326" Stretch="Uniform" RenderOptions.BitmapScalingMode="HighQuality"/>
           </Grid>
        </Border>
      </Viewbox>

      <Grid Grid.Column="1" Margin="38,0,48,0">
         <Grid.RowDefinitions><RowDefinition Height="53"/><RowDefinition Height="*"/></Grid.RowDefinitions>
         <TextBlock Text="Acerca del juego" FontSize="30" FontWeight="SemiBold" Foreground="White"/>
         <Border Grid.Row="1" CornerRadius="4" BorderThickness="2" Padding="12,10,12,6" Margin="-14,-3,-8,0" x:Name="wrapDescription">
            <ScrollViewerEx CustomScrollAmount="64" x:Name="PART_ScrollHtmlDescription" FocusVisualStyle="{x:Null}"
                            VerticalScrollBarVisibility="Auto" HorizontalScrollBarVisibility="Disabled" Focusable="True" Background="Transparent">
                <HtmlTextView x:Name="PART_HtmlDescription" Margin="0,0,12,0" HtmlFontSize="23"
                              HtmlForeground="{DynamicResource TextColor}" LinkForeground="{DynamicResource GlyphColor}" FocusVisualStyle="{x:Null}"/>
            </ScrollViewerEx>
         </Border>
         <TextBlock Grid.Row="1" TextWrapping="Wrap" Text="Todavía no hay una descripción en la biblioteca."
                    Foreground="#AAC3D7" FontSize="24" Visibility="Collapsed" x:Name="missingDescription"/>
      </Grid>
      <Border Grid.Column="2" BorderThickness="1,0,0,0" BorderBrush="#384D677A" Padding="40,0,0,6">
        <Grid>
           <Grid.RowDefinitions>
             <RowDefinition Height="54"/><RowDefinition Height="*"/><RowDefinition Height="*"/><RowDefinition Height="*"/>
           </Grid.RowDefinitions>
           <TextBlock Text="Información" FontSize="30" FontWeight="SemiBold" Foreground="White"/>
           ${labels(1,'PLATAFORMA','Game.Platforms[0].Name')}
           ${labels(2,'DESARROLLADOR','Game.Developers[0].Name')}
           ${labels(3,'EDITOR','Game.Publishers[0].Name')}
        </Grid>
      </Border>
    </Grid>

    <Grid Grid.Row="4" Background="#0C131B">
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
        <Trigger SourceName="PART_ScrollHtmlDescription" Property="IsKeyboardFocusWithin" Value="True">
            <Setter TargetName="wrapDescription" Property="BorderBrush" Value="#BB99DAFF"/>
            <Setter TargetName="wrapDescription" Property="Background" Value="#330E3452"/>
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
                <DoubleAnimation Storyboard.TargetName="headline" Storyboard.TargetProperty="Opacity" From=".16" To="1" Duration="0:0:0.19" FillBehavior="Stop"/>
                <DoubleAnimation Storyboard.TargetName="lift" Storyboard.TargetProperty="Y" From="19" To="0" DecelerationRatio=".9" Duration="0:0:0.24" FillBehavior="Stop"/>
            </Storyboard></BeginStoryboard>
        </EventTrigger>
    </ControlTemplate.Triggers>`;
    write(path, original.slice(0,start) + xaml + original.slice(end+'</Grid>'.length));
};
// Only the selected title is rendered. Playnite controls the live data.
