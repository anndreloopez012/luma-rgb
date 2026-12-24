'use strict';
// One set of Luma templates. No read of an installed theme, Playnite, SDK or
// downloaded markup. Only the build reads the original checked-in sources.
const fs=require('fs'),path=require('path');
const classic=path.join(__dirname,'..','playnite');
const source=f=>fs.readFileSync(path.join(classic,f),'utf8').replace(/\r/g,'');
const output=process.argv[2];
if(!output)throw Error('Expected an output directory');
const write=(f,data)=>fs.writeFileSync(path.join(output,f),data,'utf8');
const look=source('Look62.cs');
const prompts=look.slice(look.indexOf('internal static class Skin62'),look.indexOf('    void UpdateLook62'));
if(!prompts.includes('static DataTemplate PromptTemplate')||prompts.includes('Playnite.'))throw Error('Check Skin62');
write('ClassicPrompts.cs',look.slice(0,look.indexOf('using Playnite.SDK;'))+'\n'+prompts);
// Port the original graphics and animation timings. The former window,
// audio mixer, hooks and plugin lifetime stay outside the native process.
let boot=source('BootScene.cs');
boot=boot.slice(boot.indexOf('        static Color C(string hex)'),boot.lastIndexOf('\n    }'))
    .replace('bool custom=SelectedIntro129()==1;','')
    .replace(/var art=owner==null.*?;/,'var art=artwork;')
    .replaceAll('owner.skyBits120&3','palette')
    .replace('owner.plasma151','plasma');
