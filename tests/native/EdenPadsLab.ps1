#requires -Version 7.0
[CmdletBinding()]
param([switch]$Installed)
# Exercise the actual Luma mapping and recovery code in a unique local folder.
# -Installed additionally verifies the two binaries offline. Never execute an
# emulator, connect to a bridge, enumerate devices or use the real user folder.
$ErrorActionPreference='Stop'
if(!$IsWindows){throw 'Windows required.'}
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$driver=Join-Path $repo 'installer\Emu110EdenPads.ps1'
$base=Join-Path $repo 'build'
function Test-LumaOfflinePath([string]$Path){
    if($Path -notmatch '^[A-Za-z]:\\'){throw 'A local path is required.'}
    $cur=Get-Item -LiteralPath $Path
    while($cur){
        if($cur.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected link.'}
        if($cur.PSIsContainer){$cur=$cur.Parent}else{$cur=$cur.Directory}
    }
}
Test-LumaOfflinePath $base
Test-LumaOfflinePath $driver
if($Installed){
    $module=Join-Path $env:LOCALAPPDATA 'LumaPC\Modules'
    $file=Join-Path $module 'EmuData\Cache\eden.zip'
    $lock=Join-Path $repo 'installer\Emu110.lock.json'
    Test-LumaOfflinePath $lock
    Test-LumaOfflinePath $file
    $package=(Get-Content -LiteralPath $lock -Raw|ConvertFrom-Json).packages.eden
    if($package.sha256 -notmatch '^[0-9a-f]{64}$' -or $package.url -notmatch '/v(\d+\.\d+\.\d+)/'){throw 'Invalid Eden lock.'}
    $version=$Matches[1]
    $stream=[IO.File]::OpenRead($file)
    try{
        if($stream.Length -gt 512MB -or (Get-FileHash -InputStream $stream -Algorithm SHA256).Hash -ne $package.sha256){throw 'Eden ZIP mismatch.'}
        $stream.Position=0
        $archive=[IO.Compression.ZipArchive]::new($stream,[IO.Compression.ZipArchiveMode]::Read)
        try{
            foreach($name in 'eden-cli.exe','eden.exe'){
                $installedFile=Join-Path $module "EmuData\Engines\eden\$name"
                Test-LumaOfflinePath $installedFile
                $entry=@($archive.Entries|Where-Object FullName -CEQ $name)
                if($entry.Count -ne 1 -or $entry[0].Length -lt 1MB -or $entry[0].Length -gt 128MB){throw 'Unexpected archive entry.'}
                $part=$entry[0].Open()
                try{$hash=(Get-FileHash -InputStream $part -Algorithm SHA256).Hash}finally{$part.Dispose()}
                if((Get-FileHash -LiteralPath $installedFile).Hash -ne $hash){throw "Installed $name differs from the pinned package."}
            }
        }finally{$archive.Dispose()}
    }finally{$stream.Dispose()}
    Write-Host "PASS Eden $version CLI and GUI match the pinned SHA-256 archive. Binaries were not started."
    $installedDriver=Join-Path $module 'Emu110EdenPads.ps1'
    Test-LumaOfflinePath $installedDriver
    $same=(Get-FileHash -LiteralPath $installedDriver).Hash -eq (Get-FileHash -LiteralPath $driver).Hash
    Write-Host "Installed mapping script matches the source byte for byte: $same"
}
. $driver
$lab=Join-Path $base ('eden-pads-'+[guid]::NewGuid().ToString('N'))
[void](New-Item -Path $lab -ItemType Directory)
$ini=Join-Path $lab 'qt-config.ini'
$title='010000000000F000'
$custom=Get-EdenCustomPath112 $ini $title
[void](New-Item -Path (Split-Path $custom -Parent) -ItemType Directory)
$before="[Controls]`nplayer_0_connected=false`nplayer_0_button_a=previous`n[UI]`nvolume=80`n"
$profile="[Controls]`nplayer_0_profile_name=home`nplayer_1_profile_name=guest`n[Audio]`nvolume=75`n"
[IO.File]::WriteAllText($ini,$before)
[IO.File]::WriteAllText($custom,$profile)
function New-EdenLabPad([int]$Port,[bool]$Letters){
    [pscustomobject]@{
        port=$Port;guid='0300abcd7e0500000920000000000000';motion=$true;letters112=$Letters
        mapping='a:b0,b:b1,x:b2,y:b3,back:b4,start:b5,leftstick:b6,rightstick:b7,leftshoulder:b8,rightshoulder:b9,dpup:h0.1,dpright:h0.2,dpdown:h0.4,dpleft:h0.8,leftx:a0,lefty:a1,rightx:a2,righty:a3,lefttrigger:a4,righttrigger:a5'
    }
}
$script:checks=0
function Assert-EdenLab([bool]$Value,[string]$Event){
    if(!$Value){throw "Eden lab: $Event"}
    $script:checks++
}
foreach($seats in 2,8){
    foreach($letters in $false,$true){
        $pads=@(for($i=0;$i -lt $seats;$i++){New-EdenLabPad $i $letters})
        $session=Set-LumaEdenPads -ConfigPath $ini -Pads $pads -TitleId $title
        try{
            $mapped=[IO.File]::ReadAllLines($ini)
            Assert-EdenLab ($session.Count -eq $seats) 'player count'
            Assert-EdenLab (([IO.File]::ReadAllLines($custom) -match '^player_\d_profile_name=$').Count -eq 8) 'title inherits bindings'
            for($i=0;$i -lt 8;$i++){
                $prefix="player_$($i)_"
                $on=($i -lt $seats).ToString().ToLowerInvariant()
                Assert-EdenLab ($mapped -contains ($prefix+"connected=$on")) 'active seat'
                if($i -ge $seats){continue}
                $device='"engine:sdl,port:'+$i+',guid:030000007e0500000920000000000000,'
                $button=if($letters){0}else{1}
                Assert-EdenLab ($mapped -contains ($prefix+'button_a='+$device+'button:'+$button+'"')) 'face button mapping'
                Assert-EdenLab ($mapped -contains ($prefix+'motionleft='+$device+'motion:0"')) 'gyroscope mapping'
                $bindings=@($mapped|Where-Object {$_.StartsWith($prefix) -and $_.Contains('engine:sdl')})
                Assert-EdenLab ($bindings.Count -ge 24 -and @($bindings|Where-Object {!$_.Contains($device)}).Count -eq 0) 'all bindings stay on one port'
            }
            [IO.File]::WriteAllText($ini,[IO.File]::ReadAllText($ini).Replace('volume=80','volume=90'))
        }finally{
            if($letters){
                # An interrupted launcher leaves a journal but releases its lease.
                $session.Lease.Dispose()
                Set-LumaEdenPads -ConfigPath $ini
            }else{Restore-LumaEdenPads -Session $session}
        }
        Assert-EdenLab ([IO.File]::ReadAllText($ini) -ceq $before.Replace('volume=80','volume=90')) 'global restore preserves other settings'
        Assert-EdenLab ([IO.File]::ReadAllText($custom) -ceq $profile) 'title restore'
        Assert-EdenLab (!(Test-Path -LiteralPath "$ini.luma-pads112.json")) 'no stale journal'
        [IO.File]::WriteAllText($ini,$before)
    }
}
$duplicate=New-EdenLabPad 0 $false
$duplicate.guid=$duplicate.guid.Replace('abcd','ffff')
$denied=$false
try{[void](Get-EdenControls112 @($pads[0],$duplicate))}catch{$denied=$_.Exception.Message.Contains('mismo mando SDL')}
Assert-EdenLab $denied 'duplicated device after GUID normalization'
$denied=$false
try{[void](Get-EdenControls112 ($pads+@((New-EdenLabPad 8 $true))))}catch{$denied=$_.Exception.Message.Contains('ocho jugadores')}
Assert-EdenLab $denied 'ninth seat'
Write-Host "PASS $script:checks Eden mapping checks. Synthetic 2/8 players, duplicate refusal, title and global restoration after normal or interrupted shutdown."
