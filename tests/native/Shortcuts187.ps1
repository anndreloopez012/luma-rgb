#requires -Version 7.2
# Only create disposable shortcuts under a random owned rehearsal folder.
[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
Set-StrictMode -Version 3
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$operation="$repo\integrations\native\Shortcuts187.ps1"
$trial=[guid]::NewGuid().ToString('N')
$root="$repo\build\upgrade-181\$trial"
$start="$root\Startup"
$app="$root\LumaPC"
$menu="$root\Programs\Luma Deck"
$old="$app\Integraciones\Playnite"
$record="$root\LumaUpgrade181"
$txn="$root\LumaShortcuts187"
$exe="$app\Luma.exe"
$boot="$start\Luma Consola.lnk"
$tray="$start\Luma RGB.lnk"
$pad="$start\Manba Consola.lnk"
$pin="$root\Pinned\Playnite - Consola.lnk"
$play="$menu\Jugar con Luma Deck.lnk"
$options="$menu\Configurar Luma Deck.lnk"
$manual="$menu\Guía de Luma Deck.lnk"
$unrelated="$menu\Acceso propio.lnk"
$system=[Environment]::SystemDirectory
$ws=New-Object -ComObject WScript.Shell
function Assert-Case187([bool]$Passed,[string]$Name){if(!$Passed){throw $Name}}
function Digest187([string]$Name){(Get-FileHash -LiteralPath $Name -Algorithm SHA256).Hash}
function Set-Link187($Name,$Target,$Parameters,$Directory){
    $l=$ws.CreateShortcut($Name)
    $l.TargetPath=$Target
    $l.WorkingDirectory=$Directory
    $l.Arguments=$Parameters
    $l.Save()
}
function Script187([string]$OperationName,[switch]$ConsoleMode){
    & $operation -Trial $trial -Action $OperationName -ConsoleMode:$ConsoleMode
}
function Refuse187([string]$OperationName,[string]$Message){
    try{Script187 $OperationName|Out-Null}catch{if($_.Exception.Message -match $Message){return};throw}
    throw "No se rechazó $OperationName."
}
foreach($d in $start,$old,$menu,$record,"$root\Pinned"){
    [void][IO.Directory]::CreateDirectory($d)
}
[IO.File]::WriteAllText("$root\owner.txt",$trial)
[IO.File]::WriteAllText($exe,'fixture, not executable')
Set-Link187 $boot "$old\LumaInicio.exe" '--inicio' $old
Set-Link187 $tray $exe '--bandeja' $app
Set-Link187 $pad "$root\ManbaConsola\ManbaConsola.exe" '' "$root\ManbaConsola"
Set-Link187 $pin "$root\Playnite\Playnite.FullscreenApp.exe" '--startfullscreen' "$root\Playnite"
Set-Link187 $play "$old\LumaInicio.exe" '--biblioteca' $old
Set-Link187 $options "$system\WindowsPowerShell\v1.0\powershell.exe" ('-NoProfile -WindowStyle Hidden -ExecutionPolicy RemoteSigned -File "'+$old+'\FinishDeck122.ps1" -Interactive -Social -ConsoleExtras -ConsoleStartup') $old
Set-Link187 $manual "$system\notepad.exe" ('"'+$old+'\Guia-Playnite.md"') $system
Set-Link187 $unrelated $exe '--seguro' $app
$original=@{}
foreach($file in $pin,$play,$options,$manual,$unrelated,$pad,$tray){$original[$file]=Digest187 $file}
$status=Script187 Check
Assert-Case187 (!$status.VerifiedStartup -and $status.TrayPresent -and $status.LegacyBefore -eq 3 -and $status.LegacyTaskbarLink) 'legacy inventory'
Refuse187 Apply 'Cutover181'
Assert-Case187 (!(Test-Path -LiteralPath $txn)) 'preflight writes'
Set-Link187 $boot $exe '--biblioteca-luma' $app
$original[$boot]=Digest187 $boot
$external="$root\ManbaConsola\ManbaConsola.exe"
$internal="$app\Controller\ManbaConsola.exe"
$second="$start\Luma Mando.lnk"
foreach($file in $external,$internal){
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($file))
    [IO.File]::WriteAllText($file,'test bridge, not executable')
}
$state=@{version=181;root=$app;files=@(@{slot='Luma.exe';after=Digest187 $exe},@{slot='Console';after=Digest187 $boot},
    @{slot='External';after=Digest187 $external},@{slot='Controller\ManbaConsola.exe';after=Digest187 $internal})}
