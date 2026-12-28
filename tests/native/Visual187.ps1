#requires -Version 7.0
# Compare the actual desktop payload after a fresh conversion. A private
# reference and explicit consent to read the local snapshot are required.
# No old Preview, theme, test launcher, shortcuts or tray instance are used.
[CmdletBinding()]
param(
    [ValidatePattern('\A[A-Za-z0-9_-]+\z')][string]$BuildName='classic',
    [switch]$LocalSnapshot,
    [string]$Reference,
    [string]$PosterCache,
    [switch]$ClientAwards,
    [switch]$LibraryDetails
)
$ErrorActionPreference='Stop'
if(!$IsWindows -or !$LocalSnapshot){throw 'Use -LocalSnapshot on Windows with an approved local export.'}
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$engine=Join-Path $repo 'integrations\native\Catalog181.ps1'
$build=Join-Path $repo "build\$BuildName"
if(!$Reference){$Reference=Join-Path $build 'original.png'}
function Assert-Plain187([string]$Path){
    $item=Get-Item -LiteralPath $Path -Force
    while($item){
        if($item.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected link in lab path.'}
        if($item.PSIsContainer){$item=$item.Parent}else{$item=$item.Directory}
    }
}
Assert-Plain187 $build
Assert-Plain187 $Reference
$referenceFile=Get-Item -LiteralPath $Reference
if($referenceFile.Extension -ine '.png' -or $referenceFile.Length -gt 32MB){throw 'Expected a private PNG reference.'}
$source=Join-Path $env:LOCALAPPDATA 'LumaPC'
$root=(Get-Item -LiteralPath "$repo\build").FullName
$stage=(New-Item -ItemType Directory -Path (Join-Path $root ('visual187-'+[guid]::NewGuid().ToString('N')))).FullName
try {
    Assert-Plain187 $stage
    foreach($name in 'Luma.exe','SharpDX.dll','SharpDX.Direct3D11.dll','SharpDX.DXGI.dll','NAudio.dll','QRCoder.dll',
        'Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.Wpf.dll','WebView2Loader.dll'){
        Assert-Plain187 "$build\$name"
        $digest=(Get-FileHash -LiteralPath "$build\$name").Hash
        Copy-Item -LiteralPath "$build\$name" -Destination "$stage\$name"
        if($digest -cne (Get-FileHash -LiteralPath "$stage\$name").Hash){throw 'Payload changed while staging.'}
    }
    $opts=@{SourceRoot=$source;StageRoot=$stage;ClientAwards=$ClientAwards;PosterCache=$PosterCache}
    if($LibraryDetails){$opts.LibraryDetails=$true}
    $summary=& $engine @opts
    if($summary -cne (& $engine -StageRoot $stage -VerifyOnly)){throw 'Catalog verification failed.'}
    Write-Output $summary
    # Enter only ClassicHost's existing comparison path inside Luma.exe.
    # Executing Luma.exe normally would activate the installed tray process.
    $probe=@"
using System;
using System.Reflection;
class Visual187 {
    [STAThread] static int Main(string[] args){
        if(args.Length!=1)return 8;
        var a=Assembly.LoadFrom(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Luma.exe"));
        var host=a.GetType("ClassicHost",true);
        var entry=host.GetMethod("Main",BindingFlags.NonPublic|BindingFlags.Static);
        return (int)entry.Invoke(null,new object[]{new[]{"--compare",args[0]}});
    }
}
"@
    Set-Content -LiteralPath "$stage\Visual187.cs" -Value $probe -Encoding utf8
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /target:exe "/out:$stage\Visual187.exe" "$stage\Visual187.cs"
    if($LASTEXITCODE){throw 'Visual probe compilation failed.'}
    $lines=& "$stage\Visual187.exe" $referenceFile.FullName
    if($LASTEXITCODE){throw 'Integrated comparison failed.'}
    $lines | Where-Object {$_ -match '^(Full:|Header:|Actions:|Best local|Visual comparison:|Grid:|Checked |Host checks passed:)'}
    if(!($lines -match '^Best local registration .*: 23/23 regions$') -or
       !($lines -match '^Grid: 24 / 24 covers$') -or !($lines -match '^Host checks passed:')){
        throw 'Migrated layout, artwork or navigation failed.'
    }
    Write-Output 'PASS migrated geometry only. Pixel differences and clean-machine testing remain separate release checks.'
}finally{
    Assert-Plain187 $stage
    $resolved=(Resolve-Path -LiteralPath $stage).ProviderPath
    if((Split-Path $resolved -Parent) -ine $root -or (Split-Path $resolved -Leaf) -notmatch '^visual187-[a-f0-9]{32}$' -or
       (Get-ChildItem -LiteralPath $resolved -Recurse -Force -Attributes ReparsePoint | Select-Object -First 1)){
        throw 'Unexpected visual lab path. Preserved for review.'
    }
    Remove-Item -LiteralPath $resolved -Recurse -Force
}
