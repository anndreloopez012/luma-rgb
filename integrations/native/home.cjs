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
function icon(id,label,code,w){
 const glyph=id==='Downloads'?'<Path Width="27" Height="25" Stretch="Fill" Fill="#F2F9FF" Data="M12,0 H16 V12 L21,7 L24,10 L14,20 L4,10 L7,7 L12,12 Z M0,15 H4 V21 H24 V15 H28 V24 Q28,26 26,26 H2 Q0,26 0,24 Z"/>':
 id==='Notifications'?'<Grid Width="28" Height="28"><Path Fill="#F5F9FE" Data="M12,3 A2,2 0 1 1 16,3 Q23,6 23,14 L26,21 Q26,23 24,23 H4 Q2,23 2,21 L5,14 Q5,6 12,3 M10,24 H18 A4,4 0 0 1 10,24"/><Ellipse x:Name="Unread" HorizontalAlignment="Right" VerticalAlignment="Bottom" Width="10" Height="10" Fill="{DynamicResource LumaAccent62}" Stroke="#06121E" StrokeThickness="1"/></Grid>':
 '<TextBlock FontFamily="Segoe MDL2 Assets" FontSize="28" Text="&#x'+code+';" Foreground="#F4F9FF" VerticalAlignment="Center" HorizontalAlignment="Center"/>';
 return '<Button x:Name="'+id+'" Width="'+w+'" Height="60" Focusable="False" Cursor="Hand" ToolTip="'+label+'" AutomationProperties.Name="'+label+'"><Button.Template><ControlTemplate TargetType="Button"><Border x:Name="shape" CornerRadius="21" Background="Transparent">'+glyph+'</Border><ControlTemplate.Triggers><Trigger Property="IsMouseOver" Value="True"><Setter TargetName="shape" Property="Background" Value="#45355A76"/></Trigger></ControlTemplate.Triggers></ControlTemplate></Button.Template></Button>';
}
function command(id,name,lead){
 // Preserve the measured spacing of the two original input presenters.
 lead='<Border Margin="'+(id==='Filters'?'2,0,-2,0':'3,0,-3,0')+'">'+lead+'</Border>';
 return '<Button x:Name="'+id+'" Cursor="Hand" Focusable="False" Margin="16,0"><Button.Template><ControlTemplate TargetType="Button"><Border Background="Transparent"><ContentPresenter/></Border></ControlTemplate></Button.Template><StackPanel Orientation="Horizontal">'+lead+'<TextBlock Foreground="#EAF2FA" FontSize="23" Text="'+name+'" VerticalAlignment="Center" Margin="'+(id==='Filters'?'11,0,0,0':'13,0,-2,0')+'"/></StackPanel></Button>';
}
one(/@sky[\s\S]*?<\/Grid>\s*<\/Grid>\s*<Border Grid.RowSpan="3" IsHitTestVisible="False">/,'<Grid x:Name="NativeSky" Grid.RowSpan="3" IsHitTestVisible="False" ClipToBounds="True"/>\n<Border Grid.RowSpan="3" IsHitTestVisible="False">');
one('@status','<StackPanel Grid.Column="2" Grid.ColumnSpan="6" Orientation="Horizontal" VerticalAlignment="Center" Margin="16,0,0,0"><TextBlock x:Name="Clock" VerticalAlignment="Center" FontWeight="SemiBold" FontSize="26" Foreground="White" Margin="4,0,20,0"/>'+icon("Downloads","Descargas","E896",68)+icon("Notifications","Notificaciones","EA8F",68)+icon("Menu","Menú","E700",68)+'</StackPanel></Grid>');
one('@progress','<TextBlock x:Name="PART_ElemProgressIndicator" FontSize="21" Foreground="#85FFE3" TextTrimming="CharacterEllipsis" VerticalAlignment="Center" Visibility="Collapsed"/>');
one('@filter','<Grid x:Name="Filter" Visibility="Collapsed"/>');
one('@activity','');
one('@actions',command('GameOptions','Opciones del juego','<Grid Width="29" Height="29"><Ellipse Width="26" Height="26" Stroke="#F4F9FF" StrokeThickness="1.5"/><Path Stroke="#F4F9FF" StrokeThickness="1.8" Data="M7,10 H22 M7,14 H22 M7,18 H22"/></Grid>')+command('Filters','Filtro',hint('RS')));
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
 .replaceAll('#69FFDB','#5AF2ED').replaceAll('#57F4DD','#5AF2ED').replaceAll('#7AE7FF','#72BFFF');
if(/@\w|ButtonEx|Playnite\.|StaticResource PlayTime/.test(main))throw Error('Unresolved markers or host references');
write('ClassicHome.xaml','<Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TextElement.FontFamily="Segoe UI" TextElement.FontSize="24" Background="#060B12" ClipToBounds="True"><Grid x:Name="Surface">'+main+'<Grid x:Name="Collection" Visibility="Collapsed"/><Grid x:Name="Details" Visibility="Collapsed"/><Grid x:Name="Store" Visibility="Collapsed"/><Grid x:Name="Music" Visibility="Collapsed"/><Grid x:Name="Tools" Visibility="Collapsed"/></Grid>');
