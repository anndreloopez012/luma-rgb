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
  const overlay='<LinearGradientBrush StartPoint="0,0" EndPoint=".45,1"><GradientStop Color="#FE223B51" Offset="0"/><GradientStop Color="#FE172938" Offset=".29"/><GradientStop Color="#FE101923" Offset="1"/></LinearGradientBrush>';
  const focus='<LinearGradientBrush StartPoint="0,0" EndPoint="1,.22"><GradientStop Color="#176799" Offset="0"/><GradientStop Color="#124A73" Offset="1"/></LinearGradientBrush>';
  const prop=(key,value)=>'<Setter Property="'+key+'" Value="'+value+'"/>';
  const props=obj=>Object.entries(obj).map(pair=>prop(...pair)).join('\n');
  const ui='Segoe UI';
  const soft='Segoe UI Semibold';
  const cyan='#7DD8FF',line='#42596B',white='#F0F8FF';
  const replaceStyle=(s,key,fn)=>s.replace(new RegExp('<Style x:Key="'+key+'"[^>]*>[\\s\\S]*?</Style>'),fn);
  const transition=(axis,offset)=>'<Setter Property="RenderTransform"><Setter.Value><TranslateTransform/></Setter.Value></Setter>'+
    '<Style.Triggers><EventTrigger RoutedEvent="FrameworkElement.Loaded"><BeginStoryboard><Storyboard FillBehavior="Stop">'+
    '<DoubleAnimation Storyboard.TargetProperty="Opacity" From=".45" To="1" Duration="0:0:0.125"/>'+
    '<DoubleAnimation Storyboard.TargetProperty="(UIElement.RenderTransform).(TranslateTransform.'+axis+')" From="'+offset+'" To="0" Duration="0:0:0.205" DecelerationRatio=".90"/>'+
    '</Storyboard></BeginStoryboard></EventTrigger></Style.Triggers>';
  const presentation=(prefix)=>'<'+prefix+'.Triggers><EventTrigger RoutedEvent="FrameworkElement.Loaded"><BeginStoryboard><Storyboard FillBehavior="Stop"><DoubleAnimation Storyboard.TargetProperty="Opacity" From=".28" To="1" Duration="0:0:0.17"/></Storyboard></BeginStoryboard></EventTrigger></'+prefix+'.Triggers>';
  function surfaces(s){
    return s.replace(/<Style x:Key="([^"]+Border)" TargetType="Border">([\s\S]*?)<\/Style>/g,(_,key,content)=>{
      const left=['MainMenuBorder','SettingsMenuBorder','HelpMenuBorder'].includes(key),right=key==='NotificationsMenuBorder';
      const intro=left||right?transition('X',left?-35:35):transition('Y',15);
      const extra=content.replace(/<Setter Property="(?:CornerRadius|Background)"[^>]*\/>/g,'').replace('Property="Width" Value="400"','Property="Width" Value="535"');
      return '<Style x:Key="'+key+'" TargetType="Border">'+extra+
        '<Setter Property="Background"><Setter.Value>'+overlay+'</Setter.Value></Setter>'+
        props({CornerRadius:left||right?'0':'10',BorderThickness:left?'0,0,1,0':right?'1,0,0,0':'1',BorderBrush:'#405466',SnapsToDevicePixels:'True'})+
        (key==='ItemSelectionFooterBorder'?'':intro)+'</Style>';
    });
  }
  // The focus and press surfaces live inside the content's bounds. Avoid layout
  // transforms so fast D-pad navigation cannot influence scrolling or hit targets.
  const highlight='<Border x:Name="Active" CornerRadius="5" Opacity="0" IsHitTestVisible="False"><Border.Background>'+focus+'</Border.Background></Border>'+
    '<Border x:Name="Ring" IsHitTestVisible="False" CornerRadius="5" BorderBrush="#E4F5FF" BorderThickness="2" Opacity="0"/>';
  const active='<Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Active" Property="Opacity" Value=".52"/></Trigger>'+
    '<Trigger Property="IsKeyboardFocusWithin" Value="True"><Setter TargetName="Active" Property="Opacity" Value="1"/><Setter TargetName="Ring" Property="Opacity" Value="1"/>'+
    '<Trigger.EnterActions><BeginStoryboard><Storyboard FillBehavior="Stop"><DoubleAnimation Storyboard.TargetName="Active" Storyboard.TargetProperty="Opacity" From=".32" To="1" Duration="0:0:0.1"/></Storyboard></BeginStoryboard></Trigger.EnterActions></Trigger>'+
    '<Trigger Property="IsPressed" Value="True"><Setter TargetName="Active" Property="Opacity" Value=".6"/><Setter TargetName="Ring" Property="Opacity" Value=".8"/></Trigger>'+
    '<Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value=".52"/></Trigger>';
  const button=(type,toggle)=>'<ControlTemplate TargetType="'+type+'">'+
    '<Grid Background="Transparent" SnapsToDevicePixels="True">'+
    '<Border CornerRadius="5" Background="{TemplateBinding Background}" BorderThickness="{TemplateBinding BorderThickness}" BorderBrush="{TemplateBinding BorderBrush}" IsHitTestVisible="False"/>'+
    highlight+'<ContentPresenter TextElement.Foreground="{TemplateBinding Foreground}" TextElement.FontFamily="{TemplateBinding FontFamily}" TextElement.FontSize="{TemplateBinding FontSize}"'+
    ' HorizontalAlignment="{TemplateBinding HorizontalContentAlignment}" VerticalAlignment="{TemplateBinding VerticalContentAlignment}" Margin="{TemplateBinding Padding}" RecognizesAccessKey="False"/>'+
    '</Grid><ControlTemplate.Triggers>'+
    (toggle?'<Trigger Property="IsChecked" Value="True"><Setter Property="Background" Value="#155F85"/><Setter TargetName="Ring" Property="Opacity" Value=".65"/></Trigger>':'')+
    active+'</ControlTemplate.Triggers></ControlTemplate>';
  for(const t of ['Button','ToggleButton']){
    edit('DefaultControls/'+t,s=>s.replace(/<ControlTemplate TargetType="[a-zA-Z]+">[\s\S]*?<\/ControlTemplate>/,button(t,t==='ToggleButton'))
      .replace('Value="12,5,12,5"','Value="15,8"').replace('Value="{DynamicResource SelectionLightBrush}"','Value="#38546D"')
      .replace('<Setter Property="Template">',props({FontFamily:ui,FontSize:'{DynamicResource FontSize}',Cursor:'Hand'})+'<Setter Property="Template">'));
  }
  const tick=flip=>'<ControlTemplate TargetType="CheckBox"><Grid Background="Transparent">'+
    '<Border CornerRadius="5" IsHitTestVisible="False" Background="{TemplateBinding Background}"/>'+highlight+
    '<DockPanel Margin="{TemplateBinding Padding}">'+
    '<Border x:Name="Switch" Width="55" Height="29" CornerRadius="15" Background="#4A5B6A" Margin="'+(flip?'14,0,0,0':'0,0,14,0')+'" VerticalAlignment="Center" DockPanel.Dock="'+(flip?'Right':'Left')+'">'+
    '<Ellipse x:Name="Dot" Width="21" Height="21" Fill="White" Margin="4" HorizontalAlignment="Left"><Ellipse.RenderTransform><TranslateTransform/></Ellipse.RenderTransform></Ellipse></Border>'+
    '<ContentPresenter HorizontalAlignment="Left" VerticalAlignment="Center" TextElement.Foreground="{TemplateBinding Foreground}" TextElement.FontFamily="Segoe UI" TextElement.FontSize="{DynamicResource FontSize}"/>'+
    '</DockPanel></Grid><ControlTemplate.Triggers>'+
    '<Trigger Property="IsChecked" Value="True"><Setter TargetName="Switch" Property="Background" Value="#209BD2"/><Setter TargetName="Dot" Property="HorizontalAlignment" Value="Right"/>'+
      '<Trigger.EnterActions><BeginStoryboard><Storyboard FillBehavior="Stop"><DoubleAnimation Storyboard.TargetName="Dot" Storyboard.TargetProperty="(UIElement.RenderTransform).(TranslateTransform.X)" From="-24" To="0" Duration="0:0:0.14" DecelerationRatio=".93"/></Storyboard></BeginStoryboard></Trigger.EnterActions>'+
      '<Trigger.ExitActions><BeginStoryboard><Storyboard FillBehavior="Stop"><DoubleAnimation Storyboard.TargetName="Dot" Storyboard.TargetProperty="(UIElement.RenderTransform).(TranslateTransform.X)" From="24" To="0" Duration="0:0:0.14" DecelerationRatio=".93"/></Storyboard></BeginStoryboard></Trigger.ExitActions></Trigger>'+
    '<Trigger Property="IsChecked" Value="{x:Null}"><Setter TargetName="Dot" Property="HorizontalAlignment" Value="Center"/></Trigger>'+
    active+'</ControlTemplate.Triggers></ControlTemplate>';
  edit('DefaultControls/CheckBox',s=>s.replace(/<ControlTemplate TargetType="CheckBox">[\s\S]*?<\/ControlTemplate>/,tick(false))
    .replace('Value="5,5,12,5"','Value="11,8"').replace('<Setter Property="Template">',props({Cursor:'Hand'})+'<Setter Property="Template">'));
  edit('DefaultControls/ProgressBar',s=>s.replace('{DynamicResource ControlBackgroundDarkBrush}','#28445B').replace('{DynamicResource GlyphBrush}','#39B7F4')
    .replace('Property="Height" Value="40"','Property="Height" Value="13"').replace('Property="BorderThickness" Value="1"','Property="BorderThickness" Value="0"'));
  edit('DefaultControls/ToolTip',s=>s.replace('{DynamicResource ControlBackgroundDarkBrush}','#182C3D').replace('{DynamicResource SelectionLightBrush}',line)
    .replace('{DynamicResource FontSize}','19').replace('{DynamicResource FontFamily}',ui).replace('</Style>',props({Padding:'13,7',MaxWidth:'640'})+'</Style>'));
  const focusOutline=s=>s.replaceAll('{DynamicResource SelectionBrush}','#E9FBFF')
    .replaceAll('{DynamicResource SelectionLightBrush}',line)
    .replaceAll('<Border x:Name="BorderStandard"','<Border CornerRadius="5" IsHitTestVisible="False" x:Name="BorderStandard"')
    .replaceAll('<Border x:Name="BorderFocus"','<Border CornerRadius="6" IsHitTestVisible="False" x:Name="BorderFocus"')
    .replaceAll('BorderThickness="3" Visibility="Hidden"','BorderThickness="2" Visibility="Hidden"');
  edit('DefaultControls/TextBox',s=>focusOutline(s).replace('{DynamicResource FontTitilliumWeb}',ui).replace('{DynamicResource ControlBackgroundBrush}','#121F2B')
    .replaceAll('Value="{DynamicResource ControlBackgroundDarkBrush}"','Value="#1A344C"').replace('<Setter Property="Template">',props({CaretBrush:cyan,SelectionBrush:'#3FAAF5',SelectionOpacity:'.62'})+'<Setter Property="Template">'));
  edit('DefaultControls/ComboBox',s=>focusOutline(s).replaceAll('Value="Black"','Value="#FFFFFF"')
    .replace('Property="Background" Value="Transparent"','Property="Background" Value="#25394C"')
    .replace('Value="12,5,12,5"','Value="13,8,39,8"').replace('Value="12,5,12,5"','Value="15,9"')
    .replace('Placement="Bottom"','PopupAnimation="Fade" Placement="Bottom"')
    .replace('Background="{DynamicResource ControlBackgroundDarkBrush}"','Padding="6" CornerRadius="6" Background="#152637"')
    .replaceAll('Value="{DynamicResource ControlBackgroundDarkBrush}"','Value="#1B557D"')
    .replaceAll('Value="{DynamicResource ControlBackgroundBrush}"','Value="#186BA3"')
    .replaceAll('x:Name="TextContent"','TextWrapping="Wrap" x:Name="TextContent"')
    .replace('<Setter Property="Template">',props({Cursor:'Hand'})+'<Setter Property="Template">'));
  edit('DefaultControls/Slider',s=>focusOutline(s).replace(/<Rectangle  Width="[\s\S]+?\/>/,'<Ellipse Width="24" Height="24" Fill="{TemplateBinding Foreground}" Stroke="#66051A27" StrokeThickness="1.5"/>')
    .replace('Thumb Width="8"','Thumb Width="24"').replaceAll('<Border Height="6"','<Border Height="8" CornerRadius="4"')
    .replace('{DynamicResource ControlBackgroundBrush}','#455D73').replace('{DynamicResource GlyphBrush}','#61CCFF').replaceAll('{DynamicResource GlyphBrush}','#E4F8FF'));
  edit('DerivedStyles/ButtonTopMenu',s=>s.replace('x:Name="MainBorder"','x:Name="MainBorder" CornerRadius="6"')
    .replace('<ControlTemplate.Triggers>','<ControlTemplate.Triggers><Trigger Property="IsMouseOver" Value="True"><Setter TargetName="MainBorder" Property="Background" Value="#284A63"/></Trigger>')
    .replace('Value="{DynamicResource GlyphBrush}"','Value="#E8FAFF"'));
  const icon=(glyph,color=cyan)=>'<TextBlock Text="&#x'+glyph+';" FontFamily="Segoe MDL2 Assets" Foreground="'+color+'" FontSize="23" VerticalAlignment="Center" TextAlignment="Center" Width="34" Margin="0,0,16,0"/>';
  const header=(text,mark)=>'<Border Padding="22,23,20,22" Margin="0,0,0,11" BorderBrush="#31556E" BorderThickness="0,0,0,1">'+
    '<Border.Background><LinearGradientBrush StartPoint="0,.5" EndPoint="1,1"><GradientStop Color="#24516E" Offset="0"/><GradientStop Color="#132F45" Offset="1"/></LinearGradientBrush></Border.Background>'+
    '<DockPanel><Border Width="49" Height="49" Margin="0,0,15,0" CornerRadius="25" Background="#16405B" BorderThickness="2" BorderBrush="#6CCBFB">'+icon(mark,white).replace('Margin="0,0,16,0"','Margin="0"')+'</Border>'+
    '<TextBlock VerticalAlignment="Center" Foreground="#F2FAFF" FontFamily="Segoe UI Semibold" FontSize="31" TextWrapping="Wrap" Text="'+text+'"/></DockPanel></Border>';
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
    const value=body.match(/Text="(\{(?:Binding|DynamicResource)[^"]*})"/)?.[1];
    if(!value)return all;
    const accent=['Remove','Uninstall','Shutdow','ExitPlaynite'].includes(key)?'#FFAD9B':key==='Play'?'#A9F3A0':key==='Favories'?'#FFD475':cyan;
    return '<DataTemplate x:Key="'+group+type+'Template"><DockPanel>'+icon(icons[key]||'E8F1',accent)+
      '<TextBlock Foreground="#F0F7FF" Text="'+value+'" FontFamily="Segoe UI" FontSize="23" TextWrapping="Wrap" VerticalAlignment="Center"/></DockPanel></DataTemplate>';
  });
  const side=(s,title,mark)=>surfaces(templates(s)).replace(/(<DataTemplate x:Key="\w+HeaderTemplate">)[\s\S]*?<\/DataTemplate>/,
    '$1'+header(title,mark)+'</DataTemplate>')
    .replace('Property="Padding" Value="20,3,20,3"','Property="Padding" Value="14,9"')
    .replace('Property="Margin" Value="0,5,0,5"','Property="Margin" Value="10,1"')
    .replace('<Setter Property="HorizontalContentAlignment" Value="Left" />',props({HorizontalContentAlignment:'Stretch',MinHeight:'51'}));
  edit('Views/MainMenu',s=>side(s,'Playnite','E7FC'));
  edit('Views/HelpMenu',s=>side(s,'{DynamicResource LOCMenuHelpTitle}','E897'));
  edit('Views/SettingsMenus',s=>side(s,'{DynamicResource LOCSettingsLabel}','E713')
    .replace(/<ControlTemplate TargetType="CheckBox">[\s\S]*?<\/ControlTemplate>/,tick(true))
    .replace('<Style x:Key="SettingsSectionCheckbox" TargetType="CheckBoxEx">','$&'+props({Padding:'10,7',Cursor:'Hand'}))
    .replace('0,10,10,10</Thickness>','0,8,10,8</Thickness>')
    .replace('<Style x:Key="SettingsSectionText" TargetType="TextBlock" BasedOn="{StaticResource TextBlockBaseStyle}">','$&'+props({TextWrapping:'Wrap',Foreground:'#DFEDFA',FontSize:'23'})));
  const menuRows=s=>surfaces(s).replaceAll('<Setter Property="Margin" Value="5" />',props({Margin:'9,3',Padding:'15,11',HorizontalContentAlignment:'Stretch'}));
  const caption=s=>s.replaceAll('Property="Background" Value="#AA000000"','Property="Background" Value="#F01D3C56"')
    .replaceAll('<Setter Property="Padding" Value="15,15,15,15" />',props({FontFamily:soft,Foreground:white,FontSize:'29',Padding:'25,21'}));
  edit('Views/GameMenu',s=>caption(menuRows(templates(s))));
  edit('Views/CustomMenus',s=>menuRows(s)
    .replaceAll('<StackPanel Orientation="Horizontal">','<DockPanel>').replaceAll('</StackPanel>','</DockPanel>')
    .replaceAll('Width="24"','Width="32"').replaceAll('Margin="0,0,10,0"','Margin="0,0,16,0"')
    .replaceAll('Text="{Binding Name}"','TextWrapping="Wrap" Text="{Binding Name}"')
    .replaceAll('Text="{Binding Header}"','TextWrapping="Wrap" Text="{Binding Header}"')
    .replace('Text=">"','Text="›" FontSize="25" Foreground="#86DAFF"'));
  edit('Views/ItemSelection',s=>caption(menuRows(s)).replaceAll('TextTrimming="CharacterEllipsis"','TextWrapping="Wrap"'));
  edit('Views/NotificationsMenu',s=>surfaces(s).replace('{DynamicResource FontTitilliumWebBold}',soft)
    .replace('Property="HorizontalAlignment" Value="Right"','Property="HorizontalAlignment" Value="Left"')
    .replace('Property="FontSize" Value="36"','Property="FontSize" Value="30"')
    .replace('Value="0,0,20,0"','Value="22,20,22,14"').replace('Value="10,5,10,5"','Value="12,4"')
    .replace('Property="BorderThickness" Value="2"','Property="Background" Value="#20384E"'));
  edit('Views/MessageBox',s=>replaceStyle(surfaces(s),'MessageBoxMessageText',entry=>entry.replace('</Style>',props({TextWrapping:'Wrap',Foreground:'#D5E5F1',FontSize:'23'})+'</Style>'))
    .replace('{DynamicResource FontTitilliumWebBold}',soft).replace('Value="26"','Value="31"')
    .replace('Property="BorderBrush" Value="{DynamicResource SelectionLightBrush}"','Property="Background" Value="#253F54"')
    .replace('Property="BorderThickness" Value="2"','Property="MinHeight" Value="54"'));
  edit('Views/TextInput',s=>surfaces(s)
    .replace('Value="25,15,25,15"','Value="18,11"').replace('Property="Margin" Value="2"','Property="Margin" Value="3"')
    .replace('Property="BorderThickness" Value="1"','Property="Background" Value="#2B455B"')
    .replace('Property="BorderBrush" Value="{DynamicResource SelectionLightBrush}"','Property="FontFamily" Value="Segoe UI Semibold"')
    .replace('Value="0,0,0,50"','Value="0,0,0,30"').replace('Value="26"','Value="32"'));
  edit('Views/GameStatus',s=>s.replace('Value="100"','Value="190"')
    .replace('Height="350"','Height="404" MaxWidth="635" Stretch="Uniform"')
    .replace('Name="PART_TextStatus"','Name="PART_TextStatus" TextAlignment="Center" FontFamily="Segoe UI Semibold" FontSize="33" Foreground="#F0F8FF"')
    .replace('Margin="0,20,0,20"','Margin="0,32,0,28"')
    .replace('<Grid.ColumnDefinitions>',presentation('Grid')+'<Grid.ColumnDefinitions>')
    .replace('<Image Name="PART_ImageCover"', '<Border Grid.Column="1" Grid.Row="1" Grid.RowSpan="3" CornerRadius="15" Background="#37172F44" Margin="-50,-54,-50,-42" BorderBrush="#445C8495" BorderThickness="1" IsHitTestVisible="False"/><Image Name="PART_ImageCover"'));
  edit('Views/FiltersView',s=>focusOutline(s)
    .replace('Value="6,5,6,5"','Value="12,9"')
    .replaceAll('Value="{DynamicResource ControlBackgroundDarkBrush}"','Value="#15547D"')
    .replaceAll('Value="15,5,15,5"','Value="14,4"')
    .replace('Value="15,20,15,5"','Value="17,14,15,4"')
    .replace('<Setter Property="Margin" Value="17,14,15,4" />','$&'+props({Foreground:cyan,FontFamily:soft,FontSize:'21',TextWrapping:'Wrap'}))
    .replace('<Border Background="{DynamicResource OverlayMenuBackgroundBrush}"','<Border BorderBrush="#49647A" BorderThickness="1,0,0,0" Background="{DynamicResource OverlayMenuBackgroundBrush}"')
    .replace('<ItemsControlEx x:Name="PART_ItemsHost"',presentation('Border')+'<ItemsControlEx x:Name="PART_ItemsHost"'));
  for(const f of ['Views/FiltersAdditional','CustomControls/FilterDbItemtSelection','CustomControls/FilterStringListSelection','CustomControls/FilterEnumListSelection']){
    edit(f,s=>s.replaceAll('Margin="15,5,15,5"','Margin="14,6"')
      .replace('x:Name="PART_MenuHost">','$&'+presentation('DockPanel'))
      .replace('x:Name="PART_ButtonBack"','x:Name="PART_ButtonBack" HorizontalContentAlignment="Stretch" Background="#244763"')
      .replace('<StackPanel Orientation="Horizontal">','<DockPanel>').replace('</StackPanel>','</DockPanel>')
      .replace('FontFamily="{StaticResource FontIcoFont}"','FontFamily="{DynamicResource FontIcoFont}"')
      .replace('Text="{Binding Title}"','Text="{Binding Title}" TextWrapping="Wrap" FontFamily="Segoe UI Semibold"')
      .replaceAll('BorderThickness="2"','BorderThickness="1"'));
  }
};