if(!boot.includes('internal void Build()')||!boot.includes('Tween(layer,')||/owner\.|Playnite|SoundPlayer|Chime120/.test(boot))throw Error('Boot scene contract changed');
write('ClassicBoot.cs','using System;\nusing System.Windows;\nusing System.Windows.Controls;\nusing System.Windows.Media;\nusing System.Windows.Media.Animation;\nusing WpfPath=System.Windows.Shapes.Path;\ninternal sealed partial class ClassicIntro {\n'+boot+'\n}\n');
let main=require('../playnite/cinema.cjs')(source('body.xml'));
function one(from,to){
 const next=main.replace(from,()=>to);
 if(next===main)throw Error('Theme contract changed '+from);
 main=next;
}
function hint(name,h=31){
 return '<ContentControl Focusable="False" VerticalAlignment="Center" Height="'+h+'" Margin="0,4" ContentTemplate="{DynamicResource ButtonPrompt'+name+'}"/>';
}
function icon(id,label){
 const glyph={
  Downloads:'<Path Width="27" Height="25" Margin="0,-.5,0,.5" Stretch="Fill" Fill="#D4F5FF" Data="M11.75,0 H16.25 V12 L21.5,6.75 L24.5,10 L14,20.5 L3.5,10 L6.5,6.75 L11.75,12 Z M0,15.5 H4.25 V21.75 H23.75 V15.5 H28 V24 Q28,26 26,26 H2 Q0,26 0,24 Z"/>',
  Notifications:'<Grid Width="28" Height="28"><Path Fill="White" Data="M11.5,2.5 A2.5,2.5 0 1 1 16.5,2.5 C26,6 19,15 26,21 Q27,23.25 24,23.25 H4 Q1,23.25 2,21 C9,15 2,6 11.5,2.5 M10,24.25 H18 Q18,27 14,27 Q10,27 10,24.25"/><Ellipse x:Name="Unread" Visibility="Collapsed" HorizontalAlignment="Right" VerticalAlignment="Bottom" Margin="0,0,.5,1" Width="10" Height="10" Fill="#4ACAFF"/></Grid>',
  Menu:'<TextBlock FontFamily="Segoe MDL2 Assets" FontSize="28" Text="&#xE700;" Foreground="#F3F8FF" VerticalAlignment="Center" HorizontalAlignment="Center"/>'
 };
 // ClassicSession updates the button's Tag when activity changes.
 const unread=id==='Notifications'?'<DataTrigger Binding="{Binding Tag,RelativeSource={RelativeSource Self}}" Value="True"><Setter TargetName="Unread" Property="Visibility" Value="Visible"/></DataTrigger>':'';
 return '<Button x:Name="'+id+'" Width="68" Height="60" Focusable="False" Cursor="Hand" ToolTip="'+label+'" AutomationProperties.Name="'+label+'"><Button.Template><ControlTemplate TargetType="Button"><Border x:Name="shape" CornerRadius="21" Background="Transparent">'+glyph[id]+'</Border><ControlTemplate.Triggers>'+unread+'<Trigger Property="IsMouseOver" Value="True"><Setter TargetName="shape" Property="Background" Value="#45355A76"/></Trigger></ControlTemplate.Triggers></ControlTemplate></Button.Template></Button>';
}
function command(id,name,lead){
 const filter=id==='Filters';
 return '<Button x:Name="'+id+'" Cursor="Hand" Focusable="False" Margin="16,0"><Button.Template><ControlTemplate TargetType="Button"><Border x:Name="plate" Background="Transparent" CornerRadius="9"><ContentPresenter/></Border><ControlTemplate.Triggers><Trigger Property="IsMouseOver" Value="True"><Setter TargetName="plate" Property="Background" Value="#45355A76"/></Trigger></ControlTemplate.Triggers></ControlTemplate></Button.Template><StackPanel Orientation="Horizontal">'+lead+'<TextBlock Foreground="#F2F8FC" FontSize="23" Text="'+name+'" VerticalAlignment="Center" Margin="'+(filter?'11,0,0,0':'10,0,-1,0')+'"/></StackPanel></Button>';
}
one(/@sky[\s\S]*?<\/Grid>\s*<\/Grid>\s*<Border Grid.RowSpan="3" IsHitTestVisible="False">/,'<Grid x:Name="NativeSky" Grid.RowSpan="3" IsHitTestVisible="False" ClipToBounds="True"/>\n<Border Grid.RowSpan="3" IsHitTestVisible="False">');
one('@status','<StackPanel Grid.Column="2" Grid.ColumnSpan="6" Orientation="Horizontal" VerticalAlignment="Center" Margin="16,0,0,0"><TextBlock x:Name="Clock" VerticalAlignment="Center" FontWeight="SemiBold" FontSize="26" Foreground="White" Margin="4,0,20,0"/>'+icon("Downloads","Descargas")+icon("Notifications","Notificaciones")+icon("Menu","Menú")+'</StackPanel></Grid>');
one('@progress','<TextBlock x:Name="PART_ElemProgressIndicator" FontSize="21" Foreground="#85FFE3" TextTrimming="CharacterEllipsis" VerticalAlignment="Center" Visibility="Collapsed"/>');
one('@filter','<Grid x:Name="Filter" Visibility="Collapsed"/>');
one('@activity','');
one('@actions',command('GameOptions','Opciones del juego','<Grid Width="29" Height="29" Margin="-.5,0,.5,0"><Ellipse Width="27" Height="26.5" Stroke="#F2F8FC" StrokeThickness="1.4"/><Path Stroke="#F2F8FC" StrokeThickness="2.1" Data="M6.5,10 H22.5 M6.5,14.5 H22.5 M6.5,19 H22.5"/></Grid>')+command('Filters','Filtro','<Border Margin="1,0,-1,0">'+hint('RS',30)+'</Border>'));
// In the 1920 × 1080 viewport this outline sits on a half-pixel. Round
// its position without shifting the label or progress indicator inside it.
one('x:Name="trophyTile" Background="#CE101D2E" BorderThickness="1.5" BorderBrush="#77FFE5AA" CornerRadius="16" Padding="20,9"',
    'x:Name="trophyTile" Background="#CE101D2E" BorderThickness="1.5" BorderBrush="#77FFE5AA" CornerRadius="16" Margin="0,.5,0,-.5" Padding="20,8.5,20,9.5"');
one(/<Grid Grid.Row="1" Margin="72,0,72,0">[\s\S]*?<Grid x:Name="LumaShelf131"[^>]*\/>/,'<Grid x:Name="NativeCategories" Grid.Row="1"/><Grid x:Name="LumaShelf131" Grid.Row="2"/>');
one('@gallery','');


