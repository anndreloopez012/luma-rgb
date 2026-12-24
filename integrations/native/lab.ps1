#requires -Version 7.0
[CmdletBinding()]
param([switch]$CheckMachine,[switch]$CleanMachine)
$ErrorActionPreference='Stop'
if(!$IsWindows){throw 'Use a Windows test machine.'}
function Test-LumaCleanMachine {
    # This command is only for the disposable Windows runner. Refuse to start
    # when a real installation or a prior user profile can affect the result.
    if($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted' -or $env:RUNNER_OS -ne 'Windows'){throw 'Expected a disposable GitHub-hosted Windows runner.'}
    foreach($folder in @("$env:LOCALAPPDATA\Playnite","$env:APPDATA\Playnite","$env:ProgramFiles\Playnite","$env:LOCALAPPDATA\LumaPC","$env:LOCALAPPDATA\LumaConsole")){
        if(Test-Path -LiteralPath $folder){throw 'An existing launcher profile was found.'}
    }
    if(Get-Process -Name 'Playnite*','Luma','ManbaConsola' -ErrorAction SilentlyContinue){throw 'A launcher or controller bridge was already running.'}
    if(Get-Command Playnite.FullscreenApp.exe,Playnite.DesktopApp.exe -ErrorAction SilentlyContinue){throw 'Found Playnite on PATH.'}
    Write-Host "Windows $([Environment]::OSVersion.Version) without a launcher or prior profile."
}
if($CheckMachine -or $CleanMachine){Test-LumaCleanMachine}
if($CheckMachine){return}
if(!$CleanMachine){throw 'Choose -CheckMachine or -CleanMachine.'}
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$built=Join-Path $repo 'build\classic'
$dir=Join-Path $env:RUNNER_TEMP ("luma-test-"+[guid]::NewGuid().ToString('N'))
[void](New-Item -Path $dir -ItemType Directory)
$files=@('Luma.Native.exe','Luma.exe','ManbaConsola.exe','NAudio.dll','QRCoder.dll','SharpDX.dll','SharpDX.Direct3D11.dll','SharpDX.DXGI.dll',
    'Microsoft.Web.WebView2.Wpf.dll','Microsoft.Web.WebView2.Core.dll','WebView2Loader.dll','WebView2.LICENSE.txt','WebView2.NOTICE.txt')
foreach($name in $files){
    $file=Get-Item -LiteralPath (Join-Path $built $name)
    if($file.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected link'}
    Copy-Item -LiteralPath $file.FullName -Destination $dir
}
Push-Location -LiteralPath $dir
try {
    if(Test-Path -LiteralPath Preview){throw 'Profile already present'}
    foreach($suite in '--check-integrated','--check','--check-window'){
        Write-Host "Running $suite"
        & .\Luma.Native.exe $suite
        if($LASTEXITCODE){throw "Failed $suite ($LASTEXITCODE)"}
    }
    Test-LumaCleanMachine
} finally {Pop-Location}
