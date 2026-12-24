[CmdletBinding()]
param([ValidateSet('Configure','Before','After','SelectRoot','Verify','Support','Inspect125','Restore125')][string]$Action='Configure',[string]$Id,[string]$Folder,
    [string]$Expected,[string]$Version)
$ErrorActionPreference='Stop'
if($Action -eq 'Configure' -and !(Get-Variable LumaPage116 -ValueOnly -ErrorAction SilentlyContinue)){
    $route=Join-Path $PSScriptRoot 'Route116.ps1'
    if((Test-Path -LiteralPath $route) -and (& $route '--partidas' $Id)){return}
}
. "$PSScriptRoot\SaveVolume110.ps1"
$configuration=Join-Path $PSScriptRoot 'saves.json'
function Get-GameKey110([string]$Platform,[string]$StoreId,[string]$Title){
    $slug=($Platform+'|'+$(if($StoreId){$StoreId}else{$Title})).Trim().ToLowerInvariant()
    $sha=[Security.Cryptography.SHA256]::Create()
    try{return [BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($slug))).Replace('-','').Substring(0,32)}finally{$sha.Dispose()}
}
function Get-GameTree110([string]$Dir){
    Assert-LumaFolder110 $Dir
    $base=[IO.DirectoryInfo]::new($Dir)
    if(!$base.Parent -or !$base.Parent.Parent){throw 'Elige la subcarpeta exclusiva de este juego.'}
    $files=[Collections.Generic.List[string]]::new()
    $bytes=0L
    $modified=0L
    if($base.Exists){
        $stack=[Collections.Generic.Stack[IO.DirectoryInfo]]::new()
        $stack.Push($base)
        while($stack.Count){
            foreach($item in $stack.Pop().GetFileSystemInfos()){
                if($item.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'No se sincronizan enlaces.'}
                if($item -is [IO.DirectoryInfo]){$stack.Push($item);continue}
                if($item.Extension -match '^\.(exe|dll|lnk|url|bat|cmd|msi|ps1|com|hta|vbs|scr|js|reg|sys|pif|cpl|jar|wsf)$'){throw 'La carpeta contiene programas o accesos. Elige solo las partidas.'}
                $files.Add($item.FullName.Substring($base.FullName.TrimEnd('\').Length+1))
                $bytes+=$item.Length
                $modified=[Math]::Max($modified,$item.LastWriteTimeUtc.Ticks)
                if($bytes -gt 2GB -or $files.Count -gt 5000){throw 'Elige una carpeta de partidas de hasta 2 GB y 5 000 archivos.'}
            }
        }
    }
    $files.Sort([StringComparer]::Ordinal)
    $lines=foreach($name in $files){$f=[IO.Path]::Combine($base.FullName,$name);$name+'|'+(Get-FileHash -LiteralPath $f -Algorithm SHA256).Hash}
    $digest=if($files.Count){Get-GameKey110 'v1' ($lines -join '|') ''}else{''}
    return [pscustomobject]@{dir=$base.FullName;hash=$digest;files=$files;bytes=$bytes;modified=$modified}
}
function Copy-VerifiedTree110($Data,[string]$Dest){
    if(!$Data.hash -or [IO.Directory]::Exists($Dest)){throw 'La carpeta de destino debe ser nueva.'}
    Assert-LumaFolder110 $Dest
    $drive=[IO.DriveInfo]::new([IO.Path]::GetPathRoot($Dest))
    if($drive.AvailableFreeSpace -lt ($Data.bytes+8MB)){throw 'Espacio insuficiente en la unidad de partidas.'}
    foreach($file in $Data.files){
        $to=[IO.Path]::Combine($Dest,$file)
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($to))
        [IO.File]::Copy([IO.Path]::Combine($Data.dir,$file),$to,$false)
    }
    if((Get-GameTree110 $Dest).hash -ne $Data.hash){throw 'Partidas incompletas. Se conserva la versión anterior.'}
}
function Publish-Tree125($Tree,[string]$Repository){
    if(!$Tree.hash){throw 'La versión elegida está vacía.'}
    $dest=Join-Path $Repository $Tree.hash
    if(![IO.Directory]::Exists($dest)){
        $tmp=Join-Path $Repository ('stage-'+[guid]::NewGuid().ToString('N'))
        Copy-VerifiedTree110 $Tree $tmp
        [IO.Directory]::Move($tmp,$dest)
    }
    if((Get-GameTree110 $dest).hash -ne $Tree.hash){throw 'Versión incompleta. Se mantienen ambas partidas.'}
}
function Test-Playing125 {
    try{
        $map=[IO.MemoryMappedFiles.MemoryMappedFile]::OpenExisting('Local\Luma.Games115',[IO.MemoryMappedFiles.MemoryMappedFileRights]::Read)
        try{return $true}finally{$map.Dispose()}
    }catch [IO.FileNotFoundException]{return $false}
}
function Invoke-Versions125($Conf,$Data,$Game,$Here,$Repository,$Remote,$Stage,$Ticket,$Selected,$ActiveRoot,$Original){
    # The caller holds both the cross-process mutex and the USB writer lock.
    $current=[string]$Remote.hash
    $stamp=Get-GameKey110 'preview125' (($Game.id,$Game.key,$Game.dir,$Data.volume,$Game.last,$Game.session,$Here.hash,$current) -join '|') ''
    if($Stage -eq 'Inspect125'){
        $list=[Collections.Generic.List[object]]::new()
        if($Here.hash){$list.Add(@{kind='local';hash=$Here.hash;bytes=$Here.bytes;ticks=$Here.modified;count=$Here.files.Count})}
        if($current){$list.Add(@{kind='vault';hash=$current;bytes=$Remote.bytes;ticks=$Remote.modified;count=$Remote.files.Count})}
        # History is paged in the PC app. Old copies are verified on selection
        # rather than hashing every version when the user opens the page.
        $older=[IO.DirectoryInfo]::new($Repository).EnumerateDirectories() | Where-Object {
            $_.Name -match '\A[0-9a-f]{32}\z' -and $_.Name -ne $current -and $_.Name -ne $Here.hash -and !($_.Attributes -band [IO.FileAttributes]::ReparsePoint)
        } | Sort-Object LastWriteTimeUtc -Descending
        foreach($copy in $older){$list.Add(@{kind='archive';hash=$copy.Name;bytes=-1;ticks=$copy.LastWriteTimeUtc.Ticks;count=0})}
        return [pscustomobject]@{
            token=$stamp;versions=$list.ToArray();running=!!($Game.session -or (Test-Playing125))
            identical=!!($current -and $current -eq $Here.hash)
            conflict=!!($current -and $Here.hash -and $current -ne $Here.hash -and $current -ne $Game.last -and $Here.hash -ne $Game.last)
        }
    }
    if($Game.session -or (Test-Playing125)){throw 'Espera a que termine la sesión de juego antes de restaurar.'}
    if($stamp -ne $Ticket -or $Selected -notmatch '\A[0-9a-f]{32}\z'){throw 'Las partidas cambiaron. Vuelve a comparar las versiones.'}
    # Snapshot the local copy before changing either side. The old remote
    # already has a verified immutable directory that remains available.
    if($Here.hash){Publish-Tree125 $Here $Repository}
    $target=Get-GameTree110 (Join-Path $Repository $Selected)
    if($target.hash -ne $Selected){throw 'La copia elegida está dañada o ya no existe. Las partidas actuales se conservan.'}
    $index=Join-Path $Repository 'current.json'
    $local=$Here.dir
    $tag=[guid]::NewGuid().ToString('N')
    $new="$local.luma-import-$tag"
    $back="$local.luma-backup-$tag"
    $replaceLocal=$Here.hash -ne $Selected
    if($replaceLocal){Copy-VerifiedTree110 $target $new}
    $pointer=if([IO.File]::Exists($index)){[IO.File]::ReadAllText($index)|ConvertFrom-Json}
    if($current -ne [string]$pointer.hash -or (Get-GameTree110 $local).hash -ne $Here.hash -or
       [IO.File]::ReadAllText($Conf) -cne $Original -or (Get-LumaSaveRoot110 $Conf) -ne $ActiveRoot -or (Test-Playing125)){
        throw 'La sesión, la unidad o el contenido cambiaron. Vuelve a comparar las versiones.'
    }
    $swapped=$false
    $written=$false
    try{
        if($replaceLocal){
            if([IO.Directory]::Exists($local)){[IO.Directory]::Move($local,$back)}
            [IO.Directory]::Move($new,$local)
            $swapped=$true
        }
        if($current -ne $Selected){
            Save-LumaJson110 $index @{hash=$Selected;updated=[datetime]::UtcNow.ToString('o')}
            $written=$true
        }
        $Game.last=$Selected
        Save-LumaJson110 $Conf $Data
    }catch{
        if($swapped){[IO.Directory]::Move($local,"$local.luma-interrupted-$tag")}
        if([IO.Directory]::Exists($back)){[IO.Directory]::Move($back,$local)}
        if($written){
            if($current){Save-LumaJson110 $index $pointer}
            else{[IO.File]::Move($index,"$index.interrupted-$tag")}
        }
        throw
    }
    return [pscustomobject]@{restored=$true}
}
function Invoke-GameSaves110([string]$Conf,[string]$GameId,[string]$Stage,[string]$Ticket,[string]$Selected){
    if(![IO.File]::Exists($Conf)){return}
    $original=[IO.File]::ReadAllText($Conf)
    $data=$original|ConvertFrom-Json
    $games=@($data.games|Where-Object {$_.id -eq $GameId})
    if(!$games.Count){return}
    $game=$games[0]
    if($games.Count -ne 1 -or $game.key -notmatch '\A[0-9a-f]{32}\z'){throw 'Configuración duplicada o no válida.'}
    $root=Get-LumaSaveRoot110 $Conf
    if(!$root){throw 'Falta una unidad de partidas.'}
    $local=[IO.Path]::GetFullPath($game.dir).TrimEnd('\')
    if(($local+'\').StartsWith($root+'\',[StringComparison]::OrdinalIgnoreCase) -or ($root+'\').StartsWith($local+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Separa la carpeta local y la memoria de partidas.'}
    $dir=Join-Path $root ('PC\'+$game.key)
    Assert-LumaFolder110 $dir
    [void][IO.Directory]::CreateDirectory($dir)
    foreach($leaf in 'write.lock','current.json'){
        $meta=[IO.FileInfo]::new((Join-Path $dir $leaf))
        if($meta.Exists -and (($meta.Attributes -band [IO.FileAttributes]::ReparsePoint) -or $meta.Length -gt 4096)){throw 'Metadatos de partida no válidos.'}
    }
    $lock=[IO.File]::Open((Join-Path $dir 'write.lock'),'OpenOrCreate','ReadWrite','None')
    try{
        $index=Join-Path $dir 'current.json'
        $remote=$null
        if([IO.File]::Exists($index)){
            $pointer=[IO.File]::ReadAllText($index)|ConvertFrom-Json
            if($pointer.hash -notmatch '^[a-f0-9]{32}$'){throw 'Índice no válido.'}
            $remote=Get-GameTree110 (Join-Path $dir $pointer.hash)
            if($remote.hash -ne $pointer.hash){throw 'La copia de la memoria está dañada o incompleta.'}
        }
        $here=Get-GameTree110 $local
        $now=[string]$remote.hash
        if($Stage -in 'Inspect125','Restore125'){
            return Invoke-Versions125 $Conf $data $game $here $dir $remote $Stage $Ticket $Selected $root $original
        }
        if($Stage -eq 'Before'){
            if($now -ne $here.hash -and $now){
                if($game.last -ne $now -and $here.hash -and $game.last -ne $here.hash){throw 'Hay dos partidas distintas. Se conservaron ambas. Abre Luma → Almacenamiento → Partidas para elegir una.'}
                if(!$here.hash -or $game.last -ne $now){
                    $tag=[guid]::NewGuid().ToString('N')
                    $new="$local.luma-import-$tag"
                    Copy-VerifiedTree110 $remote $new
                    if((Get-GameTree110 $local).hash -ne $here.hash){throw 'Se modificó la partida durante la copia.'}
                    $back="$local.luma-backup-$tag"
                    if([IO.Directory]::Exists($local)){[IO.Directory]::Move($local,$back)}
                    try{[IO.Directory]::Move($new,$local)}catch{if([IO.Directory]::Exists($back)){[IO.Directory]::Move($back,$local)};throw}
                }
            }
            $game.session='started-'+$now
            $game.last=$now
        }else{
            if($game.session -ne ('started-'+$now)){throw 'La memoria cambió durante la sesión. Se mantienen ambas partidas.'}
            if($here.hash -and $here.hash -ne $now){
                Publish-Tree125 $here $dir
                Save-LumaJson110 $index @{hash=$here.hash;updated=[datetime]::UtcNow.ToString('o')}
                $game.last=$here.hash
            }
            $game.session=''
        }
        Save-LumaJson110 $Conf $data
    }finally{$lock.Dispose()}
}
# The native host passes only validated identities and display text, including
# an explicit empty array on a PC without Epic or GOG. Never fall through to
# the old catalog when the native shelf is empty or malformed.
function Get-NativeSaveRows161([object[]]$Items){
    $ids=@{};$keys=@{}
    foreach($item in $Items){
        $id=[guid]::ParseExact([string]$item.id,'D')
        $native=[guid]::ParseExact([string]$item.nativeId,'D')
        $key=[string]$item.key
        if($id -eq [guid]::Empty -or $native -eq [guid]::Empty -or $key -notmatch '\A[a-f0-9]{32}\z' -or
           $item.source -cnotin 'Epic','GOG' -or [string]::IsNullOrWhiteSpace($item.name) -or
           $ids.ContainsKey($id) -or $ids.ContainsKey($native) -or $keys.ContainsKey($key)){
            throw 'Revisa la identidad de los juegos vinculados.'
        }
        $ids[$id]=$true;$ids[$native]=$true;$keys[$key]=$true
        $item
    }
}
function Get-NativeSaveLink161($Data,$Item){
    $records=@($Data.games|Where-Object {$_.key -eq $Item.key -or $_.id -eq $Item.id -or $_.id -eq $Item.nativeId})
    if(!$records.Count){return}
    $row=$records[0]
    if($records.Count -ne 1 -or $row.key -ne $Item.key -or $row.id -notin $Item.id,$Item.nativeId){
        throw 'El vínculo de la partida cambió. Vuelve a abrir Partidas.'
    }
    return $row
}
function Show-SavePanel110 {
    Add-Type -AssemblyName System.Windows.Forms,System.Drawing
    [Windows.Forms.Application]::EnableVisualStyles()
    . "$PSScriptRoot\Panel110.ps1"
    $embedded=!!(Get-Variable LumaPage116 -ValueOnly -ErrorAction SilentlyContinue)
    $form=[Luma.Modules.Page117]::new($false,$embedded)
    function Pick-SaveFolder110($title){
        $pick=[Windows.Forms.FolderBrowserDialog]::new();$pick.Description=$title
        try{if($pick.ShowDialog($form) -eq 'OK'){return $pick.SelectedPath}}finally{$pick.Dispose()}
    }
    $rootLabel=$form.Field('vault','Ruta de destino',195,121,425)
    $select=$form.Key('folder','Elegir carpeta',0xe8d5,650,109,198,$true)
    $list=$form.Choice
    $local=$form.Field('local','Partidas locales del juego',72,348,767)
    $choose=$form.Key('link','Vincular carpeta de este juego',0xe71b,32,398,310,$true)
    $unlink=$form.Key('unlink','Desvincular',0xe738,355,398,193,$false)
    $close=$form.Key('done','Listo',0xe73e,698,490,176,$false)
    $select.TabIndex=0;$rootLabel.TabIndex=1;$list.TabIndex=2;$local.TabIndex=3
    $choose.TabIndex=4;$unlink.TabIndex=5;$close.TabIndex=6
    $close.Add_Click({$form.Close()})
    $entries=@()
    $problem=$false
    $nativeMode=$embedded -and !!(Get-Variable -Name LumaNativeGames161 -ErrorAction SilentlyContinue)
    if($nativeMode){
        try{$entries=@(Get-NativeSaveRows161 $LumaNativeGames161|Sort-Object name,source)}
        catch{$problem=$true}
    }else{
        $lib=Join-Path (Split-Path $PSScriptRoot -Parent) 'Console\library.json'
        if([IO.File]::Exists($lib)){
            try{$entries=@(([IO.File]::ReadAllText($lib)|ConvertFrom-Json).games|Where-Object {$_.source -match 'Epic|GOG' -and $_.installed -and $_.id -match '^[A-Fa-f0-9-]{32,36}$'}|Sort-Object name)}
            catch{$problem=$true}
        }
    }
    foreach($item in $entries){[void]$list.Items.Add("$($item.name)   ·   $($item.source)")}
    if(!$entries.Count){
        if($nativeMode){
            [void]$list.Items.Add($(if($problem){'Revisa los vínculos y actualiza la biblioteca de Luma.'}else{'No hay juegos instalados de Epic o GOG.'}))
        }else{
            [void]$list.Items.Add($(if($problem){'No se pudo leer la biblioteca. Actualízala en Playnite.'}else{'Abre Playnite para importar los juegos instalados de Epic y GOG.'}))
        }
        $list.Enabled=$false
    }
    $refresh={
        $choose.Enabled=$unlink.Enabled=$form.Linked=$form.Available=$false
        $form.StateText='Sin carpeta de destino'
        $form.Details='Sin vincular'
        $rootLabel.Text='Elige una carpeta local o una memoria USB'
        $local.Text='Elige primero la carpeta de destino.'
        $form.Message('Espera a que termine la copia antes de desconectar la memoria.')
        try{
            $vault=Get-LumaSaveRoot110 $configuration
            if(!$vault){return}
            $form.Available=$true;$form.StateText='Unidad conectada'
            $rootLabel.Text=$vault
            $select.Text='Cambiar carpeta';$select.AccessibleName=$select.Text
            if(!$entries.Count){
                $local.Text='Cuando tengas un juego disponible, podrás vincular su carpeta.'
                $form.Details='Sin juegos instalados'
                return
            }
            $item=$entries[$list.SelectedIndex]
            $settings=[IO.File]::ReadAllText($configuration)|ConvertFrom-Json
            if($nativeMode){$record=Get-NativeSaveLink161 $settings $item}
            else{$record=$settings.games|Where-Object id -eq $item.id}
            $form.Linked=!!$record
            $local.Text=if($record){$record.dir}else{'Elige la carpeta local donde este juego guarda sus partidas.'}
            $choose.Text=if($record){'Cambiar carpeta del juego'}else{'Vincular carpeta de este juego'}
            $choose.AccessibleName=$choose.Text
            $choose.Enabled=$true;$unlink.Enabled=!!$record
            $form.Details=if($record){'Carpeta vinculada'}else{'Sin vincular'}
            $form.Message($(if($record){'Al desvincular se conservan las copias anteriores.'}else{'Vincula únicamente las partidas de un juego cerrado y sin guardado en nube.'}))
        }catch{
            $form.Available=$false;$form.StateText='Revisa la unidad'
            $rootLabel.Text=$_.Exception.Message
            $local.Text='Conecta la memoria configurada o cambia la carpeta de destino.'
            $form.Message('Revisa la unidad antes de jugar. Las partidas locales se conservan.')
        }finally{$form.Invalidate()}
    }
    $save={
        param([bool]$add)
        try{
            $item=$entries[$list.SelectedIndex]
            $original=[IO.File]::ReadAllText($configuration)
            $data=$original|ConvertFrom-Json
            $gameId=$item.id
            if($nativeMode){
                $record=Get-NativeSaveLink161 $data $item
                if($record.session -or (Test-Playing125)){throw 'Espera a que termine la sesión de juego antes de cambiar el vínculo.'}
                $gameId=if($record){$record.id}else{$item.nativeId}
            }
            $games=@($data.games|Where-Object id -ne $gameId)
            if($add){
                $dir=Pick-SaveFolder110 'Carpeta de partidas local del juego seleccionado'
                if(!$dir){return}
                $null=Get-GameTree110 $dir
                if([Windows.Forms.MessageBox]::Show($form,'¿Confirmas que el juego está cerrado, no usa nube y solo guardarás archivos de partidas? Las diferencias entre dos copias detendrán el inicio.','Luma','YesNo') -ne 'Yes'){return}
                $vendor=if($item.source -match 'Epic'){'Epic'}else{'GOG'}
                $gameKey=if($nativeMode){$item.key}else{Get-GameKey110 $vendor $item.storeId $item.name}
                $games+=@{id=$gameId;key=$gameKey;dir=$dir;last='';session=''}
            }
            $data.games=$games
            if($nativeMode){
                $mutex=[Threading.Mutex]::new($false,'Local\Luma.Saves110')
                try{
                    if(!$mutex.WaitOne(0)){throw 'Hay una sincronización en curso.'}
                    try{
                        if([IO.File]::ReadAllText($configuration) -cne $original -or (Test-Playing125)){
                            throw 'Las partidas cambiaron. Actualiza la lista antes de continuar.'
                        }
                        [void](Get-LumaSaveRoot110 $configuration)
                        Save-LumaJson110 $configuration $data
                    }finally{$mutex.ReleaseMutex()}
                }finally{$mutex.Dispose()}
            }else{Save-LumaJson110 $configuration $data}
            & $refresh
        }catch{[void][Windows.Forms.MessageBox]::Show($form,$_.Exception.Message,'Partidas')}
    }
    $select.Add_Click({
        try{
            $dir=Pick-SaveFolder110 'Elige una carpeta para las partidas de Luma'
            if($dir){Set-LumaSaveRoot110 $configuration $dir;& $refresh}
        }catch{[void][Windows.Forms.MessageBox]::Show($form,$_.Exception.Message,'Partidas')}
    })
    $list.Add_SelectedIndexChanged($refresh);$index=0
    for($i=0;$i -lt $entries.Count;$i++){
        if($entries[$i].id -eq $Id -or ($nativeMode -and $entries[$i].nativeId -eq $Id)){$index=$i;break}
    }
    $list.SelectedIndex=$index
    $choose.Add_Click({& $save $true});$unlink.Add_Click({& $save $false})
    try{if(Get-Variable -Name LumaPage116 -ValueOnly -ErrorAction SilentlyContinue){$LumaPage116.Invoke($form)}else{[void]$form.ShowDialog()}}finally{$form.Dispose()}
}
if($Action -eq 'Support'){return}
try{
    if($Action -eq 'Configure'){Show-SavePanel110;exit 0}
    if($Action -eq 'SelectRoot'){Set-LumaSaveRoot110 $configuration $Folder;exit 0}
    if($Action -eq 'Verify'){[void](Get-LumaSaveRoot110 $configuration);exit 0}
    if($Id -notmatch '^[0-9a-fA-F-]{32,36}$'){throw 'Juego no válido.'}
    $mutex=[Threading.Mutex]::new($false,'Local\Luma.Saves110')
    try{
        if(!$mutex.WaitOne(30000)){throw 'Hay otra sincronización en curso.'}
        try{
            if($Action -in 'Inspect125','Restore125'){
                [Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)
                $result=Invoke-GameSaves110 $configuration $Id $Action $Expected $Version
                if(!$result){throw 'El juego ya no está vinculado. Actualiza las partidas.'}
                [Console]::WriteLine((ConvertTo-Json -InputObject $result -Compress -Depth 5))
            }else{Invoke-GameSaves110 $configuration $Id $Action}
        }finally{$mutex.ReleaseMutex()}
    }finally{$mutex.Dispose()}
    exit 0
}catch{
    [Console]::Error.WriteLine($_.Exception.Message)
    if($Action -eq 'After'){
        Add-Type -AssemblyName System.Windows.Forms
        [void][Windows.Forms.MessageBox]::Show('No se pudo guardar en la memoria. Se conserva la partida local. '+$_.Exception.Message,'Luma · Partidas')
    }
    exit 1
}
