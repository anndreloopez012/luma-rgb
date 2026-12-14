# Only a configuration request enters the desktop shell. Background jobs keep
# their existing contracts. A standalone script bundle has no desktop host.
param([ValidateSet('--streaming','--emuladores','--partidas','--luz-consola')][string]$Page,[string]$Game)
$root=Split-Path -Parent $PSScriptRoot
$exe=Join-Path $root 'Luma.exe'
if(!(Test-Path -LiteralPath $exe -PathType Leaf)){return $false}
$binary=Get-Item -LiteralPath $exe
if($binary.VersionInfo.FileMajorPart -lt 11 -or ($binary.VersionInfo.FileMajorPart -eq 11 -and $binary.VersionInfo.FileMinorPart -lt 6)){return $false}
$arguments=@($Page)
$parsed=[guid]::Empty
if($Page -eq '--partidas' -and [guid]::TryParseExact($Game,'D',[ref]$parsed)){$arguments+=$parsed.ToString('D')}
Start-Process -FilePath $exe -ArgumentList $arguments -WorkingDirectory $root -WindowStyle Hidden -ErrorAction Stop
return $true
