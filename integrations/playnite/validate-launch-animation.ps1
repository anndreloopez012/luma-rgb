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
