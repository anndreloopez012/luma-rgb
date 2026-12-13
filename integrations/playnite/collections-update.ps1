[CmdletBinding()]param([switch]$Trial)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$plugin='LumaCollections_cdb8dca7-f890-4950-bcaf-89f29bf52d39'
$from="$PSScriptRoot\bundle\$plugin"
$dest="$env:APPDATA\Playnite\Extensions\$plugin"
$db="$env:APPDATA\Playnite\library\filterpresets.db"
$archive="$env:LOCALAPPDATA\LumaConsole\Playnite-6"
if($Trial){
    $archive=Join-Path $PSScriptRoot ('trial-order-'+[guid]::NewGuid())
    $dest=Join-Path $archive $plugin
    [void](New-Item -ItemType Directory -Path $archive)
    Copy-Item -LiteralPath $from -Destination $dest -Recurse
    $db=Join-Path $archive 'filterpresets.db'
    'fixture'|Set-Content -LiteralPath $db -Encoding ascii
}
if(!$Trial -and (Get-Process 'Playnite.DesktopApp','Playnite.FullscreenApp' -ErrorAction SilentlyContinue)){throw 'Cierra Playnite antes de actualizar las colecciones.'}
if(!(Test-Path "$dest\extension.yaml") -or (Get-Item -LiteralPath $dest).LinkType -or !(Get-Content "$dest\extension.yaml"|Where-Object {$_ -eq "Id: $plugin"})){throw 'Ruta de complemento no válida'}
$todo=foreach($file in 'LumaCollections.dll','extension.yaml'){
   $item="$dest\$file"
   $src="$from\$file"
   if((Get-Item -LiteralPath $item).LinkType -or (Get-Item -LiteralPath $src).LinkType){throw 'Revisa los enlaces en la ruta de las colecciones'}
   $hash=(Get-FileHash -LiteralPath $src).Hash
   if(!(Get-Content "$PSScriptRoot\package.sha256"|Where-Object {$_ -eq "$hash|$plugin\$file"})){throw "Hash $file"}
   [pscustomobject]@{Item=$item;File=$file;Source=$src;Hash=$hash}
}
$backup=Join-Path $archive ('orden-'+(Get-Date -Format yyyyMMdd-HHmmss)+'-'+[guid]::NewGuid().ToString('N').Substring(0,6))
[void](New-Item -ItemType Directory -Path $backup -Force)
Copy-Item -LiteralPath $db -Destination $backup
foreach($item in $todo){Copy-Item -LiteralPath $item.Item -Destination $backup}
"Backup · $backup"
try{
    foreach($item in $todo){
       Copy-Item -LiteralPath $item.Source -Destination $item.Item -Force
       if((Get-FileHash -LiteralPath $item.Item).Hash -ne $item.Hash){throw $item.File}
    }
}catch{
    foreach($item in $todo){Copy-Item -LiteralPath (Join-Path $backup $item.File) -Destination $item.Item -Force}
    throw
}
"OK Luma Deck · Colecciones · archivos verificados"
