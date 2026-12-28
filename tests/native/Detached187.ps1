#requires -Version 7.2
# Run only the installed engine's library test cases, using a recovered archive.
# No import or reference to the original player's catalogues is allowed here.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('\A[a-f0-9]{12}\z')][string]$Candidate,
    [Parameter(Mandatory)][ValidatePattern('\A[a-f0-9]{64}\z')][string]$ManifestSHA256,
    [Parameter(Mandatory)][string]$File
)
$ErrorActionPreference='Stop'
if(!$IsWindows -or ![Environment]::Is64BitProcess){throw 'Windows x64 required.'}
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
function Assert-Local187([string]$Path){
    $item=Get-Item -LiteralPath $Path -Force
    while($item){
        if($item.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected path redirection.'}
        if($item.PSIsContainer){$item=$item.Parent}else{$item=$item.Directory}
    }
}
$build="$repo\build\candidate-179\$Candidate"
$manifest="$build\upgrade-181.json"
Assert-Local187 $manifest
if((Get-FileHash -LiteralPath $manifest).Hash -ine $ManifestSHA256){throw 'Unknown payload.'}
$hashes=Get-Content -LiteralPath $manifest -Raw|ConvertFrom-Json -AsHashtable
$base=Join-Path $repo 'build\laboratorio'
if(!(Test-Path -LiteralPath $base)){[void](New-Item -ItemType Directory -Path $base)}
Assert-Local187 $base
$id=[Guid]::NewGuid().ToString('N')
$temp=Join-Path (Split-Path $repo -Parent) ('Luma-Detached-'+$id)
$lab=(New-Item -ItemType Directory -Path (Join-Path $base ('luma-test-'+$id))).FullName
try{
    Assert-Local187 $lab
    foreach($name in 'Luma.exe','SharpDX.dll','SharpDX.Direct3D11.dll','SharpDX.DXGI.dll','NAudio.dll','QRCoder.dll',
        'Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.Wpf.dll','WebView2Loader.dll'){
        Assert-Local187 "$build\Payload\$name"
        [IO.File]::Copy("$build\Payload\$name","$lab\$name")
        if($hashes[$name] -ine (Get-FileHash -LiteralPath "$lab\$name").Hash){throw 'Invalid binary.'}
    }
    & "$repo\integrations\native\Rescue182.ps1" -Action Extract -File $File -Candidate $Candidate -ManifestSHA256 $ManifestSHA256 -Destination $temp
    Assert-Local187 $temp
    if((Get-Item -LiteralPath $temp).FullName -ine $temp -or (Split-Path $temp -Parent) -ine (Split-Path $repo -Parent) -or
       (Get-ChildItem -LiteralPath $temp -Recurse -Force -Attributes ReparsePoint|Select-Object -First 1)){throw 'Unexpected extraction path.'}
    [IO.Directory]::Move($temp,"$lab\Preview")
    $probe=@"
using System;
using System.Reflection;
class Detached187 {
    [STAThread] static int Main(string[] args){
        if(args.Length!=1 || Array.IndexOf(new[]{"--lab-inventory","--lab-library","--lab-restart"},args[0])<0)return 8;
        var a=Assembly.LoadFrom(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Luma.exe"));
        var host=a.GetType("ClassicHost",true);
        var entry=host.GetMethod("Main",BindingFlags.NonPublic|BindingFlags.Static);
        return (int)entry.Invoke(null,new object[]{args});
    }
}
"@
    Set-Content -LiteralPath "$lab\Detached187.cs" -Value $probe -Encoding utf8
    $csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    & $csc /nologo /target:exe /platform:x64 "/out:$lab\Luma.Native.exe" "$lab\Detached187.cs"
    if($LASTEXITCODE){throw 'Harness failed.'}
    & $csc /nologo /target:exe /platform:x64 "/out:$lab\DesktopLab.exe" "$repo\tests\native\DesktopLab.cs"
    if($LASTEXITCODE){throw 'Desktop harness failed.'}
    $prior=$env:LUMA_LAB_REQUIRE_ART186
    Push-Location -LiteralPath $lab
    try{
        $env:LUMA_LAB_REQUIRE_ART186='1'
        & .\Luma.Native.exe --lab-inventory
        if($LASTEXITCODE){throw 'Local inventory failed.'}
        & .\DesktopLab.exe recovery
        if($LASTEXITCODE){throw 'Detached recovery failed.'}
    }finally{
        $env:LUMA_LAB_REQUIRE_ART186=$prior
        Pop-Location
    }
    Write-Host 'PASS detached payload from protected recovery, private desktop, cold and restart'
}finally{
    Assert-Local187 $lab
    $resolved=(Resolve-Path -LiteralPath $lab).ProviderPath
    if((Split-Path $resolved -Parent) -ine $base -or (Split-Path $resolved -Leaf) -cne ('luma-test-'+$id) -or
       (Get-ChildItem -LiteralPath $resolved -Recurse -Force -Attributes ReparsePoint|Select-Object -First 1)){
        throw 'Unexpected lab path. Preserved for review.'
    }
    Remove-Item -LiteralPath $resolved -Recurse -Force
}
