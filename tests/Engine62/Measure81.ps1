# Opt-in manual diagnostic. Run outside games. No preference or file writes.
[CmdletBinding()]
param([ValidateRange(1,120)][int]$Seconds=5,[switch]$Pulse)
$ErrorActionPreference='Stop'
function Read-PadFrame81 {
    for ($attempt=0;$attempt -lt 12;$attempt++) {
        $time=$view.ReadInt64(0)
        $size=$view.ReadInt32(8)
        if ($size -ge 2 -and $size -le 32756 -and [Math]::Abs([datetime]::UtcNow.Ticks-$time) -lt 25000000L) {
            $buffer=New-Object byte[] $size
            [void]$view.ReadArray(12,$buffer,0,$size)
            if ($view.ReadInt64(0) -eq $time) {
                return ([Text.Encoding]::UTF8.GetString($buffer) | ConvertFrom-Json)
            }
        }
        Start-Sleep -Milliseconds 35
    }
    throw 'No hay datos recientes del puente.'
}
function Set-PadLease81([long]$Session,[long]$Stamp,[long]$Send) {
    $lease.Write(0,0L)
    [Threading.Thread]::MemoryBarrier()
    $lease.Write(8,$Session)
    $lease.Write(16,$Send)
    [Threading.Thread]::MemoryBarrier()
    $lease.Write(0,$Stamp)
}
$lease=$channel=$view=$memory=$null
[long]$last=0
try {
    $memory=[IO.MemoryMappedFiles.MemoryMappedFile]::OpenExisting('Local\Luma.Pads62',[IO.MemoryMappedFiles.MemoryMappedFileRights]::Read)
    $view=$memory.CreateViewAccessor(0,32768,[IO.MemoryMappedFiles.MemoryMappedFileAccess]::Read)
    $channel=[IO.MemoryMappedFiles.MemoryMappedFile]::OpenExisting('Local\Luma.Probe81',[IO.MemoryMappedFiles.MemoryMappedFileRights]::ReadWrite)
    $lease=$channel.CreateViewAccessor(0,24)
    if ($lease.ReadInt64(0) -gt [datetime]::UtcNow.AddSeconds(-6).Ticks) {throw 'Cierra la pantalla de prueba de mandos antes de medir.'}
    $frame=Read-PadFrame81
    if (!$frame.pads.Count) {throw 'No hay mandos activos.'}
    $index=0
    foreach ($initial in $frame.pads) {
        $index++
        [long]$session=$initial.session81
        if ($session -le 0) {throw 'Se requiere el puente 8.1.'}
        $last=[datetime]::UtcNow.Ticks
        [long]$request=0
        $result='Not requested'
        if ($Pulse) {
            $result='Unavailable'
            if ($initial.rumble) {
                Set-PadLease81 $session $last 0
                Start-Sleep -Milliseconds 200
                if ($lease.ReadInt64(0) -ne $last) {throw 'Otro proceso ha tomado la prueba.'}
                $last=[datetime]::UtcNow.Ticks
                $request=$last
                $result='No acknowledgement'
            }
        }
        Set-PadLease81 $session $last $request
        $clock=[Diagnostics.Stopwatch]::StartNew()
        $peak=0
        $p=$initial
        $alive=$true
        $samples=0
        Write-Verbose "J$index - $Seconds s"
        while ($clock.Elapsed.TotalSeconds -lt $Seconds) {
            Start-Sleep -Milliseconds 70
            $current=Read-PadFrame81
            if ($lease.ReadInt64(0) -ne $last) {throw 'Otro proceso ha tomado la prueba.'}
            if ($request -gt 0 -and $current.pulseAck81 -eq $request) {
                $result=if ($current.pulseAccepted81) {'Accepted by SDL'} else {'Rejected'}
            }
            $match=@($current.pads | Where-Object {$_.session81 -eq $session})
            if ($match.Count -ne 1) {$alive=$false;break}
            $p=$match[0]
            $samples=$p.motion81-$initial.motion81
            if ($samples -gt 0) {
                foreach ($value in $p.gx,$p.gy,$p.gz81) {$peak=[Math]::Max($peak,[Math]::Abs([int]$value))}
            }
            if ([datetime]::UtcNow.Ticks-$last -ge 20000000L) {
                $last=[datetime]::UtcNow.Ticks
                Set-PadLease81 $session $last 0
            }
        }
        [PSCustomObject]@{
            Player=$index; Connected=$alive; Family=$p.family; PhysicalHidden=$p.hidden; Virtual=$p.virtualOn
            Output=$p.activeOutput; Status=$p.outputStatus; Neutral=$p.outputNeutral; XboxForced=$current.xboxForced
            Pulse=$result; MotionSamples=$samples; PeakDegSec=$peak
            PhysicalDown=$p.downEdges81-$initial.downEdges81
            VirtualDown=if ($p.virtualOn -and $p.route81 -eq $initial.route81) {$p.sentEdges81-$initial.sentEdges81} else {$null}
        }
    }
} finally {
    if ($lease -and $last -and $lease.ReadInt64(0) -eq $last) {Set-PadLease81 0 0 0}
    foreach ($item in $lease,$channel,$view,$memory) {if ($item) {$item.Dispose()}}
}
