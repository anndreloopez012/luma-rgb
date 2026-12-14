#requires -Version 5.1
# Synthetic inputs and a temporary directory, no games or hardware.
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot '..\installer\Emu110RetroPads.ps1')
$folder112=Join-Path ([IO.Path]::GetTempPath()) ('Prueba mandos '+[guid]::NewGuid().ToString('N'))
$cfg112=Join-Path $folder112 'base.cfg'
$other112=Join-Path $folder112 ('luma-pad112-'+[guid]::NewGuid().ToString('N')+'.cfg')
$source112=@(
    'config_save_on_exit = "true"'
    '  input_joypad_driver = "dinput"'
    'input_autodetect_enable = "true"'
    'input_player1_l2_btn = "42"'
    'input_player1_b_axis = "+4"'
    'input_player1_device_reservation_type = "2"'
    'input_player1_joypad_index = "15"'
    'input_player1_b = "z"'
    'video_driver = "vulkan"'
    'savefile_directory = "F:\Ficción\Partidas"'
) -join [Environment]::NewLine
function Read-TestPads112([string]$Path){
    $result=@{}
    foreach($line in [IO.File]::ReadAllLines($Path)){
        if($line -match '^#'){continue}
        if($line -notmatch '^\s*(\w+) = "([^"]*)"$'){throw "Configuración mal formada $line"}
        if($result.ContainsKey($Matches[1])){throw "Clave duplicada $line"}
        $result[$Matches[1]]=$Matches[2]
    }
    if($result.config_save_on_exit -ne 'false' -or $result.input_autodetect_enable -ne 'false'){throw 'Autoperfil inesperado'}
    if($result.input_player1_l2_btn -ne 'nul' -or $result.input_player1_b_axis -ne 'nul'){throw 'Binding viejo activo'}
    if($result.input_player1_b -ne 'z' -or $result.video_driver -ne 'vulkan' -or $result.savefile_directory -ne 'F:\Ficción\Partidas'){throw 'Cambios involuntarios al perfil'}
    $ports=@(1..16|ForEach-Object {[int]$result["input_player$($_)_joypad_index"]}|Sort-Object -Unique)
    if(($ports -join ',') -ne ((0..15) -join ',')){throw 'Índices duplicados o fuera de rango'}
    foreach($i in 1..([int]$result.input_max_users)){
        if($result["input_player$($i)_l2_axis"] -ne '+4' -or $result["input_player$($i)_r2_axis"] -ne '+5'){throw 'Gatillos erróneos'}
        if($result["input_player$($i)_device_reservation_type"] -ne '0'){throw 'Reserva activa'}
    }
    return $result
}
$fake112=@(
    [pscustomobject]@{name=('Pad'+[Environment]::NewLine+'video_vsync = 0');guid='a'*32;port=0;index=6;xinput=3}
    [pscustomobject]@{name='Pad';guid='a'*32;port=1;index=2;xinput=0}
    [pscustomobject]@{name='Pad';guid='a'*32;port=2;index=3;xinput=2}
    [pscustomobject]@{name='Pad';guid='a'*32;port=3;index=4;xinput=1}
    [pscustomobject]@{name='Pro Controller';guid='b'*32;port=0;index=0;xinput=-1}
    [pscustomobject]@{name='DualShock';guid='c'*32;port=0;index=15;xinput=-1}
    [pscustomobject]@{name='Otro';guid='c'*32;port=1;index=-1;xinput=-1}
)
$systems112=@((Get-Content (Join-Path $PSScriptRoot '..\installer\Emu110.lock.json') -Raw -Encoding UTF8|ConvertFrom-Json).catalog|Where-Object {$_.core}|ForEach-Object {$_.id})
try{
    [void][IO.Directory]::CreateDirectory($folder112)
    [IO.File]::WriteAllText($cfg112,$source112,[Text.UTF8Encoding]::new($false))
    [IO.File]::WriteAllText($other112,'Ajeno')
    $before112=(Get-FileHash -LiteralPath $cfg112).Hash
    foreach($id in $systems112){
        $p=New-LumaRetroPadSession112 -SystemId $id -Devices $fake112[0,0,1,2,3,4] -BaseConfig $cfg112
        if($p -isnot [string] -or $p -eq $cfg112){throw 'Ruta temporal no válida'}
        $m=Read-TestPads112 $p
        if($m.ContainsKey('video_vsync')){throw 'Nombre USB inyectado en el archivo'}
        if($m.input_joypad_driver -ne 'xinput' -or $m.input_max_users -ne '4' -or $m.input_player1_joypad_index -ne '3' -or $m.input_player2_joypad_index -ne '0'){throw "Orden XInput para $id"}
        if($m.input_player1_up_btn -ne 'h0up' -or $m.input_player4_l_y_minus_axis -ne '+1' -or $m.input_player2_r_y_plus_axis -ne '-3'){throw 'Ejes de XInput'}
        if($id -eq 'gamecube'){
            if($m.input_player1_a_btn -ne '0' -or $m.input_player1_x_btn -ne '2' -or $m.input_player2_l3_btn -ne '8' -or $m.input_player3_r3_btn -ne '9' -or $m.input_player4_r_btn -ne '5' -or $m.input_player1_analog_dpad_mode -ne '0'){throw 'Dolphin'}
        }elseif($m.input_player1_b_btn -ne '0' -or $m.input_player1_x_btn -ne '3'){throw "Posiciones RetroPad para $id"}
        $q=New-LumaRetroPadSession112 $id $fake112[5,4,0,4] $cfg112
        $s=Read-TestPads112 $q
        if($s.input_joypad_driver -ne 'sdl2' -or $s.input_max_users -ne '3' -or $s.input_player1_joypad_index -ne '15' -or $s.input_player2_joypad_index -ne '0' -or $s.input_player3_joypad_index -ne '6'){throw 'Orden SDL2'}
        if($s.input_player1_up_btn -ne '11' -or $s.input_player2_l_y_minus_axis -ne '-1' -or $s.input_player3_r_y_plus_axis -ne '+3' -or $s.input_player1_r_btn -ne '10'){throw 'Ejes y cruceta SDL2'}
        Remove-LumaRetroPadSession112 -Path $q
        if(![IO.File]::Exists($p) -or [IO.File]::Exists($q)){throw 'Sesiones superpuestas'}
        Remove-LumaRetroPadSession112 $p
        Remove-LumaRetroPadSession112 $p
    }
    if((New-LumaRetroPadSession112 'snes' @() $cfg112) -or (New-LumaRetroPadSession112 'gb' @($null,$fake112[6]) $cfg112)){throw 'No debe haber perfil sin mandos'}
    Remove-LumaRetroPadSession112 $cfg112
    Remove-LumaRetroPadSession112 $null
    Remove-LumaRetroPadSession112 $other112
    if(!(Test-Path -LiteralPath $other112) -or (Get-FileHash -LiteralPath $cfg112).Hash -ne $before112){throw 'Archivo ajeno alterado'}
    if([IO.Directory]::GetFiles($folder112).Length -ne 2){throw 'Archivos temporales residuales'}
    "OK. $($systems112.Count) sistemas RetroArch, Dolphin, XInput, SDL2, índices dispersos, duplicados y restauración."
}finally{
    foreach($generated in @($script:LumaRetroPadFiles112.Keys)){
        if([IO.Path]::GetDirectoryName($generated) -eq $folder112){Remove-LumaRetroPadSession112 $generated}
    }
    [IO.File]::Delete($other112)
    [IO.File]::Delete($cfg112)
    if([IO.Directory]::Exists($folder112)){[IO.Directory]::Delete($folder112)}
}
