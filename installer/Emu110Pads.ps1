#requires -Version 5.1
. (Join-Path $PSScriptRoot 'Emu110EdenPads.ps1')
. (Join-Path $PSScriptRoot 'Emu110RetroPads.ps1')
. (Join-Path $PSScriptRoot 'Emu110SonyPads.ps1')

function Get-EmuRoute112([string]$SystemId){
    switch($SystemId){
        {$_ -in 'switch','n64','nds','3ds','snes','gb','gba'}{return 'switch'}
        {$_ -in 'ps1','ps2','ps3','ps4'}{return 'ps'}
        {$_ -in 'gamecube','arcade','sega'}{return 'xbox'}
        default{throw 'Consola sin perfil de entrada.'}
    }
}
function Get-EmuPadMode112([string]$SystemId){
    $file=Join-Path $script:EmuData 'controller-prefs.json'
    $auto=$true;$letters=$false
    if([IO.File]::Exists($file)){
        $prefs=[IO.File]::ReadAllText($file)|ConvertFrom-Json
        $auto=$prefs.manual -notcontains $SystemId
        $letters=$prefs.letters -eq $true
    }
    return [pscustomobject]@{auto=$auto;letters=$letters;route=(Get-EmuRoute112 $SystemId)}
}
function Set-EmuPadMode112([string]$SystemId,[bool]$Enabled,[bool]$Letters){
    [void](Get-EmuProfile $SystemId)
    [void](New-EmuFolder $script:EmuData)
    $file=Join-Path $script:EmuData 'controller-prefs.json'
    $manual=@()
    if([IO.File]::Exists($file)){
        $prefs=[IO.File]::ReadAllText($file)|ConvertFrom-Json
        $manual=@($prefs.manual|Where-Object {$_ -and $_ -ne $SystemId})
    }
    if(!$Enabled){$manual+=@($SystemId)}
    Save-LumaJson110 $file @{manual=$manual;letters=$Letters}
}
function Read-EmuBridge112 {
    try{
        $map=[IO.MemoryMappedFiles.MemoryMappedFile]::OpenExisting('Local\Luma.Pads62',[IO.MemoryMappedFiles.MemoryMappedFileRights]::Read)
        try{
            $view=$map.CreateViewAccessor(0,32768,[IO.MemoryMappedFiles.MemoryMappedFileAccess]::Read)
            try{
                $seq=$view.ReadInt32(0)
                $len=$view.ReadInt32(8)
                if($len -lt 2 -or $len -gt 32756){return}
                $data=[byte[]]::new($len)
                [void]$view.ReadArray(12,$data,0,$len)
                if($seq -ne $view.ReadInt32(0)){return}
                return ([Text.Encoding]::UTF8.GetString($data)|ConvertFrom-Json)
            }finally{$view.Dispose()}
        }finally{$map.Dispose()}
    }catch{return}
}
function Get-EmuVisible112([ValidateSet('eden','sony','retro')][string]$Driver){
    $tool=Join-Path $PSScriptRoot 'EmuPads\LumaEmuPads.exe'
    if(![IO.File]::Exists($tool)){return}
    Assert-LumaFolder110 ([IO.Path]::GetDirectoryName($tool))
    $start=[Diagnostics.ProcessStartInfo]::new($tool,$Driver)
    $start.UseShellExecute=$false
    $start.CreateNoWindow=$true
    $start.RedirectStandardOutput=$true
    $proc=[Diagnostics.Process]::Start($start)
    try{
        $read=$proc.StandardOutput.ReadToEndAsync()
        if(!$proc.WaitForExit(6000)){
            try{$proc.Kill()}catch{}
            throw 'El detector de mandos no respondió.'
        }
        if($proc.ExitCode -ne 0){throw 'No se pudo comprobar la entrada de los mandos.'}
        $json=[Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($read.Result))
        foreach($dev in ($json|ConvertFrom-Json)){
            if($dev.guid -match '^[a-f0-9]{32}$' -and $dev.index -ge 0 -and $dev.mapping){$dev}
        }
    }finally{$proc.Dispose()}
}
function Wait-EmuDevices112([string]$Route,[string]$Driver){
    # HID removal, virtual device creation and player assignment are asynchronous.
    # Observe both sides, including the retirement of previous virtual devices.
    $until=[DateTime]::UtcNow.AddSeconds(14)
    $previous='';$busy=$false
    do{
        $snapshot=Read-EmuBridge112
        if(!$snapshot){Start-Sleep -Milliseconds 55;$snapshot=Read-EmuBridge112}
        $busy=$false
        if($snapshot -and $null -ne $snapshot.emulator112 -and $snapshot.pads.Count){
            $busy=$snapshot.emulator112 -ne $Route -or $snapshot.xboxForced
            foreach($p in $snapshot.pads){
                if($p.outputStatus -in 'driver','fallback','hide-required'){continue}
                if($p.outputStatus -notin 'ready','release'){$busy=$true}
                if($p.activeOutput -notin $Route,'switch','ns2pro'){$busy=$true}
                if($p.hidden -and $p.activeOutput -eq 'switch'){$busy=$true}
            }
        }
        if(!$busy){
            $now=@(Get-EmuVisible112 $Driver)
            # Unsupported devices may be native. Reject duplicate SDL endpoints
            # during a driver transition instead of assigning the same pad twice.
            $signature=(@($now|ForEach-Object {"$($_.guid):$($_.port):$($_.player)"}) -join ';')
            if($snapshot.pads.Count -gt 0 -and $now.Count -ne $snapshot.pads.Count){$previous=''}
            elseif(!$now.Count -and !$snapshot.pads.Count){return}
            elseif($signature -and $signature -ceq $previous){return $now}
            else{$previous=$signature}
        }else{$previous=''}
        Start-Sleep -Milliseconds 220
    }while([DateTime]::UtcNow -lt $until)
    if($snapshot.xboxForced){throw 'Vuelve a Playnite para que Xbox libere el mando y abre el juego de nuevo.'}
    if($busy -or ($snapshot.pads.Count -and $now.Count -gt $snapshot.pads.Count)){
        throw 'El mando sigue cambiando de modo. Vuelve a abrir el juego cuando termine la conexión.'
    }
    return $now
}
function Exit-EmuPads112($Session){
    if(!$Session){return}
    try{
        if($Session.eden){Restore-LumaEdenPads -Session $Session.eden}
        if($Session.sony){Exit-EmuSonyPads112 $Session.sony}
        if($Session.retro){Remove-LumaRetroPadSession112 -Path $Session.retro}
    }finally{
        if($Session.lease){$Session.lease.Dispose()}
        if($Session.guard){$Session.guard.Dispose()}
    }
}
function Enter-EmuPads112($E,[string]$Game,[Diagnostics.ProcessStartInfo]$Start){
    $mode=Get-EmuPadMode112 $E.id
    if(!$Game -or !$mode.auto){return}
    $fresh=$false
    $guard=[Threading.EventWaitHandle]::new($true,[Threading.EventResetMode]::ManualReset,'Local\Luma.EmulatorSession112',[ref]$fresh)
    if(!$fresh){$guard.Dispose();throw 'Cierra el otro juego emulado para cambiar el perfil de mandos.'}
    $session=[pscustomobject]@{guard=$guard;lease=$null;eden=$null;sony=$null;retro=$null;count=0;route=$mode.route}
    try{
        $session.lease=[Threading.EventWaitHandle]::new($true,[Threading.EventResetMode]::ManualReset,('Local\Luma.Emulator112.'+$mode.route))
        $driver=if($E.core){'retro'}elseif($E.id -eq 'switch'){'eden'}else{'sony'}
        $pads=@(Wait-EmuDevices112 $mode.route $driver)
        $session.count=$pads.Count
        if($E.core){
            $Start.EnvironmentVariables['SDL_GAMECONTROLLER_USE_BUTTON_LABELS']='0'
            $base=Join-Path $script:EmuData ('Profiles\'+$E.id+'.cfg')
            $session.retro=New-LumaRetroPadSession112 -SystemId $E.id -Devices $pads -BaseConfig $base
            if($session.retro){
                if(!$Start.Arguments.Contains('"'+$base+'"')){throw 'No se encontró el perfil de la consola.'}
                $Start.Arguments=$Start.Arguments.Replace('"'+$base+'"','"'+$session.retro+'"')
            }
        }elseif($E.id -eq 'switch'){
            $ini=Join-Path $Start.WorkingDirectory 'user\config\qt-config.ini'
            $titleId=''
            if([IO.Path]::GetFileName($Game) -match '(?i)(?<![0-9A-F])(01[0-9A-F]{11}000)(?![0-9A-F])'){$titleId=$Matches[1]}
            $usable=@($pads|Select-Object -First 8)
            foreach($pad in $usable){$pad|Add-Member -NotePropertyName letters112 -NotePropertyValue $mode.letters -Force}
            $session.eden=Set-LumaEdenPads -ConfigPath $ini -Pads $usable -TitleId $titleId
        }else{
            if($E.id -eq 'ps3'){
                $names=@{}
                foreach($pad in $pads){
                    $pad.port=[int]$names[$pad.name];$names[$pad.name]=$pad.port+1
                }
            }
            $session.sony=Enter-EmuSonyPads112 $E $pads $Start
        }
        return $session
    }catch{Exit-EmuPads112 $session;throw}
}
