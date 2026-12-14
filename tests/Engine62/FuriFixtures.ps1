#requires -Version 7.0
# Pure, in-memory fixtures. Does not invoke FuriEvidence or query process/device state.
$ErrorActionPreference='Stop'
. "$PSScriptRoot\FuriRules.ps1"
$checks=0
function Assert-Furi([bool]$Ok,[string]$Name){
    if(!$Ok){throw "Prueba fallida $Name"}
    $script:checks++
}
function Assert-FuriRejected([scriptblock]$Action,[string]$Name){
    $blocked=$false
    try{& $Action|Out-Null}catch{if(!$_.Exception.Message.StartsWith('FURI|')){throw};$blocked=$true}
    Assert-Furi $blocked $Name
}
function New-FuriFixture([string]$Mode,[int]$Players=1){
    $pads=@()
    $lines=@('Initialize engine version: 2020.3.26f1','InControl (version 1.8.7 build 9372)')
    for($i=1;$i -le $Players;$i++){
        $virtual=$Mode -ne 'Nintendo'
        $output=switch($Mode){Xbox{'xbox'}DS4{'ps'}Nintendo{'switch'}}
        $pad=[pscustomobject]@{
            session81=638000000000000000L+$i;route81=$(if($virtual){638000000000001000L+$i}else{0L})
            hasDown81=$true;down81=$false;downEdges81=3;edgeAt81=-1L;sentEdges81=$(if($virtual){2}else{0})
            hidden=$virtual;virtualOn=$virtual;outputNeutral=$false;outputStatus='ready'
            activeOutput=$output;compatibleHide=$true;family='switch';hardware='057e:2009';name='PRIVATE_FIXTURE'
        }
        $pads+=$pad
        $lines+="Attached native device with handle $i"+':'
        switch($Mode){
            Xbox{$lines+='Name: XInput Controller','Driver Type: XInput'}
            DS4{$lines+='Name: HID VHF Driver','Driver Type: DirectInput','Location ID: PRIVATE_FIXTURE','Serial Number: PRIVATE_FIXTURE','Vendor ID: 0x54c','Product ID: 0x9cc'}
            Nintendo{$lines+='Name: Pro Controller','Driver Type: DirectInput','Location ID: PRIVATE_FIXTURE','Serial Number: PRIVATE_FIXTURE','Vendor ID: 0x57e','Product ID: 0x2009'}
        }
    }
    $frame=[pscustomobject]@{pads=$pads;hideStatus='ready';xboxForced=$false}
    $text=$lines -join [Environment]::NewLine
    $log=Read-FuriConnections $text $script:started $script:modified $script:now
    $trial=New-FuriTrial $frame $Mode $log
    Add-FuriFrame $trial $frame 0 100L
    return @{trial=$trial;frame=$frame;log=$log;text=$text}
}
function Add-FuriTouchFixture($Fixture,[int]$Player=0,[int]$At=100){
    $pad=$Fixture.frame.pads[$Player]
    $pad.downEdges81++;$pad.edgeAt81=$At;$pad.down81=$true
    if($pad.virtualOn){$pad.sentEdges81++}
    Add-FuriFrame $Fixture.trial $Fixture.frame $At (100L+$At)
    $pad.down81=$false
    Add-FuriFrame $Fixture.trial $Fixture.frame ($At+100) (200L+$At)
    Add-FuriFrame $Fixture.trial $Fixture.frame ($At+700) (800L+$At)
}

