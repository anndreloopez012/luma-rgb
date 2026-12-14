# Local, removable or internal. A folder marker follows drive-letter changes.
function Assert-LumaFolder110([string]$Path) {
    if($Path -notmatch '^[a-zA-Z]:\\' -or $Path.Substring(2).Contains(':')){throw 'Elige una carpeta local o extraíble.'}
    $dir=[IO.DirectoryInfo]::new([IO.Path]::GetFullPath($Path))
    $drive=[IO.DriveInfo]::new($dir.Root.FullName)
    if($drive.DriveType -notin 'Fixed','Removable' -or !$drive.IsReady){throw 'Conecta la unidad local de partidas.'}
    while($null -ne $dir){
        if($dir.Exists -and ($dir.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Usa una carpeta directa, sin enlaces.'}
        $dir=$dir.Parent
    }
}
function Save-LumaJson110($Path,$Data){
    $temp="$Path.$([guid]::NewGuid().ToString('N')).tmp"
    [IO.File]::WriteAllText($temp,(ConvertTo-Json -InputObject $Data -Depth 12),[Text.UTF8Encoding]::new($true))
    if([IO.File]::Exists($Path)){[IO.File]::Replace($temp,$Path,"$Path.bak")}else{[IO.File]::Move($temp,$Path)}
}
function Get-LumaSaveRoot110([string]$Config){
    if(![IO.File]::Exists($Config)){return $null}
    $prefs=[IO.File]::ReadAllText($Config)|ConvertFrom-Json
    if(!$prefs.root){return $null}
    if($prefs.root -notmatch '^[a-zA-Z]:\\' -or $prefs.volume -notmatch '^[a-f0-9]{32}$'){throw 'Configuración de partidas no válida.'}
    $tail=$prefs.root.Substring(3)
    $found=@(foreach($disk in [IO.DriveInfo]::GetDrives()){
        if($disk.DriveType -notin 'Fixed','Removable' -or !$disk.IsReady){continue}
        $path=[IO.Path]::Combine($disk.RootDirectory.FullName,$tail)
        $tag=[IO.FileInfo]::new([IO.Path]::Combine($path,'.luma-volume'))
        if($tag.Exists -and $tag.Length -le 64 -and !($tag.Attributes -band [IO.FileAttributes]::ReparsePoint)){
            Assert-LumaFolder110 $path
            if([IO.File]::ReadAllText($tag.FullName).Trim() -eq $prefs.volume){$path}
        }
    })
    if($found.Count -ne 1){throw 'Conecta únicamente la unidad de partidas elegida. No se encontró una carpeta única con su identificador.'}
    return $found[0]
}
function Set-LumaSaveRoot110([string]$Config,[string]$Folder){
    Assert-LumaFolder110 $Folder
    $path=[IO.Path]::GetFullPath($Folder)
    if($path.TrimEnd('\').Length -le 2){$path=Join-Path $path 'Luma Saves'}
    $path=$path.TrimEnd('\')
    [void][IO.Directory]::CreateDirectory($path)
    $tag=Join-Path $path '.luma-volume'
    if(![IO.File]::Exists($tag)){
        $out=[IO.File]::Open($tag,'CreateNew','Write','None')
        try{$bytes=[Text.Encoding]::ASCII.GetBytes([guid]::NewGuid().ToString('N'));$out.Write($bytes,0,$bytes.Length);$out.Flush($true)}finally{$out.Dispose()}
    }
    $info=[IO.FileInfo]::new($tag)
    if(($info.Attributes -band [IO.FileAttributes]::ReparsePoint) -or $info.Length -gt 64){throw 'Marcador no válido.'}
    $guid=[IO.File]::ReadAllText($tag).Trim()
    if($guid -notmatch '^[a-f0-9]{32}$'){throw 'Marcador no válido.'}
    $games=@()
    if([IO.File]::Exists($Config)){
        $old=[IO.File]::ReadAllText($Config)|ConvertFrom-Json
        if($old.games){$games=@($old.games)}
        if($old.volume -ne $guid){foreach($game in $games){$game.last='';$game.session=''}}
    }
    Save-LumaJson110 $Config ([ordered]@{root=$path;volume=$guid;games=$games})
}
