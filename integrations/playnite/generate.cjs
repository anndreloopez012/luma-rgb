const fs=require('fs'), path=require('path');
const theme='LumaDeck_6f62a7ff-f19a-4cb7-89ab-fdd880056721';
const src=path.join(process.env.LOCALAPPDATA,'Playnite','Themes','Fullscreen','Default');
const dst=path.join(__dirname,'bundle',theme);
const read=f=>fs.readFileSync(path.join(src,f+'.xaml'),'utf8').replace(/\r/g,'');
function write(f,s){
  fs.mkdirSync(path.dirname(path.join(dst,f)),{recursive:true});
  const old=read(f);
  for(const [,name] of old.matchAll(/x:Name="(PART_[^"]+)"/g)) if(s.split('x:Name="'+name+'"').length!==2)throw Error('Missing PART_ '+name);
  fs.writeFileSync(path.join(dst,f+'.xaml'),s);
}
function extract(str,re){const match=str.match(re);if(!match)throw Error(re);return match[0];}
let config=read('Constants');
for(const [from,to] of Object.entries({
FFEC6200:'FF4ACAFF', FFAA00:'D4F5FF',FF8D919D:'FF6D8497',BB000000:'BB030A11',
FF2B354D:'FF334554',FF121830:'FF16202A',FFEBEBEB:'FFF2F8FC',FF757575:'FFA4B6C7',
FF091F51:'FF1E3040',FF0B1027:'FF0F151B',AA0B1027:'EE101821',FF000623:'FF0D161E',EE0B1027:'FF0D151F','00091F51':'001A273A',
'FontTitilliumWebLight':'FontTitilliumWeb'
}))config=config.replaceAll(from,to);
config=config.replace('>300</sys:Double>', '>320</sys:Double>')
  .replace('Value="{DynamicResource FontTitilliumWeb}"','Value="Segoe UI"')
  .replace('x:Key="FontSizeSmall">18','x:Key="FontSizeSmall">20')
  .replace('x:Key="FontSize">22','x:Key="FontSize">24');
