#requires -Version 5.1
# Eden v0.2.1: src/input_common/drivers/sdl_driver.cpp and src/qt_common/config/qt_config.cpp.
# Use SDL2 mapping strings obtained with SDL_GAMECONTROLLER_USE_BUTTON_LABELS=0.
# Eden consumes raw joystick bindings, NOT the standardized SDL button numbers.

function ConvertTo-EdenBinding112([string]$Control,[string]$Binding) {
    switch -Regex ($Binding) {
        '^b([0-9]{1,3})$' {return "button:$($Matches[1])"}
        '^h([0-9]{1,2})\.([1248])$' {
            $direction=@{'1'='up';'2'='right';'4'='down';'8'='left'}[$Matches[2]]
            return "hat:$($Matches[1]),direction:$direction"
        }
        '^([+-]?)a([0-9]{1,3})(~?)$' {
            $sign=if(($Matches[1] -eq '-') -xor ($Matches[3] -eq '~')){'-'}else{'+'}
            return "axis:$($Matches[2]),threshold:0.5,invert:$sign"
        }
        default { throw "SDL no pudo asignar el control $Control en Eden." }
    }
}

function Get-EdenControls112([object[]]$Pads) {
    if($Pads.Count -gt 8){ throw 'Eden admite hasta ocho jugadores.' }
    # The virtual Pro Controller has A on the right and X on top.
    $buttons=[ordered]@{
        a='b';b='a';x='y';y='x';lstick='leftstick';rstick='rightstick'
        l='leftshoulder';r='rightshoulder';zl='lefttrigger';zr='righttrigger'
        plus='start';minus='back';dleft='dpleft';dup='dpup';dright='dpright';ddown='dpdown'
        slleft='leftshoulder';srleft='rightshoulder';slright='leftshoulder';srright='rightshoulder'
        home='guide';screenshot='misc1'
    }
    $settings=[ordered]@{enable_raw_input='false';enable_procon_driver='false'}
    $seen=@{}
    for($i=0;$i -lt 8;$i++){
        $prefix="player_$($i)_"
        $settings[$prefix+'connected']=if($i -lt $Pads.Count){'true'}else{'false'}
        if($i -ge $Pads.Count){continue}
        $pad=$Pads[$i]
        $guid=[string]$pad.guid
        $port=[string]$pad.port
        if($guid -notmatch '\A[0-9a-f]{32}\z' -or $port -notmatch '\A(0|[1-9][0-9]{0,2})\z'){
            throw 'El identificador SDL o el puerto del mando no es válido.'
        }
        # Strip the name CRC. Port counts identical GUIDs, not the global SDL index.
        $guid=$guid.Remove(4,4).Insert(4,'0000').ToLowerInvariant()
        $device="engine:sdl,port:$port,guid:$guid"
        if($seen.ContainsKey($device)){throw 'Dos jugadores comparten el mismo mando SDL.'}
        $seen[$device]=$true
        $map=@{}
        foreach($part in ([string]$pad.mapping).Split(',')){
            if($part -match '\A([a-z0-9]+):([+-]?[ab][0-9]{1,3}~?|h[0-9]{1,2}\.[1248])\z'){
                $map[$Matches[1]]=$Matches[2]
            }
        }
        $settings[$prefix+'type']='0'
        $settings[$prefix+'profile_name']=''
        foreach($pair in $buttons.GetEnumerator()){
            $face=if($pad.psobject.Properties["letters112"] -and $pad.letters112 -and $pair.Key -in 'a','b','x','y'){$pair.Key}else{$pair.Value}
            $binding=$map[$face]
            $key=$prefix+'button_'+$pair.Key
            if(!$binding -and $pair.Key -in 'home','screenshot'){
                # Empty strings silently re-enable the fallback keyboard keys.
                $settings[$key]='[empty]'
                continue
            }
            $raw=ConvertTo-EdenBinding112 $pair.Value $binding
            $settings[$key]='"'+$device+','+$raw+'"'
        }
        foreach($side in 'left','right'){
            $stick=$side.Substring(0,1)+'stick'
            $raw=$device
            foreach($axis in 'x','y'){
                if([string]$map[$side+$axis] -notmatch '^a([0-9]{1,3})(~?)$'){
                    throw 'SDL no reconoce los dos ejes de una palanca.'
                }
                $sign=if($Matches[2]){'-'}else{'+'}
                $raw+=",axis_$($axis):$($Matches[1]),offset_$($axis):0,invert_$($axis):$sign"
            }
            $settings[$prefix+$stick]='"'+$raw+'"'
            $settings[$prefix+'motion'+$side]=if($pad.motion){'"'+$device+',motion:0"'}else{'[empty]'}
        }
    }
    # Eden reads the defaults instead of the values unless these flags are explicit.
    $entries=[ordered]@{}
    foreach($item in $settings.GetEnumerator()){
        $entries[$item.Key+'\default']=$item.Key+'\default=false'
        $entries[$item.Key]=$item.Key+'='+$item.Value
    }
    return $entries
}

