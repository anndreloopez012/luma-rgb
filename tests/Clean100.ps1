[CmdletBinding()]
param([ValidateSet('Pipeline','Packages','Loose','Unsigned')][string]$Mode='Pipeline')

# Disposable VM only. Reject direct execution before any changes or external calls.
$ErrorActionPreference='Stop'
$PSNativeCommandUseErrorActionPreference=$false
$repo=Split-Path -Parent $PSScriptRoot
if($env:GITHUB_ACTIONS -cne 'true' -or $env:LUMA_RUNNER_CLASS -cne 'github-hosted' -or
    $env:GITHUB_WORKFLOW -cne 'Luma Clean 10.0' -or $env:GITHUB_JOB -cne 'clean' -or
    $env:RUNNER_OS -cne 'Windows' -or $env:RUNNER_ARCH -cne 'X64' -or
    $env:GITHUB_WORKSPACE -ne $repo -or !$env:RUNNER_TEMP -or !$env:GITHUB_RUN_ID -or
    $env:GITHUB_EVENT_NAME -notin 'push','workflow_dispatch' -or
    ![Environment]::Is64BitProcess -or [Environment]::OSVersion.Version.Build -ne 20348){
    throw 'CI only. Requires the GitHub-hosted Windows Server 2022 image and the Luma Clean workflow.'
}
$work=Join-Path $env:RUNNER_TEMP 'LumaClean100'
$app=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'LumaPC'
$widget=Join-Path $app 'GameBar\6.7'
$widgetFixture=Join-Path $work 'widget-fixture'
$devKey='HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\AppModelUnlock'
$devProperty='AllowDevelopmentWithoutDevLicense'

if($Mode -eq 'Packages'){
    # Query AppX in its native shell, avoiding the PowerShell compatibility bridge.
    $overlay=@(Get-AppxPackage -Name Microsoft.XboxGamingOverlay | Where-Object Status -eq 'Ok')
    [pscustomobject]@{
        Overlay=($overlay.Count -gt 0)
        Widget=@(Get-AppxPackage -Name Luma.RGB.Widget | ForEach-Object PackageFullName | Sort-Object)
        Runtime=@(Get-AppxPackage -Name Microsoft.NET.CoreRuntime.2.2 | ForEach-Object PackageFullName | Sort-Object)
    } | ConvertTo-Json -Compress
    exit 0
}

if($Mode -in 'Loose','Unsigned'){
    # Exercise the real script and its signature check even on Server without
    # Xbox Game Bar. The only simulated prerequisite is the overlay inventory.
    function Get-AppxPackage([string]$Name) {
        if($Name -eq 'Luma.RGB.Widget'){return}
        if($Name -eq 'Microsoft.XboxGamingOverlay'){return [pscustomobject]@{Status='Ok'}}
        throw "Unexpected AppX lookup $Name"
    }
    function Add-AppxPackage {throw 'Unexpected registration'}
    function Remove-AppxPackage {throw 'Unexpected removal'}
    function Start-Process {throw 'Unexpected activation'}
    $target=if($Mode -eq 'Loose'){$widgetFixture}else{$work}
    & (Join-Path $target 'GameBar.ps1') -Check
    exit $LASTEXITCODE
}

if($PSVersionTable.PSVersion.Major -lt 7){throw 'PowerShell 7 is required.'}
$shell=Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'
$appsKey='HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\LumaRGB.Desktop_is1'
$programLink=Join-Path ([Environment]::GetFolderPath('Programs')) 'Luma Hub.lnk'
$safeLink=Join-Path ([Environment]::GetFolderPath('Programs')) 'Luma · Modo seguro.lnk'
$startup=[Environment]::GetFolderPath('Startup')
$desktop=[Environment]::GetFolderPath('DesktopDirectory')
$driverRoot='HKLM:\SYSTEM\CurrentControlSet\Services'

