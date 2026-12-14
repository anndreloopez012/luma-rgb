[CmdletBinding()]
param([string]$Compiler = 'ISCC.exe', [string]$WidgetMsix, [switch]$WithPlaynite, [switch]$SplitMedia, [switch]$SignedCore, [switch]$DevelopmentWidget)
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    $extra=@()
    if($DevelopmentWidget -and ($WidgetMsix -or $SignedCore)){throw 'Usa una compilación de desarrollo separada.'}
    if($DevelopmentWidget){$extra+='/DDevelopmentWidget=1'}
    $includeWidget=[bool]($DevelopmentWidget -or $WidgetMsix)
    if(!(Test-Path -LiteralPath 'docs\licencias\HidHide-1.5.230.0-MIT.txt' -PathType Leaf)){throw 'Falta la licencia de HidHide'}
    & "$PWD\installer\Deps65.ps1" -Component Prepare
    $output='build\Luma-Setup-120.exe'
    if($WithPlaynite){
        # Compile and test the Playnite module separately against the supported SDK.
        # Only files from the verified stage can enter the optional installer.
        [void](New-Item -ItemType Directory -Path build -Force)
        $deck = & "$PSScriptRoot\playnite-package.ps1" -Source "$PWD\integrations\playnite" -BuildDirectory "$PWD\build"
        $extra+=("/DPlaynitePath="+$deck)
        $output='build\Luma-Bundle-120.exe'
    }
    if($SplitMedia){
        $media=Join-Path "$PWD\build" ('media-'+[guid]::NewGuid().ToString('N'))
        [void](New-Item -ItemType Directory -Path $media)
        $extra+=("/DSplitMedia="+$media)
        $output=Join-Path $media (Split-Path $output -Leaf)
    }
    & "$PSScriptRoot\build.ps1" -Test -Widget:$includeWidget
    & "$PSScriptRoot\controller.ps1"
    if($SignedCore){
        $pin=$null
        foreach($name in 'Luma.exe','LumaUpdate.exe'){
            $path=Join-Path "$PWD\build\signed" $name
            $signature=Get-AuthenticodeSignature -LiteralPath $path
            $info=(Get-Item -LiteralPath $path).VersionInfo
            if($info.FileVersion -ne '12.0.0.0' -or $info.OriginalFilename -cne $name -or $info.ProductName -cne 'Luma Hub' -or
               $signature.Status -ne 'Valid' -or !$signature.TimeStamperCertificate){throw 'Firma de Luma no válida.'}
            if($pin -and $signature.SignerCertificate.Thumbprint -ne $pin){throw 'Los editores no coinciden.'}
            $pin=$signature.SignerCertificate.Thumbprint
        }
        $extra+='/DSignedCore=1'
    }
    if($WidgetMsix){
        $signed=(Resolve-Path -LiteralPath $WidgetMsix).Path
        $firma=Get-AuthenticodeSignature -LiteralPath $signed
        if($firma.Status -ne 'Valid' -or !$firma.TimeStamperCertificate -or ($SignedCore -and $pin -ne $firma.SignerCertificate.Thumbprint)){throw 'Revisa la firma, el sello de tiempo y el editor del widget.'}
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $zip=[IO.Compression.ZipFile]::OpenRead($signed)
        try{
            $reader=[IO.StreamReader]::new($zip.GetEntry('AppxManifest.xml').Open())
            try{[xml]$xml=$reader.ReadToEnd()}finally{$reader.Dispose()}
            if($xml.Package.Identity.Publisher -cne $firma.SignerCertificate.Subject -or $xml.Package.Identity.Publisher -eq 'CN=LumaLocal' -or $xml.Package.Identity.ProcessorArchitecture -ne 'x64' -or $xml.Package.Identity.Name -ne 'Luma.RGB.Widget' -or $xml.Package.Identity.Version -ne '6.7.0.0' -or $xml.Package.Applications.Application.Id -ne 'Panel'){throw 'Identidad o versión del widget incorrecta'}
        }finally{$zip.Dispose()}
        $extra+=("/DSignedWidget="+$signed)
    }
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /out:build\WakeScan.exe installer\WakeScan.cs src\Desktop\Wake.cs
    if ($LASTEXITCODE) { throw 'Falló el detector de red' }
    & "$PSScriptRoot\Notices117.ps1" -IncludeWidget:$includeWidget
    & $Compiler /Q @extra installer\Luma.iss
    if ($LASTEXITCODE) { throw 'Error al empaquetar Luma' }
    Get-FileHash -LiteralPath $output -Algorithm SHA256
    if($SplitMedia){
        $parts=@(Get-ChildItem -LiteralPath $media -File -Filter '*.bin')
        if(!$parts.Count){throw 'Faltan los volúmenes del instalador'}
        foreach($part in $parts){Get-FileHash -LiteralPath $part.FullName -Algorithm SHA256}
    }
} finally { Pop-Location }
