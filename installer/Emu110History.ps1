# Verified, local snapshots of the save directory only. Large virtual disks
# and emulators that also store game installations there are never imported.
function Get-Vault152($E){
    $e152=Get-EmuProfile $E.id
    if(!$e152.core -and $e152.id -notin 'ps2','switch'){throw 'Este motor comparte una unidad con otros datos. Usa su copia nativa.'}
    $root=Join-Path $script:EmuData ('Historial\'+$e152.id)
    Assert-LumaFolder110 $root
    return $root
}
function Get-Snapshots152($E){
    $folder=Get-Vault152 $E
    if(![IO.Directory]::Exists($folder)){return}
    foreach($entry in ([IO.DirectoryInfo]::new($folder).EnumerateDirectories()|Sort-Object LastWriteTimeUtc -Descending)){
        if($entry.Name -cmatch '\A[0-9A-F]{32}\z' -and !($entry.Attributes -band [IO.FileAttributes]::ReparsePoint)){
            [pscustomobject]@{key=$entry.Name;label=$entry.LastWriteTime.ToString('dd MMM yyyy · HH:mm:ss')+'   /   '+$entry.Name.Substring(0,6)}
        }
    }
}
function Test-Protection152($E){return [IO.File]::Exists((Join-Path (Get-Vault152 $E) 'automatico'))}
function Set-Protection152($E,[bool]$On){
    $v=New-EmuFolder (Get-Vault152 $E)
    $f=Join-Path $v 'automatico'
    if($On){
        if(![IO.File]::Exists($f)){[IO.File]::Open($f,'CreateNew','Write','None').Dispose()}
    }elseif([IO.File]::Exists($f)){
        if([IO.FileInfo]::new($f).Length -ne 0){throw 'Marcador inesperado.'}
        [IO.File]::Delete($f)
    }
}
function Assert-OnlySaves152($Tree){
    foreach($f in $Tree.files){
        if($f -match '\.(?:keys?|nsp|xci|nca|ncz|xcz|iso|rvz|chd|zip|rar|7z|pkg|pup|ps1|psm1|lnk|rom|nds|3ds|z64|gba|gb|gbc|sfc|nes|cia)$'){
            throw 'La carpeta contiene archivos ajenos a las partidas.'
        }
    }
}
function Invoke-History152($E,[ValidateSet('Copy','Import','Restore')][string]$Op='Copy',[string]$Source){
    $vault=Get-Vault152 $E
    . (Join-Path $PSScriptRoot 'Saves110.ps1') -Action Support
    $guard=[Threading.Mutex]::new($false,('Local\Luma.Historial152.'+$E.id))
    $owned=$false
    try{
        try{$owned=$guard.WaitOne(0)}catch [Threading.AbandonedMutexException]{$owned=$true}
        if(!$owned -or (Test-EmuRunning112 $E)){throw 'Cierra el emulador y espera a que termine la copia.'}
        $live=Get-EmuSavePath $E
        $here=Get-GameTree110 $live
        Assert-OnlySaves152 $here
        if($Op -eq 'Copy' -and !$here.hash){return 'Aún no hay partidas guardadas.'}
        if($Op -eq 'Import' -and $here.hash){throw 'Importa únicamente en una carpeta de partidas vacía.'}
        if($Op -eq 'Restore'){
            if($Source -cnotmatch '\A[0-9A-F]{32}\z'){throw 'Selecciona una versión del historial.'}
            $chosen=Get-GameTree110 (Join-Path $vault $Source)
            if($chosen.hash -cne $Source){throw 'La copia ha cambiado. Se conserva la partida actual.'}
        }
        if($Op -eq 'Import'){
            $chosen=Get-GameTree110 $Source
            if(!$chosen.hash){throw 'La carpeta de origen está vacía.'}
            foreach($p in @($live,$vault)){
                $a=$chosen.dir.TrimEnd('\')+'\';$b=$p.TrimEnd('\')+'\'
                if($a.StartsWith($b,[StringComparison]::OrdinalIgnoreCase) -or $b.StartsWith($a,[StringComparison]::OrdinalIgnoreCase)){throw 'Elige una carpeta independiente.'}
            }
        }
        if($Op -ne 'Copy'){Assert-OnlySaves152 $chosen}
        if($here.hash){
            [void](New-EmuFolder $vault)
            Publish-Tree125 $here $vault
        }
        if($Op -eq 'Copy'){return 'Copia local verificada · '+$here.files.Count+' archivos.'}
        if($chosen.hash -ceq $here.hash){return 'Esta versión ya está activa.'}
        $stage=$live+'.nueva-'+[guid]::NewGuid().ToString('N')
        $old=$live+'.anterior-'+[guid]::NewGuid().ToString('N')
        Copy-VerifiedTree110 $chosen $stage
        if((Test-EmuRunning112 $E) -or (Get-EmuSavePath $E) -ine $live -or (Get-GameTree110 $live).hash -cne $here.hash){
            throw 'Cambió el destino. Se conserva la partida original.'
        }
        [IO.Directory]::Move($live,$old)
        try{[IO.Directory]::Move($stage,$live)}
        catch{if(![IO.Directory]::Exists($live)){[IO.Directory]::Move($old,$live)};throw}
        return 'Partidas verificadas. Se conserva el original por separado.'
    }finally{
        if($owned){$guard.ReleaseMutex()}
        $guard.Dispose()
    }
}
