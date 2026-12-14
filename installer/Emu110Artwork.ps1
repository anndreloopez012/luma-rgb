#requires -Version 5.1
# Keep public catalog lookups out of the UI thread. Never send a file path,
# key, dump, device id or user query to a search service.
. (Join-Path $PSScriptRoot 'Emu110BoxArt.ps1')
. (Join-Path $PSScriptRoot 'Emu110Poster.ps1')
function Get-EmuName111([string]$Title,[string]$SystemId){
    $name=($Title -replace '[\x00-\x1F]',' ').Trim()
    if($SystemId -eq 'switch'){
        $name=$name -replace '(?i)[\[（(](?:[A-Za-z0-9-]+\.)+[a-z]{2,8}[\]）)]$',''
        $name=$name -replace '(?i)\[(?:01[0-9a-f]{14}|v?\d+(\.\d+)*|US|EU|JP|AS|USA|EUR|JPN|APP|NSP|XCI|BASE(?:\s*\+.*)?)\]',' '
        $name=$name -replace '(?i)[ ._+-]+01[0-9a-f]{14}(?=[ ._+-]|$).*',''
        $name=$name -replace '(?i)[ ._+-]+(?:v(?:er)?\.?\d+(\.\d+)*|base *\+|upd(?:ate)? *v?\d+)(?=[ ._+-]|$).*',''
        if($name -notmatch '\s\S' -or $name -match '(?:\w+\.){2,}'){$name=$name -replace '(?<=\w)\.(?=\w)',' '}
        $name=($name -replace '[\s+._-]+$','')
    }
    $name=(Get-LumaArtName111 $name) -replace '\s+',' '
    if(!$name){return $Title}
    return $name
}
function Get-EmuNotes111([string]$File){
    $map=@{}
    if([IO.File]::Exists($File)){
        try{
            foreach($n in ([IO.File]::ReadAllText($File)|ConvertFrom-Json)){
                if($n.id -cmatch '^[a-z0-9]+_[a-f0-9]{24}$'){$map[$n.id]=$n}
            }
        }catch{Write-Verbose 'No se pudo leer la caché de títulos.'}
    }
    return $map
}
function Test-EmuPicture111([string]$Path){
    try{
        $item=[IO.FileInfo]::new($Path)
        if(!$item.Exists -or $item.Length -gt 4MB -or $item.Length -lt 32 -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)){return $false}
        Add-Type -AssemblyName System.Drawing
        $stream=$item.OpenRead()
        try{
            $image=[Drawing.Image]::FromStream($stream,$false,$true)
            try{
                return $image.Width -ge 32 -and $image.Height -ge 32 -and $image.Width*$image.Height -le 16000000 -and
                    $image.RawFormat.Guid -in [Drawing.Imaging.ImageFormat]::Png.Guid,[Drawing.Imaging.ImageFormat]::Jpeg.Guid
            }finally{$image.Dispose()}
        }finally{$stream.Dispose()}
    }catch{return $false}
}
function Get-EmuResource111([string]$Uri,[string]$Path,[int]$Limit=4194304){
    if($Uri -cne 'https://www.gametdb.com/switchtdb.zip?LANG=EN' -and
       $Uri -cnotmatch '\Ahttps://art\.gametdb\.com/switch/cover(?:HQ|M)?/[A-Z]{2}/[A-Z0-9]{5}\.jpg\z' -and
       $Uri -cnotmatch '\Ahttps://raw\.githubusercontent\.com/libretro-thumbnails/[\w-]+/master/Named_Boxarts/[A-Za-z0-9%_~.!()*''\-]+\.png\z'){throw 'Fuente desconocida.'}
    & "$env:SystemRoot\System32\curl.exe" -q --proto '=https' --connect-timeout 6 --max-time 25 --max-filesize $Limit -g -fs -A 'Luma/11.1 (Game library)' -o $Path $Uri
    return $LASTEXITCODE -eq 0 -and [IO.File]::Exists($Path) -and ([IO.FileInfo]::new($Path)).Length -le $Limit
}
function Read-SwitchCatalog111([string]$Path){
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip=[IO.Compression.ZipFile]::OpenRead($Path)
    try{
        $entry=$zip.GetEntry('switchtdb.xml')
        if(!$entry -or $entry.Length -gt 64MB){throw 'Catálogo no reconocido.'}
        $opts=[Xml.XmlReaderSettings]::new()
        $opts.DtdProcessing='Prohibit';$opts.XmlResolver=$null;$opts.MaxCharactersInDocument=64MB
        $stream=$entry.Open()
        try{
            $reader=[Xml.XmlReader]::Create($stream,$opts)
            try{
                $doc=[Xml.XmlDocument]::new();$doc.XmlResolver=$null;$doc.Load($reader)
            }finally{$reader.Dispose()}
        }finally{$stream.Dispose()}
        $index=@{}
        foreach($game in $doc.SelectNodes('/datafile/game')){
            $code=$game.id
            if($code -cnotmatch '^[A-Z0-9]{5}$'){continue}
            foreach($loc in $game.locale){
                if($loc.lang -notin 'EN','ES'){continue}
                $name=[string]$loc.title
                if(!$name -or $name.Length -gt 160){continue}
                $key=Get-LumaArtKey111 $name
                if(!$key){continue}
                if(!$index.ContainsKey($key)){$index[$key]=[pscustomobject]@{name=$name;codes=@()}}
                $hit=$index[$key]
                if($hit.codes.Count -lt 6 -and $hit.codes -notcontains $code){$hit.codes+=@($code)}
            }
        }
        if(!$index.Count){throw 'Catálogo sin títulos.'}
        return $index
    }finally{$zip.Dispose()}
}
function Get-SwitchCatalog111 {
    if($null -ne $script:LumaSwitch111){return $script:LumaSwitch111}
    $script:LumaSwitch111=@{}
    $path=Join-Path $script:EmuData 'switchtdb.zip'
    $old=[IO.FileInfo]::new($path)
    if($old.Exists -and ($old.Attributes -band [IO.FileAttributes]::ReparsePoint)){return @{}}
    if(!$old.Exists -or $old.LastWriteTimeUtc -lt [DateTime]::UtcNow.AddDays(-30)){
        $tmp=$path+'.'+[guid]::NewGuid().ToString('N')
        try{
            if(Get-EmuResource111 'https://www.gametdb.com/switchtdb.zip?LANG=EN' $tmp 16777216){
                $script:LumaSwitch111=Read-SwitchCatalog111 $tmp
                if($old.Exists){[IO.File]::Replace($tmp,$path,"$path.bak")}else{[IO.File]::Move($tmp,$path)}
            }
        }catch{Write-Verbose 'No se pudo actualizar GameTDB.'}finally{[IO.File]::Delete($tmp)}
    }
    if(!$script:LumaSwitch111.Count -and $old.Exists){$script:LumaSwitch111=Read-SwitchCatalog111 $path}
    return $script:LumaSwitch111
}
function Save-EmuPicture111([string]$Uri,[string]$File){
    if([IO.File]::Exists($File)){return (Test-EmuPicture111 $File)}
    $tmp=$File+'.'+[guid]::NewGuid().ToString('N')
    try{
        if((Get-EmuResource111 $Uri $tmp) -and (Test-EmuPicture111 $tmp)){
            [IO.File]::Move($tmp,$File)
            return $true
        }
    }catch{Write-Verbose 'Imagen no disponible.'}finally{[IO.File]::Delete($tmp)}
    return $false
}
function Find-EmuPicture111($Game,[string]$Title,[string]$Prefix,[string]$Code){
    if($Game.console -ne 'switch'){
        $hit=Find-LumaBoxArt111 -SystemId $Game.console -Title $Title -Cache $script:EmuData -Extension ([IO.Path]::GetExtension($Game.file))
        if($hit -and (Save-EmuPicture111 $hit.url "$Prefix.catalog.png")){return $hit.name}
        return
    }
    if($Code -cmatch '^[A-Z0-9]{5}$'){$codes=@($Code);$display=$Title}
    else{
        $hit=(Get-SwitchCatalog111)[(Get-LumaArtKey111 $Title)]
        if(!$hit){return}
        $codes=$hit.codes;$display=$hit.name
    }
    foreach($variant in 'coverHQ/US','coverHQ/EN','coverM/US','coverM/EN','coverHQ/AU','cover/US','cover/EN','cover/JP'){
        foreach($c in $codes){
            if(Save-EmuPicture111 "https://art.gametdb.com/switch/$variant/$c.jpg" "$Prefix.catalog.jpg"){return $display}
        }
    }
}