main=main.replace(/@hint([A-Za-z]+)/g,(_,name)=>hint(name))
 .replace(/<ButtonEx x:Name="PART_Button(\w+)"[\s\S]*?<\/ButtonEx>/g,(part,n)=>{
    const prompt={Play:'X',Install:'X',Details:'A',Search:'Y'}[n];
    if(!prompt)throw Error('Missing prompt '+n);
    return part.replaceAll('ButtonEx','Button').replace('{TemplateBinding InputHint}','{DynamicResource ButtonPrompt'+prompt+'}');
 })
 .replaceAll('Items.Count, ElementName=PART_ListGameItems','Count')
 .replaceAll('Items.Count,ElementName=PART_ListGameItems','Count')
 .replace('SelectedGame.Game.Genres[0].Name,FallbackValue={x:Null}','SelectedGame.Genre')
 .replace('SelectedGame.Game.ReleaseDate.Year,FallbackValue={x:Null}','SelectedGame.Year')
 .replace('SelectedGame.Game.Platforms[0].Name, FallbackValue=PC, TargetNullValue=PC','SelectedGame.Platform')
 .replace('SelectedGame.Playtime,Converter={StaticResource PlayTimeToStringConverter}','SelectedGame.Duration')
 .replace('SelectedGame.LastActivity, Converter={StaticResource DateTimeToLastPlayedConverter}','SelectedGame.LastActivity')
 // Retain the original skin bindings so palette changes apply immediately
 // to the hero controls, wordmark, collection state and keyboard hints.
 .replace(/(<GradientStop [^>]*?Color=")#(57F4DD|7AE7FF|69FFDB|ACFFF5|65FFE0|5BFFE2|66FEDD|8EEAFF|78E4FF)"/gi,
   (_,head,rgb)=>head+'{DynamicResource Luma'+(/^(7AE7FF|8EEAFF)$/i.test(rgb)?'Shine':'Glow')+'62}"')
 .replace(/\b(Fill|Stroke|Background|Foreground|BorderBrush)="#(83D1FF|86E5FF|4ACAFF|9BD2FF|65FFE0|59F8DC|63F8D9|90F5FA|65FDEB|06101B|0B1523)"/gi,
   (_,attr,value)=>{
     const name=/^(06101B|0B1523)$/i.test(value)?'Ground':/^(83D1FF|86E5FF|4ACAFF|9BD2FF)$/i.test(value)?'Accent':'Secondary';
     return attr+'="{DynamicResource Luma'+name+'62}"';
   });
const wordmark=main.match(/<Image [^>]*?Source="\{DynamicResource LumaLogo\}"[^>]*?\/>/);
if(!wordmark)throw Error('Missing wordmark');
one(wordmark[0],wordmark[0].slice(0,-2)+'>'+
 '<Image.Style><Style TargetType="Image"><Style.Triggers><MultiDataTrigger><MultiDataTrigger.Conditions>'+
 '<Condition Binding="{Binding Source,RelativeSource={RelativeSource Self}}" Value="{x:Null}"/>'+
 '<Condition Binding="{Binding Source={x:Static SystemParameters.ClientAreaAnimation}}" Value="True"/>'+
 '</MultiDataTrigger.Conditions><MultiDataTrigger.ExitActions><BeginStoryboard><Storyboard FillBehavior="Stop">'+
 '<DoubleAnimation Storyboard.TargetProperty="Opacity" From=".25" To="1" Duration="0:0:0.24" DecelerationRatio=".85"/>'+
 '</Storyboard></BeginStoryboard></MultiDataTrigger.ExitActions></MultiDataTrigger></Style.Triggers></Style></Image.Style></Image>');
if(/@\w|ButtonEx|Playnite\.|StaticResource PlayTime/.test(main))throw Error('Unresolved markers or host references');
write('ClassicHome.xaml','<Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TextElement.FontFamily="Segoe UI" TextElement.FontSize="24" Background="#060B12" ClipToBounds="True"><Grid x:Name="Surface">'+main+'<Grid x:Name="Collection" Visibility="Collapsed"/><Grid x:Name="Details" Visibility="Collapsed"/><Grid x:Name="Store" Visibility="Collapsed"/><Grid x:Name="Music" Visibility="Collapsed"/><Grid x:Name="Tools" Visibility="Collapsed"/></Grid>');
