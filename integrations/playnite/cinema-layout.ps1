#requires -Version 7.5
[CmdletBinding()]param([switch]$Apply)
$ErrorActionPreference='Stop'
$path="$env:APPDATA\Playnite\fullscreenConfig.json"
if((Get-Item -LiteralPath $path).LinkType){throw 'Ruta de ajustes no válida.'}
$original=[IO.File]::ReadAllText($path)
$settings=ConvertFrom-Json -InputObject $original -AsHashtable -DateKind String
if($settings.Theme -ne 'LumaDeck_6f62a7ff-f19a-4cb7-89ab-fdd880056721' -or !$settings.HorizontalLayout){throw 'Activa Luma Deck en modo horizontal.'}
$output=$original
$values=@{Columns='8';MainBackgroundImageBlurAmount='0';MainBackgroundImageDarkAmount='3.0'}
foreach($pair in $values.GetEnumerator()){
    $pattern='("'+$pair.Key+'"\s*:\s*)\d+(?:\.\d+)?(?=\s*[,}])'
    if([regex]::Matches($output,$pattern).Count -ne 1){throw $pair.Key}
    $output=[regex]::Replace($output,$pattern,[Text.RegularExpressions.MatchEvaluator]{param($m) $m.Groups[1].Value+$pair.Value})
}
$after=ConvertFrom-Json -InputObject $output -AsHashtable -DateKind String
foreach($pair in $values.GetEnumerator()){if($after[$pair.Key] -ne (ConvertFrom-Json $pair.Value)){throw $pair.Key}}
if(!$Apply -or $original -ceq $output){'OK · Diseño verificado sin escribir ajustes';return}
if(Get-Process Playnite.FullscreenApp,Playnite.DesktopApp -ErrorAction SilentlyContinue){throw 'Cierra Playnite.'}
$dir=Join-Path "$env:LOCALAPPDATA\LumaConsole\Playnite-6" ('cine-'+(Get-Date -Format yyyyMMdd-HHmmss)+'-'+[guid]::NewGuid().ToString('N').Substring(0,6))
[void](New-Item -ItemType Directory -Path $dir)
Copy-Item -LiteralPath $path -Destination "$dir\fullscreenConfig.json"
if([IO.File]::ReadAllText("$dir\fullscreenConfig.json") -cne $original){throw 'La configuración cambió.'}
[IO.File]::WriteAllText("$dir\new.json",$output)
[IO.File]::Replace("$dir\new.json",$path,"$dir\previous.json")
"Copia · $dir"
