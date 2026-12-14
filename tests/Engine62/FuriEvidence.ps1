#requires -Version 7.0
# Read-only observer. No generated input, device probing, screenshots or log copies.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('Xbox','DS4','Nintendo')][string]$Mode,
    [ValidateRange(3,180)][int]$Seconds=15,
    [ValidateRange(0,120)][int]$WaitForFocus=25,
    [switch]$AsJson
)
$ErrorActionPreference='Stop'
. "$PSScriptRoot\FuriRules.ps1"

function Get-FuriInstance {
    $items=@(Get-Process -Name Furi -ErrorAction SilentlyContinue)
    if($items.Count -ne 1){Stop-FuriSample 'Abre una única instancia de Furi y espera al menú antes de medir.'}
    $current=$items[0]
    try{
        $path=$current.Path
        $dir=[IO.Path]::GetDirectoryName($path)
        if(!$dir -or [IO.Path]::GetFileName($path) -ne 'Furi.exe' -or
            !(Test-Path -LiteralPath "$dir\Furi_Data" -PathType Container) -or
            !(Test-Path -LiteralPath "$dir\UnityPlayer.dll" -PathType Leaf)){
            Stop-FuriSample 'La instancia encontrada no coincide con Furi para Windows.'
        }
        return @{number=$current.Id;start=$current.StartTime.ToUniversalTime()}
    }finally{$current.Dispose()}
}
function Test-FuriFocus([int]$Number){
    [uint32]$owner=0
    $window=[LumaReadOnly.LumaFuriFocus]::GetForegroundWindow()
    [void][LumaReadOnly.LumaFuriFocus]::GetWindowThreadProcessId($window,[ref]$owner)
    return $window -ne [IntPtr]::Zero -and $owner -eq $Number
}
function Confirm-FuriInstance($Initial){
    $current=Get-FuriInstance
    Test-FuriProcess 1 $Initial.number $current.number $Initial.start.Ticks $current.start.Ticks (Test-FuriFocus $Initial.number)
}
function Get-FuriLog([datetime]$Started){
    $file=Join-Path ([Environment]::GetFolderPath('UserProfile')) 'AppData\LocalLow\TheGameBakers\Furi\Player.log'
    if(!(Test-Path -LiteralPath $file -PathType Leaf)){Stop-FuriSample 'Falta Player.log de la sesión de Furi.'}
    $info=Get-Item -LiteralPath $file
    if(($info.Attributes -band [IO.FileAttributes]::ReparsePoint) -or $info.Length -gt 2097152){
        Stop-FuriSample 'Registro demasiado grande o redirigido.'
    }
    $stream=[IO.File]::Open($file,[IO.FileMode]::Open,[IO.FileAccess]::Read,([IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete))
    try{
        $data=[byte[]]::new($info.Length)
        $size=$stream.Read($data,0,$data.Length)
        if($size -ne $info.Length -or $stream.Length -ne $size){Stop-FuriSample 'Player.log está cambiando. Espera a que el menú se estabilice.'}
        $text=[Text.UTF8Encoding]::new($false,$true).GetString($data).TrimStart([char]0xfeff)
        $log=Read-FuriConnections $text $Started $info.LastWriteTimeUtc ([datetime]::UtcNow)
        # Retain only a digest of the initial bytes. Replacing or truncating
        # this log invalidates the sample even if the device totals match.
        $sha=[Security.Cryptography.SHA256]::Create()
        try{
            $len=if($null -ne $script:firstSize){$script:firstSize}else{$size}
            if($size -lt $len){Stop-FuriSample 'Player.log se truncó durante la lectura.'}
            $digest=[Convert]::ToBase64String($sha.ComputeHash($data,0,$len))
            if($script:firstDigest -and $script:firstDigest -cne $digest){Stop-FuriSample 'Player.log cambió de sesión.'}
            $script:firstSize=$len;$script:firstDigest=$digest
        }finally{$sha.Dispose()}
        return $log
    }finally{$stream.Dispose()}
}
function Get-FuriTelemetry($View,[long]$After=0){
    for($i=0;$i -lt 32;$i++){
        $stamp=$View.ReadInt64(0)
        $size=$View.ReadInt32(8)
        $age=[datetime]::UtcNow.Ticks-$stamp
        if($stamp -gt $After -and $age -ge 0 -and $age -lt 12000000L -and $size -ge 2 -and $size -le 32756){
            $bytes=[byte[]]::new($size)
            $copied=$View.ReadArray(12,$bytes,0,$size)
            if($copied -eq $size -and $View.ReadInt64(0) -eq $stamp){
                return @{frame=([Text.UTF8Encoding]::new($false,$true).GetString($bytes)|ConvertFrom-Json);stamp=$stamp}
            }
        }
        Start-Sleep -Milliseconds 20
    }
    Stop-FuriSample 'No hay telemetría reciente y estable de Luma. Comprueba el puente.'
}

$script:firstSize=$script:firstDigest=$null
$channel=$view=$null
$reason='No se pudo comprobar el proceso y el foco. Ejecuta la prueba en Windows con Furi abierto.'
try{
    if(!('LumaReadOnly.LumaFuriFocus' -as [type])){
        Add-Type -Name LumaFuriFocus -Namespace LumaReadOnly -MemberDefinition @'
[System.Runtime.InteropServices.DllImport("user32.dll")]
public static extern System.IntPtr GetForegroundWindow();
[System.Runtime.InteropServices.DllImport("user32.dll")]
public static extern uint GetWindowThreadProcessId(System.IntPtr hWnd, out uint processId);
'@
    }
    $game=Get-FuriInstance
    $clock=[Diagnostics.Stopwatch]::StartNew()
    if(!$AsJson){Write-Host 'Vuelve a Furi sin tocar la cruceta. Tras dos segundos, pulsa ↓ una vez por jugador, con dos segundos de separación.'}
    while(!(Test-FuriFocus $game.number)){
        if($clock.Elapsed.TotalSeconds -ge $WaitForFocus){Stop-FuriSample 'Furi no llegó a primer plano.'}
        Start-Sleep -Milliseconds 100
    }
    Confirm-FuriInstance $game
    $reason='No se pudo validar el registro activo de Furi.'
    $firstLog=Get-FuriLog $game.start
    $reason='No se pudo leer la telemetría. Comprueba que el puente de Luma esté activo.'
    $channel=[IO.MemoryMappedFiles.MemoryMappedFile]::OpenExisting('Local\Luma.Pads62',[IO.MemoryMappedFiles.MemoryMappedFileRights]::Read)
    $view=$channel.CreateViewAccessor(0,32768,[IO.MemoryMappedFiles.MemoryMappedFileAccess]::Read)
    # Wait for a publication after the focus check, not a pre-game snapshot.
    $sample=Get-FuriTelemetry $view ([datetime]::UtcNow.Ticks)
    Confirm-FuriInstance $game
    $state=New-FuriTrial $sample.frame $Mode $firstLog
    Add-FuriFrame $state $sample.frame 0 $sample.stamp
    $clock.Restart()
    while($clock.Elapsed.TotalSeconds -lt $Seconds){
        Start-Sleep -Milliseconds 85
        Confirm-FuriInstance $game
        $sample=Get-FuriTelemetry $view
        Add-FuriFrame $state $sample.frame $clock.ElapsedMilliseconds $sample.stamp
    }
    $reason='No se pudo comprobar la continuidad del registro de Furi.'
    $lastLog=Get-FuriLog $game.start
    Confirm-FuriInstance $game
    $result=Get-FuriReport $state $lastLog
}catch{
    if($_.Exception.Message.StartsWith('FURI|')){$reason=$_.Exception.Message.Substring(5)}
    $result=[pscustomobject]@{
        resultado='SIN_MUESTRA';modo=$Mode;pendientes=@($reason)
        menu='Sin medir. No se puede deducir la respuesta del menú.'
    }
}finally{
    if($view){$view.Dispose()}
    if($channel){$channel.Dispose()}
}
if($AsJson){$result | ConvertTo-Json -Depth 5 -Compress}else{
    $result | Format-List resultado,modo,filtro,xboxForzado,conexionesFuri,pendientes,menu
    if($result.jugadores){$result.jugadores | Format-Table -AutoSize}
}
if($result.resultado -ne 'RUTA_CORROBORADA'){exit 2}
exit 0