write('Constants',config);
fs.writeFileSync(path.join(dst,'theme.yaml'), 'Id: '+theme+'\nName: Luma Deck\nAuthor: Luma\nVersion: 1.1.0\nMode: Fullscreen\nThemeApiVersion: 2.0.0\n');
const orig=read('Views/Main');
const status=extract(orig,/<ContentControl x:Name="PART_ElemBatteryStatus"[\s\S]+?<\/ButtonEx>\s*<\/Grid>/).replace(/<Image RenderOptions.BitmapScalingMode="Fant" Margin="2"[\s\S]+?\/>/,'<TextBlock FontSize="28" Foreground="#F3F8FF" FontFamily="Segoe MDL2 Assets" Text="&#xE700;" VerticalAlignment="Center" HorizontalAlignment="Center"/>')
.replace('x:Name="PART_TextClock"','x:Name="PART_TextClock" FontSize="26" FontWeight="SemiBold"')
.replace(/\n {24}/g,'\n        ');
const filter=extract(orig,/<Filters x:Name="PART_ElemFilters"[\s\S]+?PART_ContentFilterItems"[\s\S]+?\/>/);
const buttons=extract(orig,/<!--Install-->[\s\S]+?PART_ButtonFilter"[\s\S]+?\/>/);
const activity=extract(orig,/<StackPanel Grid.Column="2" x:Name="PART_ElemSearchActive"[\s\S]+?LOCGameListExtraFiltered}"\/>/).replace('VerticalAlignment="Top"','VerticalAlignment="Center"').replaceAll('Grid.Column="2"','Grid.Column="1"').replace('Margin="0,15,0,0"','Margin="4,0"');
const progress=extract(orig,/<StackPanel x:Name="PART_ElemProgressIndicator"[\s\S]+?<\/StackPanel>/).replace('Grid.Column="3"','Grid.Column="1" HorizontalAlignment="Right" Margin="10,0"').replace('Margin="0,0,15,0"','TextTrimming="CharacterEllipsis" MaxWidth="430" Margin="0,0,15,0"');
const hint=(name)=>'<ContentControl Focusable="False" VerticalAlignment="Center" Height="31" Margin="0,4" ContentTemplate="{DynamicResource ButtonPrompt'+name+'}"/>';
const stats=(title,expr)=>'<StackPanel VerticalAlignment="Center" Margin="0,0,28,0"><TextBlock Text="'+title+'" Foreground="#94B9CE" FontSize="18" FontWeight="SemiBold"/><TextBlock Text="'+expr+'" Foreground="#F0F5FA" FontSize="24" Margin="0,5,0,0" TextTrimming="CharacterEllipsis"/></StackPanel>';
const main=orig.slice(0,orig.indexOf('<Grid.RowDefinitions>'))+fs.readFileSync('body.xml','utf8')
.replace('@status',status).replace('@actions',buttons.replace(/<ButtonEx x:Name="PART_Button(?:Play|Install|Search)"[\s\S]+?\/>/g,'')).replace('@filter',filter).replace('@activity',activity).replace('@progress',progress)
.replace(/@hint([A-Za-z]+)/g,(_,name)=>hint(name))
.replace('@time',stats("TIEMPO DE JUEGO","{Binding SelectedGame.Playtime, Converter={StaticResource PlayTimeToStringConverter}}"))
.replace('@last',stats("ÚLTIMA PARTIDA","{Binding SelectedGame.LastActivity, Converter={StaticResource DateTimeToLastPlayedConverter}}"))
.replace('@platform',stats("PLATAFORMA","{Binding SelectedGame.Game.Platforms[0].Name, TargetNullValue='Sin asignar', FallbackValue='Sin asignar'}"))
.replace('@source',stats("ORIGEN","{Binding SelectedGame.Source.Name, TargetNullValue=—, FallbackValue=—}"))+orig.slice(orig.indexOf('<GameDetails x:Name="PART_ElemGameDetails"'));
write("Views/Main",main);


const selector='CustomControls/FilterPresetSelector';
let strip=read(selector);
const translations=Object.entries({"All":"Todos","Favorites":"Favoritos","Recently Played":"Recientes","Most Played":"Más jugados","Installed":"Instalados","Microsoft Xbox One":"Xbox One","Microsoft Xbox Series":"Xbox Series","Microsoft Xbox Series X|S":"Xbox Series","Microsoft Xbox Series X/S":"Xbox Series"}).map(([from,to])=>'<DataTrigger Binding="{Binding Name}" Value="'+from+'"><Setter TargetName="label" Property="Text" Value="'+to+'"/></DataTrigger>').join('\n');
const rail=fs.readFileSync('rail.xml','utf8').replace('@intl',translations);
strip=strip.slice(0,strip.indexOf('<Border'))+rail+strip.slice(strip.indexOf('</ControlTemplate>'));
write(selector,strip);
const item='DerivedStyles/ListGameItemStyle';
write(item,read(item).replaceAll('1.06','1.117').replaceAll('From="1" To="1.117"','DecelerationRatio="0.94" To="1.117"').replaceAll('From="1.117" To="1"','DecelerationRatio="0.94" To="1"').replaceAll('0:0:0.1"','0:0:0.185"')
  .replace('{Settings FullscreenItemSpacingMargin}', '19,26')
  .replace('CornerRadius="3" BorderThickness="3" BorderBrush="{DynamicResource ControlBackgroundBrush}"','CornerRadius="3" BorderThickness="1" BorderBrush="#553B4A58"')
  .replace('Margin="-3"','Margin="-1"').replace('Margin="-5"','Margin="-7"')
  .replace('Opacity="1"','Opacity="0.84"').replace('BlurRadius="20"','BlurRadius="19"').replace('Color="{DynamicResource GlyphColor}"','Color="#0C1118"')
  .replace('CornerRadius="3" BorderThickness="5"','CornerRadius="6" BorderThickness="5"').replace('Visibility="Collapsed" CornerRadius="3"','Visibility="Collapsed" CornerRadius="6"')
  .replace('<ContentPresenter />','<ContentPresenter x:Name="art" Opacity="0.88"/><Border x:Name="glint" Opacity="0" IsHitTestVisible="False"><Border.Background><LinearGradientBrush StartPoint="0,0" EndPoint=".6,1"><GradientStop Offset="0" Color="#65FFFFFE"/><GradientStop Offset=".43" Color="#00F0FAFF"/></LinearGradientBrush></Border.Background></Border>')
  .replace('<Storyboard x:Key="FocusedOn">','<Storyboard x:Key="FocusedOn"><DoubleAnimation Storyboard.TargetName="glint" Storyboard.TargetProperty="Opacity" From=".62" To="0" Duration="0:0:0.43"/>')
  .replace('<Setter Property="Canvas.ZIndex"','<Setter Property="Opacity" Value="1" TargetName="art"/><Setter Property="Canvas.ZIndex"')
  .replace('BorderBrush="{DynamicResource SelectionBrush}"','BorderBrush="#FFFFFF"')
  .replace('Property="IsFocused" Value="True"','Property="IsSelected" Value="True"'));
const cover='DerivedStyles/ListGameItemTemplate';
write(cover,read(cover).replace('#AA000000','#4705111E')
  .replace(/<TextBlock Text="\{Binding DisplayName\}"[\s\S]+?\/>/,fs.readFileSync('badge.xml','utf8'))
  .replace('<MultiDataTrigger>','<DataTrigger Binding="{Binding IsInstalled}" Value="False"><Setter TargetName="download" Property="Visibility" Value="Visible"/></DataTrigger><DataTrigger Binding="{Binding Favorite}" Value="True"><Setter TargetName="heart" Property="Visibility" Value="Visible"/></DataTrigger><DataTrigger Binding="{Binding CoverImage}" Value="{x:Null}"><Setter TargetName="emptyCover" Property="Visibility" Value="Visible"/><Setter TargetName="missing" Property="Visibility" Value="Visible"/></DataTrigger><MultiDataTrigger>'));
const detail='Views/GameDetails';
write(detail,read(detail).replace('FontSize="38"','TextWrapping="Wrap" FontSize="45"')
  .replace('FontFamily="{DynamicResource FontTitilliumWebBold}"','FontWeight="SemiBold"')
  .replace('x:Name="PART_ButtonContext"','x:Name="PART_ButtonContext" FontSize="27" FontWeight="SemiBold" Background="#167762" Padding="18,12"')
  .replace('x:Name="PART_ButtonOptions"','x:Name="PART_ButtonOptions" FontSize="24" Background="#2B455D" Padding="18,12"')
  .replace('MinWidth="220"','MinWidth="275"')
  .replaceAll('Margin="0,0,0,10"','Margin="0,0,0,8" Foreground="#9BC6DB" FontSize="20"')
  .replace('HtmlFontSize="16"','HtmlFontSize="18"')
  .replace('<StackPanel Orientation="Horizontal" DockPanel.Dock="Top" Margin="0,20,20,20">','<Viewbox StretchDirection="DownOnly" DockPanel.Dock="Top" HorizontalAlignment="Left" Margin="0,20,20,20"><StackPanel Orientation="Horizontal">')
  .replace(/<\/StackPanel>\s*<StackPanel Orientation="Horizontal" DockPanel.Dock="Top">/,'</StackPanel></Viewbox><StackPanel Orientation="Horizontal" DockPanel.Dock="Top">')
  .replace('<Border Background="{DynamicResource GameDetailsBackgroundBrush}"','<Border Grid.ColumnSpan="4" Grid.RowSpan="2" IsHitTestVisible="False"><Border.Background><LinearGradientBrush StartPoint="0,0" EndPoint="0,1"><GradientStop Color="#050C1724" Offset="0"/><GradientStop Color="#100C1724" Offset=".22"/><GradientStop Color="#F4101C26" Offset=".55"/><GradientStop Color="#FF0E151C" Offset="1"/></LinearGradientBrush></Border.Background></Border><Border Background="#B3131E2B"')
  .replace('Background="#167762"','Background="#4A9A27"').replace('Color="White" BlurRadius="20"','Color="#0A1928" BlurRadius="16"'));
const bottom='DerivedStyles/ButtonBottomMenu';
write(bottom,read(bottom).replace('Margin="20,0,20,0"','Margin="16,0,16,0"').replace('FontFamily="{DynamicResource FontTitilliumWeb}"','FontFamily="Segoe UI" FontSize="23"'));


const scroll='DefaultControls/ScrollViewer';
write(scroll,read(scroll).replace('Orientation="Horizontal"\n                                Grid.Row="1"', 'Orientation="Horizontal" Margin="86,0" Opacity="0.29"\n                                Grid.Row="1"').replace('<Setter Property="LayoutTransform" TargetName="PART_Track">', '<Setter Property="Width" Value="13" TargetName="PART_Track"/><Setter Property="LayoutTransform" TargetName="PART_Track">'));
require('./sound.cjs')(path.join(dst,'Audio'));
