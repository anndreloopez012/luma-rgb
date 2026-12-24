#requires -Version 7.0
# Assemble exactly one installer and the public guides, never a recursive copy of build/.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('Trial','Signed')][string]$Channel,
    [string]$ExpectedSha256
)
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
$exe='Luma-Bundle-156.exe'
$trial=$Channel -eq 'Trial'
$from=if($trial){"$repo\build"}else{"$repo\build\signed"}
$source=Get-Item -LiteralPath "$from\$exe"
if($source.Attributes -band [IO.FileAttributes]::ReparsePoint){throw "El instalador tiene que ser un archivo local."}
$hash=(Get-FileHash -LiteralPath $source.FullName).Hash
if($ExpectedSha256 -and $hash -ne $ExpectedSha256){throw "Huella de la compilación inesperada."}
$sig=Get-AuthenticodeSignature -LiteralPath $source.FullName
if($trial -and $sig.Status -ne 'NotSigned'){throw 'Se esperaba una candidata sin firma.'}
if(!$trial -and (!$ExpectedSha256 -or $sig.Status -ne 'Valid' -or !$sig.TimeStamperCertificate)){throw 'La entrega firmada requiere huella aprobada, firma y sello de tiempo.'}
$info=$source.VersionInfo
if($info.ProductName.Trim() -ne 'Luma Hub' -or $info.ProductVersion.Trim() -notmatch '^15\.6(?:\.0){0,2}$' -or $info.CompanyName.Trim() -ne 'Luma RGB'){throw 'Identidad inesperada del instalador.'}
foreach($binary in 'Luma.exe','LumaUpdate.exe'){
    $item=Get-Item -LiteralPath "$from\$binary"
    if($item.VersionInfo.FileVersion -ne '15.6.0.0'){throw "Versión inesperada de $binary"}
    if(!$trial){
        $auth=Get-AuthenticodeSignature -LiteralPath $item.FullName
        if($auth.Status -ne 'Valid' -or !$auth.TimeStamperCertificate -or $auth.SignerCertificate.Thumbprint -ne $sig.SignerCertificate.Thumbprint){throw "Firma inesperada de $binary"}
    }
}
$files=[ordered]@{
    'Guias/Biblioteca nativa y energia.md'='docs/BIBLIOTECA-NATIVA.md'
    'Guias/Mandos.md'='docs/MANDO-64.md'
    'Guias/Deck movil.md'='docs/HUB-152.md'
    'Guias/Escenas.md'='docs/GALERIA-152.md'
    'Guias/Streaming.md'='docs/STREAM-110.md'
    'Guias/Emuladores.md'='docs/EMULADORES-110.md'
    'Guias/Primeros pasos.txt'='docs/Guia-Luma.txt'
    'Guias/Guia-Playnite.md'='integrations/playnite/Guia-Playnite.md'
    'Guias/Colecciones.md'='integrations/playnite/Colecciones-145.md'
    'Guias/Reanudar.md'='integrations/playnite/Reanudar-145.md'
    'Guias/Centro de juegos.md'='docs/CENTRO-145.md'
    'Guias/Mando en Game Bar.md'='docs/GAMEBAR-133.md'
    'Guias/Widget.md'='docs/WIDGET-129.md'
    'Guias/Recuperacion.md'='docs/RECUPERACION-119.md'
    'Licencias/Privacidad.md'='docs/PRIVACIDAD.md'
    'Licencias/Terceros.md'='docs/TERCEROS.md'
    'Licencias/Playnite.txt'='integrations/playnite/Playnite-license.txt'
    'LICENSE.txt'='LICENSE'
}
$label=if($trial){'Prueba sin firma de editor. El widget de prueba necesita un equipo de desarrollo ya habilitado.'}else{'Compilación firmada. La disponibilidad de Game Bar depende del paquete y de su publicación.'}
$readme=@"
LUMA 15.6   /   DECK 1.26.1   /   WINDOWS x64
$label

1. Extrae el ZIP completo. Revisa las guías, los avisos y la huella publicada por el editor.
2. Cierra los juegos y Playnite. Si ya tienes Luma, guarda tus perfiles en Mantenimiento.
3. Ejecuta $exe. Elige Escritorio o PC de mano y selecciona los módulos.
4. Los componentes opcionales pueden necesitar Internet, la autorización de Windows
   o una cuenta propia. Mantén las protecciones del equipo activadas.
5. Pulsa Ctrl + K para abrir Descargas, Momentos, Modo noche o Diagnóstico.
   Si el panel no abre, busca Luma · Modo seguro en el menú Inicio.
6. Toca la casa para ajustes rápidos. Pulsa casa + LB para el menú de juego.
   Usa LB y RB para cambiar de lado y B para volver. Win + G conserva Game Bar.
7. Para probar la biblioteca propia abre Luma · Biblioteca nativa desde Inicio.
   Consulta la guía de biblioteca y energía para ver qué funciones incluye la prueba.

SHA-256 de $exe
$hash

https://github.com/anndreloopez012/luma-rgb
"@
$dir=New-Item -Path "$repo\build\Entrega150-$([guid]::NewGuid().ToString('N'))" -ItemType Directory
$file=Join-Path $dir.FullName 'Luma-Hub-15.6-Windows.zip'
$zip=[IO.Compression.ZipFile]::Open($file,'Create')
try{
    [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$source.FullName,$exe,'NoCompression')
    foreach($key in $files.Keys){
        $path=Join-Path $repo $files[$key]
        if((Get-Item -LiteralPath $path).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Guía enlazada.'}
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$path,$key)
    }
    $writer=[IO.StreamWriter]::new($zip.CreateEntry('LEEME.txt').Open(),[Text.Encoding]::UTF8)
    try{$writer.WriteLine($readme)}finally{$writer.Dispose()}
}finally{$zip.Dispose()}
$zip=[IO.Compression.ZipFile]::OpenRead($file)
try{
    if($zip.Entries.Count -ne $files.Count+2){throw 'Contenido inesperado en el ZIP.'}
    $inputStream=$zip.GetEntry($exe).Open()
    try{if((Get-FileHash -InputStream $inputStream).Hash -cne $hash){throw 'El instalador no coincide.'}}
    finally{$inputStream.Dispose()}
}finally{$zip.Dispose()}
& pwsh -NoProfile -File "$repo\tests\PrivateContent113.ps1" -MediaPath $file
if($LASTEXITCODE){throw 'Revisa el ZIP. No distribuir.'}
$zipHash=(Get-FileHash -LiteralPath $file).Hash
[IO.File]::WriteAllText((Join-Path $dir.FullName 'SHA256.txt'),"$zipHash  Luma-Hub-15.6-Windows.zip"+[Environment]::NewLine+"$hash  $exe"+[Environment]::NewLine)
[pscustomobject]@{File=$file;SHA256=$zipHash;Installer=$hash;Channel=$Channel}
