[CmdletBinding()]
param([string]$Compiler = 'ISCC.exe', [string]$WidgetMsix)
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    & "$PSScriptRoot\build.ps1" -Test -Widget
    $extra=@()
    if($WidgetMsix){
        $signed=(Resolve-Path -LiteralPath $WidgetMsix).Path
        if((Get-AuthenticodeSignature -LiteralPath $signed).Status -ne 'Valid'){throw 'Firma de widget no válida'}
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $zip=[IO.Compression.ZipFile]::OpenRead($signed)
        try{
            $reader=[IO.StreamReader]::new($zip.GetEntry('AppxManifest.xml').Open())
            try{[xml]$xml=$reader.ReadToEnd()}finally{$reader.Dispose()}
            if($xml.Package.Identity.Name -ne 'Luma.RGB.Widget' -or $xml.Package.Identity.Version -ne '5.7.0.0' -or $xml.Package.Applications.Application.Id -ne 'Panel'){throw 'Identidad o versión del widget incorrecta'}
        }finally{$zip.Dispose()}
        $extra+=("/DSignedWidget="+$signed)
    }
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /out:build\WakeScan.exe installer\WakeScan.cs src\Desktop\Wake.cs
    if ($LASTEXITCODE) { throw 'Falló el detector de red' }
    $stage=& "$PSScriptRoot\engine.ps1"
    & $Compiler /Q "/DEnginePath=$stage" @extra installer\Luma.iss
    if ($LASTEXITCODE) { throw 'Error al empaquetar Luma' }
    Get-FileHash build\Luma-Setup-591.exe -Algorithm SHA256
} finally { Pop-Location }
