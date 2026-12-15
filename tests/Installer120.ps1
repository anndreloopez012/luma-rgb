#requires -Version 5.1
# Isolated test only. No drivers, downloaded tools, registry writes or setup launches.
[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
$installer=Join-Path $repo 'installer'
$source=[IO.File]::ReadAllText("$installer\Luma.iss")
$ready=[IO.File]::ReadAllText("$installer\Readiness120.iss")
$modules=[IO.File]::ReadAllText("$installer\Modules110.iss")
$playnite=[IO.File]::ReadAllText("$installer\Playnite.iss")
function Confirm-Installer120([bool]$Test,[string]$Title){
    if(!$Test){throw "FAIL $Title"}
    Write-Output "PASS $Title"
}
Confirm-Installer120 ($source.Contains('ArchitecturesAllowed=x64os') -and $ready.Contains('Release >= 528040') -and $ready.Contains('PSVersionTable.PSVersion') -and $ready.Contains('Is64BitProcess')) 'Native x64, .NET 4.8 and Windows PowerShell 5.1 preflight'
Confirm-Installer120 ($source -match '(?m)^#ifdef IncludeWidget\r?\nName: "widgets".*WidgetReady120.*unchecked' -and $source -match '(?m)^#ifdef IncludeWidget\r?\n#ifdef OnlineWidget\r?\n#include "Widget122.iss"\r?\n#else\r?\nSource: "GameBar.ps1"' -and $modules.Contains('if RegQueryStringValue(HKCU,')) 'Separate Game Bar opt-in'
Confirm-Installer120 ($playnite.Contains('IntegratedLibrary120()') -and $playnite.Contains('WizardSelectTasks(') -and $modules.Contains('Retry120(') -and $source.Contains('ConfigureRgb120()')) 'Library choices and optional retries'
. "$installer\Rgb120.ps1"
Confirm-Installer120 ($LumaRgb120.Count -eq 22 -and $LumaRgb120['OpenRGB.exe'] -ceq 'E26AE71162795A8ABCFB90C05C1572A00BA06CA63B886ACA57392A0138963B1E') 'OpenRGB 1.1 inventory'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$sandbox=Join-Path ([IO.Path]::GetTempPath()) ('luma-setup120-'+[guid]::NewGuid().ToString('N'))
$archive=Join-Path $sandbox 'mock-engine.zip'
$target=Join-Path $sandbox 'Rgb51'
$sourceFolder=Join-Path $sandbox 'fixture\OpenRGB Windows 64-bit'
[void][IO.Directory]::CreateDirectory($sourceFolder)
try{
    foreach($rel in @($LumaRgb120.Keys)){
        $sample=Join-Path $sourceFolder $rel
        [void][IO.Directory]::CreateDirectory((Split-Path $sample -Parent))
        [IO.File]::WriteAllText($sample,"inert fixture $rel")
        $LumaRgb120[$rel]=(Get-FileHash -LiteralPath $sample -Algorithm SHA256).Hash
    }
    [IO.Compression.ZipFile]::CreateFromDirectory((Split-Path $sourceFolder -Parent),$archive)
    $digest=(Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash
    Confirm-Installer120 ((Get-LumaRgbState120 $target) -eq 20) 'Missing engine'
    Confirm-Installer120 ((Install-LumaRgb120 $sandbox $archive $digest $false) -eq 10) 'Fresh install'
    Confirm-Installer120 ((Install-LumaRgb120 $sandbox 'missing' '' $false) -eq 10) 'Offline check without re-download'
    [IO.File]::WriteAllText("$target\Qt6Core.dll",'corrupted')
    [IO.File]::WriteAllText("$target\profile.txt",'preserve')
    Confirm-Installer120 ((Get-LumaRgbState120 $target) -eq 21) 'Corrupted library'
    Confirm-Installer120 ((Install-LumaRgb120 $sandbox $archive $digest $false) -eq 21) 'Repair requires consent'
    $refused=$false
    try{Install-LumaRgb120 $sandbox $archive ('F'*64) $true | Out-Null}catch{$refused=$_.Exception.Message -match 'no verificada'}
    Confirm-Installer120 ($refused -and [IO.File]::Exists("$target\profile.txt")) 'Changed download rejected before moving files'
    [IO.File]::Delete("$target\OpenRGB.exe")
    Confirm-Installer120 ((Install-LumaRgb120 $sandbox $archive $digest $true) -eq 22) 'Repair incomplete directory'
    $backup=@(Get-ChildItem -LiteralPath $sandbox -Directory -Filter 'Rgb51-backup-*')
    Confirm-Installer120 ($backup.Count -eq 1 -and [IO.File]::ReadAllText((Join-Path $backup[0].FullName 'profile.txt')) -ceq 'preserve') 'Original user files backed up'
    Confirm-Installer120 ((Get-LumaRgbState120 $target) -eq 10 -and !(Test-Path "$target\profile.txt")) 'Repaired files pass verification independently'
}finally{
    $resolved=(Get-Item -LiteralPath $sandbox -Force)
    $expected=[IO.Path]::GetFullPath($sandbox)
    if($resolved.FullName -ne $expected -or $resolved.Name -notmatch '^luma-setup120-[0-9a-f]{32}$' -or ($resolved.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Unexpected fixture location.'}
    Remove-Item -LiteralPath $resolved.FullName -Recurse -Force
}
