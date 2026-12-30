'use strict';
// Build the hero, summary and dock from the original Luma template in this repo.
// Do not consult installed themes, plugins, playlists or user XAML.
const fs = require('fs');
let markup;
require('../playnite/detail.cjs')(
  () => '<Grid x:Name="PART_ViewHost"><Grid.ColumnDefinitions></Grid.ColumnDefinitions></Grid>',
  (_, result) => { markup = result; }
);
const begin = markup.indexOf('<Grid Grid.Row="1" Background="#060B12" KeyboardNavigation.DirectionalNavigation="Cycle">');
const end = markup.indexOf('<Border Background="#060B12"/>', begin);
if (begin < 0 || end <= begin) throw Error('GameDetails dock boundary changed');
const dock = markup.slice(begin, end)
  .replace('Grid.Row="1"', '')
  .replaceAll('ButtonEx','Button')
  .replace(' InputHint="{DynamicResource ButtonPromptY}"','')
  .replace('Content="{DynamicResource LOCGameOptions}"','Content="Opciones"')
  .replaceAll('Focusable="True"', 'Focusable="False"')
  .replaceAll('Property="IsKeyboardFocusWithin" Value="True"', 'Property="Tag" Value="Current"')
  .replace(/<DataTrigger Binding="\{Binding Is(?:Running|Installing|Uninstalling|Launching)\}"[^>]*>.*?<\/DataTrigger>/g,'')
  .replace('Text="{Binding DisplayName}"','')
  .replace('<ControlTemplate.Triggers>', '<ControlTemplate.Triggers><DataTrigger Binding="{Binding IsTool}" Value="True"><Setter TargetName="symbol" Property="Text" Value="&#xE946;"/></DataTrigger>');
