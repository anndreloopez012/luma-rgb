param([string]$Base="$PSScriptRoot\bundle\LumaDeck_6f62a7ff-f19a-4cb7-89ab-fdd880056721")
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$pn="$env:LOCALAPPDATA\Playnite"
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
foreach($lib in 'Playnite.SDK.dll','Playnite.dll','Playnite.FullscreenApp.exe'){
    $assembly=[Reflection.Assembly]::LoadFrom("$pn\$lib")
}
$defaults="$pn\Themes\Fullscreen\Default"
foreach($file in (Get-ChildItem $Base -Filter *.xaml -Recurse)){
    $path=$file.FullName.Substring($Base.Length+1)
    $raw=[IO.File]::ReadAllText($file.FullName)
    $parts=[regex]::Matches([IO.File]::ReadAllText("$defaults\$path"),'x:Name="PART_[^"]+"')|ForEach-Object Value
    foreach($p in $parts){if([regex]::Matches($raw,$p).Count -ne 1){throw $p}}
    try{
      $dict=[Windows.Markup.XamlReader]::Parse($raw);foreach($k in $dict.Keys){$val=$dict[$k];if($val -is [Windows.Style]){$val.Seal()}}
      "OK "+$path+" ("+$dict.Count+" resources)"
    }catch{
       $err=$_.Exception
       while($err){Write-Host $err.Message;$err=$err.InnerException}
       throw
    }
}
