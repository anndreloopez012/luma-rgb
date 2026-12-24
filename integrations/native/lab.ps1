#requires -Version 7.0
[CmdletBinding()]
param([switch]$CheckMachine,[switch]$CleanMachine,[switch]$PrivateDesktop,[switch]$PublicServices)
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
if(!$CleanMachine -and !$PrivateDesktop){throw 'Choose -CheckMachine, -CleanMachine or -PrivateDesktop.'}
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$built=Join-Path $repo 'build\classic'
$root=if($CleanMachine){$env:RUNNER_TEMP}else{Join-Path $repo 'build\laboratorio'}
$dir=Join-Path $root ("luma-test-"+[guid]::NewGuid().ToString('N'))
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
    $csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    & $csc /nologo /target:exe /platform:x64 /out:DesktopLab.exe (Join-Path $repo 'tests\native\DesktopLab.cs')
    if($LASTEXITCODE){throw 'Failed to compile desktop harness'}
    if($PublicServices){& .\DesktopLab.exe public}else{& .\DesktopLab.exe}
    if($LASTEXITCODE){throw "Lab error $LASTEXITCODE"}
    if($CleanMachine){
        Test-LumaCleanMachine
        $wpf=Join-Path (Split-Path $csc -Parent) WPF
        & $csc /nologo /target:exe /platform:x64 /out:HostedLibrary.exe "/r:$wpf\UIAutomationClient.dll" "/r:$wpf\UIAutomationTypes.dll" "/r:$wpf\WindowsBase.dll" (Join-Path $repo 'tests\native\HostedLibrary.cs')
        if($LASTEXITCODE){throw 'Failed to compile the hosted probe'}
        & $csc /nologo /target:winexe /platform:x64 /out:HostedGame.exe (Join-Path $repo 'tests\native\HostedGame.cs')
        if($LASTEXITCODE){throw 'Failed to compile the hosted window fixture'}
        $app=Start-Process -FilePath (Join-Path $dir 'Luma.exe') -ArgumentList '--biblioteca-luma' -WorkingDirectory $dir -WindowStyle Hidden -PassThru
        try {
            & .\HostedLibrary.exe $app.Id
            if($LASTEXITCODE){throw "Library probe error $LASTEXITCODE"}
            if(Get-Process -Name 'Playnite*' -ErrorAction SilentlyContinue){throw 'Unexpected launcher'}
        } finally {
            # Only the process just started on this single-use VM.
            if(!$app.HasExited){$app.Kill();[void]$app.WaitForExit(6000)}
            $app.Dispose()
        }
    }
} finally {Pop-Location}
