#requires -Version 7.0
[CmdletBinding()]
param([switch]$NativeCandidate179)
$ErrorActionPreference='Stop'
$PSNativeCommandUseErrorActionPreference=$false
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$revision188=& "$repo\integrations\native\Revision188.ps1"

# This test installs software. No local, self-hosted, reusable or PR mode.
# Refuse before imports, downloads, process startup or filesystem changes.
if(!$NativeCandidate179 -or !$IsWindows -or ![Environment]::Is64BitProcess -or
    [Environment]::OSVersion.Version.Build -ne 20348 -or
    $env:GITHUB_ACTIONS -cne 'true' -or $env:RUNNER_ENVIRONMENT -cne 'github-hosted' -or
    $env:RUNNER_OS -cne 'Windows' -or $env:RUNNER_ARCH -cne 'X64' -or
    $env:GITHUB_REPOSITORY -ine 'anndreloopez012/luma-rgb' -or
    $env:GITHUB_WORKFLOW -cne 'Luma native lab' -or $env:GITHUB_JOB -cne 'clean' -or
    $env:GITHUB_REF -cne 'refs/heads/experiment/paridad-clasica-160' -or
    $env:GITHUB_EVENT_NAME -notin 'push','workflow_dispatch' -or
    $env:GITHUB_RUN_ID -notmatch '^[1-9][0-9]+$' -or !$env:RUNNER_TEMP -or
    $env:GITHUB_WORKSPACE -ine $repo){
    throw 'CI only: disposable GitHub-hosted Windows Server 2022 in the native lab.'
}
& "$repo\integrations\native\lab.ps1" -CheckMachine
$work=Join-Path $env:RUNNER_TEMP ('candidate179-'+[guid]::NewGuid().ToString('N'))
$local=[Environment]::GetFolderPath('LocalApplicationData')
$app=Join-Path $local 'LumaPC'
$start=[Environment]::GetFolderPath('Startup')
$library=Join-Path ([Environment]::GetFolderPath('Programs')) 'Luma · Biblioteca nativa.lnk'
$boot=Join-Path $start 'Luma Consola.lnk'
$installed='HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\LumaRGB.NativeCandidate179_is1'
$stable='HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\LumaRGB.Desktop_is1'
$modules='HKCU:\Software\LumaPC'
$absent=@($installed,$stable,$modules,$app,$library,$boot,"$local\ManbaConsola",
    "$start\Luma RGB.lnk","$start\Luma Mando.lnk","$repo\build\candidate-179",
    'HKLM:\SYSTEM\CurrentControlSet\Services\ViGEmBus','HKLM:\SYSTEM\CurrentControlSet\Services\HidHide')
