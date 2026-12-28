#requires -Version 5.1
# Run after integrations\native\build.ps1. The embedded WPF view receives
# an isolated service fixture. No user files, commands or host are touched.
[CmdletBinding()]
param([ValidateSet('classic')][string]$BuildName='classic')
$ErrorActionPreference='Stop'
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
Push-Location -LiteralPath $repo
try{
    $build=Join-Path $repo 'build'
    $source=Join-Path $build $BuildName
    foreach($folder in $build,$source){
        if((Get-Item -LiteralPath $folder).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected build directory'}
    }
    $out=Join-Path $build ('stream-panel-'+[Guid]::NewGuid().ToString('N'))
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
    $files=@('src\Desktop\*.cs','src\Controller\GameExit155.cs','integrations\native\*.cs','integrations\playnite\DeepSpace155.cs','integrations\playnite\Accretion151.cs',"$source\ClassicBoot.cs","$source\ClassicPrompts.cs","$source\ClassicLegacy.cs","$source\ClassicStoreData.cs",'tests\native\StreamPanel181.cs')
    $exe=Join-Path $out 'StreamPanel181.exe'
    & "$framework\csc.exe" /nologo /platform:x64 /target:exe /optimize+ /define:LUMA_PARITY /main:ClassicRemote "/out:$exe" @refs @assets @files
    if($LASTEXITCODE){throw 'Stream panel fixture compilation'}
    & $exe (Join-Path $repo 'installer')
    if($LASTEXITCODE){throw 'Stream panel fixture failed'}
}finally{Pop-Location}
