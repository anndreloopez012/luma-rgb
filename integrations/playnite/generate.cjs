const fs=require('fs'), path=require('path');
const theme='LumaDeck_6f62a7ff-f19a-4cb7-89ab-fdd880056721';
const src=path.join(process.env.LOCALAPPDATA,'Playnite','Themes','Fullscreen','Default');
const dst=path.join(__dirname,'bundle',theme);
const read=f=>fs.readFileSync(path.join(src,f+'.xaml'),'utf8').replace(/\r/g,'');
function write(f,s){
  fs.mkdirSync(path.dirname(path.join(dst,f)),{recursive:true});
  // The view can become visible before WPF assigns the background brush.
  if (/Storyboard\.TargetProperty="[^"]*RelativeTransform/.test(s)) throw Error('Unsafe brush animation in '+f);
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
  if(f!=="Constants")s=s.replace(/(<GradientStop [^>]*?Color=")#(57F4DD|7AE7FF|69FFDB|ACFFF5|65FFE0|5BFFE2|66FEDD|8EEAFF|78E4FF)"/gi,(_,head,rgb)=>head+"{DynamicResource Luma"+(/^(7AE7FF|8EEAFF|78E4FF)$/i.test(rgb)?"Shine":"Glow")+'62}"');
  if(f!=="Constants")s=s.replace(/\b(Fill|Stroke|Background|Foreground|BorderBrush)="#(83D1FF|86E5FF|4ACAFF|9BD2FF|65FFE0|59F8DC|63F8D9|90F5FA|65FDEB|06101B|0B1523)"/gi,(_,attr,value)=>{
    const name=/^(06101B|0B1523)$/i.test(value)?"Ground":/^(83D1FF|86E5FF|4ACAFF|9BD2FF)$/i.test(value)?"Accent":"Secondary";
    return attr+'="{DynamicResource Luma'+name+'62}"';
  });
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
config=config.replace('</ResourceDictionary>', '<sys:String x:Key="LumaCategoryMode">Nombres</sys:String><Color x:Key="LumaGlow62">#60E6BA</Color><Color x:Key="LumaShine62">#B7A9FF</Color><SolidColorBrush x:Key="LumaAccent62" Color="#B7A9FF"/><SolidColorBrush x:Key="LumaSecondary62" Color="#60E6BA"/><SolidColorBrush x:Key="LumaGround62" Color="#101117"/></ResourceDictionary>');
write('Constants',config);
fs.writeFileSync(path.join(dst,'theme.yaml'), 'Id: '+theme+'\nName: Luma Deck\nAuthor: Luma\nVersion: 1.26.0\nMode: Fullscreen\nThemeApiVersion: 2.0.0\n');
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
.replace('@gallery',()=>fs.readFileSync('gallery.xml','utf8'))
.replace('@status',status).replace('@actions',buttons.replace(/<ButtonEx x:Name="PART_Button(?:Play|Install|Search|Details)"[\s\S]+?\/>/g,'')).replace('@filter',filter).replace('@activity',activity).replace('@progress',progress)
.replace(/@hint([A-Za-z]+)/g,(_,name)=>hint(name))+orig.slice(orig.indexOf('<GameDetails x:Name="PART_ElemGameDetails"'));
write("Views/Main",main);


const selector='CustomControls/FilterPresetSelector';
let strip=read(selector);
const translations=Object.entries({"All":"Todos","Favorites":"Favoritos","Recently Played":"Recientes","Most Played":"Más jugados","Installed":"Instalados","Microsoft Xbox One":"Xbox One","Microsoft Xbox Series":"Xbox Series","Microsoft Xbox Series X|S":"Xbox Series","Microsoft Xbox Series X/S":"Xbox Series"}).map(([from,to])=>'<DataTrigger Binding="{Binding Name}" Value="'+from+'"><Setter TargetName="label" Property="Text" Value="'+to+'"/></DataTrigger>').join('\n');
const rail=fs.readFileSync('rail.xml','utf8').replace('@intl',translations).replace('@names',require('./categories.cjs').tabs).replace('@fallback',require('./categories.cjs').fallback);
strip=strip.slice(0,strip.indexOf('<Border'))+rail+strip.slice(strip.indexOf('</ControlTemplate>'));
strip=strip.replace('<StackPanel Orientation="Horizontal" />','<StackPanel Orientation="Horizontal" HorizontalAlignment="Center"/>')
 .replace('<ItemsPresenter />','<Grid><ItemsPresenter HorizontalAlignment="Center"/></Grid>')
 .replace('CanContentScroll="True"', 'CanContentScroll="False"')
 .replace('<Setter Property="FocusVisualStyle"', '<Setter Property="AutomationProperties.Name" Value="{Binding Name}"/><Setter Property="FocusVisualStyle"');
write(selector,strip);
require('./cinema.cjs').cards(read,write);
require('./detail.cjs')(read,write);
const bottom='DerivedStyles/ButtonBottomMenu';
write(bottom,read(bottom).replace('Margin="20,0,20,0"','Margin="16,0,16,0"').replace('FontFamily="{DynamicResource FontTitilliumWeb}"','FontFamily="Segoe UI" FontSize="23"'));


const scroll='DefaultControls/ScrollViewer';
write(scroll,read(scroll).replace('Orientation="Horizontal"\n                                Grid.Row="1"', 'Orientation="Horizontal" Margin="86,0" Opacity="0.29"\n                                Grid.Row="1"').replace('<Setter Property="LayoutTransform" TargetName="PART_Track">', '<Setter Property="Width" Value="13" TargetName="PART_Track"/><Setter Property="LayoutTransform" TargetName="PART_Track">'));
if(process.argv.includes('--reuse-audio')){
  const original={
    activation:'7FF6749AB21E5DF9E939CC718AEEED0BDC5C2BA06AAFC14A1D7850899F8F6C01',
    background:'AAE1A387CD2095685FDAF482B54CAF5D48C02BAF0F0A195156792CACB9B284AB',
    navigation:'6DC46999AEAD6CEA3720B1067443715B2FE8023BA59C0FEA402269E22897BAD7'
  };
  for(const [name,pin] of Object.entries(original)){
    const bytes=fs.readFileSync(path.join(dst,'Audio',name+'.wav'));
    if(require('node:crypto').createHash('sha256').update(bytes).digest('hex').toUpperCase()!==pin)
      throw Error('La pista local no coincide con el paquete original: '+name);
  }
}else require('./sound.cjs')(path.join(dst,'Audio'));
require('./menus.cjs')(read,write);
