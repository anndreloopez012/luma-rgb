#requires -Version 5.1
# Only synthetic configuration files in an isolated folder. No launch or download.
[CmdletBinding()]
param([switch]$Review)
$ErrorActionPreference='Stop'
$temp=[IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\')
$base=Join-Path $temp ('luma-lang-'+[guid]::NewGuid().ToString('N'))
$script:checks=0
$script:fixtureRunning=$false
$previousRpcConfig=$env:RPCS3_CONFIG_DIR
function Get-Process {
    [CmdletBinding()]param([string[]]$Name)
    if($script:fixtureRunning){[pscustomobject]@{Threads=@('test');HandleCount=1}}
}
function Assert-Language113($Ok,[string]$Description){
    if(!$Ok){throw $Description}
    $script:checks++
}
function Check-File113([string]$File,[string]$Line){
    Assert-Language113 ([IO.File]::ReadAllLines($File) -ccontains $Line) ("Missing '$Line' in "+[IO.Path]::GetFileName($File))
}
function Reject-Choice113([string]$Id,[string]$Code){
    $denied=$false
    try{Set-EmuLanguage113 $Id $Code}catch{$denied=$true}
    Assert-Language113 $denied "Invalid language selection accepted for $Id"
}
try{
    $env:RPCS3_CONFIG_DIR=$null
    [void][IO.Directory]::CreateDirectory($base)
    $src=Join-Path (Split-Path $PSScriptRoot -Parent) 'installer'
    Copy-Item "$src\Emu110*","$src\SaveVolume110.ps1" $base
    . "$base\Emu110Core.ps1"
    $script:DetectedTier='Medio'
    $ps2=Join-Path (Get-EmuDir pcsx) 'inis\PCSX2.ini'
    $ps3=Join-Path (Get-EmuDir rpcs) 'config\config.yml'
    $ps4=Join-Path (Get-EmuDir shad) 'user\config.json'
    $eden=Join-Path (Get-EmuDir eden) 'user\config\qt-config.ini'
    $profiles=Join-Path $script:EmuData 'Profiles'
    $save=Join-Path $base 'Save Test'
    $prefs=Join-Path $script:EmuData 'languages.json'
    $sw=Get-EmuProfile 'switch'
    Assert-Language113 ($script:EmuLock.catalog.Count -eq 14) 'Revisit console language coverage'
    Assert-Language113 ((Get-EmuLanguage113 switch) -eq 'es') 'No initial Spanish'
    Set-EmuLanguage113 'switch' 'fr'
    Assert-Language113 (![IO.File]::Exists($eden)) 'Must not build an engine before installation'
    Assert-Language113 ((Get-EmuLanguage113 switch) -ceq 'fr') 'First preference lost'
    Set-EmuLanguage113 'switch' 'es'
    Write-EmuText $eden (@('[Renderer]','resolution_setup=3','[System]','language_index\default=true','language_index=1','region_index=2','[UI]','Paths\language=fr','Paths\language\default=true','Paths\gamedirs\size=3','[Controls]','gamepad=true') -join [Environment]::NewLine)
    Write-EmuText $ps3 (@('---','System:','  Language: English (US) # use game language','  Another: yes','Other:','  Language: test','...') -join [Environment]::NewLine)
    Write-EmuText $ps4 '{"General":{"fullscreen":true},"Devices":{"Enabled":true}}'
    Write-EmuText "$profiles\gamecube.opt" ('dolphin_efb_scale = "6"'+[Environment]::NewLine+'dolphin_language = "1"')
    foreach($e in $script:EmuLock.catalog){
        $exe=Get-EmuExe $e
        [void](New-EmuFolder ([IO.Path]::GetDirectoryName($exe)))
        [IO.File]::WriteAllText($exe,'test')
        Assert-Language113 ((Get-EmuLanguage113 $e.id) -ceq 'es') "Initial selection $($e.id)"
        $cfg=Set-EmuOptions $e 'Medio' $save
        if($e.core){
            Check-File113 $cfg 'user_language = "3"'
            Check-File113 $cfg ('savefile_directory = "'+$save+'"')
        }
    }
    Check-File113 "$profiles\gamecube.opt" 'dolphin_efb_scale = "6"'
    Check-File113 "$profiles\gamecube.opt" 'dolphin_language = "4"'
    Check-File113 "$profiles\nds.opt" 'melonds_firmware_language = "es"'
    Check-File113 "$profiles\3ds.opt" 'citra_language_value = "Spanish"'
    Check-File113 "$profiles\3ds.opt" 'citra_resolution_factor = "2"'
    foreach($line in 'language_index=5','language_index\default=false','Paths\language=es','Paths\language\default=false','Paths\gamedirs\size=3','gamepad=true','region_index=2'){
        Check-File113 $eden $line
    }
    Assert-Language113 (![IO.File]::Exists($ps2)) 'PCSX2 first-run wizard skipped'
    Write-EmuText $ps2 (@('[UI]','SettingsVersion = 1','Language = en-US','[Folders]','Keep=1') -join [Environment]::NewLine)
    [void](Set-EmuOptions (Get-EmuProfile 'ps2') 'Medio' $save)
    Check-File113 $ps2 'Language=es-ES'
    Check-File113 $ps2 'Keep=1'
    Check-File113 $ps3 '  Language: Spanish # use game language'
    Check-File113 $ps3 '  Language: test'
    $json=[IO.File]::ReadAllText($ps4)|ConvertFrom-Json
    Assert-Language113 ($json.General.console_language -eq 3 -and $json.General.fullscreen -and $json.Devices.Enabled) 'Unexpected shadPS4 settings'
    Set-EmuLanguage113 'ps4' 'es-419'
    $json=[IO.File]::ReadAllText($ps4)|ConvertFrom-Json
    Assert-Language113 ($json.General.console_language -eq 20 -and $json.General.home_dir -eq $save.Replace('\','/')) 'Lost PS4 save path'
    Set-EmuLanguage113 'ps2' 'es-419'
    Check-File113 $ps2 'Language=es-419'
    Set-EmuLanguage113 'switch' 'es-419'
    Check-File113 $eden 'language_index=14'
    Check-File113 $eden 'region_index=2'
    Check-File113 $eden ('save_directory='+$save.Replace('\','/'))
    Assert-Language113 (@([IO.File]::ReadAllLines($eden)|Where-Object {$_ -match '^language_index='}).Count -eq 1) 'Duplicate Eden preference'
    Set-EmuLanguage113 '3ds' 'en'
    Check-File113 "$profiles\3ds.cfg" 'user_language = "0"'
    Check-File113 "$profiles\3ds.opt" 'citra_language_value = "English"'
    Set-EmuLanguage113 'nds' 'fr'
    Check-File113 "$profiles\nds.opt" 'melonds_firmware_language = "fr"'
    Set-EmuLanguage113 'ps3' 'de'
    Check-File113 $ps3 '  Language: German # use game language'
    Check-File113 $ps3 '  Language: test'
    Assert-Language113 ((Get-EmuLanguage113 'switch') -eq 'es-419') 'Preferences leaked between consoles'
    $script:fixtureRunning=$true
    Set-EmuLanguage113 'switch' 'de'
    Check-File113 $eden 'language_index=14'
    Assert-Language113 ((Get-EmuLanguage113 'switch') -eq 'de') 'Pending choice missing'
    $script:fixtureRunning=$false
    [void](Set-EmuOptions $sw 'Medio' $save)
    Check-File113 $eden 'language_index=3'
    Check-File113 $eden 'Paths\language=de'
    Reject-Choice113 'nds' 'es-419'
    Reject-Choice113 '../invalid' 'es'
    Reject-Choice113 'switch' '../de'
    Assert-Language113 ((Get-EmuLanguage113 'switch') -eq 'de') 'Invalid choice changed settings'
    $newYaml=Join-Path $base 'config.yml'
    Write-EmuText $newYaml (@('System:','  Time: 12','Other:','  Language: test','...') -join [Environment]::NewLine)
    Assert-Language113 (Set-EmuRpcLanguage113 $newYaml 'Spanish') 'Could not add missing System.Language'
    Assert-Language113 ([IO.File]::ReadAllLines($newYaml)[2] -ceq '  Language: Spanish') 'Inserted RPCS3 setting in wrong group'
    $data=[IO.File]::ReadAllText($prefs)|ConvertFrom-Json
    Assert-Language113 (@($data.PSObject.Properties|Where-Object {$_.Name -notin $script:EmuLock.catalog.id -or $_.Value -notin $script:EmuLanguages113.Keys}).Count -eq 0) 'Unexpected private data'
    if($Review){
        . "$base\Emu110Panel.ps1"
        Show-EmuPanel -Inspect
    }
    "OK EmuLanguage113 ($script:checks checks)"
}finally{
    $env:RPCS3_CONFIG_DIR=$previousRpcConfig
    $path=[IO.Path]::GetFullPath($base)
    if([IO.Path]::GetDirectoryName($path) -eq $temp -and [IO.Path]::GetFileName($path) -match '^luma-lang-[0-9a-f]{32}$' -and [IO.Directory]::Exists($path)){
        Remove-Item -LiteralPath $path -Recurse -Force
    }
}
