// Native preset names stay intact so the collection order, hotkeys and focus
// are still owned by Playnite. The paths work without a font or an image cache.
const shapes = {
  stream:'M2,2 H22 Q24,2 24,4 V17 Q24,19 22,19 H11 V17 H22 V4 H2 V11 H0 V4 Q0,2 2,2 Z M10,6 L18,11 L10,16 Z M0,13 A11,11 0 0 1 11,24 H9 A9,9 0 0 0 0,15 Z M0,17 A7,7 0 0 1 7,24 H5 A5,5 0 0 0 0,19 Z M0,21 A3,3 0 0 1 3,24 H0 Z',
  n64:'M0,5 L6,2 L12,6 L17,2 L24,5 V19 L18,22 L12,18 L6,22 L0,19 Z M3,7 V17 L5,18 V11 L10,16 V11 L5,6 Z M14,8 V16 L16,15 V10 L20,16 L21,15 V8 L20,7 V11 L17,6 Z',
  ds:'M1,2 Q1,0 3,0 H21 Q23,0 23,2 V10 L21,12 L23,14 V22 Q23,24 21,24 H3 Q1,24 1,22 V14 L3,12 L1,10 Z M5,2 H19 V10 H5 Z M6,14 H18 V22 H6 Z M2,17 H3 V16 H4 V17 H5 V18 H4 V19 H3 V18 H2 Z M19,18 H21 V16 H19 Z',
  ds3:'M2,1 H22 Q24,1 24,3 V10 H0 V3 Q0,1 2,1 Z M3,3 V8 H21 V3 Z M0,12 H24 V21 Q24,23 22,23 H2 Q0,23 0,21 Z M6,14 V21 H18 V14 Z M1,15 A2,2 0 1 0 5,15 A2,2 0 1 0 1,15 Z M19,16 H20 V15 H21 V16 H22 V17 H21 V18 H20 V17 H19 Z',
  cube:'M12,0 L23,6 V18 L12,24 L1,18 V6 Z M12,2.5 L4,7 L12,11.5 L20,7 Z M3,9 V16.5 L11,21 V13.6 Z M13,13.6 V21 L21,16.5 V9 L19,10 V15.4 L15,17.7 V12.5 Z',
  snes:'M6,4 H18 Q24,4 24,11 V14 Q24,20 18,20 L14,17 H10 L6,20 Q0,20 0,14 V11 Q0,4 6,4 Z M5,8 V10 H3 V12 H5 V14 H7 V12 H9 V10 H7 V8 Z M15,10 H17 V12 H15 Z M18,7 H20 V9 H18 Z M18,13 H20 V15 H18 Z M21,10 H23 V12 H21 Z',
  gb:'M4,0 H20 V19 L15,24 H4 Z M6,2 H18 V11 H6 Z M8,14 V16 H6 V18 H8 V20 H10 V18 H12 V16 H10 V14 Z M14,17 H16 V15 H14 Z M17,15 H19 V13 H17 Z',
  gba:'M0,7 Q2,1 8,3 H16 Q22,1 24,7 V16 Q23,21 16,21 H8 Q1,21 0,16 Z M6,6 H18 V17 H6 Z M2,9 V10 H1 V12 H2 V13 H4 V12 H5 V10 H4 V9 Z M19,13 H21 V11 H19 Z M21,10 H23 V8 H21 Z',
  arcade:'M0,14 H24 V21 H0 Z M4,17 H8 V19 H4 Z M16,17 H20 V19 H16 Z M5,8 A4,4 0 1 1 7,8 V13 H5 Z M13,10 H17 V13 H13 Z M19,8 H23 V11 H19 Z',
  sega:'M1,5 H23 V20 H1 Z M4,8 H20 V17 H4 Z M5,9 H19 V16 H5 Z M7,10 H14 V15 H7 Z M15,11 H17 V14 H15 Z',
  steam:'M 18,1 A6,6 0 1 1 18,13 L12.4,17.7 A4.5,4.5 0 0 1 3.5,19 L0,17.6 V13.5 L5.6,15.8 A4.6,4.6 0 0 1 8,15 L12,9 A6,6 0 0 1 18,1 Z M18,3 A4,4 0 1 0 18,11 A4,4 0 1 0 18,3 Z M18,4.4 A2.6,2.6 0 1 0 18,9.6 A2.6,2.6 0 1 0 18,4.4 Z M6.9,16.6 L9,17.5 A2.2,2.2 0 0 1 7.1,21.5 L5,20.4 A3.2,3.2 0 1 0 6.9,16.6 Z',
  xbox:'M4,3 Q12,-3 20,3 Q16,2 12,5 Q8,2 4,3 Z M3,4 Q6,3 10,7 Q1,16 3,20 A12,12 0 0 1 3,4 Z M21,4 Q18,3 14,7 Q23,16 21,20 A12,12 0 0 0 21,4 Z M4,20 Q3,17 12,10 Q21,17 20,20 Q12,27 4,20 Z',
  epic:'M3,0 H21 Q22,0 22,2 V19 L12,24 L2,19 V2 Q2,0 3,0 Z M3.5,5 H7.5 V7 H5.3 V9 H7.2 V11 H5.3 V13 H7.5 V15 H3.5 Z M8.5,5 H13 V11 H10.3 V15 H8.5 Z M10.3,7 H11.5 V9 H10.3 Z M14,5 H15.8 V15 H14 Z M16.8,5 H20.5 V7 H18.6 V13 H20.5 V15 H16.8 Z M7,17 H17 L12,20 Z',
  gog:'M2,2 H22 Q24,2 24,4 V20 Q24,22 22,22 H2 Q0,22 0,20 V4 Q0,2 2,2 Z M8,7 H2 V17 H8 V11 H5 V13 H6 V15 H4 V9 H8 Z M9,7 H15 V17 H9 Z M11,9 H13 V15 H11 Z M22,7 H16 V17 H22 V11 H19 V13 H20 V15 H18 V9 H22 Z',
  switch:'M8,0 H11 V24 H8 Q0,24 0,16 V8 Q0,0 8,0 Z M8,2.3 Q2.3,2.3 2.3,8 V16 Q2.3,21.7 8.7,21.7 V2.3 Z M5.7,5 A2.1,2.1 0 1 0 5.7,9.2 A2.1,2.1 0 1 0 5.7,5 Z M13,0 H16 Q24,0 24,8 V16 Q24,24 16,24 H13 Z M18.4,12.5 A2.5,2.5 0 1 0 18.4,17.5 A2.5,2.5 0 1 0 18.4,12.5 Z',
  ps:'M9,1 C19,3 21,5 20,10 Q19,14 15,12 L15,6 Q15,4 13.4,4 V23 L9,21 Z M7.9,13 L2,15 Q-4,18 7.9,20 V18.4 Q2,17.5 7.9,16 Z M15,15 Q24,12 24,17 Q24,18 15,21 V19 L21,17 Q21,16 15,17 Z',
  pc:'M2,2 H22 Q24,2 24,4 V16 Q24,18 22,18 H14 V20 H18 V22 H6 V20 H10 V18 H2 Q0,18 0,16 V4 Q0,2 2,2 Z M2,4 V15.5 H22 V4 Z',
  pad:'M2,8 Q3,4 7,4 H17 Q21,4 22,8 L24,16 C25,21 21,22 18,19 L16,16 H8 L6,19 Q0,23 0,16 Z M6,7 V9 H4 V11 H6 V13 H8 V11 H10 V9 H8 V7 Z M16,10 A1.5,1.5 0 1 0 16,13 A1.5,1.5 0 1 0 16,10 Z M19,7 A1.5,1.5 0 1 0 19,10 A1.5,1.5 0 1 0 19,7 Z',
  heart:'M12,23 L2.5,13 C-5,4 6,-3 12,5 C18,-3 29,4 21.5,13 Z',
  recent:'M12,0 A12,12 0 1 0 12,24 A12,12 0 1 0 12,0 Z M12,2.2 A9.8,9.8 0 1 0 12,21.8 A9.8,9.8 0 1 0 12,2.2 Z M11,5 H13 V11.5 L17.5,14 L16.5,16 L11,13 Z',
  ready:'M4,2 H20 L24,13 V20 Q24,22 22,22 H2 Q0,22 0,20 V13 Z M5.6,4 L2.8,12 H21.2 L18.4,4 Z M17,16 A1.3,1.3 0 1 0 17,18.6 A1.3,1.3 0 1 0 17,16 Z M21,16 A1.3,1.3 0 1 0 21,18.6 A1.3,1.3 0 1 0 21,16 Z',
  all:'M1,1 H10 V10 H1 Z M14,1 H23 V10 H14 Z M1,14 H10 V23 H1 Z M14,14 H23 V23 H14 Z',
  most:'M1,12 H7 V23 H1 Z M9,2 H15 V23 H9 Z M17,8 H23 V23 H17 Z',
  folder:'M1,3 H9 L12,6 H23 V9 H4 L1,20 Z M5,11 H24 L21,21 H2 Z'
};
// Offset the console family symbol to leave room for its generation.
const mark='M2,3 H8 A5,5 0 0 1 8,13 H5 V21 H2 Z M5,6 V10 H8 A2,2 0 0 0 8,6 Z ';
shapes.ps2=mark+'M15,3 H24 V13 H18 V18 H24 V21 H15 V10 H21 V6 H15 Z';
shapes.ps3=mark+'M15,3 H24 V21 H15 V18 H21 V13 H16 V10 H21 V6 H15 Z';
shapes.ps4=mark+'M15,3 H18 V11 H21 V3 H24 V21 H21 V14 H15 Z';
const providers=[
  ['steam','STEAM','195789',['Steam','Steam Library'],'cb91dfc9-b977-43bf-8e70-55f46e410fab'],
  ['epic','EPIC GAMES','282B35',['Epic','Epic Games','Epic Games Store'],'00000002-dbd1-46c6-b5d0-b1ba559d10e4'],
  ['gog','GOG','6A349A',['GOG','GOG GALAXY','GOG Galaxy','GOG.com'],'aebe8b7c-6dc3-4a66-af31-e7375c6b5e9e'],
  ['xbox','XBOX','107C10',['Xbox','Xbox Game Pass','Microsoft Store','Xbox PC','Xbox Game Pass for PC'],'7e4fbb5e-2ae3-48d4-8ba0-6b30e7a4e287'],
  ['stream','MOONLIGHT','006979',['Moonlight','Juegos en streaming','Streaming']],
  ['n64','NINTENDO 64','176358',['Nintendo 64','N64']],
  ['ds','NINTENDO DS','425677',['Nintendo DS','NDS']],
  ['ds3','NINTENDO 3DS','A72442',['Nintendo 3DS','3DS']],
  ['cube','GAMECUBE','4C4196',['Nintendo GameCube','Nintendo Gamecube','GameCube']],
  ['snes','SUPER NINTENDO','674B9C',['Super Nintendo','Super Nintendo Entertainment System','SNES']],
  ['gb','GAME BOY','485F32',['Game Boy','Nintendo Game Boy','GameBoy']],
  ['gba','GAME BOY ADVANCE','44438F',['Game Boy Advance','Nintendo Game Boy Advance','GBA']],
  ['arcade','ARCADE','893462',['Arcade','MAME']],
  ['sega','SEGA','005FAC',['Sega','SEGA','Sega Genesis','Sega Mega Drive']],
  ['switch','NINTENDO SWITCH','C71C2B',['Nintendo Switch','Switch']],
  ['ps','PLAYSTATION','004CA5',['PlayStation','Sony PlayStation','PS1']],
  ['ps2','PLAYSTATION 2','26376C',['PlayStation 2','Sony PlayStation 2','PS2']],
  ['ps3','PLAYSTATION 3','363845',['PlayStation 3','Sony PlayStation 3','PS3']],
  ['ps4','PLAYSTATION 4','014F95',['PlayStation 4','Sony PlayStation 4','PS4']],
  ['ps','PLAYSTATION','004CA5',['PlayStation Network','PlayStation Store','PSN']],
  ['pad','UBISOFT CONNECT','1D4599',['Uplay','Ubisoft','Ubisoft Connect']],
  ['pad','EA','BA322A',['EA','EA app','EA App','Origin']],
  ['pad','BATTLE.NET','06638F',['Battle.net','Blizzard']],
  ['pad','AMAZON GAMES','29475B',['Amazon','Amazon Games']]
];
const categories = [
  ['ready',['Installed','Instalados']],['recent',['Recientes','Recently Played','Jugados recientemente']],
  ['heart',['Favorites','Favourites','Favoritos']],['all',['All','Todos']],['most',['Most Played','Más jugados']],
  ['pc',['PC','Windows','PC (Windows)']],['ps',['PlayStation 5','Sony PlayStation 5']],
  ...providers.map(([shape,,,labels])=>[shape,labels])
];
const setter=(id,p,v)=>'<Setter TargetName="'+id+'" Property="'+p+'" Value="'+v+'"/>';
const trigger=(key,name,content)=>'<DataTrigger Binding="{Binding '+key+'}" Value="'+name+'">'+content+'</DataTrigger>';
exports.tabs=categories.map(([shape,labels])=>labels.map(v=>trigger('Name',v,setter('symbol','Data',shapes[shape]))).join('\n')).join('\n');
exports.fallback=shapes.folder;
exports.ribbon=`<Grid x:Name="origin" Background="#35475F" IsHitTestVisible="False" ClipToBounds="True">
 <Border>
  <Border.Background><LinearGradientBrush StartPoint="0,.35" EndPoint="1,.65">
   <GradientStop Offset="0" Color="#40000D23"/><GradientStop Offset=".5" Color="#00FFFFFF"/><GradientStop Offset="1" Color="#40000D23"/>
  </LinearGradientBrush></Border.Background>
 </Border>
 <Border Height="1" VerticalAlignment="Bottom" Background="#45FFFFFF"/>
 <Viewbox Margin="12,4" Stretch="Uniform" StretchDirection="DownOnly" VerticalAlignment="Center">
  <StackPanel Orientation="Horizontal">
   <Path x:Name="caseMark" Width="21" Height="21" Stretch="Uniform" VerticalAlignment="Center" Fill="White" Data="${shapes.pad}"/>
   <TextBlock x:Name="caseLabel" Foreground="White" Text="{Binding Library,FallbackValue=Local,TargetNullValue=Local}" FontSize="18" FontFamily="Segoe UI" FontWeight="Bold" VerticalAlignment="Center" Margin="9,0,0,1"/>
  </StackPanel>
 </Viewbox>
</Grid>`;
// Source is a fallback for imported titles. A known provider ID wins over
// library names, even after the user renames a source or changes languages.
const brand=([shape,label,color])=>setter('origin','Background','#'+color)+setter('caseLabel','Text',label)+setter('caseMark','Data',shapes[shape]);
exports.ribbonRules=['','Playnite','Manual'].map(v=>trigger('Library',v,setter('caseLabel','Text','Local'))).join('\n')+
 ['Game.Source.Name','Library'].map(path=>providers.map(row=>row[3].map(name=>trigger(path,name,brand(row))).join('\n')).join('\n')).join('\n')+
 providers.filter(row=>row[4]).map(row=>trigger('Game.PluginId',row[4],brand(row))).join('\n');
