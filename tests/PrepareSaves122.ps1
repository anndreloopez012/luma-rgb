#requires -Version 5.1
$ErrorActionPreference='Stop'
$base122=[IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\')
$tmp122=Join-Path $base122 ('LumaPrepareSaves-'+[guid]::NewGuid().ToString('N'))
$source122=Join-Path $PSScriptRoot '..\installer'
$checked122=0
function New-SavesFixture122([string]$Name){
    $folder=Join-Path $tmp122 $Name
    [void][IO.Directory]::CreateDirectory($folder)
    foreach($file in 'PrepareSaves122.ps1','SaveVolume110.ps1','Emu110.lock.json'){
        [IO.File]::Copy((Join-Path $source122 $file),(Join-Path $folder $file))
    }
    return $folder
}
function Assert-Prepared122([bool]$Value,[string]$Case){
    if(!$Value){throw "PrepareSaves122 failed: $Case"}
    $script:checked122++
}
function Invoke-SavesSetup122([string]$Folder,[AllowEmptyString()][string]$List,[int]$Expected=0){
    $result=& (Join-Path $Folder 'PrepareSaves122.ps1') -Action Install -Selection $List
    Assert-Prepared122 ($LASTEXITCODE -eq $Expected) "Exit $Expected, received $LASTEXITCODE. $result"
    Assert-Prepared122 (@(Get-ChildItem -LiteralPath $Folder -Force -Filter '*.tmp').Count -eq 0) 'No staging artifacts'
}
try{
    $new=New-SavesFixture122 'new user'
    $configured=Join-Path $new 'saves.json'
    $local=Join-Path $new 'LocalSaves'
    Invoke-SavesSetup122 $new ''
    $record=[IO.File]::ReadAllText($configured)|ConvertFrom-Json
    $marker=Join-Path $local '.luma-volume'
    Assert-Prepared122 ($record.root -ceq $local -and $record.volume -cmatch '\A[a-f0-9]{32}\z') 'New local destination'
    Assert-Prepared122 ($record.volume -ceq [IO.File]::ReadAllText($marker)) 'Volume marker'
    Assert-Prepared122 ($record.games.Count -eq 0 -and [IO.Directory]::Exists("$local\PC")) 'No store mappings'
    Assert-Prepared122 (@(Get-ChildItem -LiteralPath "$local\Partidas").Count -eq 0) 'No systems initially'
    Invoke-SavesSetup122 $new 'switch, 3DS, Switch'
    Assert-Prepared122 (@(Get-ChildItem -LiteralPath "$local\Partidas").Count -eq 2) 'Only selected systems'
    [IO.File]::WriteAllText("$local\Partidas\switch\example.sav",'keep')
    $hash=(Get-FileHash -LiteralPath $configured).Hash
    $all=([IO.File]::ReadAllText("$new\Emu110.lock.json")|ConvertFrom-Json).catalog.id
    Invoke-SavesSetup122 $new ($all -join ',')
    Invoke-SavesSetup122 $new 'switch'
    foreach($id in $all){Assert-Prepared122 ([IO.Directory]::Exists("$local\Partidas\$id")) "Selected system $id"}
    Assert-Prepared122 ((Get-FileHash -LiteralPath $configured).Hash -eq $hash -and ![IO.File]::Exists("$configured.bak")) 'Reinstall keeps configuration'
    Assert-Prepared122 ([IO.File]::ReadAllText("$local\Partidas\switch\example.sav") -ceq 'keep') 'Reinstall keeps saves'
    [IO.File]::WriteAllText($marker,'0'*32)
    Invoke-SavesSetup122 $new 'switch' 1
    Assert-Prepared122 ((Get-FileHash -LiteralPath $configured).Hash -eq $hash) 'Missing or mismatched marker never changes selection'

    $old=New-SavesFixture122 'upgrade'
    [void][IO.Directory]::CreateDirectory("$old\EmuData\Partidas\switch")
    [IO.File]::WriteAllText("$old\EmuData\Partidas\switch\slot.sav",'legacy')
    Invoke-SavesSetup122 $old 'switch,snes'
    $converted=[IO.File]::ReadAllText("$old\saves.json")|ConvertFrom-Json
    Assert-Prepared122 ($converted.root -ceq "$old\EmuData" -and [IO.Directory]::Exists("$old\EmuData\Partidas\snes")) 'Legacy default path'
    Assert-Prepared122 ([IO.File]::ReadAllText("$old\EmuData\Partidas\switch\slot.sav") -ceq 'legacy') 'Legacy saves untouched'

    $custom=New-SavesFixture122 'custom'
    $usb=Join-Path $tmp122 'disconnected'
    $prior=@{root=$usb;volume=[guid]::NewGuid().ToString('N');games=@(@{id='demo';last='old'})}|ConvertTo-Json -Depth 4
    [IO.File]::WriteAllText("$custom\saves.json",$prior)
    Invoke-SavesSetup122 $custom 'gb'
    Assert-Prepared122 ([IO.File]::ReadAllText("$custom\saves.json") -ceq $prior) 'Custom configuration untouched'
    Assert-Prepared122 (![IO.Directory]::Exists($usb) -and ![IO.Directory]::Exists("$custom\LocalSaves")) 'No substitute for missing volume'
    [IO.File]::WriteAllText("$custom\saves.json",'{broken')
    Invoke-SavesSetup122 $custom 'switch' 1
    Assert-Prepared122 ([IO.File]::ReadAllText("$custom\saves.json") -ceq '{broken') 'Preserve damaged configuration'

    $bad=New-SavesFixture122 'bad'
    foreach($attempt in 'switch,unknown','switch,..','..\elsewhere','gb,,n64','switch\child'){
        Invoke-SavesSetup122 $bad $attempt 1
    }
    Assert-Prepared122 (![IO.File]::Exists("$bad\saves.json") -and ![IO.Directory]::Exists("$bad\LocalSaves")) 'Validate selection before writing'
    [void][IO.Directory]::CreateDirectory("$bad\LocalSaves\Partidas")
    [IO.File]::WriteAllText("$bad\LocalSaves\Partidas\ps2",'not a folder')
    Invoke-SavesSetup122 $bad 'gb,ps2' 1
    Assert-Prepared122 (![IO.Directory]::Exists("$bad\LocalSaves\Partidas\gb") -and ![IO.File]::Exists("$bad\saves.json")) 'Detect collision before publishing'

    $unsafe=New-SavesFixture122 'link'
    $other=Join-Path $tmp122 'outside'
    [void][IO.Directory]::CreateDirectory($other)
    $link=Join-Path $unsafe 'LocalSaves'
    [void](New-Item -ItemType Junction -Path $link -Target $other)
    try{
        Invoke-SavesSetup122 $unsafe 'switch' 1
        Assert-Prepared122 (@(Get-ChildItem -LiteralPath $other -Force).Count -eq 0) 'No writes through junctions'
    }finally{
        if(([IO.File]::GetAttributes($link) -band [IO.FileAttributes]::ReparsePoint) -and [IO.Path]::GetDirectoryName($link) -eq $unsafe){
            [IO.Directory]::Delete($link,$false)
        }
    }
    "PASS PrepareSaves122 | $checked122 checks, isolated local saves, upgrades and invalid destinations"
}finally{
    $actual=[IO.Path]::GetFullPath($tmp122)
    if([IO.Path]::GetDirectoryName($actual) -eq $base122 -and [IO.Path]::GetFileName($actual) -cmatch '^LumaPrepareSaves-[0-9a-f]{32}$' -and [IO.Directory]::Exists($actual)){
        [IO.Directory]::Delete($actual,$true)
    }
}
