#requires -Version 5.1
# Run after integrations/native/build.ps1. Offline unless both -PublicCatalog
# and a list of public Store package families are explicitly supplied.
# Public mode contacts Microsoft with each package family, GT and the public
# image ID. The resulting files are private test data. Do not publish them.
[CmdletBinding()]
param(
    [ValidatePattern('^[A-Za-z0-9_-]+$')][string]$BuildName='classic',
    [switch]$PublicCatalog,
    [ValidateCount(1,4)][ValidatePattern('^[A-Za-z0-9.-]{3,50}_[a-z0-9]{13}$')][string[]]$PackageFamily
)
if($PublicCatalog.IsPresent -ne $PSBoundParameters.ContainsKey('PackageFamily')){throw 'Supply both -PublicCatalog and -PackageFamily, or neither.'}
if($PublicCatalog){
    $mode='--public-catalog'
    if(@($PackageFamily | Sort-Object -Unique).Count -ne $PackageFamily.Count){throw 'Duplicate package'}
}else{
    $mode='--offline'
    $PackageFamily=@('Demo.Product_8wekyb3d8bbwe')
}
$ErrorActionPreference='Stop'
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
Push-Location -LiteralPath $repo
try{
    $build=Join-Path $repo 'build'
    $source=Join-Path $build $BuildName
    foreach($folder in $build,$source){
        if((Get-Item -LiteralPath $folder).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected build directory'}
    }
    $out=Join-Path $build ('xbox-art-'+[Guid]::NewGuid().ToString('N'))
    [void](New-Item -ItemType Directory -Path $out)
    $framework=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $refs=@('/r:System.Xaml.dll','/r:System.Management.dll','/r:System.ServiceProcess.dll','/r:System.Security.dll','/r:System.Web.Extensions.dll',"/r:$env:WINDIR\Microsoft.NET\assembly\GAC_MSIL\System.Management.Automation\v4.0_3.0.0.0__31bf3856ad364e35\System.Management.Automation.dll")
    foreach($n in 'PresentationCore','PresentationFramework','WindowsBase','WindowsFormsIntegration','UIAutomationProvider','UIAutomationTypes'){$refs+="/r:$framework\WPF\$n.dll"}
    foreach($n in 'SharpDX','SharpDX.DXGI','SharpDX.Direct3D11','NAudio','QRCoder','Microsoft.Web.WebView2.Wpf','Microsoft.Web.WebView2.Core'){
        Copy-Item -LiteralPath "$source\$n.dll" -Destination $out
        $refs+="/r:$out\$n.dll"
    }
    $assets=@('/resource:integrations\playnite\Cosmos.png,Luma.Cosmos.png')
    foreach($n in 'ClassicRail','ClassicHome','ClassicSky','ClassicDock'){
        $assets+="/resource:$source\$n.xaml,$n.xaml"
    }
    $files=@('src\Desktop\*.cs','src\Controller\GameExit155.cs','integrations\native\*.cs','integrations\playnite\DeepSpace155.cs','integrations\playnite\Accretion151.cs',"$source\ClassicBoot.cs","$source\ClassicPrompts.cs","$source\ClassicLegacy.cs","$source\ClassicStoreData.cs",'tests\native\XboxArt181.cs')
    $exe=Join-Path $out 'XboxArt181.exe'
    & "$framework\csc.exe" /nologo /platform:x64 /target:exe /optimize+ /define:LUMA_PARITY /main:ClassicStore "/out:$exe" @refs @assets @files
    if($LASTEXITCODE){throw 'Xbox poster fixture compilation'}
    & $exe $mode @PackageFamily
    if($LASTEXITCODE){throw 'Xbox poster operation failed'}
    & $exe --restart @PackageFamily
    if($LASTEXITCODE){throw 'Xbox poster cold read failed'}
    Write-Host "Private test output $out"
}finally{Pop-Location}
