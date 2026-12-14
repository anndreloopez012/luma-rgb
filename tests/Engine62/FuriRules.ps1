# Pure evidence rules shared by the reader and synthetic fixtures. No device I/O.
function Stop-FuriSample([string]$Reason) { throw ('FURI|'+$Reason) }

function Read-FuriConnections([string]$Text,[datetime]$Started,[datetime]$Modified,[datetime]$Now){
    # Unity recycles the log. CreationTime can predate the current run by months.
    if($Modified -lt $Started -or $Modified -gt $Now.AddSeconds(1) -or $Started -gt $Now){
        Stop-FuriSample 'Player.log no se puede atribuir a esta ejecución. Espera a que Furi escriba su registro.'
    }
    if(!$Text -or $Text.Length -gt 2097152 -or
        [regex]::Matches($Text,'(?m)^Initialize engine version:').Count -ne 1 -or
        [regex]::Matches($Text,'(?m)^InControl \(version ').Count -ne 1){
        Stop-FuriSample 'Falta un inicio inequívoco de Unity e InControl en Player.log.'
    }
    $seen=@{}
    $summary=[ordered]@{Xbox=0;DS4=0;Nintendo=0;Desconocido=0;Cambios=0}
    $block=$null
    foreach($raw in ($Text -split '\n')){
        $line=$raw.Trim()
        if($line -match '^Attached native device with handle ([0-9]+):$'){
            $handle=$Matches[1]
            if($seen.ContainsKey($handle)){Stop-FuriSample 'Furi reutilizó una conexión. Repite desde una sesión nueva.'}
            $block=@{}
            $seen[$handle]=$block
            continue
        }
        if($line -match '^Detached native device with handle ([0-9]+):$'){
            $summary.Cambios++
            $seen.Remove($Matches[1])
            $block=$null
            continue
        }
        if($line -match '^Joystick (?:disconnected|reconnected) '){$summary.Cambios++;$block=$null;continue}
        if($line -match '^(?:Attached|Detached) native device'){Stop-FuriSample 'Formato de conexión de Furi desconocido.'}
        if($null -eq $block){continue}
        # InControl puts private identifiers between driver type and VID/PID.
        # Skip their values entirely and continue with the same device.
        if($line -match '^(Location ID|Serial Number):'){continue}
        if($line -match '^(Name|Driver Type|Vendor ID|Product ID|Buttons|Analogs):\s+(.+)$'){
            $field=$Matches[1]
            if($block.ContainsKey($field)){Stop-FuriSample 'Datos de conexión ambiguos en Player.log.'}
            $block[$field]=$Matches[2].Trim()
        }else{$block=$null}
    }
    foreach($entry in $seen.Values){
        $type='Desconocido'
        if($entry['Driver Type'] -eq 'XInput' -and $entry.Name -eq 'XInput Controller'){$type='Xbox'}
        elseif($entry['Driver Type'] -eq 'DirectInput'){
            if($entry['Vendor ID'] -match '^0x0?54c$' -and $entry['Product ID'] -match '^0x0?(9cc|5c4)$'){$type='DS4'}
            if($entry['Vendor ID'] -match '^0x0?57e$' -and $entry['Product ID'] -match '^0x(2009|2069)$'){$type='Nintendo'}
        }
        $summary[$type]++
    }
    # Only this aggregate may leave the diagnostic. Never return the raw log.
    return $summary
}

function Test-FuriProcess([int]$Count,[long]$InitialId,[long]$CurrentId,[long]$InitialStart,[long]$CurrentStart,[bool]$Focused){
    if($Count -ne 1){Stop-FuriSample 'Abre exactamente una instancia de Furi y deja visible el menú.'}
    if($InitialId -ne $CurrentId -or $InitialStart -ne $CurrentStart){Stop-FuriSample 'Furi se reinició durante la prueba.'}
    if(!$Focused){Stop-FuriSample 'Furi perdió el foco. Vuelve al menú y repite.'}
}

