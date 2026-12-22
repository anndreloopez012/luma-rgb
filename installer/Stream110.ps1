#requires -Version 5.1
# Only fixed launch targets and a Playnite GUID may become a server command.
[CmdletBinding()]
param(
    [ValidateSet('Install','Configure','Launch','Refresh','Status','Verify','Measure')][string]$Action='Configure',
    [ValidateSet('desktop','handheld')][string]$Edition='desktop',
    [string]$Id
)
$ErrorActionPreference='Stop'
if($Action -eq 'Configure' -and !(Get-Variable LumaPage116 -ValueOnly -ErrorAction SilentlyContinue)){
    $route=Join-Path $PSScriptRoot 'Route116.ps1'
    if((Test-Path -LiteralPath $route) -and (& $route '--streaming')){return}
}
$LumaStreamRoot=Join-Path $env:LOCALAPPDATA 'LumaPC\Modules'
$LumaPlaynite=Join-Path $env:LOCALAPPDATA 'Playnite\Playnite.FullscreenApp.exe'
$LumaShelf=Join-Path $env:LOCALAPPDATA 'LumaPC\Console\library.json'
$LumaPackage110=@{
    desktop=@('https://github.com/SunshineStream/Sunshine/releases/download/v2026.914.233613/Sunshine-Windows-AMD64-installer.msi','1d7fed8beecd5889dc7ff14cf9f42d6d38f37c3066c13c6c2a5f4e91847e0ccf')
    handheld=@('https://github.com/moonlight-stream/moonlight-qt/releases/download/v6.2.0/MoonlightPortable-x64-6.2.0.zip','6f91d268b41ed5ca8066d9d7578dc403b8db190991ff48f00b1700465f8f7ebf')
}
function Read-StreamJson110([string]$File,[int]$Limit=16777216){
    $f=Get-Item -LiteralPath $File -Force
    if($f.Length -gt $Limit -or ($f.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Archivo no admitido.'}
    $raw=[IO.File]::ReadAllText($File,[Text.UTF8Encoding]::new($false,$true))
    if(!$raw.TrimStart().StartsWith('{')){throw 'Formato de catálogo desconocido.'}
    return (ConvertFrom-Json -InputObject $raw -ErrorAction Stop)
}
function Write-StreamJson110([string]$File,$Data,[string]$Expected=''){
    $dir=[IO.Path]::GetDirectoryName($File)
    [void][IO.Directory]::CreateDirectory($dir)
    $tmp=Join-Path $dir ([guid]::NewGuid().ToString('N')+'.tmp')
    try{
        [IO.File]::WriteAllText($tmp,($Data|ConvertTo-Json -Compress -Depth 50),[Text.UTF8Encoding]::new($false))
        $null=Read-StreamJson110 $tmp
        if($Expected -and (!(Test-Path -LiteralPath $File -PathType Leaf) -or (Get-FileHash -LiteralPath $File).Hash -ne $Expected)){throw 'El servidor cambió. Vuelve a abrir el panel antes de guardar.'}
        if([IO.File]::Exists($File)){
            $backup=if($Expected){$File+'.luma-'+[guid]::NewGuid().ToString('N')+'.bak'}else{$tmp+'.old'}
            [IO.File]::Replace($tmp,$File,$backup)
            if(!$Expected){[IO.File]::Delete($backup)}
        }else{[IO.File]::Move($tmp,$File)}
    }finally{if([IO.File]::Exists($tmp)){[IO.File]::Delete($tmp)}}
}
function Get-StreamServer110 {
    $servers=@(
        [pscustomobject]@{name='Winpollo';service='WinpolloService';dir=(Join-Path $env:LOCALAPPDATA 'WinhancedStreamingCompanion\Winpollo\config');port=50489}
        [pscustomobject]@{name='Sunshine';service='SunshineService';dir=(Join-Path $env:ProgramFiles 'Sunshine\config');port=47989}
        [pscustomobject]@{name='Apollo';service='ApolloService';dir=(Join-Path $env:ProgramFiles 'Apollo\config');port=47989}
    )
    $matches110=foreach($entry in $servers){
        $svc=Get-Service -Name $entry.service -ErrorAction SilentlyContinue
        $conf=Join-Path $entry.dir 'sunshine.conf'
        $file=Join-Path $entry.dir 'apps.json'
        $custom=$false
        if([IO.File]::Exists($conf)){
            $text=[IO.File]::ReadAllText($conf)
            if($text -match '(?im)^\s*port\s*=\s*(\d{4,5})\s*$'){$entry.port=[int]$Matches[1]}
            if($text -match '(?im)^\s*file_apps\s*=\s*([^#\r\n]+)'){
                $override=$Matches[1].Trim().Trim('"')
                $custom=$override -notin @('apps.json','./apps.json','.\apps.json',$file)
            }
        }
        if($svc -or [IO.File]::Exists($file) -or [IO.File]::Exists($conf)){
            [pscustomobject]@{name=$entry.name;port=$entry.port;file=$file;custom=$custom;service=$entry.service;active=($svc -and $svc.Status -eq 'Running')}
        }
    }
    return $matches110|Sort-Object active -Descending|Select-Object -First 1
}
function Get-StreamClientMajor110([string]$File){
    if(!$File -or $File -notmatch '\A[A-Za-z]:\\.+\\Moonlight\.exe\z' -or $File.IndexOf(':',2) -ge 0){return 0}
    try{
        $drive=[IO.DriveInfo]::new([IO.Path]::GetPathRoot($File))
        if($drive.DriveType -notin @('Fixed','Removable') -or ![IO.File]::Exists($File)){return 0}
        $ver=[Diagnostics.FileVersionInfo]::GetVersionInfo($File)
        if($ver.FileMajorPart -ge 5 -and ($ver.ProductName+' '+$ver.FileDescription+' '+$ver.OriginalFilename) -match 'Moonlight'){return $ver.FileMajorPart}
    }catch{}
    return 0
}
function Get-StreamMoonlight110 {
    $preference=Join-Path $LumaStreamRoot 'moonlight-path.json'
    if([IO.File]::Exists($preference)){
        $selected=[string](Read-StreamJson110 $preference 4096).executable
        if($selected){
            if((Get-StreamClientMajor110 $selected) -ge 5){return $selected}
            return
        }
    }
    $portable=Join-Path $LumaStreamRoot 'Moonlight-6.2.0\Moonlight.exe'
    if([IO.File]::Exists($portable)){return $portable}
    $roots=@($env:ProgramFiles,[Environment]::GetFolderPath('ProgramFilesX86'),[Environment]::GetEnvironmentVariable('ProgramW6432'),(Join-Path $env:LOCALAPPDATA 'Programs'))
    foreach($dir in ($roots|Where-Object {$_}|Select-Object -Unique)){
        foreach($base in 'Moonlight Game Streaming','Moonlight'){
            $file=Join-Path $dir "$base\Moonlight.exe"
            if((Get-StreamClientMajor110 $file) -ge 5){return $file}
        }
    }
}
function Install-Stream110([string]$Kind){
    if($Kind -eq 'desktop'){
        if(Get-StreamServer110){return}
        $format='.msi'
    }else{
        if(Get-StreamMoonlight110){return}
        $format='.zip'
    }
    if(![Environment]::Is64BitOperatingSystem){throw 'Se requiere Windows x64.'}
    [void][IO.Directory]::CreateDirectory($LumaStreamRoot)
    $package=$LumaPackage110[$Kind]
    $bundle=Join-Path $LumaStreamRoot ([guid]::NewGuid().ToString('N')+$format)
    try{
        & "$env:SystemRoot\System32\curl.exe" -q -fsSL --proto '=https' --proto-redir '=https' --retry 1 --max-time 600 -o $bundle $package[0]
        if($LASTEXITCODE -or (Get-FileHash -LiteralPath $bundle -Algorithm SHA256).Hash -ne $package[1]){throw 'No se pudo verificar la descarga oficial de streaming.'}
        if($Kind -eq 'desktop'){
            $msi=Start-Process -FilePath "$env:SystemRoot\System32\msiexec.exe" -ArgumentList ('/i "'+$bundle+'" /norestart') -PassThru -Wait
            if($msi.ExitCode -notin @(0,3010)){throw 'Sunshine no terminó la instalación.'}
        }else{
            Add-Type -AssemblyName System.IO.Compression.FileSystem
            $dest=Join-Path $LumaStreamRoot 'Moonlight-6.2.0'
            $temp=Join-Path $LumaStreamRoot ('staging-'+[guid]::NewGuid().ToString('N'))
            [IO.Compression.ZipFile]::ExtractToDirectory($bundle,$temp)
            if(![IO.File]::Exists("$temp\Moonlight.exe") -or ![IO.File]::Exists("$temp\portable.dat")){throw 'Contenido inesperado en el paquete de Moonlight.'}
            if(Test-Path -LiteralPath $dest){throw 'La carpeta de Moonlight ya existe. Revisa la instalación anterior.'}
            [IO.Directory]::Move($temp,$dest)
            Write-StreamJson110 (Join-Path $LumaStreamRoot 'moonlight-path.json') @{executable=''}
        }
    }finally{if([IO.File]::Exists($bundle)){[IO.File]::Delete($bundle)}}
}
function ConvertTo-StreamHost110([string]$Address){
    if($Address -notmatch '\A((?:10|192\.168|172\.(?:1[6-9]|2[0-9]|3[01]))\.[0-9.]+)(?::([1-9][0-9]{3,4}))?\z'){throw 'Escribe la IP privada del escritorio y, si se indica, su puerto.'}
    $ip=$Matches[1];$port=$Matches[2]
    $p=[Net.IPAddress]::None
    if(![Net.IPAddress]::TryParse($ip,[ref]$p) -or $p.ToString() -cne $ip -or ($port -and ([int]$port -lt 1024 -or [int]$port -gt 65510))){throw 'IP o puerto no válido.'}
    if(!$port -or $port -eq '47989'){return $ip}
    return $ip+':'+$port
}
function Get-StreamTitle110([string]$Title,[guid]$Guid){
    # Moonlight Qt prints app names using the system code page on Windows.
        $visible=($Title -replace '\p{Cc}',' ' -replace '\s+',' ').Trim()
    $name=''
    foreach($character in $visible.ToCharArray()){
        $encoded=if($character -cmatch "[ a-zA-Z0-9_:+!&.,()'#-]"){[string]$character}else{'~'+([int]$character).ToString('X4')}
        if(($name.Length+$encoded.Length) -gt 178){break}
        $name+=$encoded
    }
    if(!$name){$name='Playnite'}
    return 'Luma - '+$name.Trim()+' ['+$Guid.ToString('N').Substring(0,16)+']'
}
function Get-StreamMatch110([string]$Label){
    if($Label -cmatch "\ALuma - ([~ a-zA-Z0-9_:+!&.,()'#-]{1,178}) \[([0-9a-f]{16})\]\z"){
        $id='s'+$Matches[2]
        $name=[regex]::Replace($Matches[1],'~([0-9A-F]{4})',[Text.RegularExpressions.MatchEvaluator]{param($m) [string][char][Convert]::ToInt32($m.Groups[1].Value,16)})
        $name=[Text.Encoding]::UTF8.GetString([Text.Encoding]::UTF8.GetBytes($name))
        if($name.Trim().Length -eq 0 -or $name -match '[\p{Cc}\p{Cf}]'){return}
        return [pscustomobject]@{id=$id;name=$name;app=$Label}
    }
}
function Get-StreamLocal110([string]$File){
    $library=Read-StreamJson110 $File
    if($library.version -ne 1 -or $library.games -isnot [array] -or $library.games.Count -gt 20000){throw 'Abre Playnite para actualizar la biblioteca.'}
    $used=@{}
    foreach($game in $library.games){
        [guid]$g=[guid]::Empty
        if($game.installed -ne $true -or $game.downloading -or !$game.name -or $game.platform -match 'streaming' -or $game.source -match 'Moonlight|Streaming'){continue}
        if(![guid]::TryParseExact($game.id,'D',[ref]$g) -or $g -eq [guid]::Empty){continue}
        $title=Get-StreamTitle110 $game.name $g
        $tag=(Get-StreamMatch110 $title).id
        if($used[$tag]){throw 'Dos juegos comparten la misma referencia.'}
        $used[$tag]=$true
        [pscustomobject]@{id=$g.ToString('D');name=$game.name;source=$game.source;app=$title;cover=$game.cover}
    }
}
function Test-StreamOwned110($Entry){
    $v=Get-StreamMatch110 $Entry.name
    if(!$v){return $false}
    [guid]$g=[guid]::Empty
    return ([guid]::TryParseExact([string]$Entry.uuid,'D',[ref]$g) -and $v.id -eq ('s'+$g.ToString('N').Substring(0,16)) -and
        $Entry.detached.Count -eq 1 -and $Entry.detached[0].EndsWith(('--start '+$g.ToString('D')),[StringComparison]::OrdinalIgnoreCase) -and !$Entry.cmd)
}
function Set-StreamLibrary110($Server,[array]$Games,[string]$Stamp,[string]$Playnite){
    if($Server.custom){throw 'El servidor usa un archivo de aplicaciones personalizado. No se modificó.'}
    if(!$Stamp -or ![IO.File]::Exists($Server.file)){throw 'Completa la primera configuración en el servidor.'}
    if($Games.Count -gt 500){throw 'Puedes compartir hasta 500 juegos a la vez.'}
    if($Games.Count -and (![IO.File]::Exists($Playnite) -or $Playnite -match '[\x00-\x1f"$%]')){throw 'Primero instala Playnite para este usuario.'}
    $catalog=Read-StreamJson110 $Server.file
    if($catalog.apps -isnot [array]){throw 'El formato del servidor no es compatible.'}
    $apps=[Collections.Generic.List[object]]::new()
    $names=@{};$uuids=@{}
    foreach($a in $catalog.apps){
        if(!(Test-StreamOwned110 $a)){$apps.Add($a);$names[$a.name]=$true;if($a.uuid){$uuids[$a.uuid]=$true}}
    }
    foreach($game in $Games){
        $gid=([guid]::ParseExact($game.id,'D')).ToString('D')
        $title=Get-StreamTitle110 $game.name $gid
        if($names[$title] -or $uuids[$gid]){throw 'El servidor ya tiene una aplicación con este identificador.'}
        $names[$title]=$true;$uuids[$gid]=$true
        $launch='"'+$Playnite+'" --startfullscreen --hidesplashscreen --start '+$gid
        $apps.Add([ordered]@{name=$title;uuid=$gid;cmd='';detached=@($launch);'working-dir'=[IO.Path]::GetDirectoryName($Playnite);'image-path'=(Save-StreamCover110 $game.cover (Join-Path $env:APPDATA 'Playnite\library\files') ('p'+$gid));'allow-client-commands'=$false;elevated=$false})
    }
    $catalog.apps=@($apps.ToArray())
    Write-StreamJson110 $Server.file $catalog $Stamp
}

function Save-StreamCover110($Source,[string]$Base,[string]$Key){
    if(!$Source -or $Key -notmatch '\A[ps][a-f0-9-]{16,36}\z'){return ''}
    try{
        $root=[IO.Path]::GetFullPath($Base).TrimEnd('\')
        $path=[IO.Path]::GetFullPath($Source)
        if(!$path.StartsWith($root+'\',[StringComparison]::OrdinalIgnoreCase) -or $path.IndexOf(':',2) -ge 0 -or $path -notmatch '\.(jpg|jpeg|png)$'){return ''}
        $file=Get-Item -LiteralPath $path
        if($file.Length -gt 10485760){return ''}
        for($q=$path;$q.Length -ge $root.Length;$q=[IO.Path]::GetDirectoryName($q)){
            if([IO.File]::GetAttributes($q) -band [IO.FileAttributes]::ReparsePoint){return ''}
        }
        $dir=Join-Path $LumaStreamRoot 'StreamCovers'
        [void][IO.Directory]::CreateDirectory($dir)
        if([IO.File]::GetAttributes($dir) -band [IO.FileAttributes]::ReparsePoint){return ''}
        $to=Join-Path $dir ($Key+'.png')
        if([IO.File]::Exists($to)){
            if([IO.File]::GetAttributes($to) -band [IO.FileAttributes]::ReparsePoint){return ''}
            if([IO.File]::GetLastWriteTimeUtc($to) -gt $file.LastWriteTimeUtc){return $to}
        }
        Add-Type -AssemblyName System.Drawing
        $img=[Drawing.Image]::FromFile($path)
        try{
            if(([long]$img.Width*$img.Height) -gt 18000000){return ''}
            $scale=[math]::Min(300.0/$img.Width,450.0/$img.Height)
            $bitmap=[Drawing.Bitmap]::new([math]::Max(1,[int]($img.Width*$scale)),[math]::Max(1,[int]($img.Height*$scale)))
            try{
                $ctx=[Drawing.Graphics]::FromImage($bitmap)
                try{
                    $ctx.InterpolationMode=[Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                    $ctx.DrawImage($img,0,0,$bitmap.Width,$bitmap.Height)
                }finally{$ctx.Dispose()}
                $bitmap.Save($to,[Drawing.Imaging.ImageFormat]::Png)
            }finally{$bitmap.Dispose()}
        }finally{$img.Dispose()}
        return $to
    }catch{return ''}
}
function Get-StreamProfile110 {
    $file=Join-Path $LumaStreamRoot 'stream-client.json'
    if([IO.File]::Exists($file)){return Read-StreamJson110 $file 4096}
    return [pscustomobject]@{address='';resolution='1280x800';fps=60;mbps=15;codec='auto';audio='stereo';hdr=$false;overlay=$false;multi=$true;localAudio=$false}
}
function Get-StreamOptions110($Profile){
    foreach($mode in 'resolution','codec','audio'){if($Profile.($mode) -isnot [string]){throw 'Preferencia de streaming no válida.'}}
    if($Profile.resolution -cnotin @('1280x720','1280x800','1920x1080','1920x1200','2560x1440','2560x1600','3840x2160') -or
       $Profile.fps -notin @(30,40,60,90,120,144) -or [int]$Profile.mbps -lt 2 -or [int]$Profile.mbps -gt 150 -or
       $Profile.codec -cnotin @('auto','H.264','HEVC','AV1') -or $Profile.audio -cnotin @('stereo','5.1-surround','7.1-surround')){throw 'Revisa los ajustes de imagen y sonido.'}
    $opts=@('--resolution',$Profile.resolution,'--fps',[int]$Profile.fps,'--bitrate',([int]$Profile.mbps*1000),'--display-mode','fullscreen','--video-codec',$Profile.codec,'--audio-config',$Profile.audio,'--frame-pacing','--keep-awake')
    foreach($k in @{hdr='hdr';overlay='performance-overlay';multi='multi-controller';localAudio='audio-on-host'}.GetEnumerator()){
        if($Profile.($k.Key) -isnot [bool]){throw 'Preferencia no válida.'}
        if($Profile.($k.Key)){$opts+='--'+$k.Value}else{$opts+='--no-'+$k.Value}
    }
    return $opts -join ' '
}
function Resolve-StreamQuality127($Profile,[int]$Battery,[bool]$OnBattery,[long]$LinkMbps){
    # Keep the saved profile as a ceiling. Reduce only for this session and
    # never infer internet throughput from an adapter's advertised link rate.
    $null=Get-StreamOptions110 $Profile
    if($Profile.adaptive -isnot [bool] -or !$Profile.adaptive){return $Profile}
    $session=$Profile.PSObject.Copy()
    $limited=($OnBattery -and $Battery -ge 0 -and $Battery -le 25) -or ($LinkMbps -gt 0 -and $LinkMbps -lt 100)
    $ceiling=if($limited){8}elseif($OnBattery){15}else{[int]$Profile.mbps}
    if($limited -or $OnBattery){
        $session.mbps=[math]::Min([int]$Profile.mbps,$ceiling)
        $session.fps=[math]::Min([int]$Profile.fps,60)
        if($limited){$session.resolution='1280x720'}
        elseif($Profile.resolution -notin @('1280x720','1280x800')){$session.resolution='1280x800'}
    }
    return $session
}
function Get-StreamQuality127($Profile){
    if($Profile.adaptive -isnot [bool] -or !$Profile.adaptive){return $Profile}
    $battery=-1;$offline=$false;$link=0
    try{
        Add-Type -AssemblyName System.Windows.Forms
        $state=[Windows.Forms.SystemInformation]::PowerStatus
        $offline=$state.PowerLineStatus -eq 'Offline'
        if($state.BatteryLifePercent -ge 0 -and $state.BatteryLifePercent -le 1){$battery=[math]::Round(100*$state.BatteryLifePercent)}
    }catch{}
    try{
        # Select the route of the already configured private host. UDP Connect
        # just chooses a local endpoint. No packet, ping or discovery broadcast.
        $target=(ConvertTo-StreamHost110 $Profile.address).Split(':')[0]
        $socket=[Net.Sockets.UdpClient]::new()
        try{$socket.Connect([Net.IPAddress]::Parse($target),47989);$ip=$socket.Client.LocalEndPoint.Address}
        finally{$socket.Dispose()}
        foreach($nic in [Net.NetworkInformation.NetworkInterface]::GetAllNetworkInterfaces()){
            if($nic.OperationalStatus -eq 'Up' -and $nic.GetIPProperties().UnicastAddresses.Address -contains $ip){
                $link=[math]::Floor($nic.Speed/1000000);break
            }
        }
    }catch{}
    return Resolve-StreamQuality127 $Profile $battery $offline $link
}
function Get-StreamArguments110($Profile,$Game,[string]$Token){
    $entry=Get-StreamMatch110 $Game.app
    if(!$entry -or $Token -cnotmatch '\As[a-f0-9]{16}\z' -or $entry.id -cne $Token -or $Game.id -cne $Token){throw 'Juego de streaming no válido.'}
    $ip=ConvertTo-StreamHost110 $Profile.address
    return 'stream '+$ip+' "'+$entry.app+'" '+(Get-StreamOptions110 (Get-StreamQuality127 $Profile))
}
function Start-StreamClient110([string]$Parameters,[switch]$Wait){
    $exe=Get-StreamMoonlight110
    if(!$exe){throw 'Instala o selecciona Moonlight desde este panel.'}
    if((Get-StreamClientMajor110 $exe) -eq 5){
        $Parameters=$Parameters -replace ' --(?:no-)?(?:performance-overlay|hdr)\b','' -replace '--video-codec AV1','--video-codec auto'
    }
    $info=[Diagnostics.ProcessStartInfo]::new($exe,$Parameters)
    $info.WorkingDirectory=[IO.Path]::GetDirectoryName($exe)
    $info.UseShellExecute=$false
    $task=[Diagnostics.Process]::Start($info)
    try{
        if($Wait){$task.WaitForExit();if($task.ExitCode){throw 'Moonlight no pudo iniciar la transmisión. Confirma el enlace y actualiza la lista.'}}
    }finally{$task.Dispose()}
}
function Get-StreamList110([string]$Address,[switch]$Simple){
    $exe=Get-StreamMoonlight110
    if(!$exe){throw 'Selecciona un cliente Moonlight 5 o posterior.'}
    $cmd='list '+(ConvertTo-StreamHost110 $Address)
    if(!$Simple){$cmd+=' --csv'}
    $info=[Diagnostics.ProcessStartInfo]::new($exe,$cmd)
    $info.WorkingDirectory=[IO.Path]::GetDirectoryName($exe)
    $info.UseShellExecute=$false
    $info.CreateNoWindow=$true
    $info.RedirectStandardOutput=$true
    $info.RedirectStandardError=$true
    $info.StandardOutputEncoding=[Text.Encoding]::Default
    $task=[Diagnostics.Process]::Start($info)
    try{
        $output=$task.StandardOutput.ReadToEndAsync()
        $errors=$task.StandardError.ReadToEndAsync()
        if(!$task.WaitForExit(39000)){
            try{$task.Kill()}catch{}
            throw 'El escritorio no respondió. Se conserva la última lista.'
        }
        $raw=$output.GetAwaiter().GetResult()
        if(!$Simple -and ($raw -notmatch '^Name, ID, ' -and $errors.Result -match 'unknown option|unrecognized option')){
            return Get-StreamList110 $Address -Simple
        }
        if($task.ExitCode -ne 0 -or $raw.Length -gt 4000000 -or [string]::IsNullOrWhiteSpace($raw) -or (!$Simple -and $raw -notmatch '^Name, ID, ')){throw 'Comprueba el PIN, la dirección y el estado de Moonlight. Se conserva la lista anterior.'}
        return $raw
    }finally{$task.Dispose()}
}
function ConvertTo-StreamGames110([string]$Raw,[string]$Client){
    $found=@{}
    $error152='Moonlight devolvió una lista incompleta. Conservamos el catálogo anterior. Vuelve a sincronizar.'
    if([string]::IsNullOrWhiteSpace($Raw) -or $Raw.Length -gt 4000000){throw $error152}
    $lines=$Raw -split '\r?\n'
    $csv=$lines[0] -ceq 'Name, ID, HDR Support, App Collection Game, Hidden, Direct Launch, Boxart URL'
    if(!$csv -and $lines[0] -match '^\s*Name\s*,\s*ID'){throw $error152}
    $pending=[Collections.Generic.List[object]]::new()
    for($k=[int]$csv;$k -lt $lines.Count;$k++){
        $line=$lines[$k]
        if([string]::IsNullOrWhiteSpace($line)){continue}
        $art='';$label=$line
        if($csv){
            if($line -cnotmatch '^"((?:[^"]|"")*)",[0-9]+,(?:true|false),(?:true|false),(true|false),(?:true|false),"((?:[^"]|"")*)"$'){throw $error152}
            if($Matches[2] -eq 'true'){continue}
            $label=$Matches[1]
            $art=$Matches[3]
        }
        $entry=Get-StreamMatch110 $label
        if(!$entry){
            if($label -match '^\s*"?Luma\s*-'){throw $error152}
            continue
        }
        if($found[$entry.id] -or $found.Count -ge 500){throw 'Lista duplicada o demasiado grande.'}
        $found[$entry.id]=$true
        $pending.Add([pscustomobject]@{entry=$entry;art=$art})
    }
    # Validate the complete response before replacing even one cached image.
    foreach($item in $pending){
        $entry=$item.entry;$label=$entry.app;$art=$item.art
        $cover=''
        if($art -cmatch '^file:///[a-zA-Z]:/'){
            $uri=[uri]$art
            if($uri.IsFile -and !$uri.IsUnc){
                $base=if([IO.File]::Exists((Join-Path ([IO.Path]::GetDirectoryName($Client)) 'portable.dat'))){Join-Path ([IO.Path]::GetDirectoryName($Client)) 'boxart'}else{Join-Path $env:LOCALAPPDATA 'Moonlight Game Streaming Project\Moonlight\cache\boxart'}
                $cover=Save-StreamCover110 $uri.LocalPath $base $entry.id
            }
        }
        [pscustomobject]@{id=$entry.id;name=$entry.name;platform='Streaming';app=$entry.app;cover=$cover}
    }
}
function Get-LinkReport152([int[]]$Times){
    if($Times.Count -ne 6){throw 'Faltan mediciones de red.'}
    $good=@($Times|Where-Object {$_ -ge 0}|Sort-Object)
    if(!$good.Count){return [pscustomobject]@{suggestion='';label='Sin respuesta a ping. Comprueba el enlace con Guardar y sincronizar.'}}
    $median=$good[[Math]::Floor($good.Count/2)]
    $spread=$good[-1]-$good[0]
    $preset=if($good.Count -lt 6 -or $median -gt 28 -or $spread -gt 18){'Travel'}elseif($median -gt 9 -or $spread -gt 7){'Balance'}else{'Detail'}
    $name=@{Travel='Ahorro';Balance='Equilibrado';Detail='Detalle'}[$preset]
    [pscustomobject]@{suggestion=$preset;label="$median ms · $($good.Count)/6 respuestas · Variación $spread ms. Prueba $name."}
}
function Measure-Stream152([string]$Address){
    $ip=[Net.IPAddress]::Parse((ConvertTo-StreamHost110 $Address).Split(':')[0])
    $ping=[Net.NetworkInformation.Ping]::new()
    try{
        $times=foreach($n in 1..6){
            try{
                $sample=$ping.Send($ip,650)
                if($sample.Status -eq 'Success'){[int]$sample.RoundtripTime}else{-1}
            }catch{-1}
            if($n -lt 6){Start-Sleep -Milliseconds 130}
        }
        Get-LinkReport152 $times
    }finally{$ping.Dispose()}
}
function Sync-Stream110 {
    $profile=Get-StreamProfile110
    $address=ConvertTo-StreamHost110 $profile.address
    $raw=Get-StreamList110 $address
    $games=@(ConvertTo-StreamGames110 $raw (Get-StreamMoonlight110))
    if((Get-StreamProfile110).address -cne $address){throw 'El escritorio cambió mientras se consultaba la lista.'}
    $file=Join-Path $LumaStreamRoot 'stream.json'
    $next=[ordered]@{version=1;address=$address;games=$games}
    if([IO.File]::Exists($file)){
        $old=Read-StreamJson110 $file
        if(($old|ConvertTo-Json -Depth 8 -Compress) -ceq ($next|ConvertTo-Json -Depth 8 -Compress)){return $games.Count}
    }
    Write-StreamJson110 $file $next
    return $games.Count
}
function Start-StreamGame110([string]$Token){
    $profile=Get-StreamProfile110
    $catalog=Read-StreamJson110 (Join-Path $LumaStreamRoot 'stream.json')
    if($catalog.address -cne $profile.address -or $catalog.version -ne 1){throw 'Actualiza la biblioteca de esta PC.'}
    $row=@($catalog.games|Where-Object id -CEQ $Token)
    if($row.Count -ne 1){throw 'El juego no figura en esta biblioteca.'}
    Start-StreamClient110 (Get-StreamArguments110 $profile $row[0] $Token) -Wait
}
if($Action -eq 'Verify'){return}
try{
    switch($Action){
        'Install' {Install-Stream110 $Edition}
        'Status' {if($Edition -eq 'desktop'){Get-StreamServer110|Select-Object name,port,active,custom}else{[pscustomobject]@{name='Moonlight';installed=[bool](Get-StreamMoonlight110);configured=[bool](Get-StreamProfile110).address}}}
        'Launch' {if($Edition -ne 'handheld'){throw 'Solo para el cliente.'};Start-StreamGame110 $Id}
        'Refresh' {if($Edition -ne 'handheld' -or !(Get-StreamProfile110).address){return};Sync-Stream110}
        'Measure' {if($Edition -ne 'handheld'){throw 'Solo para el cliente.'};Measure-Stream152 $Id}
        'Configure' {. (Join-Path $PSScriptRoot 'Stream110Panel.ps1');Show-StreamPanel110 $Edition}
    }
}catch{
    if($Action -eq 'Configure' -and !(Get-Variable LumaPage116 -ValueOnly -ErrorAction SilentlyContinue)){
        Add-Type -AssemblyName PresentationFramework
        [void][Windows.MessageBox]::Show($_.Exception.Message,'Luma · Streaming','OK','Warning')
    }
    throw
}
