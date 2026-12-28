#requires -Version 5.1
# Two independent processes in one new, private lab. With -LocalSnapshot,
# read real approved Luma indexes and local clients. Print only counts.
[CmdletBinding()]
param([ValidatePattern('^[A-Za-z0-9_-]+$')][string]$BuildName='classic',[switch]$LocalSnapshot,[switch]$Portable,[switch]$StoreExports)
if($Portable -and $StoreExports){throw 'Choose one catalog test at a time'}
$ErrorActionPreference='Stop'
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
Push-Location -LiteralPath $repo
$out=$null
try{
    $build=Join-Path $repo 'build'
    $source=Join-Path $build $BuildName
    foreach($folder in $build,$source){
        if((Get-Item -LiteralPath $folder).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected build directory'}
    }
    $out=Join-Path $build ('catalog-lab-'+[Guid]::NewGuid().ToString('N'))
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
    $files=@('src\Desktop\*.cs','src\Controller\GameExit155.cs','integrations\native\*.cs','integrations\playnite\DeepSpace155.cs','integrations\playnite\Accretion151.cs',"$source\ClassicBoot.cs","$source\ClassicPrompts.cs","$source\ClassicLegacy.cs","$source\ClassicStoreData.cs",'tests\native\Catalog184.cs')
    if($Portable){$files[-1]='tests\native\Catalog185.cs'}
    if($StoreExports){$files[-1]='tests\native\Catalog186.cs'}
    $exe=Join-Path $out 'Catalog184.exe'
    & "$framework\csc.exe" /nologo /platform:x64 /target:exe /optimize+ /define:LUMA_PARITY /main:NativeStores160 "/out:$exe" @refs @assets @files
    if($LASTEXITCODE){throw 'Catalogue recovery fixture compilation'}
    $mode=if($LocalSnapshot){'local'}else{'fixture'}
    if($Portable){
        $receiver=Join-Path $out 'receiver'
        [void](New-Item -ItemType Directory -Path $receiver)
        foreach($binary in Get-ChildItem -LiteralPath $out -File){
            Copy-Item -LiteralPath $binary.FullName -Destination $receiver
        }
        & $exe $mode export
        if($LASTEXITCODE){throw 'Catalogue export failed'}
        $exe=Join-Path $receiver 'Catalog184.exe'
        $phases=@('import','restart')
    }else{$phases=@('fresh','restart')}
    foreach($phase in $phases){
        & $exe $mode $phase
        if($LASTEXITCODE){throw "Catalogue recovery failed ($phase)"}
    }
}finally{
    Pop-Location
    if($out -and (Test-Path -LiteralPath $out)){
        $resolved=(Resolve-Path -LiteralPath $out).ProviderPath
        if((Split-Path -Parent $resolved) -ine (Resolve-Path -LiteralPath $build).ProviderPath -or
            (Split-Path -Leaf $resolved) -notmatch '^catalog-lab-[a-f0-9]{32}$' -or
            ((Get-Item -LiteralPath $resolved).Attributes -band [IO.FileAttributes]::ReparsePoint) -or
            (Get-ChildItem -LiteralPath $resolved -Force -Recurse -Attributes ReparsePoint | Select-Object -First 1)){
            throw 'Unexpected lab path. Preserved for review.'
        }
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