function Confirm-FuriFrame($Frame){
    if(!$Frame -or $Frame.pads -isnot [array] -or $Frame.pads.Count -lt 1 -or $Frame.pads.Count -ge 16){
        Stop-FuriSample 'No hay mandos activos o la lista del puente podría estar truncada.'
    }
    if($Frame.hideStatus -isnot [string] -or $Frame.xboxForced -isnot [bool]){
        Stop-FuriSample 'Falta información de aislamiento.'
    }
    $slots=@{}
    $routes=@{}
    foreach($pad in $Frame.pads){
        foreach($field in 'session81','route81','downEdges81','sentEdges81','edgeAt81'){
            $n=$pad.$field
            if(($n -isnot [int] -and $n -isnot [long]) -or $n -lt $(if($field -eq 'edgeAt81'){-1}else{0})){
                Stop-FuriSample 'Contadores incompletos. Se requiere un puente compatible con Luma 8.1 o superior.'
            }
        }
        foreach($field in 'virtualOn','compatibleHide','hidden','hasDown81','down81','outputNeutral'){
            if($pad.$field -isnot [bool]){Stop-FuriSample 'Indicadores incompletos del puente.'}
        }
        foreach($field in 'activeOutput','outputStatus','family','hardware'){
            if($pad.$field -isnot [string]){Stop-FuriSample 'Falta información del modo de salida.'}
        }
        if(!$pad.session81 -or $slots.ContainsKey($pad.session81)){Stop-FuriSample 'No se distinguen las sesiones físicas.'}
        $slots[$pad.session81]=$true
        if($pad.route81 -gt 0){
            if($routes.ContainsKey($pad.route81)){Stop-FuriSample 'Dos jugadores comparten el mismo destino virtual.'}
            $routes[$pad.route81]=$true
        }
    }
}

function Get-FuriFamily($Pad){
    if(!$Pad.virtualOn){
        if($Pad.family -eq 'xbox'){return 'Xbox'}
        if($Pad.family -eq 'ps' -and $Pad.hardware -match '^054c:(09cc|05c4)$'){return 'DS4'}
        if($Pad.family -eq 'switch' -and $Pad.hardware -match '^057e:(2009|2069)$'){return 'Nintendo'}
    }else{
        switch($Pad.activeOutput){'xbox'{return 'Xbox'} 'ps'{return 'DS4'} 'ns2pro'{return 'Nintendo'}}
    }
    return 'Desconocido'
}

function Add-FuriProblem($State,[string]$Message){[void]$State.problems.Add($Message)}

function New-FuriTrial($Frame,[string]$Mode,$Log){
    Confirm-FuriFrame $Frame
    $state=@{
        mode=$Mode;log=$Log;filter=$Frame.hideStatus;forced=$Frame.xboxForced
        problems=[Collections.Generic.HashSet[string]]::new();players=[ordered]@{}
        last=0;newest=0L
    }
    if($Frame.hideStatus -notin 'ready','off'){Add-FuriProblem $state 'El filtro todavía no confirma un estado estable.'}
    if($Frame.xboxForced -and $Mode -ne 'Xbox'){Add-FuriProblem $state 'La aplicación Xbox tiene prioridad sobre el modo pedido.'}
    if($Log.Cambios){Add-FuriProblem $state 'Hay desconexiones en esta sesión. Fija el modo antes de abrir Furi.'}
    if($Log[$Mode] -ne $Frame.pads.Count){Add-FuriProblem $state 'Faltan coincidencias uno a uno entre los jugadores físicos y las conexiones registradas por Furi.'}
    if(($Log.Xbox+$Log.DS4+$Log.Nintendo+$Log.Desconocido) -ne $Log[$Mode]){
        Add-FuriProblem $state 'Furi también informa de otra clase de mando. Revisa Steam Input y el aislamiento.'
    }
    foreach($pad in $Frame.pads){
        $state.players["$($pad.session81)"]=@{
            index=$state.players.Count+1;route=$pad.route81;emulated=$pad.virtualOn;hidden=$pad.hidden
            start=$pad.downEdges81;output=$pad.sentEdges81;time=$pad.edgeAt81
            inputDelta=0;outputDelta=0;first=-1;release=-1;down=$false
            family=Get-FuriFamily $pad;active=$pad.activeOutput
        }
        if($pad.down81){Add-FuriProblem $state 'Suelta todas las crucetas antes de tomar la referencia.'}
    }
    return $state
}

