# Off-screen regression test. Read the generated layout, keeping the actual
# row definitions, visibility bindings, landscape, message and category style.
param([string]$Base="$PSScriptRoot\bundle\LumaDeck_6f62a7ff-f19a-4cb7-89ab-fdd880056721")
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
[xml]$main=[IO.File]::ReadAllText("$Base\Views\Main.xaml")
$hostGrid=$main.SelectSingleNode('//*[@*[local-name()="Name"]="PART_ViewHost"]')
# Playnite-specific host types are not required for layout. Keep the space
# reserved for the top bar and bottom button prompts.
foreach($node in $hostGrid.SelectNodes('.//*[local-name()="FadeImage"]')){
    [void]$node.ParentNode.RemoveChild($node)
}
foreach($node in $hostGrid.SelectNodes('./*[local-name()="Grid" and not(@Grid.RowSpan)]')){
    [void]$hostGrid.RemoveChild($node)
}
$dock=$hostGrid.SelectSingleNode('./*[local-name()="DockPanel"]')
foreach($node in $dock.SelectNodes('./*[local-name()!="Grid"]')){[void]$dock.RemoveChild($node)}
$scene=$dock.SelectSingleNode('.//*[@*[local-name()="Name"]="scene"]')
foreach($node in $scene.SelectNodes('./*[local-name()!="Grid.Style"]')){[void]$scene.RemoveChild($node)}
$xaml=$hostGrid.OuterXml.Replace('ListBoxEx','ListBox').Replace('<FilterPresetSelector ','<ContentControl ')
$root=[Windows.Markup.XamlReader]::Parse($xaml)
$root.Resources['TextBrush']=[Windows.Media.Brushes]::White
$root.Resources['LumaCosmos']=[Windows.Media.Imaging.BitmapImage]::new([uri]"$PSScriptRoot\Cosmos.png")
$root.Resources['LumaSecondary62']=[Windows.Media.BrushConverter]::new().ConvertFrom('#60E6BA')
foreach($button in 'LB','RB'){
    $root.Resources["ButtonPrompt$button"]=[Windows.Markup.XamlReader]::Parse('<DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"><Border BorderBrush="#7ADCEE" BorderThickness="1" CornerRadius="7" Width="44"><TextBlock Text="'+$button+'" HorizontalAlignment="Center" VerticalAlignment="Center" Foreground="#7ADCEE" FontWeight="SemiBold" FontSize="16"/></Border></DataTemplate>')
}
$rail=[IO.File]::ReadAllText("$Base\CustomControls\FilterPresetSelector.xaml")
$styles=[Windows.Markup.XamlReader]::Parse($rail.Replace('CheckBoxEx','CheckBox').Replace('ItemsControlEx','ItemsControl').Replace(' HorizontalLayout="True"','').Replace('FilterPresetSelector','ContentControl'))
$selector=$root.FindName('PART_FilterPresetSelector')
$selector.Style=$styles[[Windows.Controls.ContentControl]]
[void]$selector.ApplyTemplate()
$tabs=$selector.Template.FindName('PART_ItemsFilterPresets',$selector)
foreach($name in 'Recently Played','Favorites','Steam','Epic','GOG','Xbox Game Pass','PC','Nintendo Switch'){
    $tab=New-Object Windows.Controls.CheckBox
    $tab.Style=$styles['ItemFilterQuickPreset']
    $tab.DataContext=[pscustomobject]@{Name=$name}
    $tab.IsChecked=$name -eq 'Favorites'
    [void]$tabs.Items.Add($tab)
}
$list=$root.FindName('PART_ListGameItems')
$empty=$root.FindName('LumaEmptyCollection')
$message=$root.FindName('LumaEmptyMessage')
$hero=$root.FindName('scene')
$root.DataContext=[pscustomobject]@{SelectedGame=[pscustomobject]@{Game=[pscustomobject]@{BackgroundImage=''}}}
function Update-EmptyLayout {
    $root.Measure([Windows.Size]::new($width,$height))
    $root.Arrange([Windows.Rect]::new(0,0,$width,$height))
    [void]$root.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::DataBind)
    $root.UpdateLayout()
}
function Get-BoundsInCollection($element){
    $element.TransformToAncestor($root).TransformBounds([Windows.Rect]::new([Windows.Point]::new(0,0),$element.RenderSize))
}
foreach($mode in 'Nombres','Iconos'){
    $root.Resources['LumaCategoryMode']=$mode
    foreach($size in @(@(1920,1080),@(1280,720),@(1280,800),@(960,720),@(2560,1080))){
        $width,$height=$size
        [void]$list.Items.Add('Game')
        Update-EmptyLayout
        if($empty.Visibility -ne 'Collapsed' -or $hero.Visibility -ne 'Visible'){throw 'Empty state left on populated list'}
        $list.Items.Clear()
        Update-EmptyLayout
        if($empty.Visibility -ne 'Visible' -or $hero.Visibility -eq 'Visible' -or $empty.IsHitTestVisible){throw 'Empty state or input conflict'}
        $bar=Get-BoundsInCollection $selector.Parent
        $covers=Get-BoundsInCollection $list
        $bounds=Get-BoundsInCollection $message
        if($bar.Height -lt 80 -or $bounds.Height -lt 100 -or !$covers.Contains($bounds) -or $bounds.Top -lt $bar.Bottom+16 -or
           $bounds.Bottom -gt $height-$root.RowDefinitions[2].ActualHeight-16 -or [Math]::Abs($bounds.Left+$bounds.Right-$width) -gt 2){
            throw "Bad empty layout $mode $width x $height. Message $bounds, covers $covers, rail $bar"
        }
        if($env:LUMA_RAIL_PREVIEW -eq '1' -and $width -eq 1920){
            $bitmap=[Windows.Media.Imaging.RenderTargetBitmap]::new($width,$height,96,96,[Windows.Media.PixelFormats]::Pbgra32)
            $bitmap.Render($root)
            $encoder=New-Object Windows.Media.Imaging.PngBitmapEncoder
            $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
            $stream=[IO.File]::Create("$PSScriptRoot\test\empty-$mode.png")
            try{$encoder.Save($stream)}finally{$stream.Dispose()}
        }
    }
}
'PASS empty collection / category clearance, return to results, names and icons, five layouts'

