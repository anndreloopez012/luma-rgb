# Build the installer notice only from files restored and verified by the build.
[CmdletBinding()]param([switch]$IncludeWidget)
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
$sections=[ordered]@{
   'Luma Hub · Avisos y componentes'='installer\Avisos.txt'
   'Luma · MIT'='LICENSE'
   'Luma · Privacidad'='docs\PRIVACIDAD.md'
}
if($IncludeWidget){
   $sections['Widget · Avisos']='installer\Avisos-Widget.txt'
   $sections['Microsoft Xbox Game Bar SDK']='.cache\sdk\license.txt'
   $sections['Microsoft UWP · Bibliotecas y entorno de ejecución']='.cache\libs\LICENSE.TXT'
$runtime='.cache\runtime\LICENSE.TXT'
if((Get-FileHash (Join-Path $repo $runtime)).Hash -ne (Get-FileHash (Join-Path $repo '.cache\libs\LICENSE.TXT')).Hash){
    $sections['Microsoft UWP · Entorno de ejecución']=$runtime
}
}
$lines=foreach($key in $sections.Keys){
    $file=Join-Path $repo $sections[$key]
    $source=[IO.File]::ReadAllText($file)
    if($source.Length -lt 500 -or $source.Contains([char]0xFFFD)){throw "Revisa el aviso de $key"}
    $key
    ('─' * 44)
    $source.Trim()
    ''
}
$file=Join-Path $repo 'build\Luma-Notices.txt'
[IO.File]::WriteAllText($file,($lines -join [Environment]::NewLine),[Text.Encoding]::Unicode)
if(([IO.File]::ReadAllText($file)) -cne ($lines -join [Environment]::NewLine)){throw 'No se conservaron los textos originales.'}
