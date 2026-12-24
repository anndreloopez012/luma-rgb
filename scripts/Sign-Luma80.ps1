#requires -Version 5.1
<#
.SYNOPSIS
Sign an already built Luma widget or Inno Setup release with the publisher's
existing code signing certificate. No key import, generation or trust changes.
Run -CheckInputs first. This mode never signs or contacts a timestamp service.
#>
[CmdletBinding(DefaultParameterSetName='Widget')]
param(
    [Parameter(ParameterSetName='Widget')][string]$WidgetDirectory,
    [Parameter(Mandatory,ParameterSetName='Bundle')][string]$Bundle,
    [Parameter(Mandatory,ParameterSetName='Core')][ValidateSet('Luma.exe','LumaUpdate.exe','LumaFilter.exe','ManbaConsola.exe','LumaEmuPads.exe','WakeScan.exe','LumaInicio.exe')][string]$Core,
    [Parameter(Mandatory,ParameterSetName='Inno')][string]$InnoCompiler,
    [string]$ExpectedSha256,
    [string]$CertificateThumbprint,
    [string]$TimestampUrl,
    [switch]$CheckInputs
)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
$build=Join-Path $repo 'build'
$isWidget=$PSCmdlet.ParameterSetName -eq 'Widget'

function Assert-LumaLocalFile80([string]$Path,[bool]$Folder=$false){
    $item=Get-Item -LiteralPath $Path -Force
    if($item.PSProvider.Name -ne 'FileSystem' -or $item.FullName -notmatch '^[A-Za-z]:\\[^:]*$' -or $item.PSIsContainer -ne $Folder){
        throw 'Expected a local file or folder on a Windows drive.'
    }
    $pathItem=$item
    while($null -ne $pathItem){
        if($pathItem.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'A signing path contains a link or reparse point.'}
        if($pathItem -is [IO.DirectoryInfo]){$pathItem=$pathItem.Parent}else{$pathItem=$pathItem.Directory}
    }
    if([IO.DriveInfo]::new($item.FullName.Substring(0,3)).DriveType -ne [IO.DriveType]::Fixed){throw 'Use a fixed local drive.'}
    return $item
}
function Get-LumaSdkTool80([string]$Name){
    $base=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Windows Kits\10\bin'
    if(!(Test-Path -LiteralPath $base -PathType Container)){throw 'Install the x64 Windows SDK signing tools before signing.'}
    $versions=Get-ChildItem -LiteralPath $base -Directory | Where-Object {$_.Name -match '^\d+\.\d+\.\d+\.\d+$'} | Sort-Object {[version]$_.Name} -Descending
    foreach($v in $versions){
        $exe=Join-Path $v.FullName "x64\$Name"
        if(!(Test-Path -LiteralPath $exe -PathType Leaf)){continue}
        $file=Assert-LumaLocalFile80 $exe
        $sig=Get-AuthenticodeSignature -LiteralPath $file.FullName
        if($sig.Status -ne 'Valid' -or $sig.SignerCertificate.Subject -notmatch '(?:^|,\s*)O=Microsoft Corporation(?:,|$)'){
            throw "Unexpected Windows SDK tool publisher for $Name."
        }
        return $file.FullName
    }
    throw "Missing x64 Windows SDK tool $Name."
}
function Get-LumaPublisher80([string]$Thumbprint){
    if($Thumbprint -notmatch '^[A-Fa-f0-9]{40}$'){throw 'Specify the exact 40-digit certificate thumbprint from CurrentUser\My.'}
    $matches80=@(Get-ChildItem -LiteralPath 'Cert:\CurrentUser\My' | Where-Object {$_.Thumbprint -eq $Thumbprint})
    if($matches80.Count -ne 1){throw 'The exact signing certificate was not found in CurrentUser\My.'}
    $cert=$matches80[0]
    $now=Get-Date
    if(!$cert.HasPrivateKey -or $now -lt $cert.NotBefore -or $now -ge $cert.NotAfter -or $cert.Subject -eq $cert.Issuer -or
        $cert.Subject -match '(?:^|,\s*)CN=LumaLocal(?:,|$)' -or [string]::IsNullOrWhiteSpace($cert.Subject)){
        throw 'A valid publisher certificate and access to its private key are required. No development identities.'
    }
    $eku=@($cert.Extensions | Where-Object {$_.Oid.Value -eq '2.5.29.37'})
    if($eku.Count -ne 1 -or '1.3.6.1.5.5.7.3.3' -notin @($eku[0].EnhancedKeyUsages | ForEach-Object {$_.Value})){
        throw 'The certificate is not explicitly valid for code signing.'
    }
    $chain=[Security.Cryptography.X509Certificates.X509Chain]::new()
    try{
        $chain.ChainPolicy.RevocationMode='Online'
        $chain.ChainPolicy.UrlRetrievalTimeout=[TimeSpan]::FromSeconds(15)
        [void]$chain.ChainPolicy.ApplicationPolicy.Add([Security.Cryptography.Oid]::new('1.3.6.1.5.5.7.3.3'))
        if(!$chain.Build($cert)){throw 'Certificate trust or revocation checks failed.'}
    }finally{$chain.Dispose()}
    return $cert
}
function Confirm-LumaManifest80([xml]$Manifest,[string]$Publisher){
    $identity=$Manifest.Package.Identity
    $app=$Manifest.Package.Applications.Application
    $extension=$app.Extensions.Extension.AppExtension
    if($identity.Name -cne 'Luma.RGB.Widget' -or $identity.Version -cne '6.7.1.0' -or $identity.ProcessorArchitecture -cne 'x64' -or
       $identity.Publisher -cne $Publisher -or @($app).Count -ne 1 -or $app.Id -cne 'Panel' -or $app.Executable -cne 'LumaPanel.exe' -or
       $app.EntryPoint -cne 'LumaPanel.App' -or $extension.Id -cne 'LumaRGB' -or $extension.Name -cne 'microsoft.gameBarUIExtension'){
        throw 'Widget identity, publisher, architecture or Game Bar entry point mismatch.'
    }
}
function Read-LumaWidget80([string]$Directory){
    $entry=Assert-LumaLocalFile80 $Directory $true
    if($entry.FullName.TrimEnd('\') -ne (Join-Path $build 'Widget')){throw 'Use the widget output of scripts\build.ps1 -Widget in build\Widget.'}
    $items=[Collections.Generic.List[object]]::new()
    foreach($sub in '','entrypoint','GameBar'){
        $folder=if($sub){(Assert-LumaLocalFile80 (Join-Path $entry.FullName $sub) $true).FullName}else{$entry.FullName}
        foreach($item in (Get-ChildItem -LiteralPath $folder -Force)){
            if($item.PSIsContainer){
                if($sub -or $item.Name -notin 'entrypoint','GameBar'){throw "Unexpected widget folder $($item.Name)."}
                continue
            }
            $file=Assert-LumaLocalFile80 $item.FullName
            $relative=$file.FullName.Substring($entry.FullName.TrimEnd('\').Length+1)
            if($relative -notmatch '^(?:entrypoint\\LumaPanel\.exe|GameBar\\icon\.png|AppxManifest\.xml|LumaPanel\.exe|Microsoft\.Gaming\.XboxGameBar\.pri|(?:Small|Logo|Splash|Store)\.png|[A-Za-z0-9_.-]+\.(?:winmd|dll))$'){
                throw "Unexpected widget file $relative. Rebuild in a clean output folder."
            }
            $items.Add([pscustomobject]@{Relative=$relative;Source=$file.FullName;Hash=(Get-FileHash -Algorithm SHA256 -LiteralPath $file.FullName).Hash})
        }
    }
    foreach($required in 'AppxManifest.xml','entrypoint\LumaPanel.exe','GameBar\icon.png','LumaPanel.exe','Microsoft.Gaming.XboxGameBar.pri','Microsoft.Gaming.XboxGameBar.winmd','Logo.png','Small.png','Splash.png','Store.png'){
        if($required -notin $items.Relative){throw "Incomplete widget. Missing $required."}
    }
    $original=Join-Path $repo 'src\Widget\AppxManifest.xml'
    $manifest=Join-Path $entry.FullName 'AppxManifest.xml'
    if((Get-FileHash -LiteralPath $original).Hash -ne (Get-FileHash -LiteralPath $manifest).Hash){throw 'Widget manifest differs from the reviewed development source.'}
    Confirm-LumaManifest80 ([xml][IO.File]::ReadAllText($manifest)) 'CN=LumaLocal'
    return $items
}
function Get-LumaTreeHash80([object[]]$Items){
    $paths=[string[]]@($Items.Relative)
    [Array]::Sort($paths,[StringComparer]::Ordinal)
    $lookup=@{}
    foreach($entry in $Items){
        if($lookup.ContainsKey($entry.Relative)){throw 'Duplicate widget entry.'}
        $lookup[$entry.Relative]=$entry.Hash
    }
    $lines=@(foreach($path in $paths){$lookup[$path]+'  '+$path})
    $sha=[Security.Cryptography.SHA256]::Create()
    try{return [BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes(($lines -join [char]10)))).Replace('-','')}
    finally{$sha.Dispose()}
}

# Resolve only known outputs, never arbitrary executables supplied by a caller.
$programs120=[ordered]@{
    'Luma.exe'='Luma.exe'
    'LumaUpdate.exe'='LumaUpdate.exe'
    'WakeScan.exe'='WakeScan.exe'
    'LumaInicio.exe'='LumaInicio.exe'
    'ManbaConsola.exe'='Controller\ManbaConsola.exe'
    'LumaFilter.exe'='Controller\LumaFilter.exe'
    'LumaEmuPads.exe'='EmuPads\LumaEmuPads.exe'
}
function Assert-LumaProgram120($File,[string]$Name){
    $info=$File.VersionInfo
    if($File.Name -cne $Name -or $info.OriginalFilename -cne $Name){throw 'Unexpected filename.'}
    if($Name -in 'Luma.exe','LumaUpdate.exe'){
        if($info.CompanyName -cne 'Luma RGB' -or $info.ProductName -cne 'Luma Hub' -or $info.ProductVersion -cne $info.FileVersion -or $info.FileVersion -ne '15.5.0.0'){throw 'Unexpected core identity.'}
    }else{
        # Helpers have no product metadata. Read the assembly
        # identity without loading code. A reviewed digest is still mandatory.
        $assembly=[Reflection.AssemblyName]::GetAssemblyName($File.FullName)
        if($assembly.Name -cne $File.BaseName -or $assembly.Version -ne [version]'0.0.0.0' -or
           $info.InternalName -cne $Name -or $info.FileVersion -cne '0.0.0.0'){
            throw 'Unexpected helper identity.'
        }
    }
}
function Get-LumaInnoInputs120([string]$CompilerFile){
    $compiler120=Assert-LumaLocalFile80 $CompilerFile
    if($compiler120.Name -ine 'ISCC.exe'){throw 'Use the full path of the reviewed ISCC.exe.'}
    $files=[ordered]@{'compiler\ISCC.exe'=$compiler120.FullName}
    foreach($file in 'Luma.iss','Modules110.iss','Playnite.iss','Readiness120.iss','Presets122.iss'){
        $files["installer\$file"]=Join-Path $repo "installer\$file"
    }
    foreach($file in $programs120.Keys){
        $entry=Assert-LumaLocalFile80 (Join-Path $build "signed\$file")
        Assert-LumaProgram120 $entry $file
        $files["signed\$file"]=$entry.FullName
    }
    foreach($entry in $files.GetEnumerator()){
        $path=(Assert-LumaLocalFile80 $entry.Value).FullName
        [pscustomobject]@{Relative=$entry.Key;Hash=(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash}
    }
}

if($InnoCompiler){
    $inputs=@(Get-LumaInnoInputs120 $InnoCompiler)
    $digest=Get-LumaTreeHash80 $inputs
    $name='Inno Setup + 7 binaries'
}elseif($isWidget){
    if(!$WidgetDirectory){$WidgetDirectory=Join-Path $build 'Widget'}
    $inputs=@(Read-LumaWidget80 $WidgetDirectory)
    $digest=Get-LumaTreeHash80 $inputs
    $name='LumaWidget.msix'
}elseif($Core){
    $name=$Core
    $exe=Assert-LumaLocalFile80 (Join-Path $build $programs120[$name])
    Assert-LumaProgram120 $exe $name
    if((Get-AuthenticodeSignature -LiteralPath $exe.FullName).Status -ne 'NotSigned'){throw 'Expected an unsigned input.'}
    $digest=(Get-FileHash -Algorithm SHA256 -LiteralPath $exe.FullName).Hash
}else{
    $exe=Assert-LumaLocalFile80 $Bundle
    $name=$exe.Name
    $info=$exe.VersionInfo
    if($name -cne 'Luma-Bundle-155.exe' -or $info.ProductName.Trim() -cne 'Luma Hub' -or
       $info.CompanyName.Trim() -cne 'Luma RGB' -or $info.FileDescription.Trim() -cne 'Luma Hub Setup' -or
       $info.ProductVersion.Trim() -notmatch '^15\.5(?:\.0){0,2}$'){
        throw 'Expected the Luma Hub 15.5 Inno Setup executable Luma-Bundle-155.exe.'
    }
    if((Get-AuthenticodeSignature -LiteralPath $exe.FullName).Status -ne 'NotSigned'){throw 'Expected an unsigned Inno Setup executable.'}
    $digest=(Get-FileHash -Algorithm SHA256 -LiteralPath $exe.FullName).Hash
}
if($ExpectedSha256 -and $ExpectedSha256 -ne $digest){throw 'Input SHA-256 mismatch.'}
if($CheckInputs){
    [pscustomobject]@{Mode='CheckInputs';Target=$name;InputSha256=$digest;CertificateChecked=$false;Signed=$false}
    return
}
if(!$ExpectedSha256){throw 'Pass -ExpectedSha256 using the hash of the reviewed input from -CheckInputs.'}
if([string]::IsNullOrWhiteSpace($TimestampUrl)){throw 'Specify the HTTPS RFC 3161 endpoint provided by the publisher.'}
$tsa=[Uri]$TimestampUrl
if(!$tsa.IsAbsoluteUri -or $tsa.Scheme -cne 'https' -or !$tsa.IsDefaultPort -or $tsa.UserInfo -or $tsa.Fragment -or $tsa.Query -or $tsa.IsLoopback){
    throw 'Use a public HTTPS timestamp service without credentials or query parameters.'
}
$cert=Get-LumaPublisher80 $CertificateThumbprint
# All release components built into this directory must identify one publisher.
$previous=Join-Path $build 'signed'
if(Test-Path -LiteralPath $previous -PathType Container){
    $null=Assert-LumaLocalFile80 $previous $true
    foreach($known in (@($programs120.Keys)+@('LumaWidget.msix'))){
        $existing=Join-Path $previous $known
        if(!(Test-Path -LiteralPath $existing -PathType Leaf)){continue}
        $checked=Assert-LumaLocalFile80 $existing
        $sig=Get-AuthenticodeSignature -LiteralPath $checked.FullName
        if($sig.Status -ne 'Valid' -or !$sig.TimeStamperCertificate -or
           [Convert]::ToBase64String($sig.SignerCertificate.RawData) -cne [Convert]::ToBase64String($cert.RawData)){
            throw "Different or unverified publisher in build\signed\$known."
        }
    }
}
$signTool=Get-LumaSdkTool80 'signtool.exe'
if($InnoCompiler){
    if($tsa.AbsoluteUri -cnotmatch '^https://[A-Za-z0-9.-]+/[A-Za-z0-9_./~-]*$' -or $signTool -match '["$]'){
        throw 'Use a simple HTTPS timestamp endpoint and a standard Windows SDK path.'
    }
    foreach($entry in $programs120.Keys){
        $source=(Assert-LumaLocalFile80 (Join-Path $previous $entry)).FullName
        & $signTool verify /pa /all /tw $source | Out-Host
        if($LASTEXITCODE -ne 0){throw "SignTool rejected $entry"}
    }
    # ISCC substitutes only its own quoted file path. There is no shell,
    # user-supplied command template, private key file or password argument.
    $command='/SLumaPublisher120=$q'+$signTool+'$q sign /s My /sha1 '+$cert.Thumbprint+
        ' /fd SHA256 /tr $q'+$tsa.AbsoluteUri+'$q /td SHA256 $f'
    return [pscustomobject]@{Argument=$command;Tool=$signTool;Publisher=[Convert]::ToBase64String($cert.RawData)}
}
if($isWidget){$makeAppx=Get-LumaSdkTool80 'makeappx.exe'}
$null=Assert-LumaLocalFile80 $build $true
$output=Join-Path $build 'signed'
if(!(Test-Path -LiteralPath $output)){[void](New-Item -ItemType Directory -Path $output)}
$null=Assert-LumaLocalFile80 $output $true
$dest=Join-Path $output $name
if(Test-Path -LiteralPath $dest){throw 'A signed output already exists. Archive and verify that file first.'}
$stage=Join-Path $output ('stage-'+[Guid]::NewGuid().ToString('N'))
[void](New-Item -Path $stage -ItemType Directory)
$artifact=Join-Path $stage $name
try{
    if($isWidget){
        $pack=Join-Path $stage 'Widget'
        foreach($d in $pack,"$pack\entrypoint","$pack\GameBar"){[void](New-Item -ItemType Directory -Path $d)}
        foreach($entry in $inputs){
            $copy=Join-Path $pack $entry.Relative
            [IO.File]::Copy($entry.Source,$copy,$false)
            if((Get-FileHash -LiteralPath $copy).Hash -ne $entry.Hash){throw 'Widget changed while staging.'}
        }
        $manifest=Join-Path $pack 'AppxManifest.xml'
        [xml]$xml=[IO.File]::ReadAllText($manifest)
        $xml.Package.Identity.Publisher=$cert.Subject
        Confirm-LumaManifest80 $xml $cert.Subject
        $xml.Save($manifest)
        & $makeAppx pack /d $pack /p $artifact /h SHA256 /no
        if($LASTEXITCODE -ne 0){throw 'MakeAppx failed.'}
    }else{
        [IO.File]::Copy($exe.FullName,$artifact,$false)
        if((Get-FileHash -LiteralPath $artifact).Hash -ne $digest){throw 'Installer changed while staging.'}
    }
    $null=Assert-LumaLocalFile80 $artifact
    & $signTool sign /s My /sha1 $cert.Thumbprint /fd SHA256 /tr $tsa.AbsoluteUri /td SHA256 $artifact
    if($LASTEXITCODE -ne 0){throw 'Signing or timestamping failed.'}
    & $signTool verify /pa /all /tw $artifact
    if($LASTEXITCODE -ne 0){throw 'SignTool verification failed.'}
    $signature=Get-AuthenticodeSignature -LiteralPath $artifact
    if($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Thumbprint -ne $cert.Thumbprint -or !$signature.TimeStamperCertificate){
        throw 'The signed output does not have the expected valid publisher and timestamp.'
    }
    if($isWidget){
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $zip=[IO.Compression.ZipFile]::OpenRead($artifact)
        try{
            $manifestEntry=$zip.GetEntry('AppxManifest.xml')
            if(!$manifestEntry -or $manifestEntry.Length -gt 65536 -or !$zip.GetEntry('AppxSignature.p7x')){throw 'Incomplete signed widget.'}
            $reader=[IO.StreamReader]::new($manifestEntry.Open())
            try{Confirm-LumaManifest80 ([xml]$reader.ReadToEnd()) $signature.SignerCertificate.Subject}
            finally{$reader.Dispose()}
        }finally{$zip.Dispose()}
    }
    [IO.File]::Move($artifact,$dest)
    Get-FileHash -LiteralPath $dest -Algorithm SHA256
}finally{
    # The unique stage contains build products only. Never follow a link or
    # delete an unknown file, the source widget, the bundle or its .bin media.
    if([IO.Path]::GetDirectoryName($stage) -ne $output -or [IO.Path]::GetFileName($stage) -notmatch '^stage-[a-f0-9]{32}$'){
        throw 'Unexpected stage directory.'
    }
    $null=Assert-LumaLocalFile80 $stage $true
    if(Test-Path -LiteralPath $artifact -PathType Leaf){[IO.File]::Delete((Assert-LumaLocalFile80 $artifact).FullName)}
    if($isWidget -and (Test-Path -LiteralPath $pack -PathType Container)){
        foreach($entry in $inputs){
            $copy=Join-Path $pack $entry.Relative
            if(Test-Path -LiteralPath $copy -PathType Leaf){[IO.File]::Delete((Assert-LumaLocalFile80 $copy).FullName)}
        }
        foreach($d in "$pack\entrypoint","$pack\GameBar",$pack){
            if(Test-Path -LiteralPath $d -PathType Container){[IO.Directory]::Delete((Assert-LumaLocalFile80 $d $true).FullName,$false)}
        }
    }
    [IO.Directory]::Delete($stage,$false)
}