$now=[datetime]::new(2026,12,13,12,0,0,[DateTimeKind]::Utc)
$started=$now.AddMinutes(-1)
$modified=$now.AddSeconds(-2)
foreach($mode in 'Xbox','DS4','Nintendo'){
    $f=New-FuriFixture $mode
    Assert-Furi ($f.log[$mode] -eq 1) "registro $mode"
    $r=Get-FuriReport $f.trial $f.log
    Assert-Furi ($r.resultado -eq 'INCOMPLETA') "sin pulsación $mode"
    Add-FuriTouchFixture $f
    $r=Get-FuriReport $f.trial $f.log
    Assert-Furi ($r.resultado -eq 'RUTA_CORROBORADA' -and $r.jugadores[0].flancosFisicos -eq 1) "un toque $mode"
    Assert-Furi (($r | ConvertTo-Json -Depth 5) -notmatch 'PRIVATE_FIXTURE|638000|057e|Unity|session81|hardware') "privacidad $mode"
    Assert-Furi ($r.menu.StartsWith('Sin medir.')) "sin inferir el menú $mode"
    if($mode -eq 'Nintendo'){Assert-Furi ($null -eq $r.jugadores[0].flancosBus) 'nativo sin bus'}
}
$f=New-FuriFixture Xbox 2
Add-FuriTouchFixture $f
$f.frame.pads=@($f.frame.pads[1],$f.frame.pads[0])
Add-FuriTouchFixture $f 0 1200
$r=Get-FuriReport $f.trial $f.log
Assert-Furi ($r.resultado -eq 'RUTA_CORROBORADA' -and $r.jugadores.Count -eq 2) 'dos mandos, dos conexiones, un toque por mando pese al reordenamiento'
$single=New-FuriFixture Xbox
Add-FuriTouchFixture $single
$r=Get-FuriReport $single.trial $f.log
Assert-Furi ($r.resultado -eq 'INCOMPLETA') 'conexión adicional durante prueba'
$f=New-FuriFixture DS4
$f.frame.pads[0].sentEdges81++
Add-FuriTouchFixture $f
Assert-Furi ((Get-FuriReport $f.trial $f.log).resultado -eq 'INCOMPLETA') 'dos salidas'
$f=New-FuriFixture DS4
Add-FuriTouchFixture $f
Add-FuriTouchFixture $f 0 1100
Assert-Furi ((Get-FuriReport $f.trial $f.log).resultado -eq 'INCOMPLETA') 'dos toques físicos'
$f=New-FuriFixture DS4
$f.frame.pads[0].outputNeutral=$true
Add-FuriTouchFixture $f
Assert-Furi ((Get-FuriReport $f.trial $f.log).resultado -eq 'INCOMPLETA') 'salida neutra'
$f=New-FuriFixture DS4
$f.frame.pads[0].hidden=$false
Assert-FuriRejected {Add-FuriFrame $f.trial $f.frame 100 110L} 'cambio de aislamiento'
$f=New-FuriFixture DS4
$f.frame.pads[0].route81++
Assert-FuriRejected {Add-FuriFrame $f.trial $f.frame 100 110L} 'cambio de destino'
$f=New-FuriFixture Xbox
$f.frame.pads[0].session81++
Assert-FuriRejected {Add-FuriFrame $f.trial $f.frame 100 110L} 'reconexión'
$f=New-FuriFixture Nintendo
$f.frame.pads[0].downEdges81--
Assert-FuriRejected {Add-FuriFrame $f.trial $f.frame 100 110L} 'contador reiniciado'
Assert-FuriRejected {Read-FuriConnections $f.text $started $started.AddSeconds(-2) $now} 'registro antiguo'
Assert-FuriRejected {Read-FuriConnections $f.text $started $now.AddHours(1) $now} 'registro futuro'
Assert-FuriRejected {Read-FuriConnections ($f.text+$f.text) $started $modified $now} 'dos inicios'
Assert-FuriRejected {Test-FuriProcess 2 1 1 100 100 $true} 'dos procesos'
Assert-FuriRejected {Test-FuriProcess 1 1 1 100 300 $true} 'PID reutilizado'
Assert-FuriRejected {Test-FuriProcess 1 1 1 100 100 $false} 'foco perdido'
$f=New-FuriFixture Xbox 2
$f.frame.pads[1].route81=$f.frame.pads[0].route81
Assert-FuriRejected {Confirm-FuriFrame $f.frame} 'bus repetido'
$f=New-FuriFixture Xbox
$f.frame.pads[0].sentEdges81=$null
Assert-FuriRejected {Confirm-FuriFrame $f.frame} 'telemetría incompleta'
$f=New-FuriFixture DS4
$f.frame.pads[0].hidden=$false
$f.trial=New-FuriTrial $f.frame DS4 $f.log
Add-FuriTouchFixture $f
Assert-Furi ((Get-FuriReport $f.trial $f.log).resultado -eq 'INCOMPLETA') 'salida virtual con mando expuesto'
$f=New-FuriFixture Xbox 2
$f.frame.pads[0].downEdges81++;$f.frame.pads[0].sentEdges81++;$f.frame.pads[0].edgeAt81=100L
$f.frame.pads[1].downEdges81++;$f.frame.pads[1].sentEdges81++;$f.frame.pads[1].edgeAt81=112L
Add-FuriFrame $f.trial $f.frame 120 220L
Add-FuriFrame $f.trial $f.frame 720 820L
$r=Get-FuriReport $f.trial $f.log
Assert-Furi ($r.resultado -eq 'INCOMPLETA' -and $r.pendientes.Count -eq 1 -and $r.pendientes[0] -match 'turnos') 'dos jugadores simultáneos sin inferir duplicación'
$f=New-FuriFixture Nintendo
$f.frame.pads[0].downEdges81++;$f.frame.pads[0].edgeAt81=100L;$f.frame.pads[0].down81=$true
Add-FuriFrame $f.trial $f.frame 100 200L
$f.frame.pads[0].down81=$false
Add-FuriFrame $f.trial $f.frame 500 600L
Add-FuriFrame $f.trial $f.frame 1100 1200L
Assert-Furi ((Get-FuriReport $f.trial $f.log).resultado -eq 'INCOMPLETA') 'tecla mantenida'
$f=New-FuriFixture Xbox
$f.frame.pads[0].downEdges81++;$f.frame.pads[0].edgeAt81=100L
Add-FuriFrame $f.trial $f.frame 100 200L
Add-FuriFrame $f.trial $f.frame 710 810L
Assert-Furi ((Get-FuriReport $f.trial $f.log).resultado -eq 'INCOMPLETA') 'sin aceptación del bus'
$f=New-FuriFixture DS4
Assert-FuriRejected {Add-FuriFrame $f.trial $f.frame 800 900L} 'laguna temporal'
Assert-FuriRejected {Add-FuriFrame $f.trial $f.frame 100 90L} 'publicación antigua'
$mixed=Read-FuriConnections ($f.text+[Environment]::NewLine+'Detached native device with handle 1:') $started $modified $now
Assert-Furi ($mixed.Cambios -eq 1 -and $mixed.DS4 -eq 0) 'desconexión en el registro'
$invalid=Read-FuriConnections ($f.text.Replace('0x54c','0x1234')) $started $modified $now
Assert-Furi ($invalid.Desconocido -eq 1 -and $invalid.DS4 -eq 0) 'un nombre de mando no acredita su identidad'
$f=New-FuriFixture Nintendo
$f.frame.pads[0].family='xbox'
$f.trial=New-FuriTrial $f.frame Nintendo $f.log
Add-FuriTouchFixture $f
Assert-Furi ((Get-FuriReport $f.trial $f.log).resultado -eq 'INCOMPLETA') 'paso nativo de otro hardware no es Nintendo'
Write-Output "PASS Furi · $checks comprobaciones sintéticas, cero lecturas del equipo"
