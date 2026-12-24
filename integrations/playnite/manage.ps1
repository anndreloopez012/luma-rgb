[CmdletBinding()]
param(
 [Parameter(Mandatory=$true)]
 [ValidateSet('Install','Verify','Revert','Trial')] [string]$Action,
 [switch]$KeepNewFilters
)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$trial=$Action -eq 'Trial'
$pn="$env:LOCALAPPDATA\Playnite"
$pd="$env:APPDATA\Playnite"
$archive=Join-Path $env:LOCALAPPDATA 'LumaConsole\Playnite-6'
if($trial){
 $temp=Join-Path $PSScriptRoot ('trial-'+[guid]::NewGuid())
 $archive="$temp\backups"
 $copy="$temp\data"
 [void](New-Item -ItemType Directory "$copy\library" -Force)
 $trialConfig=[ordered]@{
   Theme='Default'
   Columns=4
   HorizontalLayout=$false
   ShowGameTitles=$true
   DarkenUninstalledGamesGrid=$false
   EnableMainBackgroundImage=$false
   MainBackgroundImageDarkAmount=24
   MainBackgroundImageBlurAmount=0
   EnableGameControllerSupport=$false
   GuideButtonFocus=$true
   SmoothScrolling=$false
   ShowClock=$false
   HideMouserCursor=$false
   BackgroundVolume=0.5
   InterfaceVolume=0.5
   MuteInBackground=$false
   SelectedFilterPreset=[guid]::Empty.ToString()
 }
 ConvertTo-Json $trialConfig | Set-Content "$copy\fullscreenConfig.json" -Encoding utf8
 'placeholder' |Set-Content "$copy\library\filterpresets.db" -Encoding ascii
 $pd=$copy
}
$id='LumaDeck_6f62a7ff-f19a-4cb7-89ab-fdd880056721'
$plugin='LumaCollections_cdb8dca7-f890-4950-bcaf-89f29bf52d39'
$theme="$pd\Themes\Fullscreen\$id"
$extension="$pd\Extensions\$plugin"
$sourceTheme="$PSScriptRoot\bundle\$id"
$sourceExtension="$PSScriptRoot\bundle\$plugin"
$cfg="$pd\fullscreenConfig.json"
$db="$pd\library\filterpresets.db"
$stamp="$archive\current.txt"
function Assert-PlayniteClosed {
 if(!$trial -and (Get-Process 'Playnite.DesktopApp','Playnite.FullscreenApp' -ErrorAction SilentlyContinue)){throw 'Cierra Playnite normalmente antes de continuar.'}
}
function Assert-SameFolder ($From,$To) {
 $items=Get-ChildItem -LiteralPath $From -File -Recurse
 if(!$items){throw 'No hay archivos'}
 foreach($f in $items){
  $toFile=Join-Path $To $f.FullName.Substring($From.Length+1)
  if((Get-FileHash -LiteralPath $toFile).Hash -ne (Get-FileHash -LiteralPath $f.FullName).Hash){throw $f.Name}
 }
}
function Assert-Package {
 if(@(Get-Content "$PSScriptRoot\package.sha256").Count -ne 38 -or @(Get-ChildItem -LiteralPath "$PSScriptRoot\bundle" -Recurse -File -Force).Count -ne 38){throw 'Recursos no reconocidos'}
 if(Get-ChildItem -LiteralPath "$PSScriptRoot\bundle" -Recurse -Force | Where-Object LinkType){throw 'Enlace inesperado'}
 foreach($line in Get-Content "$PSScriptRoot\package.sha256"){
   $sha,$file=$line.Split('|')
   if($file -notmatch '^(LumaDeck|LumaCollections)_[0-9a-f-]+\\([A-Za-z]+\\)?[A-Za-z]+\.(yaml|dll|xaml|wav)$'){throw 'Ruta de recurso no válida'}
   if((Get-FileHash -LiteralPath (Join-Path "$PSScriptRoot\bundle" $file)).Hash -ne $sha){throw $file}
 }
}
function Confirm-LumaDeck {
 Assert-SameFolder $sourceTheme $theme
 Assert-SameFolder $sourceExtension $extension
 $c=Get-Content -LiteralPath $cfg -Raw|ConvertFrom-Json
 if($c.Theme -ne $id -or !$c.EnableGameControllerSupport -or !$c.HorizontalLayout){throw 'Playnite no conserva la interfaz Luma Deck.'}
 "Luma Deck · $($c.Columns) columnas · mando operativo en configuración"
 if($trial){return}
 $live=Get-Process 'Playnite.FullscreenApp','Playnite.DesktopApp' -ErrorAction SilentlyContinue
 if($live){
    $logs=Get-Content -LiteralPath "$pd\playnite.log","$pd\extensions.log" -Tail 3600 -ErrorAction SilentlyContinue
    $matchesLuma=@($logs |Where-Object {$_ -match 'Luma Deck 1\.25\.0 \| added=|Luma · Biblioteca clásica'} |Select-Object -Last 2)
    $matchesLuma
    $errorsLuma=@($logs |Where-Object {$_ -match '(?i)\|ERROR.*(LumaDeck|LumaCollections|Luma Deck|Failed to load xaml)'})
    if($errorsLuma.Count){"Avisos de carga en registros recientes: "+$errorsLuma.Count}
    if(!$matchesLuma.Count){"Plugin pendiente de verificación en los registros"}
    $live|Select-Object Name,Id,Responding
 }
}
function Restore-LumaDeck ($folder,$Preserve) {
 Assert-PlayniteClosed
 $prev="$folder\fullscreenConfig.json"
 if(!(Test-Path $prev)){throw 'Copia de seguridad inexistente'}
 $dest=Join-Path $folder ('replaced-'+[guid]::NewGuid())
 [void](New-Item -ItemType Directory -Path $dest)
 Copy-Item -LiteralPath $cfg -Destination $dest
 if(!$Preserve -and (Test-Path "$folder\filterpresets.db")){
    Copy-Item -LiteralPath $db -Destination $dest
    Copy-Item -LiteralPath "$folder\filterpresets.db" -Destination $db -Force
 }
 Copy-Item -LiteralPath $prev -Destination $cfg -Force
 foreach($target in @($theme,$extension)){
    if(Test-Path -LiteralPath $target){
       $full=(Resolve-Path -LiteralPath $target).ProviderPath
       if($full -ne $target -or !$full.StartsWith("$pd\",[StringComparison]::OrdinalIgnoreCase) -or (Get-Item -LiteralPath $full).LinkType){throw $target}
       Move-Item -LiteralPath $target -Destination $dest
    }
 }
 $mark="$pd\ExtensionsData\cdb8dca7-f890-4950-bcaf-89f29bf52d39\started"
 if(Test-Path -LiteralPath $mark){Move-Item -LiteralPath $mark -Destination $dest}
 "Reversión terminada · $dest"
}
if($Action -eq 'Verify'){Confirm-LumaDeck;return}
if($Action -eq 'Revert'){
 $folder=[IO.File]::ReadAllText($stamp).Trim()
 if(!$folder.StartsWith("$archive\",[StringComparison]::OrdinalIgnoreCase) -or (Resolve-Path $folder).ProviderPath -ne $folder){throw 'Ruta de respaldo no válida'}
 Restore-LumaDeck $folder $KeepNewFilters.IsPresent
 return
}
Assert-Package
Assert-PlayniteClosed
if((Test-Path $theme) -or (Test-Path $extension)){throw 'Luma Deck ya existe. Verifica con -Action Verify.'}
if(!(Test-Path $db)){throw 'No se encontró la biblioteca esperada de Playnite.'}
$backup=Join-Path $archive ((Get-Date -Format yyyyMMdd-HHmmss)+'-'+[guid]::NewGuid().ToString('N').Substring(0,6))
[void](New-Item -ItemType Directory $backup -Force)
Copy-Item -LiteralPath $cfg,$db -Destination $backup
[io.file]::WriteAllText($stamp,$backup)
"Backup · $backup"
$content=[IO.File]::ReadAllText($cfg)
$settings=[ordered]@{Theme='"'+$id+'"';Columns='8';HorizontalLayout='true';ShowGameTitles='false';DarkenUninstalledGamesGrid='true';EnableMainBackgroundImage='true';MainBackgroundImageDarkAmount='3.0';MainBackgroundImageBlurAmount='0';EnableGameControllerSupport='true';GuideButtonFocus='false';SmoothScrolling='true';ShowClock='true';HideMouserCursor='false';BackgroundVolume='0.12';InterfaceVolume='0.38';MuteInBackground='true'}
foreach($property in $settings.Keys){
 $pattern='("'+$property+'"\s*:\s*)("[^"]*"|true|false|[\d.]+)'
 if([regex]::Matches($content,$pattern).Count -ne 1){throw $property}
 $replacement=$settings[$property]
 $content=[regex]::Replace($content,$pattern,{param($m) $m.Groups[1].Value+$replacement})
}
if((ConvertFrom-Json -InputObject $content).Theme -ne $id){throw 'Theme ID mismatch'}
try {
 Assert-PlayniteClosed
 foreach($dir in @($theme,$extension)){[void](New-Item -ItemType Directory -Path (Split-Path $dir -Parent) -Force)}
 Copy-Item -LiteralPath $sourceTheme -Destination $theme -Recurse
 Copy-Item -LiteralPath $sourceExtension -Destination $extension -Recurse
 [IO.File]::WriteAllText($cfg,$content,[Text.UTF8Encoding]::new($false))
 Confirm-LumaDeck
} catch {
 Restore-LumaDeck $backup $true
 throw
}
if($trial){
 Restore-LumaDeck $backup $false
 if((Get-FileHash $cfg).Hash -ne (Get-FileHash "$backup\fullscreenConfig.json").Hash -or (Get-FileHash $db).Hash -ne (Get-FileHash "$backup\filterpresets.db").Hash){throw 'Trial failed'}
 'Trial passed'
}
