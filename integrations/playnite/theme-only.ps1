[CmdletBinding()]param([switch]$Trial)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$themeId='LumaDeck_6f62a7ff-f19a-4cb7-89ab-fdd880056721'
$from="$PSScriptRoot\bundle\$themeId"
$dest="$env:APPDATA\Playnite\Themes\Fullscreen\$themeId"
$archive="$env:LOCALAPPDATA\LumaConsole\Playnite-6"
if($Trial){
    $archive=Join-Path $PSScriptRoot ('trial-theme-'+[guid]::NewGuid())
    $dest=Join-Path $archive "$themeId"
    [void](New-Item -ItemType Directory -Path $archive)
    Copy-Item -LiteralPath $from -Destination $dest -Recurse
}
if(!$Trial -and (Get-Process 'Playnite.DesktopApp','Playnite.FullscreenApp' -ErrorAction SilentlyContinue)){throw 'Cierra Playnite antes de actualizar el tema.'}
if(!(Test-Path "$dest\theme.yaml") -or (Get-Item -LiteralPath $dest).LinkType -or !(Get-Content "$dest\theme.yaml"|Where-Object {$_ -eq "Id: $themeId"})){throw 'Ruta del tema no válida'}
$todo=foreach($line in Get-Content "$PSScriptRoot\package.sha256"){
    $sha,$path=$line.Split('|')
    if(!$path.StartsWith("$themeId\")){continue}
    $relative=$path.Substring($themeId.Length+1)
    if($relative -notmatch '^([A-Za-z]+\\)?([A-Za-z]+\.xaml|theme\.yaml|(?:navigation|activation|background)\.wav)$'){throw 'Ruta de recurso no válida'}
    if((Get-FileHash -LiteralPath "$from\$relative").Hash -ne $sha){throw $relative}
    $target=Join-Path $dest $relative
    if((Test-Path $target) -and (Get-Item -LiteralPath $target).LinkType){throw $target}
    if((Test-Path (Split-Path $target -Parent)) -and (Get-Item -LiteralPath (Split-Path $target -Parent)).LinkType){throw $target}
    [pscustomobject]@{Relative=$relative;Hash=$sha;Target=$target;Original=(Test-Path $target)}
}
if(@($todo).Count -lt 12){throw 'Faltan recursos del tema'}
$backup=Join-Path $archive ('tema-'+(Get-Date -Format yyyyMMdd-HHmmss)+'-'+[guid]::NewGuid().ToString('N').Substring(0,6))
[void](New-Item -ItemType Directory -Path $backup -Force)
Copy-Item -LiteralPath $dest -Destination $backup -Recurse
"Backup · $backup"
try {
  foreach($item in $todo) {
    [void](New-Item -ItemType Directory -Path (Split-Path $item.Target -Parent) -Force)
    Copy-Item -LiteralPath (Join-Path $from $item.Relative) -Destination $item.Target -Force
    if((Get-FileHash -LiteralPath $item.Target).Hash -ne $item.Hash){throw $item.Relative}
  }
} catch {
  foreach($item in $todo) {
    if($item.Original){
      Copy-Item -LiteralPath "$backup\$themeId\$($item.Relative)" -Destination $item.Target -Force
    }elseif((Test-Path $item.Target) -and (Get-FileHash -LiteralPath $item.Target).Hash -eq $item.Hash){
      Move-Item -LiteralPath $item.Target -Destination "$backup\new-$([IO.Path]::GetFileName($item.Target))"
    }
  }
  throw
}
"OK · $($todo.Count) recursos del tema"
