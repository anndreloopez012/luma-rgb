[CmdletBinding()]
param([string]$Compiler = 'ISCC.exe', [string]$WidgetMsix, [switch]$WithPlaynite, [switch]$SplitMedia, [switch]$SignedCore, [switch]$DevelopmentWidget, [switch]$OnlineWidget,
    [string]$CertificateThumbprint, [string]$TimestampUrl, [string]$ExpectedSha256)
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    $extra=@()
    if($OnlineWidget -and ($DevelopmentWidget -or $WidgetMsix -or $SignedCore)){throw "Elige una sola modalidad de Game Bar."}
    if($OnlineWidget){$extra+="/DOnlineWidget=1"}
    if($DevelopmentWidget -and ($WidgetMsix -or $SignedCore)){throw 'Usa una compilación de desarrollo separada.'}
    if($DevelopmentWidget){$extra+='/DDevelopmentWidget=1'}
    if($SignedCore){
        if($SplitMedia){throw 'La edición de editor requiere un solo ejecutable.'}
        if(!$CertificateThumbprint -or !$TimestampUrl -or $ExpectedSha256 -notmatch '^[A-Fa-f0-9]{64}$'){
            throw 'Indica el certificado, el servicio RFC 3161 y la huella aprobada de -InnoCompiler -CheckInputs.'
        }
        $Compiler=(Get-Command -Name $Compiler -CommandType Application -ErrorAction Stop).Source
        $pin=$CertificateThumbprint
        $signer="$PSScriptRoot\Sign-Luma80.ps1"
        $plan=& $signer -InnoCompiler $Compiler -CertificateThumbprint $pin -TimestampUrl $TimestampUrl -ExpectedSha256 $ExpectedSha256
        if(!$plan.Argument -or !$plan.Tool -or !$plan.Publisher){throw 'Falta la configuración de firma de Inno.'}
        $extra+=@('/DSignedCore=1',$plan.Argument)
    }
    $includeWidget=[bool]($OnlineWidget -or $DevelopmentWidget -or $WidgetMsix)
    if(!(Test-Path -LiteralPath 'docs\licencias\HidHide-1.5.230.0-MIT.txt' -PathType Leaf)){throw 'Falta la licencia de HidHide'}
    & "$PWD\installer\Deps65.ps1" -Component Prepare
    $output='build\Luma-Setup-154.exe'
    if($WithPlaynite){
        # Compile and test the Playnite module separately against the supported SDK.
        # Only files from the verified stage can enter the optional installer.
        [void](New-Item -ItemType Directory -Path build -Force)
        $deck = & "$PSScriptRoot\playnite-package.ps1" -Source "$PWD\integrations\playnite" -BuildDirectory "$PWD\build"
        if($SignedCore){
            $helper=Join-Path $PWD 'build\signed\LumaInicio.exe'
            $sig=Get-AuthenticodeSignature -LiteralPath $helper
            if($sig.Status -ne 'Valid' -or !$sig.TimeStamperCertificate -or $sig.SignerCertificate.Thumbprint -ne $pin){throw 'Firma de LumaInicio incorrecta.'}
            [IO.File]::Copy($helper,"$deck\LumaInicio.exe")
        }
        $extra+=("/DPlaynitePath="+$deck)
        $output='build\Luma-Bundle-154.exe'
    }
    if($SplitMedia){
        $media=Join-Path "$PWD\build" ('media-'+[guid]::NewGuid().ToString('N'))
        [void](New-Item -ItemType Directory -Path $media)
        $extra+=("/DSplitMedia="+$media)
        $output=Join-Path $media (Split-Path $output -Leaf)
    }
    if(!$SignedCore){
        & "$PSScriptRoot\build.ps1" -Test -Widget:$includeWidget
        & "$PSScriptRoot\controller.ps1"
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
            if($xml.Package.Identity.Publisher -cne $firma.SignerCertificate.Subject -or $xml.Package.Identity.Publisher -eq 'CN=LumaLocal' -or $xml.Package.Identity.ProcessorArchitecture -ne 'x64' -or $xml.Package.Identity.Name -ne 'Luma.RGB.Widget' -or $xml.Package.Identity.Version -ne '6.7.1.0' -or $xml.Package.Applications.Application.Id -ne 'Panel'){throw 'Identidad o versión del widget incorrecta'}
        }finally{$zip.Dispose()}
        $extra+=("/DSignedWidget="+$signed)
    }
    if(!$SignedCore){
        & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /out:build\WakeScan.exe installer\WakeScan.cs src\Desktop\Wake.cs
        if ($LASTEXITCODE) { throw 'Falló el detector de red' }
        & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /optimize+ /target:winexe /win32icon:src\Desktop\Luma.ico /out:build\LumaInicio.exe installer\LumaInicio.cs
        if ($LASTEXITCODE) { throw 'Falló la compilación de Luma Inicio' }
        if($WithPlaynite){[IO.File]::Copy("$PWD\build\LumaInicio.exe","$deck\LumaInicio.exe")}
    }
    & "$PSScriptRoot\Notices117.ps1" -IncludeWidget:$includeWidget
    if($SignedCore){
        $final=Join-Path "$PWD\build\signed" (Split-Path -Leaf $output)
        if(Test-Path -LiteralPath $final){throw 'Conserva la entrega firmada anterior en otra carpeta.'}
        $stage=Join-Path "$PWD\build" ('verify-'+[guid]::NewGuid().ToString('N'))
        [void][IO.Directory]::CreateDirectory($stage)
        $output=Join-Path $stage (Split-Path -Leaf $output)
        $extra+="/O$stage"
        # Reject any change to the approved compiler, Inno scripts or signed payload.
        $null=& $signer -InnoCompiler $Compiler -ExpectedSha256 $ExpectedSha256 -CheckInputs
    }
    & $Compiler /Q @extra installer\Luma.iss
    if ($LASTEXITCODE) { throw 'Error al empaquetar Luma' }
    if($SignedCore){
        $null=& $signer -InnoCompiler $Compiler -ExpectedSha256 $ExpectedSha256 -CheckInputs
        $file=Get-Item -LiteralPath $output -Force
        if($file.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Ruta de salida inesperada.'}
        & $plan.Tool verify /pa /all /tw $file.FullName
        if($LASTEXITCODE){throw 'No se verificó la firma del instalador.'}
        $signature=Get-AuthenticodeSignature -LiteralPath $file.FullName
        if($signature.Status -ne 'Valid' -or !$signature.TimeStamperCertificate -or
           [Convert]::ToBase64String($signature.SignerCertificate.RawData) -cne $plan.Publisher){
            throw 'No coincide el editor o falta el sello de tiempo.'
        }
        [IO.File]::Move($file.FullName,$final)
        $output=$final
    }
    Get-FileHash -LiteralPath $output -Algorithm SHA256
    if($SplitMedia){
        $parts=@(Get-ChildItem -LiteralPath $media -File -Filter '*.bin')
        if(!$parts.Count){throw 'Faltan los volúmenes del instalador'}
        foreach($part in $parts){Get-FileHash -LiteralPath $part.FullName -Algorithm SHA256}
    }
} finally { Pop-Location }
