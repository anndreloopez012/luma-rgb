$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$pn="$env:LOCALAPPDATA\Playnite"
$net="$env:windir\Microsoft.NET\Framework\v4.0.30319"
$plug="$PSScriptRoot\bundle\LumaCollections_cdb8dca7-f890-4950-bcaf-89f29bf52d39"
[void](New-Item -ItemType Directory $plug -Force)
. "$PSScriptRoot\compile.ps1"
Build-LumaModule -Output "$plug\LumaCollections.dll"
@"
Id: LumaCollections_cdb8dca7-f890-4950-bcaf-89f29bf52d39
Name: Luma Deck - Colecciones
Author: Luma
Version: 1.23.1
Module: LumaCollections.dll
Type: GenericPlugin
"@|Set-Content "$plug\extension.yaml" -Encoding ascii
node generate.cjs
if($LASTEXITCODE){throw 'Theme'}

$base=(Resolve-Path -LiteralPath bundle).ProviderPath
$files=Get-ChildItem -LiteralPath $base -File -Force -Recurse
if($files.Count -ne 38){throw 'El paquete no coincide con los recursos previstos.'}
$files | ForEach-Object {
    (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash+'|'+$_.FullName.Substring($base.Length+1)
} | Set-Content -LiteralPath "$PSScriptRoot\package.sha256" -Encoding ascii
