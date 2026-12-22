#requires -Version 5.1
# No emulator is executed. All game files and optional firmware are synthetic.
[CmdletBinding()]
param([switch]$Review,[string]$VerifiedArchiveFolder)
$ErrorActionPreference='Stop'
$base=Join-Path ([IO.Path]::GetTempPath()) ('luma-emu-'+[guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($base)
function Assert-Emu($Condition,[string]$Name){if(!$Condition){throw $Name};$script:count++}
function Deny-Emu([scriptblock]$Block,[string]$Name){$rejected=$false;try{& $Block}catch{$rejected=$true};Assert-Emu $rejected $Name}
try{
    $src=Join-Path (Split-Path $PSScriptRoot -Parent) 'installer'
    foreach($name in 'Emu110Core.ps1','Emu110History.ps1','Saves110.ps1','Emu110Language.ps1','Emu110Artwork.ps1','Emu110BoxArt.ps1','Emu110Poster.ps1','Emu110Pads.ps1','Emu110EdenPads.ps1','Emu110RetroPads.ps1','Emu110SonyPads.ps1','Emu110.lock.json','SaveVolume110.ps1','Emulators110.ps1','Emu110Panel.ps1','Emu110Panel.xaml'){Copy-Item -LiteralPath (Join-Path $src $name) -Destination $base}
    . (Join-Path $base 'Emu110Core.ps1')
    # The isolated tree only contains dummy executables. Ignore unrelated live sessions.
    function Get-Process { [CmdletBinding()]param([string[]]$Name) }
    Assert-Emu ($script:EmuLock.catalog.Count -eq 14) '14 consoles'
    Assert-Emu ((Get-EmuLevel 8 32 'RTX 4070') -eq 'Avanzado') 'advanced'
    Assert-Emu ((Get-EmuLevel 4 8 'AMD') -eq 'Medio') 'medium'
    Assert-Emu ((Get-EmuLevel 2 4 '') -eq 'Básico') 'basic'
    Deny-Emu {Install-EmuSelection 'switch,unknown'} 'unknown request rejected before installing'
    Deny-Emu {Get-EmuGame '../private'} 'invalid game id'
    [void](New-EmuFolder $script:EmuData)
    $prefs=Get-EmuPreferences
    $prefs.tier='Medio'
    Save-LumaJson110 $script:EmuStates $prefs
    if($VerifiedArchiveFolder){
        $script:EmuArchive=$VerifiedArchiveFolder
        foreach($entry in $script:EmuLock.packages.PSObject.Properties){
            $path=Join-Path $VerifiedArchiveFolder ($entry.Name+[IO.Path]::GetExtension($entry.Value.url))
            Assert-Emu (Test-EmuArchive $path $entry.Value.sha256) 'supplied archive SHA256'
        }
    }
    foreach($entry in $script:EmuLock.catalog){
        if(!$VerifiedArchiveFolder){
            $list=@((Get-EmuExe $entry))
            if($entry.core){$list+=@(Get-EmuCore $entry)}
            if($entry.id -eq 'gamecube'){$list+=@(Join-Path (Get-EmuDir dolphin) 'dolphin-emu\Sys\GC\dsp_coef.bin')}
            foreach($f in $list){
                [void](New-EmuFolder ([IO.Path]::GetDirectoryName($f)))
                [IO.File]::WriteAllText($f,'fixture')
            }
            foreach($key in 'eden','retro','cores','pcsx','rpcs','shad','azahar','dolphin'){
                $dir=New-EmuFolder (Get-EmuDir $key)
                [IO.File]::WriteAllText((Join-Path $dir 'luma.source'),$script:EmuLock.packages.$key.sha256)
            }
        }
        Add-EmuProfile $entry.id
        $row=(Get-EmuPreferences).profiles|Where-Object id -eq $entry.id
        $rom=switch($entry.id){'ps3'{'Demo PS3\PS3_GAME\USRDIR\EBOOT.BIN'}'ps4'{'Demo PS4\eboot.bin'}default{'Demo (prueba) & 2.'+$entry.ext[0]}}
        $file=Join-Path $row.folder $rom
        [void](New-EmuFolder ([IO.Path]::GetDirectoryName($file)))
        [IO.File]::WriteAllText($file,'fixture')
        [IO.File]::WriteAllText((Join-Path $row.folder 'ignore.exe'),'not a game')
    }
    $row=(Get-EmuPreferences).profiles|Where-Object id -eq 'switch'
    $updates=New-EmuFolder (Join-Path $row.folder 'Updates')
    [IO.File]::WriteAllText((Join-Path $updates 'Patch.nsp'),'not a base game')
    Set-EmuSource110 -Id switch -Kind Updates -Folder $updates
    $config=Join-Path (Get-EmuDir eden) 'user\config\qt-config.ini'
    Assert-Emu ([IO.File]::ReadAllText($config).Contains('Paths\external_content_dirs\1\path=')) 'external updates'
    $idx=[IO.File]::ReadAllText($script:EmuIndex)
    Assert-Emu (!$idx.Contains('"file":') -and !$idx.Contains('.nsp')) 'no ROM path exposed'
    Assert-Emu (($idx|ConvertFrom-Json).games.Count -eq 14) '14 base games, no updates'
    $saves=Join-Path $base 'USB'
    Set-LumaSaveRoot110 -Config $script:EmuSaves -Folder $saves
    foreach($g in ($idx|ConvertFrom-Json).games){
        $game=Get-EmuGame $g.id
        $e=Get-EmuProfile $game.console
        $plan=Get-EmuStart $e $game.file
        Assert-Emu ($plan.Arguments.Contains('"'+$game.file+'"')) ('quoted '+$e.id)
        Assert-Emu (!$plan.UseShellExecute -and $plan.FileName -eq (Get-EmuExe $e)) 'no shell'
        Assert-Emu ([IO.Directory]::Exists((Join-Path $saves ('Partidas\'+$e.id)))) 'volume'
    }
    Assert-Emu ([IO.File]::ReadAllText($config).Contains('USB/Partidas/switch')) 'Eden save path'
    $key=Join-Path $base 'prod.keys'
    [IO.File]::WriteAllText($key,'fixture only')
    Import-EmuSystem110 switch @($key)
    [IO.File]::WriteAllText($key,'different fixture')
    Deny-Emu {Import-EmuSystem110 switch @($key)} 'no overwrite'
    $firmware=New-EmuFolder (Join-Path $base 'firmware')
    Set-EmuSource110 switch Firmware $firmware
    Deny-Emu {Import-EdenFirmware110 $firmware} 'empty firmware rejected'
    $fake=Join-Path $firmware ('0'*32+'.nca')
    [IO.File]::WriteAllText($fake,('x'*512))
    if(!(Get-Process -Name eden,eden-cli -ErrorAction SilentlyContinue)){
        Import-EdenFirmware110 $firmware
        Deny-Emu {Import-EdenFirmware110 $firmware} 'no system NAND replacement'
    }
    & {
        function Test-EmuRunning112 {return $false}
        $e=Get-EmuProfile switch
        $dir=Get-EmuSavePath $e
        $portable=New-EmuFolder (Join-Path $base 'incoming')
        Set-Protection152 $e $true
        Assert-Emu (Test-Protection152 $e) 'Opt in by console'
        [IO.File]::WriteAllText((Join-Path $portable 'slot.sav'),'old')
        [void](Invoke-History152 $e Import $portable)
        Deny-Emu {Invoke-History152 $e Import $portable} 'Never merge saves'
        [void](Invoke-History152 $e)
        [void](Invoke-History152 $e)
        $v=@(Get-Snapshots152 $e)
        Assert-Emu ($v.Count -eq 1) 'Do not duplicate identical backups'
        $slot=Join-Path $dir 'slot.sav'
        [IO.File]::WriteAllText($slot,'new')
        [void](Invoke-History152 $e Restore $v[0].key)
        Assert-Emu ([IO.File]::ReadAllText($slot) -ceq 'old' -and @(Get-Snapshots152 $e).Count -eq 2) 'Restore and protect current progress'
        [IO.File]::WriteAllText((Join-Path (Join-Path (Get-Vault152 $e) $v[0].key) 'slot.sav'),'damaged')
        Deny-Emu {Invoke-History152 $e Restore $v[0].key} 'Reject corrupted snapshot'
        Deny-Emu {Invoke-History152 (Get-EmuProfile ps3)} 'No full system disk'
        Deny-Emu {Invoke-History152 $e Restore '..\invalid'} 'Reject path injection'
        Set-Protection152 $e $false
        Assert-Emu (!(Test-Protection152 $e)) 'Disable without deleting backups'
    }
    [IO.File]::WriteAllText((Join-Path $saves '.luma-volume'),'missing')
    Deny-Emu {Get-EmuSavePath (Get-EmuProfile switch)} 'wrong volume'
    Set-EmuEnabled switch $false ''
    Assert-Emu (([IO.File]::ReadAllText($script:EmuIndex)|ConvertFrom-Json).games.Count -eq 13) 'disable'
    if($Review){. (Join-Path $base 'Emu110Panel.ps1'); Show-EmuPanel -Inspect}
    "PASS emulators $script:count checks · 14 systems, content, private library and disconnected saves"
}finally{
    if([IO.Path]::GetDirectoryName([IO.Path]::GetFullPath($base)).TrimEnd('\') -eq [IO.Path]::GetTempPath().TrimEnd('\') -and [IO.Path]::GetFileName($base) -match '^luma-emu-[0-9a-f]{32}$'){Remove-Item -LiteralPath $base -Recurse -Force}
}
