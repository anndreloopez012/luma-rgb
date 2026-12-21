#requires -Version 5.1
# Test only temporary destinations. Never start Playnite or load the plugin DLLs.
[CmdletBinding()]
param([string]$PackageFolder)
$ErrorActionPreference='Stop'
. "$PSScriptRoot\..\installer\PlayniteAddons.ps1"
function Assert-AddonTest([bool]$Passed,[string]$Label){
    if(!$Passed){throw "Playnite addons: $Label"}
}
function New-AddonFixture([string]$Folder){
    [void][IO.Directory]::CreateDirectory("$Folder\Extensions")
    [void][IO.Directory]::CreateDirectory("$Folder\ExtensionsData")
}
$testRoot=Join-Path $PSScriptRoot ('trial-addons-'+[guid]::NewGuid().ToString('N'))
[void](New-Item -Path $testRoot -ItemType Directory)
try{
    $pins=[IO.File]::ReadAllText("$PSScriptRoot\..\integrations\playnite\game-services.ps1")
    $profilePins=[IO.File]::ReadAllText("$PSScriptRoot\..\integrations\playnite\console-profile.ps1")
    $social=@(Get-LumaPlayniteAddons)
    $extra=@(Get-LumaPlayniteAddons -ConsoleExtras -SkipSocial)
    $items=@(Get-LumaPlayniteAddons -ConsoleExtras)
    Assert-AddonTest ($social.Count -eq 2 -and $extra.Count -eq 7 -and $items.Count -eq 9) 'package selection'
    Assert-AddonTest (@($items.Id | Sort-Object -Unique).Count -eq 9) 'unique ids'
    Assert-AddonTest (@($items.Name | Sort-Object -Unique).Count -eq 9) 'unique package names'
    Assert-AddonTest (@(Get-LumaPlayniteAddons -SkipSocial).Count -eq 0) 'social opt-out'
    $fresh=Join-Path $testRoot 'new-profile'
    foreach($write in $false,$true){
        $denied=$false
        try{Initialize-LumaAddonFolders $fresh $write {throw 'Playnite open'}}
        catch{$denied=$true}
        Assert-AddonTest ($denied -and ![IO.Directory]::Exists($fresh)) 'no profile in dry run or while busy'
    }
    Initialize-LumaAddonFolders $fresh $true {}
    Assert-AddonTest ([IO.Directory]::Exists("$fresh\Extensions") -and [IO.Directory]::Exists("$fresh\ExtensionsData")) 'new profile folders'
    Assert-AddonTest (![IO.File]::Exists("$fresh\config.json")) 'preserve first launch'
    [IO.File]::WriteAllText("$fresh\config.json",'{"DiscordPresenceEnabled":false,"other":true}')
    $original=(Get-FileHash -LiteralPath "$fresh\config.json").Hash
    Initialize-LumaAddonFolders $fresh $true {throw 'unnecessary creation'}
    $cache=Join-Path $testRoot 'cache'
    [void][IO.Directory]::CreateDirectory($cache)
    foreach($item in $items){
        if($item.Name -in $social.Name){
            Assert-AddonTest ($pins.Contains($item.Id) -and $pins.Contains($item.Hash) -and $pins.Contains($item.Module)) 'social pin mismatch'
        }elseif($item.Name -like 'ControllerSession*' -or $item.Name -eq 'Universal_Steam_Metadata'){
            $reference=if($item.PreviousHash){$item.PreviousHash}else{$item.Hash}
            Assert-AddonTest ($profilePins.Contains($item.Id) -and $profilePins.Contains($reference) -and $profilePins.Contains($item.Module)) 'console pin mismatch'
        }
        Assert-AddonTest ($item.Hash -match '^[0-9a-fA-F]{64}$' -and $item.Source -match '^https://(playnite\.link/download/extensions/bins/|github\.com/[^/]+/[^/]+/releases/download/)') 'official pin'
        $name=$item.Name
        if($item.PreviousHash){
            Assert-AddonTest ($item.PreviousHash -match '^[0-9a-fA-F]{64}$' -and $item.PreviousHash -ne $item.Hash -and
                $item.PreviousSize -gt 0 -and $item.PreviousSize -lt $item.Size) 'archived build needs an independent pin within the download limit'
        }
        $safe=Join-Path $testRoot $name
        New-AddonFixture $safe
        $pkg=$name+'_'+$item.Version.Replace('.','_')+'.pext'
        if($PackageFolder){
            Copy-Item -LiteralPath (Join-Path $PackageFolder $pkg) -Destination "$cache\$pkg"
        }else{
            Receive-LumaAddon $item $cache ''
        }
        Install-LumaPlayniteAddon $item $safe $cache $false {throw 'unexpected write'}
        Assert-AddonTest (!(Test-Path -LiteralPath "$safe\Extensions\$name")) 'dry run'
        $denied=$false
        try{Install-LumaPlayniteAddon $item $safe $cache $true {throw 'Playnite open'}}
        catch{$denied=$_.Exception.Message -eq 'Playnite open'}
        Assert-AddonTest ($denied -and !(Test-Path -LiteralPath "$safe\Extensions\$name")) 'busy guard'
        $profile="$safe\ExtensionsData\$($item.Id)"
        if($name -like 'SteamFriends*'){
            [void][IO.Directory]::CreateDirectory($profile)
            [IO.File]::WriteAllText("$profile\config.json",'{"existing":1}')
        }
        Install-LumaPlayniteAddon $item $safe $cache $true {}
        Assert-AddonTest ([IO.File]::Exists("$safe\Extensions\$name\$($item.Module)")) 'module'
        if($item.Config){
            $config=Get-Content -Raw -LiteralPath "$profile\config.json"|ConvertFrom-Json
            if($name -like 'SteamFriends*'){Assert-AddonTest ($config.existing -eq 1) 'preserve profile'}
            elseif($name -like 'ControllerSession*'){
                Assert-AddonTest ($config.EnableMonitoring -and !$config.EnableSessionTracking -and !$config.PauseGameOnDisconnect -and $config.AutoPauseMode -eq 'None') 'controller defaults'
            }else{Assert-AddonTest ($config.AutoImport -eq $false -and $config.EnableManual -eq $false) 'social defaults'}
        }else{
            Assert-AddonTest (!(Test-Path -LiteralPath $profile)) 'no synthetic store preferences'
        }
        Install-LumaPlayniteAddon $item $fresh $cache $true {}
        Install-LumaPlayniteAddon $item $fresh $cache $true {throw 'second install must be inert'}
        [IO.Directory]::Move("$safe\Extensions\$name","$safe\Extensions\already-installed")
        Install-LumaPlayniteAddon $item $safe $cache $true {throw 'existing extension must be preserved'}
        Assert-AddonTest (!(Test-Path -LiteralPath "$safe\Extensions\$name")) 'duplicate'
        $broken="$safe\incomplete"
        New-AddonFixture $broken
        [void][IO.Directory]::CreateDirectory("$broken\Extensions\$name")
        $preserved=$false
        try{Install-LumaPlayniteAddon $item $broken $cache $true {}}
        catch{$preserved=$_.Exception.Message -like '*incompleta*'}
        Assert-AddonTest ($preserved -and ![IO.File]::Exists("$broken\Extensions\$name\$($item.Module)")) 'incomplete extension preserved and reported'
        $bad="$safe\bad"
        New-AddonFixture $bad
        $bytes=[IO.File]::ReadAllBytes("$cache\$pkg")
        $bytes[0]=$bytes[0] -bxor 1
        [IO.File]::WriteAllBytes("$cache\$pkg",$bytes)
        $rejected=$false
        try{Install-LumaPlayniteAddon $item $bad $cache $true {}}
        catch{$rejected=$_.Exception.Message -like '*SHA-256*'}
        Assert-AddonTest ($rejected -and !(Test-Path -LiteralPath "$bad\Extensions\$name")) 'tamper'
        Assert-AddonTest (@(Get-ChildItem -LiteralPath $safe -Directory -Recurse -Filter 'luma-addons-*').Count -eq 0) 'staging cleanup'
    }
    Assert-AddonTest ((Get-FileHash -LiteralPath "$fresh\config.json").Hash -eq $original) 'no changes to account, Discord or metadata settings'
    Assert-AddonTest (@(Get-ChildItem -LiteralPath "$fresh\Extensions" -Directory).Count -eq 9) 'all nine coexist'
    'PASS Playnite Addons · 9 verified archives, new profile, closed-app guard, no session changes, duplicate detection and hash rejection'
}finally{
    if([IO.Path]::GetDirectoryName($testRoot) -eq $PSScriptRoot -and [IO.Path]::GetFileName($testRoot) -match '^trial-addons-[a-f0-9]{32}$'){
        Assert-LumaAddonFolder $testRoot
        Remove-Item -LiteralPath $testRoot -Force -Recurse
    }
}
