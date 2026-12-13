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
    $items=@(Get-LumaPlayniteAddons)
    Assert-AddonTest ($items.Count -eq 2) 'package count'
    $cache=Join-Path $testRoot 'cache'
    [void][IO.Directory]::CreateDirectory($cache)
    foreach($item in $items){
        Assert-AddonTest ($pins.Contains($item.Id) -and $pins.Contains($item.Hash) -and $pins.Contains($item.Module)) 'pin mismatch'
        $name=$item.Name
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
        if($name -like 'Steam*'){
            [void][IO.Directory]::CreateDirectory($profile)
            [IO.File]::WriteAllText("$profile\config.json",'{"existing":1}')
        }
        Install-LumaPlayniteAddon $item $safe $cache $true {}
        Assert-AddonTest ([IO.File]::Exists("$safe\Extensions\$name\$($item.Module)")) 'module'
        $config=Get-Content -Raw -LiteralPath "$profile\config.json"|ConvertFrom-Json
        if($name -like 'Steam*'){Assert-AddonTest ($config.existing -eq 1) 'preserve profile'}
        else{Assert-AddonTest ($config.AutoImport -eq $false -and $config.EnableManual -eq $false) 'defaults'}
        [IO.Directory]::Move("$safe\Extensions\$name","$safe\Extensions\already-installed")
        Install-LumaPlayniteAddon $item $safe $cache $true {throw 'existing extension must be preserved'}
        Assert-AddonTest (!(Test-Path -LiteralPath "$safe\Extensions\$name")) 'duplicate'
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
    'PASS Playnite Addons · verified archives, closed-app guard, profiles, duplicate detection and hash rejection'
}finally{
    if([IO.Path]::GetDirectoryName($testRoot) -eq $PSScriptRoot -and [IO.Path]::GetFileName($testRoot) -match '^trial-addons-[a-f0-9]{32}$'){
        Assert-LumaAddonFolder $testRoot
        Remove-Item -LiteralPath $testRoot -Force -Recurse
    }
}