function Resolve-EmuItem111($System,$File,$Title,$Id,$Cover,$Prefix,$Note,$Memo){
    $name=Get-EmuName111 $Title $System.id
    if($System.id -in 'ps3','ps4'){
        $disc=Get-LumaDiscTitle111 -SystemId $System.id -GamePath $File.FullName
        if($disc){$name=$disc}
    }
    $generated=$false
    if(!$Cover){
        foreach($ext in 'jpg','png'){
            $art=[IO.FileInfo]::new("$Prefix.catalog.$ext")
            if($art.Exists -and $art.Length -gt 0 -and $art.Length -le 4MB -and !($art.Attributes -band [IO.FileAttributes]::ReparsePoint)){
                $Cover=$art.FullName
                break
            }
        }
    }
    if($Memo.name){$name=$Memo.name}
    if($Note.name){$name=$Note.name}
    $name=([string]$name -replace '[\x00-\x1F]',' ').Trim()
    if(!$name){$name=$Title}
    if($name.Length -gt 160){$name=$name.Substring(0,160)}
    if(!$Cover){
        $generated=$true
        $path=$Prefix+'.'+(Get-EmuHash $name)+'.generated.png'
        if(![IO.File]::Exists($path)){
            try{New-LumaPoster111 -Path $path -Title $name -Platform $System.platform}
            catch{Write-Verbose 'No se pudo crear el póster temporal.'}
        }
        if([IO.File]::Exists($path) -and !([IO.File]::GetAttributes($path) -band [IO.FileAttributes]::ReparsePoint)){$Cover=$path}
    }
    return [pscustomobject]@{id=$Id;name=$name;previousName=$Title;platform=$System.platform;cover=$Cover;generated=$generated}
}
function Lock-EmuIndex111([scriptblock]$Task){
    $mutex=[Threading.Mutex]::new($false,'Local\LumaLibrary111_'+(Get-EmuHash $script:EmuData))
    try{
        try{$ok=$mutex.WaitOne(30000)}catch [Threading.AbandonedMutexException]{$ok=$true}
        if(!$ok){throw 'Hay otro análisis en curso. Espera a que termine.'}
        try{& $Task}finally{$mutex.ReleaseMutex()}
    }finally{$mutex.Dispose()}
}
function Request-EmuPictures111 {
    if($PSScriptRoot -ine (Join-Path $env:LOCALAPPDATA 'LumaPC\Modules')){return}
    $worker=Join-Path $PSScriptRoot 'Emulators110.ps1'
    Start-Process -FilePath "$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe" -WindowStyle Hidden -ArgumentList ('-NoProfile -NonInteractive -ExecutionPolicy RemoteSigned -File "'+$worker+'" -Action Artwork')
}
function Update-EmuPictures111 {
    $mutex=[Threading.Mutex]::new($false,'Local\LumaArtwork111_'+(Get-EmuHash $script:EmuData))
    try{
        try{$ok=$mutex.WaitOne(0)}catch [Threading.AbandonedMutexException]{$ok=$true}
        if(!$ok){return}
        try{
            $dir=New-EmuFolder (Join-Path $script:EmuData 'Covers')
            $cache=Join-Path $script:EmuData 'art.cache.json'
            $memo=Get-EmuNotes111 $cache
            $touched=@{}
            do{
                $todo=Lock-EmuIndex111 {
                    $private=Get-EmuPrivateMap111 $script:EmuPrivate
                    $items=([IO.File]::ReadAllText($script:EmuIndex)|ConvertFrom-Json).games
                    foreach($item in $items){
                        if(!$item.generated -or !$private[$item.id] -or $touched[$item.id]){continue}
                        $record=$memo[$item.id]
                        if($record.retry -and [long]$record.retry -gt [DateTime]::UtcNow.Ticks){continue}
                        [pscustomobject]@{row=$item;game=$private[$item.id]}
                    }
                }
                if(!$todo){break}
                $notes=Get-EmuNotes111 (Join-Path $script:EmuData 'metadata.user.json')
                $changes=@{}
                $last=@($todo)[-1]
                foreach($job in $todo){
                    $id=$job.game.id
                    $touched[$id]=$true
                    $name=$null
                    try{
                        $name=Find-EmuPicture111 $job.game $job.row.name (Join-Path $dir $id) $notes[$id].code
                    }catch{Write-Verbose 'Consulta de portada no disponible.'}
                    if($name){
                        if($notes[$id].name){$name=$notes[$id].name}
                        $memo[$id]=[pscustomobject]@{id=$id;name=$name}
                        $changes[$id]=$job
                    }else{
                        $memo[$id]=[pscustomobject]@{id=$id;retry=[DateTime]::UtcNow.AddHours(12).Ticks}
                    }
                    if($changes.Count -ge 5 -or $job -eq $last){
                        Save-LumaJson110 $cache @($memo.Values)
                        if(!$changes.Count){continue}
                        # A concurrent rescan may have disabled a system, changed
                        # the directory or added a sidecar. Merge current rows only.
                        Lock-EmuIndex111 {
                            $current=[IO.File]::ReadAllText($script:EmuIndex)|ConvertFrom-Json
                            foreach($item in $current.games){
                                $old=$changes[$item.id]
                                if(!$old -or !$item.generated -or $item.name -cne $old.row.name){continue}
                                $ext=if($old.game.console -eq 'switch'){'jpg'}else{'png'}
                                $item.cover=Join-Path $dir ($item.id+'.catalog.'+$ext)
                                $item.generated=$false
                                $item.name=$memo[$item.id].name
                            }
                            Save-LumaJson110 $script:EmuIndex $current
                        }
                        $changes.Clear()
                    }
                }
            }while($true)
        }finally{$mutex.ReleaseMutex()}
    }finally{$mutex.Dispose()}
}
function Get-EmuPrivateMap111([string]$File){
    $map=@{}
    foreach($g in ([IO.File]::ReadAllText($File)|ConvertFrom-Json).games){
        if($g.id -cmatch '^[a-z0-9]+_[a-f0-9]{24}$' -and $g.id.Split('_')[0] -ceq $g.console){$map[$g.id]=$g}
    }
    return $map
}
