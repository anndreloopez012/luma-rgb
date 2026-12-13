# Dot-sourced from validate-seal.ps1 after sealing the native Playnite styles.
# Off-screen tests replace only the host types. The same triggers, bindings,
# sizes and resource changes drive all of the actual template instances.
$cardText=[IO.File]::ReadAllText("$basePath\DerivedStyles\ListGameItemTemplate.xaml")
$cardText=$cardText.Replace('GameListItem','ContentControl').Replace('{Settings Fullscreen.ShowGameTitles}','Collapsed').Replace('{Settings CoverArtStretch}','UniformToFill').Replace('{Settings Fullscreen.DarkenUninstalledGamesGrid}','{Binding Darken}')
$cardDict=[Windows.Markup.XamlReader]::Parse($cardText)
$railText=[IO.File]::ReadAllText("$basePath\CustomControls\FilterPresetSelector.xaml")
$railText=$railText.Replace('CheckBoxEx','CheckBox').Replace('ItemsControlEx','ItemsControl').Replace(' HorizontalLayout="True"','').Replace('FilterPresetSelector','ContentControl')
$railDict=[Windows.Markup.XamlReader]::Parse($railText)
$railStyle=$railDict['ItemFilterQuickPreset']
$root=New-Object Windows.Controls.StackPanel
$root.Background=[Windows.Media.BrushConverter]::new().ConvertFrom('#0B1723')
$root.Resources['LumaCategoryMode']='Nombres'
$root.Resources['TextBrush']=[Windows.Media.Brushes]::White
$hostControl=New-Object Windows.Controls.ContentControl
$hostControl.Style=$railDict[[Windows.Controls.ContentControl]]
[void]$root.Children.Add($hostControl)
[void]$hostControl.ApplyTemplate()
$presets=$hostControl.Template.FindName('PART_ItemsFilterPresets',$hostControl)
$example=@('Installed','Recently Played','Favorites','Steam','Epic','GOG','Xbox Game Pass','PC','Nintendo Switch','PlayStation 2')
$boxes=foreach($name in $example) {
    $chip=New-Object Windows.Controls.CheckBox
    $chip.Style=$railStyle
    $chip.DataContext=[pscustomobject]@{Name=$name}
    $chip.IsChecked=$name -eq 'Steam'
    [void]$presets.Items.Add($chip)
    $chip
}
$row=New-Object Windows.Controls.StackPanel
$row.Orientation='Horizontal'
$row.HorizontalAlignment='Center'
[void]$root.Children.Add($row)
$cases=@(
    @('Steam','STEAM','195789'),@('Epic Games','EPIC GAMES','282B35'),
    @('GOG','GOG','6A349A'),@('Xbox Game Pass','XBOX','107C10'),
    @('','Local','35475F'),@('Mi tienda','Mi tienda','35475F'),
    @('Origen personalizado','STEAM','195789','cb91dfc9-b977-43bf-8e70-55f46e410fab')
)
foreach($testCase in $cases){
    $hostTile=New-Object Windows.Controls.ContentControl
    $hostTile.Style=$cardDict['ListGameItemTemplate']
    $hostTile.Width=168;$hostTile.Height=255;$hostTile.Margin=[Windows.Thickness]::new(8)
    $data=[pscustomobject]@{PluginId=if($testCase[3]){[guid]$testCase[3]}else{[guid]::Empty}}
    $hostTile.DataContext=[pscustomobject]@{Library=$testCase[0];Game=$data;IsInstalled=$false;Favorite=$true;CoverImage=$null;DisplayName='Vista previa'}
    [void]$row.Children.Add($hostTile)
}
$settings=$app.TryFindResource('SettingsMenuHeaderTemplate').LoadContent()
$settings.Width=490
$settings.Resources['LOCSettingsLabel']='Configuraci'+[char]0xf3+'n'
[void]$root.Children.Add($settings)
$categoryButton=$settings.FindName('LumaCategorySwitch')
if(!$categoryButton){throw 'Category button missing'}
function Update-CategoryPreview([double]$width){
    $root.Measure([Windows.Size]::new($width,500))
    $root.Arrange([Windows.Rect]::new(0,0,$width,500))
    $root.UpdateLayout()
    [void]$root.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::DataBind)
    $root.UpdateLayout()
}
foreach($mode in 'Nombres','Iconos','Nombres'){
    $root.Resources['LumaCategoryMode']=$mode
    Update-CategoryPreview 1410
    $first=$boxes[0].TranslatePoint([Windows.Point]::new(0,0),$root).X
    $last=$boxes[-1].TranslatePoint([Windows.Point]::new($boxes[-1].ActualWidth,0),$root).X
    if([Math]::Abs(1410-$first-$last) -gt 2){throw "Uncentered category rail $mode $first $last"}
    foreach($chip in $boxes){
        $icon=$chip.Template.FindName('pictogram',$chip)
        $label=$chip.Template.FindName('label',$chip)
        if(($icon.Visibility -eq 'Visible') -ne ($mode -eq 'Iconos') -or $icon.Visibility -eq $label.Visibility){throw "Bad rail switch $mode"}
        if($mode -eq 'Iconos' -and $chip.ActualWidth -ne 80){throw "Bad icon width $($chip.ActualWidth)"}
    }
    if($categoryButton.Tag -ne $mode -or $categoryButton.ActualHeight -lt 40){throw "Settings lost mode $mode"}
    for($index=0;$index -lt $row.Children.Count;$index++){
        $tile=$row.Children[$index]
        $title=$tile.Template.FindName('caseLabel',$tile)
        $strip=$tile.Template.FindName('origin',$tile)
        $expected=$cases[$index]
        if(!$strip -or $strip.ActualHeight -lt 24 -or $title.Text -cne $expected[1] -or $strip.Background.ToString() -ne ('#FF'+$expected[2])){
            throw "Invalid strip $index label=$($title.Text) color=$($strip.Background) height=$($strip.ActualHeight)"
        }
    }
    if($env:LUMA_RAIL_PREVIEW -eq '1'){
        $bitmap=New-Object Windows.Media.Imaging.RenderTargetBitmap 1410,500,96,96,([Windows.Media.PixelFormats]::Pbgra32)
        $bitmap.Render($root)
        $encoder=New-Object Windows.Media.Imaging.PngBitmapEncoder
        $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
        $stream=[IO.File]::Create("$PSScriptRoot\test\rail-$mode.png")
        try{$encoder.Save($stream)}finally{$stream.Dispose()}
    }
}
# Reusing the same item with a new DataContext must clear every brand setter.
$recycled=$row.Children[0]
foreach($name in 'Xbox','Steam',''){
    $recycled.DataContext=[pscustomobject]@{Library=$name;Game=$null;DisplayName='Demo';CoverImage=$null}
    Update-CategoryPreview 1410
    $expected=if($name){$name.ToUpperInvariant()}else{'Local'}
    if($recycled.Template.FindName('caseLabel',$recycled).Text -cne $expected){throw "Recycled tile $name"}
}
# Names can exceed a viewport. Preserve the native scroll owner and exercise
# BringIntoView on the last and first item after changing the style.
$root.Resources['LumaCategoryMode']='Nombres'
Update-CategoryPreview 690
$boxes[-1].BringIntoView()
Update-CategoryPreview 690
$end=$boxes[-1].TranslatePoint([Windows.Point]::new($boxes[-1].ActualWidth,0),$root).X
if($end -gt 691 -or $end -lt 560){throw "Last category outside scroll viewport $end"}
$boxes[0].BringIntoView()
Update-CategoryPreview 690
if([Math]::Abs($boxes[0].TranslatePoint([Windows.Point]::new(0,0),$root).X) -gt 1){throw 'First category outside scroll viewport'}
"PASS centered rail / live display changes / settings and $($cases.Length) source ribbons"