function Add-FuriFrame($State,$Frame,[int]$Ms,[long]$Stamp){
    Confirm-FuriFrame $Frame
    if($Ms -lt $State.last -or $Ms-$State.last -gt 750 -or $Stamp -lt $State.newest){
        Stop-FuriSample 'La lectura se interrumpió o retrocedió el reloj.'
    }
    if($Frame.pads.Count -ne $State.players.Count){Stop-FuriSample 'Cambió el número de mandos.'}
    if($Frame.hideStatus -ne $State.filter -or $Frame.xboxForced -ne $State.forced){
        Stop-FuriSample 'Cambió el estado de HidHide o la prioridad de Xbox.'
    }
    foreach($pad in $Frame.pads){
        $p=$State.players["$($pad.session81)"]
        if(!$p -or $p.route -ne $pad.route81 -or $p.emulated -ne $pad.virtualOn -or $p.hidden -ne $pad.hidden -or
            $p.family -ne (Get-FuriFamily $pad) -or $p.active -ne $pad.activeOutput){
            Stop-FuriSample 'Se reconectó un mando o cambió su salida. Repite con el modo ya estable.'
        }
        $j="J$($p.index)"
        if($p.family -ne $State.mode){Add-FuriProblem $State "$j requiere otra salida para el modo elegido."}
        if(!$pad.hasDown81){Add-FuriProblem $State "$j no tiene cruceta identificada."}
        if($pad.outputStatus -ne 'ready' -or $pad.outputNeutral -or $pad.activeOutput -notin 'switch','xbox','ps','ns2pro'){
            Add-FuriProblem $State "$j no tiene la salida activa y estable."
        }
        if($p.emulated){
            if(!$p.route -or !$pad.hidden -or !$pad.compatibleHide -or $Frame.hideStatus -ne 'ready'){
                Add-FuriProblem $State "$j carece de aislamiento virtual confirmado."
            }
        }elseif($pad.hidden -or $p.route -or $pad.sentEdges81){Add-FuriProblem $State "$j tiene una ruta nativa incoherente."}
        $physical=$pad.downEdges81-$p.start
        $sent=$pad.sentEdges81-$p.output
        if($physical -lt $p.inputDelta -or $sent -lt $p.outputDelta){Stop-FuriSample 'Se reinició un contador de flancos.'}
        if($physical -gt $p.inputDelta){
            if($pad.edgeAt81 -le $p.time){Stop-FuriSample 'No se pudo ordenar una pulsación física.'}
            $p.time=$pad.edgeAt81
            if($p.first -lt 0){$p.first=$Ms}
        }
        $p.inputDelta=$physical;$p.outputDelta=$sent;$p.down=$pad.down81
        if($p.first -ge 0 -and !$p.down -and $p.release -lt 0){$p.release=$Ms}
    }
    $State.last=$Ms;$State.newest=$Stamp
}

function Get-FuriReport($State,$FinalLog){
    $State=$State.Clone()
    $State.problems=[Collections.Generic.HashSet[string]]::new($State.problems)
    foreach($property in $State.log.Keys){
        if($State.log[$property] -ne $FinalLog[$property]){Add-FuriProblem $State 'Cambió el registro de conexiones durante la prueba.'}
    }
    $out=foreach($p in $State.players.Values){
        $j="J$($p.index)"
        if(!$p.inputDelta){Add-FuriProblem $State "$j sin toque físico. Pulsa y suelta ↓ una vez."}
        if($p.inputDelta -gt 1){Add-FuriProblem $State "$j registró más de un toque físico."}
        if($p.down -or ($p.first -ge 0 -and ($p.release -lt 0 -or $State.last-$p.release -lt 550))){
            Add-FuriProblem $State "$j requiere soltar y esperar al menos 550 ms."
        }
        if($p.first -ge 0 -and $p.release-$p.first -gt 250){Add-FuriProblem $State "$j mantuvo la cruceta. Repite con un toque corto."}
        if($p.emulated -and $p.outputDelta -ne $p.inputDelta){
            Add-FuriProblem $State "$j tiene distinta cantidad de toques físicos y salidas virtuales aceptadas."
        }
        foreach($other in $State.players.Values){
            if($p.index -lt $other.index -and $p.first -ge 0 -and $other.first -ge 0 -and [Math]::Abs($p.time-$other.time) -lt 550){
                Add-FuriProblem $State 'Los toques de varios jugadores fueron muy próximos. Repítelos por turnos.'
            }
        }
        [pscustomobject]@{
            jugador=$j;salida=$p.family;ruta=$(if($p.emulated){'virtual'}else{'nativa'})
            oculto=$p.hidden;flancosFisicos=$p.inputDelta
            flancosBus=$(if($p.emulated){$p.outputDelta}else{$null})
            suelto=!$p.down
        }
    }
    # Allowlist labels. Do not output paths, IDs, timestamps, names or raw logs.
    $status=if($State.filter -in 'off','missing','waiting','ready','restart','error'){$State.filter}else{'desconocido'}
    return [pscustomobject]@{
        resultado=$(if($State.problems.Count){'INCOMPLETA'}else{'RUTA_CORROBORADA'})
        modo=$State.mode;filtro=$status;xboxForzado=$State.forced
        conexionesFuri=[pscustomobject]$FinalLog;jugadores=@($out)
        pendientes=@($State.problems | Sort-Object)
        menu='Sin medir. Confirma visualmente un avance de una fila por toque. Los contadores solo cubren el puente.'
    }
}
