[CmdletBinding()]
param([ValidateSet('Configure','Before','After','SelectRoot','Verify','Support')][string]$Action='Configure',[string]$Id,[string]$Folder)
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
                if($bytes -gt 2GB -or $files.Count -gt 5000){throw 'Elige una carpeta de partidas de hasta 2 GB y 5 000 archivos.'}
            }
        }
    }
    $files.Sort([StringComparer]::Ordinal)
    $lines=foreach($name in $files){$f=[IO.Path]::Combine($base.FullName,$name);$name+'|'+(Get-FileHash -LiteralPath $f -Algorithm SHA256).Hash}
    $digest=if($files.Count){Get-GameKey110 'v1' ($lines -join '|') ''}else{''}
    return [pscustomobject]@{dir=$base.FullName;hash=$digest;files=$files;bytes=$bytes}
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
function Invoke-GameSaves110([string]$Conf,[string]$GameId,[string]$Stage){
    if(![IO.File]::Exists($Conf)){return}
    $data=[IO.File]::ReadAllText($Conf)|ConvertFrom-Json
    $games=@($data.games|Where-Object {$_.id -eq $GameId})
    if(!$games.Count){return}
    $game=$games[0]
    if($games.Count -ne 1 -or $game.key -notmatch '^[0-9a-f]{32}$'){throw 'Configuración duplicada o no válida.'}
    $root=Get-LumaSaveRoot110 $Conf
    if(!$root){throw 'Falta una unidad de partidas.'}
    $local=[IO.Path]::GetFullPath($game.dir).TrimEnd('\')
    if(($local+'\').StartsWith($root+'\',[StringComparison]::OrdinalIgnoreCase) -or ($root+'\').StartsWith($local+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Separa la carpeta local y la memoria de partidas.'}
    $dir=Join-Path $root ('PC\'+$game.key)
    Assert-LumaFolder110 $dir
    [void][IO.Directory]::CreateDirectory($dir)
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
        if($Stage -eq 'Before'){
            if($now -ne $here.hash -and $now){
                if($game.last -ne $now -and $here.hash -and $game.last -ne $here.hash){throw 'Conflicto entre dos partidas. Ambas se conservaron. Revisa las dos carpetas antes de continuar.'}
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
                $dest=Join-Path $dir $here.hash
                if(![IO.Directory]::Exists($dest)){
                    $tmp=Join-Path $dir ('stage-'+[guid]::NewGuid().ToString('N'))
                    Copy-VerifiedTree110 $here $tmp
                    [IO.Directory]::Move($tmp,$dest)
                }
                if((Get-GameTree110 $dest).hash -ne $here.hash){throw 'Versión incompleta.'}
                Save-LumaJson110 $index @{hash=$here.hash;updated=[datetime]::UtcNow.ToString('o')}
                $game.last=$here.hash
            }
            $game.session=''
        }
        Save-LumaJson110 $Conf $data
    }finally{$lock.Dispose()}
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
    $lib=Join-Path (Split-Path $PSScriptRoot -Parent) 'Console\library.json'
    $entries=@()
    $problem=$false
    if([IO.File]::Exists($lib)){
        try{$entries=@(([IO.File]::ReadAllText($lib)|ConvertFrom-Json).games|Where-Object {$_.source -match 'Epic|GOG' -and $_.installed -and $_.id -match '^[A-Fa-f0-9-]{32,36}$'}|Sort-Object name)}
        catch{$problem=$true}
    }
    foreach($item in $entries){[void]$list.Items.Add("$($item.name)   ·   $($item.source)")}
    if(!$entries.Count){
        [void]$list.Items.Add($(if($problem){'No se pudo leer la biblioteca. Actualízala en Playnite.'}else{'Abre Playnite para importar los juegos instalados de Epic y GOG.'}))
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
            $record=([IO.File]::ReadAllText($configuration)|ConvertFrom-Json).games|Where-Object id -eq $item.id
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
            $data=[IO.File]::ReadAllText($configuration)|ConvertFrom-Json
            $games=@($data.games|Where-Object id -ne $item.id)
            if($add){
                $dir=Pick-SaveFolder110 'Carpeta de partidas local del juego seleccionado'
                if(!$dir){return}
                $null=Get-GameTree110 $dir
                if([Windows.Forms.MessageBox]::Show($form,'¿Confirmas que el juego está cerrado, no usa nube y solo guardarás archivos de partidas? Las diferencias entre dos copias detendrán el inicio.','Luma','YesNo') -ne 'Yes'){return}
                $vendor=if($item.source -match 'Epic'){'Epic'}else{'GOG'}
                $games+=@{id=$item.id;key=(Get-GameKey110 $vendor $item.storeId $item.name);dir=$dir;last='';session=''}
            }
            $data.games=$games
            Save-LumaJson110 $configuration $data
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
    for($i=0;$i -lt $entries.Count;$i++){if($entries[$i].id -eq $Id){$index=$i;break}}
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
        try{Invoke-GameSaves110 $configuration $Id $Action}finally{$mutex.ReleaseMutex()}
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