const count = re => (dock.match(re)||[]).length;
if (count(/<Button x:Name=/g)!==3 || count(/Property="Tag" Value="Current"/g)!==3 ||
    count(/<Grid.ColumnDefinitions>/g)!==2 || count(/ButtonPrompt/g)!==8 ||
    /ButtonEx|InputHint|Playnite|\{Binding (?!IsInstalled|IsTool)/i.test(dock)) throw Error('Unexpected dock dependencies');
// Keep the original row sizes, veils, down-only title scaling, logo box,
// typography and store pill. Replace the legacy host's wallpaper and data
// providers. The native host already owns the wallpaper and the rise clock.
const frame = markup.indexOf('<Grid Height="440" ClipToBounds="True">',end);
const sky = markup.indexOf('<Grid Grid.RowSpan="2" Height="851" VerticalAlignment="Top">',frame);
const poster = markup.indexOf('<Image x:Name="posterWide"',sky);
const bar = markup.indexOf('<DockPanel Margin="88,0" VerticalAlignment="Center" LastChildFill="False">',poster);
const title = markup.indexOf('<Grid Grid.Row="1" Margin="88,4,112,39" x:Name="headline">',bar);
const summary = markup.indexOf('<Grid x:Name="summary"',title);
const markers = [end,frame,sky,poster,bar,title,summary];
if (markers.some((v,i)=>i>0&&v<=markers[i-1])) throw Error('GameDetails header boundary changed');
const heading = markup.slice(bar,title)
  .replace('Source="{Binding LibraryPlugin.LibraryIcon}"','x:Name="storeIcon" Source="{Binding Brand}"')
  .replace('{Binding Source.Name,','{Binding Store,')
  .replace(/<DataTrigger Binding="\{Binding Is(?:Running|Installing|Uninstalling|Launching)\}"[^>]*>.*?<\/DataTrigger>/g,'')
  .replace('</Style.Triggers>','<DataTrigger Binding="{Binding IsTool}" Value="True"><Setter Property="Text" Value="Herramienta"/></DataTrigger><DataTrigger Binding="{Binding IsOfflineConsole}" Value="True"><Setter Property="Text" Value="Sin conexión"/></DataTrigger></Style.Triggers>');
const headline = markup.slice(title,summary)
  .replace('Text="{Binding Game.Genres[0].Name,','x:Name="genre" Text="{Binding Genre,')
  .replace('Text="{Binding ReleaseYear,','x:Name="year" Text="{Binding ReleaseYear,')
  .replace('Source="{DynamicResource LumaLogo}"','')
  .replace(', NotifyOnTargetUpdated=True','');
const hero = markup.slice(frame,sky)+markup.slice(poster,bar).replace('Source="{DynamicResource LumaHero}"','')+
  '<Button x:Name="DetailsBack" Focusable="False" Cursor="Hand" AutomationProperties.AutomationId="DetailsBack" AutomationProperties.Name="Volver a Biblioteca">'+
  '<Button.Template><ControlTemplate TargetType="Button"><Border Background="Transparent"><ContentPresenter/></Border></ControlTemplate></Button.Template>'+
  heading+'</Button>'+headline;
if (['DetailsBack','storeIcon','statusLabel','headline','heart','genre','year','title','logoArt','posterWide'].some(n=>hero.split('x:Name="'+n+'"').length!==2)||
    (hero.match(/<RowDefinition /g)||[]).length!==2||!hero.includes('<RowDefinition Height="106"/>')||
    /ButtonEx|InputHint|FadeImage|Playnite|LibraryPlugin|DynamicResource|StaticResource|\{Binding (?!(?:IsTool|IsOfflineConsole|IsInstalled|Store|Brand|Foreground|DisplayName|Genre|ReleaseYear)[,}])/i.test(hero))
  throw Error('Unexpected GameDetails header dependency');
// The native reader supplies plain text and already formatted fields. Never
// embed the former HTML component, user markup or a store-specific converter.
const stop = markup.indexOf('</ScrollViewer>',summary);
const boundary = markup.lastIndexOf('</StackPanel>',stop);
if (stop<0||boundary<=summary) throw Error('GameDetails summary boundary changed');
const fields = ['vendor','platform','release','publisher','playtime','last','sessions','CriticScore','CommunityScore','UserScore'];
const summaryBody = markup.slice(summary,boundary)
  .replace(/<HtmlTextView x:Name="PART_HtmlDescription"[^>]+\/>/,
    '<TextBlock x:Name="PART_HtmlDescription" FontSize="30" FontFamily="Segoe UI" Foreground="#D3DFEC" TextWrapping="Wrap" LineHeight="41"/>')
  .replace(/(<TextBlock(?: Grid.Column="2")? x:Name="\w+")\s+Text="\{Binding [^"]+\}"/g,'$1')
  .replace(/<StackPanel>\s+<TextBlock Text="Tu actividad"/,'<StackPanel x:Name="activity180"><TextBlock Text="Tu actividad"')
  .replace('Text="{DynamicResource LumaAchievementSummary}"','')
  .replace('Width="{DynamicResource LumaAchievementProgress}"','x:Name="progress180" Width="0"')
  .replace('<Border Margin="0,15,0,3" Height="9"','<Border x:Name="track180" Margin="0,15,0,3" Height="9"');
const required = fields.concat(fields.map(f=>f+'Row'),['PART_HtmlDescription','summary','synopsis','facts','activity180','medalsRow','medals','track180','progress180']);
if (required.some(n=>summaryBody.split('x:Name="'+n+'"').length!==2)||
    /HtmlTextView|Playnite|LibraryPlugin|\{(?:DynamicResource|StaticResource|Binding)/i.test(summaryBody))
  throw Error('Unexpected GameDetails summary dependency');
const template = '<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">'+
  '<DataTemplate x:Key="Hero">'+hero+'</DataTemplate><DataTemplate x:Key="Summary">'+summaryBody+'</DataTemplate>'+
  '<DataTemplate x:Key="Dock">'+dock+'</DataTemplate></ResourceDictionary>';
fs.writeFileSync(process.argv[2],template,'utf8');
