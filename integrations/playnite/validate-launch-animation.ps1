# Exercise the actual WPF visibility triggers. Run in Windows PowerShell x86 -STA.
[CmdletBinding(DefaultParameterSetName='Bundle')]
param(
    [Parameter(ParameterSetName='Bundle')][string]$Base,
    [Parameter(ParameterSetName='Source',Mandatory)][switch]$FromSource,
    [string]$Playnite="$env:LOCALAPPDATA\Playnite"
)
$ErrorActionPreference='Stop'
# Reuse the isolated application, model, generated XAML and layout checks.
. "$PSScriptRoot\validate-launch.ps1" @PSBoundParameters

# No WS_VISIBLE, keyboard focus or Playnite window. A real presentation source
# makes IsVisible true *before* ApplyTemplate, as on a cold game launch.
$parameters=[Windows.Interop.HwndSourceParameters]::new('Luma regression',1280,720)
$parameters.WindowStyle=[int]::MinValue # WS_POPUP only
$source=[Windows.Interop.HwndSource]::new($parameters)
try {
    $container=[Windows.Controls.Grid]::new()
    $source.RootVisual=$container
    if(!$container.IsVisible){throw 'No presentation source for WPF visibility triggers'}

    if(!$FromSource){
        $cards=[Windows.Markup.XamlReader]::Parse([IO.File]::ReadAllText("$Base\DerivedStyles\ListGameItemStyle.xaml"))
        foreach($selected in $true,$false){
            $card=[Windows.Controls.ListBoxItem]::new()
            $card.Style=$cards['ListGameItemStyle']
            $card.IsSelected=$selected
            [void]$container.Children.Add($card)
            [void]$card.ApplyTemplate()
            $card.IsSelected=$true
            $ring=$card.Template.FindName('MainBorder',$card)
            if(!$ring.IsVisible){throw 'Card selection did not start'}
            $card.IsSelected=$false
            if($ring.IsVisible){throw 'Card selection did not stop'}
            $container.Children.Clear()
        }
        'PASS Game card (selected before and after ApplyTemplate)'
    }

    if(!$FromSource){
        $baseStyle=[IO.File]::ReadAllText("$Base\DerivedStyles\ListGameItemStyle.xaml")
        $baseArt=[IO.File]::ReadAllText("$Base\DerivedStyles\ListGameItemTemplate.xaml")
        $baseArt=$baseArt.Replace('GameListItem','ContentControl').Replace('{Settings Fullscreen.ShowGameTitles}','Collapsed').Replace('{Settings CoverArtStretch}','UniformToFill').Replace('{Settings Fullscreen.DarkenUninstalledGamesGrid}','{Binding Darken}')
        $detail=[IO.File]::ReadAllText("$Base\Views\GameDetails.xaml")
        $dock=[regex]::Match($detail,'(?s)<Grid x:Name="dockSleeve".*?</Grid>').Value
        $light=[regex]::Match($detail,'(?s)<MultiDataTrigger>(?:(?!</MultiDataTrigger>).)*?TargetName="coverLight".*?</MultiDataTrigger>').Value
        if(!$dock -or !$light){throw 'Detail sleeve missing'}
        $app.Resources.Add('MotionOn',$true)
        $app.Resources.Add('MotionOff',$false)
        foreach($mode in 'On','Off','Contrast'){
            $access=if($mode -eq 'Off'){'MotionOff'}else{'MotionOn'}
            $contrast=if($mode -eq 'Contrast'){'MotionOn'}else{'MotionOff'}
            $colors=$baseStyle.Replace('{x:Static SystemParameters.ClientAreaAnimation}',"{StaticResource $access}").Replace('{x:Static SystemParameters.HighContrast}',"{StaticResource $contrast}")
            $coverStyle=$baseArt.Replace('{x:Static SystemParameters.ClientAreaAnimation}',"{StaticResource $access}").Replace('{x:Static SystemParameters.HighContrast}',"{StaticResource $contrast}")
            $listStyle=[Windows.Markup.XamlReader]::Parse($colors)['ListGameItemStyle']
            $artStyle=[Windows.Markup.XamlReader]::Parse($coverStyle)['ListGameItemTemplate']
            foreach($size in @(@(234,317),@(224,281))){
                $card=[Windows.Controls.ListBoxItem]::new()
                $card.Style=$listStyle
                $card.Width=$size[0];$card.Height=$size[1]
                $art=[Windows.Controls.ContentControl]::new()
                $art.Style=$artStyle
                $card.Content=$art
                $card.DataContext=[pscustomobject]@{Library='Steam';Game=[pscustomobject]@{PluginId=[guid]::Empty};IsInstalled=$true;Favorite=$true;CoverImage='test';DisplayName='Preview'}
                $card.IsSelected=$size[0] -eq 234
                [void]$container.Children.Add($card)
                [void]$card.ApplyTemplate()
                [void]$art.ApplyTemplate()
                $card.IsSelected=$true
                $container.Measure([Windows.Size]::new(1280,720))
                $container.Arrange([Windows.Rect]::new(0,0,1280,720))
                $container.UpdateLayout()
                [void]$container.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::DataBind)
                $container.UpdateLayout()
                $sweep=$art.Template.FindName('coverLight',$art)
                $beam=$art.Template.FindName('specular',$art)
                $frame=$card.Template.FindName('MainBorder',$card)
                $zoom=$card.Template.FindName('zoom',$card)
                if(!$frame.IsVisible -or !$sweep -or !$beam){throw 'Artwork did not load'}
                $hasMotion=$mode -eq 'On'
                if($hasMotion -ne $sweep.IsVisible -or $hasMotion -ne $zoom.HasAnimatedProperties){throw 'Motion setting did not apply'}
                if($hasMotion){
                    $begin=($art.Template.Triggers|Where-Object {$_.EnterActions.Count -and $_.EnterActions[0].Name -eq 'lightPass'}).EnterActions[0]
                    $begin.Storyboard.SeekAlignedToLastTick($art,[TimeSpan]::FromMilliseconds(425),'BeginTime')
                    $ribbon=$art.Template.FindName('origin',$art)
                    if($sweep.TranslatePoint([Windows.Point]::new(0,0),$art).Y -lt $ribbon.ActualHeight-.01){throw 'Light obscures source ribbon'}
                    if($sweep.Opacity -lt .15 -or $beam.RenderTransform.X -lt -190){throw 'Cover sweep failed to start'}
                    $begin.Storyboard.SeekAlignedToLastTick($art,[TimeSpan]::FromMilliseconds(910),'BeginTime')
                    if($sweep.Opacity -ne 0){throw 'Cover did not return to still art'}
                }
                $card.IsSelected=$false
                if($sweep.IsVisible -or $frame.IsVisible){throw 'Focus did not clear'}
                $container.Children.Clear()
            }
            $markup='<ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="Control">'+$dock+'<ControlTemplate.Triggers>'+$light+'</ControlTemplate.Triggers></ControlTemplate>'
            $markup=$markup.Replace('{x:Static SystemParameters.ClientAreaAnimation}',"{StaticResource $access}").Replace('{x:Static SystemParameters.HighContrast}',"{StaticResource $contrast}")
            $preview=[Windows.Controls.Control]::new()
            $preview.Template=[Windows.Markup.XamlReader]::Parse($markup)
            [void]$container.Children.Add($preview)
            [void]$preview.ApplyTemplate()
            $container.UpdateLayout()
            $sweep=$preview.Template.FindName('coverLight',$preview)
            if($sweep.IsVisible -ne $hasMotion){throw 'Detail motion setting ignored'}
            $preview.Template.FindName('dockSleeve',$preview).Visibility='Collapsed'
            if($sweep.IsVisible){throw 'Hidden sleeve still animating'}
            $container.Children.Clear()
            "PASS artwork focus, gallery, shelf and detail, motion=$mode"
        }
    }
    # Keep the host's native branch intact. Also exercise the opposite setting
    # without modifying the Windows accessibility preference.
    $native=[Windows.SystemParameters]::ClientAreaAnimation
    $app.Resources.Add('TestMotion',(!$native))
    foreach($motion in $native,(!$native)){
        $style=$screen.Style
        if($motion -ne $native){
            $fixture=$view.Replace('{x:Static SystemParameters.ClientAreaAnimation}','{StaticResource TestMotion}')
            $style=([Windows.Markup.XamlReader]::Parse($fixture))[$screen.GetType()]
        }
        $next=[Playnite.FullscreenApp.Controls.Views.GameStatus]::new($model)
        $next.Style=$style
        [void]$container.Children.Add($next)
        if(!$next.IsVisible){throw 'GameStatus did not enter the live visual tree'}
        [void]$next.ApplyTemplate()
        foreach($phase in 'Iniciando','En ejecucion','Cerrando'){
            $next.DataContext=[pscustomobject]@{GameStatusText=$phase;Game=$screen.DataContext.Game}
            $container.Measure([Windows.Size]::new(1280,720))
            $container.Arrange([Windows.Rect]::new(0,0,1280,720))
            $container.UpdateLayout()
            if($next.Template.FindName('PART_TextStatus',$next).Text -ne $phase){throw "Stale status in $phase"}
            if($phase -eq 'Iniciando'){
                $signal=$next.Template.FindName('signal',$next)
                if(!$signal -or $motion -ne $signal.HasAnimatedProperties){throw "Unexpected GameStatus animation (motion=$motion)"}
            }
        }
        $next.Visibility='Collapsed'
        $next.Visibility='Visible'
        $container.UpdateLayout()
        if(!$next.IsVisible -or $app.Windows.Count){throw 'Unexpected GameStatus re-entry or Playnite window'}
        $container.Children.Clear()
        "PASS GameStatus (attached before ApplyTemplate, launch, running, closing, re-entry, motion=$motion)"
    }
} finally {
    $source.Dispose()
}
