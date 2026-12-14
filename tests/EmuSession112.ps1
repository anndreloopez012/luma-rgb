# Synthetic sessions only. No host bridge, physical input or real emulators.
$ErrorActionPreference='Stop'
$base=Join-Path ([IO.Path]::GetTempPath()) ('luma-session-'+[guid]::NewGuid().ToString('N'))
function Check-Session112($Ok,[string]$Reason){if(!$Ok){throw $Reason}}
try{
    [void][IO.Directory]::CreateDirectory($base)
    $src=Join-Path (Split-Path $PSScriptRoot -Parent) 'installer'
    Copy-Item "$src\Emu110*","$src\SaveVolume110.ps1" $base
    . "$base\Emu110Core.ps1"
    # Isolate the test events from any production bridge in a developer session.
    $private=[guid]::NewGuid().ToString('N')
    $source=[IO.File]::ReadAllText("$base\Emu110Pads.ps1").Replace('Local\Luma.Emulator','Local\'+$private)
    [IO.File]::WriteAllText("$base\Emu110Pads.ps1",$source,[Text.UTF8Encoding]::new($true))
    . "$base\Emu110Pads.ps1"
    $mapping='a:b0,b:b1,x:b2,y:b3,back:b4,guide:b5,start:b6,leftstick:b7,rightstick:b8,leftshoulder:b9,rightshoulder:b10,dpup:b11,dpdown:b12,dpleft:b13,dpright:b14,leftx:a0,lefty:a1,rightx:a2,righty:a3,lefttrigger:a4,righttrigger:a5'
    function Read-EmuBridge112 {return $null}
    function Get-EmuVisible112($driver){
        foreach($n in 0,1){[pscustomobject]@{name='test';guid='0300ab12000000000000000000000000';index=$n;player=$n;port=$n;motion=$true;mapping=$mapping;xinput=-1}}
    }
    Set-EmuPadMode112 switch $true $true
    $start=[Diagnostics.ProcessStartInfo]::new()
    $start.WorkingDirectory=$base;$start.UseShellExecute=$false
    $cfg=New-EmuFolder "$base\user\config"
    $ini="$cfg\qt-config.ini"
    [IO.File]::WriteAllText($ini,"[Controls]"+[Environment]::NewLine+"player_0_connected=false"+[Environment]::NewLine)
    $before=(Get-FileHash $ini).Hash
    $session=Enter-EmuPads112 (Get-EmuProfile switch) 'test.nsp' $start
    try{
        $content=[IO.File]::ReadAllText($ini)
        Check-Session112 ($session.count -eq 2 -and $session.route -eq 'switch' -and $content -match 'player_1_button_a=.*port:1,.*button:0' -and $content -match 'player_2_connected=false') 'Switch two players'
        $denied=$false
        try{Enter-EmuPads112 (Get-EmuProfile switch) 'test.nsp' $start}catch{$denied=$true}
        Check-Session112 $denied 'Simultaneous launch'
    }finally{Exit-EmuPads112 $session}
    Check-Session112 ($before -eq (Get-FileHash $ini).Hash) 'Restore'
    foreach($id in 'ps1','ps2','ps3','ps4'){Check-Session112 ((Get-EmuRoute112 $id) -eq 'ps') $id}
    $profiles=New-EmuFolder "$script:EmuData\Profiles"
    foreach($id in 'gamecube','ps1','gba'){
        $profile=Join-Path $profiles "$id.cfg"
        [IO.File]::WriteAllText($profile,'input_joypad_driver = "sdl2"')
        $start.Arguments='"--appendconfig" "'+$profile+'"'
        $session=Enter-EmuPads112 (Get-EmuProfile $id) 'test.zip' $start
        try{Check-Session112 ($session.count -eq 2 -and $start.Arguments.Contains($session.retro) -and [IO.File]::Exists($session.retro)) 'RetroArch overlay'}
        finally{Exit-EmuPads112 $session}
        Check-Session112 (![IO.File]::Exists($session.retro)) 'Clean up'
    }
    Set-EmuPadMode112 ps2 $false $true
    Check-Session112 (!(Enter-EmuPads112 (Get-EmuProfile ps2) 'test.iso' $start) -and (Get-EmuPadMode112 'switch').auto) 'Manual per system'
    function Get-EmuVisible112($driver){return}
    $session=Enter-EmuPads112 (Get-EmuProfile switch) 'test.nsp' $start
    try{Check-Session112 (!$session.count -and !$session.eden) 'No pads, keep keyboard'}
    finally{Exit-EmuPads112 $session}
    'PASS emulator sessions, manual preference, guard, keyboard and restoration'
}finally{
    $directory=[IO.DirectoryInfo]::new($base)
    if($directory.Parent.FullName.TrimEnd('\') -eq [IO.Path]::GetTempPath().TrimEnd('\') -and $directory.Name -match '^luma-session-[0-9a-f]{32}$'){
        Remove-Item -LiteralPath $base -Recurse -Force
    }
}
