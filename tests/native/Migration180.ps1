#requires -Version 7.0
[CmdletBinding()]
param([switch]$Installed179)
$ErrorActionPreference='Stop'
if(!$IsWindows){throw 'Windows shortcuts required'}
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$revision188=& "$repo\integrations\native\Revision188.ps1"
$engine="$repo\integrations\native\Migration180.ps1"
# No Windows profile, real startup path or real executable is accessed during
# local tests. Only the install job can restart its verified candidate bytes.
if($Installed179){
    if($env:GITHUB_ACTIONS -cne 'true' -or $env:RUNNER_ENVIRONMENT -cne 'github-hosted' -or
        $env:RUNNER_OS -cne 'Windows' -or $env:RUNNER_ARCH -cne 'X64' -or
        $env:GITHUB_REPOSITORY -ine 'anndreloopez012/luma-rgb' -or $env:GITHUB_RUN_ID -notmatch '^[1-9]\d+$' -or
        $env:GITHUB_WORKFLOW -cne 'Luma native lab' -or $env:GITHUB_JOB -cne 'clean' -or
        $env:GITHUB_REF -cne 'refs/heads/experiment/paridad-clasica-160' -or
        $env:GITHUB_EVENT_NAME -notin 'push','workflow_dispatch' -or $env:GITHUB_WORKSPACE -ine $repo -or
        [Environment]::OSVersion.Version.Build -ne 20348 -or ![Environment]::Is64BitProcess -or
        !('LibraryProbe179' -as [type])){throw 'CI installer job only'}
    $installed=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'LumaPC'
    $registration=Get-ItemProperty -LiteralPath 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\LumaRGB.NativeCandidate179_is1'
    if($registration.DisplayVersion -cne "16.0-preview.$revision188" -or $registration.InstallLocation.TrimEnd('\') -ine $installed -or
       (Get-Process -Name 'Playnite*',Luma,ManbaConsola -ErrorAction SilentlyContinue)){throw 'Expected the stopped VM candidate'}
}
$folder="$repo\build\migration-180"
foreach($dir in "$repo\build",$folder){
    if(!(Test-Path -LiteralPath $dir)){[void](New-Item -ItemType Directory -Path $dir)}
    if((Get-Item -LiteralPath $dir -Force).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected lab path'}
}
function Require-Migration180([bool]$Condition,[string]$Label){
    if(!$Condition){throw "Migration failure: $Label"}
    Write-Host "PASS migration: $Label"
}
function New-Fixture180([switch]$Live){
    $id=[guid]::NewGuid().ToString('N')
    $base="$folder\$id"
    $old="$base\Legacy"
    $boot="$base\Startup\Luma Consola.lnk"
    [void](New-Item -ItemType Directory -Path $base)
    foreach($part in 'Startup','Payload','Legacy\Hub\Local','Legacy\Preview','Legacy\Console','Legacy\Integraciones\Playnite'){
        [void][IO.Directory]::CreateDirectory("$base\$part")
    }
    [IO.File]::WriteAllText("$base\owner.txt",$id)
    $bridge="$old\Integraciones\Playnite\LumaInicio.exe"
    [IO.File]::WriteAllText($bridge,'Legacy startup fixture')
    [IO.File]::WriteAllText("$old\Luma.exe",'Legacy desktop fixture')
    [IO.File]::WriteAllText("$old\Console\players120.json",'{"version":1,"active":1,"players":[{},{}]}')
    [IO.File]::WriteAllText("$old\Hub\Local\jugador-activo160.txt",'1')
    [IO.File]::WriteAllText("$old\Hub\Local\private.txt",'Never copy me')
    foreach($i in 1..8){
        $dest=if($i -eq 1){"$old\Hub\Local\biblioteca-local159.json"}elseif($i -le 4){"$old\Hub\Local\jugador-$i-160.json"}else{"$old\Preview\player-$i.json"}
        $key="steam_$i"
        $state=@{favorites=@($key);recent=@($key);history=@{$key=@{seconds=100*$i}}}
        [IO.File]::WriteAllText($dest,($state|ConvertTo-Json -Depth 4 -Compress))
        $marks=@{version=1;seat=$i-1;progress=@{$key=1};modes=@{$key=3}}
        [IO.File]::WriteAllText("$old\Preview\collections-$i.json",($marks|ConvertTo-Json -Compress))
    }
    $lnk=(New-Object -ComObject WScript.Shell).CreateShortcut($boot)
    $lnk.TargetPath=$bridge;$lnk.Arguments='--inicio';$lnk.Description="Original $id";$lnk.Save()
    $payload=@{}
    foreach($file in 'Luma.exe LumaUpdate.exe SharpDX.dll SharpDX.Direct3D11.dll SharpDX.DXGI.dll NAudio.dll QRCoder.dll Microsoft.Web.WebView2.Core.dll Microsoft.Web.WebView2.Wpf.dll WebView2Loader.dll'.Split(' ')){
        $dest="$base\Payload\$file"
        if($Live){
            if(!$Installed179){throw 'Missing VM guard'}
            [IO.File]::Copy("$installed\$file",$dest)
        }else{[IO.File]::WriteAllText($dest,"Not executable - $id - $file")}
        $payload[$file]=(Get-FileHash -LiteralPath $dest).Hash
    }
    $snapshot=@{}
    foreach($file in Get-ChildItem -LiteralPath $old -File -Recurse){$snapshot[$file.FullName]=(Get-FileHash -LiteralPath $file.FullName).Hash}
    @{id=$id;base=$base;boot=$boot;before=(Get-FileHash -LiteralPath $boot).Hash;payload=$payload;snapshot=$snapshot}
}
function Assert-Original180($case){
    if((Get-FileHash -LiteralPath $case.boot).Hash -ne $case.before){throw 'Shortcut bytes not restored'}
    foreach($item in $case.snapshot.Keys){
        if((Get-FileHash -LiteralPath $item).Hash -ne $case.snapshot[$item]){throw 'Original was modified'}
    }
}
function Test-Window180([string]$Path,[string]$Arguments){
    if(!$Installed179 -or $Path -ine "$($case.base)\Native\Luma.exe" -or $Arguments -cne '--biblioteca-luma' -or
        (Get-FileHash -LiteralPath $Path).Hash -ne $case.payload['Luma.exe']){throw 'Refusing an unverified launch'}
    $test=Start-Process -FilePath $Path -WorkingDirectory (Split-Path $Path -Parent) -ArgumentList $Arguments -WindowStyle Hidden -PassThru
    try{
        $deadline=[DateTime]::UtcNow.AddSeconds(35)
        do{
            Start-Sleep -Milliseconds 350
            $test.Refresh()
            if($test.HasExited){throw 'The migrated desktop exited'}
            $ready=[LibraryProbe179]::Ready($test.Id)
        }until($ready -or [DateTime]::UtcNow -gt $deadline)
        if(!$ready -or $test.Path -ine $Path -or ($test.Modules|Where-Object ModuleName -like 'Playnite*')){throw 'Migrated library not healthy'}
        Start-Sleep -Milliseconds 900
        return (!$test.HasExited -and [LibraryProbe179]::Ready($test.Id))
    }finally{
        if(!$test.HasExited -and $test.Path -ieq $Path){
            [void]$test.CloseMainWindow()
            if(!$test.WaitForExit(3000)){$test.Kill();if(!$test.WaitForExit(5000)){throw 'Test tray still running'}}
        }
    }
}

# Exercise the journal on real .lnk files, with inert payloads on a local PC.
$case=New-Fixture180 -Live:$Installed179
$probe=if($Installed179){{param($exe,$arguments) Test-Window180 $exe $arguments}}else{
    {param($exe,$arguments) ($exe -ieq "$($case.base)\Native\Luma.exe" -and $arguments -ceq '--biblioteca-luma')}
}
$result=& $engine -Trial $case.id -Action Try -Expected $case.payload -CheckWindow $probe
Require-Migration180 ($result -ceq 'Verified' -and (Get-FileHash -LiteralPath $case.boot).Hash -ne $case.before) 'atomic cutover to the verified native directory'
if($Installed179){Write-Host 'PASS migration: restarted the installed candidate in a separate directory and verified the library window twice'}
$preview="$($case.base)\Native\Preview"
$prefs=Get-Content -Raw -LiteralPath "$preview\players.json"|ConvertFrom-Json
Require-Migration180 ($prefs.seat -eq 1 -and !(Test-Path -LiteralPath "$preview\private.txt")) 'active player restored without Hub secrets'
foreach($i in 1..8){
    $state=Get-Content -Raw -LiteralPath "$preview\player-$i.json"|ConvertFrom-Json -AsHashtable
    $marks=Get-Content -Raw -LiteralPath "$preview\collections-$i.json"|ConvertFrom-Json -AsHashtable
    $key="steam_$i"
    if($state.favorites.Count -ne 1 -or $state.favorites[0] -ne $key -or $state.history[$key].seconds -ne 100*$i -or
        $marks.seat -ne ($i-1) -or $marks.modes[$key] -ne 3){throw "Profile mismatch for seat $i"}
}
Require-Migration180 ((& $engine -Trial $case.id -Action Recover) -ceq 'Verified') 'eight independent histories and stable commit'
[IO.File]::WriteAllText("$preview\player-1.json",'{"favorites":[]}')
Require-Migration180 ((& $engine -Trial $case.id -Action Recover) -ceq 'Verified') 'player edits do not invalidate the executable manifest'
Require-Migration180 ((& $engine -Trial $case.id -Action Restore) -ceq 'Restored') 'manual rollback keeps candidate changes separate'
Assert-Original180 $case
Require-Migration180 ((& $engine -Trial $case.id -Action Restore) -ceq 'Original') 'repeat undo does not overwrite data'
foreach($fault in 'no-window','exception','bad-payload','profile-conflict','wrong-owner','other-startup','foreign-target','altered-after-start'){
    $case=New-Fixture180
    $base=$case.base
    $check={throw 'Unexpected probe'}
    switch($fault){
        'no-window' {$check={$false};$reason='Native window did not respond'}
        'exception' {$check={throw 'Simulated failure'};$reason='Simulated failure'}
        'bad-payload' {[IO.File]::WriteAllText("$base\Payload\Luma.exe",'mismatch');$reason='Payload checksum mismatch'}
        'profile-conflict' {[IO.File]::Copy("$base\Legacy\Preview\player-5.json","$base\Legacy\Preview\player-1.json");$reason='Conflicting profile'}
        'wrong-owner' {
            $wrong="$base\Legacy\Preview\collections-2.json"
            [IO.File]::WriteAllText($wrong,'{"version":1,"seat":7}')
            $case.snapshot[$wrong]=(Get-FileHash -LiteralPath $wrong).Hash
            $reason='Collection owner mismatch'
        }
        'other-startup' {[IO.File]::WriteAllText("$base\Startup\Luma RGB.lnk",'foreign');$reason='Other startup'}
        'foreign-target' {
            $link=(New-Object -ComObject WScript.Shell).CreateShortcut($case.boot)
            $link.TargetPath="$base\Legacy\other.exe";$link.Save()
            $case.before=(Get-FileHash -LiteralPath $case.boot).Hash
            $reason='Unrecognized startup shortcut'
        }
        'altered-after-start' {$check={param($image) [IO.File]::WriteAllText($image,'corrupt');$true};$reason='Native payload changed'}
    }
    $message=''
    try{[void](& $engine -Trial $case.id -Action Try -Expected $case.payload -CheckWindow $check)}catch{$message=$_.Exception.Message}
    Require-Migration180 ($message.StartsWith($reason)) "protect original on $fault"
    Assert-Original180 $case
}
$case=New-Fixture180
$lockStream=[IO.File]::Open("$($case.base)\switch.lock",'CreateNew','ReadWrite','None')
try{
    $locked=$false
    try{[void](& $engine -Trial $case.id -Action Try -Expected $case.payload -CheckWindow {$true})}catch{$locked=$true}
    Require-Migration180 ($locked -and !(Test-Path -LiteralPath "$($case.base)\Native")) 'hold off a second migration until lock release'
    Assert-Original180 $case
}finally{$lockStream.Dispose()}
$case=New-Fixture180
[void](& $engine -Trial $case.id -Action Try -Expected $case.payload -CheckWindow {$true})
# Reproduce an interruption exactly after ReplaceFile and before the commit.
[IO.File]::Move("$($case.base)\verified.txt","$($case.base)\interrupted.fixture")
Require-Migration180 ((& $engine -Trial $case.id -Action Recover) -ceq 'Restored') 'uncommitted interruption recovered'
Assert-Original180 $case
$case=New-Fixture180
$base=$case.base
$lnk=(New-Object -ComObject WScript.Shell).CreateShortcut($case.boot)
$lnk.TargetPath="$base\Legacy\Luma.exe";$lnk.Arguments='--biblioteca-luma';$lnk.Save()
$case.before=(Get-FileHash -LiteralPath $case.boot).Hash
$prefs=@{seat=7;avatars=@(7..0);localOnly=@($false)*8;favoritesFirst=@($true)*8}
[IO.File]::WriteAllText("$base\Legacy\Preview\players.json",($prefs|ConvertTo-Json -Compress))
[void](& $engine -Trial $case.id -Action Try -Expected $case.payload -CheckWindow {$true})
Require-Migration180 ((Get-FileHash -LiteralPath "$base\Legacy\Preview\players.json").Hash -eq
    (Get-FileHash -LiteralPath "$base\Native\Preview\players.json").Hash) 'existing eight-seat preferences take priority'
[IO.File]::WriteAllText("$base\Native\WebView2Loader.dll",'tampered fixture')
Require-Migration180 ((& $engine -Trial $case.id -Action Recover) -ceq 'Restored') 'recover changed native library after a committed restart'
Assert-Original180 $case
$case=New-Fixture180
[void](& $engine -Trial $case.id -Action Try -Expected $case.payload -CheckWindow {$true})
[IO.File]::WriteAllText("$($case.base)\Legacy\Luma.exe",'different executable')
$message=''
try{[void](& $engine -Trial $case.id -Action Restore)}catch{$message=$_.Exception.Message}
Require-Migration180 ($message.StartsWith('Original executable changed') -and
    (Get-FileHash -LiteralPath $case.boot).Hash -ne $case.before) 'refuse a changed rollback executable'
$case=New-Fixture180
[void](& $engine -Trial $case.id -Action Try -Expected $case.payload -CheckWindow {$true})
[IO.File]::WriteAllText($case.boot,'external')
$message=''
try{[void](& $engine -Trial $case.id -Action Restore)}catch{$message=$_.Exception.Message}
Require-Migration180 ($message.StartsWith('The startup shortcut was edited externally') -and
    [IO.File]::ReadAllText($case.boot) -ceq 'external') 'concurrent edits are never replaced'
