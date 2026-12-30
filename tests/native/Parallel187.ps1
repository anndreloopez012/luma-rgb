#requires -Version 7.2
# Creates a private preview beside the archive, not in the installation or in Git.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('\A[a-f0-9]{12}\z')][string]$Candidate,
    [Parameter(Mandatory)][ValidatePattern('\A[a-f0-9]{64}\z')][string]$ManifestSHA256,
    [Parameter(Mandatory)][string]$File,
    [ValidatePattern('\A[a-zA-Z0-9_-]{1,32}\z')][string]$Label='187',
    [ValidateRange(0,50000)][int]$ExpectedTitles=0
)
$ErrorActionPreference='Stop'
if(!$IsWindows -or ![Environment]::Is64BitProcess){throw 'Windows x64 required.'}
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$build="$repo\build\candidate-179\$Candidate"
$manifest="$build\upgrade-181.json"
function Assert-Plain187([string]$Path){
    $item=Get-Item -LiteralPath $Path -Force
    while($item){
        if($item.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected redirection.'}
        if($item.PSIsContainer){$item=$item.Parent}else{$item=$item.Directory}
    }
}
Assert-Plain187 $manifest
Assert-Plain187 $File
if((Get-FileHash -LiteralPath $manifest).Hash -ine $ManifestSHA256){throw 'Invalid payload manifest.'}
$hashes=Get-Content -LiteralPath $manifest -Raw|ConvertFrom-Json -AsHashtable
$parent=Split-Path (Get-Item -LiteralPath $File).FullName -Parent
if($parent -ine (Split-Path $repo -Parent)){throw 'Place the protected backup beside the working tree.'}
$folder=Join-Path $parent "Luma-Nativa-$Label"
if(Test-Path -LiteralPath $folder){throw 'Choose a new label. Existing copies are preserved.'}
[void](New-Item -ItemType Directory -Path $folder)
$lab=(New-Item -ItemType Directory -Path "$folder\Motor").FullName
Assert-Plain187 $lab
$lines=foreach($name in 'Luma.exe','SharpDX.dll','SharpDX.Direct3D11.dll','SharpDX.DXGI.dll','NAudio.dll','QRCoder.dll',
    'Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.Wpf.dll','WebView2Loader.dll'){
    $copy=if($name -eq 'Luma.exe'){'Motor187.dll'}else{$name}
    Assert-Plain187 "$build\Payload\$name"
    [IO.File]::Copy("$build\Payload\$name","$lab\$copy")
    $hash=(Get-FileHash -LiteralPath "$lab\$copy").Hash
    if($hashes[$name] -ine $hash){throw 'Invalid binary.'}
    '"'+$copy+'|'+$hash+'"'
}
$source='internal static class Expected187 {internal static readonly string[] Files={'+($lines -join ',')+'};}'
Set-Content -LiteralPath "$lab\Expected187.cs" -Value $source -Encoding utf8
$fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc=Join-Path $fx 'csc.exe'
& $csc /nologo /platform:x64 /target:winexe /codepage:65001 "/out:$lab\Luma.Native.exe" "/win32icon:$repo\src\Desktop\Luma.ico" "/win32manifest:$repo\src\Desktop\Luma.manifest" "/r:$fx\WPF\PresentationFramework.dll" "/r:$fx\WPF\PresentationCore.dll" "/r:$fx\WPF\WindowsBase.dll" /r:System.Xaml.dll "$lab\Expected187.cs" "$PSScriptRoot\ParallelLibrary187.cs"
if($LASTEXITCODE){throw 'Cannot build private launcher.'}
& $csc /nologo /platform:x64 /target:exe "/out:$lab\DesktopLab.exe" "$PSScriptRoot\DesktopLab.cs"
if($LASTEXITCODE){throw 'Cannot build private test.'}
$preview="$lab\Preview"
& "$repo\integrations\native\Rescue182.ps1" -Action Extract -File $File -Candidate $Candidate -ManifestSHA256 $ManifestSHA256 -Destination $preview
Assert-Plain187 $preview
Push-Location -LiteralPath $lab
try{
    & .\DesktopLab.exe parallel
    if($LASTEXITCODE){throw 'The preview did not reach a usable window on the private desktop.'}
    $observed=[int](Get-Content -LiteralPath "$lab\observed187.txt" -Raw)
    if($observed -lt 1){throw 'Empty preview.'}
    if($ExpectedTitles -and $observed -ne $ExpectedTitles){throw "Expected $ExpectedTitles cards with no emulator module, got $observed."}
    Write-Host "PASS visible WPF preview, titles=$observed, no Playnite module."
}finally{Pop-Location}
foreach($name in 'Expected187.cs','DesktopLab.exe','observed187.txt','report.log'){
    Assert-Plain187 "$lab\$name"
    Remove-Item -LiteralPath "$lab\$name"
}
$readme=@"
Luma 16.0 · Vista previa independiente de tu biblioteca

Abre «Luma nativa». Las flechas y el mando cambian de juego. A o Intro abre
la ficha, X juega o muestra la instalación. B vuelve. Alt + F4 cierra la
biblioteca cuando no hay una instalación ni una partida pendiente.

Si falta una unidad o un emulador, la ficha muestra «Sin conexión».
Conecta la unidad, abre la ficha y pulsa «Reintentar». El juego solo se
inicia después de que el motor valide sus archivos y elijas «Jugar».

La copia local de biblioteca, historial y perfiles está en Motor\Preview.
Usa la misma cuenta de Windows y conserva la carpeta completa en su sitio.
No publiques esta carpeta. El respaldo cifrado del catálogo está separado.

Esta prueba abre solo la biblioteca. El Hub y las superposiciones del sistema
pertenecen a la versión de bandeja que tengas abierta. Las tiendas, mandos,
módulos y juegos son los de esta PC. Si eliges jugar, instalar o cambiar
energía, los efectos y las partidas son reales. Esta prueba no se registra
en el inicio de sesión ni sustituye el programa instalado.
"@
Set-Content -LiteralPath "$folder\Leer primero.txt" -Value $readme -Encoding utf8BOM
$shell=New-Object -ComObject WScript.Shell
$link=$shell.CreateShortcut("$folder\Luma nativa.lnk")
$link.TargetPath="$lab\Luma.Native.exe"
$link.WorkingDirectory=$lab
$link.IconLocation="$lab\Luma.Native.exe,0"
$link.Description='Luma 16 · Biblioteca nativa de prueba'
$link.Save()
$test=$shell.CreateShortcut("$folder\Luma nativa.lnk")
if($test.TargetPath -ine "$lab\Luma.Native.exe" -or $test.Arguments -or $test.WorkingDirectory -ine $lab){throw 'Incorrect shortcut.'}
Write-Host 'PASS private shortcut, no arguments, outside Startup.'