# WPF clocks on an invisible test surface. Bind activation to IsEnabled here only,
# so no user window needs to receive focus or change its accessibility settings.
$h=[Windows.Interop.HwndSourceParameters]::new('Orbit test',1280,720)
$h.WindowStyle=[int]::MinValue
$surface=[Windows.Interop.HwndSource]::new($h)
function Settle-Orbit {
    Update-EmptyLayout
    $frame=New-Object Windows.Threading.DispatcherFrame
    $tick=New-Object Windows.Threading.DispatcherTimer
    $tick.Interval=[TimeSpan]::FromMilliseconds(135)
    $tick.Add_Tick({$tick.Stop();$frame.Continue=$false})
    $tick.Start()
    [Windows.Threading.Dispatcher]::PushFrame($frame)
}
try{
    $fixture=$xaml.Replace('IsActive, RelativeSource={RelativeSource AncestorType={x:Type Window}}','IsEnabled,RelativeSource={RelativeSource Self}').Replace('IsActive,RelativeSource={RelativeSource AncestorType={x:Type Window}}','IsEnabled,RelativeSource={RelativeSource Self}')
    $fixture=$fixture.Replace('Source={x:Static SystemParameters.ClientAreaAnimation}','Source=True').Replace('Source={x:Static SystemParameters.HighContrast}','Source=False')
    $art=$root.Resources['LumaCosmos']
    $root=[Windows.Markup.XamlReader]::Parse($fixture)
    $root.Resources['LumaCosmos']=$art
    $root.DataContext=[pscustomobject]@{SelectedGame=[pscustomobject]@{Game=[pscustomobject]@{BackgroundImage=''}}}
    $surface.RootVisual=$root
    $width=1280;$height=720
    Settle-Orbit
    $sky=$root.FindName('LumaHorizon')
    $native=$root.FindName('LumaGamePanorama')
    $particles=$sky.Children[1].Children[0].Child.Children[1].Children
    $ring=$particles[4].Children[0].Children[0].Children[0]
    if(!$sky.IsVisible -or $particles.Count -lt 16 -or !$particles[0].HasAnimatedProperties -or !$ring.RenderTransform.HasAnimatedProperties -or $native.RenderTransform.HasAnimatedProperties){throw 'Expected only orbital motion'}
    $angle=$ring.RenderTransform.Angle
    Settle-Orbit
    if($ring.RenderTransform.Angle -eq $angle){throw 'Accretion material must rotate'}
    $root.Resources['LumaScene120']='1'
    Settle-Orbit
    if($ring.RenderTransform.HasAnimatedProperties){throw 'No plasma in polar view'}
    $root.Resources['LumaScene120']='0'
    Settle-Orbit
    $root.Resources['LumaHero']=$art
    Settle-Orbit
    if($sky.IsVisible -or $particles[0].HasAnimatedProperties -or $ring.RenderTransform.HasAnimatedProperties -or !$native.RenderTransform.HasAnimatedProperties){throw "Expected only game art motion, sky=$($sky.IsVisible), stars=$($particles[0].HasAnimatedProperties), camera=$($native.RenderTransform.HasAnimatedProperties)"}
    $root.IsEnabled=$false
    Settle-Orbit
    if($native.RenderTransform.HasAnimatedProperties){throw 'Inactive game camera'}
    $root.Resources.Remove('LumaHero')
    Settle-Orbit
    if(!$sky.IsVisible -or $particles[0].HasAnimatedProperties){throw 'Inactive panorama'}
    'PASS orbital motion, game takeover, focus suspension and resource removal'
}finally{$surface.Dispose()}
