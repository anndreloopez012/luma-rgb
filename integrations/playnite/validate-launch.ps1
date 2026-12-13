# Windows PowerShell 5.1 x86 -STA. Read the built theme, or use -FromSource
# for a clean checkout with Node.js. No window, database or Playnite process.
[CmdletBinding(DefaultParameterSetName='Bundle')]
param(
    [Parameter(ParameterSetName='Bundle')]
    [string]$Base,
    [Parameter(ParameterSetName='Source',Mandatory)]
    [switch]$FromSource,
    [string]$Playnite="$env:LOCALAPPDATA\Playnite"
)
$ErrorActionPreference='Stop'
if([Environment]::Is64BitProcess -or [Threading.Thread]::CurrentThread.GetApartmentState() -ne 'STA'){
    throw 'Run in Windows PowerShell x86 -STA.'
}
$defaults=Join-Path $Playnite 'Themes\Fullscreen\Default'
if($FromSource){
    # Same pure transform as menus.cjs. Do not run generate.cjs or write a bundle.
    $generate="const src=require('fs').readFileSync(process.argv[2],'utf8').replace(/\r/g,'');process.stdout.write(require(process.argv[1])(src));"
    $view=(& node -e $generate "$PSScriptRoot\launch.cjs" "$defaults\Views\GameStatus.xaml" | Out-String).TrimStart([char]0xfeff)
    if($LASTEXITCODE -ne 0){throw 'Failed to generate GameStatus from source'}
    $Base=$defaults
}else{
    if(!$Base){$Base="$PSScriptRoot\bundle\LumaDeck_6f62a7ff-f19a-4cb7-89ab-fdd880056721"}
    $Base=(Resolve-Path -LiteralPath $Base).ProviderPath
    $view=[IO.File]::ReadAllText("$Base\Views\GameStatus.xaml")
}

Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
foreach($lib in 'Playnite.SDK.dll','Playnite.dll','Playnite.FullscreenApp.exe'){
    [void][Reflection.Assembly]::LoadFrom("$Playnite\$lib")
}
$app=[Windows.Application]::new()
$app.Resources.Add('True',$true)
$app.Resources.Add('LOCCloseLabel','Cerrar')
foreach($file in 'Constants.xaml','DefaultControls\Button.xaml'){
    $path=Join-Path $Base $file
    if(!(Test-Path -LiteralPath $path)){ $path=Join-Path $defaults $file }
    $app.Resources.MergedDictionaries.Add([Windows.Markup.XamlReader]::Parse([IO.File]::ReadAllText($path)))
}
$app.Resources.MergedDictionaries.Add([Windows.Markup.XamlReader]::Parse($view))

# Run the real GameStatus.OnApplyTemplate. Skip the application's constructor,
# which connects to the library, services and window. Only seed the command.
$model=[Runtime.Serialization.FormatterServices]::GetUninitializedObject([Playnite.FullscreenApp.ViewModels.FullscreenAppViewModel])
$script:closed=$false
$command=[Playnite.SDK.RelayCommand[object]]::new([Action[object]]{ $script:closed=$true })
$model.GetType().GetProperty('CloseGameStatusCommand').SetValue($model,$command)
$screen=[Playnite.FullscreenApp.Controls.Views.GameStatus]::new($model)
$screen.Style=$app.TryFindResource($screen.GetType())
if(!$screen.ApplyTemplate()){throw 'GameStatus did not apply its template'}
function Get-LaunchPart([string]$Name){
    $element=$screen.Template.FindName($Name,$screen)
    if(!$element){throw "Missing $Name"}
    return $element
}
function Get-LaunchBounds([Windows.FrameworkElement]$Element){
    $box=[Windows.Rect]::new(0,0,$Element.ActualWidth,$Element.ActualHeight)
    $bounds=$Element.TransformToAncestor($screen).TransformBounds($box)
    if($Element.Visibility -ne 'Visible' -or $bounds.Width -le 0 -or $bounds.Height -le 0 -or
       $bounds.Left -lt 0 -or $bounds.Top -lt 0 -or $bounds.Right -gt $screen.ActualWidth -or $bounds.Bottom -gt $screen.ActualHeight){
        throw "Invalid bounds for $($Element.Name) in $($screen.RenderSize): $bounds"
    }
    return $bounds
}
function New-LaunchArt([int]$Width,[int]$Height){
    $shape=[Windows.Media.RectangleGeometry]::new([Windows.Rect]::new(0,0,$Width,$Height))
    return [Windows.Media.DrawingImage]::new([Windows.Media.GeometryDrawing]::new([Windows.Media.Brushes]::Azure,$null,$shape))
}

