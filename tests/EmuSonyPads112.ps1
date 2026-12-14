#requires -Version 5.1
# Synthetic SDL devices and temporary portable profiles only.
[CmdletBinding()]param()
$ErrorActionPreference='Stop'
$src=Join-Path (Split-Path $PSScriptRoot -Parent) 'installer'
. (Join-Path $src 'SaveVolume110.ps1')
. (Join-Path $src 'Emu110SonyPads.ps1')
$base=Join-Path ([IO.Path]::GetTempPath()) ('sony-pad-112-'+[guid]::NewGuid().ToString('N'))
$script:checks=0
function Get-EmuExe($E){return Join-Path $base ($E.id+'\test.exe')}
function Assert-Sony112($Condition,[string]$Why){if(!$Condition){throw $Why};$script:checks++}
function New-SonyStart112([string]$Arguments){
    $s=[Diagnostics.ProcessStartInfo]::new()
    $s.UseShellExecute=$false
    $s.Arguments=$Arguments
    $s.EnvironmentVariables.Remove('RPCS3_CONFIG_DIR')
    $s.EnvironmentVariables.Remove('SDL_GAMECONTROLLERCONFIG')
    return $s
}
try{
    $ps2=@{id='ps2'};$ps3=@{id='ps3'};$ps4=@{id='ps4'}
    $guid='030000004c050000c405000000010000'
    $map=$guid+',Wireless Controller,a:b0,b:b1,x:b2,y:b3,platform:Windows,'
    $pads=@(0..7|ForEach-Object {[pscustomobject]@{guid=$guid;name="O'Brien: Gamepad";index=$_;player=-1;port=$_;mapping=$map;xinput=-1}})
    $two=$pads[0..1]
    $s=New-SonyStart112 '"-batch" "-fullscreen" "--" "G:\test.iso"'
    Assert-Sony112 ($null -eq (Enter-EmuSonyPads112 @{id='ps1'} $two $s)) 'PS1 belongs to RetroArch'
    Assert-Sony112 ($null -eq (Enter-EmuSonyPads112 $ps2 @() $s)) 'no pads'
    $ini=Join-Path $base 'ps2\inis\PCSX2.ini'
    $original=[char]0xfeff+(@('[UI]','SettingsVersion = 1','[Pad1]','Cross = Keyboard/X','[InputSources]','SDL = false','DInput = true','[Pad]','MultitapPort1 = false','PointerXScale = 6','[Pad2]','Type = None','[Folders]','MemoryCards = F:\Partidas José') -join [Environment]::NewLine)
    Set-EmuSonyFile112 $ini $original -New
    $two[0].player=2
    $ctx=Enter-EmuSonyPads112 $ps2 $two $s
    $active=Get-EmuSonyFile112 $ini
    Assert-Sony112 ($active.Contains('Cross = SDL-2/FaceSouth') -and $active.Contains('Square = SDL-1/FaceWest')) 'player ID, fallback index and buttons'
    Assert-Sony112 ($active.Contains('R2 = SDL-1/+RightTrigger') -and $active.Contains('LUp = SDL-2/-LeftY')) 'axes'
    Assert-Sony112 ($active.Contains('SmallMotor = SDL-1/SmallMotor') -and $active.Contains('LargeMotor = SDL-2/LargeMotor')) 'rumble'
    Assert-Sony112 (!$active.Contains('Keyboard/X') -and $active.Contains('MemoryCards = F:\Partidas José')) 'preserve folders'
    Assert-Sony112 ($active.Contains('DInput = true') -and $active.Contains('PointerXScale = 6') -and $active.Contains('SDL = true') -and !$active.Contains('SDL = false')) 'keep other input sources'
    Assert-Sony112 ($s.EnvironmentVariables['SDL_GAMECONTROLLERCONFIG'] -ceq $map) 'one mapping per GUID'
    Exit-EmuSonyPads112 $ctx
    Exit-EmuSonyPads112 $ctx
    Assert-Sony112 ((Get-EmuSonyFile112 $ini).Equals($original,[StringComparison]::Ordinal) -and ![IO.File]::Exists($ini+'.LumaPads112')) 'exact BOM and line endings, idempotent exit'
    Assert-Sony112 ($null -eq $s.EnvironmentVariables['SDL_GAMECONTROLLERCONFIG']) 'restore child SDL hints'
    $two[0].player=-1
    $ctx=Enter-EmuSonyPads112 $ps2 $pads[0..3] $s
    $active=Get-EmuSonyFile112 $ini
    Assert-Sony112 ($active.Contains('MultitapPort1 = true') -and $active.Contains('[Pad5]') -and !$active.Contains('[Pad2]')) 'ports 1A..1D'
    Set-EmuSonyFile112 $ini ($active+[Environment]::NewLine+'[Graphics]'+[Environment]::NewLine+'Upscale = 3')
    Exit-EmuSonyPads112 $ctx
    $after=Get-EmuSonyFile112 $ini
    Assert-Sony112 ($after.Contains('Upscale = 3') -and $after.Contains('Cross = Keyboard/X') -and !$after.Contains('FaceSouth')) 'restore inputs, retain other changes'
    $ctx=Enter-EmuSonyPads112 $ps2 $pads $s
    Assert-Sony112 ((Get-EmuSonyFile112 $ini).Contains('MultitapPort2 = true')) 'eight slots'
    # Simulate a launcher crash. The next invocation restores even if no pad is present.
    $s=New-SonyStart112 ''
    Enter-EmuSonyPads112 $ps2 @() $s
    Assert-Sony112 ((Get-EmuSonyFile112 $ini).Contains('Cross = Keyboard/X') -and ![IO.File]::Exists($ini+'.LumaPads112')) 'crash recovery'
    $wizard=$original.Replace('SettingsVersion = 1','SettingsVersion = 1'+[Environment]::NewLine+'SetupWizardIncomplete = true')
    Set-EmuSonyFile112 $ini $wizard
    $ctx=Enter-EmuSonyPads112 $ps2 $two $s
    Assert-Sony112 ((Get-EmuSonyFile112 $ini) -ceq $wizard -and !$ctx.ini) 'respect wizard'
    Exit-EmuSonyPads112 $ctx
    $cli='"--no-gui" "--fullscreen" "G:\Prueba 2\EBOOT.BIN"'
    $s=New-SonyStart112 $cli
    $profile=Join-Path $base 'ps3\config\input_configs\global\Default.yml'
    Set-EmuSonyFile112 $profile 'préservé' -New
    $ctx=Enter-EmuSonyPads112 $ps3 $two $s
    $body=Get-EmuSonyFile112 $ctx.profile
    Assert-Sony112 ($s.Arguments -match '^--input-config Luma112-[0-9a-f]{32} ' -and $s.Arguments.EndsWith($cli)) 'CLI profile without extension'
    Assert-Sony112 ($body.Contains("Device: 'O''Brien: Gamepad 1'") -and $body.Contains("Device: 'O''Brien: Gamepad 2'")) 'ordinal and YAML escaping'
    Assert-Sony112 ($body.Contains('Player 2 Input:') -and $body.Contains('Cross: South') -and $body.Contains('Right Stick Down: RS Y-')) 'SDL names and bindings'
    Exit-EmuSonyPads112 $ctx
    Assert-Sony112 ($s.Arguments -ceq $cli -and ![IO.File]::Exists($ctx.profile) -and (Get-EmuSonyFile112 $profile) -ceq 'préservé') 'keep normal RPCS3 profile'
    $ctx=Enter-EmuSonyPads112 $ps3 $pads $s
    Assert-Sony112 ($ctx.content.Contains('Player 7 Input:') -and !$ctx.content.Contains('Player 8 Input:')) 'PS3 maximum'
    Exit-EmuSonyPads112 $ctx
    $rejected=$false
    try{Enter-EmuSonyPads112 $ps3 @(@{name='Pad'+[char]10+'extra';port=0;mapping=$map;guid=$guid}) $s}catch{$rejected=$true}
    Assert-Sony112 ($rejected -and !$s.EnvironmentVariables['SDL_GAMECONTROLLERCONFIG']) 'YAML injection rejected, hints undone'
    $s=New-SonyStart112 '"-f" "true" "-g" "test.bin"'
    $s.EnvironmentVariables['SDL_GAMECONTROLLERCONFIG']='existing'
    $s.EnvironmentVariables['SDL_GAMECONTROLLER_IGNORE_DEVICES_EXCEPT']='untouched'
    $ctx=Enter-EmuSonyPads112 $ps4 $two $s
    Assert-Sony112 ($s.EnvironmentVariables['SDL_GAMECONTROLLERCONFIG'] -ceq ('existing'+[char]10+$map)) 'append SDL3 mapping'
    Assert-Sony112 (![IO.Directory]::Exists((Join-Path $base 'ps4')) -and $s.EnvironmentVariables['SDL_GAMECONTROLLER_IGNORE_DEVICES_EXCEPT'] -ceq 'untouched') 'no PS4 accounts or device filter change'
    Exit-EmuSonyPads112 $ctx
    Assert-Sony112 ($s.EnvironmentVariables['SDL_GAMECONTROLLERCONFIG'] -ceq 'existing') 'restore original SDL3 mapping'
    $ctx=Enter-EmuSonyPads112 $ps4 @(@{guid=$guid;mapping=$map+[char]10+'bad'}) $s
    Assert-Sony112 ($s.EnvironmentVariables['SDL_GAMECONTROLLERCONFIG'] -ceq 'existing') 'no extra SDL mapping injection'
    Exit-EmuSonyPads112 $ctx
    "PASS Sony pads 112 | $script:checks checks | PCSX2, RPCS3, shadPS4 | synthetic devices"
}finally{
    $dir=[IO.Path]::GetFullPath($base)
    if([IO.Directory]::Exists($dir) -and [IO.Path]::GetFileName($dir) -match '^sony-pad-112-[a-f0-9]{32}$' -and
        [IO.Path]::GetDirectoryName($dir) -eq [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\')){
        Remove-Item -LiteralPath $dir -Recurse -Force
    }
}
