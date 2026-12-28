#requires -Version 7.2
# After integrations/native/build.ps1 -Integrated. The subject is loaded for
# reflection only. The private desktop starts the harness, never the launcher.
[CmdletBinding()]
param([ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$BuildName='classic')
$ErrorActionPreference='Stop'
if(!$IsWindows){throw 'A Windows test machine is required.'}
$root=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$build=Join-Path $root 'build'
$source=Join-Path $build $BuildName
foreach($path in $build,$source){
    $dir=Get-Item -LiteralPath $path
    if(!$dir.PSIsContainer -or ($dir.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Unexpected build path.'}
}
$run=Join-Path $build ('audio-test-'+[guid]::NewGuid().ToString('N'))
[void](New-Item -Path $run -ItemType Directory)
foreach($name in 'Luma.exe','NAudio.dll','SharpDX.dll','SharpDX.DXGI.dll','SharpDX.Direct3D11.dll',
    'QRCoder.dll','Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.Wpf.dll'){
    $file=Get-Item -LiteralPath (Join-Path $source $name)
    if($file.PSIsContainer -or ($file.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Unexpected binary.'}
    [IO.File]::Copy($file.FullName,(Join-Path $run $name))
}
$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $csc /nologo /target:exe /platform:x64 "/out:$run\DesktopLab.exe" "$PSScriptRoot\DesktopLab.cs"
if($LASTEXITCODE){throw 'Private desktop harness compilation failed.'}
# DesktopLab's hub suite invokes a single binary named Luma.Native.exe with
# --lab-hub on a verified private desktop. Stage only our test at that path.
& $csc /nologo /target:exe /platform:x64 /codepage:65001 "/win32manifest:$root\src\Desktop\Luma.manifest" "/out:$run\Luma.Native.exe" "$PSScriptRoot\AudioMix183.cs"
if($LASTEXITCODE){throw 'Audio preview harness compilation failed.'}
Write-Host "Isolated audio previews and report in $run"
& "$run\DesktopLab.exe" hub
if($LASTEXITCODE){throw 'Audio mixer UI test failed.'}