$root=Get-LaunchPart PART_ViewHost
$status=Get-LaunchPart PART_TextStatus
$cover=Get-LaunchPart PART_ImageCover
$panel=Get-LaunchPart PART_PanelActionButtons
if([Windows.Input.KeyboardNavigation]::GetDirectionalNavigation($root) -ne 'Contained' -or
   [Windows.Input.KeyboardNavigation]::GetTabNavigation($root) -ne 'Cycle'){throw 'Navigation is not contained'}
$button=$panel.Children[0]
if($panel.Children.Count -ne 1 -or !$button.Focusable -or !$button.IsEnabled -or
   $button.Content -ne 'Cerrar' -or $button.Command -ne $command -or
   $button.Style -ne $app.TryFindResource('ButtonGameStatusAction')){throw 'Missing native Close action'}
$landscape=New-LaunchArt 1920 1080
$wide=New-LaunchArt 2520 1080
$poster=New-LaunchArt 550 790
$logo=New-LaunchArt 770 270
$tests=0
foreach($height in 720,1080){
    $width=16*$height/9
    $size=[Windows.Size]::new($width,$height)
    # Keep the same instance. Removing the logo and background after the
    # branded case must restore the next game's own artwork, not stale assets.
    foreach($mode in 'empty','library','branded','defaultCover'){
        $screen.Resources.Remove('LumaLaunchLogo')
        $screen.Resources.Remove('LumaLaunchHero')
        if($mode -eq 'branded'){
            $screen.Resources.Add('LumaLaunchHero',$wide)
            $screen.Resources.Add('LumaLaunchLogo',$logo)
        }
        $hasLibrary=$mode -in 'library','branded'
        $message=if($mode -eq 'library'){'En ejecucion: '+('Prueba de titulo largo ' * 8)}else{"Iniciando juego de prueba ($mode)"}
        $screen.DataContext=[pscustomobject]@{GameStatusText=$message;Game=[pscustomobject]@{
            Library='Steam'
            DisplayBackgroundImageObject=$(if($hasLibrary){$landscape})
            CoverImageObject=$(if($hasLibrary){$poster})
            DefaultCoverImageObject=$(if($mode -eq 'defaultCover'){$poster})
        }}
        $screen.Measure($size)
        $screen.Arrange([Windows.Rect]::new(0,0,$width,$height))
        $screen.UpdateLayout()
        $textBounds=Get-LaunchBounds $status
        $buttonBounds=Get-LaunchBounds $button
        if($status.Text -ne $message -or $textBounds.Right -ge $buttonBounds.Left){throw "$mode status or action overlapped"}
        if($mode -eq 'branded'){
            if((Get-LaunchPart scene).Source -ne $wide -or (Get-LaunchPart mark).Source -ne $logo -or
               (Get-LaunchPart nativeScene).Source){throw 'Custom launch art not selected'}
            $artBounds=Get-LaunchBounds (Get-LaunchPart mark)
        }else{
            if((Get-LaunchPart scene).Source -or (Get-LaunchPart mark).Source){throw 'Stale launch art'}
            if($hasLibrary -ne ((Get-LaunchPart nativeScene).Source -eq $landscape)){throw 'Native background binding'}
            if($mode -ne 'empty'){
                if($cover.Source -ne $poster){throw "$mode missing native cover"}
                $artBounds=Get-LaunchBounds $cover
            }
        }
        if(((Get-LaunchPart mountains).Visibility -eq 'Visible') -ne (!$hasLibrary)){throw "$mode landscape fallback"}
        if(((Get-LaunchPart sleeve).Visibility -eq 'Visible') -ne ($mode -in 'library','defaultCover')){throw "$mode cover fallback"}
        if($mode -ne 'empty' -and $artBounds.Bottom -ge $textBounds.Top){throw "$mode art overlaps status"}
        $tests++
    }
}
$button.Command.Execute($null)
if(!$script:closed -or $app.Windows.Count){throw 'Close command or window isolation failed'}
"PASS GameStatus ($tests layouts, native button and bindings, no windows)"
