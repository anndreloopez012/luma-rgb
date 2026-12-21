'use strict';

// Fullscreen 10.67 assigns the image bindings, the context label and both
// commands to the named controls. Leave these seven parts in the host scope.
module.exports = function detail(read, write) {
    const lighting = require('./cover-motion.cjs');
    const path = 'Views/GameDetails';
    const original = read(path);
    const start = original.indexOf('<Grid.ColumnDefinitions>');
    const end = original.lastIndexOf('</Grid>');
    if (start < 0 || end < start || !original.includes('x:Name="PART_ViewHost"'))
        throw Error('GameDetails necesita la plantilla original de Playnite 10.67.');

    const gradient = (colors, direction='1,0') =>
      '<LinearGradientBrush StartPoint="0,0" EndPoint="'+direction+'">'+
      colors.map(([offset,color])=>'<GradientStop Offset="'+offset+'" Color="#'+color+'"/>').join('')+'</LinearGradientBrush>';
    const veil = brush => '<Border Grid.RowSpan="2" IsHitTestVisible="False"><Border.Background>'+brush+'</Border.Background></Border>';
    const key = id => '<ContentControl ContentTemplate="{DynamicResource ButtonPrompt'+id+'}" Focusable="False" VerticalAlignment="Center" Height="32"/>';
    const prompt = label => '<TextBlock FontSize="23" Foreground="#E6F0F6" Margin="13,0,0,0" VerticalAlignment="Center" Text="'+label+'"/>';
    const glyph = (icon,size,tint) => '<TextBlock Text="&#x'+icon+';" FontFamily="Segoe MDL2 Assets" FontSize="'+size+'" Foreground="#'+tint+'" VerticalAlignment="Center"/>';
    // Null and empty values should not leave stray labels or empty bars.
    const omit = (target, property='Text') => ['{x:Null}',''].map(value=>`
        <Trigger SourceName="${target}" Property="${property}" Value="${value}">
            <Setter TargetName="${target}Row" Property="Visibility" Value="Collapsed"/>
        </Trigger>`).join('');
    const facts = [
        ['vendor','E821','Desarrollo',"{Binding Game.Developers[0].Name, TargetNullValue='', FallbackValue=''}"],
        ['platform','E7F4','Plataforma',"{Binding Platforms, Converter={StaticResource ListToStringConverter}, TargetNullValue='', FallbackValue=''}"],
        ['release','E787','Lanzamiento',"{Binding ReleaseDate, TargetNullValue='', FallbackValue=''}"],
        ['publisher','E8F1','Distribución',"{Binding Game.Publishers[0].Name, TargetNullValue='', FallbackValue=''}"]
    ];
    const activity = [
        ['playtime','E916','Tiempo de juego','{Binding Playtime, Converter={StaticResource PlayTimeToStringConverter}}'],
        ['last','E823','Última partida',"{Binding LastActivity, Converter={StaticResource DateTimeToLastPlayedConverter}, TargetNullValue='', FallbackValue=''}"],
        ['sessions','E7FC','Sesiones','{Binding PlayCount}']
    ];
    const ratings = [['CriticScore','Crítica','75F4D4'],['CommunityScore','Comunidad','81D6FF'],['UserScore','Tu nota','D5B6FF']];
    const stat = ([id,icon,label,value]) => `
        <Grid Margin="0,5" x:Name="${id}Row">
          <Grid.ColumnDefinitions><ColumnDefinition Width="40"/><ColumnDefinition Width="Auto"/><ColumnDefinition Width="*"/></Grid.ColumnDefinitions>
          ${glyph(icon,27,'75EEEC')}
          <TextBlock Grid.Column="1" VerticalAlignment="Center" Text="${label}" FontSize="27" Foreground="#B8CFE1" Margin="5,0,18,0"/>
          <TextBlock Grid.Column="2" x:Name="${id}" Text="${value}" TextAlignment="Right" TextWrapping="Wrap"
                     VerticalAlignment="Center" Foreground="#F3F8FD" FontWeight="SemiBold" FontSize="27"/>
        </Grid>`;
    const rating=([name,label,color]) => `
        <StackPanel x:Name="${name}Row" Margin="0,0,36,0">
          <StackPanel Orientation="Horizontal">
             <TextBlock x:Name="${name}" Text="{Binding ${name}, TargetNullValue='', FallbackValue=''}"
                    FontSize="44" FontWeight="Bold" Foreground="#${color}"/>
             <TextBlock Text="/100" FontSize="22" Margin="4,0,0,8" VerticalAlignment="Bottom" Foreground="#99B6CE"/>
          </StackPanel>
          <TextBlock Text="${label}" FontSize="24" FontWeight="SemiBold" Foreground="#DCE8F3"/>
        </StackPanel>`;
    const button = index => {
        const primary=index===0, center=index===1;
        return `
        <ButtonEx x:Name="${primary?'PART_ButtonContext':center?'LumaCenter':'PART_ButtonOptions'}" Grid.Column="${index}"
                ${primary?'':center?'Content="Logros" InputHint="{DynamicResource ButtonPromptY}"':'Content="{DynamicResource LOCGameOptions}"'} Focusable="True" Margin="0,0,32,0"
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
                                        ${center?key('Y')+'<Border Width="16"/>':''}
                                        <TextBlock x:Name="symbol" Visibility="${center?'Collapsed':'Visible'}" Text="${primary?'&#xE768;':'&#xE713;'}" FontSize="34" FontFamily="Segoe MDL2 Assets"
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
    };
    const states = [
        ['IsInstalled','Instalado','59F8DC'],
        ['IsInstalling','Instalando','8EE4FF'],
        ['IsUninstalling','Desinstalando','FFD598'],
        ['IsLaunching','Iniciando','59F8DC'],
        ['IsRunning','En ejecución','59F8DC']
    ];
    const xaml = `

    <Grid.RowDefinitions><RowDefinition Height="*"/><RowDefinition Height="210"/></Grid.RowDefinitions>
    <Grid.InputBindings>
        <!-- Standalone keyboard fallback, also used by the D-pad without the extension. -->
        ${[['Down','LineDown'],['Up','LineUp'],['PageDown','PageDown'],['PageUp','PageUp'],['Home','ScrollToTop'],['End','ScrollToBottom']].map(([input,action])=>'<KeyBinding Key="'+input+'" Command="ScrollBar.'+action+'Command" CommandTarget="{Binding ElementName=PART_ScrollHtmlDescription}"/>').join('\n')}
    </Grid.InputBindings>

    <!-- The first focusable descendant is Playnite's context action. The dock
         stays visible even after a long scroll. No off-screen confirmation. -->
    <Grid Grid.Row="1" Background="#060B12" KeyboardNavigation.DirectionalNavigation="Cycle">
      <Grid.RowDefinitions><RowDefinition Height="142"/><RowDefinition Height="68"/></Grid.RowDefinitions>
      <Border Margin="0,0,0,-1" Grid.RowSpan="2">
        <Border.Background>${gradient([[0,'132331'],[.65,'0C1621'],[1,'070E18']],'1,.2')}</Border.Background>
      </Border>
      <Border Height="2" VerticalAlignment="Top">
        <Border.Background>${gradient([[0,'0025506A'],[.09,'A459F8DC'],[.37,'735DABFA'],[.8,'105089FF'],[1,'005089FF']])}</Border.Background>
      </Border>
      <Border IsHitTestVisible="False" Width="685" HorizontalAlignment="Left" Margin="-84,0,0,-40">
        <Border.Background><RadialGradientBrush><GradientStop Color="#5359F8DC" Offset="0"/><GradientStop Color="#0059F8DC" Offset="1"/></RadialGradientBrush></Border.Background>
      </Border>
      <Grid Margin="90,28,88,22" x:Name="actions">
        <Grid.RenderTransform><TranslateTransform x:Name="rise"/></Grid.RenderTransform>
        <Grid.ColumnDefinitions>
          <ColumnDefinition Width="350*"/><ColumnDefinition Width="410*"/><ColumnDefinition Width="420*"/><ColumnDefinition Width="548*"/>
        </Grid.ColumnDefinitions>
        ${button(0)}
        ${button(1)}
        ${button(2)}
        <DockPanel Grid.Column="3" Margin="15,0,0,0" LastChildFill="True" VerticalAlignment="Center">
          <Grid x:Name="dockSleeve" Width="67" Height="89" Margin="0,0,21,0" IsHitTestVisible="False">
            <Image x:Name="PART_ImageCover" Stretch="Uniform" RenderOptions.BitmapScalingMode="HighQuality"/>
            ${lighting.reflection}
          </Grid>
          <Viewbox StretchDirection="DownOnly" HorizontalAlignment="Left" VerticalAlignment="Center">
            <TextBlock x:Name="dockTitle" Text="{Binding DisplayName}" MaxWidth="752" TextWrapping="Wrap" FontSize="29" FontWeight="SemiBold" Foreground="#F5FBFF"/>
          </Viewbox>
        </DockPanel>
      </Grid>
      <Grid Grid.Row="1" Margin="88,0,88,12">
        <Grid.ColumnDefinitions><ColumnDefinition Width="Auto"/><ColumnDefinition Width="*"/><ColumnDefinition Width="Auto"/></Grid.ColumnDefinitions>
        <Viewbox HorizontalAlignment="Left" StretchDirection="DownOnly">
            <StackPanel Orientation="Horizontal">${key('LB')}<Border Width="12"/>${key('RB')}${prompt('Cambiar de juego')}</StackPanel>
        </Viewbox>
        <Viewbox Grid.Column="1" Margin="28,0" HorizontalAlignment="Center" StretchDirection="DownOnly" x:Name="scrollHints">
            <StackPanel Orientation="Horizontal">${key('RS')}${prompt('Desplazar')}<Border Width="41"/>${key('LT')}<Border Width="12"/>${key('RT')}${prompt('Pasar página')}</StackPanel>
        </Viewbox>
        <Viewbox Grid.Column="2" HorizontalAlignment="Right" StretchDirection="DownOnly">
            <StackPanel Orientation="Horizontal">${key('A')}${prompt('Seleccionar')}<Border Width="36"/>${key('B')}${prompt('Volver')}</StackPanel>
        </Viewbox>
      </Grid>
    </Grid>

    <Border Background="#060B12"/>
    <ScrollViewer x:Name="PART_ScrollHtmlDescription" VerticalScrollBarVisibility="Auto" HorizontalScrollBarVisibility="Disabled"
                  CanContentScroll="False" Background="#060B12" Focusable="False" IsTabStop="False" FocusVisualStyle="{x:Null}"
                  KeyboardNavigation.DirectionalNavigation="None" KeyboardNavigation.TabNavigation="None">
      <StackPanel>
      <Grid Height="440" ClipToBounds="True">
        <Grid.RowDefinitions><RowDefinition Height="106"/><RowDefinition Height="*"/></Grid.RowDefinitions>
        ${veil(gradient([[0,'060B12'],[.52,'17394D'],[1,'0A172D']],'1,1'))}
        <Grid Grid.RowSpan="2" Height="851" VerticalAlignment="Top">${require('./horizon.cjs')(true)}</Grid>
        <FadeImage Grid.RowSpan="2" x:Name="PART_ImageBackground" HorizontalAlignment="Center" VerticalAlignment="Center" IsHitTestVisible="False"/>
        <Image x:Name="posterWide" Source="{DynamicResource LumaHero}" Stretch="UniformToFill" HorizontalAlignment="Stretch"
               VerticalAlignment="Stretch" Grid.RowSpan="2" IsHitTestVisible="False" RenderOptions.BitmapScalingMode="HighQuality"/>
        ${veil(gradient([[0,'BC060B12'],[.25,'11060B12'],[.54,'0B060B12'],[.82,'8E060B12'],[1,'FF060B12']],'0,1'))}
        ${veil(gradient([[0,'D7060B12'],[.37,'98060B12'],[.68,'13030D1C'],[1,'08060815']]))}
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

    <Grid Grid.Row="1" Margin="88,4,112,39" x:Name="headline">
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
            <Viewbox StretchDirection="DownOnly" MaxWidth="1320" HorizontalAlignment="Left">
                <Grid HorizontalAlignment="Left">
                <Image Source="{DynamicResource LumaLogo}" x:Name="logoArt" MaxHeight="232" MaxWidth="780" HorizontalAlignment="Left" Stretch="Uniform" RenderOptions.BitmapScalingMode="HighQuality"/>
                <TextBlock x:Name="title" Visibility="Collapsed" Text="{Binding DisplayName, NotifyOnTargetUpdated=True}" FontFamily="Segoe UI" FontWeight="Bold"
                   TextWrapping="Wrap" MaxWidth="2410" FontSize="94" Foreground="White" LineStackingStrategy="BlockLineHeight" LineHeight="110">
                   <TextBlock.Effect><DropShadowEffect ShadowDepth="3" BlurRadius="18" Opacity=".48" Color="#030816"/></TextBlock.Effect>
                </TextBlock>
                </Grid>
            </Viewbox>
        </DockPanel>
    </Grid>

      </Grid>
      <Grid x:Name="summary" Margin="0,0,0,42">
        <Grid.RenderTransform><TranslateTransform x:Name="reveal"/></Grid.RenderTransform>
        <Border IsHitTestVisible="False" Height="562" VerticalAlignment="Top" Margin="0,0,0,-562">
          <Border.Background><RadialGradientBrush Center=".25,0" GradientOrigin=".25,0" RadiusX=".69" RadiusY="1">
            <GradientStop Color="#291591B7" Offset="0"/><GradientStop Color="#175089FF" Offset=".48"/><GradientStop Color="#005089FF" Offset="1"/>
          </RadialGradientBrush></Border.Background>
        </Border>
        <Grid Margin="88,23,72,0">
          <Grid.ColumnDefinitions><ColumnDefinition Width="1.85*"/><ColumnDefinition Width="*"/></Grid.ColumnDefinitions>
          <StackPanel Margin="0,0,75,0">
            <StackPanel x:Name="synopsis" Margin="0,0,0,34">
              <TextBlock Text="Acerca del juego" FontSize="39" Foreground="#F3FAFF" FontWeight="SemiBold" Margin="0,0,0,18"/>
              <HtmlTextView x:Name="PART_HtmlDescription" HtmlFontSize="30" HtmlFontFamily="Segoe UI" PartialLoadEnabled="False"
                            HtmlForeground="#D3DFEC" LinkForeground="#6BFAE8" FocusVisualStyle="{x:Null}"/>
            </StackPanel>
            <StackPanel x:Name="facts">
              ${facts.map(stat).join('')}
            </StackPanel>
          </StackPanel>

          <Border Grid.Column="1" BorderThickness="1,0,0,0" BorderBrush="#493D7493" Padding="48,0,0,0" VerticalAlignment="Top">
           <StackPanel>
            <TextBlock Text="Tu actividad" FontSize="36" Foreground="#F5FAFF" FontWeight="SemiBold" Margin="0,2,0,9"/>
            <StackPanel x:Name="medalsRow" Margin="0,1,0,11">
               <DockPanel LastChildFill="True">
                 <Path Stroke="#FFD888" StrokeThickness="2.3" StrokeLineJoin="Round" StrokeStartLineCap="Round" StrokeEndLineCap="Round"
                       Data="M6,2 H24 V8 C24,22 6,22 6,8 Z M6,5 H1 Q1,14 8,14 M24,5 H29 Q29,14 22,14 M15,19 V26 M8,27 H22" VerticalAlignment="Center"/>
                 <TextBlock x:Name="medals" Margin="16,0,0,0" Text="{DynamicResource LumaAchievementSummary}"
                            Foreground="#F6FAFF" FontSize="28" FontWeight="SemiBold" TextWrapping="Wrap"/>
               </DockPanel>
               <Border Margin="0,15,0,3" Height="9" Background="#333F769D" CornerRadius="4.5">
                 <Viewbox Stretch="Fill">
                   <Grid Width="100" Height="2" ClipToBounds="True">
                     <Border Width="{DynamicResource LumaAchievementProgress}" HorizontalAlignment="Left" CornerRadius="1" MaxWidth="100">
                       <Border.Background>${gradient([[0,'5089FF'],[.57,'79EAFF'],[1,'59F8DC']])}</Border.Background>
                     </Border>
                   </Grid>
                 </Viewbox>
               </Border>
            </StackPanel>
            ${activity.map(stat).join('')}
            <Viewbox HorizontalAlignment="Left" StretchDirection="DownOnly">
              <StackPanel Orientation="Horizontal" Margin="0,8,0,0">
                ${ratings.map(rating).join('')}
              </StackPanel>
            </Viewbox>
           </StackPanel>
          </Border>
        </Grid>
      </Grid>
      </StackPanel>
    </ScrollViewer>
    <Border VerticalAlignment="Bottom" Height="32" x:Name="dockFade" IsHitTestVisible="False">
       <Border.Background>${gradient([[0,'00060B12'],[1,'EB060B12']],'0,1')}</Border.Background>
    </Border>
    </Grid>
    <ControlTemplate.Triggers>
        <Trigger SourceName="logoArt" Property="Source" Value="{x:Null}">
            <Setter TargetName="title" Property="Visibility" Value="Visible"/>
            <Setter TargetName="logoArt" Property="Visibility" Value="Collapsed"/>
        </Trigger>
        <Trigger SourceName="PART_ScrollHtmlDescription" Property="ScrollableHeight" Value="0">
            <Setter TargetName="dockFade" Property="Visibility" Value="Collapsed"/>
            <Setter TargetName="scrollHints" Property="Visibility" Value="Collapsed"/>
        </Trigger>
        ${omit('medals')}
        ${[...activity,...facts,...ratings].map(([id])=>omit(id)).join('')}
        <DataTrigger Binding="{Binding Favorite}" Value="False"><Setter TargetName="heart" Property="Visibility" Value="Collapsed"/></DataTrigger>
        <DataTrigger Binding="{Binding LastActivity}" Value="{x:Null}"><Setter TargetName="lastRow" Property="Visibility" Value="Collapsed"/></DataTrigger>
        ${['{x:Null}',''].map(value=>`<DataTrigger Binding="{Binding Description}" Value="${value}">
            <Setter TargetName="synopsis" Property="Visibility" Value="Collapsed"/>
        </DataTrigger>
        <DataTrigger Binding="{Binding CoverImage}" Value="${value}">
            <Setter TargetName="dockSleeve" Property="Visibility" Value="Collapsed"/>
        </DataTrigger>`).join('\n')}
        ${lighting.sweep(false)}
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
