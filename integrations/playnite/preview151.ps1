# Render the actual compositor clocks off-screen. Run with -STA after test.ps1.
param([string]$Destination="$PSScriptRoot\..\..\build\review151")
$ErrorActionPreference='Stop'
$folder=New-Item $Destination -ItemType Directory -Force
& "$PSScriptRoot\test\Orbit120Tests.exe" $folder.FullName
if($LASTEXITCODE){throw 'Orbit fixture'}
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
Push-Location $PSScriptRoot
try{$layer=node -e 'process.stdout.write(require("./cosmos.cjs")(true))'}finally{Pop-Location}
if($LASTEXITCODE){throw 'Cannot load panorama'}
$xml='<Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">'+$layer+'</Grid>'
$xml=$xml.Replace('IsActive, RelativeSource={RelativeSource AncestorType={x:Type Window}}','IsEnabled,RelativeSource={RelativeSource Self}').Replace('Source={x:Static SystemParameters.ClientAreaAnimation}','Source=True').Replace('Source={x:Static SystemParameters.HighContrast}','Source=False')
$w=1536;$h=580
$params=[Windows.Interop.HwndSourceParameters]::new('Luma orbital preview',$w,$h)
$params.WindowStyle=[int]::MinValue
$host151=[Windows.Interop.HwndSource]::new($params)
try{
    $view=[Windows.Markup.XamlReader]::Parse($xml)
    $view.Resources['LumaCosmos']=[Windows.Media.Imaging.BitmapImage]::new([uri]"$folder\scene0.png")
    $view.Resources['LumaPlasma151']=[Windows.Media.Imaging.BitmapImage]::new([uri]"$folder\plasma.png")
    $view.Resources['LumaScene120']='0'
    $host151.RootVisual=$view
    $view.Measure([Windows.Size]::new($w,$h))
    $view.Arrange([Windows.Rect]::new(0,0,$w,$h))
    $view.UpdateLayout()
    foreach($index in 1..3){
        $frame=New-Object Windows.Threading.DispatcherFrame
        $timer=New-Object Windows.Threading.DispatcherTimer
        $timer.Interval=[TimeSpan]::FromMilliseconds($(if($index -eq 1){280}else{1800}))
        $timer.Add_Tick({$timer.Stop();$frame.Continue=$false})
        $timer.Start()
        [Windows.Threading.Dispatcher]::PushFrame($frame)
        $image=[Windows.Media.Imaging.RenderTargetBitmap]::new($w,$h,96,96,[Windows.Media.PixelFormats]::Pbgra32)
        $image.Render($view)
        $png=[Windows.Media.Imaging.PngBitmapEncoder]::new()
        $png.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($image))
        $file=[IO.File]::Create("$folder\horizon-$index.png")
        try{$png.Save($file)}finally{$file.Dispose()}
    }
    if((Get-FileHash "$folder\horizon-1.png").Hash -eq (Get-FileHash "$folder\horizon-3.png").Hash){throw 'Frozen scene'}
    Write-Output $folder.FullName
}finally{$host151.Dispose()}
