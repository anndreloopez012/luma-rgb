#requires -Version 5.1
# Offline fixtures only. No game, USB device, emulator or installed configuration required.
$ErrorActionPreference='Stop'
Set-StrictMode -Version 2
. (Join-Path $PSScriptRoot '..\installer\Emu110EdenPads.ps1')

function Assert-Pad112($Condition,[string]$Label){
    if(!$Condition){throw "Fallo de mandos Eden: $Label"}
}
function Assert-InvalidPad112([scriptblock]$Action) {
    $rejected=$false
    try{& $Action}catch{$rejected=$true}
    Assert-Pad112 $rejected 'Se aceptó una configuración no válida'
}

$dir=Join-Path ([IO.Path]::GetTempPath()) ('LumaEden112-'+[guid]::NewGuid().ToString('N'))
$cfg=Join-Path $dir 'qt-config.ini'
$custom=Join-Path $dir 'custom\0100000000000000.ini'
$initial=@'
[Controls]
player_0_button_a\default=true
player_0_button_a="engine:keyboard,code:67,toggle:0"
player_0_type=3
player_0_profile_name=Mi configuración
player_0_vibration_strength=47
player_6_connected=true
enable_procon_driver=true
; comentario
[UI]
player_0_button_a=fuera
recent=antes
'@
$gameIni="[Controls]`r`nplayer_2_profile_name=Arcade`r`n[Renderer]`r`nscale=1`r`n"
$xinput='xinput,*,a:b0,b:b1,back:b6,dpdown:h0.4,dpleft:h0.8,dpright:h0.2,dpup:h0.1,guide:b10,leftshoulder:b4,leftstick:b8,lefttrigger:a2,leftx:a0,lefty:a1,rightshoulder:b5,rightstick:b9,righttrigger:a5,rightx:a3,righty:a4,start:b7,x:b2,y:b3,'
$hid='03000000000000000000000000000000,Controller,a:b0,b:b1,back:b4,dpdown:b12,dpleft:b13,dpright:b14,dpup:b11,guide:b5,leftshoulder:b9,leftstick:b7,lefttrigger:a4,leftx:a0,lefty:a1,rightshoulder:b10,rightstick:b8,righttrigger:a5,rightx:a2,righty:a3,start:b6,x:b2,y:b3,'
$xbox=[pscustomobject]@{guid='0300abcd5e0400008e02000000007801';port=0;index=3;name='Xbox';mapping=$xinput;motion=$false}
$pro=[pscustomobject]@{guid='030044677E0500000920000000006803';port=0;index=1;name='Switch';mapping=$hid+'misc1:b15,';motion=$true}
$ds4=[pscustomobject]@{guid='030000004c050000cc09000000006800';port=0;index=5;name='DualShock 4';mapping=$hid+'touchpad:b15,';motion=$true}
$second=$xbox.PSObject.Copy()
$second.index=6
$second.port=1
$session=$null
try{
    [void][IO.Directory]::CreateDirectory((Split-Path $custom))
    [IO.File]::WriteAllText($cfg,$initial,[Text.UTF8Encoding]::new($true))
    [IO.File]::WriteAllText($custom,$gameIni)
    $hash=(Get-FileHash -LiteralPath $cfg).Hash
    Assert-Pad112 ($null -eq (Set-LumaEdenPads $cfg @())) 'Sin mandos'
    $session=Set-LumaEdenPads $cfg @($xbox,$pro,$ds4,$second) -TitleId '0100000000000000'
    $lines=[IO.File]::ReadAllLines($cfg)
    foreach($expected in @(
        'player_0_type=0','player_0_button_a\default=false','player_0_connected=true'
        'player_0_button_a="engine:sdl,port:0,guid:030000005e0400008e02000000007801,button:1"'
        'player_0_button_dleft="engine:sdl,port:0,guid:030000005e0400008e02000000007801,hat:0,direction:left"'
        'player_0_button_zl="engine:sdl,port:0,guid:030000005e0400008e02000000007801,axis:2,threshold:0.5,invert:+"'
        'player_0_rstick="engine:sdl,port:0,guid:030000005e0400008e02000000007801,axis_x:3,offset_x:0,invert_x:+,axis_y:4,offset_y:0,invert_y:+"'
        'player_0_motionleft=[empty]','player_0_button_screenshot=[empty]','player_0_vibration_strength=47'
        'player_1_button_b="engine:sdl,port:0,guid:030000007e0500000920000000006803,button:0"'
        'player_1_button_screenshot="engine:sdl,port:0,guid:030000007e0500000920000000006803,button:15"'
        'player_1_motionright="engine:sdl,port:0,guid:030000007e0500000920000000006803,motion:0"'
        'player_2_button_x="engine:sdl,port:0,guid:030000004c050000cc09000000006800,button:3"'
        'player_2_button_l="engine:sdl,port:0,guid:030000004c050000cc09000000006800,button:9"'
        'player_3_button_y="engine:sdl,port:1,guid:030000005e0400008e02000000007801,button:2"'
        'player_6_connected=false','player_0_button_a=fuera','enable_procon_driver=false'
    )){Assert-Pad112 ($lines -ccontains $expected) $expected}
    Assert-Pad112 ([IO.File]::ReadAllLines($custom) -contains 'player_2_profile_name=') 'Perfil temporal por juego'
    Assert-InvalidPad112 {Set-LumaEdenPads $cfg @($xbox)}
    Restore-LumaEdenPads $session
    Restore-LumaEdenPads $session
    Assert-Pad112 ((Get-FileHash -LiteralPath $cfg).Hash -eq $hash) 'Restauración exacta con BOM'
    Assert-Pad112 ([IO.File]::ReadAllText($custom) -ceq $gameIni) 'Restauración del perfil por juego'
    $all=@(for($i=0;$i -lt 8;$i++){$copy=$pro.PSObject.Copy();$copy.port=$i;$copy.index=$i;$copy})
    $session=Set-LumaEdenPads $cfg $all
    Assert-Pad112 (([IO.File]::ReadAllLines($cfg) -match '^player_[0-7]_connected=true$').Length -eq 8) 'Ocho jugadores'
    Assert-Pad112 ([IO.File]::ReadAllText($cfg).Contains('player_7_button_a="engine:sdl,port:7,')) 'Puerto siete'
    $session.Lease.Dispose() # Simulate a wrapper stopping before the finally block.
    [IO.File]::WriteAllText($cfg,([IO.File]::ReadAllText($cfg)).Replace('recent=antes','recent=después'))
    $null=Set-LumaEdenPads $cfg @()
    Assert-Pad112 ([IO.File]::ReadAllText($cfg) -ceq $initial.Replace('recent=antes','recent=después')) 'Recuperación sin perder cambios de Eden'
    Assert-InvalidPad112 {Set-LumaEdenPads $cfg ($all+@($xbox))}
    Assert-InvalidPad112 {Set-LumaEdenPads $cfg @($xbox,$xbox)}
    $bad=$xbox.PSObject.Copy()
    $bad.mapping='a:b1'
    Assert-InvalidPad112 {Set-LumaEdenPads $cfg @($bad)}
    $bad=$xbox.PSObject.Copy()
    $bad.guid="inválido`n[UI]"
    Assert-InvalidPad112 {Set-LumaEdenPads $cfg @($bad)}
    $fresh=Join-Path $dir 'fresh.ini'
    $session=Set-LumaEdenPads $fresh @($pro)
    Restore-LumaEdenPads $session
    Assert-Pad112 (![IO.File]::Exists($fresh)) 'Sin archivo anterior'
    [IO.File]::WriteAllText($fresh,"[UI]`nrecent=juego`n")
    $session=Set-LumaEdenPads $fresh @($pro)
    Restore-LumaEdenPads $session
    Assert-Pad112 ([IO.File]::ReadAllText($fresh) -ceq "[UI]`nrecent=juego`n") 'Sin sección Controls anterior'
    Assert-Pad112 (@(Get-ChildItem -LiteralPath $dir -File -Filter '*.luma-pads112.*').Count -eq 0) 'Sin archivos residuales'
    Write-Output 'OK Eden 11.2: Xbox, Switch, DS4, ocho jugadores, perfiles, recuperación y restauración.'
}finally{
    Restore-LumaEdenPads $session
    if([IO.Path]::GetDirectoryName($dir).TrimEnd('\') -eq [IO.Path]::GetTempPath().TrimEnd('\') -and
       [IO.Path]::GetFileName($dir) -match '^LumaEden112-[0-9a-f]{32}$'){
        Remove-Item -LiteralPath $dir -Recurse -Force
    }
}