function Assert-EdenFile112([string]$Path) {
    if([IO.File]::Exists($Path) -and ([IO.File]::GetAttributes($Path) -band [IO.FileAttributes]::ReparsePoint)){
        throw 'La configuración del mando es un enlace.'
    }
}

function Write-EdenFile112([string]$Path,[string]$Text) {
    Assert-EdenFile112 $Path
    $tmp=$Path+'.'+[guid]::NewGuid().ToString('N')+'.tmp'
    try{
        [IO.File]::WriteAllText($tmp,$Text,[Text.UTF8Encoding]::new($false))
        if([IO.File]::Exists($Path)){
            [IO.File]::Replace($tmp,$Path,[NullString]::Value)
        }else{[IO.File]::Move($tmp,$Path)}
    }finally{if([IO.File]::Exists($tmp)){[IO.File]::Delete($tmp)}}
}

# Record only touched lines. Eden rewrites other sections on exit (recent files, settings).
function Edit-EdenControls112([string]$Path,$Entries,[switch]$DropSection) {
    Assert-EdenFile112 $Path
    $exists=[IO.File]::Exists($Path)
    $text=if($exists){[Text.UTF8Encoding]::new($false,$true).GetString([IO.File]::ReadAllBytes($Path))}else{''}
    $bom=if($text.StartsWith([string][char]0xfeff,[StringComparison]::Ordinal)){[string][char]0xfeff}else{''}
    $nl=if($text.Contains("`r`n") -or !$text.Contains("`n")){"`r`n"}else{"`n"}
    $lines=[Collections.Generic.List[string]]::new()
    $old=[ordered]@{}
    $inside=$false
    $at=-1
    foreach($line in ($text.Substring($bom.Length) -split '\r?\n')){
        if($line -match '^\s*\[([^\]]+)\]\s*$'){
            $inside=$Matches[1] -eq 'Controls'
            if($inside){
                if($at -ge 0){throw 'Hay dos secciones Controls en la configuración de Eden.'}
                $at=$lines.Count
            }
        }elseif($inside -and $line -match '^\s*([^=\s]+)\s*='){
            $key=$Matches[1]
            if($Entries.Contains($key)){
                if($old.Contains($key)){throw "Opción repetida en Eden: $key"}
                $old[$key]=$line
                if($null -ne $Entries[$key]){$lines.Add($Entries[$key])}
                continue
            }
        }
        $lines.Add($line)
    }
    $missing=$at -lt 0
    if($missing -and !$DropSection){$at=0;$lines.Insert(0,'[Controls]')}
    $insert=$at+1
    foreach($pair in $Entries.GetEnumerator()){
        if($old.Contains($pair.Key)){continue}
        $old[$pair.Key]=$null
        if($null -ne $pair.Value){$lines.Insert($insert,$pair.Value);$insert++}
    }
    if($DropSection -and !$missing -and ($at+1 -eq $lines.Count -or $lines[$at+1] -match '^\s*\[' -or ($at+2 -eq $lines.Count -and !$lines[$at+1]))){
        $lines.RemoveAt($at)
    }
    return [pscustomobject]@{
        Text=$bom+($lines -join $nl)
        Undo=@{entries=$old;dropSection=$missing;dropFile=!$exists}
    }
}

function Undo-EdenControls112([string]$Path,$Undo) {
    $entries=[ordered]@{}
    foreach($pair in $Undo.entries.PSObject.Properties){
        if($pair.Name -notmatch '^(enable_raw_input|enable_procon_driver|player_[0-7]_(connected|type|profile_name|[lr]stick|motion(left|right)|button_[a-z]+))(\\default)?$' -or
           ($null -ne $pair.Value -and ($pair.Value -match '[\r\n]' -or $pair.Value.Split('=')[0].Trim() -ne $pair.Name))){
            throw 'Respaldo de mandos inválido.'
        }
        $entries[$pair.Name]=$pair.Value
    }
    if(![IO.File]::Exists($Path)){return}
    $edit=Edit-EdenControls112 $Path $entries -DropSection:$Undo.dropSection
    if($Undo.dropFile -and !$edit.Text){[IO.File]::Delete($Path)}
    else{Write-EdenFile112 $Path $edit.Text}
}