function Assert-Clean100([bool]$Condition,[string]$Label){
    if(!$Condition){throw "FAIL $Label"}
    Write-Host "PASS $Label"
}
function Get-CleanPackages100 {
    $json=& $shell -NonInteractive -NoProfile -ExecutionPolicy RemoteSigned -File $PSCommandPath -Mode Packages
    if($LASTEXITCODE -ne 0 -or !$json){throw 'Unable to inspect the AppX inventory.'}
    return ($json | ConvertFrom-Json)
}
function Test-CleanDev100 {
    return (Get-ItemPropertyValue -LiteralPath $devKey -Name $devProperty -ErrorAction SilentlyContinue) -eq 1
}
function Confirm-CleanOptional100 {
    foreach($path in @("$driverRoot\HidHide","$driverRoot\ViGEmBus","$app\Controller","$app\Rgb51",
        "$app\Integraciones","$startup\Luma RGB.lnk","$startup\Luma Mando.lnk","$desktop\Luma Hub.lnk")){
        if(Test-Path -LiteralPath $path){throw "Unexpected optional component $path"}
    }
    if(Get-Process -Name Luma,LumaUpdate,LumaPanel,OpenRGB,ManbaConsola,LumaFilter -ErrorAction SilentlyContinue){
        throw 'Unexpected application or controller process.'
    }
    if(Test-CleanDev100){throw 'Developer mode is enabled.'}
    $now=Get-CleanPackages100
    Assert-Clean100 ($now.Widget.Count -eq 0 -and ($now.Runtime -join '|') -ceq ($baseline.Runtime -join '|')) 'AppX inventory unchanged'
    Write-Host 'PASS no optional components, drivers, startup shortcuts or active Luma process'
}
function Invoke-CleanSetup100([string]$File,[string]$Flags,[string]$Log){
    $argsLine='/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP- /LOG="'+$Log+'" '+$Flags
    $proc=Start-Process -FilePath $File -WindowStyle Hidden -ArgumentList $argsLine -Wait -PassThru
    if($proc.ExitCode -ne 0){
        if(Test-Path -LiteralPath $Log){Get-Content -LiteralPath $Log -Tail 18 | ForEach-Object {Write-Host "Inno | $_"}}
        throw "Installer exit code $($proc.ExitCode)"
    }
}
function Get-CleanCompiler100 {
    # Fixed upstream URL and digest, also published in Microsoft's WinGet manifest.
    $installer=Join-Path $work 'innosetup-6.5.4.exe'
    $release='https://github.com/jrsoftware/issrc/releases/download/is-6_5_4/innosetup-6.5.4.exe'
    & "$env:SystemRoot\System32\curl.exe" -q -fsSL --retry 3 --proto '=https' --proto-redir '=https' --max-time 120 -o $installer $release
    if($LASTEXITCODE){throw 'Inno Setup download failed.'}
    $digest='FA73BF47A4DA250D185D07561C2BFDA387E5E20DB77E4570004CF6A133CC10B1'
    Assert-Clean100 ((Get-FileHash -LiteralPath $installer -Algorithm SHA256).Hash -eq $digest) 'Inno Setup 6.5.4 SHA-256'
    $dir=Join-Path $work 'Inno'
    Invoke-CleanSetup100 $installer ('/CURRENTUSER /NOICONS /DIR="'+$dir+'"') "$work\inno.log"
    $compiler=Join-Path $dir 'ISCC.exe'
    if(!(Test-Path -LiteralPath $compiler -PathType Leaf)){throw 'Missing ISCC.'}
    return $compiler
}
function Get-CleanPackager100 {
    $sdk=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Windows Kits\10\bin'
    $tools=Get-ChildItem -LiteralPath $sdk -Directory | Where-Object Name -Match '^10\.0\.\d+\.\d+$' | Sort-Object {[version]$_.Name} -Descending
    foreach($tool in $tools){
        $file=Join-Path $tool.FullName 'x64\makeappx.exe'
        if(!(Test-Path -LiteralPath $file -PathType Leaf)){continue}
        $sig=Get-AuthenticodeSignature -LiteralPath $file
        if($sig.Status -ne 'Valid' -or $sig.SignerCertificate.Subject -notmatch '(?:^|,\s*)O=Microsoft Corporation(?:,|$)'){
            throw 'Unexpected MakeAppx publisher.'
        }
        return $file
    }
    throw 'Windows SDK x64 MakeAppx unavailable.'
}

