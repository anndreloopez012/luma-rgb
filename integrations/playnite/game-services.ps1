#requires -Version 7.5
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Packages,
    [ValidatePattern('^[a-zA-Z]{2}$')][string]$Market=([Globalization.RegionInfo]::CurrentRegion.TwoLetterISORegionName),
    [switch]$Apply
)
$ErrorActionPreference='Stop'
$marketCode=([Globalization.RegionInfo]::new($Market)).TwoLetterISORegionName.ToUpperInvariant()
$root="$env:APPDATA\Playnite"
$mainId='cdb8dca7-f890-4950-bcaf-89f29bf52d39'
$ss='cebe6d32-8c46-4459-b993-5a5189d60788'
$friends='d8d67c7e-a797-45d7-ae44-3d53ddecc8d1'
$items=@(
    @{Name="SteamFriendsFullscreen_$friends";Id=$friends;Module='SteamFriendsFullscreen.dll';Version='2.0';Hash='5CDC290298DA897F91883E463AED7B8C95BBF68A3233B122F51D6CA6F28097E9'
      Config=@{NotifyOnGameStart=$false;NotifyOnConnect=$false;ShowOffline=$false}},
    @{Name='playnite-successstory-plugin';Id=$ss;Module='SuccessStory.dll';Version='3.7.1';Hash='EC670F5E5899E563237FABE4636A909CE67AA10E834C7273C773517095FC9FB6'
      Config=@{AutoImport=$false;AutoImportOnInstalled=$false;EnableImageCache=$false;EnableTag=$false;EnableManual=$false;EnableOneGameView=$true
        EnableSteam=$true;EnableEpic=$true;EnableGog=$true;EnableXbox=$true;EnableXbox360Achievements=$false;UseLocalised=$true
        ShowHiddenTitle=$false;ShowHiddenDescription=$false;ShowHiddenIcon=$false
        SteamStoreSettings=@{UseApi=$false;UseAuth=$false};EpicStoreSettings=@{UseAuth=$false};GogStoreSettings=@{UseAuth=$false}}}
)
function Confirm-ClosedPlaynite {
    if($Apply -and (Get-Process Playnite.FullscreenApp,Playnite.DesktopApp -ErrorAction SilentlyContinue)){throw 'Cierra Playnite.'}
}
Confirm-ClosedPlaynite
foreach($folder in $root,"$root\Extensions","$root\ExtensionsData","$root\ExtensionsData\$mainId"){
    if((Get-Item -LiteralPath $folder).LinkType){throw 'Revisa los enlaces antes de instalar.'}
}
$parent=if($Apply){Join-Path $env:LOCALAPPDATA 'LumaConsole\Playnite-6'}else{$env:TEMP}
$stage=Join-Path $parent ('luma-services-'+[guid]::NewGuid().ToString('N'))
[void](New-Item -ItemType Directory -Path $stage -Force)
$placed=[Collections.Generic.List[string]]::new()
$region="$root\ExtensionsData\$mainId\market.txt"
try{
    foreach($item in $items){
        $name=$item.Name
        $guid=$item.Id
        if(Test-Path -LiteralPath "$root\Extensions\$name"){
            if("Id: $name" -notin (Get-Content -LiteralPath "$root\Extensions\$name\extension.yaml")){throw 'Comprueba la extensión existente.'}
            "Se conserva $name"
            continue
        }
        $file=Join-Path $Packages ($name+'_'+$item.Version.Replace('.','_')+'.pext')
        $stream=[IO.File]::Open($file,'Open','Read','Read')
        try{
            if((Get-FileHash -InputStream $stream).Hash -ne $item.Hash){throw "Huella distinta para $name"}
            $stream.Position=0
            [IO.Compression.ZipFile]::ExtractToDirectory($stream,"$stage\$name")
        }finally{$stream.Dispose()}
        $manifest=Get-Content -LiteralPath "$stage\$name\extension.yaml"
        if("Id: $name" -notin $manifest -or "Version: $($item.Version)" -notin $manifest -or "Module: $($item.Module)" -notin $manifest -or !(Test-Path -LiteralPath "$stage\$name\$($item.Module)")){throw "Manifiesto de $name"}
        [void](New-Item -ItemType Directory -Path "$stage\$guid")
        [IO.File]::WriteAllText("$stage\$guid\config.json",($item.Config |ConvertTo-Json -Depth 4))
        if(!(Get-Content -LiteralPath "$stage\$guid\config.json" -Raw|ConvertFrom-Json)){throw 'Formato de configuración.'}
        "OK · $name $($item.Version)"
    }
    "Mercado · $marketCode"
    if(!$Apply){'Ensayo correcto';return}
    Confirm-ClosedPlaynite
    foreach($item in $items){
        $name=$item.Name
        $guid=$item.Id
        if(!(Test-Path -LiteralPath "$stage\$name")){continue}
        if(!(Test-Path -LiteralPath "$root\ExtensionsData\$guid")){
            [IO.Directory]::Move("$stage\$guid","$root\ExtensionsData\$guid")
            $placed.Add("$root\ExtensionsData\$guid")
        }
        [IO.Directory]::Move("$stage\$name","$root\Extensions\$name")
        $placed.Add("$root\Extensions\$name")
    }
    [IO.File]::WriteAllText("$stage\market.txt",$marketCode)
    if(Test-Path -LiteralPath $region){
        if((Get-Item -LiteralPath $region).LinkType){throw 'Ruta del mercado'}
        [IO.File]::Replace("$stage\market.txt",$region,"$stage\previous-market.txt")
    }else{[IO.File]::Move("$stage\market.txt",$region)}
    "Componentes nuevos · $($placed.Count)"
}catch{
    foreach($dir in $placed){[IO.Directory]::Move($dir,(Join-Path $stage (Split-Path $dir -Leaf)))}
    throw
}finally{
    if(!$Apply -and [IO.Path]::GetDirectoryName($stage) -eq $env:TEMP.TrimEnd('\') -and (Split-Path $stage -Leaf) -match '^luma-services-[a-f0-9]{32}$'){
        Remove-Item -LiteralPath $stage -Force -Recurse
    }
}
