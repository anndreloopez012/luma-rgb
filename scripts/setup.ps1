[CmdletBinding()]
param([string]$Compiler = 'ISCC.exe')
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    & "$PSScriptRoot\build.ps1" -Test
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /out:build\WakeScan.exe installer\WakeScan.cs src\Desktop\Wake.cs
    if ($LASTEXITCODE) { throw 'Falló el detector de red' }
    $stage=& "$PSScriptRoot\engine.ps1"
    & $Compiler /Q "/DEnginePath=$stage" installer\Luma.iss
    if ($LASTEXITCODE) { throw 'Error al empaquetar Luma' }
    Get-FileHash build\Luma-Setup-511.exe -Algorithm SHA256
} finally { Pop-Location }
