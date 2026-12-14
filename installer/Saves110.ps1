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
    $form=[Windows.Forms.Form]@{Text='Luma    /    Partidas';StartPosition='CenterScreen';ClientSize=[Drawing.Size]::new(688,530);Font=[Drawing.Font]::new('Segoe UI',10);BackColor='#111421';ForeColor='#F2F4FF';FormBorderStyle='FixedDialog';MaximizeBox=$false;AutoScaleMode='Dpi'}
    function Add-SaveItem110($type,$x,$y,$w,$h,$text){
        $item=New-Object "System.Windows.Forms.$type"
        $item.SetBounds($x,$y,$w,$h);$item.Text=$text;$item.ForeColor='#F4F4FF'
        if($type -eq 'Button'){$item.FlatStyle='Flat';$item.FlatAppearance.BorderSize=0;$item.BackColor='#473BA5';$item.Cursor='Hand'}
        elseif($type -eq 'ComboBox'){$item.DropDownStyle='DropDownList';$item.BackColor='#24283C';$item.FlatStyle='Flat'}
        $form.Controls.Add($item);return $item
    }
    function Pick-SaveFolder110($title){
        $pick=[Windows.Forms.FolderBrowserDialog]::new();$pick.Description=$title
        try{if($pick.ShowDialog($form) -eq 'OK'){return $pick.SelectedPath}}finally{$pick.Dispose()}
    }
    $h=Add-SaveItem110 Label 28 20 630 45 'Partidas portátiles'
    $h.Font=[Drawing.Font]::new('Segoe UI Semibold',21)
    $desc=Add-SaveItem110 Label 31 72 620 44 'Elige una carpeta común o una memoria. Usa la misma carpeta en los dos equipos. Conecta la unidad antes de jugar y espera a que termine la copia.'
    $rootLabel=Add-SaveItem110 Label 31 124 425 48 'Unidad sin configurar';$rootLabel.ForeColor='#84F2D2';$rootLabel.AutoEllipsis=$true
    $select=Add-SaveItem110 Button 464 118 191 44 'Elegir carpeta'
    $label=Add-SaveItem110 Label 31 184 626 30 'EPIC  /  GOG      •      Sincronizar al abrir y cerrar en Playnite'
    $label.ForeColor='#A9BAFF'
    $list=Add-SaveItem110 ComboBox 31 220 624 32 ''
    $local=Add-SaveItem110 Label 31 263 620 54 'Añade un juego sin sincronización en la nube.';$local.AutoEllipsis=$true
    $choose=Add-SaveItem110 Button 31 320 363 46 'Vincular carpeta de este juego'
    $unlink=Add-SaveItem110 Button 408 320 247 46 'Desvincular';$unlink.BackColor='#303550'
    $msg=Add-SaveItem110 Label 31 386 629 62 'Elige exclusivamente la carpeta de partidas. Las versiones anteriores se conservan. Al desvincular se mantienen las copias.'
    $msg.ForeColor='#BFC8DD'
    $close=Add-SaveItem110 Button 492 462 163 43 'Listo';$close.Add_Click({$form.Close()})
    $lib=Join-Path (Split-Path $PSScriptRoot -Parent) 'Console\library.json'
    $entries=@()
    if([IO.File]::Exists($lib)){$entries=@(([IO.File]::ReadAllText($lib)|ConvertFrom-Json).games|Where-Object {$_.source -match 'Epic|GOG' -and $_.installed -and $_.id -match '^[A-Fa-f0-9-]{32,36}$'}|Sort-Object name)}
    foreach($item in $entries){[void]$list.Items.Add("$($item.name)   ·   $($item.source)")}
    if(!$entries.Count){[void]$list.Items.Add('Abre Playnite para importar los juegos instalados de Epic y GOG.')}
    $refresh={
        $choose.Enabled=$unlink.Enabled=$false
        try{
            $vault=Get-LumaSaveRoot110 $configuration
            if(!$vault){return}
            $rootLabel.Text=$vault
            if(!$entries.Count){return}
            $item=$entries[$list.SelectedIndex]
            $record=([IO.File]::ReadAllText($configuration)|ConvertFrom-Json).games|Where-Object id -eq $item.id
            $local.Text=if($record){$record.dir}else{'Sin vincular. Selecciona la carpeta donde guarda este juego.'}
            $choose.Enabled=$true;$unlink.Enabled=!!$record
        }catch{$rootLabel.Text=$_.Exception.Message}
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