function Get-EdenCustomPath112([string]$Path,[string]$TitleId) {
    if($TitleId -notmatch '\A[0-9a-f]{16}\z'){throw 'El título no es válido.'}
    $folder=Join-Path ([IO.Path]::GetDirectoryName($Path)) 'custom'
    if([IO.Directory]::Exists($folder) -and ([IO.File]::GetAttributes($folder) -band [IO.FileAttributes]::ReparsePoint)){
        throw 'La carpeta de perfiles de Eden es un enlace.'
    }
    return Join-Path $folder ($TitleId.ToUpperInvariant()+'.ini')
}

function Undo-EdenSession112([string]$Path) {
    $journal="$Path.luma-pads112.json"
    if(![IO.File]::Exists($journal)){return}
    Assert-EdenFile112 $journal
    $record=[IO.File]::ReadAllText($journal) | ConvertFrom-Json
    if($record.version -ne 1 -or !$record.global){throw 'No se reconoce el respaldo de mandos de Eden.'}
    if($record.custom){
        Undo-EdenControls112 (Get-EdenCustomPath112 $Path $record.title) $record.custom
    }
    Undo-EdenControls112 $Path $record.global
    [IO.File]::Delete($journal)
}

function Set-LumaEdenPads([string]$ConfigPath,[object[]]$Pads=@(),[string]$TitleId='') {
    $path=[IO.Path]::GetFullPath($ConfigPath)
    $directory=[IO.Path]::GetDirectoryName($path)
    if(!$Pads.Count -and ![IO.File]::Exists("$path.luma-pads112.json")){return}
    if(Get-Command Assert-LumaFolder110 -CommandType Function -ErrorAction SilentlyContinue){Assert-LumaFolder110 $directory}
    [void][IO.Directory]::CreateDirectory($directory)
    $lockPath="$path.luma-pads112.lock"
    Assert-EdenFile112 $lockPath
    $lease=[IO.FileStream]::new($lockPath,[IO.FileMode]::OpenOrCreate,[IO.FileAccess]::ReadWrite,[IO.FileShare]::None,4096,[IO.FileOptions]::DeleteOnClose)
    $active=$false
    try{
        # Recover an interrupted session before inspecting any new devices.
        Undo-EdenSession112 $path
        if(!$Pads.Count){return}
        $change=Edit-EdenControls112 $path (Get-EdenControls112 $Pads)
        $record=@{version=1;global=$change.Undo;custom=$null}
        if($TitleId -match '\A[0-9a-f]{16}\z'){
            $custom=Get-EdenCustomPath112 $path $TitleId
            if([IO.File]::Exists($custom)){
                Assert-EdenFile112 $custom
                if([IO.File]::ReadAllText($custom) -match '(?im)^[ \t]*player_[0-7]_profile_name[ \t]*=[ \t]*"?[^"\s]'){
                    # A blank per-title profile makes Eden inherit the global mappings.
                    $names=[ordered]@{}
                    for($i=0;$i -lt 8;$i++){$names["player_$($i)_profile_name"]="player_$($i)_profile_name="}
                    $game=Edit-EdenControls112 $custom $names
                    $record.custom=$game.Undo
                    $record.title=$TitleId
                }
            }
        }
        Write-EdenFile112 "$path.luma-pads112.json" (ConvertTo-Json -InputObject $record -Depth 6 -Compress)
        try{
            Write-EdenFile112 $path $change.Text
            if($record.custom){Write-EdenFile112 $custom $game.Text}
        }catch{Undo-EdenSession112 $path;throw}
        $active=$true
        return [pscustomobject]@{ConfigPath=$path;Lease=$lease;Count=$Pads.Count}
    }finally{if(!$active){$lease.Dispose()}}
}

function Restore-LumaEdenPads($Session) {
    if($null -eq $Session -or !$Session.Lease.CanWrite){return}
    try{Undo-EdenSession112 $Session.ConfigPath}
    finally{$Session.Lease.Dispose()}
}
