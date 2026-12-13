'use strict';

// Build against Playnite's own controls. Keep native shortcut handling, data
// contexts, default styles, localized strings and bindings for every PART_.
module.exports = function menus(read,write){
  function edit(key,work){
    const source=read(key), next=chevrons(work(source));
    const parts=s=>Array.from(s.matchAll(/\bName="(PART_[^"]+)"/g),m=>m[1]).sort().join('|');
    if(source===next||parts(source)!==parts(next))throw Error('Unexpected Playnite template: '+key);
    write(key,next);
  }
  const chevrons=s=>s.replaceAll(/Text="&#xeab([258]);" FontFamily="\{(?:Static|Dynamic)Resource FontIcoFont\}"/g,(_,d)=>'Text="&#x'+({'2':'E70D','5':'E76B','8':'E76C'}[d])+';" FontFamily="Segoe MDL2 Assets"');
  function gradient(colors,end='1,.34'){
    return '<LinearGradientBrush StartPoint="0,0" EndPoint="'+end+'">'+colors.map(([c,t])=>'<GradientStop Color="'+c+'" Offset="'+t+'"/>').join('')+'</LinearGradientBrush>';
  }
  const overlay=gradient([['#FD10273B',0],['#FB0E1F34',.24],['#FC0C1828',.55],['#FC0B1523',.85],['#FA102238',1]],'.49,1');
  const focus=gradient([['#B4FFEB',0],['#63F8D9',.52],['#86E5FF',1]]);
  const shade=gradient([['#16515A',0],['#172F50',1]]);
  const rim=gradient([['#9BFFF2',0],['#4DBED2',.65],['#5089FF',1]]);
  const glass=gradient([['#462D5465',0],['#2D314764',.4],['#18212F4B',1]]);
  const brush=(key,value)=>'<Setter Property="'+key+'"><Setter.Value>'+value+'</Setter.Value></Setter>';
  const prop=(key,value)=>'<Setter Property="'+key+'" Value="'+value+'"/>';
  const props=obj=>Object.entries(obj).map(pair=>prop(...pair)).join('\n');
  const ui='Segoe UI';
  const soft='Segoe UI Semibold';
  const cyan='#73EDDD',line='#32495B',white='#F0F8FF';
  const replaceStyle=(s,key,fn)=>s.replace(new RegExp('<Style x:Key="'+key+'"[^>]*>[\\s\\S]*?</Style>'),fn);
  const transition=(axis,offset,origin=0)=>'<Setter Property="RenderTransform"><Setter.Value><TranslateTransform '+axis+'="'+origin+'"/></Setter.Value></Setter>'+
    '<Style.Triggers><EventTrigger RoutedEvent="FrameworkElement.Loaded"><BeginStoryboard><Storyboard FillBehavior="Stop">'+
    '<DoubleAnimation Storyboard.TargetProperty="Opacity" From=".45" To="1" Duration="0:0:0.125"/>'+
    '<DoubleAnimation Storyboard.TargetProperty="(UIElement.RenderTransform).(TranslateTransform.'+axis+')" From="'+(origin+offset)+'" To="'+origin+'" Duration="0:0:0.22" DecelerationRatio=".95"/>'+
    '</Storyboard></BeginStoryboard></EventTrigger></Style.Triggers>';
  const presentation=(prefix)=>'<'+prefix+'.Triggers><EventTrigger RoutedEvent="FrameworkElement.Loaded"><BeginStoryboard><Storyboard FillBehavior="Stop"><DoubleAnimation Storyboard.TargetProperty="Opacity" From=".28" To="1" Duration="0:0:0.17"/></Storyboard></BeginStoryboard></EventTrigger></'+prefix+'.Triggers>';
  function surfaces(s){
    return s.replace(/<Style x:Key="([^"]+Border)" TargetType="Border">([\s\S]*?)<\/Style>/g,(_,key,content)=>{
      const left=['MainMenuBorder','SettingsMenuBorder','HelpMenuBorder'].includes(key),right=key==='NotificationsMenuBorder';
      // MainMenuWindow has a fixed 1920 × 1080 logical grid in a Viewbox.
      // Its native column ends 100 units from the right. Dock the *whole*
      // drawer to the left, retaining the controller and mouse hit targets.
      const drawer=key==='MainMenuBorder';
      const intro=drawer?transition('X',-98,568+100-1920):left||right?transition('X',left?-42:42):transition('Y',17);
      const extra=content.replace(/<Setter Property="(?:CornerRadius|Background)"[^>]*\/>/g,'').replace('Property="Width" Value="400"','Property="Width" Value="535"');
      return '<Style x:Key="'+key+'" TargetType="Border">'+extra+
        brush('Background',overlay)+
        (drawer?props({Width:'568'})+brush('BorderBrush',gradient([['#5591EFF6',0],['#D56AF7DD',.23],['#705CBDE2',.55],['#2636516D',1]],'0,1')):prop('BorderBrush','#39506A'))+
        (key==='GameMenuBorder'?props({MaxWidth:'660',Padding:'0,0,0,10'}):'')+
        props({CornerRadius:left||right?'0':'20',BorderThickness:left?'0,0,1,0':right?'1,0,0,0':'1',SnapsToDevicePixels:'True'})+
        (key==='ItemSelectionFooterBorder'?'':intro)+'</Style>';
    });
  }
  // The focus and press surfaces live inside the content's bounds. Avoid layout
  // transforms so fast D-pad navigation cannot influence scrolling or hit targets.
  const highlight=bright=>'<Border x:Name="Active" CornerRadius="10" Opacity="0" IsHitTestVisible="False"><Border.Background>'+(bright?focus:shade)+'</Border.Background></Border>'+
    '<Border x:Name="Ring" IsHitTestVisible="False" CornerRadius="10" BorderThickness="2" Opacity="0"><Border.BorderBrush>'+(bright?gradient([['#BFFFEA',0],['#90F5FA',1]]):rim)+'</Border.BorderBrush></Border>';
  const active=bright=>'<Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Active" Property="Opacity" Value="'+(bright?'.14':'.58')+'"/></Trigger>'+
    '<Trigger Property="IsKeyboardFocusWithin" Value="True"><Setter TargetName="Active" Property="Opacity" Value="1"/><Setter TargetName="Ring" Property="Opacity" Value="1"/>'+
    (bright?'<Setter Property="Foreground" Value="#061B27"/><Setter TargetName="Label" Property="TextElement.Foreground" Value="#061B27"/>':'')+
    '<Trigger.EnterActions><BeginStoryboard><Storyboard FillBehavior="Stop"><DoubleAnimation Storyboard.TargetName="Active" Storyboard.TargetProperty="Opacity" From="'+(bright?'.83':'.32')+'" To="1" Duration="0:0:0.115"/>'+
    (bright?'<DoubleAnimation Storyboard.TargetName="Label" Storyboard.TargetProperty="(UIElement.RenderTransform).(TranslateTransform.X)" From="-5" To="0" Duration="0:0:0.19" DecelerationRatio=".9"/>':'')+
    '</Storyboard></BeginStoryboard></Trigger.EnterActions></Trigger>'+
    '<Trigger Property="IsPressed" Value="True"><Setter TargetName="Active" Property="Opacity" Value=".84"/><Setter TargetName="Ring" Property="Opacity" Value=".8"/></Trigger>'+
    '<Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value=".52"/></Trigger>';
  const button=(type,toggle,bright=false)=>'<ControlTemplate TargetType="'+type+'">'+
    '<Grid Background="Transparent" SnapsToDevicePixels="True">'+
    '<Border CornerRadius="10" Background="{TemplateBinding Background}" BorderThickness="{TemplateBinding BorderThickness}" BorderBrush="{TemplateBinding BorderBrush}" IsHitTestVisible="False"/>'+
    highlight(bright)+'<ContentPresenter x:Name="Label" TextElement.Foreground="{TemplateBinding Foreground}" TextElement.FontFamily="{TemplateBinding FontFamily}" TextElement.FontSize="{TemplateBinding FontSize}"'+
    ' HorizontalAlignment="{TemplateBinding HorizontalContentAlignment}" VerticalAlignment="{TemplateBinding VerticalContentAlignment}" Margin="{TemplateBinding Padding}" RecognizesAccessKey="False"><ContentPresenter.RenderTransform><TranslateTransform/></ContentPresenter.RenderTransform></ContentPresenter>'+
    '</Grid><ControlTemplate.Triggers>'+
    (toggle?'<Trigger Property="IsChecked" Value="True"><Setter Property="Background" Value="#174E58"/><Setter TargetName="Ring" Property="Opacity" Value=".65"/></Trigger>':'')+
    active(bright)+'</ControlTemplate.Triggers></ControlTemplate>';
  // Dark focus stays available for plug-ins and templates with arbitrary artwork.
  const primary=brush('Template',button('Button',false,true));
  for(const t of ['Button','ToggleButton']){
    edit('DefaultControls/'+t,s=>s.replace(/<ControlTemplate TargetType="[a-zA-Z]+">[\s\S]*?<\/ControlTemplate>/,button(t,t==='ToggleButton'))
      .replace('Value="12,5,12,5"','Value="15,8"').replace('Value="{DynamicResource SelectionLightBrush}"','Value="#38546D"')
      .replace('<Setter Property="Template">',props({FontFamily:ui,FontSize:'{DynamicResource FontSize}',Cursor:'Hand'})+'<Setter Property="Template">'));
  }
  const tick=flip=>'<ControlTemplate TargetType="CheckBox"><Grid Background="Transparent">'+
    '<Border CornerRadius="10" IsHitTestVisible="False" Background="{TemplateBinding Background}"/>'+highlight(false)+
    '<DockPanel Margin="{TemplateBinding Padding}">'+
    '<Border x:Name="Switch" Width="55" Height="29" CornerRadius="15" Background="#4A5B6A" Margin="'+(flip?'14,0,0,0':'0,0,14,0')+'" VerticalAlignment="Center" DockPanel.Dock="'+(flip?'Right':'Left')+'">'+
    '<Ellipse x:Name="Dot" Width="21" Height="21" Fill="White" Margin="4" HorizontalAlignment="Left"><Ellipse.RenderTransform><TranslateTransform/></Ellipse.RenderTransform></Ellipse></Border>'+
    '<ContentPresenter HorizontalAlignment="Left" VerticalAlignment="Center" TextElement.Foreground="{TemplateBinding Foreground}" TextElement.FontFamily="Segoe UI" TextElement.FontSize="{DynamicResource FontSize}"/>'+
    '</DockPanel></Grid><ControlTemplate.Triggers>'+
    '<Trigger Property="IsChecked" Value="True"><Setter TargetName="Switch" Property="Background" Value="#59F8DC"/><Setter TargetName="Dot" Property="Fill" Value="#052336"/><Setter TargetName="Dot" Property="HorizontalAlignment" Value="Right"/>'+
      '<Trigger.EnterActions><BeginStoryboard><Storyboard FillBehavior="Stop"><DoubleAnimation Storyboard.TargetName="Dot" Storyboard.TargetProperty="(UIElement.RenderTransform).(TranslateTransform.X)" From="-24" To="0" Duration="0:0:0.14" DecelerationRatio=".93"/></Storyboard></BeginStoryboard></Trigger.EnterActions>'+
      '<Trigger.ExitActions><BeginStoryboard><Storyboard FillBehavior="Stop"><DoubleAnimation Storyboard.TargetName="Dot" Storyboard.TargetProperty="(UIElement.RenderTransform).(TranslateTransform.X)" From="24" To="0" Duration="0:0:0.14" DecelerationRatio=".93"/></Storyboard></BeginStoryboard></Trigger.ExitActions></Trigger>'+
    '<Trigger Property="IsChecked" Value="{x:Null}"><Setter TargetName="Dot" Property="HorizontalAlignment" Value="Center"/></Trigger>'+
    active(false)+'</ControlTemplate.Triggers></ControlTemplate>';
  edit('DefaultControls/CheckBox',s=>s.replace(/<ControlTemplate TargetType="CheckBox">[\s\S]*?<\/ControlTemplate>/,tick(false))
    .replace('Value="5,5,12,5"','Value="11,8"').replace('<Setter Property="Template">',props({Cursor:'Hand'})+'<Setter Property="Template">'));
  edit('DefaultControls/ProgressBar',s=>s.replace('{DynamicResource ControlBackgroundDarkBrush}','#1A3144').replace('{DynamicResource GlyphBrush}','#59F8DC')
    .replace('Property="Height" Value="40"','Property="Height" Value="13"').replace('Property="BorderThickness" Value="1"','Property="BorderThickness" Value="0"'));
  edit('DefaultControls/ToolTip',s=>s.replace('{DynamicResource ControlBackgroundDarkBrush}','#0B1827').replace('{DynamicResource SelectionLightBrush}',line)
    .replace('{DynamicResource FontSize}','19').replace('{DynamicResource FontFamily}',ui).replace('</Style>',props({Padding:'13,7',MaxWidth:'640'})+'</Style>'));
  const focusOutline=s=>s.replaceAll('{DynamicResource SelectionBrush}','#60FFDF')
    .replaceAll('{DynamicResource SelectionLightBrush}',line)
    .replaceAll('<Border x:Name="BorderStandard"','<Border CornerRadius="10" IsHitTestVisible="False" x:Name="BorderStandard"')
    .replaceAll('<Border x:Name="BorderFocus"','<Border CornerRadius="6" IsHitTestVisible="False" x:Name="BorderFocus"')
    .replaceAll('BorderThickness="3" Visibility="Hidden"','BorderThickness="2" Visibility="Hidden"');
  edit('DefaultControls/TextBox',s=>focusOutline(s).replace('{DynamicResource FontTitilliumWeb}',ui).replace('{DynamicResource ControlBackgroundBrush}','#0C1825')
    .replaceAll('Value="{DynamicResource ControlBackgroundDarkBrush}"','Value="#17394D"').replace('<Setter Property="Template">',props({CaretBrush:cyan,SelectionBrush:'#3FAAF5',SelectionOpacity:'.62'})+'<Setter Property="Template">'));
  edit('DefaultControls/ComboBox',s=>focusOutline(s).replaceAll('Value="Black"','Value="#FFFFFF"')
    .replace('Property="Background" Value="Transparent"','Property="Background" Value="#152839"')
    .replace('Value="12,5,12,5"','Value="13,8,39,8"').replace('Value="12,5,12,5"','Value="15,9"')
    .replace('Placement="Bottom"','PopupAnimation="Fade" Placement="Bottom"')
    .replace('Background="{DynamicResource ControlBackgroundDarkBrush}"','Padding="6" CornerRadius="6" Background="#0B1723"')
    .replaceAll('Value="{DynamicResource ControlBackgroundDarkBrush}"','Value="#17525A"')
    .replaceAll('Value="{DynamicResource ControlBackgroundBrush}"','Value="#11585A"')
    .replaceAll('x:Name="TextContent"','TextWrapping="Wrap" x:Name="TextContent"')
    .replace('<Setter Property="Template">',props({Cursor:'Hand'})+'<Setter Property="Template">'));
  edit('DefaultControls/Slider',s=>focusOutline(s).replace(/<Rectangle  Width="[\s\S]+?\/>/,'<Ellipse Width="24" Height="24" Fill="{TemplateBinding Foreground}" Stroke="#66051A27" StrokeThickness="1.5"/>')
    .replace('Thumb Width="8"','Thumb Width="24"').replaceAll('<Border Height="6"','<Border Height="8" CornerRadius="4"')
    .replace('{DynamicResource ControlBackgroundBrush}','#233F55').replace('{DynamicResource GlyphBrush}','#59F8DC').replaceAll('{DynamicResource GlyphBrush}','#E4F8FF'));
  edit('DerivedStyles/ButtonTopMenu',s=>s.replace('x:Name="MainBorder"','x:Name="MainBorder" CornerRadius="6"')
    .replace('<ControlTemplate.Triggers>','<ControlTemplate.Triggers><Trigger Property="IsMouseOver" Value="True"><Setter TargetName="MainBorder" Property="Background" Value="#284A63"/></Trigger>')
    .replace('Value="{DynamicResource GlyphBrush}"','Value="#E8FAFF"'));
  // Draw the skyline at design scale. The bitmap-free vector art never intercepts
  // input, fetches external artwork or starts an idle animation.
  const sky='<Viewbox Stretch="Fill" ClipToBounds="True" IsHitTestVisible="False">'+
    '<Canvas Width="420" Height="107"><Canvas.Background><RadialGradientBrush Center=".835,.69" GradientOrigin=".835,.69" RadiusX=".56" RadiusY="1.1">'+
      '<GradientStop Color="#6AF7DD" Offset="0"/><GradientStop Color="#2392C5" Offset=".19"/><GradientStop Color="#264D9C" Offset=".41"/><GradientStop Color="#142C52" Offset=".62"/><GradientStop Color="#07121F" Offset="1"/>'+
    '</RadialGradientBrush></Canvas.Background>'+
    '<Path Data="M172,104 Q311,66 365,-14 L422,-10 Q299,60 172,104Z"><Path.Fill>'+gradient([['#0018DBFF',0],['#3C59F8DC',.72],['#0865FDEB',1]],'.5,.94')+'</Path.Fill></Path>'+
    Array.from({length:5},(_,i)=>'<Path Data="M205,'+(88+i*3)+' C275,'+(56+i*2)+' 340,'+(47-i*8)+' '+(395+i*14)+',-4" Stroke="#3165FDEB" StrokeThickness=".8"/>').join('')+
    '<Ellipse Canvas.Left="312" Canvas.Top="32" Width="65" Height="65"><Ellipse.Fill>'+gradient([['#E8FFEE',0],['#70F3E6',.43],['#509DFF',1]],'.52,1')+'</Ellipse.Fill></Ellipse>'+
    '<Ellipse Canvas.Left="304" Canvas.Top="24" Height="81" Width="81" Stroke="#817DFFFF" StrokeThickness=".75"/>'+
    '<Path Data="M232 32h2v2h-2z M274 14h1v1h-1z M243 75h2v2h-2z M310 28h1v1h-1z M382 27h2v2h-2z M401 10h1v1h-1z M293 49h1v1h-1z M260 43l1 4 4 1-4 1-1 4-1-4-4-1 4-1z M347 6l1 3 3 1-3 1-1 3-1-3-3-1 3-1z" Fill="#A0FFFFFF"/>'+
    '<Path Data="M201,107 L236,77 255,81 291,58 315,80 340,69 352,75 396,46 420,60 V107Z" Fill="#224C77"/>'+
    '<Path Data="M213,107 L270,86 280,71 301,76 322,61 340,83 354,84 397,57 420,70 V107Z" Fill="#153157"/>'+
    '<Path Data="M175,107 L249,76 262,82 276,85 293,79 344,97 396,69 420,52 V107Z" Fill="#0B1B31"/>'+
    '<Path Data="M185,107 L246,95 267,84 288,92 334,103 388,86 415,69 420,69 V107Z" Fill="#07121F"/>'+
    '</Canvas></Viewbox>';
  const logo='<Viewbox Width="54" Height="42" VerticalAlignment="Center"><Path Data="M0 36L17 0H27L10 36Z M15 36L32 0H42L25 36Z M30 36L47 0H57L40 36Z"><Path.Fill>'+gradient([['#59F8DC',0],['#79EAFF',.64],['#5089FF',1]],'1,.7')+'</Path.Fill></Path></Viewbox>';
  // The header is the only insert point above Playnite's native command list.
  // Use ButtonEx so A, Enter and a click all raise the same Click event.
  const drawerHeader=`
    <Grid Width="567" Height="144" Margin="0,0,0,10" ClipToBounds="True">
      ${sky}
      <StackPanel Orientation="Horizontal" VerticalAlignment="Top" Margin="30,19,0,0">
        ${logo}
        <TextBlock FontFamily="Segoe UI Bold" FontSize="31" Foreground="#FAFFFF" Text="L U M A" Margin="15,0,0,0" VerticalAlignment="Center"/>
      </StackPanel>
      <TextBlock Text="{DynamicResource LumaFriendsBadge}" Foreground="#7CFFE6" HorizontalAlignment="Right" Margin="0,26,30,0"
                 FontSize="21" FontFamily="Segoe UI Semibold" VerticalAlignment="Top"/>
      <UniformGrid Rows="1" Columns="5" Margin="17,0,17,12" Height="78" VerticalAlignment="Bottom" KeyboardNavigation.DirectionalNavigation="Continue">
        ${[['Awards','Logros','E735','↑','#FFDA8A'],['Friends','Amigos','E716','↓','#7FFFE2'],['Store','Tienda','E719','→','#8AD9FF'],['Songs','Música','E8D6','←','#F9A9DB'],['Discord','Discord','E720','','#B5B8FF']].map(([id,text,glyph,way,tint])=>`
        <ButtonEx x:Name="Luma${id}" AutomationProperties.Name="${text}" Padding="3" Margin="4,0" HorizontalContentAlignment="Center"
                  VerticalContentAlignment="Center" Background="#EB1D3449" BorderBrush="${tint}" BorderThickness="1" Foreground="#F3FFFF"
                  Focusable="True" Cursor="Hand" FocusVisualStyle="{x:Null}">
         <ButtonEx.Template>${button('Button',false,true)}</ButtonEx.Template>
         <StackPanel HorizontalAlignment="Center">
          <TextBlock FontFamily="Segoe MDL2 Assets" Text="&#x${glyph};" FontSize="24" HorizontalAlignment="Center" Margin="0,2,0,4"/>
          <TextBlock FontFamily="Segoe UI Semibold" Text="${text}" FontSize="22" HorizontalAlignment="Center"/>
         </StackPanel>
        </ButtonEx>`).join('')}
      </UniformGrid>
      <Border VerticalAlignment="Bottom" Height="1" Opacity=".5"><Border.Background>${rim}</Border.Background></Border>
    </Grid>`;
  const header=(text,mark)=>text==='Playnite'?drawerHeader:'<Grid Margin="0,0,0,13" ClipToBounds="True" MinHeight="107">'+sky+
    '<Border><Border.Background>'+gradient([['#F607121F',0],['#B907121F',.63],['#3007121F',1]])+'</Border.Background></Border><DockPanel Margin="25,25" VerticalAlignment="Center"><TextBlock FontFamily="Segoe MDL2 Assets" VerticalAlignment="Center" FontSize="29" Foreground="#79FCEB" Text="&#x'+mark+';" Margin="0,0,16,0"/>'+
    '<TextBlock Foreground="White" FontFamily="Segoe UI Semibold" FontSize="29" TextWrapping="Wrap" Text="'+text+'"/></DockPanel>'+
    '<Border VerticalAlignment="Bottom" Height="1" Opacity=".47"><Border.Background>'+rim+'</Border.Background></Border></Grid>';
  const icons={
    Settings:'E713', LibUpdate:'E72C', CancelLibUpdate:'E711', ExitPlaynite:'E8BB', SwithDesktop:'E7F4', RandomGame:'E8B1',
    Shutdow:'E7E8',Suspend:'E708',Hibernate:'E823',Restart:'E777',Help:'E897',Patreon:'EB52',Kofi:'EB52',
    Minimize:'E921',LockSystem:'E72E',LogoutUser:'E8AC',Clients:'E71D',Tools:'E90F',Extensions:'EA86',
    General:'E9E9',Visuals:'E790',Audio:'E767',Layout:'E80A',Menus:'E700',Input:'E7FC',
    Play:'E768',Install:'E896',Favories:'E734',Visibility:'E890',Hdr:'E7F4',Remove:'E74D',Uninstall:'E8BA',
    CustomAction:'E756',CompletionStatus:'E73E',SetFields:'E70F',RestartPlaynite:'E777',SafeMode:'E72E',Feedback:'E939'
  };
  // A DockPanel gives the caption the remaining finite width. Long translations
  // wrap instead of pushing the pictogram out of the side panel.
  const templates=s=>s.replace(/<DataTemplate x:Key="(MainMenu|GameMenu|SettingsMenu|HelpMenu)(\w+?)Template">([\s\S]*?)<\/DataTemplate>/g,(all,group,type,body)=>{
    if(type==='Header')return all;
    const key=type.replace(/Button$/,'');
    const main=group==='MainMenu';
    const value=body.match(/Text="(\{(?:Binding|DynamicResource)[^"]*})"/)?.[1];
    if(!value)return all;
    const accent=['Remove','Uninstall','Shutdow','ExitPlaynite'].includes(key)?'#FFAC9D':
      ['Play','General','Settings','Clients'].includes(key)?'#6AF8D8':
      ['Favories','LibUpdate','Install','Visuals','CustomAction'].includes(key)?'#FFD084':
      ['Extensions','Input','Audio','RandomGame','SetFields'].includes(key)?'#C8B2FF':'#9BD2FF';
    return '<DataTemplate x:Key="'+group+type+'Template"><DockPanel>'+
      '<Border x:Name="Tile" Width="38" Height="36" CornerRadius="11" Background="'+(main?'#00':'#15')+accent.slice(1)+'" Margin="0,0,15,0" VerticalAlignment="Center">'+
      '<TextBlock x:Name="Glyph" Text="&#x'+(icons[key]||'E8F1')+';" FontFamily="Segoe MDL2 Assets" Foreground="'+accent+'" FontSize="21" VerticalAlignment="Center" TextAlignment="Center"/></Border>'+
      '<TextBlock DockPanel.Dock="Right" x:Name="Arrow" Text="&#xE76C;" Foreground="#073446" Opacity="0" FontFamily="Segoe MDL2 Assets" FontSize="15" Margin="5,0,4,0" VerticalAlignment="Center"/>'+
      (main&&['ExitPlaynite','Shutdow','Help'].includes(key)?'<Border Height="1" VerticalAlignment="Top" DockPanel.Dock="Top" Margin="-49,-14,-6,0" IsHitTestVisible="False"><Border.Background>'+gradient([['#6C84C8DB',0],['#1731738E',1]])+'</Border.Background></Border>':'')+
      (main?'<Viewbox StretchDirection="DownOnly" HorizontalAlignment="Left" VerticalAlignment="Center">':'')+
      '<TextBlock x:Name="Title" Foreground="#EDF6FF" Text="'+value+'" FontFamily="Segoe UI Semibold" FontSize="'+(main?'24':'23')+'" TextWrapping="Wrap" VerticalAlignment="Center"/>'+(main?'</Viewbox>':'')+'</DockPanel>'+
      '<DataTemplate.Triggers><DataTrigger Binding="{Binding IsKeyboardFocusWithin,RelativeSource={RelativeSource AncestorType={x:Type Button}}}" Value="True">'+
      '<Setter TargetName="Tile" Property="Background" Value="#20001F2C"/><Setter TargetName="Glyph" Property="Foreground" Value="#05202D"/>'+
      '<Setter TargetName="Title" Property="Foreground" Value="#061B27"/><Setter TargetName="Arrow" Property="Opacity" Value="1"/>'+
      '</DataTrigger></DataTemplate.Triggers></DataTemplate>';
  });
  const side=(s,title,mark)=>surfaces(templates(s)).replace(/(<DataTemplate x:Key="\w+HeaderTemplate">)[\s\S]*?<\/DataTemplate>/,
    '$1'+header(title,mark)+'</DataTemplate>')
    .replace('Property="Padding" Value="20,3,20,3"','Property="Padding" Value="10,6"')
    .replace('Property="Margin" Value="0,5,0,5"','Property="Margin" Value="13,2"')
    .replace('<Setter Property="HorizontalContentAlignment" Value="Left" />',props({HorizontalContentAlignment:'Stretch',MinHeight:'51'})+brush('Background',glass)+primary);
  edit('Views/MainMenu',s=>side(s,'Playnite','E7FC')
    .replace('Property="Padding" Value="10,6"', 'Property="Padding" Value="15,3"')
    .replace('Property="MinHeight" Value="51"', 'Property="MinHeight" Value="44"')
    .replace(brush('Background',glass),prop('Background','Transparent'))
    .replace('Property="Margin" Value="13,2"', 'Property="Margin" Value="16,1"'));
  edit('Views/HelpMenu',s=>side(s,'{DynamicResource LOCMenuHelpTitle}','E897'));
  const categorySwitch=`<Button x:Name="LumaCategorySwitch" Tag="{DynamicResource LumaCategoryMode}"
    Cursor="Hand" Focusable="True" IsTabStop="True" FocusVisualStyle="{x:Null}" VerticalAlignment="Bottom" Margin="22,0,22,10"
    AutomationProperties.Name="Alternar categorías entre nombres e iconos">
   <Button.Template><ControlTemplate TargetType="Button">
    <Border x:Name="Panel" CornerRadius="11" Height="46" Padding="14,4" Background="#CF17314B" BorderBrush="#666BF4D7" BorderThickness="1">
     <DockPanel LastChildFill="True">
      <TextBlock DockPanel.Dock="Left" VerticalAlignment="Center" Margin="0,0,12,0" Foreground="{DynamicResource LumaSecondary62}" FontFamily="Segoe MDL2 Assets" FontSize="22" Text="&#xE80A;"/>
      <TextBlock DockPanel.Dock="Right" Foreground="{DynamicResource LumaSecondary62}" Text="{DynamicResource LumaCategoryMode}" VerticalAlignment="Center" FontFamily="Segoe UI" FontWeight="SemiBold" FontSize="21"/>
      <TextBlock Text="Categorías" FontFamily="Segoe UI" FontSize="21" Foreground="#FFF4FAFF" VerticalAlignment="Center"/>
     </DockPanel>
    </Border>
    <ControlTemplate.Triggers>
     <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Panel" Property="Background" Value="#FF225071"/></Trigger>
     <Trigger Property="IsKeyboardFocusWithin" Value="True"><Setter TargetName="Panel" Property="BorderBrush" Value="{DynamicResource LumaSecondary62}"/><Setter TargetName="Panel" Property="BorderThickness" Value="3"/><Setter TargetName="Panel" Property="Background" Value="#FF225071"/></Trigger>
      <Trigger Property="IsPressed" Value="True"><Setter TargetName="Panel" Property="Opacity" Value=".78"/></Trigger>
     <Trigger Property="Tag" Value="{x:Null}"><Setter TargetName="Panel" Property="Visibility" Value="Collapsed"/></Trigger>
    </ControlTemplate.Triggers>
   </ControlTemplate></Button.Template>
  </Button>`;
  edit('Views/SettingsMenus',s=>side(s,'{DynamicResource LOCSettingsLabel}','E713')
    .replace('MinHeight="107"', 'MinHeight="124"')
    .replace('Margin="25,25" VerticalAlignment="Center"', 'Margin="25,11,20,62" VerticalAlignment="Center"')
    .replace('Text="{DynamicResource LOCSettingsLabel}"/></DockPanel>', '$&'+categorySwitch)
    .replace('<Style x:Key="SettingsSectionBorder" TargetType="Border">','$&'+props({VerticalAlignment:'Top',Padding:'10,7',MinHeight:'110'}))
    .replace(/<ControlTemplate TargetType="CheckBox">[\s\S]*?<\/ControlTemplate>/,tick(true))
    .replace('<Style x:Key="SettingsSectionCheckbox" TargetType="CheckBoxEx">','$&'+props({Padding:'10,7',Cursor:'Hand'}))
    .replace('0,10,10,10</Thickness>','0,8,10,8</Thickness>')
    .replace('<Style x:Key="SettingsSectionText" TargetType="TextBlock" BasedOn="{StaticResource TextBlockBaseStyle}">','$&'+props({TextWrapping:'Wrap',Foreground:'#DFEDFA',FontSize:'23'})));
  const menuRows=s=>surfaces(s).replaceAll('<Setter Property="Margin" Value="5" />',props({Margin:'9,3',Padding:'13,8',HorizontalContentAlignment:'Stretch'}));
  const caption=s=>s.replaceAll('<Setter Property="Background" Value="#AA000000" />',brush('Background',gradient([['#EA123F50',0],['#F3152A48',.44],['#DF0B1825',1]])))
    .replaceAll('<Setter Property="Padding" Value="15,15,15,15" />',props({FontFamily:soft,Foreground:white,FontSize:'29',Padding:'25,21'}));
  // ItemsControlEx owns scrolling. Keep a compact, bounded header visible even
  // for titles with a very long edition name, and give actions their full width.
  const actionHeader=`
    <DataTemplate x:Key="GameMenuHeaderTemplate">
      <Grid Width="626" Margin="12,12,12,9" ClipToBounds="True" MinHeight="115">
        <Grid.OpacityMask>
          <VisualBrush>
            <VisualBrush.Visual><Border Background="White" Width="626" Height="128" CornerRadius="13"/></VisualBrush.Visual>
          </VisualBrush>
        </Grid.OpacityMask>
        <Grid Height="123" VerticalAlignment="Top" ClipToBounds="True">
          ${sky}
          <Image Source="{DynamicResource LumaHero}" Stretch="UniformToFill" VerticalAlignment="Center" Opacity=".78"/>
        </Grid>
        <Border><Border.Background>${gradient([['#FD09131F',0],['#D009192C',.48],['#4B0D1E34',1]])}</Border.Background></Border>
        <StackPanel VerticalAlignment="Center" Margin="22,12">
          <StackPanel Orientation="Horizontal">
            ${logo.replace('Width="54" Height="42"','Width="27" Height="20"')}
            <TextBlock Margin="12,0,0,0" Text="Opciones del juego" FontSize="19" FontFamily="Segoe UI Semibold" Foreground="#99F4E7"/>
          </StackPanel>
          <Viewbox MaxHeight="79" StretchDirection="DownOnly" HorizontalAlignment="Left" Margin="0,6,0,0">
            <TextBlock Text="{Binding Name}" TextWrapping="Wrap" MaxWidth="574" FontSize="31" FontFamily="Segoe UI Bold" Foreground="White"/>
          </Viewbox>
        </StackPanel>
      </Grid>
    </DataTemplate>`;
  edit('Views/GameMenu',s=>replaceStyle(caption(menuRows(templates(s))),'GameMenuButton',row=>row.replace('</Style>',primary+prop('Background','#261E3E57')+props({MinHeight:'54'})+'</Style>'))
    .replace('Property="Width" Value="535"','Property="Width" Value="652"')
    .replace(/<DataTemplate x:Key="GameMenuHeaderTemplate">[\s\S]*?<\/DataTemplate>/,actionHeader));
  const voiceSigns=[['Amigos','E716'],['Centro del juego','E7FC'],['Success Story','E735'],
    ['Discord','E8F2'],['Controller Manager','E7FC'],['Abrir Discord','E8A7'],
    ['Silenciar o activar mi micrófono','E720'],['Desactivar o activar el audio de voz','E7F6']];
  const customSigns=voiceSigns.map(([label,code])=>'<DataTrigger Binding="{Binding Header}" Value="'+label+'">'+
    '<Setter Property="Text" Value="&amp;#x'+code+';"/></DataTrigger>').join('').replaceAll('&amp;#x','&#x');
  const sign='<TextBlock FontFamily="Segoe MDL2 Assets" FontSize="24" HorizontalAlignment="Center" VerticalAlignment="Center">'+
    '<TextBlock.Style><Style TargetType="TextBlock"><Style.Triggers>'+customSigns+'</Style.Triggers></Style></TextBlock.Style></TextBlock>';
  const extensionRow=row=>row.replace('</Style>',primary+brush('Background',glass)+'</Style>')
    .replace(/<ContentControl Content="\{Binding Icon\}"[^>]*\/>/,original=>
       '<Grid DockPanel.Dock="Left" Width="34" Margin="0,0,15,0">'+original.replace('Margin="0,0,16,0"','Margin="0"')+
       '<Grid><Grid.Style><Style TargetType="Grid"><Setter Property="Visibility" Value="Collapsed"/>'+
       '<Style.Triggers><DataTrigger Binding="{Binding Icon}" Value="{x:Null}"><Setter Property="Visibility" Value="Visible"/></DataTrigger></Style.Triggers></Style></Grid.Style>'+sign+'</Grid></Grid>');
  const shortcuts=s=>['GameClientMenuButton','SoftwareToolMenuButton'].reduce((view,key)=>
    replaceStyle(view,key,row=>row.replace('</Style>',primary+props({Background:'#38182F4B',MinHeight:'61',FontFamily:soft,FontSize:'24'})+'</Style>')),s);
  edit('Views/CustomMenus',s=>replaceStyle(shortcuts(menuRows(s)),'ExtensionMenuButton',extensionRow)
    .replaceAll('<StackPanel Orientation="Horizontal">','<DockPanel>').replaceAll('</StackPanel>','</DockPanel>')
    .replaceAll('Width="24"','Width="32"').replaceAll('Margin="0,0,10,0"','Margin="0,0,16,0"')
    .replaceAll('Text="{Binding Name}"','TextWrapping="Wrap" Text="{Binding Name}"')
    .replaceAll('Text="{Binding Header}"','TextWrapping="Wrap" Text="{Binding Header}"')
    .replace('Text=">"','Text="›" FontSize="25"'));
  edit('Views/ItemSelection',s=>caption(menuRows(s)).replaceAll('TextTrimming="CharacterEllipsis"','TextWrapping="Wrap"'));
  edit('Views/NotificationsMenu',s=>surfaces(s).replace('{DynamicResource FontTitilliumWebBold}',soft)
    .replace('Property="HorizontalAlignment" Value="Right"','Property="HorizontalAlignment" Value="Left"')
    .replace('Property="FontSize" Value="36"','Property="FontSize" Value="30"')
    .replace('<Setter Property="Margin" Value="0,0,20,0" />',props({Margin:'22,20,22,14',TextWrapping:'Wrap'})+brush('Foreground',focus)).replace('Value="10,5,10,5"','Value="12,4"')
    .replace('Property="BorderThickness" Value="2"','Property="Background" Value="#182B43"'));
  edit('Views/MessageBox',s=>replaceStyle(surfaces(s),'MessageBoxMessageText',entry=>entry.replace('</Style>',props({TextWrapping:'Wrap',Foreground:'#D5E5F1',FontSize:'23'})+'</Style>'))
    .replace('{DynamicResource FontTitilliumWebBold}',soft).replace('<Setter Property="FontSize" Value="26" />',props({FontSize:'31',TextWrapping:'Wrap'})+brush('Foreground',focus))
    .replace('Property="BorderBrush" Value="{DynamicResource SelectionLightBrush}"','Property="Background" Value="#152839"')
    .replace('<Setter Property="BorderThickness" Value="2" />',props({MinHeight:'54',FontFamily:soft})+primary));
  edit('Views/TextInput',s=>replaceStyle(surfaces(s),'TextInputButton',row=>row.replace('</Style>',primary+'</Style>'))
    .replace('Value="25,15,25,15"','Value="18,11"').replace('Property="Margin" Value="2"','Property="Margin" Value="3"')
    .replace('Property="BorderThickness" Value="1"','Property="Background" Value="#182A42"')
    .replace('Property="BorderBrush" Value="{DynamicResource SelectionLightBrush}"','Property="FontFamily" Value="Segoe UI Semibold"')
    .replace('Value="0,0,0,50"','Value="0,0,0,30"').replace('Value="26"','Value="32"'));
  // Only render the larger mark when no box art was supplied by the library.
  edit('Views/GameStatus',require('./launch.cjs'));
  edit('Views/FiltersView',s=>focusOutline(s)
    .replace('Value="6,5,6,5"','Value="12,9"')
    .replaceAll('Value="{DynamicResource ControlBackgroundDarkBrush}"','Value="#144852"')
    .replaceAll('Value="15,5,15,5"','Value="14,4"')
    .replace('Value="15,20,15,5"','Value="17,14,15,4"')
    .replace('<Setter Property="Margin" Value="17,14,15,4" />','$&'+props({Foreground:cyan,FontFamily:soft,FontSize:'21',TextWrapping:'Wrap'}))
    .replace('<Border Background="{DynamicResource OverlayMenuBackgroundBrush}"','<Border BorderBrush="#345064" BorderThickness="1,0,0,0"')
    .replace('<ItemsControlEx x:Name="PART_ItemsHost"','<Border.Background>'+overlay+'</Border.Background>'+presentation('Border')+'<ItemsControlEx x:Name="PART_ItemsHost"'));
  for(const f of ['Views/FiltersAdditional','CustomControls/FilterDbItemtSelection','CustomControls/FilterStringListSelection','CustomControls/FilterEnumListSelection']){
    edit(f,s=>s.replaceAll('Margin="15,5,15,5"','Margin="14,6"')
      .replace('x:Name="PART_MenuHost">','$&'+presentation('DockPanel'))
      .replace('x:Name="PART_ButtonBack"','x:Name="PART_ButtonBack" HorizontalContentAlignment="Stretch" Background="#114548"')
      .replace('<StackPanel Orientation="Horizontal">','<DockPanel>').replace('</StackPanel>','</DockPanel>')
      .replace('FontFamily="{StaticResource FontIcoFont}"','FontFamily="{DynamicResource FontIcoFont}"')
      .replace('Text="{Binding Title}"','Text="{Binding Title}" TextWrapping="Wrap" FontFamily="Segoe UI Semibold"')
      .replaceAll('BorderThickness="2"','BorderThickness="1"'));
  }
};
