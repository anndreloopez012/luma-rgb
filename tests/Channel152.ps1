# Static test of the public channel, independent from the version under development.
$ErrorActionPreference='Stop'
$base=Split-Path $PSScriptRoot -Parent
$manifest=Get-Content -LiteralPath "$base/updates/windows.json" -Raw|ConvertFrom-Json
$current=$manifest.current
if($manifest.channel -eq 'trial' -and $current.core){throw 'Una prueba no puede instalar un núcleo automáticamente.'}
if($manifest.previous -and [version]$manifest.previous.version -ge [version]$current.version){throw 'Orden de versiones incorrecto.'}
if($current.branch -cnotmatch ('^dist/luma-'+[regex]::Escape($current.version)+'-playnite-\d+\.\d+\.\d+$')){throw 'Rama de distribución incompatible.'}
$file='Luma-Bundle-'+$current.version.Replace('.','')+'.exe'
if($current.files[0].name -cne $file -or $current.files[0].sha256 -notmatch '^[a-f0-9]{64}$'){throw 'Archivo principal incompatible.'}
foreach($path in 'installer/Playnite.md','docs/EMPIEZA-AQUI.txt','README.md','site/index.html','site/luma.js'){
    $content=[IO.File]::ReadAllText((Join-Path $base $path))
    if(!$content.Contains($file)){throw "Falta $file en $path"}
    if($path -in 'installer/Playnite.md','README.md','site/index.html' -and !$content.Contains('/archive/refs/heads/'+$current.branch+'.zip')){throw "Enlace de distribución antiguo en $path"}
}
Write-Host "PASS Canal público $($current.version), guías y descarga"
