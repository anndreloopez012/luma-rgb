#requires -Version 7.5
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Packages,
    [switch]$ShareDiscord,
    [switch]$Apply
)
$ErrorActionPreference='Stop'
$profileRoot=Join-Path $env:APPDATA Playnite
$pluginId='6f3e7a21-98f4-4f2b-92ad-3fc0e6e941dc'
$metadata='f2db8fb1-4981-4dc4-b087-05c782215b72'
$items=@(
    @{Name="ControllerSessionManager_$pluginId";Version='1.0.43';Module='ControllerSessionManager.dll';Hash='F5B17DDD3D1483801019013805C3F7F467FA5843EFBDFF9CDB1E1F08C3771A93'},
    @{Name='Universal_Steam_Metadata';Version='2.26';Module='UniversalSteamMetadata.dll';Hash='25E8B7AD9CCAD3ABB3BA019AE79EE22984E51F467410E856BE939AD4C7E008A0'}
)
function Assert-Closed {
    if($Apply -and (Get-Process Playnite.DesktopApp,Playnite.FullscreenApp -ErrorAction SilentlyContinue)){
        throw 'Cierra Playnite antes de aplicar el perfil.'
    }
}
function Set-Leaf([string]$Text,[string]$Name,[string]$Literal){
    $pattern='("'+$Name+'"\s*:\s*)(?:true|false|\d+(?:\.\d+)?)(?=\s*[,}])'
    if([regex]::Matches($Text,$pattern).Count -ne 1){throw "Campo no reconocido o ambiguo $Name"}
    return [regex]::Replace($Text,$pattern,[Text.RegularExpressions.MatchEvaluator]{param($m) $m.Groups[1].Value+$Literal})
}
function Read-Settings([string]$Text){ConvertFrom-Json -InputObject $Text -AsHashtable -DateKind String}
Assert-Closed
$source=Get-Item -LiteralPath $Packages
$stage=Join-Path $env:TEMP ('LumaTrial-'+[guid]::NewGuid().ToString('N'))
if($Apply){$stage=Join-Path "$env:LOCALAPPDATA\LumaConsole\Playnite-6" ('perfil-'+(Get-Date -Format yyyyMMdd-HHmmss)+'-'+[guid]::NewGuid().ToString('N').Substring(0,6))}
$deviceDir="$profileRoot\ExtensionsData\$pluginId"
if(Test-Path -LiteralPath $deviceDir){throw 'Ya hay una configuración de Controller Manager. Se conserva intacta.'}
$paths=@('config.json','fullscreenConfig.json')
$hashes=@{}
foreach($part in 'Extensions','ExtensionsData','config.json','fullscreenConfig.json'){
    if((Get-Item -LiteralPath "$profileRoot\$part").LinkType){throw $part}
}
foreach($path in $paths){$hashes[$path]=(Get-FileHash -LiteralPath "$profileRoot\$path").Hash}
$globalText=[IO.File]::ReadAllText("$profileRoot\config.json")
$before=Read-Settings $globalText
$fullText=[IO.File]::ReadAllText("$profileRoot\fullscreenConfig.json")
if((Read-Settings $fullText).Theme -ne 'LumaDeck_6f62a7ff-f19a-4cb7-89ab-fdd880056721'){throw 'Activa Luma Deck antes de aplicar el perfil.'}
if($ShareDiscord){$globalText=Set-Leaf $globalText 'DiscordPresenceEnabled' 'true'}
foreach($name in 'CoverImage','BackgroundImage','Icon'){
    $original=$before.MetadataSettings[$name]
    if(!$original.Import -or !$original.Sources.Count){throw "Revisa los metadatos de $name."}
    if($metadata -in $original.Sources){continue}
    $pattern='("'+$name+'"\s*:\s*\{\s*"Import"\s*:\s*true\s*,\s*"Sources"\s*:\s*\[[^\]]*?)(\s*\])'
    if([regex]::Matches($globalText,$pattern).Count -ne 1){throw "No se puede editar $name"}
    $globalText=[regex]::Replace($globalText,$pattern,[Text.RegularExpressions.MatchEvaluator]{param($m) $m.Groups[1].Value+', "'+$metadata+'"'+$m.Groups[2].Value})
    $check=(Read-Settings $globalText).MetadataSettings[$name].Sources
    if(($check -join ',') -ne ((@($original.Sources)+$metadata) -join ',')){throw $name}
}
$after=Read-Settings $globalText
if($after.DiscordPresenceEnabled -ne [bool]($ShareDiscord -or $before.DiscordPresenceEnabled)){throw 'Discord'}
$options=@{BackgroundVolume='0.12';InterfaceVolume='0.38';MuteInBackground='true';EnableGameControllerSupport='true';GuideButtonFocus='false';MainMenuShowExtensions='true';MainMenuShowClients='true'}
foreach($option in $options.GetEnumerator()){$fullText=Set-Leaf $fullText $option.Key $option.Value}
$full=Read-Settings $fullText
foreach($option in $options.GetEnumerator()){if($full[$option.Key] -ne (ConvertFrom-Json $option.Value)){throw $option.Key}}
$settings=[ordered]@{
    SettingsSchemaVersion=25
    EnableMonitoring=$true
    AutoUpdateControllerDatabase=$false
    EnableSessionTracking=$false
    ShowDisconnectOverlay=$false
    PauseGameOnDisconnect=$false
    ForcePauseOfflineGames=$false
    AutoPauseMode='None'
    ShowDesktopControllerNotifications=$false
    ShowDesktopLowBatteryNotifications=$false
    ShowFullscreenControllerNotifications=$true
    ShowFullscreenLowBatteryNotifications=$true
    EnableNotificationSounds=$false
    NotificationScalePercent=95
    NotificationDurationMilliseconds=2800
}
$placed=[Collections.Generic.List[string]]::new()
$changed=[Collections.Generic.List[string]]::new()
[void](New-Item -ItemType Directory -Path $stage)
try{
    foreach($item in $items){
        $id=$item.Name
        if(Test-Path -LiteralPath "$profileRoot\Extensions\$id"){throw "Ya existe $id"}
        $file=Join-Path $source.FullName ($id+'_'+$item.Version.Replace('.','_')+'.pext')
        $stream=[IO.File]::Open($file,'Open','Read','Read')
        try{
            if((Get-FileHash -InputStream $stream).Hash -ne $item.Hash){throw "No coincide la huella de $id"}
            $stream.Position=0
            [IO.Compression.ZipFile]::ExtractToDirectory($stream,"$stage\$id")
        }finally{$stream.Dispose()}
        $manifest=Get-Content -LiteralPath "$stage\$id\extension.yaml"
        if("Id: $id" -notin $manifest -or "Version: $($item.Version)" -notin $manifest -or "Module: $($item.Module)" -notin $manifest -or !(Test-Path -LiteralPath "$stage\$id\$($item.Module)")){throw $id}
        "OK · $id $($item.Version)"
    }
    if(!$Apply){'Ensayo correcto sin escribir en Playnite';return}
    Assert-Closed
    foreach($path in $paths){
        Copy-Item -LiteralPath "$profileRoot\$path" -Destination "$stage\$path"
        if((Get-FileHash -LiteralPath "$stage\$path").Hash -ne $hashes[$path]){throw "Cambió $path"}
    }
    "Copia · $stage"
    [void](New-Item -ItemType Directory -Path "$stage\$pluginId")
    [IO.File]::WriteAllText("$stage\$pluginId\config.json",($settings|ConvertTo-Json))
    foreach($item in $items){
        $dir="$profileRoot\Extensions\$($item.Name)"
        [IO.Directory]::Move("$stage\$($item.Name)",$dir)
        $placed.Add($dir)
    }
    [IO.Directory]::Move("$stage\$pluginId",$deviceDir)
    $placed.Add($deviceDir)
    foreach($path in $paths){
        Assert-Closed
        if((Get-FileHash -LiteralPath "$profileRoot\$path").Hash -ne $hashes[$path]){throw "Cambió $path"}
        $content=if($path -eq 'config.json'){$globalText}else{$fullText}
        [IO.File]::WriteAllText("$stage\new-$path",$content)
        [IO.File]::Replace("$stage\new-$path","$profileRoot\$path","$stage\previous-$path")
        $changed.Add($path)
        if([IO.File]::ReadAllText("$profileRoot\$path") -cne $content){throw $path}
    }
    'OK · Perfil instalado'
}catch{
    foreach($path in $changed){Copy-Item -LiteralPath "$stage\$path" -Destination "$profileRoot\$path" -Force}
    foreach($dir in $placed){[IO.Directory]::Move($dir,(Join-Path $stage (Split-Path $dir -Leaf)))}
    throw
}finally{
    if(!$Apply -and [IO.Path]::GetDirectoryName($stage) -eq $env:TEMP.TrimEnd('\') -and (Split-Path $stage -Leaf) -match '^LumaTrial-[a-f0-9]{32}$'){
        Remove-Item -LiteralPath $stage -Force -Recurse
    }
}
