'use strict';
// The original Luma detail template belongs to this repo. Only its dock is
// needed. Do not consult installed themes, plugins, playlists or user XAML.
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
const template = '<DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">'+dock+'</DataTemplate>';
fs.writeFileSync(process.argv[2],template,'utf8');
