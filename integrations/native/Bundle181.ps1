#requires -Version 7.2
<#
.SYNOPSIS
Build a clean-PC trial ZIP and prepare a separate verified migration tree.
The build manifest is taken only from this invocation of package179. Never
derive expected upgrade hashes from a user download. CheckCurrent reads the
current account's links and configuration and does not run Apply.
#>
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Compiler,[switch]$CheckCurrent,[switch]$PassThru)
$ErrorActionPreference='Stop'
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$revision188=& "$repo\integrations\native\Revision188.ps1"
$verified=@(& "$PSScriptRoot\package179.ps1" -NativeCandidate179 -Compiler $Compiler |
    Where-Object {$_.Path -and $_.Algorithm -eq 'SHA256'})
if($verified.Count -ne 1){throw 'Expected one verified build'}
Set-StrictMode -Version Latest
$exe=Get-Item -LiteralPath $verified[0].Path
$dir=$exe.Directory.FullName
if($exe.Name -cne "Luma-Native-Candidate-$revision188.exe" -or $exe.Directory.Name -notmatch '^[a-f0-9]{12}$' -or
    $exe.Directory.Parent.FullName -ine "$repo\build\candidate-179" -or
    (Get-FileHash -LiteralPath $exe.FullName).Hash -ne $verified[0].Hash){throw 'Unexpected build result'}
$manifest="$($exe.BaseName).manifest.txt"
$trusted=@{}
foreach($line in [IO.File]::ReadAllLines("$dir\$manifest")){
    if($line -notmatch '^([0-9a-f]{64})  (.+)$'){throw 'Malformed inventory'}
    $trusted.Add($Matches[2],$Matches[1])
}
$payload="$dir\Payload"
$export="$dir\Luma-16.0-preview.$revision188"
foreach($tree in $payload,$export){[void](New-Item -Path $tree -ItemType Directory)}
function Copy-Verified181([string]$Relative,[string]$Target){
    $source="$dir\input\$Relative"
    if(!$trusted.ContainsKey($Relative) -or (Get-FileHash -LiteralPath $source).Hash -ne $trusted[$Relative]){throw "Unexpected input $Relative"}
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($Target))
    [IO.File]::Copy($source,$Target)
    if((Get-FileHash -LiteralPath $Target).Hash -ne $trusted[$Relative]){throw "Invalid output $Relative"}
}
# Only fixed paths, independent of installed components or library contents.
$map=@{}
foreach($name in 'Luma.exe SharpDX.dll SharpDX.Direct3D11.dll SharpDX.DXGI.dll NAudio.dll QRCoder.dll Microsoft.Web.WebView2.Core.dll Microsoft.Web.WebView2.Wpf.dll WebView2Loader.dll'.Split(' ')){
    $map[$name]="build\classic\$name"
}
$map['LumaUpdate.exe']='build\LumaUpdate.exe'
$map['Controller\ManbaConsola.exe']='build\classic\ManbaConsola.exe'
foreach($name in 'SDL3.dll','ViGEmClient.dll'){$map["Controller\$name"]="build\Controller\$name"}
foreach($name in 'WebView2.LICENSE.txt','WebView2.NOTICE.txt'){$map["Licencias\$name"]="build\classic\$name"}
foreach($name in 'Stream110.ps1','Stream110Panel.ps1','Saves110.ps1'){$map["Modules\$name"]="installer\$name"}
$expected=@{}
foreach($name in $map.Keys){
    Copy-Verified181 $map[$name] "$payload\$name"
    $expected.Add($name,$trusted[$map[$name]])
}
# Kept with the original compiler output for the maintainer, outside the ZIP.
[IO.File]::WriteAllText("$dir\upgrade-181.json",($expected|ConvertTo-Json))
Copy-Verified181 'LICENSE' "$export\LICENSE"
Copy-Verified181 'build\Luma-Notices.txt' "$export\AVISOS.txt"
[IO.File]::Copy($exe.FullName,"$export\$($exe.Name)")
[IO.File]::Copy("$dir\$manifest","$export\$manifest")
[IO.File]::WriteAllText("$export\LEEME.txt",@"
Luma nativa 16.0 · Prueba $revision188 para Windows x64
Extrae el ZIP antes de iniciar el asistente. Solo para una cuenta de prueba limpia.
Esta compilación de prueba carece de firma de editor. No reemplaza una instalación en uso.
Elige Escritorio o Portátil y los módulos que quieras. La biblioteca viene integrada.
Los módulos opcionales pueden requerir conexión, controladores, cuentas y permisos.
La aplicación no incluye juegos, partidas, credenciales, claves ni datos personales.
Para retirar la prueba usa Aplicaciones instaladas de Windows en la misma cuenta.
Guía y límites de validación
https://github.com/anndreloopez012/luma-rgb/tree/experiment/paridad-clasica-160/integrations/native
"@,[Text.UTF8Encoding]::new($true))
$hashes=@{}
$files=@('LICENSE','AVISOS.txt','LEEME.txt',$manifest,$exe.Name)
$lines=foreach($name in $files){
    $hashes.Add($name,(Get-FileHash -LiteralPath "$export\$name").Hash)
    $hashes[$name]+'  '+$name
}
if($hashes[$exe.Name] -ne $verified[0].Hash){throw 'Unexpected setup digest'}
[IO.File]::WriteAllLines("$export\SHA256.txt",[string[]]$lines)
$hashes.Add('SHA256.txt',(Get-FileHash -LiteralPath "$export\SHA256.txt").Hash)
$zip="$export.zip"
$archive=[IO.Compression.ZipFile]::Open($zip,[IO.Compression.ZipArchiveMode]::Create)
try{
    foreach($file in $hashes.Keys){
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,"$export\$file",$file)
    }
}finally{$archive.Dispose()}
$archive=[IO.Compression.ZipFile]::OpenRead($zip)
try{
    foreach($entry in $archive.Entries){
        $stream=$entry.Open()
        try{
            if(!$hashes.ContainsKey($entry.FullName) -or (Get-FileHash -InputStream $stream).Hash -ne $hashes[$entry.FullName]){throw 'Unexpected ZIP entry'}
        }finally{$stream.Dispose()}
        $hashes.Remove($entry.FullName)
    }
    if($hashes.Count){throw 'Incomplete ZIP file'}
}finally{$archive.Dispose()}
$digest=(Get-FileHash -LiteralPath $zip).Hash
[IO.File]::WriteAllText("$zip.sha256",$digest+'  '+[IO.Path]::GetFileName($zip))
Write-Host "Verified ZIP $zip"
Write-Host "SHA256 $digest"
if($PassThru){$verified[0]}
if($CheckCurrent){
    & "$PSScriptRoot\Cutover181.ps1" -Action Check -Payload $payload -Expected $expected
}
