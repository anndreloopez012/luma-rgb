#requires -Version 7.2
<#
.SYNOPSIS
Migra los accesos de Luma Deck creados por el instalador.
.DESCRIPTION
Check es de solo lectura, también antes del cambio de versión. Apply requiere
Cutover181 verificado. Restore repone los accesos originales byte por byte
antes o después de revertir Cutover. Se conservan las copias y los cambios
ajenos detienen la operación. Los anclados pertenecen al shell de Windows.
Trial limita todas las rutas a un ensayo con marcador de propiedad.
-ConsoleMode añade --inicio-xbox al acceso existente del puente validado.
Solo afecta al inicio de sesión siguiente. Restore también revierte este cambio.
No activa modos de Windows en la sesión actual ni modifica accesos anclados.
#>
[CmdletBinding()]
param(
    [ValidateSet('Check','Apply','Restore')][string]$Action='Check',
    [switch]$ConsoleMode,
    [ValidatePattern('\A[a-f0-9]{32}\z')][string]$Trial
)
$ErrorActionPreference='Stop'
Set-StrictMode -Version 3
if(!$IsWindows -or ![Environment]::Is64BitProcess){throw 'Usa PowerShell 7 de 64 bits en Windows.'}
$lab=$PSBoundParameters.ContainsKey('Trial')
if($lab){
    $repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
    $base="$repo\build\upgrade-181\$Trial"
    $menu="$base\Programs\Luma Deck"
    $start="$base\Startup"
    $pins="$base\Pinned"
}else{
    if($Action -ne 'Check' -and [Security.Principal.WindowsPrincipal]::new([Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){
        throw 'Usa la cuenta de Luma sin elevar.'
    }
    $base=[Environment]::GetFolderPath('LocalApplicationData')
    $menu=Join-Path ([Environment]::GetFolderPath('Programs')) 'Luma Deck'
    $start=[Environment]::GetFolderPath('Startup')
    $pins=Join-Path ([Environment]::GetFolderPath('ApplicationData')) 'Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar'
}
$app="$base\LumaPC"
$exe="$app\Luma.exe"
$old="$app\Integraciones\Playnite"
$txn="$base\LumaShortcuts187"
$upgrade="$base\LumaUpgrade181"
$console="$start\Luma Consola.lnk"
$tray="$start\Luma RGB.lnk"
$system=[Environment]::SystemDirectory
$notepad="$system\notepad.exe"
$links=[ordered]@{Play='Jugar con Luma Deck.lnk';Options='Configurar Luma Deck.lnk';Guide='Guía de Luma Deck.lnk'}
$shell=New-Object -ComObject WScript.Shell

function Assert-Local187([string]$Path,[switch]$Folder){
    if($Path -notmatch '\A[A-Za-z]:\\' -or [IO.Path]::GetFullPath($Path) -ine $Path -or
        [IO.DriveInfo]::new($Path.Substring(0,3)).DriveType -ne 'Fixed'){throw 'Ruta no local.'}
    $f=Get-Item -Force -LiteralPath $Path
    if($f.PSIsContainer -ne $Folder.IsPresent -or $f.FullName -ine $Path -or (!$Folder -and $f.LinkType)){throw 'Tipo de archivo no válido.'}
    while($f){
        if($f.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Ruta redirigida.'}
        $f=if($f -is [IO.FileInfo]){$f.Directory}else{$f.Parent}
    }
}
function Hash187([string]$Path){
    Assert-Local187 $Path
    (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash
}
function Read-Menu187([string]$Path,[string]$Key){
    Assert-Local187 $Path
    $s=$shell.CreateShortcut($Path)
    $a=$s.Arguments
    $t=$s.TargetPath
    $w=$s.WorkingDirectory
    if($Key -eq 'Guide'){
        if($t -ieq $notepad -and $a -ieq ('"'+$old+'\Guia-Playnite.md"')){return 'Legacy'}
        if($t -ieq $notepad -and $a -ieq ('"'+$txn+'\Guia.txt"')){return 'Native'}
    }elseif($Key -eq 'Options'){
        $args122='-NoProfile -WindowStyle Hidden -ExecutionPolicy RemoteSigned -File "'+$old+'\FinishDeck122.ps1" -Interactive'
        if($t -ieq "$system\WindowsPowerShell\v1.0\powershell.exe" -and $w -ieq $old -and
            $a -match ('\A'+[regex]::Escape($args122)+'( -Social)?( -ConsoleExtras)?( -ConsoleStartup)?\z')){return 'Legacy'}
        if($t -ieq $exe -and $w -ieq $app -and !$a){return 'Native'}
    }else{
        if($t -ieq "$old\LumaInicio.exe" -and $a -ceq '--biblioteca' -and $w -ieq $old){return 'Legacy'}
        if($t -ieq $exe -and $a -ceq '--biblioteca-luma' -and $w -ieq $app){return 'Native'}
    }
    'Custom'
}
function Test-Cutover187 {
    if(!(Test-Path -LiteralPath "$upgrade\verified.txt") -or !(Test-Path -LiteralPath $console) -or (Test-Path -LiteralPath $tray)){return $false}
    Assert-Local187 "$upgrade\verified.txt"
    $path="$upgrade\state.json"
    if((Hash187 $path) -ine [IO.File]::ReadAllText("$upgrade\verified.txt").Trim()){return $false}
    $record=[IO.File]::ReadAllText($path)|ConvertFrom-Json -AsHashtable
    if($record.version -ne 181 -or $record.root -ine $app){return $false}
    Assert-Local187 $console
    $boot=$shell.CreateShortcut($console)
    if($boot.TargetPath -ine $exe -or $boot.Arguments -cne '--biblioteca-luma' -or $boot.WorkingDirectory -ine $app){return $false}
    foreach($file in 'Console','Luma.exe'){
        $slot=@($record.files|Where-Object slot -eq $file)
        $target=if($file -eq 'Console'){$console}else{$exe}
        if($slot.Count -ne 1 -or (Hash187 $target) -ine $slot[0].after){return $false}
    }
    return $true
}
function Read-Bridge187([string]$Path,[string]$Target){
    Assert-Local187 $Path
    $entry=$shell.CreateShortcut($Path)
    if($entry.TargetPath -ine $Target -or $entry.WorkingDirectory -ine [IO.Path]::GetDirectoryName($Target)){return 'Custom'}
    if($entry.Arguments -ceq '--inicio-xbox'){return 'Console'}
    if([string]::IsNullOrEmpty($entry.Arguments)){return 'Standard'}
    return 'Custom'
}
function Get-Bridge187 {
    $choices=@(
        @{Name='Manba Consola.lnk';Slot='External';Target="$base\ManbaConsola\ManbaConsola.exe"}
        @{Name='Luma Mando.lnk';Slot='Controller\ManbaConsola.exe';Target="$app\Controller\ManbaConsola.exe"}
    )
    $present=@($choices|Where-Object {Test-Path -LiteralPath "$start\$($_.Name)"})
    if(!$present.Count){return @{State='Absent';Trusted=$false}}
    if($present.Count -ne 1){return @{State='Ambiguous';Trusted=$false}}
    $b=$present[0]
    $b.Path="$start\$($b.Name)"
    $b.State=Read-Bridge187 $b.Path $b.Target
    $b.Trusted=$false
    if($verified -and $b.State -ne 'Custom' -and (Test-Path -LiteralPath $b.Target)){
        $proof=[IO.File]::ReadAllText("$upgrade\state.json")|ConvertFrom-Json -AsHashtable
        $rows=@($proof.files | Where-Object slot -eq $b.Slot)
        $b.Trusted=$rows.Count -eq 1 -and $rows[0].after -ieq (Hash187 $b.Target)
    }
    return $b
}
function Get-BridgeChange187([bool]$Undo){
    $folder="$txn\Bridge"
    if(!$Undo -and !$ConsoleMode){return}
    if(!(Test-Path -LiteralPath $folder)){
        if($Undo -or !$bridge.Trusted -or $bridge.State -ne 'Standard'){return}
        $temp="$txn\bridge-"+[guid]::NewGuid().ToString('N')
        [void](New-Item -ItemType Directory -Path $temp)
        $before=Hash187 $bridge.Path
        [IO.File]::Copy($bridge.Path,"$temp\before.lnk")
        [IO.File]::Copy("$temp\before.lnk","$temp\after.lnk")
        $link=$shell.CreateShortcut("$temp\after.lnk")
        $link.Arguments='--inicio-xbox'
        $link.Save()
        $receipt=@{Slot=$bridge.Slot;Before=$before;After=Hash187 "$temp\after.lnk"}
        [IO.File]::WriteAllText("$temp\receipt.json",($receipt|ConvertTo-Json -Compress))
        [IO.Directory]::Move($temp,$folder)
    }
    Assert-Local187 "$folder\receipt.json"
    $row=[IO.File]::ReadAllText("$folder\receipt.json")|ConvertFrom-Json -AsHashtable
    if($bridge.State -notin 'Standard','Console' -or $bridge.Slot -cne $row.Slot -or (!$Undo -and !$bridge.Trusted) -or
        (Hash187 "$folder\before.lnk") -ine $row.Before -or (Hash187 "$folder\after.lnk") -ine $row.After -or
        (Read-Bridge187 "$folder\before.lnk" $bridge.Target) -ne 'Standard' -or
        (Read-Bridge187 "$folder\after.lnk" $bridge.Target) -ne 'Console'){
        throw 'No se puede verificar el acceso de mando. Se conservaron los accesos.'
    }
    $current=Hash187 $bridge.Path
    if($current -notin $row.Before,$row.After){throw 'El acceso de mando fue modificado.'}
    $desired=if($Undo){$row.Before}else{$row.After}
    if($current -ne $desired){
        return @{File=$bridge.Path;From=$current;To=$desired;Source=$(if($Undo){"$folder\before.lnk"}else{"$folder\after.lnk"})}
    }
}
function New-Links187([string[]]$Keys){
    $stage="$base\LumaShortcuts187-"+[guid]::NewGuid().ToString('N')
    [void](New-Item -ItemType Directory -Path $stage)
    $guide=@'
LUMA   /   Biblioteca nativa

Jugar con Luma Deck abre la biblioteca. X permite jugar o instalar.
A muestra la ficha. LB y RB cambian de colección. Y abre la búsqueda.
Elige Ver todos para recorrer la cuadrícula. B vuelve al nivel anterior.

Configurar Luma Deck abre Luma Hub. En Mando, entra en Jugadores y elige
Prueba en pareja para revisar dos conexiones sin cambiar sus perfiles.

Con un juego abierto, usa Casa para abrir los ajustes rápidos y LB para
el menú de la izquierda. Guarda la partida antes de solicitar el cierre.
'@
    [IO.File]::WriteAllText("$stage\Guia.txt",$guide,[Text.UTF8Encoding]::new($true))
    $manifest=[ordered]@{Version=187;Menu=$menu;Guide=Hash187 "$stage\Guia.txt";Items=@{}}
    foreach($key in $Keys){
        $source="$menu\$($links[$key])"
        $before=Hash187 $source
        if((Read-Menu187 $source $key) -ne 'Legacy'){throw 'El acceso anterior cambió.'}
        [IO.File]::Copy($source,"$stage\$key.before.lnk")
        if((Hash187 "$stage\$key.before.lnk") -ne $before){throw 'No se pudo respaldar el acceso.'}
        $dest="$stage\$key.lnk"
        $s=$shell.CreateShortcut($dest)
        $s.TargetPath=if($key -eq 'Guide'){$notepad}else{$exe}
        $s.Arguments=switch($key){Play{'--biblioteca-luma'} Guide{'"'+$txn+'\Guia.txt"'} default{''}}
        $s.WorkingDirectory=$app
        if(Test-Path -LiteralPath "$app\Luma-120.ico"){$s.IconLocation="$app\Luma-120.ico,0"}
        $s.Save()
        if((Read-Menu187 $dest $key) -ne 'Native'){throw 'Acceso nativo no válido.'}
        $manifest.Items[$key]=@{Before=$before;After=Hash187 $dest}
    }
    [IO.File]::WriteAllText("$stage\menu.json",($manifest|ConvertTo-Json -Compress -Depth 6))
    [IO.Directory]::Move($stage,$txn)
}
function Sync-Links187([bool]$Undo){
    Assert-Local187 "$txn\menu.json"
    $record=[IO.File]::ReadAllText("$txn\menu.json")|ConvertFrom-Json -AsHashtable
    if($record.Version -ne 187 -or $record.Menu -ine $menu -or $record.Items.Count -notin 0,1,2,3){throw 'Respaldo de otra instalación.'}
    if(!$Undo -and $record.Guide -ine (Hash187 "$txn\Guia.txt")){throw 'La guía ha cambiado.'}
    $ops=@()
    foreach($key in $record.Items.Keys){
        if($key -cnotin $links.Keys){throw 'Destino no permitido.'}
        $f=$record.Items[$key]
        $dest="$menu\$($links[$key])"
        $original="$txn\$key.before.lnk"
        $native="$txn\$key.lnk"
        if((Hash187 $original) -ine $f.Before -or (Hash187 $native) -ine $f.After -or
            (Read-Menu187 $original $key) -ne 'Legacy' -or
            (Read-Menu187 $native $key) -ne 'Native'){throw 'El respaldo no coincide.'}
        $actual=Hash187 $dest
        if($actual -notin $f.Before,$f.After){throw 'El usuario cambió un acceso. Se conservó.'}
        $wanted=if($Undo){$f.Before}else{$f.After}
        if($actual -ne $wanted){
            $ops+=@{File=$dest;From=$actual;To=$wanted;Source=$(if($Undo){$original}else{$native})}
        }
    }
    $menuChanges=$ops.Count
    $move=Get-BridgeChange187 $Undo
    if($move){$ops+=$move}
    foreach($op in $ops){
        $tmp="$txn\"+[guid]::NewGuid().ToString('N')
        [IO.File]::Copy($op.Source,$tmp)
        if((Hash187 $tmp) -ine $op.To -or (Hash187 $op.File) -ine $op.From){throw 'Cambió el acceso durante la migración.'}
        [IO.File]::Replace($tmp,$op.File,"$tmp.retained")
        if((Hash187 "$tmp.retained") -ine $op.From){
            # Preserve a user's edit racing the swap, including both files
            # if another edit has already arrived at the destination.
            if((Hash187 $op.File) -ieq $op.To){[IO.File]::Replace("$tmp.retained",$op.File,"$tmp.interrupted")}
            throw 'El acceso cambió al sustituirlo. Se conservaron las versiones.'
        }
        if((Hash187 $op.File) -ine $op.To){throw 'No se comprobó el acceso.'}
    }
    return @{Menu=$menuChanges;Bridge=[bool]$move}
}

Assert-Local187 $base -Folder
if($lab){
    Assert-Local187 "$base\owner.txt"
    if([IO.File]::ReadAllText("$base\owner.txt") -cne $Trial){throw 'Ensayo no reconocido.'}
}
$pin="$pins\Playnite - Consola.lnk"
$pinned=$false
if(Test-Path -LiteralPath $pin){
    Assert-Local187 $pin
    $pinned=$shell.CreateShortcut($pin).TargetPath -ieq "$base\Playnite\Playnite.FullscreenApp.exe"
}
# A missing or corrupted upgrade receipt must not prevent rollback of the
# independent menu transaction. It can never authorize an Apply operation.
try{$verified=Test-Cutover187}catch{$verified=$false}
try{$bridge=Get-Bridge187}catch{$bridge=@{State='Invalid';Trusted=$false}}
if(Test-Path -LiteralPath $menu){
    Assert-Local187 $menu -Folder
    if($menu.Substring(0,3) -ine $base.Substring(0,3)){throw 'El menú está en otro volumen.'}
}
$legacy=@();$native=@();$custom=@()
foreach($key in $links.Keys){
    $item="$menu\$($links[$key])"
    if(!(Test-Path -LiteralPath $item)){continue}
    switch(Read-Menu187 $item $key){Legacy{$legacy+=$key} Native{$native+=$key} default{$custom+=$key}}
}
$changed=0;$bridgeChanged=$false
if($Action -ne 'Check'){
    if($Action -eq 'Apply' -and !$verified){throw 'Primero verifica Cutover181 y su único acceso de inicio.'}
    $eligible=$ConsoleMode -and $bridge.Trusted -and $bridge.State -eq 'Standard'
    if(!(Test-Path -LiteralPath $txn) -and $Action -eq 'Apply' -and ($legacy.Count -or $eligible)){New-Links187 $legacy}
    if(Test-Path -LiteralPath $txn){
        Assert-Local187 $txn -Folder
        $lock="$txn\transaction.lock"
        if(Test-Path -LiteralPath $lock){Assert-Local187 $lock}
        $held=[IO.File]::Open($lock,'OpenOrCreate','ReadWrite','None')
        try{
            $result=Sync-Links187 ($Action -eq 'Restore')
            $changed=$result.Menu;$bridgeChanged=$result.Bridge
        }finally{$held.Dispose()}
    }
}
$delta=if($Action -eq 'Restore'){-$changed}else{$changed}
[pscustomobject]@{Action=$Action;VerifiedStartup=$verified;LegacyBefore=$legacy.Count;NativeBefore=$native.Count;
    LegacyAfter=($legacy.Count-$delta);NativeAfter=($native.Count+$delta);CustomPreserved=$custom.Count;
    Changed=$changed;LegacyTaskbarLink=$pinned;TrayPresent=(Test-Path -LiteralPath $tray);
    BridgeBefore=$bridge.State;BridgeTrusted=$bridge.Trusted;BridgeChanged=$bridgeChanged;
    BridgeAfter=$(if(!$bridgeChanged){$bridge.State}elseif($Action -eq 'Restore'){'Standard'}else{'Console'})}
