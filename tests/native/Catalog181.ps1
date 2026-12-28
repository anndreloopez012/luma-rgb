#requires -Version 7.0
# Test in fresh private directories. The optional real-data pass takes one
# read-only snapshot of the user's explicit Luma export and approved artwork.
[CmdletBinding()]
param(
    [ValidatePattern('^[A-Za-z0-9_-]+$')][string]$BuildName='classic',
    [string]$PosterCache,
    [switch]$LocalSnapshot,
    [switch]$LibraryDetails,
    [switch]$ClientAwards,
    [switch]$RequireAllCovers
)
$ErrorActionPreference='Stop'
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$engine=Join-Path $repo 'integrations\native\Catalog181.ps1'
$built=Join-Path $repo "build\$BuildName"
$parent=Join-Path $repo 'build\laboratorio'
function Test-Plain181([string]$Path){
    $item=Get-Item -LiteralPath $Path -Force
    while($null -ne $item){
        if($item.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Linked test path refused'}
        if($item.PSIsContainer){$item=$item.Parent}else{$item=$item.Directory}
    }
}
function Assert-Catalog181($Value,[string]$Name){
    if(!$Value){throw "Failed $Name"}
    Write-Host "PASS $Name"
}
$owned=[Collections.Generic.List[string]]::new()
function New-Stage181 {
    $target=Join-Path $parent ('luma-test-'+[guid]::NewGuid().ToString('N'))
    [void](New-Item -ItemType Directory -Path $target)
    Test-Plain181 $target
    $owned.Add($target)
    foreach($name in 'Luma.exe','Luma.Native.exe','NAudio.dll','QRCoder.dll','SharpDX.dll','SharpDX.Direct3D11.dll','SharpDX.DXGI.dll',
        'Microsoft.Web.WebView2.Wpf.dll','Microsoft.Web.WebView2.Core.dll','WebView2Loader.dll'){
        Test-Plain181 "$built\$name"
        [IO.File]::Copy("$built\$name","$target\$name")
    }
    return $target
}
Test-Plain181 $built
if(!(Test-Path -LiteralPath $parent)){[void][IO.Directory]::CreateDirectory($parent)}
Test-Plain181 $parent
try {
$stage=New-Stage181
$src=Join-Path $stage 'Snapshot'
foreach($part in 'Console','Hub\Local','Modules'){[void][IO.Directory]::CreateDirectory("$src\$part")}
if($LocalSnapshot){
    $old=Join-Path $env:LOCALAPPDATA 'LumaPC'
    foreach($file in 'Console\library.json','Console\players120.json','Modules\emulators.json','Hub\Local\biblioteca-local159.json',
        'Hub\Local\jugador-activo160.txt','Hub\Local\jugador-2-160.json','Hub\Local\jugador-3-160.json','Hub\Local\jugador-4-160.json'){
        if(!(Test-Path -LiteralPath "$old\$file")){continue}
        Test-Plain181 "$old\$file"
        if((Get-Item -LiteralPath "$old\$file").Length -gt 16MB){throw 'Oversized source'}
        [IO.File]::Copy("$old\$file","$src\$file")
    }
}else{
    $first='11111111-1111-1111-1111-111111111111'
    $other='22222222-2222-2222-2222-222222222222'
    $private='Test-Credential-Not-Copied'
    # Only a label and a tiny local image. No game file or console material.
    $consoleId='switch_0123456789abcdef01234567'
    $digest=[Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes('LumaCollections.60.Luma110.emulators.'+$consoleId))
    $consoleGuid=[guid]::new([byte[]]$digest[0..15]).ToString('D')
    $folder="$src\Modules\EmuData\Covers"
    [void][IO.Directory]::CreateDirectory($folder)
    Add-Type -AssemblyName System.Drawing
    $lamp=[System.Drawing.Bitmap]::new(64,96)
    try{
        $lamp.SetPixel(2,2,[System.Drawing.Color]::Aqua)
        $lamp.Save("$folder\$consoleId.catalog.png",[System.Drawing.Imaging.ImageFormat]::Png)
    }finally{$lamp.Dispose()}
    $label=@{id=$consoleId;cover="$env:LOCALAPPDATA\LumaPC\Modules\EmuData\Covers\$consoleId.catalog.png"}
    @{games=@($label)}|ConvertTo-Json -Depth 6|Set-Content -LiteralPath "$src\Modules\emulators.json" -Encoding utf8
    $games=@(
        @{id=$first;name='Faro';source='Steam';storeId='42';favorite=$true;installed=$true;seconds=600;last='2020-01-01T00:00:00Z';command=$private},
        @{id=$other;name='Ruta';source='GOG';storeId='43';installed=$false;seconds=480;last='2021-01-01T00:00:00Z';total=8;unlocked=-1},
        @{id=$consoleGuid;name='Nube';source='Nintendo Switch';storeId=$consoleId;favorite=$false;installed=$true;seconds=0}
    )
    [void][IO.Directory]::CreateDirectory("$src\Console\Achievements")
    @{Id=$first;Items=@(@{Name='Victoria';DateUnlocked='2021-01-01'},@{Name='Spoiler';IsHidden=$true})}|
        ConvertTo-Json -Depth 6|Set-Content -LiteralPath "$src\Console\Achievements\$first.json"
    @{Id=$other;Items=@(@{Name='Conflicting total'})}|
        ConvertTo-Json -Depth 6|Set-Content -LiteralPath "$src\Console\Achievements\$other.json"
    $team=@{version=1;active=1;players=@(@{avatar=2;pending145=@($other)},@{avatar=3;favorites=@($first);sessions=@{$other=@{seconds=150;last='2022-01-01T00:00:00Z'}}})}
    $hub=@{favorites=@('steam_42');recent=@();history=@{steam_42=@{seconds=900}};last160=@{};played160=@{}}
    $team|ConvertTo-Json -Depth 12|Set-Content -LiteralPath "$src\Console\players120.json" -Encoding utf8
    $hub|ConvertTo-Json -Depth 12|Set-Content -LiteralPath "$src\Hub\Local\biblioteca-local159.json" -Encoding utf8
    $private|Set-Content -LiteralPath "$src\Hub\Local\not-a-profile.txt"
    @{version=1;games=$games}|ConvertTo-Json -Depth 12|Set-Content -LiteralPath "$src\Console\library.json" -Encoding utf8
}
$before=(Get-FileHash -LiteralPath "$src\Console\library.json").Hash
if(($LibraryDetails -or $ClientAwards) -and !$LocalSnapshot){throw 'Local progress needs an explicit local snapshot.'}
$staged=& $engine -SourceRoot $src -StageRoot $stage -PosterCache $PosterCache -ClientAwards:$ClientAwards -LibraryDetails:$LibraryDetails
Write-Host $staged
if(!$LocalSnapshot){
    Assert-Catalog181 ($staged -match 'emulators=1 covers=1 missing-at-source=2') 'canonical emulator image preserved in the archive'
    Assert-Catalog181 ($staged -match 'awards=1 objectives=2 ignored-or-empty=1') 'only matched achievement records survive migration'
}
Assert-Catalog181 ((Get-FileHash -LiteralPath "$src\Console\library.json").Hash -eq $before) 'unchanged source catalogue'
$denied=$false
try{[void](& $engine -SourceRoot $src -StageRoot $stage)}catch{$denied=$true}
Assert-Catalog181 $denied 'no overwrite of an existing profile'
$destination=New-Stage181
$copy=Join-Path $destination 'Preview'
Copy-Item -LiteralPath "$stage\Preview" -Destination $copy -Recurse
$verified=& $engine -StageRoot $destination -VerifyOnly
Assert-Catalog181 ($verified -ceq $staged) 'moved native copy verified without export or previous media directory'
$order=Get-Content -LiteralPath "$copy\player-1.json" -Raw|ConvertFrom-Json -AsHashtable
$legacy=(Get-Content -LiteralPath "$src\Console\library.json" -Raw|ConvertFrom-Json -AsHashtable).games
if($RequireAllCovers){
    # Validate the moved files directly. A store cache could otherwise mask
    # a missing image while the cold and restart UI tests were both passing.
    $images=@(Get-ChildItem -LiteralPath "$copy\Art" -File -Filter '*.image')
    Assert-Catalog181 ($images.Count -eq $legacy.Count -and $staged -match 'missing-at-source=0 ') 'each product has an archived poster'
    Add-Type -AssemblyName System.Drawing
    foreach($file in $images){
        Test-Plain181 $file.FullName
        $stream=[IO.File]::OpenRead($file.FullName)
        try{
            $frame=[Drawing.Image]::FromStream($stream,$false,$true)
            try{
                if($frame.Width -lt 16 -or $frame.Height -lt 16){throw 'Invalid image size'}
            }finally{$frame.Dispose()}
        }finally{$stream.Dispose()}
    }
    Write-Host "PASS $($images.Count) archived posters decoded without external files"
}
$oldTime=($legacy|Measure-Object -Property seconds -Sum).Sum
$newTime=($order.history.Values|Measure-Object -Property seconds -Sum).Sum
Assert-Catalog181 ($newTime -ge $oldTime) 'retained play time, including uninstalled titles'
if($LocalSnapshot){
    Write-Host "Elapsed seconds at source=$oldTime staged=$newTime"
    Push-Location -LiteralPath $destination
    try{
        $csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
        & $csc /nologo /target:exe /platform:x64 /out:DesktopLab.exe (Join-Path $repo 'tests\native\DesktopLab.cs')
        if($LASTEXITCODE){throw 'Desktop harness failed'}
        & .\Luma.Native.exe --lab-inventory
        if($LASTEXITCODE){throw 'Inventory failed'}
        $priorArt=$env:LUMA_LAB_REQUIRE_ART186
        try{
            if($RequireAllCovers){$env:LUMA_LAB_REQUIRE_ART186='1'}
            & .\DesktopLab.exe recovery
            if($LASTEXITCODE){throw 'Private recovery failed'}
        }finally{$env:LUMA_LAB_REQUIRE_ART186=$priorArt}
    }finally{Pop-Location}
}else{
    $guest=Get-Content -LiteralPath "$copy\player-2.json" -Raw|ConvertFrom-Json -AsHashtable
    $players=Get-Content -LiteralPath "$copy\players.json" -Raw|ConvertFrom-Json -AsHashtable
    $marks=Get-Content -LiteralPath "$copy\collections-1.json" -Raw|ConvertFrom-Json -AsHashtable
    Assert-Catalog181 ($order.history.steam_42.seconds -eq 900 -and $order.history.gog_43.seconds -eq 480 -and
        $order.favorites.Count -eq 1 -and $order.recent[0] -eq 'gog_43') 'overlap, dates, favorites and recent order'
    Assert-Catalog181 ($players.seat -eq 1 -and $guest.history.gog_43.seconds -eq 150 -and $guest.favorites[0] -eq 'steam_42' -and
        $marks.progress.gog_43 -eq 1) 'separate histories and collection identity'
    Assert-Catalog181 (!(Test-Path -LiteralPath "$copy\not-a-profile.txt") -and
        !((Get-Content -Raw -LiteralPath "$copy\player-1.json").Contains($private))) 'unrelated values excluded'
    $otherStage=New-Stage181
    $games[1].id=$first
    @{version=1;games=$games}|ConvertTo-Json -Depth 12|Set-Content -LiteralPath "$src\Console\library.json" -Encoding utf8
    $rejected=$false
    try{[void](& $engine -SourceRoot $src -StageRoot $otherStage)}catch{$rejected=$true}
    Assert-Catalog181 ($rejected -and !(Test-Path -LiteralPath "$otherStage\Preview")) 'duplicate identities never published'
}
# Only alter a disposable test copy. Restore it before the next check.
$checks181=@('player-1.json','Stores\library.dat','Art\catalog.dat','catalog-proof181.dat')
if($LibraryDetails){
    Assert-Catalog181 ($staged -match 'details=[1-9][0-9]* backgrounds=') 'native details present'
    $checks181+='Art\facts187.dat'
    $wall=Get-ChildItem -LiteralPath "$copy\Art" -Filter '*.wall' -File|Select-Object -First 1
    if($wall){$checks181+=('Art\'+$wall.Name)}
}
$award181=Get-ChildItem -LiteralPath "$copy\Community" -Filter 'awards-*.dat' -File|Select-Object -First 1
$image183=Get-ChildItem -LiteralPath "$copy\Art" -Filter '*.image' -File|Select-Object -First 1
if($image183){$checks181+=('Art\'+$image183.Name)}
if($award181){$checks181+=('Community\'+$award181.Name)}
foreach($part in $checks181){
    $file=Join-Path $copy $part
    $bytes=[IO.File]::ReadAllBytes($file)
    try{
        [IO.File]::WriteAllBytes($file,[byte[]](1,2,3))
        $rejected=$false
        try{[void](& $engine -StageRoot $destination -VerifyOnly)}catch{$rejected=$true}
        Assert-Catalog181 $rejected "tamper refused for $part"
    }finally{[IO.File]::WriteAllBytes($file,$bytes)}
}
Assert-Catalog181 ((& $engine -StageRoot $destination -VerifyOnly) -ceq $staged) 'restored test copy verified'
}finally{
    # Delete only the GUID directories this invocation created. No backup,
    # library, account snapshot or test image is retained in the lab.
    $root=(Resolve-Path -LiteralPath $parent).ProviderPath
    foreach($path in $owned){
        Test-Plain181 $path
        $resolved=(Resolve-Path -LiteralPath $path).ProviderPath
        if((Split-Path -Parent $resolved) -ine $root -or (Split-Path -Leaf $resolved) -notmatch '^luma-test-[a-f0-9]{32}$' -or
            (Get-ChildItem -LiteralPath $resolved -Force -Recurse -Attributes ReparsePoint | Select-Object -First 1)){
            throw 'Unexpected catalogue lab path. Preserved for review.'
        }
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