function Confirm-CleanRejections100 {
    if(Test-CleanDev100){throw 'Developer mode must remain off.'}
    $packager=Get-CleanPackager100
    $archive=Join-Path $work 'LumaWidget.msix'
    # Keep negative tests out of the distributed package.
    [void][IO.Directory]::CreateDirectory($widgetFixture)
    Copy-Item -LiteralPath "$repo\installer\GameBar.ps1" -Destination $widgetFixture
    Copy-Item -LiteralPath "$repo\installer\GameBar.ps1" -Destination $work
    Copy-Item -LiteralPath "$repo\build\Widget" -Destination $widgetFixture -Recurse
    & $packager pack /d "$widgetFixture\Widget" /p $archive /h SHA256 /no | Out-Host
    if($LASTEXITCODE){throw 'Unable to create the unsigned MSIX fixture.'}
    $zip=[IO.Compression.ZipFile]::OpenRead($archive)
    try{
        Assert-Clean100 ($null -ne $zip.GetEntry('AppxManifest.xml') -and $null -eq $zip.GetEntry('AppxSignature.p7x')) 'MSIX contains manifest and no signature'
    }finally{$zip.Dispose()}
    foreach($probe in 'Loose','Unsigned'){
        $expected=if($probe -eq 'Loose'){13}else{12}
        $result=& $shell -NonInteractive -NoProfile -ExecutionPolicy RemoteSigned -File $PSCommandPath -Mode $probe
        $code=$LASTEXITCODE
        Write-Host "Game Bar $probe | $result"
        Assert-Clean100 ($code -eq $expected) "Game Bar $probe rejected ($code, expected $expected)"
    }
}
function Confirm-CleanInstall100 {
    $entry=Get-ItemProperty -LiteralPath $appsKey
    Assert-Clean100 ($entry.DisplayVersion -eq '15.3' -and $entry.InstallLocation.TrimEnd('\') -eq $app) 'Per-user registry entry 15.3'
    Assert-Clean100 (Test-Path -LiteralPath $programLink -PathType Leaf) 'Start menu shortcut'
    $recovery=(New-Object -ComObject WScript.Shell).CreateShortcut($safeLink)
    Assert-Clean100 ($recovery.TargetPath -eq "$app\Luma.exe" -and $recovery.Arguments -eq '--seguro') 'Local recovery entry point'
    foreach($file in 'Luma.exe','LumaUpdate.exe','Modules\Emu110Language.ps1','Modules\Emu110Panel.xaml','Modules\Emulators110.ps1','Licencias\IDIOMAS-113.md','Licencias\AUDIO-113.md','Licencias\SONIDO-115.md','Licencias\PERFILES-115.md','Licencias\COMPATIBILIDAD-115.md','Licencias\PRIVACIDAD.md','QRCoder.dll','NAudio.dll','SharpDX.dll','SharpDX.DXGI.dll','SharpDX.Direct3D11.dll'){
        $source=Join-Path "$repo\build" $file
        if($file.StartsWith("Modules\")){$source=Join-Path "$repo\installer" (Split-Path $file -Leaf)}
        if($file.StartsWith("Licencias\")){$source=Join-Path "$repo\docs" (Split-Path $file -Leaf)}
        Assert-Clean100 ((Get-FileHash -LiteralPath "$app\$file").Hash -ceq (Get-FileHash -LiteralPath $source).Hash) "Installed $file matches build"
    }
    foreach($file in 'Luma.exe','LumaUpdate.exe'){
        Assert-Clean100 ((Get-Item -LiteralPath "$app\$file").VersionInfo.FileVersion -eq '15.3.0.0') "$file version 15.3.0.0"
    }
    foreach($file in "$app\Licencias\Luma-MIT.txt","$app\Licencias\TERCEROS.md","$app\Guia-Luma.txt","$app\unins000.exe"){
        if(!(Test-Path -LiteralPath $file -PathType Leaf)){throw "Missing payload $file"}
    }
    Assert-Clean100 (!(Test-Path -LiteralPath "$app\GameBar")) "Public install excludes Game Bar"
    $log=[IO.File]::ReadAllText("$work\install.log")
    Assert-Clean100 ($log -notmatch "Resultado de Game Bar") "No widget registration attempted"
    Assert-Clean100 ($log -notmatch '(?i)(OpenRGB|ViGEmBus|HidHide|Legendary) · -?\d+|--bienvenida') 'No optional installers or welcome launch'
    Confirm-CleanOptional100
    Confirm-CleanRejections100
    Confirm-CleanOptional100
}
function Confirm-CleanRemoval100 {
    foreach($path in $appsKey,$programLink,$safeLink,"$app\Luma.exe","$app\LumaUpdate.exe","$app\unins000.exe","$widget\Widget"){
        if(Test-Path -LiteralPath $path){throw "Remains after uninstall $path"}
    }
    if(Test-Path -LiteralPath $app -PathType Container){
        # estado.txt is a runtime diagnostic, outside the Inno payload.
        $remaining=@(Get-ChildItem -LiteralPath $app -Recurse -File -Force | Where-Object FullName -NE "$widget\estado.txt")
        if($remaining.Count){throw "Unexpected remaining files $($remaining.Name -join ', ')"}
    }
    Confirm-CleanOptional100
    Write-Host 'PASS silent removal of installed files, shortcut and registry entry'
}

foreach($path in $work,$app,$appsKey,$programLink,$safeLink,"$repo\build","$repo\.cache"){
    if(Test-Path -LiteralPath $path){throw "VM is not clean $path"}
}
$baseline=Get-CleanPackages100
if($baseline.Widget.Count){throw 'A prior widget is already registered.'}
# GitHub may provision x64 images in developer mode. Only disable it inside
# this disposable hosted VM. No enabling, no certificate creation or import.
if(Test-CleanDev100){Set-ItemProperty -LiteralPath $devKey -Name $devProperty -Value 0}
Confirm-CleanOptional100
[void](New-Item -ItemType Directory -Path $work)
$compiler=Get-CleanCompiler100
& "$repo\tests\Wizard122.ps1" -Compiler $compiler
& "$repo\scripts\setup.ps1" -Compiler $compiler
if($LASTEXITCODE){throw 'Build failed.'}
Assert-Clean100 (!(Test-Path -LiteralPath "$repo\build\Widget")) 'No development widget compiled by the public package'
# Development-only rejection fixtures. Do not copy them inside the installer.
Push-Location $repo
try{ & "$repo\scripts\widget.ps1" }finally{ Pop-Location }
if($LASTEXITCODE){throw 'Widget fixture failed.'}
$setup=Join-Path $repo 'build\Luma-Setup-153.exe'
Assert-Clean100 ((Test-Path -LiteralPath $setup -PathType Leaf) -and !(Test-Path -LiteralPath "$repo\build\Luma-Bundle-153.exe")) 'Base installer without Playnite'
Assert-Clean100 (!(Test-Path -LiteralPath "$app\Luma.exe") -and !(Test-Path -LiteralPath $appsKey)) 'No prior installation after compilation'
$tasks='/TASKS=!mobile,!stream,!saves,!emulators,!rgb,!mando,!mando\vigembus,!mando\hidhide,!startup,!desktopicon'
$uninstaller=Join-Path $app 'unins000.exe'
try{
    Invoke-CleanSetup100 $setup "$tasks /NOCLOSEAPPLICATIONS /NORESTARTAPPLICATIONS" "$work\install.log"
    Confirm-CleanInstall100
    $profile110=Get-ItemProperty -LiteralPath HKCU:\Software\LumaPC
    Assert-Clean100 ($profile110.Edition -eq "desktop" -and $profile110.Modules -eq "") "Desktop without optional modules"
    $marker=Join-Path $app 'profile-fixture.txt'
    [IO.File]::WriteAllText($marker,'retain')
    $updateDir=Join-Path $app 'Updates\Core'
    [void][IO.Directory]::CreateDirectory($updateDir)
    [IO.File]::WriteAllText("$updateDir\pending130.txt",'interrupted')
    Invoke-CleanSetup100 $setup "$tasks /NOCLOSEAPPLICATIONS /NORESTARTAPPLICATIONS" "$work\repair.log"
    Assert-Clean100 ([IO.File]::ReadAllText($marker) -ceq 'retain') 'Repair preserves local data'
    $archived=@(Get-ChildItem $updateDir -Filter 'repair-*.txt' -File)
    Assert-Clean100 ($archived.Count -eq 1 -and [IO.File]::ReadAllText($archived[0].FullName) -eq 'interrupted' -and !(Test-Path "$updateDir\pending130.txt")) 'Repair preserves an interrupted journal outside the boot path'
    [IO.File]::Delete($archived[0].FullName)
    [IO.Directory]::Delete($updateDir)
    [IO.Directory]::Delete((Split-Path $updateDir))
    [IO.File]::Delete($marker)
    Confirm-CleanOptional100
}finally{
    if(Test-Path -LiteralPath $uninstaller -PathType Leaf){
        Invoke-CleanSetup100 $uninstaller '' "$work\uninstall.log"
    }
}
Confirm-CleanRemoval100
try{
    Invoke-CleanSetup100 $setup '/EDITION=handheld /TASKS=mobile,saves,!mando,!stream,!rgb,!emulators,!startup,!desktopicon /NOCLOSEAPPLICATIONS /NORESTARTAPPLICATIONS' "$work\portable-install.log"
    $profile110=Get-ItemProperty -LiteralPath HKCU:\Software\LumaPC
    Assert-Clean100 ($profile110.Edition -eq 'handheld' -and $profile110.Modules -eq 'mobile,saves') 'Handheld with phone and saves only'
    Assert-Clean100 ((Test-Path "$app\Modules\Saves110.ps1") -and (Test-Path "$app\Modules\Emu110Panel.xaml") -and (Test-Path "$app\Modules\Emu110Artwork.ps1") -and (Test-Path "$app\Modules\Emu110Poster.ps1") -and (Test-Path "$app\Modules\Emu110BoxArt.ps1") -and (Test-Path "$app\Modules\Emu110Pads.ps1") -and (Test-Path "$app\Modules\EmuPads\LumaEmuPads.exe") -and (Test-Path "$app\Modules\EmuPads\SDL2.dll") -and (Test-Path "$app\Modules\EmuPads\SDL3.dll") -and !(Test-Path "$app\Controller\ManbaConsola.exe") -and !(Test-Path "$app\Modules\Stream110.ps1") -and !(Test-Path "$widget\Widget")) 'Selective handheld payload'
    Confirm-CleanOptional100
}finally{
    if(Test-Path -LiteralPath $uninstaller -PathType Leaf){
        Invoke-CleanSetup100 $uninstaller '' "$work\portable-uninstall.log"
    }
}
Confirm-CleanRemoval100
Write-Host 'PASS Luma 15.3 clean installation, Game Bar rejection and silent uninstall'

# Run the bytes delivered to testers, independently of the base build above.
# Fetch only from a pinned revision. Never run on a mismatch or follow a moving channel.
$published120=Join-Path $work 'Luma-Bundle-130.exe'
& curl.exe -fsSL --proto '=https' --proto-redir '=https' --retry 3 --max-time 180 -o $published120 'https://raw.githubusercontent.com/anndreloopez012/luma-rgb/5610dbb19be46b94ea6e1aa5d73ae2585cf82109/Luma-Bundle-130.exe'
if($LASTEXITCODE){throw 'Cannot verify the published 13.0 trial.'}
$expected120='E33E8780F1396C8F09CBE3D2C5662B4FF5B1D43C64AB92AB2902F18F4C1A0E70'
Assert-Clean100 ((Get-FileHash -LiteralPath $published120).Hash -ceq $expected120) 'Exact public bundle SHA256'
$profile120=Join-Path $app 'Profiles\smart115.json'
try{
    $flags120='/EDITION=desktop /TASKS=mobile,!playnite,!mando,!stream,!rgb,!emulators,!saves,!startup,!desktopicon /NOCLOSEAPPLICATIONS /NORESTARTAPPLICATIONS'
    Invoke-CleanSetup100 $published120 $flags120 "$work\public120.log"
    Assert-Clean100 ((Get-FileHash "$app\Luma.exe").Hash -ceq 'ADE275C2DD1482EA4D0FD182E27E57E492AA3F9293302E8DE25FE6D38692BB7B') 'Public panel and mobile assets'
    Assert-Clean100 ((Get-FileHash "$app\LumaUpdate.exe").Hash -ceq '3D7315C3A6F5D663BC4D2D655C5E5BA45E5C1EF3E86539D16A04FF3AE6C2D3CD') 'Public update worker'
    Assert-Clean100 ((Get-FileHash "$app\Luma-120.ico").Hash -ceq 'F3320055CBEFBED04EA8AE4434D18BAA6EFF91AD9F1B5B8CB077E46FECBB959E') 'Public shortcut artwork'
    Assert-Clean100 ((Get-ItemProperty 'HKCU:\Software\LumaPC').Modules -eq 'mobile') 'Public mobile-only module selection'
    Assert-Clean100 (!(Test-Path "$app\GameBar") -and !(Test-Path "$app\Controller") -and !(Test-Path "$app\Integraciones\Playnite")) 'Optional modules stay out'
    [void][IO.Directory]::CreateDirectory((Split-Path $profile120))
    [IO.File]::WriteAllText($profile120,'{"fixture":"retain"}')
    Invoke-CleanSetup100 $published120 $flags120 "$work\public-repair120.log"
    Assert-Clean100 ([IO.File]::ReadAllText($profile120) -ceq '{"fixture":"retain"}') 'Public repair preserves game preferences'
    [IO.File]::Delete($profile120)
}finally{
    if(Test-Path -LiteralPath $uninstaller -PathType Leaf){Invoke-CleanSetup100 $uninstaller '' "$work\public-uninstall120.log"}
}
Confirm-CleanRemoval100
Write-Host 'PASS Luma 13.0 public candidate, phone only, repair and removal'


# Exercise the same public installer with the game modules selected, without
# installing a kernel driver, contacting a store or launching a game.
$gameFlags122='/EDITION=desktop /TASKS=mobile,mando,!mando\vigembus,!mando\hidhide,!mando\nintendo,!widgets,playnite,!playnite\download,!playnite\startup,!playnite\frontend,!playnite\legendary,!playnite\addons,!playnite\extras,emulators,saves,saves\local,!stream,!rgb,!startup,!desktopicon /NOCLOSEAPPLICATIONS /NORESTARTAPPLICATIONS'
try{
    Invoke-CleanSetup100 $published120 $gameFlags122 "$work\game122.log"
    $selected122=(Get-ItemProperty 'HKCU:\Software\LumaPC').Modules
    Assert-Clean100 ($selected122 -eq 'mobile,controllers,saves,emulators,playnite') 'Gaming modules preserved'
    foreach($file122 in 'Controller\ManbaConsola.exe','Controller\LumaFilter.exe','Controller\SDL3.dll','Controller\ViGEmClient.dll','Modules\PrepareSaves122.ps1','Modules\Emu110Panel.xaml','Integraciones\Playnite\deploy.ps1','Integraciones\Playnite\FinishDeck122.ps1','Integraciones\Playnite\PlayniteAddons.ps1','Integraciones\Playnite\package.sha256'){
        Assert-Clean100 (Test-Path -LiteralPath "$app\$file122" -PathType Leaf) "Public installer includes $file122"
    }
    $localRoot122="$app\Modules\LocalSaves"
    $saveFile122="$app\Modules\saves.json"
    $marker122="$localRoot122\.luma-volume"
    $conf122=[IO.File]::ReadAllText($saveFile122)|ConvertFrom-Json
    Assert-Clean100 ($conf122.root -eq $localRoot122 -and $conf122.volume -ceq [IO.File]::ReadAllText($marker122).Trim()) 'Default game saves match local marker'
    Assert-Clean100 ((Test-Path "$localRoot122\Partidas") -and (Test-Path "$localRoot122\PC")) 'New local saves directories'
    Assert-Clean100 (!(Get-Process -Name ManbaConsola,Luma -ErrorAction SilentlyContinue)) 'Silent mode does not launch the bridge or Hub'
    Invoke-CleanSetup100 $published120 $gameFlags122 "$work\repair122.log"
    Assert-Clean100 ($conf122.volume -ceq [IO.File]::ReadAllText($marker122).Trim()) 'Repair kept the original saves destination'
}finally{
    if(Test-Path -LiteralPath $uninstaller -PathType Leaf){Invoke-CleanSetup100 $uninstaller '' "$work\remove122.log"}
}
Assert-Clean100 ((Test-Path -LiteralPath $marker122) -and (Test-Path -LiteralPath $saveFile122)) 'Uninstall preserves the player save selection'
# Remove only the two known test files created in this disposable VM.
[IO.File]::Delete($saveFile122)
[IO.File]::Delete($marker122)
Confirm-CleanRemoval100
Write-Host 'PASS Luma 13.0 game modules, prepared saves, repair and uninstall'

# The manifest is read from the checked-out revision, never from a later
# network response. The branch is a transport only. Its bytes are untrusted
# until they match the exact file, length and SHA-256 in this revision.
function Get-PublicBundle152 {
    $channel=Get-Content -LiteralPath "$repo\updates\windows.json" -Raw | ConvertFrom-Json
    $current=$channel.current
    if($current.version -is [string] -and $current.version -ceq '13.0'){
        Assert-Clean100 ($current.files.Count -eq 1 -and $current.files[0].name -ceq 'Luma-Bundle-130.exe' -and
            $current.files[0].sha256 -eq $expected120 -and $current.files[0].size -eq (Get-Item -LiteralPath $published120).Length) 'Existing channel still points to the tested 13.0'
        Write-Host '::notice::13.0 remains current. Skipping only the two public 13.0 to 15.2 upgrade scenarios.'
        return
    }
    $branch='dist/luma-15.2-playnite-1.23.0'
    Assert-Clean100 ($current.version -is [string] -and $current.version -ceq '15.2' -and
        $current.branch -ceq $branch -and $current.files -is [array] -and $current.files.Count -eq 1) 'Expected 15.2 public channel and Deck 1.23'
    $file=$current.files[0]
    Assert-Clean100 ($file.name -ceq 'Luma-Bundle-152.exe' -and $file.sha256 -is [string] -and
        $file.sha256 -cmatch '\A[0-9a-fA-F]{64}\z' -and ($file.size -is [long] -or $file.size -is [int]) -and
        $file.size -ge 1MB -and $file.size -le 100MB) 'Expected single installer, digest and bounded length'
    $archive=Join-Path $work 'public152.zip'
    $target=Join-Path $work 'Luma-Bundle-152.exe'
    $url="https://codeload.github.com/anndreloopez012/luma-rgb/zip/refs/heads/$branch"
    & "$env:SystemRoot\System32\curl.exe" -q -fsSL --proto '=https' --proto-redir '=https' --max-filesize 134217728 --max-time 180 --retry 3 -o $archive $url
    if($LASTEXITCODE){throw 'Cannot retrieve the public 15.2 channel.'}
    $zip=[IO.Compression.ZipFile]::OpenRead($archive)
    try{
        $match=@($zip.Entries | Where-Object Name -EQ 'Luma-Bundle-152.exe')
        Assert-Clean100 ($match.Count -eq 1 -and $match[0].FullName -cmatch '\A[A-Za-z0-9_.-]+/Luma-Bundle-152\.exe\z' -and
            $match[0].Length -eq $file.size) 'One installer in the distribution root at the declared size'
        # Do not unpack arbitrary archive paths or follow links.
        $source=$match[0].Open()
        try{
            $out=[IO.File]::Open($target,'CreateNew','Write','None')
            try{
                $buffer=[byte[]]::new(65536)
                while(($n=$source.Read($buffer,0,$buffer.Length)) -gt 0){
                    if($out.Length+$n -gt $file.size){throw 'Uncompressed bundle exceeds its manifest length.'}
                    $out.Write($buffer,0,$n)
                }
            }finally{$out.Dispose()}
        }finally{$source.Dispose()}
    }finally{$zip.Dispose()}
    $bundle=Get-Item -LiteralPath $target
    Assert-Clean100 ($bundle.Length -eq $file.size -and (Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash -eq $file.sha256) 'Exact published 15.2 executable length and digest'
    $info=$bundle.VersionInfo
    Assert-Clean100 ($info.ProductName.Trim() -ceq 'Luma Hub' -and $info.CompanyName.Trim() -ceq 'Luma RGB' -and
        $info.ProductVersion.Trim() -cmatch '\A15\.2(?:\.0){0,2}\z') 'Public setup version and product metadata'
    return $target
}

function Confirm-PublicData152([hashtable]$Files,[string]$Stage){
    foreach($path in $Files.Keys){
        if((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -cne $Files[$path]){
            throw "User data changed during $Stage at $path"
        }
    }
    Write-Host "PASS $Stage preserved profiles, Deck, local saves, destination and volume marker"
}

function Confirm-PublicInstall152([string]$Edition,[string]$Modules){
    $entry=Get-ItemProperty -LiteralPath $appsKey
    $choice=Get-ItemProperty -LiteralPath 'HKCU:\Software\LumaPC'
    Assert-Clean100 ($entry.DisplayVersion -ceq '15.2' -and $entry.InstallLocation.TrimEnd('\') -eq $app -and
        $choice.Edition -ceq $Edition -and $choice.Modules -ceq $Modules) "15.2 in-place $Edition upgrade retains $Modules"
    foreach($binary in 'Luma.exe','LumaUpdate.exe'){
        Assert-Clean100 ((Get-Item -LiteralPath "$app\$binary").VersionInfo.FileVersion -ceq '15.2.0.0') "Public $binary version 15.2"
    }
    $recovery=(New-Object -ComObject WScript.Shell).CreateShortcut($safeLink)
    Assert-Clean100 ((Test-Path -LiteralPath $programLink -PathType Leaf) -and $recovery.TargetPath -eq "$app\Luma.exe" -and
        $recovery.Arguments -ceq '--seguro' -and (Test-Path -LiteralPath $uninstaller -PathType Leaf)) 'Start menu, recovery and uninstaller'
    foreach($path in "$driverRoot\HidHide","$driverRoot\ViGEmBus","$app\GameBar","$app\Rgb51","$app\Modules\Stream110.ps1",
        "$startup\Luma RGB.lnk","$desktop\Luma Hub.lnk"){
        if(Test-Path -LiteralPath $path){throw "Unexpected optional component $path"}
    }
    if(Get-Process -Name Luma,LumaUpdate,LumaPanel,OpenRGB,ManbaConsola,LumaFilter,LumaInicio -ErrorAction SilentlyContinue){
        throw 'Unexpected application launch during public update.'
    }
    if($Edition -eq 'handheld'){
        Confirm-CleanOptional100
    }else{
        $deckRoot="$app\Integraciones\Playnite\bundle"
        foreach($meta in 'LumaCollections_cdb8dca7-f890-4950-bcaf-89f29bf52d39\extension.yaml','LumaDeck_6f62a7ff-f19a-4cb7-89ab-fdd880056721\theme.yaml'){
            Assert-Clean100 ('Version: 1.23.0' -cin (Get-Content -LiteralPath "$deckRoot\$meta")) "Public Deck 1.23.0 $meta"
        }
        Assert-Clean100 ((Test-Path -LiteralPath "$app\Controller\ManbaConsola.exe" -PathType Leaf) -and
            (Test-Path -LiteralPath "$app\Modules\Emulators110.ps1" -PathType Leaf)) 'Selected controller and emulator payloads'
    }
}

function Test-PublicUpgrade152([string]$Candidate,[ValidateSet('desktop','handheld')][string]$Edition){
    $prefix=Join-Path $work "public152-$Edition"
    $initial=$gameFlags122
    $modules='mobile,controllers,saves,emulators,playnite'
    if($Edition -eq 'handheld'){
        $initial='/EDITION=handheld /TASKS=mobile,saves,saves\local,!widgets,!mando,!playnite,!emulators,!stream,!rgb,!startup,!desktopicon /NOCLOSEAPPLICATIONS /NORESTARTAPPLICATIONS'
        $modules='mobile,saves'
    }
    # Preserve the old edition and module selection via Inno's UsePreviousTasks.
    # Explicitly prohibit downloads, driver installation and optional services.
    $upgrade='/MERGETASKS=!playnite\download,!playnite\legendary,!playnite\addons,!playnite\extras,!playnite\startup,!mando\vigembus,!mando\hidhide,!mando\nintendo,!stream,!rgb,!widgets,!startup,!desktopicon /NOCLOSEAPPLICATIONS /NORESTARTAPPLICATIONS'
    $fixture=@{
        "$app\Profiles\smart115.json"='{"fixture":"15.2","enabled":false}'
        "$app\Audio\profiles113.json"='{"fixture":"audio"}'
        "$app\Hub\Local\Deck-PC.json"='{"revision":7,"favorites":["fixture"]}'
        "$app\Modules\LocalSaves\Partidas\upgrade-fixture.sav"="fixture-$Edition"
    }
    $hashes=@{}
    try{
        Invoke-CleanSetup100 $published120 $initial "$prefix-original.log"
        $before=Get-ItemProperty -LiteralPath 'HKCU:\Software\LumaPC'
        Assert-Clean100 ((Get-ItemProperty -LiteralPath $appsKey).DisplayVersion -ceq '13.0' -and
            $before.Edition -ceq $Edition -and $before.Modules -ceq $modules) "Public 13.0 baseline for $Edition"
        foreach($path in $fixture.Keys){
            if(Test-Path -LiteralPath $path){throw "Unexpected preexisting test data at $path"}
            [void][IO.Directory]::CreateDirectory((Split-Path $path -Parent))
            [IO.File]::WriteAllText($path,$fixture[$path])
        }
        foreach($path in @($fixture.Keys)+@($saveFile122,$marker122)){
            $hashes[$path]=(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
        }
        Invoke-CleanSetup100 $Candidate $upgrade "$prefix-upgrade.log"
        Confirm-PublicInstall152 $Edition $modules
        Confirm-PublicData152 $hashes "$Edition upgrade"
        # Exercise actual repair of a missing managed file in this disposable VM.
        $worker=Join-Path $app 'LumaUpdate.exe'
        $workerHash=(Get-FileHash -LiteralPath $worker -Algorithm SHA256).Hash
        Remove-Item -LiteralPath $worker
        Invoke-CleanSetup100 $Candidate $upgrade "$prefix-repair.log"
        Assert-Clean100 ((Get-FileHash -LiteralPath $worker -Algorithm SHA256).Hash -ceq $workerHash) 'Repair restored the exact missing update worker'
        Confirm-PublicInstall152 $Edition $modules
        Confirm-PublicData152 $hashes "$Edition repair"
    }finally{
        if(Test-Path -LiteralPath $uninstaller -PathType Leaf){Invoke-CleanSetup100 $uninstaller '' "$prefix-remove.log"}
    }
    Confirm-PublicData152 $hashes "$Edition uninstall"
    # Only the known data files created above may remain. Remove the fixtures
    # after comparing their hashes so the independent cleanup audit can run.
    foreach($path in $hashes.Keys){Remove-Item -LiteralPath $path}
    Confirm-CleanRemoval100
    Write-Host "PASS public 13.0 -> 15.2 $Edition, repair and removal with preserved data"
}

$published152=Get-PublicBundle152
if($published152){
    Test-PublicUpgrade152 $published152 desktop
    Test-PublicUpgrade152 $published152 handheld
}
