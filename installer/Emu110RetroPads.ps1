#requires -Version 5.1
# Temporary overlays for the RetroArch 1.22.2 cores included with Luma.
# The caller enumerates active SDL2 GameControllers after the bridge settles.
# See docs/RETROPADS-112.md for the host contract and mapping references.
if(!(Get-Variable -Name LumaRetroPadFiles112 -Scope Script -ErrorAction SilentlyContinue)){
    $script:LumaRetroPadFiles112=@{}
}

function Get-LumaRetroPadFile112([string]$Path){
    if($Path -notmatch '\A[A-Za-z]:\\[^:|"\r\n]+\.cfg\z' -or $Path -match '\\\.\.?(\\|$)'){
        throw 'Se requiere una ruta local de configuración de RetroArch.'
    }
    $file=[IO.FileInfo]::new($Path)
    for($dir=$file.Directory;$null -ne $dir;$dir=$dir.Parent){
        if(!$dir.Exists -or ($dir.Attributes -band [IO.FileAttributes]::ReparsePoint)){
            throw 'La carpeta de configuración de mandos no está disponible o es un enlace.'
        }
    }
    if(!$file.Exists -or $file.Length -gt 1MB -or ($file.Attributes -band [IO.FileAttributes]::ReparsePoint)){
        throw 'No se puede usar este archivo de configuración de RetroArch.'
    }
    return $file
}

