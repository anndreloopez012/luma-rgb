#requires -Version 5.1
# Runtime for the per-user emulator library. No machine-wide packages.
. (Join-Path $PSScriptRoot 'SaveVolume110.ps1')
. (Join-Path $PSScriptRoot 'Emu110History.ps1')
. (Join-Path $PSScriptRoot 'Emu110Artwork.ps1')
. (Join-Path $PSScriptRoot 'Emu110Pads.ps1')
. (Join-Path $PSScriptRoot 'Emu110Language.ps1')
$script:EmuLock=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'Emu110.lock.json')) | ConvertFrom-Json
$script:EmuData=Join-Path $PSScriptRoot 'EmuData'
$script:EmuIndex=Join-Path $PSScriptRoot 'emulators.json'
$script:EmuSaves=Join-Path $PSScriptRoot 'saves.json'
$script:EmuStates=Join-Path $script:EmuData 'profiles.json'
$script:EmuPrivate=Join-Path $script:EmuData 'games.json'
$script:EmuArchive=Join-Path $script:EmuData 'Cache'

function New-EmuFolder([string]$Path){
    Assert-LumaFolder110 $Path
    [void][IO.Directory]::CreateDirectory($Path)
    return [IO.Path]::GetFullPath($Path)
}
function Write-EmuText([string]$Path,[string]$Text){
    [void](New-EmuFolder ([IO.Path]::GetDirectoryName($Path)))
    $tmp="$Path.$([guid]::NewGuid().ToString('N')).tmp"
    [IO.File]::WriteAllText($tmp,$Text,[Text.UTF8Encoding]::new($false))
    if([IO.File]::Exists($Path)){
        if(([IO.File]::GetAttributes($Path) -band [IO.FileAttributes]::ReparsePoint)){throw 'El archivo de configuración es un enlace.'}
        [IO.File]::Replace($tmp,$Path,"$Path.previous")
    }else{[IO.File]::Move($tmp,$Path)}
}
function Get-EmuProfile([string]$Id){
    $e=$script:EmuLock.catalog|Where-Object {$_.id -ceq $Id}
    if(!$e){throw 'Consola desconocida.'}
    return $e
}
function Get-EmuPreferences {
    if([IO.File]::Exists($script:EmuStates)){
        $p=[IO.File]::ReadAllText($script:EmuStates)|ConvertFrom-Json
        foreach($item in $p.profiles){[void](Get-EmuProfile $item.id)}
        return $p
    }
    return [pscustomobject]@{tier='Auto';profiles=@()}
}
function Get-EmuLevel($Cpu,$GB,$Gpu){
    if($Cpu -ge 6 -and $GB -ge 15 -and $Gpu -match '(?i)RTX [23456]\d\d\d|RX [6789]\d\d\d|Arc [AB][57]\d\d'){return 'Avanzado'}
    if($Cpu -ge 4 -and $GB -ge 7){return 'Medio'}
    return 'Básico'
}
function Get-EmuTier([string]$Choice){
    if($Choice -in 'Básico','Medio','Avanzado'){return $Choice}
    if(!$script:DetectedTier){
        $script:DetectedTier='Básico'
        try{
            $c=(Get-CimInstance Win32_Processor -OperationTimeoutSec 5|Measure-Object NumberOfCores -Sum).Sum
            $m=(Get-CimInstance Win32_ComputerSystem -OperationTimeoutSec 5).TotalPhysicalMemory/1GB
            $g=(Get-CimInstance Win32_VideoController -OperationTimeoutSec 5).Name -join ' '
            $script:DetectedTier=Get-EmuLevel $c $m $g
        }catch{}
    }
    return $script:DetectedTier
}
function Get-EmuPackage($E){
    if($E.core){return 'retro'}
    return @{switch='eden';ps2='pcsx';ps3='rpcs';ps4='shad'}[$E.id]
}
function Get-EmuDir([string]$Key){
    if($Key -notin 'retro','cores','azahar','dolphin','eden','pcsx','rpcs','shad'){throw 'Motor desconocido.'}
    return Join-Path $script:EmuData "Engines\$Key"
}
function Get-EmuExe($E){
    $key=Get-EmuPackage $E
    $exe=@{retro='RetroArch-Win64\retroarch.exe';eden='eden.exe';pcsx='pcsx2-qt.exe';rpcs='rpcs3.exe';shad='shadPS4.exe'}[$key]
    return Join-Path (Get-EmuDir $key) $exe
}
function Get-EmuCore($E){
    if(!$E.core){throw 'Este motor no utiliza un núcleo.'}
    if($E.core -eq 'azahar'){return Join-Path (Get-EmuDir azahar) 'azahar_libretro.dll'}
    return Join-Path (Get-EmuDir cores) ('RetroArch-Win64\cores\'+$E.core+'_libretro.dll')
}
function Get-EmuSystem($E){
    if($E.id -eq 'switch'){return Join-Path (Get-EmuDir eden) 'user\keys'}
    if($E.id -eq 'ps2'){return Join-Path (Get-EmuDir pcsx) 'bios'}
    if($E.id -eq 'gamecube'){return Get-EmuDir dolphin}
    return Join-Path $script:EmuData ('System\'+$E.id)
}
function Test-EmuArchive([string]$File,[string]$Hash){
    return [IO.File]::Exists($File) -and ($Hash -cmatch '^[A-F0-9]{64}$') -and ((Get-FileHash -Algorithm SHA256 -LiteralPath $File).Hash -ceq $Hash)
}
function Get-EmuArchive([string]$Key){
    $entry=$script:EmuLock.packages.$Key
    $uri=[uri]$entry.url
    if($uri.Scheme -ne 'https' -or $uri.Host -notin 'github.com','stable.eden-emu.dev','buildbot.libretro.com'){throw 'Origen del emulador no admitido.'}
    [void](New-EmuFolder $script:EmuArchive)
    $file=Join-Path $script:EmuArchive ($Key+[IO.Path]::GetExtension($uri.AbsolutePath))
    if(Test-EmuArchive $file $entry.sha256){return $file}
    $temp="$file.$([guid]::NewGuid().ToString('N')).part"
    try{
        $curl=Join-Path $env:WINDIR 'System32\curl.exe'
        if(![IO.File]::Exists($curl)){throw 'Falta curl de Windows.'}
        $arguments='-q --proto "=https" --proto-redir "=https" -fsSL --retry 2 --connect-timeout 20 --max-time 1200 -o "'+$temp+'" "'+$entry.url+'"'
        $job=Start-Process -FilePath $curl -ArgumentList $arguments -WindowStyle Hidden -PassThru -Wait
        if($job.ExitCode -ne 0){throw "No se pudo descargar $Key. Revisa la conexión."}
        if(!(Test-EmuArchive $temp $entry.sha256)){throw "La huella de $Key cambió. Actualiza Luma antes de reintentar."}
        if([IO.File]::Exists($file)){[IO.File]::Replace($temp,$file,$null)}else{[IO.File]::Move($temp,$file)}
        return $file
    }finally{if([IO.File]::Exists($temp)){[IO.File]::Delete($temp)}}
}
function Install-EmuPackage([string]$Key,[string]$Required,[string[]]$Members=@()){
    $target=Get-EmuDir $Key
    $sha=$script:EmuLock.packages.$Key.sha256
    $stamp=Join-Path $target 'luma.source'
    Assert-LumaFolder110 $target
    if([IO.Directory]::Exists($target)){
        if(![IO.File]::Exists($stamp) -or [IO.File]::ReadAllText($stamp) -ne $sha){throw "Ya existe una versión distinta de $Key. Conserva tu carpeta antes de actualizar."}
        if([IO.File]::Exists((Join-Path $target $Required))){return}
        if($Key -ne 'cores'){throw "Falta un archivo de $Key. Conserva la carpeta para reparar la instalación."}
    }
    $archive=Get-EmuArchive $Key
    $parent=New-EmuFolder ([IO.Path]::GetDirectoryName($target))
    $temp=New-EmuFolder (Join-Path $parent ([guid]::NewGuid().ToString('N')))
    $tar=Join-Path $env:WINDIR 'System32\tar.exe'
    try{
        # Only extract archives with a known SHA256, into a fresh directory.
        $tarArgs='-xf "'+$archive+'" -C "'+$temp+'"'
        foreach($m in $Members){if($m -notmatch '^RetroArch-Win64/cores/[a-z0-9_]+\.dll$'){throw 'Núcleo inesperado.'};$tarArgs+=' '+$m}
        $job=Start-Process -FilePath $tar -ArgumentList $tarArgs -WindowStyle Hidden -PassThru -Wait
        if($job.ExitCode -ne 0 -or ![IO.File]::Exists((Join-Path $temp $Required))){throw "No se pudo extraer $Key con tar de Windows."}
        [IO.File]::WriteAllText((Join-Path $temp 'luma.source'),$sha)
        if(![IO.Directory]::Exists($target)){[IO.Directory]::Move($temp,$target)}
        else{
            foreach($m in $Members){
                $dst=Join-Path $target $m
                [void](New-EmuFolder ([IO.Path]::GetDirectoryName($dst)))
                if(![IO.File]::Exists($dst)){[IO.File]::Move((Join-Path $temp $m),$dst)}
            }
        }
    }finally{
        if([IO.Directory]::Exists($temp) -and [IO.Path]::GetDirectoryName([IO.Path]::GetFullPath($temp)) -eq $parent -and [IO.Path]::GetFileName($temp) -match '^[a-f0-9]{32}$'){Remove-Item -LiteralPath $temp -Recurse -Force}
    }
}
function Install-EmuSystem($E){
    if($E.core){
        Install-EmuPackage retro 'RetroArch-Win64\retroarch.exe'
        if($E.core -eq 'azahar'){Install-EmuPackage azahar 'azahar_libretro.dll'}
        else{
            $member='RetroArch-Win64/cores/'+$E.core+'_libretro.dll'
            Install-EmuPackage cores $member @($member)
        }
        if($E.id -eq 'gamecube'){Install-EmuPackage dolphin 'dolphin-emu\Sys\GC\dsp_coef.bin'}
    }else{
        Install-EmuPackage (Get-EmuPackage $E) ([IO.Path]::GetFileName((Get-EmuExe $E)))
        if($E.id -eq 'ps2'){[IO.File]::WriteAllText((Join-Path (Get-EmuDir pcsx) 'portable.ini'),'')}
        if($E.id -eq 'ps4'){[void](New-EmuFolder (Join-Path (Get-EmuDir shad) 'user'))}
    }
    [void](New-EmuFolder (Get-EmuSystem $E))
}


function Get-EmuSavePath($E){
    $root=Get-LumaSaveRoot110 -Config $script:EmuSaves
    if(!$root){$root=$script:EmuData}
    $folder=Join-Path $root ('Partidas\'+$E.id)
    [void](New-EmuFolder $folder)
    $test=Join-Path $folder ('.luma-check-'+[guid]::NewGuid().ToString('N'))
    try{$f=[IO.File]::Open($test,'CreateNew','Write','None');$f.Dispose()}
    catch{throw 'No se puede escribir en la unidad de partidas.'}
    finally{if([IO.File]::Exists($test)){[IO.File]::Delete($test)}}
    return $folder
}
function Set-EmuIni([string]$File,[string]$Section,[hashtable]$Entries){
    $lines=[Collections.Generic.List[string]]::new()
    if([IO.File]::Exists($File)){$lines.AddRange([IO.File]::ReadAllLines($File))}
    $sectionTag="[$Section]"
    $found=$false
    $at=$lines.Count
    for($i=0;$i -lt $lines.Count;$i++){
        $line=$lines[$i].Trim()
        if($line.StartsWith('[')){
            if($found){$at=$i;break}
            $found=$line -eq $sectionTag
        }elseif($found -and $line.Contains('=')){
            $name=$line.Split('=')[0].Trim()
            if($Entries.ContainsKey($name)){$lines.RemoveAt($i);$i--;$at=$lines.Count}
        }
    }
    if(!$found){$lines.Add($sectionTag);$at=$lines.Count}
    foreach($item in $Entries.GetEnumerator()){$lines.Insert($at,$item.Key+'='+$item.Value)}
    Write-EmuText $File (($lines -join [Environment]::NewLine)+[Environment]::NewLine)
}
function Set-EmuOptions($E,[string]$Tier,[string]$Save){
    $dir=[IO.Path]::GetDirectoryName((Get-EmuExe $E))
    $path=$Save.Replace('\','/')
    $advanced=$Tier -eq 'Avanzado'
    $basic=$Tier -eq 'Básico'
    if($E.core){
        $fd=New-EmuFolder (Join-Path $script:EmuData 'Profiles')
        $cfg=Join-Path $fd ($E.id+'.cfg')
        $driver=if($basic){'glcore'}else{'vulkan'}
        $scale=if($advanced){'3'}elseif($basic){'1'}else{'2'}
        $options=Join-Path $fd ($E.id+'.opt')
        $opt=switch($E.id){
            'n64'{$render=@{'1'='640x480';'2'='1280x960';'3'='1920x1440'}[$scale];'mupen64plus-43screensize = "'+$render+'"'}
            'gamecube'{'dolphin_efb_scale = "'+$scale+'"'}
            '3ds'{'citra_resolution_factor = "'+$scale+'"'}
            default{''}
        }
        if($opt -and ![IO.File]::Exists($options)){Write-EmuText $options ($opt+[Environment]::NewLine)}
        $settings=@(
           'config_save_on_exit = "false"'
           'video_fullscreen = "true"'
           'video_windowed_fullscreen = "true"'
           'video_vsync = "true"'
           ('video_driver = "'+$driver+'"')
           'input_joypad_driver = "sdl2"'
           'input_autodetect_enable = "true"'
           'autosave_interval = "10"'
           'sort_savefiles_enable = "false"'
           'sort_savestates_enable = "false"'
           'savefiles_in_content_dir = "false"'
           'savestates_in_content_dir = "false"'
           ('system_directory = "'+(Get-EmuSystem $E)+'"')
           ('core_options_path = "'+$options+'"')
           ('savefile_directory = "'+$Save+'"')
           ('savestate_directory = "'+$Save+'\Estados"')
        )
        [void](New-EmuFolder (Join-Path $Save 'Estados'))
        Write-EmuText $cfg (($settings -join [Environment]::NewLine)+[Environment]::NewLine)
        Sync-EmuLanguage113 $E (Get-EmuLanguage113 $E.id)
        return $cfg
    }
    switch($E.id){
        'switch' {
            $cfg=Join-Path $dir 'user\config\qt-config.ini'
            $scale=if($basic){2}elseif($advanced){5}else{3}
            if(![IO.File]::Exists($cfg)){Set-EmuIni $cfg 'Renderer' @{'resolution_setup\default'='false';resolution_setup=$scale}}
            Set-EmuIni $cfg 'Data%20Storage' @{'save_directory\default'='false';save_directory=$path}
            Sync-EdenSources110
        }
        'ps2' {
            $cfg=Join-Path $dir 'inis\PCSX2.ini'
            $scale=if($advanced){3}elseif($basic){1}else{2}
            # PCSX2 must build its own complete INI during the official first run.
            if(![IO.File]::Exists($cfg) -or [IO.File]::ReadAllText($cfg) -notmatch '(?im)^\s*SettingsVersion\s*=\s*1\s*$'){return}
            Set-EmuIni $cfg 'Folders' @{MemoryCards=$Save;Savestates=$Save+'\Estados'}
        }
        'ps3' {
            # RPCS3 exposes its virtual drive as a unit. Keep the complete
            # drive together, including updates and the active user's saves.
            $cfg=Join-Path $dir 'vfs.yml'
            $lines=if([IO.File]::Exists($cfg)){[IO.File]::ReadAllLines($cfg)}
            $lines=@($lines |Where-Object {$_ -and $_ -notmatch '^\s*/dev_hdd0/:\s*' -and $_ -ne '...'})
            $lines+=('/dev_hdd0/: "'+$path+'/"')
            Write-EmuText $cfg (($lines -join [Environment]::NewLine)+[Environment]::NewLine)
        }
        'ps4'{
            $cfg=Join-Path $dir 'user\config.json'
            $doc=if([IO.File]::Exists($cfg)){[IO.File]::ReadAllText($cfg)|ConvertFrom-Json}else{[pscustomobject]@{}}
            if(!$doc.General){$doc|Add-Member NoteProperty General ([pscustomobject]@{}) -Force}
            $doc.General|Add-Member NoteProperty home_dir $path -Force
            Write-EmuText $cfg ($doc|ConvertTo-Json -Depth 50)
        }
    }
    Sync-EmuLanguage113 $E (Get-EmuLanguage113 $E.id)
}
function Get-EmuFiles($E,[string]$Folder,[string[]]$Excluded=@()){
    Assert-LumaFolder110 $Folder
    $pending=[Collections.Generic.Stack[string]]::new()
    $pending.Push($Folder)
    $dirs=0;$files=0
    while($pending.Count){
        if(++$dirs -gt 20000){throw 'Elige una carpeta de juegos más específica.'}
        $dir=[IO.DirectoryInfo]::new($pending.Pop())
        if($Excluded -contains $dir.FullName.TrimEnd('\')){continue}
        if(!$dir.Exists -or ($dir.Attributes -band [IO.FileAttributes]::ReparsePoint)){continue}
        try{$entries=$dir.GetFileSystemInfos()}catch{continue}
        foreach($file in $entries){
            if($file.Attributes -band [IO.FileAttributes]::ReparsePoint){continue}
            if($file -is [IO.DirectoryInfo]){$pending.Push($file.FullName);continue}
            if(++$files -gt 150000){throw 'Demasiados archivos. Elige otra carpeta.'}
            if($E.ext -notcontains $file.Extension.TrimStart('.') -or $file.Length -eq 0){continue}
            if($E.id -in 'ps3','ps4' -and $file.Name -ine 'eboot.bin'){continue}
            if($E.id -eq 'ps3' -and $dir.Name -ine 'USRDIR'){continue}
            if($E.id -eq 'ps4' -and $dir.Name -ieq 'USRDIR'){continue}
            $file
        }
    }
}
function Get-EmuHash([string]$Text){
    $sha=[Security.Cryptography.SHA256]::Create()
    try{return ([BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($Text.ToLowerInvariant())))).Replace('-','').Substring(0,24).ToLowerInvariant()}
    finally{$sha.Dispose()}
}
function Update-EmuIndex([switch]$NoNetwork){
    $needed=Lock-EmuIndex111 {Write-EmuIndex111}
    if($needed -and !$NoNetwork){Request-EmuPictures111}
}
function Write-EmuIndex111 {
    $notes=Get-EmuNotes111 (Join-Path $script:EmuData 'metadata.user.json')
    $memo=Get-EmuNotes111 (Join-Path $script:EmuData 'art.cache.json')
    $missing=$false
    [void](New-EmuFolder $script:EmuData)
    $folder=New-EmuFolder (Join-Path $script:EmuData 'Covers')
    $private=[Collections.Generic.List[object]]::new()
    $public=[Collections.Generic.List[object]]::new()
    $prefs=Get-EmuPreferences
    foreach($row in $prefs.profiles){
        if(!$row.enabled){continue}
        $e=Get-EmuProfile $row.id
        if(![IO.Directory]::Exists($row.folder)){continue}
        $blocked=@($row.Updates,$row.Firmware)|Where-Object {$_}
        foreach($file in Get-EmuFiles $e $row.folder $blocked){
            $title=[IO.Path]::GetFileNameWithoutExtension($file.Name)
            $imageRoot=$file.DirectoryName
            if($e.id -eq 'ps3'){
                $game=$file.Directory.Parent
                if($game.Name -eq 'PS3_GAME'){$game=$game.Parent}
                $title=$game.Name;$imageRoot=$game.FullName
            }elseif($e.id -eq 'ps4'){
                $title=$file.Directory.Name
            }
            $name=($title -replace '[\x00-\x1F]',' ').Trim()
            if(!$name){continue}
            if($name.Length -gt 120){$name=$name.Substring(0,120)}
            $id=$e.id+'_'+(Get-EmuHash $file.FullName.Substring($row.folder.Length).TrimStart('\'))
            if($notes[$id].skip){continue}
            if($e.id -eq 'switch' -and $title -match '(?i)(?<![a-f0-9])01[a-f0-9]{11}800(?![a-f0-9])' -and
                $title -notmatch '(?i)(?<![a-f0-9])01[a-f0-9]{11}000(?![a-f0-9])|base'){continue}
            $cover=''
            foreach($suffix in '.png','.jpg','.jpeg'){
                $src=[IO.FileInfo]::new((Join-Path $imageRoot ($title+$suffix)))
                if(!$src.Exists -or $src.Length -gt 4MB -or ($src.Attributes -band [IO.FileAttributes]::ReparsePoint)){continue}
                if(!(Test-EmuPicture111 $src.FullName)){continue}
                $dest=Join-Path $folder ($id+$suffix)
                try{
                    if([IO.File]::Exists($dest) -and ([IO.File]::GetAttributes($dest) -band [IO.FileAttributes]::ReparsePoint)){continue}
                    if(![IO.File]::Exists($dest) -or [IO.File]::GetLastWriteTimeUtc($dest) -ne $src.LastWriteTimeUtc){[IO.File]::Copy($src.FullName,$dest,$true)}
                    $cover=$dest;break
                }catch{}
            }
            $item=Resolve-EmuItem111 $e $file $name $id $cover (Join-Path $folder $id) $notes[$id] $memo[$id]
            if($item.generated -and !$missing -and (!$memo[$id].retry -or [long]$memo[$id].retry -le [DateTime]::UtcNow.Ticks)){$missing=$true}
            $public.Add($item)
            $private.Add([pscustomobject]@{id=$id;console=$e.id;file=$file.FullName})
            if($public.Count -gt 10000){throw 'Limita la importación a 10 000 juegos.'}
        }
    }
    Save-LumaJson110 $script:EmuPrivate @{games=$private.ToArray()}
    Save-LumaJson110 $script:EmuIndex @{games=$public.ToArray()}
    return $missing
}
function Add-EmuProfile([string]$Id){
    $e=Get-EmuProfile $Id
    Install-EmuSystem $e
    $prefs=Get-EmuPreferences
    $p=$prefs.profiles|Where-Object id -eq $Id
    if(!$p){
        $folder=New-EmuFolder (Join-Path $script:EmuData ('Juegos\'+$Id))
        $p=[pscustomobject]@{id=$Id;folder=$folder;enabled=$true}
        $prefs.profiles=@($prefs.profiles)+@($p)
    }
    $p.enabled=$true
    Save-LumaJson110 $script:EmuStates $prefs
    if(!(Test-EmuRunning112 $e)){
        [void](Set-EmuOptions $e (Get-EmuTier $prefs.tier) (Get-EmuSavePath $e))
    }
}
function Set-EmuEnabled([string]$Id,[bool]$Enabled,[string]$Folder){
    $prefs=Get-EmuPreferences
    $p=$prefs.profiles|Where-Object id -eq $Id
    if(!$p){throw 'Instala el motor antes de configurar la consola.'}
    if($Folder){
        Assert-LumaFolder110 $Folder
        if($Folder.TrimEnd('\') -in $p.Updates,$p.Firmware){throw 'Elige los juegos base en una carpeta separada.'}
        $path=[IO.Path]::GetFullPath($Folder)
        if(![IO.Directory]::Exists($path) -or $path.TrimEnd('\').Length -le 2){throw 'Elige una carpeta específica de juegos.'}
        $p.folder=$path.TrimEnd('\')
    }
    $p.enabled=$Enabled
    Save-LumaJson110 $script:EmuStates $prefs
    if($Id -eq 'switch'){Sync-EdenSources110}
    Update-EmuIndex
}


function Get-EmuGame([string]$Id){
    if($Id -cnotmatch '^[a-z0-9]+_[0-9a-f]{24}$'){throw 'Identificador de juego no reconocido.'}
    $index=[IO.File]::ReadAllText($script:EmuPrivate)|ConvertFrom-Json
    $game=$index.games|Where-Object id -ceq $Id|Select-Object -First 1
    if(!$game){throw 'Este juego ya no está en la biblioteca.'}
    $p=(Get-EmuPreferences).profiles|Where-Object id -ceq $game.console|Select-Object -First 1
    if(!$p.enabled){throw 'Activa primero esta consola desde Emuladores.'}
    $e=Get-EmuProfile $game.console
    $file=[IO.FileInfo]::new($game.file)
    $base=[IO.Path]::GetFullPath($p.folder).TrimEnd('\')+'\'
    Assert-LumaFolder110 $file.DirectoryName
    if(!$file.FullName.StartsWith($base,[StringComparison]::OrdinalIgnoreCase) -or !$file.Exists -or ($file.Attributes -band [IO.FileAttributes]::ReparsePoint) -or $e.ext -notcontains $file.Extension.TrimStart('.')){throw 'Conecta la unidad de juegos o vuelve a examinar la carpeta.'}
    if(($e.id+'_'+(Get-EmuHash $file.FullName.Substring($base.Length))) -cne $Id){throw 'Vuelve a examinar la carpeta de juegos.'}
    if($e.id -in 'ps3','ps4' -and $file.Name -ine 'eboot.bin'){throw 'El ejecutable de consola no es válido.'}
    return $game
}
function Get-EmuStart($E,[string]$Game){
    $exe=Get-EmuExe $E
    $dir=[IO.Path]::GetDirectoryName($exe)
    Assert-LumaFolder110 $dir
    if(![IO.File]::Exists($exe) -or ([IO.File]::GetAttributes($exe) -band [IO.FileAttributes]::ReparsePoint)){throw 'Instala el motor desde Emuladores.'}
    $tier=Get-EmuTier (Get-EmuPreferences).tier
    $save=Get-EmuSavePath $E
    $cfg=Set-EmuOptions $E $tier $save
    $args110=@()
    if($E.core){
        $dll=Get-EmuCore $E
        if(![IO.File]::Exists($dll)){throw 'Instala el núcleo desde Emuladores.'}
        $args110=@('--appendconfig',$cfg,'-L',$dll)
        if($Game){$args110+=@('-f',$Game)}
    }elseif($Game){
        $args110=switch($E.id){
            'switch'{@('-f','-g',$Game)}
            'ps2'{@('-batch','-fullscreen','--',$Game)}
            'ps3'{@('--no-gui','--fullscreen',$Game)}
            'ps4'{@('-f','true','-g',$Game)}
        }
    }
    $info=[Diagnostics.ProcessStartInfo]::new()
    $info.UseShellExecute=$false
    $info.FileName=$exe
    $info.WorkingDirectory=$dir
    $info.Arguments=(@($args110|ForEach-Object {
        if($_ -match '["\r\n]'){throw 'Ruta de lanzamiento no válida.'}
        '"'+$_+'"'
    }) -join ' ')
    return $info
}
function Test-EmuRunning112($E){
    # Windows Error Reporting can retain a zero-thread snapshot with the
    # emulator's image name while writing a dump. It is not a running game.
    $name=[IO.Path]::GetFileNameWithoutExtension((Get-EmuExe $E))
    foreach($process in (Get-Process -Name $name -ErrorAction SilentlyContinue)){
        if($process.Threads.Count -gt 0 -or $process.HandleCount -gt 0){return $true}
    }
    return $false
}
function Start-EmuSession($E,[string]$Game){
    if(Test-EmuRunning112 $E){throw 'Cierra la sesión anterior del emulador para cambiar de juego.'}
    $start=Get-EmuStart $E $Game
    $protect152=$Game -and ($E.core -or $E.id -in 'switch','ps2') -and (Test-Protection152 $E)
    if($protect152){[void](Invoke-History152 $E)}
    $session=Enter-EmuPads112 $E $Game $start
    try{
        $proc=[Diagnostics.Process]::Start($start)
        try{
            $proc.WaitForExit()
            if($proc.ExitCode -ne 0){throw 'El emulador terminó con un error. Comprueba las dependencias y los datos del juego.'}
        }finally{$proc.Dispose()}
    }finally{Exit-EmuPads112 $session}
    if($protect152){[void](Invoke-History152 $E)}
}
function Register-EmuModule {
    if([IO.Path]::GetFullPath($PSScriptRoot).TrimEnd('\') -ne (Join-Path $env:LOCALAPPDATA 'LumaPC\Modules')){return}
    $key='HKCU:\Software\LumaPC'
    if(!(Test-Path -LiteralPath $key)){return}
    $existing=(Get-ItemProperty -LiteralPath $key -Name Modules -ErrorAction SilentlyContinue).Modules
    if($null -ne $existing -and ($existing -split ',') -notcontains 'emulators'){
        $added=((@($existing -split ','|Where-Object {$_})+@('emulators')) -join ',')
        Set-ItemProperty -LiteralPath $key -Name Modules -Value $added
    }
}
function Install-EmuSelection([string]$Selection){
    $ids=@($Selection.Split(',')|ForEach-Object {$_.Trim().ToLowerInvariant()}|Where-Object {$_}|Select-Object -Unique)
    foreach($id in $ids){[void](Get-EmuProfile $id)}
    if(!$ids.Count){throw 'Selecciona al menos una consola.'}
    $fail=[Collections.Generic.List[string]]::new()
    foreach($id in $ids){
        try{Add-EmuProfile $id;Register-EmuModule}
        catch{
            $fail.Add($id)
            if($script:EmuDiagnostics){throw}
        }
    }
    Update-EmuIndex
    if($fail.Count){throw ('No se pudo instalar '+($fail -join ', ')+'. Abre Emuladores para reintentar.')}
}


function Set-EmuSource110([string]$Id,[ValidateSet('Updates','Firmware')][string]$Kind,[string]$Folder){
    if($Id -ne 'switch'){throw 'Las carpetas de contenido adicional son para Switch.'}
    $prefs=Get-EmuPreferences
    $p=$prefs.profiles|Where-Object id -eq $Id
    if(!$p){throw 'Instala Switch primero.'}
    Assert-LumaFolder110 $Folder
    $full=[IO.Path]::GetFullPath($Folder).TrimEnd('\')
    if(![IO.Directory]::Exists($full) -or $full.Length -le 2 -or $full -eq $p.folder){throw 'Elige una carpeta de contenido distinta de los juegos.'}
    $p|Add-Member NoteProperty $Kind $full -Force
    Save-LumaJson110 $script:EmuStates $prefs
    Sync-EdenSources110
    Update-EmuIndex
}
function Import-EmuSystem110([string]$Id,[string[]]$Files){
    $e=Get-EmuProfile $Id
    if(![IO.File]::Exists((Get-EmuExe $e))){throw 'Instala el motor primero.'}
    if($Id -in 'ps3','ps4'){throw 'Usa el instalador interno del emulador.'}
    $folder=New-EmuFolder (Get-EmuSystem $e)
    if(!$Files.Count){throw 'Elige al menos un archivo.'}
    $pairs=@()
    foreach($item in $Files){
        $src=[IO.FileInfo]::new($item)
        Assert-LumaFolder110 $src.DirectoryName
        if(!$src.Exists -or $src.Length -le 0 -or $src.Length -gt 64MB -or ($src.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Archivo de sistema no válido.'}
        if($Id -eq 'switch'){
            if($src.Name -notin 'prod.keys','title.keys' -or $src.Length -gt 8MB){throw 'Elige únicamente prod.keys y title.keys de tu consola.'}
        }elseif($src.Extension -notin '.bin','.rom','.bios','.mec','.nvm','.erom','.rom1','.rom2','.fd','.zip'){throw 'Formato de BIOS no compatible.'}
        $target=Join-Path $folder $src.Name
        if([IO.File]::Exists($target)){
            if(([IO.File]::GetAttributes($target) -band [IO.FileAttributes]::ReparsePoint) -or (Get-FileHash -LiteralPath $src.FullName).Hash -ne (Get-FileHash -LiteralPath $target).Hash){throw 'Ya existe un archivo distinto. Conserva una copia y cámbiale el nombre antes de importar.'}
            continue
        }
        $pairs+=@([pscustomobject]@{src=$src.FullName;dst=$target})
    }
    foreach($pair in $pairs){[IO.File]::Copy($pair.src,$pair.dst,$false)}
}

function Sync-EdenSources110 {
    if(Get-Process -Name 'eden' -ErrorAction SilentlyContinue){return}
    $config=Join-Path (Get-EmuDir eden) 'user\config\qt-config.ini'
    if(![IO.File]::Exists($config)){return}
    $p=(Get-EmuPreferences).profiles |Where-Object id -eq 'switch'
    if(!$p){return}
    $map=@{}
    foreach($line in [IO.File]::ReadAllLines($config)){
        if($line -match '^Paths\\(.+?)\s*=\s*(.+?)\s*$'){$map[$Matches[1]]=$Matches[2].Trim('"')}
    }
    $edit=@{}
    foreach($set in 'gamedirs','external_content_dirs'){
        $src=if($set -eq 'gamedirs'){$p.folder}else{$p.Updates}
        if(!$src -or ![IO.Directory]::Exists($src)){continue}
        $path=$src.Replace('\','/')
        $size=[int]$map["$set\size"]
        if($size -lt 0 -or $size -ge 200){continue}
        $index=0
        for($i=1;$i -le $size;$i++){if($map["$set\$i\path"] -eq $path){$index=$i;break}}
        if($index -eq 0){
            $index=$size+1
            $edit["Paths\$set\size"]=$index
            $edit["Paths\$set\$index\path"]=$path
            if($set -eq 'gamedirs'){
                $edit["Paths\$set\$index\deep_scan"]='true'
                $edit["Paths\$set\$index\deep_scan\default"]='false'
            }
        }
        if($set -eq 'external_content_dirs'){$edit['Paths\romsPath']=$path}
    }
    if($edit.Count){Set-EmuIni $config 'UI' $edit}
}

function Import-EdenFirmware110([string]$Folder){
    # A new install only. Eden must perform migration and native integrity
    # checks for its own data. Never replace an existing system NAND.
    Assert-LumaFolder110 $Folder
    $e=Get-EmuProfile 'switch'
    if(!(Test-Path -LiteralPath (Get-EmuExe $e) -PathType Leaf)){throw 'Instala Eden antes del firmware.'}
    if(!(Test-Path -LiteralPath (Join-Path (Get-EmuSystem $e) 'prod.keys') -PathType Leaf)){throw 'Primero importa las claves de tu consola.'}
    if(Get-Process -Name 'eden','eden-cli' -ErrorAction SilentlyContinue){throw 'Cierra Eden antes de cargar el firmware.'}
    $dest=Join-Path (Get-EmuDir eden) 'user\nand\system\Contents'
    $registered=Join-Path $dest 'registered'
    Assert-LumaFolder110 $registered
    if([IO.Directory]::Exists($registered)){throw 'Ya existe la NAND de sistema. Usa Herramientas en Eden para verificar o actualizar el firmware.'}
    $files=[IO.DirectoryInfo]::new($Folder).GetFiles('*.nca')
    if(!$files.Count -or $files.Count -gt 8192){throw 'Selecciona una carpeta de firmware extraído con archivos NCA.'}
    $bytes=0L
    foreach($file in $files){
        if($file.Name -notmatch '^[a-f0-9]{32}(\.cnmt)?\.nca$' -or $file.Length -lt 512 -or ($file.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'La carpeta contiene archivos NCA no válidos.'}
        $bytes+=$file.Length
        if($bytes -gt 4GB){throw 'El tamaño del paquete es inesperado. Abre el instalador de Eden.'}
    }
    $stage=New-EmuFolder (Join-Path $dest ([guid]::NewGuid().ToString('N')))
    try{
        foreach($file in $files){
            $copy=Join-Path $stage $file.Name
            [IO.File]::Copy($file.FullName,$copy,$false)
            if((Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash -ne (Get-FileHash -LiteralPath $copy -Algorithm SHA256).Hash){throw 'No se pudo verificar una copia del firmware.'}
        }
        if(Get-Process -Name 'eden','eden-cli' -ErrorAction SilentlyContinue){throw 'Eden se abrió durante la carga. Reintenta con Eden cerrado.'}
        [IO.Directory]::Move($stage,$registered)
    }finally{
        if([IO.Directory]::Exists($stage) -and [IO.Path]::GetDirectoryName([IO.Path]::GetFullPath($stage)) -eq $dest -and [IO.Path]::GetFileName($stage) -match '^[a-f0-9]{32}$'){Remove-Item -LiteralPath $stage -Recurse -Force}
    }
}
