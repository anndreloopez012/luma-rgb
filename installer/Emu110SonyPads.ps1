#requires -Version 5.1
# Use only the emulator's private directory and the child process environment.
function Get-EmuSonyFile112([string]$Path){
    Assert-LumaFolder110 ([IO.Path]::GetDirectoryName($Path))
    $item=[IO.FileInfo]::new($Path)
    if(!$item.Exists -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -or $item.Length -gt 4194304){
        throw 'El archivo de ajustes del mando no es válido.'
    }
    return [Text.UTF8Encoding]::new($false,$true).GetString([IO.File]::ReadAllBytes($Path))
}

function Set-EmuSonyFile112([string]$Path,[string]$Text,[switch]$New){
    $folder=[IO.Path]::GetDirectoryName($Path)
    Assert-LumaFolder110 $folder
    [void][IO.Directory]::CreateDirectory($folder)
    $temp=$Path+'.'+[guid]::NewGuid().ToString('N')+'.tmp'
    try{
        [IO.File]::WriteAllText($temp,$Text,[Text.UTF8Encoding]::new($false))
        if($New){[IO.File]::Move($temp,$Path)}
        else{
            if(([IO.File]::GetAttributes($Path) -band [IO.FileAttributes]::ReparsePoint)){throw 'El ajuste de mando es un enlace.'}
            [IO.File]::Replace($temp,$Path,[Management.Automation.Language.NullString]::Value)
        }
    }finally{if([IO.File]::Exists($temp)){[IO.File]::Delete($temp)}}
}

function Split-EmuPcsxPads112([string]$Text){
    $rest=[Text.StringBuilder]::new()
    $pads=[Text.StringBuilder]::new()
    if($Text.StartsWith([string][char]0xfeff,[StringComparison]::Ordinal)){
        [void]$rest.Append([char]0xfeff)
        $Text=$Text.Substring(1)
    }
    foreach($part in [regex]::Split($Text,'(?m)(?=^[ \t]*\[[^\]\r\n]+\])')){
        if($part -match '^[ \t]*\[(?:InputSources|Pad[1-8]?)\]'){[void]$pads.Append($part)}
        else{[void]$rest.Append($part)}
    }
    return [pscustomobject]@{rest=$rest.ToString();pads=$pads.ToString()}
}

function Get-EmuPcsxPads112([object[]]$Devices,[string]$Previous){
    $bindings=[ordered]@{
        Up='DPadUp';Right='DPadRight';Down='DPadDown';Left='DPadLeft'
        Cross='FaceSouth';Circle='FaceEast';Square='FaceWest';Triangle='FaceNorth'
        L1='LeftShoulder';L2='+LeftTrigger';L3='LeftStick';R1='RightShoulder';R2='+RightTrigger';R3='RightStick'
        LUp='-LeftY';LDown='+LeftY';LLeft='-LeftX';LRight='+LeftX'
        RUp='-RightY';RDown='+RightY';RLeft='-RightX';RRight='+RightX'
        Select='Back';Start='Start';LargeMotor='LargeMotor';SmallMotor='SmallMotor'
    }
    # Unified slots: 1A, 2A, 1B, 1C, 1D, 2B, 2C, 2D.
    $slots=if($Devices.Count -le 2){1,2}else{1,3,4,5,2,6,7,8}
    $used=@{}
    # Keep other sources and the user's SDL driver choices. Only these
    # bindings target SDL, so enabling it doesn't create a second input.
    $sources=@()
    $general=@()
    $section=''
    foreach($line in ($Previous -split '\r?\n')){
        if($line -match '^\s*\[([^\]]+)\]'){$section=$Matches[1];continue}
        if($section -eq 'InputSources' -and $line -notmatch '^\s*SDL\s*='){$sources+=$line}
        if($section -eq 'Pad' -and $line -notmatch '^\s*MultitapPort[12]\s*='){$general+=$line}
    }
    $lines=@(
        '[InputSources]','SDL = true'
        $sources
        '[Pad]'
        $general
        'MultitapPort1 = '+($Devices.Count -gt 2).ToString().ToLowerInvariant()
        'MultitapPort2 = '+($Devices.Count -gt 5).ToString().ToLowerInvariant()
        for($i=0;$i -lt $Devices.Count;$i++){
            $device=$Devices[$i]
            $player=[int]$device.index
            if($null -ne $device.player -and [int]$device.player -ge 0){$player=[int]$device.player}
            if($used.ContainsKey($player)){$player=[int]$device.index}
            if($player -lt 0 -or $player -gt 255 -or $used.ContainsKey($player)){throw 'Revisa las posiciones de los mandos SDL.'}
            $used[$player]=$true
            '[Pad'+$slots[$i]+']'
            'Type = DualShock2'
            foreach($pair in $bindings.GetEnumerator()){$pair.Key+' = SDL-'+$player+'/'+$pair.Value}
        }
    )
    return ($lines -join [Environment]::NewLine)+[Environment]::NewLine
}

