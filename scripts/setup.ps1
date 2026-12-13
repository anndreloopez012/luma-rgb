[CmdletBinding()]
param([string]$Compiler = 'ISCC.exe', [string]$WidgetMsix, [switch]$WithPlaynite, [switch]$SplitMedia)
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    $extra=@()
    $output='build\Luma-Setup-62.exe'
    if($WithPlaynite){
        # Compile and test the Playnite module separately against the supported SDK.
        # Only files from the verified stage can enter the optional installer.
        [void](New-Item -ItemType Directory -Path build -Force)
        $deck = & "$PSScriptRoot\playnite-package.ps1" -Source "$PWD\integrations\playnite" -BuildDirectory "$PWD\build"
        $extra+=("/DPlaynitePath="+$deck)
        $output='build\Luma-Bundle-62.exe'
    }
    if($SplitMedia){
        $media=Join-Path "$PWD\build" ('media-'+[guid]::NewGuid().ToString('N'))
        [void](New-Item -ItemType Directory -Path $media)
        $extra+=("/DSplitMedia="+$media)
        $output=Join-Path $media (Split-Path $output -Leaf)
    }
    & "$PSScriptRoot\build.ps1" -Test -Widget
    & "$PSScriptRoot\controller.ps1"
    if($WidgetMsix){
        $signed=(Resolve-Path -LiteralPath $WidgetMsix).Path
        if((Get-AuthenticodeSignature -LiteralPath $signed).Status -ne 'Valid'){throw 'Firma de widget no válida'}
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $zip=[IO.Compression.ZipFile]::OpenRead($signed)
        try{
            $reader=[IO.StreamReader]::new($zip.GetEntry('AppxManifest.xml').Open())
            try{[xml]$xml=$reader.ReadToEnd()}finally{$reader.Dispose()}
            if($xml.Package.Identity.Name -ne 'Luma.RGB.Widget' -or $xml.Package.Identity.Version -ne '6.2.0.0' -or $xml.Package.Applications.Application.Id -ne 'Panel'){throw 'Identidad o versión del widget incorrecta'}
        }finally{$zip.Dispose()}
        $extra+=("/DSignedWidget="+$signed)
    }
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /out:build\WakeScan.exe installer\WakeScan.cs src\Desktop\Wake.cs
    if ($LASTEXITCODE) { throw 'Falló el detector de red' }
    $stage=& "$PSScriptRoot\engine.ps1"
    & $Compiler /Q "/DEnginePath=$stage" @extra installer\Luma.iss
    if ($LASTEXITCODE) { throw 'Error al empaquetar Luma' }
    Get-FileHash -LiteralPath $output -Algorithm SHA256
    if($SplitMedia){
        $parts=@(Get-ChildItem -LiteralPath $media -File -Filter '*.bin')
        if(!$parts.Count){throw 'Faltan los volúmenes del instalador'}
        foreach($part in $parts){Get-FileHash -LiteralPath $part.FullName -Algorithm SHA256}
    }
} finally { Pop-Location }
