#requires -Version 7.0
[CmdletBinding()]
param()
# Use the production save functions with two disposable installation profiles.
# No UI, real volume registrations, game processes, global mutex or launcher profiles.
$ErrorActionPreference='Stop'
if(!$IsWindows){throw 'A Windows test directory is required.'}
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$driver=Join-Path $repo 'installer\Saves110.ps1'
$base=Join-Path $repo 'build'
foreach($item in @($base,$repo,$driver,(Join-Path $repo 'installer'),(Join-Path $repo 'installer\SaveVolume110.ps1'))){
    if((Get-Item -LiteralPath $item).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected link in test workspace.'}
}
$lab=Join-Path $base ('saves-'+[guid]::NewGuid().ToString('N'))
[void](New-Item -Path $lab -ItemType Directory)
. $driver -Action Support
$vault=Join-Path $lab 'Memory'
$testId=[guid]::NewGuid().ToString('D')
$key=Get-GameKey110 'GOG' '999001' ''
$script:checks=0
function Assert-LocalSaveLab([bool]$Success,[string]$Label){
    if(!$Success){throw $Label}
    $script:checks++
}
function New-LocalSaveProfile([string]$Device){
    $path=Join-Path $lab $Device
    $conf=Join-Path $path 'saves.json'
    $data=Join-Path $path 'State'
    [void][IO.Directory]::CreateDirectory($data)
    Set-LumaSaveRoot110 $conf $vault
    $links=Get-Content -LiteralPath $conf -Raw|ConvertFrom-Json
    $links.games=@([ordered]@{id=$testId;key=$key;dir=$data;last='';session=''})
    Save-LumaJson110 $conf $links
    return $conf
}
function Test-LocalSaveRefusal([string]$Conf,[string]$Stage,[string]$Expected){
    $denied=$false
    try{Invoke-GameSaves110 $Conf $testId $Stage}catch{$denied=$_.Exception.Message.Contains($Expected)}
    Assert-LocalSaveLab $denied ('Missing refusal: '+$Stage)
}
$first=New-LocalSaveProfile 'A'
$second=New-LocalSaveProfile 'B'
$left=Join-Path $lab 'A\State\slot.dat'
$right=Join-Path $lab 'B\State\slot.dat'
$index=Join-Path $vault "PC\$key\current.json"
Assert-LocalSaveLab ((Get-LumaSaveRoot110 $first) -eq $vault) 'Lab volume mismatch'
Assert-LocalSaveLab ($key -ne (Get-GameKey110 'Epic' '999001' '')) 'Store key collision'
Invoke-GameSaves110 $first $testId 'Before'
[IO.File]::WriteAllText($left,'one')
Invoke-GameSaves110 $first $testId 'After'
$original=(Get-Content -LiteralPath $index -Raw|ConvertFrom-Json).hash
Assert-LocalSaveLab ($original -eq (Get-GameTree110 (Split-Path $left)).hash) 'Initial publish'
Invoke-GameSaves110 $second $testId 'Before'
Assert-LocalSaveLab ([IO.File]::ReadAllText($right) -ceq 'one') 'Independent second profile could not import'
[IO.File]::WriteAllText($right,'two')
Invoke-GameSaves110 $second $testId 'After'
Invoke-GameSaves110 $first $testId 'Before'
Assert-LocalSaveLab ([IO.File]::ReadAllText($left) -ceq 'two') 'First profile could not refresh'
Assert-LocalSaveLab ([IO.File]::ReadAllText((Join-Path $vault "PC\$key\$original\slot.dat")) -ceq 'one') 'Lost previous version'
Invoke-GameSaves110 $second $testId 'Before'
[IO.File]::WriteAllText($right,'newer')
Invoke-GameSaves110 $second $testId 'After'
[IO.File]::WriteAllText($left,'local')
Test-LocalSaveRefusal $first 'After' 'memoria cambió'
Test-LocalSaveRefusal $first 'Before' 'dos partidas distintas'
Assert-LocalSaveLab ([IO.File]::ReadAllText($left) -ceq 'local') 'Conflict changed the local version'
$last=(Get-Content -LiteralPath $index -Raw|ConvertFrom-Json).hash
Assert-LocalSaveLab ([IO.File]::ReadAllText((Join-Path $vault "PC\$key\$last\slot.dat")) -ceq 'newer') 'Conflict changed the portable version'
$wrong=Get-Content -LiteralPath $second -Raw|ConvertFrom-Json
$wrong.volume=[guid]::NewGuid().ToString('N')
Save-LumaJson110 $second $wrong
Test-LocalSaveRefusal $second 'Before' 'unidad de partidas'
Write-Host "PASS $script:checks portable-save checks across two lab profiles, conflict and changed volume."
