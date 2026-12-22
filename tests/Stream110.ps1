# Isolated streaming tests. No downloads, network, services, GameStream sessions or user profiles.
[CmdletBinding()]
param([switch]$WithWpf)
$ErrorActionPreference='Stop'
. "$PSScriptRoot\..\installer\Stream110.ps1" -Action Verify
$script:Checks110=0
function Assert-Stream110([bool]$Condition,[string]$Message){if(!$Condition){throw $Message};$script:Checks110++}
function Deny-Stream110([scriptblock]$Test,[string]$Message){
    $ok=$false
    try{$null=& $Test}catch{$ok=$true}
    Assert-Stream110 $ok $Message
}
$home110=[IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\')
$root110=Join-Path $home110 ('luma-stream-test-'+[guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($root110)
try{
    $LumaStreamRoot=$root110
    $LumaPlaynite=Join-Path $root110 'Playnite.FullscreenApp.exe'
    $LumaShelf=Join-Path $root110 'library.json'
    $apps=Join-Path $root110 'apps.json'
    $context=[pscustomobject]@{active=$true;name='Sunshine';port=47989;custom=$false;file=$apps}
    $ProfileFile=Join-Path $root110 'stream-client.json'
    $Manifest=Join-Path $root110 'stream.json'
    $MoonlightExe=Join-Path $root110 'Moonlight-6.2.0\Moonlight.exe'
    [IO.File]::WriteAllText($LumaPlaynite,'fixture only')
    $g='cf3fb5ed-7c66-4c4f-b3ef-eb98f8e8e97c'
    $stub=[pscustomobject]@{name='Demo 2, carreras';source='Demo';installed=$true;id=$g}
    Write-StreamJson110 $LumaShelf @{version=1;games=@(
        $stub
        @{id=[guid]::NewGuid().ToString();name='Off';installed=$false}
        @{id=[guid]::NewGuid().ToString();name='Progress';installed=$true;downloading=$true}
        @{id=[guid]::NewGuid().ToString();name='External';installed=$true;platform='Streaming'}
        @{id='bad';name='Bad';installed=$true}
    )}
    $games=@(Get-StreamLocal110 $LumaShelf)
    Assert-Stream110 ($games.Count -eq 1 -and $games[0].id -eq $g) 'Ready, valid local games only'
    $safe=Get-StreamTitle110 'Éxito "Q" $VAR %PATH% | --bitrate 500' $g
    Assert-Stream110 ((Get-StreamMatch110 $safe).name -ceq 'Éxito "Q" $VAR %PATH% | --bitrate 500' -and $safe -notmatch '["%$|]') 'Portable command-safe names'
    $international=Get-StreamTitle110 'Pokémon™ · マリオ + 🛸' $g
    Assert-Stream110 ((Get-StreamMatch110 $international).name -ceq 'Pokémon™ · マリオ + 🛸') 'Unicode round trip'
    Assert-Stream110 (!(Get-StreamMatch110 'Luma - ~000A [cf3fb5ed7c664c4f]')) 'Encoded line break'
    Assert-Stream110 ((Get-StreamClientMajor110 '\\server\Moonlight.exe') -eq 0) 'No network executable'
    $token=(Get-StreamMatch110 $games[0].app).id
    Assert-Stream110 ($token -ceq 'scf3fb5ed7c664c4f') 'Identity from GUID'
    foreach($x in '192.168.1.22:50489','10.0.0.1','172.16.100.25','172.31.0.20:12345'){
        Assert-Stream110 ((ConvertTo-StreamHost110 $x) -ceq $x) "LAN $x"
    }
    Assert-Stream110 ((ConvertTo-StreamHost110 '10.2.1.8:47989') -ceq '10.2.1.8') 'Standard port'
    foreach($x in 'localhost','::1','127.0.0.1','https://192.168.1.2/','-help','0.0.0.0','169.254.1.1','10.1','192.168.50.20:65535','192.168.1.5 --fps 30','10.0.01.010','172.32.10.1','1.1.1.1','10.0.0.400'){
        Deny-Stream110 {ConvertTo-StreamHost110 $x} "Unexpected host $x"
    }
    $external=[ordered]@{name='Desktop';detached=@('untouched');'allow-client-commands'=$false}
    Write-StreamJson110 $apps @{apps=@($external);env=@{value='Q'};host_uuid='not-exported'}
    $initial=(Get-FileHash -LiteralPath $apps).Hash
    Set-StreamLibrary110 $context $games $initial $LumaPlaynite
    $doc=Read-StreamJson110 $apps
    Assert-Stream110 ($doc.apps.Count -eq 2 -and $doc.env.value -ceq 'Q' -and $doc.host_uuid -eq 'not-exported') 'External server state preserved'
    Assert-Stream110 ($doc.apps[0].detached[0] -eq 'untouched') 'Other app preserved'
    Assert-Stream110 (Test-StreamOwned110 $doc.apps[1]) 'Our game ownership'
    Assert-Stream110 ($doc.apps[1].detached[0] -ceq ('"'+$LumaPlaynite+'" --startfullscreen --hidesplashscreen --start '+$g)) 'No game data became a command'
    Assert-Stream110 (!$doc.apps[1].elevated -and !$doc.apps[1].'allow-client-commands') 'No privileged commands'
    $backup=Get-ChildItem -LiteralPath $root110 -Filter 'apps.json.luma-*.bak'
    Assert-Stream110 ((Get-FileHash -LiteralPath $backup.FullName).Hash -eq $initial) 'Exact backup'
    Deny-Stream110 {Set-StreamLibrary110 $context @() $initial $LumaPlaynite} 'Reject external changes while editor is open'
    Set-StreamLibrary110 $context $games (Get-FileHash -LiteralPath $apps).Hash $LumaPlaynite
    Assert-Stream110 ((Read-StreamJson110 $apps).apps.Count -eq 2) 'No duplicates on re-save'
    Set-StreamLibrary110 $context @() (Get-FileHash -LiteralPath $apps).Hash $LumaPlaynite
    Assert-Stream110 ((Read-StreamJson110 $apps).apps.Count -eq 1) 'Remove only opted-in titles'
    $context.custom=$true
    Deny-Stream110 {Set-StreamLibrary110 $context $games (Get-FileHash -LiteralPath $apps).Hash $LumaPlaynite} 'Reject custom apps file'
    $context.custom=$false
    $profile=Get-StreamProfile110
    $profile.address='192.168.1.2:50489'
    $profile.overlay=$true
    Write-StreamJson110 $ProfileFile $profile
    $header='Name, ID, HDR Support, App Collection Game, Hidden, Direct Launch, Boxart URL'
    $csv=@($header,'"Desktop",123,false,false,false,false,"qrc:/res/no_app_image.png"',('"'+$games[0].app+'",23,false,false,false,false,"qrc:/res/no_app_image.png"'),'"Luma - Ignored [1234567890abcdef]",1,false,false,true,false,"qrc:/res/no_app_image.png"') -join [Environment]::NewLine
    $rows=@(ConvertTo-StreamGames110 $csv $MoonlightExe)
    Assert-Stream110 ($rows.Count -eq 1 -and $rows[0].id -ceq $token -and $rows[0].platform -ceq 'Streaming') 'Moonlight 6.2 CSV, hidden apps and comma in title'
    $simple=@(ConvertTo-StreamGames110 ($games[0].app+[Environment]::NewLine+'Playnite') $MoonlightExe)
    Assert-Stream110 ($simple.Count -eq 1 -and $simple[0].name -ceq $stub.name) 'Plain list support'
    Deny-Stream110 {ConvertTo-StreamGames110 ($games[0].app+[Environment]::NewLine+$games[0].app) $MoonlightExe} 'Duplicate IDs'
    $line=Get-StreamArguments110 $profile $rows[0] $token
    Assert-Stream110 ($line.StartsWith('stream 192.168.1.2:50489 "Luma - Demo 2, carreras [cf3fb5ed7c664c4f]" --resolution 1280x800 --fps 60 --bitrate 15000')) 'Typed launch command'
    Assert-Stream110 ($line.Contains(' --performance-overlay') -and $line.Contains(' --no-hdr')) 'Statistics and HDR'
    $auto=$profile.PSObject.Copy()
    $auto|Add-Member -NotePropertyName adaptive -NotePropertyValue $true
    $auto.resolution='1920x1080';$auto.fps=120;$auto.mbps=30
    $low=Resolve-StreamQuality127 $auto 20 $true 300
    Assert-Stream110 ($low.resolution -eq '1280x720' -and $low.mbps -eq 8 -and $low.fps -eq 60) 'Low battery'
    $medium=Resolve-StreamQuality127 $auto 90 $true 400
    Assert-Stream110 ($medium.resolution -eq '1280x800' -and $medium.mbps -eq 15) 'Unplugged'
    Assert-Stream110 ((Resolve-StreamQuality127 $auto -1 $false 54).mbps -eq 8) 'Low link speed'
    Assert-Stream110 ((Resolve-StreamQuality127 $auto -1 $false 0).mbps -eq 30 -and $auto.fps -eq 120) 'Unmodified on AC with no link data'
    $auto.mbps=3;$auto.fps=30;$auto.resolution='1280x720'
    $tiny=Resolve-StreamQuality127 $auto 80 $true 300
    Assert-Stream110 ($tiny.mbps -eq 3 -and $tiny.fps -eq 30 -and $tiny.resolution -eq '1280x720') 'Never increase a user limit'
    Deny-Stream110 {Get-StreamArguments110 $profile $rows[0] 'x1234'} 'Reject mismatched game ID'
    $bad=$profile.PSObject.Copy()
    $bad.codec='auto --bitrate 70000'
    Deny-Stream110 {Get-StreamOptions110 $bad} 'Reject option injection'
    $bad.codec='HEVC';$bad.mbps=500
    Deny-Stream110 {Get-StreamOptions110 $bad} 'Reject unsupported bitrate'
    $bad.mbps=25;$bad.fps=15
    Deny-Stream110 {Get-StreamOptions110 $bad} 'Reject unsupported fps'
    Assert-Stream110 ((Save-StreamCover110 $LumaPlaynite (Join-Path $root110 'covers') $token) -ceq '') 'Reject images outside cover root'
    function Get-StreamMoonlight110 {return $MoonlightExe}
    function Get-StreamList110 {param($Address) return $csv}
    function Start-StreamClient110 {param([string]$Parameters,[switch]$Wait) $script:StreamTestLine=$Parameters;$script:StreamTestWait=$Wait.IsPresent}
    Assert-Stream110 ((Sync-Stream110) -eq 1) 'Save remote games manifest'
    $stamp=[IO.File]::GetLastWriteTimeUtc($Manifest)
    Assert-Stream110 ((Sync-Stream110) -eq 1 -and [IO.File]::GetLastWriteTimeUtc($Manifest) -eq $stamp) 'Skip identical catalog'
    Start-StreamGame110 $token
    Assert-Stream110 ($script:StreamTestLine -ceq $line -and $script:StreamTestWait) 'Wait for Moonlight when launched from Playnite'
    $before=(Get-FileHash -LiteralPath $Manifest).Hash
    $original=$csv
    foreach($broken in @($original.Substring(0,$original.Length-4),($original -replace 'Boxart URL','Boxart URL, Foobar'),($original -replace '23,false','23,invalid'),($original+[Environment]::NewLine+'"Luma - broken",42,false,false,false,false,""'))){
        $csv=$broken
        Deny-Stream110 {Sync-Stream110} 'Incomplete or unsupported list'
        Assert-Stream110 ((Get-FileHash -LiteralPath $Manifest).Hash -eq $before) 'Preserve old list on incomplete response'
    }
    $csv=$header+[Environment]::NewLine
    Assert-Stream110 ((Sync-Stream110) -eq 0 -and (Read-StreamJson110 $Manifest).games.Count -eq 0) 'Valid empty catalog'
    $csv=$original
    Assert-Stream110 ((Sync-Stream110) -eq 1) 'Repopulate'
    Assert-Stream110 ((Get-LinkReport152 @(3,4,5,7,8,6)).suggestion -ceq 'Detail') 'Local link'
    Assert-Stream110 ((Get-LinkReport152 @(10,11,14,12,9,15)).suggestion -ceq 'Balance') 'Moderate delay'
    Assert-Stream110 ((Get-LinkReport152 @(1,2,3,-1,9,11)).suggestion -ceq 'Travel') 'Lost response'
    Assert-Stream110 (!(Get-LinkReport152 @(-1,-1,-1,-1,-1,-1)).suggestion) 'Unknown delay'
    Deny-Stream110 {Measure-Stream152 'example.org'} 'Reject non-local address before test'
    function Get-StreamList110 {throw 'fixture offline'}
    Deny-Stream110 {Sync-Stream110} 'Offline'
    Assert-Stream110 ((Get-FileHash -LiteralPath $Manifest).Hash -eq $before) 'Offline manifest retained'
    $profile.address='10.1.1.1'
    Write-StreamJson110 $ProfileFile $profile
    Deny-Stream110 {Start-StreamGame110 $token} 'Changed PC requires refresh'
    if($WithWpf){
        . "$PSScriptRoot\..\installer\Stream110Panel.ps1"
        function Get-StreamServer110 {return $context}
        $server=Show-StreamPanel110 desktop -Probe
        $client=Show-StreamPanel110 handheld -Probe
        Assert-Stream110 ($server.Ready -and $server.Rows -eq 1) 'Desktop panel'
        Assert-Stream110 ($client.Ready -and $client.Display -eq '1280x800') 'Handheld panel'
    }
    "PASS Stream 11 · $script:Checks110 checks, host catalog, Moonlight list, launch, backup and permissions"
}finally{
    $clean=(Resolve-Path -LiteralPath $root110).Path
    if([IO.Path]::GetDirectoryName($clean) -eq $home110 -and [IO.Path]::GetFileName($clean) -match '^luma-stream-test-[0-9a-f]{32}$'){
        Remove-Item -LiteralPath $clean -Recurse -Force
    }
}