foreach($path in $absent){if(Test-Path -LiteralPath $path){throw 'Expected an empty test environment'}}
foreach($path in $repo,"$repo\build","$repo\build\classic",$env:RUNNER_TEMP,$local,$start){
    if((Get-Item -LiteralPath $path -Force).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected link in the VM'}
}
[void](New-Item -Path $work -ItemType Directory)
function Invoke-Inno179([string]$File,[string]$Options,[string]$Log,[switch]$Reject){
    $argsLine='/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP- /NOCLOSEAPPLICATIONS /NORESTARTAPPLICATIONS /LOG="'+$work+'\'+$Log+'.log" '+$Options
    $p=Start-Process -FilePath $File -WorkingDirectory $work -WindowStyle Hidden -ArgumentList $argsLine -Wait -PassThru
    if($Reject){
        if($p.ExitCode -ne 1 -or [IO.File]::ReadAllText("$work\$Log.log") -notmatch 'Esta prueba requiere una cuenta de Windows limpia'){
            throw "Expected the isolated preview guard: $Log"
        }
    }elseif($p.ExitCode -ne 0){throw "$Log failed with exit code $($p.ExitCode)"}
    Write-Host "PASS $Log"
}
function Assert-Empty179 {
    foreach($path in $app,$modules,$installed,$stable,$library){if(Test-Path -LiteralPath $path){throw 'The blocked installation wrote application state'}}
}
function Assert-Optional179 {
    foreach($path in $stable,"$start\Luma RGB.lnk","$start\Luma Mando.lnk","$app\Controller","$app\GameBar","$app\Rgb51","$app\Integraciones",
        "$local\Playnite","$env:APPDATA\Playnite",'HKLM:\SYSTEM\CurrentControlSet\Services\HidHide','HKLM:\SYSTEM\CurrentControlSet\Services\ViGEmBus'){
        if(Test-Path -LiteralPath $path){throw 'Unexpected optional component or startup link'}
    }
    if(Get-Process -Name 'Playnite*',ManbaConsola,LumaPanel,LumaFilter,OpenRGB -ErrorAction SilentlyContinue){throw 'Unexpected optional process'}
}

# Pin the official compiler distribution, not the mutable package-manager feed.
$download=Join-Path $work 'innosetup-6.7.4.exe'
& "$env:WINDIR\System32\curl.exe" -q -fsSL --retry 2 --max-time 120 --proto '=https' --proto-redir '=https' -o $download 'https://github.com/jrsoftware/issrc/releases/download/is-6_7_4/innosetup-6.7.4.exe'
if($LASTEXITCODE -or (Get-FileHash -LiteralPath $download).Hash -ne 'A549929319F9120716677C685535CA4671E4B937B5FDC87E2585F32D8EB30E8C'){throw 'Unexpected Inno Setup distribution'}
$sig=Get-AuthenticodeSignature -LiteralPath $download
if($sig.Status -ne 'Valid' -or $sig.SignerCertificate.Subject -notlike 'CN=Pyrsys B.V.,*'){throw 'Unexpected compiler publisher'}
Invoke-Inno179 $download ('/CURRENTUSER /NOICONS /DIR="'+$work+'\Inno"') 'compiler'
$compiler=Join-Path $work 'Inno\ISCC.exe'
if((Get-FileHash -LiteralPath $compiler).Hash -ne 'F02FA0E5F237B47D7ED1EDAE9B991866EC94FE02AF61EB6A73E94F92FE8E0604'){throw 'Unexpected ISCC'}
Push-Location -LiteralPath $repo
try{
    # Use the same already tested desktop and controller as the native lab.
    & .\installer\Deps65.ps1 -Component Prepare
    & .\scripts\widget.ps1
    & .\scripts\controller.ps1
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /out:build\WakeScan.exe installer\WakeScan.cs src\Desktop\Wake.cs
    if($LASTEXITCODE){throw 'WakeScan build failed'}
    $verified=@(& .\integrations\native\Bundle181.ps1 -PassThru -Compiler $compiler |
        Where-Object {$_.Path -and $_.Algorithm -eq 'SHA256'})
}finally{Pop-Location}
if($verified.Count -ne 1){throw 'Expected one verified native candidate'}
$setup=Get-Item -LiteralPath $verified[0].Path
if($setup.Name -cne "Luma-Native-Candidate-$revision188.exe" -or $setup.Directory.Name -notmatch '^[a-f0-9]{12}$' -or
    $setup.Directory.Parent.FullName -ine "$repo\build\candidate-179" -or
    $setup.Attributes -band [IO.FileAttributes]::ReparsePoint -or (Get-FileHash -LiteralPath $setup.FullName).Hash -ne $verified[0].Hash){
    throw 'Not the candidate built and verified in this job'
}
& "$repo\integrations\native\lab.ps1" -CheckMachine
$tasks='/EDITION=desktop /TASKS=nativeconsole,!widgets,!mobile,!stream,!saves,!emulators,!rgb,!mando,!startup,!desktopicon'
$probe=Join-Path $local 'Playnite'
[void](New-Item -Path $probe -ItemType Directory)
try{
    Invoke-Inno179 $setup.FullName $tasks 'reject-playnite' -Reject
    Assert-Empty179
}finally{[IO.Directory]::Delete($probe)} # Empty fixture only
$marker=[guid]::NewGuid().ToString('N')
if(Test-Path -LiteralPath $boot){throw 'Existing startup entry'}
[IO.File]::WriteAllText($boot,$marker)
try{
    Invoke-Inno179 $setup.FullName $tasks 'reject-old-startup' -Reject
    Assert-Empty179
}finally{
    if([IO.File]::ReadAllText($boot) -cne $marker){throw 'Altered startup fixture'}
    [IO.File]::Delete($boot)
}
$owned=$false
$exerciseMigration=$false
$desktop=$null
# The GitHub runner can host a non-interactive window station. A hidden WPF
# window is not necessarily Process.MainWindowHandle. Match the exact test
# PID and title, and require the matching dispatcher to answer WM_NULL.
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
using System.Text;
public static class LibraryProbe179 {
    delegate bool Visit(IntPtr window, IntPtr arg);
    [DllImport("user32.dll")] static extern bool EnumWindows(Visit callback, IntPtr arg);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint process);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr window,StringBuilder title,int size);
    [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr window,uint msg,IntPtr w,IntPtr l,uint flags,uint ms,out IntPtr result);
    public static bool Ready(int pid) {
        bool matched=false;
        EnumWindows((window,arg)=>{
            uint id;
            if(GetWindowThreadProcessId(window,out id)==0||id!=pid)return true;
            var title=new StringBuilder(128);
            GetWindowText(window,title,title.Capacity);
            if(title.ToString()!="Luma · Biblioteca")return true;
            IntPtr result;
            matched=SendMessageTimeout(window,0,IntPtr.Zero,IntPtr.Zero,2,1000,out result)!=IntPtr.Zero;
            return !matched;
        },IntPtr.Zero);
        return matched;
    }
}
'@
try{
    Invoke-Inno179 $setup.FullName $tasks 'install-native-only'
    $entry=Get-ItemProperty -LiteralPath $installed
    if($entry.DisplayVersion -cne "16.0-preview.$revision188" -or $entry.InstallLocation.TrimEnd('\') -ine $app){throw 'Unexpected registration'}
    $uninstall=Get-Item -LiteralPath "$app\unins000.exe"
    if($uninstall.Attributes -band [IO.FileAttributes]::ReparsePoint -or $entry.UninstallString.Trim('"') -ine $uninstall.FullName){throw 'Unexpected uninstaller'}
    $uninstallHash=(Get-FileHash -LiteralPath $uninstall.FullName).Hash
    $owned=$true
    $profile=Get-ItemProperty -LiteralPath $modules
    if($profile.Edition -ne 'desktop' -or $profile.Modules -ne ''){throw 'Optional modules enabled without consent'}
    Assert-Optional179
    foreach($name in 'Luma.exe','Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.Wpf.dll','WebView2Loader.dll','WebView2.LICENSE.txt','WebView2.NOTICE.txt','SharpDX.dll','SharpDX.DXGI.dll','SharpDX.Direct3D11.dll','NAudio.dll','QRCoder.dll'){
        $target=if($name.EndsWith('.txt')){"$app\Licencias\$name"}else{"$app\$name"}
        if((Get-FileHash -LiteralPath $target).Hash -ne (Get-FileHash -LiteralPath "$repo\build\classic\$name").Hash){throw "Installed file mismatch: $name"}
    }
    foreach($item in $boot,$library){
        if(!(Test-Path -LiteralPath $item -PathType Leaf)){throw 'Shortcut missing'}
        $link=(New-Object -ComObject WScript.Shell).CreateShortcut($item)
        if($link.TargetPath -ine "$app\Luma.exe" -or $link.Arguments -cne '--biblioteca-luma'){throw 'Incorrect native library shortcut'}
    }
    Invoke-Inno179 $setup.FullName $tasks 'reject-existing-luma' -Reject
    if(Get-Process Luma -ErrorAction SilentlyContinue){throw 'The silent installer started Luma'}
    $desktop=Start-Process -FilePath $link.TargetPath -WorkingDirectory $app -ArgumentList $link.Arguments -WindowStyle Hidden -PassThru
    $deadline=[DateTime]::UtcNow.AddSeconds(35)
    do{
        Start-Sleep -Milliseconds 350
        $desktop.Refresh()
        if($desktop.HasExited){throw 'Installed Luma exited before its library opened'}
        $ready=[LibraryProbe179]::Ready($desktop.Id)
    }until($ready -or [DateTime]::UtcNow -gt $deadline)
    if(!$ready -or $desktop.Path -ine "$app\Luma.exe"){
        throw 'The installed desktop did not expose a responding native library window'
    }
    if($desktop.Modules | Where-Object ModuleName -Like 'Playnite*'){throw 'Playnite loaded into the native process'}
    Assert-Optional179
    Write-Host 'PASS installed native library window without Playnite, optional modules or duplicate startup'
    $exerciseMigration=$true
}finally{
    if($desktop -and !$desktop.HasExited -and $desktop.Path -ieq "$app\Luma.exe"){
        [void]$desktop.CloseMainWindow()
        # Closing the library can leave the tray running. Only our own fresh
        # process object in this VM may be stopped, never a process by name.
        if(!$desktop.WaitForExit(3000)){$desktop.Kill();if(!$desktop.WaitForExit(5000)){throw 'Tray did not exit'}}
    }
    if($owned){
        try{
            if($exerciseMigration){
                & "$repo\tests\native\Migration180.ps1" -Installed179
                & "$repo\tests\native\Upgrade181.ps1" -Installed179
                Assert-Optional179
            }
        }finally{
            if((Get-FileHash -LiteralPath $uninstall.FullName).Hash -ne $uninstallHash){throw 'Uninstaller changed'}
            Invoke-Inno179 $uninstall.FullName '' 'remove-candidate'
        }
    }
}
foreach($path in $installed,$boot,$library,"$app\Luma.exe","$app\WebView2Loader.dll","$app\unins000.exe"){
    if(Test-Path -LiteralPath $path){throw 'Native setup left an executable, startup link or registration'}
}
Assert-Optional179
Write-Host 'PASS disposable VM native install, startup, isolation and uninstall'
