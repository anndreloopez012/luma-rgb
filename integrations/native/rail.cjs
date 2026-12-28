'use strict';
// Build the classic templates from the same checked-in sources as Luma Deck.
// Node is a build tool only. The application embeds the result as ClassicRail.xaml.
// No installed Playnite theme, SDK, user paths, or library data enter the markup.
const fs = require('fs');
const path = require('path');
const theme = path.resolve(__dirname, '../playnite');
const categories = require('../playnite/categories.cjs');
const cinema = require('../playnite/cinema.cjs');
const source = file => fs.readFileSync(path.join(theme, file), 'utf8');

function galleryTemplate() {
  // Gallery131 binds X to the heart. Keep its original controller prompt
  // and the full width for the title. The wrapper only adds a pointer target.
  const favorite = source('body.xml').match(/<Style x:Key="LumaFavoriteButton118"[\s\S]*?<\/Style>/);
  if (!favorite) throw Error('ClassicRail: missing favorite style');
  const gallery = source('gallery.xml')
    .replace('Grid.RowSpan="3" Visibility="Collapsed"', '')
    .replace('<ContentControl x:Name="LumaAccept131"', [
      '<StackPanel x:Name="NativeDetails" Background="Transparent" Orientation="Horizontal" VerticalAlignment="Center" Cursor="Hand">',
      '<ContentControl x:Name="LumaAccept131"'
    ].join(''))
    .replace(/(<TextBlock Text="Ver ficha"[^>]*\/>)/, '$1</StackPanel>');
  return '<ControlTemplate x:Key="Gallery" TargetType="ContentControl">' +
    '<ControlTemplate.Resources>'+favorite[0]+'</ControlTemplate.Resources>'+gallery+'</ControlTemplate>';
}

