const fs=require('fs'), path=require('path');
const theme='LumaDeck_6f62a7ff-f19a-4cb7-89ab-fdd880056721';
const src=path.join(process.env.LOCALAPPDATA,'Playnite','Themes','Fullscreen','Default');
const dst=path.join(__dirname,'bundle',theme);
const read=f=>fs.readFileSync(path.join(src,f+'.xaml'),'utf8').replace(/\r/g,'');
function write(f,s){
  fs.mkdirSync(path.dirname(path.join(dst,f)),{recursive:true});
  const old=read(f);
  for(const [,name] of old.matchAll(/x:Name="(PART_[^"]+)"/g)) if(s.split('x:Name="'+name+'"').length!==2)throw Error('Missing PART_ '+name);
  if(f==='Views/Main'||f==='Views/GameDetails'){
    // Animate only the new artwork. Native fade handles all non-Steam backgrounds.
    s=s.replace(/<Image ([^>]*?Source="\{DynamicResource Luma(Hero|Logo)\}"[^>]*)\/>/g,(_,attrs,kind)=>{
      const mark=kind==='Logo';
      return '<Image '+attrs+(mark?' Effect="{DynamicResource LumaLogoShadow}"':'')+'>'+
       '<Image.Style><Style TargetType="Image"><Style.Triggers><Trigger Property="Source" Value="{x:Null}">'+
       '<Trigger.ExitActions><BeginStoryboard><Storyboard FillBehavior="Stop">'+
       '<DoubleAnimation Storyboard.TargetProperty="Opacity" From="'+(mark?'.25':'.14')+'" To="1" Duration="0:0:0.24" DecelerationRatio=".85"/>'+
       '</Storyboard></BeginStoryboard></Trigger.ExitActions></Trigger></Style.Triggers></Style></Image.Style></Image>';
    });
  }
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
fs.writeFileSync(path.join(dst,'theme.yaml'), 'Id: '+theme+'\nName: Luma Deck\nAuthor: Luma\nVersion: 1.4.0\nMode: Fullscreen\nThemeApiVersion: 2.0.0\n');
const orig=read('Views/Main');
const status=extract(orig,/<ContentControl x:Name="PART_ElemBatteryStatus"[\s\S]+?<\/ButtonEx>\s*<\/Grid>/).replace(/<Image RenderOptions.BitmapScalingMode="Fant" Margin="2"[\s\S]+?\/>/,'<TextBlock FontSize="28" Foreground="#F3F8FF" FontFamily="Segoe MDL2 Assets" Text="&#xE700;" VerticalAlignment="Center" HorizontalAlignment="Center"/>')
.replace('x:Name="PART_TextClock"','x:Name="PART_TextClock" FontSize="26" FontWeight="SemiBold"')
.replace(/\n {24}/g,'\n        ');
const filter=extract(orig,/<Filters x:Name="PART_ElemFilters"[\s\S]+?PART_ContentFilterItems"[\s\S]+?\/>/);
const buttons=extract(orig,/<!--Install-->[\s\S]+?PART_ButtonFilter"[\s\S]+?\/>/);
const activity=extract(orig,/<StackPanel Grid.Column="2" x:Name="PART_ElemSearchActive"[\s\S]+?LOCGameListExtraFiltered}"\/>/).replace('VerticalAlignment="Top"','VerticalAlignment="Center"').replaceAll('Grid.Column="2"','Grid.Column="1"').replace('Margin="0,15,0,0"','Margin="4,0"');
const progress=extract(orig,/<StackPanel x:Name="PART_ElemProgressIndicator"[\s\S]+?<\/StackPanel>/).replace('Grid.Column="3"','Grid.Column="1" HorizontalAlignment="Right" Margin="10,0"').replace('Margin="0,0,15,0"','TextTrimming="CharacterEllipsis" MaxWidth="430" Margin="0,0,15,0"');
const hint=(name)=>'<ContentControl Focusable="False" VerticalAlignment="Center" Height="31" Margin="0,4" ContentTemplate="{DynamicResource ButtonPrompt'+name+'}"/>';
const main=orig.slice(0,orig.indexOf('<Grid.RowDefinitions>'))+require('./cinema.cjs')(fs.readFileSync('body.xml','utf8'))
.replace('@sky',()=>require('./horizon.cjs')(false))
.replace('@status',status).replace('@actions',buttons.replace(/<ButtonEx x:Name="PART_Button(?:Play|Install|Search|Details)"[\s\S]+?\/>/g,'')).replace('@filter',filter).replace('@activity',activity).replace('@progress',progress)
.replace(/@hint([A-Za-z]+)/g,(_,name)=>hint(name))+orig.slice(orig.indexOf('<GameDetails x:Name="PART_ElemGameDetails"'));
write("Views/Main",main);


const selector='CustomControls/FilterPresetSelector';
let strip=read(selector);
const translations=Object.entries({"All":"Todos","Favorites":"Favoritos","Recently Played":"Recientes","Most Played":"Más jugados","Installed":"Instalados","Microsoft Xbox One":"Xbox One","Microsoft Xbox Series":"Xbox Series","Microsoft Xbox Series X|S":"Xbox Series","Microsoft Xbox Series X/S":"Xbox Series"}).map(([from,to])=>'<DataTrigger Binding="{Binding Name}" Value="'+from+'"><Setter TargetName="label" Property="Text" Value="'+to+'"/></DataTrigger>').join('\n');
const rail=fs.readFileSync('rail.xml','utf8').replace('@intl',translations);
strip=strip.slice(0,strip.indexOf('<Border'))+rail+strip.slice(strip.indexOf('</ControlTemplate>'));
write(selector,strip);
const item='DerivedStyles/ListGameItemStyle';
write(item,read(item).replaceAll('1.06','1.095').replaceAll('From="1" To="1.095"','DecelerationRatio="0.94" To="1.095"').replaceAll('From="1.095" To="1"','DecelerationRatio="0.94" To="1"').replaceAll('0:0:0.1"','0:0:0.185"')
  .replace('{Settings FullscreenItemSpacingMargin}', '15,20')
  .replace('CornerRadius="3" BorderThickness="3" BorderBrush="{DynamicResource ControlBackgroundBrush}"','CornerRadius="7" BorderThickness="1" BorderBrush="#553B4A58"')
  .replace('Margin="-3"','Margin="-1"').replace('Margin="-5"','Margin="-8"')
  .replace('Opacity="1"','Opacity="0.64"').replace('BlurRadius="20"','BlurRadius="22"').replace('Color="{DynamicResource GlyphColor}"','Color="#5BFAD8"')
  .replace('CornerRadius="3" BorderThickness="5"','CornerRadius="12" BorderThickness="5"').replace('Visibility="Collapsed" CornerRadius="3"','Visibility="Collapsed" CornerRadius="12"')
  .replace('<ContentPresenter />','<ContentPresenter x:Name="art" Opacity="0.83"/><Border x:Name="glint" Opacity="0" IsHitTestVisible="False"><Border.Background><LinearGradientBrush StartPoint="0,0" EndPoint=".6,1"><GradientStop Offset="0" Color="#8FF6FFFE"/><GradientStop Offset=".43" Color="#00F0FAFF"/></LinearGradientBrush></Border.Background></Border>')
  .replace('<Storyboard x:Key="FocusedOn">','<Storyboard x:Key="FocusedOn"><DoubleAnimation Storyboard.TargetName="glint" Storyboard.TargetProperty="Opacity" From=".62" To="0" Duration="0:0:0.43"/>')
  .replace('<Setter Property="Canvas.ZIndex"','<Setter Property="Opacity" Value="1" TargetName="art"/><Setter Property="Canvas.ZIndex"')
  .replace('BorderBrush="{DynamicResource SelectionBrush}"','BorderBrush="#73FFE1"')
  .replace('Property="IsFocused" Value="True"','Property="IsSelected" Value="True"'));
const cover='DerivedStyles/ListGameItemTemplate';
write(cover,read(cover).replace('#AA000000','#4705111E')
  .replace(/<TextBlock Text="\{Binding DisplayName\}"[\s\S]+?\/>/,fs.readFileSync('badge.xml','utf8'))
  .replace('<MultiDataTrigger>','<DataTrigger Binding="{Binding IsInstalled}" Value="False"><Setter TargetName="download" Property="Visibility" Value="Visible"/></DataTrigger><DataTrigger Binding="{Binding Favorite}" Value="True"><Setter TargetName="heart" Property="Visibility" Value="Visible"/></DataTrigger><DataTrigger Binding="{Binding CoverImage}" Value="{x:Null}"><Setter TargetName="emptyCover" Property="Visibility" Value="Visible"/><Setter TargetName="missing" Property="Visibility" Value="Visible"/></DataTrigger><MultiDataTrigger>'));
require('./detail.cjs')(read,write);
const bottom='DerivedStyles/ButtonBottomMenu';
write(bottom,read(bottom).replace('Margin="20,0,20,0"','Margin="16,0,16,0"').replace('FontFamily="{DynamicResource FontTitilliumWeb}"','FontFamily="Segoe UI" FontSize="23"'));


const scroll='DefaultControls/ScrollViewer';
write(scroll,read(scroll).replace('Orientation="Horizontal"\n                                Grid.Row="1"', 'Orientation="Horizontal" Margin="86,0" Opacity="0.29"\n                                Grid.Row="1"').replace('<Setter Property="LayoutTransform" TargetName="PART_Track">', '<Setter Property="Width" Value="13" TargetName="PART_Track"/><Setter Property="LayoutTransform" TargetName="PART_Track">'));
require('./sound.cjs')(path.join(dst,'Audio'));
require('./menus.cjs')(read,write);
