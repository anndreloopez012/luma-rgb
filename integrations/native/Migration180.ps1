#requires -Version 7.0
# Offline transaction engine. The root is intentionally not a parameter.
# The only shortcut this experiment can replace lives inside its own lab.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('\A[a-f0-9]{32}\z')][string]$Trial,
    [Parameter(Mandatory)][ValidateSet('Try','Recover','Restore')][string]$Action,
    [hashtable]$Expected,
    [scriptblock]$CheckWindow
)
$ErrorActionPreference='Stop'
if(!$IsWindows){throw 'Windows lab only'}
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$root="$repo\build\migration-180\$Trial"
$old="$root\Legacy"
$new="$root\Native"
$boot="$root\Startup\Luma Consola.lnk"
$receipt="$root\switch.json"
$ready="$root\verified.txt"
$required='Luma.exe LumaUpdate.exe SharpDX.dll SharpDX.Direct3D11.dll SharpDX.DXGI.dll NAudio.dll QRCoder.dll Microsoft.Web.WebView2.Core.dll Microsoft.Web.WebView2.Wpf.dll WebView2Loader.dll'.Split(' ')

function Assert-Path180([string]$Path){
    $item=Get-Item -LiteralPath $Path -Force
    if($item.FullName -ine $Path -or $item.Attributes -band [IO.FileAttributes]::ReparsePoint){
        throw 'Unexpected migration path'
    }
    if(!$item.PSIsContainer -and $item.LinkType){throw 'Linked files are not accepted'}
}
function Get-Digest180([string]$Path){
    Assert-Path180 $Path
    (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash
}
function Publish-Record180([string]$Path,[string]$Text){
    $temp="$Path."+[guid]::NewGuid().ToString('N')+'.tmp'
    $stream=[IO.File]::Open($temp,'CreateNew','Write','None')
    try{
        $bytes=[Text.Encoding]::UTF8.GetBytes($Text)
        $stream.Write($bytes,0,$bytes.Length)
        $stream.Flush($true)
    }finally{$stream.Dispose()}
    [IO.File]::Move($temp,$Path)
}
function Read-Receipt180 {
    Assert-Path180 $receipt
    if((Get-Item -LiteralPath $receipt).Length -gt 4096){throw 'Invalid transaction size'}
    $record=[IO.File]::ReadAllText($receipt)|ConvertFrom-Json -AsHashtable
    if($record.trial -cne $Trial -or $record.before -notmatch '^[A-F0-9]{64}$' -or
        $record.after -notmatch '^[A-F0-9]{64}$' -or $record.before -eq $record.after -or
        $record.payload.Count -ne $required.Count -or $record.original -notmatch '^[A-F0-9]{64}$' -or
        $record.launcher -notmatch '^[A-F0-9]{64}$' -or $record.deck -isnot [bool]){throw 'Invalid transaction'}
    $record
}
function Switch-Link180([string]$Source,[string]$Backup,[string]$From,[string]$To){
    if((Test-Path -LiteralPath $Backup) -or (Get-Digest180 $Source) -ne $To -or (Get-Digest180 $boot) -ne $From){
        throw 'Shortcut changed before replacement'
    }
    [IO.File]::Replace($Source,$boot,$Backup)
    # A non-cooperating shortcut editor might win the race between the last
    # hash and ReplaceFile. Check the file actually displaced, not a copy.
    if((Get-Digest180 $Backup) -ne $From){
        if((Get-Digest180 $boot) -eq $To){
            [IO.File]::Replace($Backup,$boot,"$root\rejected-"+[guid]::NewGuid().ToString('N')+'.lnk')
        }
        throw 'Preserved a concurrent startup edit'
    }
    if((Get-Digest180 $boot) -ne $To){throw 'Startup changed after replacement'}
}
function Restore-Startup180([bool]$Automatic){
    if(!(Test-Path -LiteralPath $receipt)){return 'Untouched'}
    $record=Read-Receipt180
    $current=Get-Digest180 $boot
    if($current -eq $record.before){return 'Original'}
    if($current -ne $record.after){throw 'The startup shortcut was edited externally. Preserving both copies.'}
    if($Automatic -and (Test-Path -LiteralPath $ready)){
        Assert-Path180 $ready
        if((Get-Item -LiteralPath $ready).Length -eq 64 -and [IO.File]::ReadAllText($ready) -ceq (Get-Digest180 $receipt)){
            # Do not roll back player changes. Only the executable payload is
            # expected to remain identical across a restart.
            $healthy=$true
            try{
                Assert-Path180 $new
                foreach($name in $required){
                    if((Get-Digest180 "$new\$name") -ne $record.payload[$name]){$healthy=$false;break}
                }
            }catch{$healthy=$false}
            if($healthy){return 'Verified'}
        }
    }
    if((Get-Digest180 "$root\previous.lnk") -ne $record.before){throw 'Damaged startup backup'}
    if((Get-Digest180 "$old\Luma.exe") -ne $record.original){throw 'Original executable changed, refusing automatic redirect'}
    if($record.deck){
        Assert-Path180 "$old\Integraciones"
        Assert-Path180 "$old\Integraciones\Playnite"
        if((Get-Digest180 "$old\Integraciones\Playnite\LumaInicio.exe") -ne $record.launcher){throw 'Legacy launcher changed'}
    }
    # Keep the backup even after undo. A later retry is idempotent.
    $restore="$root\"+[guid]::NewGuid().ToString('N')+'.lnk'
    [IO.File]::Copy("$root\previous.lnk",$restore)
    Switch-Link180 $restore "$restore.displaced" $record.after $record.before
    'Restored'
}
function Copy-Profiles180 {
    $preview="$new\Preview"
    [void][IO.Directory]::CreateDirectory($preview)
    # Never copy Hub credentials, network identity, executables, game data,
    # console export paths or per-device settings into the new application.
    $names=[ordered]@{'players.json'=$null}
    foreach($i in 1..8){
        $names["player-$i.json"]=if($i -eq 1){'biblioteca-local159.json'}elseif($i -le 4){"jugador-$i-160.json"}
        $names["collections-$i.json"]=$null
    }
    foreach($name in $names.Keys){
        $paths=@("$old\Preview\$name")
        if($names[$name]){$paths+="$old\Hub\Local\$($names[$name])"}
        foreach($source in $paths){
            if(!(Test-Path -LiteralPath $source)){continue}
            $hash=Get-Digest180 $source
            if((Get-Item -LiteralPath $source).Length -gt $(if($name -eq 'players.json'){4096}elseif($name.StartsWith('collections-')){900000}else{1MB})){
                throw 'Profile exceeds native limits'
            }
            $profile=[IO.File]::ReadAllText($source)|ConvertFrom-Json -AsHashtable -Depth 12
            if($profile -isnot [System.Collections.IDictionary]){throw 'Invalid profile'}
            if($name -eq 'players.json'){
                if($profile.seat -notin (0..7) -or $profile.avatars.Count -ne 8 -or
                    $profile.localOnly.Count -ne 8 -or $profile.favoritesFirst.Count -ne 8 -or
                    ($null -ne $profile.intro -and $profile.intro -notin (0..2)) -or
                    @($profile.avatars | Where-Object {$_ -notin (0..7)}).Count){throw 'Invalid player preferences'}
            }elseif($name -match '^collections-(\d)\.json$'){
                if($profile.version -ne 1 -or $profile.seat -ne ([int]$Matches[1]-1)){throw 'Collection owner mismatch'}
                foreach($field in 'modes','progress'){
                    $limit=if($field -eq 'modes'){3}else{2}
                    $marks=$profile[$field]
                    if($marks -isnot [System.Collections.IDictionary] -or $marks.Count -gt 20000){throw 'Invalid collection'}
                    foreach($key in $marks.Keys){
                        if([string]::IsNullOrWhiteSpace($key) -or $key.Length -gt 160 -or $key -match '\p{Cc}' -or
                            $marks[$key] -notin (1..$limit)){throw 'Invalid collection mark'}
                    }
                }
            }else{
                if($profile.favorites -isnot [array] -or $profile.recent -isnot [array] -or $profile.recent.Count -gt 256 -or
                    $profile.history -isnot [System.Collections.IDictionary] -or $profile.history.Count -gt 20000){
                    throw 'Invalid player history'
                }
                foreach($key in ($profile.favorites+$profile.recent)){
                    if($key -isnot [string] -or $key.Length -gt 144 -or !$key){throw 'Invalid game identifier'}
                }
                foreach($field in 'played160','last160','history'){
                    if(!$profile.Contains($field)){continue}
                    $map=$profile[$field]
                    if($map -isnot [System.Collections.IDictionary] -or $map.Count -gt 20000){throw 'Invalid player data'}
                    foreach($key in $map.Keys){
                        if($key.Length -gt 144 -or $null -eq $map[$key]){throw 'Invalid history entry'}
                        if($field -eq 'played160' -and ($map[$key] -lt 0 -or $map[$key] -gt 3155760000L)){throw 'Invalid playtime'}
                    }
                }
            }
            $dest="$preview\$name"
            if(!(Test-Path -LiteralPath $dest)){[IO.File]::Copy($source,$dest)}
            if((Get-Digest180 $dest) -ne $hash){throw 'Conflicting profile versions'}
            $originals[$source]=$hash
        }
    }
    $slot="$old\Hub\Local\jugador-activo160.txt"
    if(!(Test-Path -LiteralPath "$preview\players.json") -and (Test-Path -LiteralPath $slot)){
        $originals[$slot]=Get-Digest180 $slot
        if((Get-Item -LiteralPath $slot).Length -gt 12){throw 'Bad active player'}
        $seat=[IO.File]::ReadAllText($slot).Trim()
        if($seat -notmatch '^[0-3]$'){throw 'Bad active player'}
        $defaults=@{seat=[int]$seat;avatars=@(0..7);favoritesFirst=@($false)*8;localOnly=@($false)*8}
        Publish-Record180 "$preview\players.json" ($defaults|ConvertTo-Json -Compress)
    }
}
function Confirm-Inputs180 {
    foreach($source in $originals.Keys){
        if((Get-Digest180 $source) -ne $originals[$source]){throw 'The original changed during the trial'}
    }
    foreach($name in $required){
        if((Get-Digest180 "$new\$name") -ne $Expected[$name]){throw 'Native payload changed'}
    }
}
foreach($path in "$repo\build","$repo\build\migration-180",$root,"$root\Startup",$old,"$root\owner.txt"){
    Assert-Path180 $path
}
if([IO.File]::ReadAllText("$root\owner.txt") -cne $Trial){throw 'Not a migration lab'}
$lockPath="$root\switch.lock"
if(Test-Path -LiteralPath $lockPath){Assert-Path180 $lockPath}
$lock=[IO.File]::Open($lockPath,'OpenOrCreate','ReadWrite','None')
try{
    if($Action -ne 'Try'){return Restore-Startup180 ($Action -eq 'Recover')}
    if(Test-Path -LiteralPath $receipt){return Restore-Startup180 $true}
    if(!$CheckWindow -or !$Expected){throw 'Expected a window probe and the verified build manifest'}
    foreach($path in "$old\Hub","$old\Hub\Local","$old\Preview","$old\Integraciones","$old\Integraciones\Playnite"){
        if(Test-Path -LiteralPath $path){Assert-Path180 $path}
    }
    Assert-Path180 "$root\Payload"
    if(Test-Path -LiteralPath $new){throw 'Never reuse a partial native directory'}
    if((Get-ChildItem -LiteralPath "$root\Startup" -Force | Where-Object Name -ne 'Luma Consola.lnk')){
        throw 'Other startup entries require explicit review'
    }
    $before=Get-Digest180 $boot
    $shell=New-Object -ComObject WScript.Shell
    $link=$shell.CreateShortcut($boot)
    if(!(($link.TargetPath -ieq "$old\Integraciones\Playnite\LumaInicio.exe" -and $link.Arguments -ceq '--inicio') -or
        ($link.TargetPath -ieq "$old\Luma.exe" -and $link.Arguments -ceq '--biblioteca-luma'))){throw 'Unrecognized startup shortcut'}
    $originals=@{}
    foreach($file in "$old\Luma.exe",$link.TargetPath){$originals[$file]=Get-Digest180 $file}
    $legacy=$link.TargetPath
    if($Expected.Count -ne $required.Count){throw 'Invalid candidate manifest'}
    [void](New-Item -ItemType Directory -Path $new)
    foreach($name in $required){
        $file="$root\Payload\$name"
        if((Get-Digest180 $file) -ne $Expected[$name]){throw 'Payload checksum mismatch'}
        [IO.File]::Copy($file,"$new\$name")
    }
    Copy-Profiles180
    Confirm-Inputs180
    $next="$root\candidate.lnk"
    if((Test-Path -LiteralPath $next) -or (Test-Path -LiteralPath "$root\previous.lnk")){throw 'Unexpected shortcut in lab'}
    $link=$shell.CreateShortcut($next)
    $link.TargetPath="$new\Luma.exe";$link.WorkingDirectory=$new;$link.Arguments='--biblioteca-luma';$link.Save()
    $after=Get-Digest180 $next
    $record=@{trial=$Trial;before=$before;after=$after;payload=$Expected;original=$originals["$old\Luma.exe"]
        launcher=$originals[$legacy];deck=($legacy -ine "$old\Luma.exe")}
    Publish-Record180 $receipt ($record|ConvertTo-Json -Depth 4 -Compress)
    try{
        # ReplaceFile keeps the old bytes as a backup in the same operation.
        Switch-Link180 $next "$root\previous.lnk" $before $after
        $current=$shell.CreateShortcut($boot)
        if($current.TargetPath -ine "$new\Luma.exe" -or $current.WorkingDirectory -ine $new -or $current.Arguments -cne '--biblioteca-luma'){
            throw 'Unexpected startup target'
        }
        $answer=& $CheckWindow $current.TargetPath $current.Arguments
        if($answer -isnot [bool] -or !$answer){throw 'Native window did not respond'}
        Confirm-Inputs180
        if((Get-Digest180 $boot) -ne $after){throw 'Startup edited during test'}
        Publish-Record180 $ready (Get-Digest180 $receipt)
        'Verified'
    }catch{
        [void](Restore-Startup180 $true)
        throw
    }
}finally{$lock.Dispose()}