function New-LumaRetroPadSession112 {
    param(
        [Parameter(Mandatory)][ValidateSet('n64','nds','3ds','gamecube','snes','gb','gba','ps1','arcade','sega')][string]$SystemId,
        [AllowNull()][AllowEmptyCollection()][object[]]$Devices,
        [Parameter(Mandatory)][string]$BaseConfig
    )
    # One driver per process. Keep bridge order and preserve sparse global
    # device indexes. The per-model ordinal (.port) is NOT an SDL device index.
    $players=[Collections.Generic.List[object]]::new()
    $seenX=@{}
    $seenSdl=@{}
    $allX=$true
    $allSdl=$true
    foreach($dev in $Devices){
        if($null -eq $dev){continue}
        $x=-1
        $idx=-1
        if([string]$dev.xinput -match '\A[0-3]\z'){$x=[int]$dev.xinput}
        if([string]$dev.index -match '\A(?:[0-9]|1[0-5])\z'){$idx=[int]$dev.index}
        if($x -lt 0 -and $idx -lt 0){continue}
        if(($x -ge 0 -and $seenX.ContainsKey($x)) -or ($idx -ge 0 -and $seenSdl.ContainsKey($idx))){continue}
        if($x -ge 0){$seenX[$x]=$true}else{$allX=$false}
        if($idx -ge 0){$seenSdl[$idx]=$true}else{$allSdl=$false}
        $players.Add([pscustomobject]@{xinput=$x;index=$idx})
        if($players.Count -eq 4){break}
    }
    if(!$players.Count -or (!$allX -and !$allSdl)){return $null}
    $base=Get-LumaRetroPadFile112 $BaseConfig
    $settings=[ordered]@{}
    $settings['config_save_on_exit']='false'
    $settings['input_max_users']=$players.Count
    # All button and axis binds are explicit. Prevent an old controller
    # profile from attaching another action to the same input in this session.
    $settings['input_autodetect_enable']='false'
    $settings['input_joypad_driver']=if($allX){'xinput'}else{'sdl2'}
    $buttons=[ordered]@{b=0;a=1;y=2;x=3;start=6}
    if($SystemId -eq 'gamecube'){
        # The Dolphin libretro core exposes A/B/X/Y and L3/R3 half presses.
        $buttons.a=0
        $buttons.b=1
        $buttons.x=2
        $buttons.y=3
    }
    $extras=if($allX){
        [ordered]@{select=7;l=4;r=5;l3=8;r3=9;up='h0up';down='h0down';left='h0left';right='h0right'}
    }else{
        [ordered]@{select=4;l=9;r=10;l3=7;r3=8;up=11;down=12;left=13;right=14}
    }
    foreach($key in $extras.Keys){$buttons[$key]=$extras[$key]}
    $axes=[ordered]@{
        l_x_minus='-0';l_x_plus='+0';l_y_minus='-1';l_y_plus='+1'
        r_x_minus='-2';r_x_plus='+2';r_y_minus='-3';r_y_plus='+3'
        l2='+4';r2='+5'
    }
    if($allX){
        # XInput's Y axes point up. SDL2's Y axes point down.
        $axes.l_y_minus='+1';$axes.l_y_plus='-1'
        $axes.r_y_minus='+3';$axes.r_y_plus='-3'
    }
    $ports=[Collections.Generic.List[int]]::new()
    foreach($player in $players){
        if($allX){$ports.Add($player.xinput)}else{$ports.Add($player.index)}
    }
    # A permutation avoids aliasing P1 with an inactive default port when a
    # device happens to use a higher index, e.g. P1 -> SDL 3.
    for($j=0;$j -lt 16;$j++){if(!$ports.Contains($j)){$ports.Add($j)}}
    for($j=0;$j -lt $ports.Count;$j++){
        $prefix='input_player'+($j+1)+'_'
        $settings[$prefix+'joypad_index']=$ports[$j]
        $settings[$prefix+'device_reservation_type']=0
        if($j -ge $players.Count){continue}
        $settings[$prefix+'analog_dpad_mode']=if($SystemId -in 'n64','gamecube','3ds'){0}else{1}
        foreach($key in $buttons.Keys){
            $settings[$prefix+$key+'_btn']=$buttons[$key]
            $settings[$prefix+$key+'_axis']='nul'
        }
        foreach($key in $axes.Keys){
            $settings[$prefix+$key+'_axis']=$axes[$key]
            $settings[$prefix+$key+'_btn']='nul'
        }
    }

    $utf8=[Text.UTF8Encoding]::new($false,$true)
    $lines=[Collections.Generic.List[string]]::new()
    $lines.Add('# Luma RetroPad 11.2 - '+$SystemId)
    foreach($line in [IO.File]::ReadAllLines($base.FullName,$utf8)){
        if($line -match '^\s*([a-zA-Z0-9_]+)\s*=' -and $settings.Contains($Matches[1])){continue}
        $lines.Add($line)
    }
    foreach($key in $settings.Keys){$lines.Add($key+' = "'+$settings[$key]+'"')}
    $bytes=$utf8.GetBytes(($lines -join [Environment]::NewLine)+[Environment]::NewLine)
    if($bytes.Length -gt 1MB){throw 'El perfil temporal de mandos es demasiado grande.'}
    $path=[IO.Path]::Combine($base.DirectoryName,('luma-pad112-'+[guid]::NewGuid().ToString('N')+'.cfg'))
    $file=[IO.File]::Open($path,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write,[IO.FileShare]::None)
    try{
        try{$file.Write($bytes,0,$bytes.Length)}finally{$file.Dispose()}
        $script:LumaRetroPadFiles112[$path]=$true
    }catch{
        [IO.File]::Delete($path)
        throw
    }
    return $path
}

function Remove-LumaRetroPadSession112 {
    param([AllowNull()][AllowEmptyString()][string]$Path)
    if(!$Path -or !$script:LumaRetroPadFiles112.ContainsKey($Path)){return}
    if([IO.File]::Exists($Path)){
        $file=Get-LumaRetroPadFile112 $Path
        if($file.Name -cnotmatch '\Aluma-pad112-[0-9a-f]{32}\.cfg\z'){throw 'Perfil de sesión de mandos no válido.'}
        [IO.File]::Delete($file.FullName)
    }
    $script:LumaRetroPadFiles112.Remove($Path)
}
