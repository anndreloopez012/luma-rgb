// Native preset names stay intact so the collection order, hotkeys and focus
// are still owned by Playnite. The paths work without a font or an image cache.
const shapes = {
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
const providers=[
  ['steam','STEAM','195789',['Steam','Steam Library'],'cb91dfc9-b977-43bf-8e70-55f46e410fab'],
  ['epic','EPIC GAMES','282B35',['Epic','Epic Games','Epic Games Store'],'00000002-dbd1-46c6-b5d0-b1ba559d10e4'],
  ['gog','GOG','6A349A',['GOG','GOG GALAXY','GOG Galaxy','GOG.com'],'aebe8b7c-6dc3-4a66-af31-e7375c6b5e9e'],
  ['xbox','XBOX','107C10',['Xbox','Xbox Game Pass','Microsoft Store','Xbox PC','Xbox Game Pass for PC'],'7e4fbb5e-2ae3-48d4-8ba0-6b30e7a4e287'],
  ['switch','NINTENDO SWITCH','C71C2B',['Nintendo Switch','Switch']],
  ['ps','PLAYSTATION','004CA5',['PlayStation','PlayStation Network','PlayStation Store','PSN']],
  ['pad','UBISOFT CONNECT','1D4599',['Uplay','Ubisoft','Ubisoft Connect']],
  ['pad','EA','BA322A',['EA','EA app','EA App','Origin']],
  ['pad','BATTLE.NET','06638F',['Battle.net','Blizzard']],
  ['pad','AMAZON GAMES','29475B',['Amazon','Amazon Games']]
];
const categories = [
  ['ready',['Installed','Instalados']],['recent',['Recientes','Recently Played','Jugados recientemente']],
  ['heart',['Favorites','Favourites','Favoritos']],['all',['All','Todos']],['most',['Most Played','Más jugados']],
  ['pc',['PC','Windows','PC (Windows)']],['ps',['PlayStation 2','PlayStation 3','PlayStation 4','PlayStation 5','Sony PlayStation 2','Sony PlayStation 3','Sony PlayStation 4','Sony PlayStation 5']],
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