function Restore-EmuPcsxPads112([string]$Ini,$Session){
    $recovery=$Ini+'.LumaPads112'
    if(![IO.File]::Exists($recovery)){return}
    $backup=Get-EmuSonyFile112 $recovery
    $prefix='Luma.Pads.112'+[char]10
    if(!$backup.StartsWith($prefix,[StringComparison]::Ordinal)){throw 'Archivo de recuperación de mandos desconocido.'}
    $original=$backup.Substring($prefix.Length)
    if((Split-EmuPcsxPads112 $original).rest.Length){throw 'La copia de mandos contiene otras secciones.'}
    $current=Get-EmuSonyFile112 $Ini
    if($Session -and $current.Equals($Session.patched,[StringComparison]::Ordinal)){
        $restored=$Session.before
    }else{
        # Preserve graphic, UI and save settings that changed during play.
        $restored=(Split-EmuPcsxPads112 $current).rest
        if($original -and !$restored.EndsWith([string][char]10)){$restored+=[Environment]::NewLine}
        $restored+=$original
    }
    Set-EmuSonyFile112 $Ini $restored
    [IO.File]::Delete($recovery)
}

function Get-EmuRpcsPads112([object[]]$Devices){
    # RPCS3's SDL handler numbers controllers by name, starting at one.
    $bindings=[ordered]@{
        Cross='South';Circle='East';Square='West';Triangle='North';Left='Left';Right='Right';Up='Up';Down='Down'
        L1='LB';L2='LT';L3='LS';R1='RB';R2='RT';R3='RS';Start='Start';Select='Back';'PS Button'='Guide'
        'Left Stick Left'='LS X-';'Left Stick Right'='LS X+';'Left Stick Down'='LS Y-';'Left Stick Up'='LS Y+'
        'Right Stick Left'='RS X-';'Right Stick Right'='RS X+';'Right Stick Down'='RS Y-';'Right Stick Up'='RS Y+'
    }
    $ports=@{}
    $lines=@(
        for($i=0;$i -lt $Devices.Count;$i++){
            $name=[string]$Devices[$i].name
            $port=[int]$Devices[$i].port+1
            if([string]::IsNullOrWhiteSpace($name) -or $name.Length -gt 240 -or $name -match '[\p{Cc}\p{Zl}\p{Zp}]' -or $port -lt 1 -or $port -gt 255){
                throw 'El dispositivo SDL no tiene nombre o puerto válido.'
            }
            $label="$name $port"
            if($ports.ContainsKey($label)){throw 'Dos mandos tienen el mismo nombre y puerto SDL.'}
            $ports[$label]=$true
            'Player '+($i+1)+' Input:'
            '  Handler: SDL'
            "  Device: '"+$label.Replace("'","''")+"'"
            "  Buddy Device: ''"
            '  Config:'
            foreach($pair in $bindings.GetEnumerator()){'    '+$pair.Key+': '+$pair.Value}
        }
    )
    return ($lines -join [Environment]::NewLine)+[Environment]::NewLine
}

