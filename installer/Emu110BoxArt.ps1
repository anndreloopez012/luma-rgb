#requires -Version 5.1
# Read only public system indexes. Only the caller fetches an image after a match.
# Upstream projects and attribution: docs/LIBRETRO-111.md
$script:Art111Memo=@{}
$script:Art111Sources=@{
    n64='Nintendo_-_Nintendo_64';nds='Nintendo_-_Nintendo_DS';'3ds'='Nintendo_-_Nintendo_3DS'
    gamecube='Nintendo_-_GameCube';snes='Nintendo_-_Super_Nintendo_Entertainment_System'
    gb=@('Nintendo_-_Game_Boy','Nintendo_-_Game_Boy_Color');gba='Nintendo_-_Game_Boy_Advance'
    ps1='Sony_-_PlayStation';ps2='Sony_-_PlayStation_2'
    ps3=@('Sony_-_PlayStation_3','Sony_-_PlayStation_3_Downloadable');ps4='Sony_-_PlayStation_4'
    arcade=@('FBNeo_-_Arcade_Games','MAME')
    sega=@('Sega_-_Mega_Drive_-_Genesis','Sega_-_Master_System_-_Mark_III','Sega_-_Game_Gear','Sega_-_SG-1000','Sega_-_Mega-CD_-_Sega_CD')
}
function Get-LumaArtSources111([string]$SystemId,[string]$Extension){
    $set=$script:Art111Sources[$SystemId]
    if(!$set){return}
    $ext=$Extension.TrimStart('.').ToLowerInvariant()
    if($SystemId -eq 'gb'){
        if($ext -eq 'gbc'){return $set[1]}
        if($ext -eq 'gb'){return $set[0]}
    }
    if($SystemId -eq 'sega'){
        if($ext -in 'md','gen','smd'){return $set[0]}
        if($ext -eq 'sms'){return $set[1]}
        if($ext -eq 'gg'){return $set[2]}
        if($ext -eq 'sg'){return $set[3]}
        if($ext -in 'cue','chd'){return $set[4]}
    }
    return $set
}
function Get-LumaArtText111([string]$Url){
    if($Url -cnotmatch '\Ahttps://api\.github\.com/repos/libretro-thumbnails/[A-Za-z0-9_-]+/git/trees/(?:master|[0-9a-f]{40})\z' -and
       $Url -cne 'https://raw.githubusercontent.com/libretro/libretro-database/master/metadat/fbneo-split/FBNeo%20-%20Arcade%20Games.dat'){throw 'Origen no permitido.'}
    Add-Type -AssemblyName System.Net.Http
    $handler=[Net.Http.HttpClientHandler]::new()
    $handler.AllowAutoRedirect=$false
    $handler.UseCookies=$false
    $handler.AutomaticDecompression=[Net.DecompressionMethods]::GZip -bor [Net.DecompressionMethods]::Deflate
    $client=[Net.Http.HttpClient]::new($handler)
    try{
        $client.Timeout=[TimeSpan]::FromSeconds(15)
        $client.DefaultRequestHeaders.UserAgent.ParseAdd('Luma-RGB/11.1')
        $client.MaxResponseContentBufferSize=8MB
        $bytes=$client.GetByteArrayAsync($Url).GetAwaiter().GetResult()
        return [Text.UTF8Encoding]::new($false,$true).GetString($bytes)
    }finally{$client.Dispose()}
}
function Read-LumaArtIndex111([string]$Repo){
    if($Repo -eq 'arcade-codes'){
        $dat=Get-LumaArtText111 'https://raw.githubusercontent.com/libretro/libretro-database/master/metadat/fbneo-split/FBNeo%20-%20Arcade%20Games.dat'
        $result=[Collections.Generic.List[string]]::new()
        $game=''
        foreach($line in ($dat -split '\r?\n')){
            if($line -match '^\s*game\s*\('){$game=''}
            elseif($line -match '^\s*name\s+"(.{1,240})"\s*$'){$game=$Matches[1]}
            elseif($game -and $line -match '^\s*rom\s*\(\s*name\s+"?([A-Za-z0-9_-]{1,48})\.zip"?\s'){$result.Add($Matches[1]+"§"+$game)}
        }
        return $result.ToArray()
    }
    $base='https://api.github.com/repos/libretro-thumbnails/'+$Repo+'/git/trees/'
    $index=Get-LumaArtText111 ($base+'master')|ConvertFrom-Json
    $sha=($index.tree|Where-Object {$_.type -eq 'tree' -and $_.path -ceq 'Named_Boxarts'}|Select-Object -First 1).sha
    if($sha -cnotmatch '^[0-9a-f]{40}$'){throw 'Sin directorio de imágenes.'}
    $tree=Get-LumaArtText111 ($base+$sha)|ConvertFrom-Json
    if($tree.truncated -or $tree.sha -cne $sha){throw 'Índice incompleto.'}
    foreach($row in $tree.tree){
        if($row.type -ceq 'blob' -and $row.mode -eq '100644' -and $row.path -cmatch '^[^\\/\p{C}]{1,240}\.png$' -and $row.size -gt 0 -and $row.size -le 4MB){$row.path}
    }
}
function Get-LumaArtName111([string]$Title){
    $plain=$Title.Trim()
    # Strip only known catalog metadata. Never remove subtitles, editions,
    # sequel numbers or names inside unrelated parentheses.
    do{
        $old=$plain
        $plain=($plain -replace '\s*[\(\[](?:(?:USA|Europe|World|Japan|Spain|France|Brazil|Australia|Korea|Germany|Italy|Canada|China|Asia|Mexico|Latin America|UK|Netherlands|Sweden|Portugal)(?:,\s*[A-Za-z ]+)*|Rev [A-Z0-9.]+|v[0-9.]+|Disc \d+(?: of \d+)?|(?:En|Es|Fr|De|Ru|Ja|Pt|It|Nl|Ko|Zh)(?:,\s*[a-z]{2})*)[\)\]]\s*$','').Trim()
    }while($old -ne $plain)
    if($plain -match '^(.+), (The|A|An)(\s+-\s+.*)?$'){$plain=($Matches[2]+' '+$Matches[1]+$Matches[3])}
    return ($plain -replace '\s+_\s+',' / ' -replace '_\s+',': ' -replace '_',' ').Trim()
}
function Get-LumaArtKey111([string]$Title){
    return ($Title.ToLowerInvariant().Normalize([Text.NormalizationForm]::FormD) -replace '\p{Mn}','' -replace '&','and' -replace '[^\p{L}\p{Nd}]','')
}
function Get-LumaArtMap111([string]$Repo,[string]$Cache){
    if(!$Cache -or $Cache -notmatch '^[A-Za-z]:\\' -or $Repo -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Ruta local requerida.'}
    $dir=[IO.DirectoryInfo]::new([IO.Path]::Combine($Cache,'Libretro111'))
    for($p=$dir;$null -ne $p;$p=$p.Parent){if($p.Exists -and ($p.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'No se permiten enlaces.'}}
    $file=[IO.FileInfo]::new([IO.Path]::Combine($dir.FullName,$Repo+'.txt'))
    if($script:Art111Memo.ContainsKey($file.FullName)){return $script:Art111Memo[$file.FullName]}
    $rows=$null
    if($file.Exists){
        if(($file.Attributes -band [IO.FileAttributes]::ReparsePoint) -or $file.Length -gt 8MB){throw 'Caché no válida.'}
        $rows=[IO.File]::ReadAllLines($file.FullName,[Text.Encoding]::UTF8)
    }
    if(!$rows -or $file.LastWriteTimeUtc -lt [datetime]::UtcNow.AddDays(-30)){
        try{
            $fresh=@(Read-LumaArtIndex111 $Repo)
            if($fresh.Count -gt 0){
                $rows=$fresh
                [void][IO.Directory]::CreateDirectory($dir.FullName)
                $temp=$file.FullName+'.'+[guid]::NewGuid().ToString('N')+'.tmp'
                [IO.File]::WriteAllLines($temp,[string[]]$rows,[Text.UTF8Encoding]::new($false))
                if($file.Exists){[IO.File]::Replace($temp,$file.FullName,$file.FullName+'.previous')}
                else{[IO.File]::Move($temp,$file.FullName)}
            }
        }catch{Write-Verbose 'Índice remoto no disponible. Se utilizará la copia existente.'}
    }
    $lookup=@{}
    foreach($row in $rows){
        if($Repo -eq 'arcade-codes'){
            if($row -match '^([a-z0-9_-]{1,48})§([^\p{C}]{1,240})$'){$lookup[$Matches[1]]=$Matches[2]}
            continue
        }
        if($row -cnotmatch '^[^\\/\p{C}]{1,240}\.png$'){continue}
        $name=Get-LumaArtName111 ($row.Substring(0,$row.Length-4))
        $key=Get-LumaArtKey111 $name
        if(!$key){continue}
        $rank=if($row -match '\(USA\b'){4}elseif($row -match '\(World\b'){3}elseif($row -match '\(Europe\b'){2}elseif($row -match '\(Japan\b'){1}else{0}
        if(!$lookup.ContainsKey($key) -or $lookup[$key].rank -lt $rank){
            $lookup[$key]=@{file=$row;name=$name;rank=$rank}
        }
    }
    $script:Art111Memo[$file.FullName]=$lookup
    return $lookup
}
function Find-LumaBoxArt111 {
    param([string]$SystemId,[string]$Title,[string]$Cache,[string]$Extension='')
    try{
        if(!$Title.Trim() -or $Title.Length -gt 240 -or !$script:Art111Sources.ContainsKey($SystemId)){return}
        if($SystemId -eq 'arcade' -and $Title -match '^[a-z0-9_-]{1,48}$'){
            $byCode=Get-LumaArtMap111 'arcade-codes' $Cache
            if($byCode[$Title]){$Title=$byCode[$Title]}
        }
        $key=Get-LumaArtKey111 (Get-LumaArtName111 $Title)
        if(!$key){return}
        foreach($repo in Get-LumaArtSources111 $SystemId $Extension){
            $table=Get-LumaArtMap111 $repo $Cache
            $match=$table[$key]
            if($match){
                $url='https://raw.githubusercontent.com/libretro-thumbnails/'+$repo+'/master/Named_Boxarts/'+[uri]::EscapeDataString($match.file)
                return [pscustomobject]@{name=$match.name;url=$url}
            }
        }
    }catch{Write-Verbose 'No se pudo consultar la portada de esta plataforma.'}
    return $null
}

# In a PS3 / PS4 dump every game can be called EBOOT.BIN. Read the local
# UTF-8 TITLE field only. The executable itself is never opened.
function Get-LumaDiscTitle111 {
    param([string]$SystemId,[string]$GamePath)
    try{
        if($SystemId -notin 'ps3','ps4' -or $GamePath -notmatch '^[a-z]:\\[^:]+\\eboot\.bin$' -or $GamePath -match '\\\.\.?(\\|$)'){return}
        $game=[IO.FileInfo]::new($GamePath)
        if(!$game.Exists -or ($game.Attributes -band [IO.FileAttributes]::ReparsePoint)){return}
        $folder=$game.Directory
        for($p=$folder;$null -ne $p;$p=$p.Parent){if($p.Attributes -band [IO.FileAttributes]::ReparsePoint){return}}
        if($SystemId -eq 'ps3'){
            if($folder.Name -ne 'USRDIR' -or !$folder.Parent -or !$folder.Parent.Parent){return}
            $folder=$folder.Parent
        }else{
            $folder=[IO.DirectoryInfo]::new([IO.Path]::Combine($folder.FullName,'sce_sys'))
            if(!$folder.Exists -or ($folder.Attributes -band [IO.FileAttributes]::ReparsePoint)){return}
        }
        $info=[IO.FileInfo]::new([IO.Path]::Combine($folder.FullName,'PARAM.SFO'))
        if(!$info.Exists -or ($info.Attributes -band [IO.FileAttributes]::ReparsePoint)){return}
        $reader=[IO.BinaryReader]::new($info.OpenRead())
        try{
            $n=$reader.BaseStream.Length
            if($n -lt 43 -or $n -gt 1MB){return}
            $b=$reader.ReadBytes([int]$n)
        }finally{$reader.Dispose()}
        if($b.Length -ne $n -or [BitConverter]::ToUInt32($b,0) -ne 0x46535000){return}
        $keys=[long][BitConverter]::ToUInt32($b,8)
        $data=[long][BitConverter]::ToUInt32($b,12)
        $count=[long][BitConverter]::ToUInt32($b,16)
        if($count -gt 2048 -or $keys -lt 20+16*$count -or $keys+6 -gt $data -or $data -ge $n){return}
        for($i=0;$i -lt $count;$i++){
            $base=20+16*$i
            if([BitConverter]::ToUInt16($b,$base+2) -ne 0x0204){continue}
            $keyOffset=$keys+[BitConverter]::ToUInt16($b,$base)
            if($keyOffset+6 -gt $data -or $b[$keyOffset+5] -ne 0 -or [Text.Encoding]::ASCII.GetString($b,$keyOffset,5) -cne 'TITLE'){continue}
            $length=[long][BitConverter]::ToUInt32($b,$base+4)
            $capacity=[long][BitConverter]::ToUInt32($b,$base+8)
            $offset=$data+[BitConverter]::ToUInt32($b,$base+12)
            if($length -lt 2 -or $length -gt 1024 -or $length -gt $capacity -or $offset+$length -gt $n -or $b[$offset+$length-1] -ne 0){return}
            $title=[Text.UTF8Encoding]::new($false,$true).GetString($b,$offset,$length-1)
            $title=($title -replace '[\r\n\t]+',' ').Trim()
            if($title -and $title.Length -le 240 -and $title -notmatch '\p{C}'){return $title}
            return
        }
    }catch{Write-Verbose 'No se pudo leer el título de PARAM.SFO.'}
}