[IO.File]::WriteAllText("$record\state.json",($state|ConvertTo-Json -Depth 5))
[IO.File]::WriteAllText("$record\verified.txt",(Digest187 "$record\state.json"))
Refuse187 Apply 'Cutover181'
[IO.File]::Move($tray,"$record\tray.before")
Assert-Case187 ((Script187 Check).VerifiedStartup) 'native startup verified'
$applied=Script187 Apply
Assert-Case187 ($applied.Changed -eq 3 -and $applied.NativeAfter -eq 3 -and !$applied.LegacyAfter) 'three replacements'
Assert-Case187 ((Script187 Apply).Changed -eq 0) 'repeat apply'
Assert-Case187 ((Script187 Check).NativeBefore -eq 3) 'native targets'
Assert-Case187 ($ws.CreateShortcut($play).Arguments -ceq '--biblioteca-luma' -and !$ws.CreateShortcut($options).Arguments) 'native library and settings'
Assert-Case187 ($ws.CreateShortcut($manual).Arguments -ieq ('"'+$txn+'\Guia.txt"') -and (Test-Path -LiteralPath "$txn\Guia.txt")) 'native guide'
# Simulate an interruption after a single replacement.
[IO.File]::Copy("$txn\Options.before.lnk",$options,$true)
Assert-Case187 ((Script187 Apply).Changed -eq 1) 'partial retry'
$copy=[IO.File]::ReadAllBytes("$txn\Play.before.lnk")
[IO.File]::WriteAllText("$txn\Play.before.lnk","corrupt")
Refuse187 Restore 'respaldo'
[IO.File]::WriteAllBytes("$txn\Play.before.lnk",$copy)
Assert-Case187 ((Script187 Check).NativeBefore -eq 3) 'no edits after corrupt backup'
Assert-Case187 ((Digest187 $pad) -eq $original[$pad]) 'default excludes controller startup'
Set-Link187 $second $internal '' "$app\Controller"
Assert-Case187 ((Script187 Apply -ConsoleMode).BridgeBefore -eq 'Ambiguous' -and (Digest187 $pad) -eq $original[$pad]) 'ambiguous bridge skipped'
[IO.File]::Move($second,"$root\second.lnk")
[IO.File]::WriteAllText($external,'wrong bridge')
Assert-Case187 (!(Script187 Apply -ConsoleMode).BridgeChanged -and (Digest187 $pad) -eq $original[$pad]) 'bridge build mismatch skipped'
[IO.File]::WriteAllText($external,'test bridge, not executable')
[IO.File]::Copy($pad,"$root\pad.lnk")
Set-Link187 $pad $external '--personal' "$root\ManbaConsola"
Assert-Case187 ((Script187 Apply -ConsoleMode).BridgeBefore -eq 'Custom' -and $ws.CreateShortcut($pad).Arguments -ceq '--personal') 'custom bridge skipped'
[IO.File]::Copy("$root\pad.lnk",$pad,$true)
$mode=Script187 Apply -ConsoleMode
Assert-Case187 ($mode.BridgeChanged -and $mode.BridgeAfter -eq 'Console' -and $ws.CreateShortcut($pad).Arguments -ceq '--inicio-xbox' -and
    $ws.CreateShortcut($pad).TargetPath -ieq $external) 'explicit verified external mode'
Assert-Case187 (!(Script187 Apply -ConsoleMode).BridgeChanged) 'idempotent console mode'
$before=Digest187 $play
Set-Link187 $options $exe '--custom-launch' $app
$custom=Digest187 $options
Refuse187 Restore 'cambió un acceso'
Assert-Case187 ((Digest187 $play) -eq $before -and (Digest187 $options) -eq $custom) 'preserve edited shortcuts'
[IO.File]::Copy("$txn\Options.lnk",$options,$true)
Assert-Case187 ((Script187 Restore).Changed -eq 3 -and (Script187 Restore).Changed -eq 0) 'idempotent restore'
foreach($file in $pin,$boot,$play,$options,$manual,$unrelated,$pad){
    Assert-Case187 ((Digest187 $file) -ceq $original[$file]) 'original bytes'
}
Assert-Case187 ((Digest187 "$record\tray.before") -ceq $original[$tray] -and !(Test-Path -LiteralPath $tray)) 'cutover owns tray'
Assert-Case187 ((Get-ChildItem -LiteralPath $txn -Filter '*.before.lnk').Count -eq 3) 'original backups retained'
[IO.File]::WriteAllText($exe,'changed fixture')
Refuse187 Apply 'Cutover181'
[IO.File]::WriteAllText($exe,'fixture, not executable')
[IO.Directory]::Move($txn,"$root\Retained")
Set-Link187 $options $exe '--custom-launch' $app
$custom=Digest187 $options
[IO.File]::Move($manual,"$root\missing.lnk")
$partial=Script187 Apply
Assert-Case187 ($partial.Changed -eq 1 -and $partial.CustomPreserved -eq 1 -and (Digest187 $options) -eq $custom -and
    !(Test-Path -LiteralPath $manual)) 'retain customized and absent entries'
[IO.File]::WriteAllText("$record\verified.txt",('0'*64))
Refuse187 Apply 'Cutover181'
Assert-Case187 ((Script187 Restore).Changed -eq 1 -and (Digest187 $play) -eq $original[$play]) 'independent restoration'
[IO.Directory]::Move($txn,"$root\Second")
[IO.File]::Move($pad,"$root\external.lnk")
[IO.File]::Move("$root\second.lnk",$second)
[IO.File]::Move($play,"$root\play.lnk")
[IO.File]::WriteAllText("$record\verified.txt",(Digest187 "$record\state.json"))
$initial=Digest187 $second
$inner=Script187 Apply -ConsoleMode
Assert-Case187 ($inner.Changed -eq 0 -and $inner.BridgeChanged -and $ws.CreateShortcut($second).Arguments -ceq '--inicio-xbox' -and
    $ws.CreateShortcut($second).TargetPath -ieq $internal) 'explicit verified internal bridge with no eligible deck shortcuts'
Assert-Case187 ((Script187 Restore).BridgeChanged -and (Digest187 $second) -eq $initial) 'exact internal bridge restore'
[IO.File]::WriteAllText("$root\owner.txt","invalid")
Refuse187 Check 'Ensayo'
Write-Output 'PASS native menu, tray guard, unchanged pin, verified opt-in --inicio-xbox for each bridge, ambiguous/custom refusal, retained backups and exact recovery.'