function Exit-EmuSonyPads112($Session){
    if(!$Session -or $Session.closed){return}
    $start=$Session.start
    $start.Arguments=$Session.args
    if($null -eq $Session.mapping){$start.EnvironmentVariables.Remove('SDL_GAMECONTROLLERCONFIG')}
    else{$start.EnvironmentVariables['SDL_GAMECONTROLLERCONFIG']=$Session.mapping}
    if($Session.ini){Restore-EmuPcsxPads112 $Session.ini $Session}
    if($Session.profile -and [IO.File]::Exists($Session.profile)){
        if((Get-EmuSonyFile112 $Session.profile).Equals($Session.content,[StringComparison]::Ordinal)){
            [IO.File]::Delete($Session.profile)
        }
    }
    $Session.closed=$true
}

function Enter-EmuSonyPads112($E,[object[]]$Devices,[Diagnostics.ProcessStartInfo]$Start){
    $max=@{ps2=8;ps3=7;ps4=4}[$E.id]
    if(!$max -or !$Start){return}
    $root=[IO.Path]::GetDirectoryName((Get-EmuExe $E))
    Assert-LumaFolder110 $root
    $ini=Join-Path $root 'inis\PCSX2.ini'
    if($E.id -eq 'ps2'){Restore-EmuPcsxPads112 $ini $null}
    $pads=@($Devices|Where-Object {$null -ne $_}|Select-Object -First $max)
    if(!$pads.Count){return}
    $session=[pscustomobject]@{
        start=$Start;args=$Start.Arguments;mapping=$Start.EnvironmentVariables['SDL_GAMECONTROLLERCONFIG']
        ini=$null;before=$null;patched=$null;profile=$null;content=$null;closed=$false
    }
    try{
        # Supply SDL mappings once per GUID, only in the child process. The
        # system environment and other connected controllers stay untouched.
        $maps=[ordered]@{}
        foreach($pad in $pads){
            $guid=[string]$pad.guid
            $map=[string]$pad.mapping
            if($guid -match '\A[0-9a-f]{32}\z' -and $map.Length -le 4096 -and $map -notmatch '[\p{Cc}\p{Zl}\p{Zp}]' -and
                $map.StartsWith($guid+',',[StringComparison]::OrdinalIgnoreCase) -and $map -match ',[^,]+,[^,]+:'){
                $maps[$guid]=$map
            }
        }
        if($maps.Count){
            $rows=@($session.mapping)+@($maps.Values)
            $Start.EnvironmentVariables['SDL_GAMECONTROLLERCONFIG']=($rows|Where-Object {$_}) -join [char]10
        }
        switch($E.id){
            'ps2'{
                if(![IO.File]::Exists($ini)){break}
                $text=Get-EmuSonyFile112 $ini
                # The first-run wizard must initialize the portable profile.
                if($text -notmatch '(?im)^\s*SettingsVersion\s*=\s*1\s*$' -or $text -match '(?im)^\s*SetupWizardIncomplete\s*=\s*(true|1)\s*$'){break}
                $parts=Split-EmuPcsxPads112 $text
                $session.before=$text
                $session.patched=$parts.rest+[Environment]::NewLine+(Get-EmuPcsxPads112 $pads $parts.pads)
                Set-EmuSonyFile112 ($ini+'.LumaPads112') ('Luma.Pads.112'+[char]10+$parts.pads) -New
                $session.ini=$ini
                Set-EmuSonyFile112 $ini $session.patched
            }
            'ps3'{
                if($Start.Arguments -notmatch '(?:^|\s)"?--no-gui"?(?:\s|$)' -or $Start.Arguments -match '--input-config' -or $Start.EnvironmentVariables['RPCS3_CONFIG_DIR']){break}
                $name='Luma112-'+[guid]::NewGuid().ToString('N')
                $profile=Join-Path $root "config\input_configs\global\$name.yml"
                $session.content=Get-EmuRpcsPads112 $pads
                Set-EmuSonyFile112 $profile $session.content -New
                $session.profile=$profile
                $Start.Arguments='--input-config '+$name+' '+$session.args
            }
            # shadPS4 takes up to four SDL pads in discovery order. It keeps
            # its own accounts and the user's input_config bindings.
        }
        return $session
    }catch{
        Exit-EmuSonyPads112 $session
        throw
    }
}
