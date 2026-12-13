# Isolated installer staging tests. Never call deploy.ps1 -Apply or the setup executable.
[CmdletBinding()]
param([string]$OutputDirectory)
if(!$OutputDirectory){$OutputDirectory=Join-Path (Split-Path $PSScriptRoot -Parent) 'build'}
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
$stageScript=Join-Path $repo 'scripts\playnite-package.ps1'
$original=Join-Path $repo 'integrations\playnite'
$root=Join-Path $OutputDirectory ('test-playnite-'+[guid]::NewGuid().ToString('N'))
$source=Join-Path $root 'fixture'
[void](New-Item -ItemType Directory -Path $source -Force)
foreach($name in 'bundle','package.sha256','deploy.ps1','Guia-Playnite.md','Playnite-license.txt'){
    Copy-Item -LiteralPath (Join-Path $original $name) -Destination $source -Recurse
}
$manifest=Join-Path $source 'package.sha256'
$lines=@(Get-Content -LiteralPath $manifest)
function Assert-LumaBundleRejected([string]$CaseName,[string[]]$Rows){
    Set-Content -LiteralPath $manifest -Value $Rows -Encoding Ascii
    $failed=$false
    try{[void](& $stageScript -Source $source -BuildDirectory $root)}
    catch{$failed=$true}
    if(!$failed){throw "Se aceptó un inventario incorrecto en $CaseName"}
}
# An extra local file must never enter an installer, even when it sits under bundle.
Set-Content -LiteralPath "$source\bundle\personal.txt" -Value 'fixture'
$verified=& $stageScript -Source $source -BuildDirectory $root
if(@(Get-ChildItem -LiteralPath $verified -File -Force -Recurse).Count -ne 42 -or
    (Test-Path -LiteralPath "$verified\bundle\personal.txt")){throw 'Extra data in installer stage'}
& "$env:WINDIR\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -NonInteractive -ExecutionPolicy RemoteSigned -File "$verified\deploy.ps1" -Trial
if($LASTEXITCODE){throw 'Deploy trial failed'}
$audio=@(Get-ChildItem -LiteralPath "$verified\bundle" -Filter background.dpcm -File -Recurse)
if($audio.Count -ne 1){throw 'Falta el audio comprimido'}
$bytes=[IO.File]::ReadAllBytes($audio[0].FullName)
$bytes[52]=$bytes[52] -bxor 1
[IO.File]::WriteAllBytes($audio[0].FullName,$bytes)
$saved=$ErrorActionPreference
try{
    $ErrorActionPreference='Continue'
    $failure=& "$env:WINDIR\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -NonInteractive -ExecutionPolicy RemoteSigned -File "$verified\deploy.ps1" -Trial 2>&1
}finally{$ErrorActionPreference=$saved}
if($LASTEXITCODE -ne 1 -or "$failure" -notmatch 'huella'){throw 'Fallo al comprobar audio corrupto'}
$first=$lines[0].Split('|')
$other=$lines[1..($lines.Count-1)]
Assert-LumaBundleRejected 'missing' $other
Assert-LumaBundleRejected 'duplicate' (@($other[0])+$other)
Assert-LumaBundleRejected 'hash' (@(('0'*64)+'|'+$first[1])+$other)
Assert-LumaBundleRejected 'traversal' (@($first[0]+'|..\secret.txt')+$other)
Assert-LumaBundleRejected 'unknown path' (@($first[0]+'|other\extension.yaml')+$other)
'PASS Playnite package - 38 verified resources, user file excluded, lossless audio, deploy trial and 6 rejection cases'