function build() {
  const tabs = categories.tabs.split('\n').map(tab => tab.includes('Value="PC (Windows)"')
      ? tab+'\n'+tab.replace('Value="PC (Windows)"','Value="Local"') : tab).join('\n') +
    '<DataTrigger Binding="{Binding Name}" Value="Por instalar"><Setter TargetName="symbol" Property="Data" Value="M10.5,1 H13.5 V12.5 L18,8 L20,10 L12,18 L4,10 L6,8 L10.5,12.5 Z M1,15 H4 V20 H20 V15 H23 V21 Q23,23 21,23 H3 Q1,23 1,21 Z"/></DataTrigger>';
  // Use the same vector outlines as the category bar in game details, even
  // when there is no library plug-in. Only authored tab markup is accepted.
  const marks = new Map();
  for (const [,name,geometry] of tabs.matchAll(/<DataTrigger Binding="\{Binding Name\}" Value="([^"]+)"><Setter TargetName="symbol" Property="Data" Value="([^"]+)"/g))
    marks.set(name,geometry);
  for (const name of ['Steam','Epic','GOG','Xbox','Nintendo Switch','Local'])
    if (!marks.has(name)) throw Error('Missing classic symbol for '+name);
  const symbols = [...marks].map(([name,d]) => '<PathGeometry x:Key="Brand.'+name+'" Figures="'+d+'"/>').join('\n');
  const rail = source('rail.xml').replace('@intl', '').replace('@names', tabs)
    .replace('@fallback', categories.fallback);

  // Minimal WPF hosts for the Playnite generator's two extension points.
  // The cover is provided by the native library and never resolved from XAML.
  const frame = '<ControlTemplate x:Key="Frame" TargetType="ListBoxItem"><ControlTemplate.Resources></ControlTemplate.Resources></ControlTemplate>';
  const paper = '<ControlTemplate x:Key="Paper" TargetType="ContentControl"><Grid>' +
    '<Image x:Name="PART_ImageCover" Source="{Binding CoverImage}" RenderOptions.BitmapScalingMode="Fant" StretchDirection="Both" Stretch="UniformToFill" VerticalAlignment="Center" HorizontalAlignment="Center"/>' +
    '<Border Background="#29081724" x:Name="BorderDarken" Visibility="Collapsed"/><TextBlock Text="{Binding DisplayName}" /></Grid><ControlTemplate.Triggers>' +
    '<MultiDataTrigger><!--native--></MultiDataTrigger></ControlTemplate.Triggers></ControlTemplate>';
  const item = 'DerivedStyles/ListGameItemStyle';
  const tile = 'DerivedStyles/ListGameItemTemplate';
  const templates = {[item]:frame, [tile]:paper};
  const original = process.cwd();
  try {
    // cinema.cards reads badge.xml relative to the generator's directory.
    process.chdir(theme);
    cinema.cards(key=>templates[key], (key,markup)=>{templates[key]=markup;});
  } finally {
    process.chdir(original);
  }
  const cover = templates[tile]
    // The cover and the paper already have their own bounds. Clipping the
    // ribbon again attenuates its one-pixel divider when the shelf scales.
    .replace(/(<Grid x:Name="origin"[^>]*?) ClipToBounds="True"/, '$1')
    .replace('<MultiDataTrigger><!--native--></MultiDataTrigger>', '<DataTrigger Binding="{Binding IsInstalled}" Value="False"><Setter Property="Visibility" Value="Visible" TargetName="BorderDarken"/></DataTrigger>')
    .replace('Visibility="{Settings Fullscreen.ShowGameTitles}"', 'Visibility="Collapsed"')
    // Supplementary tools are visible for reference but cannot be installed.
    .replace('</ControlTemplate.Triggers>', '<DataTrigger Binding="{Binding InformationOnly}" Value="True"><Setter TargetName="download" Property="Visibility" Value="Collapsed"/><Setter TargetName="cup" Property="Visibility" Value="Collapsed"/></DataTrigger></ControlTemplate.Triggers>')
    .replace('Text="—" Tag="{Binding Game,NotifyOnTargetUpdated=True,Mode=OneWay}"', 'Text="{Binding Awards}"')
    // Native cards have one verified source name, with no SDK plugin object.
    .replace(/<DataTrigger Binding="\{Binding Game\.(?:PluginId|Source\.Name)\}"[^>]*>[\s\S]*?<\/DataTrigger>/g, '');
  const result = '<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">' +
    symbols + '<ControlTemplate x:Key="Category" TargetType="CheckBox">'+rail+'</ControlTemplate>\n' +
    templates[item]
      .replace('<Grid Margin="14,23,14,23"', '<Grid x:Name="zoomHost" Margin="14,23,14,23"')
      .replaceAll('Storyboard.TargetName="zoom" Storyboard.TargetProperty="Scale', 'Storyboard.TargetName="zoomHost" Storyboard.TargetProperty="(UIElement.RenderTransform).(ScaleTransform.Scale')
      .replaceAll('ScaleTransform.ScaleX" To=', 'ScaleTransform.ScaleX)" To=')
      .replaceAll('ScaleTransform.ScaleY" To=', 'ScaleTransform.ScaleY)" To=')
      .replace('<Setter Property="Canvas.ZIndex" Value="90"/>','<Setter Property="Canvas.ZIndex" Value="90"/><Setter TargetName="zoomHost" Property="RenderTransform"><Setter.Value><ScaleTransform ScaleX="1.055" ScaleY="1.055"/></Setter.Value></Setter>').replaceAll(' To="1.055"', ' From="1" To="1.055"').replaceAll(' To="1" Duration="0:0:0.16"', ' From="1.055" To="1" Duration="0:0:0.16"')+'\n'+cover+'\n'+galleryTemplate()+'\n</ResourceDictionary>';
  if (/@(?:names|intl|fallback)|\{Settings |\{Binding Game[.,}]|<!--native-->/.test(result) ||
      !['MainBorder','LumaCardAwards','caseMark','specular','emptyCover','pictogram','{Binding Awards}',
        'LumaTiles131','LumaKeys131','NativeDetails','LumaGridFavorite118','ButtonPromptX']
        .every(name=>result.includes(name))) throw Error('ClassicRail: check the shared theme bindings');
  return result;
}
module.exports = build;
if (require.main === module) {
  const data = build();
  if (process.argv[2]) fs.writeFileSync(process.argv[2], data, 'utf8');
  else process.stdout.write(data);
}
