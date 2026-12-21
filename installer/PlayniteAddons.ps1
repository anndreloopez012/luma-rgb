#requires -Version 5.1
# Per-user installer. Add package files, never sessions or library data.
# -Apply installs social add-ons. -ConsoleExtras also installs providers and pad
# monitoring, optionally on their own with -SkipSocial. No Discord opt-in here.
[CmdletBinding()]
param([switch]$Apply,[string]$Packages,[switch]$ConsoleExtras,[switch]$SkipSocial)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

function Get-LumaPlayniteAddons {
    param([switch]$ConsoleExtras,[switch]$SkipSocial)
    if(!$SkipSocial){@(
        @{Name='SteamFriendsFullscreen_d8d67c7e-a797-45d7-ae44-3d53ddecc8d1';Id='d8d67c7e-a797-45d7-ae44-3d53ddecc8d1';
          Module='SteamFriendsFullscreen.dll';Version='2.0';Size=3561218;Hash='5CDC290298DA897F91883E463AED7B8C95BBF68A3233B122F51D6CA6F28097E9'
          Source='https://github.com/Mike-Aniki/Steam_Friends_Fullscreen/releases/download/v2.0/'
          Config=@{NotifyOnGameStart=$false;NotifyOnConnect=$false;ShowOffline=$false}},
        @{Name='playnite-successstory-plugin';Id='cebe6d32-8c46-4459-b993-5a5189d60788';
          Module='SuccessStory.dll';Version='3.7.1';Size=4439792;Hash='EC670F5E5899E563237FABE4636A909CE67AA10E834C7273C773517095FC9FB6'
          Source='https://github.com/Lacro59/playnite-successstory-plugin/releases/download/v3.7.1/'
          Config=@{AutoImport=$false;AutoImportOnInstalled=$false;EnableImageCache=$false;EnableTag=$false;EnableManual=$false;EnableOneGameView=$true
            EnableSteam=$true;EnableEpic=$true;EnableGog=$true;EnableXbox=$true;EnableXbox360Achievements=$false;UseLocalised=$true
            ShowHiddenTitle=$false;ShowHiddenDescription=$false;ShowHiddenIcon=$false
            SteamStoreSettings=@{UseApi=$false;UseAuth=$true};EpicStoreSettings=@{UseAuth=$true};GogStoreSettings=@{UseAuth=$true}}}
    )}
    if(!$ConsoleExtras){return}
    # Each Playnite catalog URL is listed under /download/extensions/manifests/<Name>.yaml.
    # SHA-256 pins a reviewed package, not a floating "latest" manifest. Some releases
    # were rebuilt under the same version. Keep the previously reviewed archives
    # usable offline. The four library/IGDB rebuilds are from bf2275a0 (2026-12-17).
    $catalog='https://playnite.link/download/extensions/bins/'
    @(
        @{Name='SteamLibrary_Builtin';Id='cb91dfc9-b977-43bf-8e70-55f46e410fab'
          Source=$catalog;Module='SteamLibrary.dll';Version='2.52';Size=1410722;Hash='EDA478C737D2299B94F072EEB6314A620F2ED9CFF9A99298041527E106122329'},
        @{Name='EpicGamesLibrary_Builtin';Id='00000002-dbd1-46c6-b5d0-b1ba559d10e4'
          Source=$catalog;Module='EpicLibrary.dll';Version='2.35';Size=214960;Hash='00570F4A60263554423D15EE922626D6F97190C8001542ABA3D2644F1DE1934A'
          PreviousSize=214950;PreviousHash='9D68CEEEBAF5394C8A02D8614D6913F8E326F490A1A9C1B11DC1FAE364C08E16'},
        @{Name='GogLibrary_Builtin';Id='aebe8b7c-6dc3-4a66-af31-e7375c6b5e9e'
          Source=$catalog;Module='GogLibrary.dll';Version='2.26';Size=242288;Hash='FAC929C754473660B0E5A5CA5F83AFA5705E202BE47AAB0EF3F7D9817EA6ACF0'
          PreviousSize=242287;PreviousHash='B0E9646B72BC05CCA96150EA0067A57BC9C7C7E38ABB9DC89CEDD5BB8BFB7ACC'},
        @{Name='XboxLibrary_Builtin';Id='7e4fbb5e-2ae3-48d4-8ba0-6b30e7a4e287'
          Source=$catalog;Module='XboxLibrary.dll';Version='2.17';Size=1905036;Hash='7BA83153D31D4B2D949F48C48C99D26B6E358C942024EB8FE54BBAAA150B646B'
          PreviousSize=1905027;PreviousHash='AD9D3A2E451440E24CDED3DE410EA141986FB07756413150AC7D834123A63F02'},
        @{Name='IGDBMetadata_Builtin';Id='000001db-dbd1-46c6-b5d0-b1ba559d10e4'
          Source=$catalog;Module='IGDBMetadata.dll';Version='2.15';Size=272760;Hash='491296AC249C7C280400F13A10A7CDB96D7463B1F6EDA6FD2E389A11D579D407'
          PreviousSize=272750;PreviousHash='4E300A894D02B4071634BF0D356E788DDB3CA7B7178F9BCD08833385BA396136'},
        @{Name='Universal_Steam_Metadata';Id='f2db8fb1-4981-4dc4-b087-05c782215b72'
          Source=$catalog;Module='UniversalSteamMetadata.dll';Version='2.26';Size=1316865;Hash='60768DE9D605F8C1A39BF9B89005BF3377431446F33959EE716714ED2C5C47E4'
          PreviousSize=1316863;PreviousHash='25E8B7AD9CCAD3ABB3BA019AE79EE22984E51F467410E856BE939AD4C7E008A0'},
        @{Name='ControllerSessionManager_6f3e7a21-98f4-4f2b-92ad-3fc0e6e941dc';Id='6f3e7a21-98f4-4f2b-92ad-3fc0e6e941dc'
          Source='https://github.com/Naerian/playnite-nx-session-controller-manager/releases/download/v1.0.43/'
          Module='ControllerSessionManager.dll';Version='1.0.43';Size=4932281;Hash='F5B17DDD3D1483801019013805C3F7F467FA5843EFBDFF9CDB1E1F08C3771A93'
          Config=@{SettingsSchemaVersion=25;EnableMonitoring=$true;AutoUpdateControllerDatabase=$false
            EnableSessionTracking=$false;ShowDisconnectOverlay=$false;PauseGameOnDisconnect=$false
            ForcePauseOfflineGames=$false;AutoPauseMode='None';ShowDesktopControllerNotifications=$false
            ShowDesktopLowBatteryNotifications=$false;ShowFullscreenControllerNotifications=$true
            ShowFullscreenLowBatteryNotifications=$true;EnableNotificationSounds=$false
            NotificationScalePercent=95;NotificationDurationMilliseconds=2800}}
    )
}

function Assert-LumaAddonFolder([string]$Path){
    $dir=[IO.DirectoryInfo]::new($Path)
    if($dir.FullName -notmatch '^[A-Za-z]:\\'){throw 'Ruta local requerida.'}
    while($dir){
        if(!$dir.Exists -or ($dir.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Ruta de Playnite ausente o enlazada.'}
        $dir=$dir.Parent
    }
}
function Initialize-LumaAddonFolders([string]$Root,[bool]$Write,[scriptblock]$Guard){
    # A new Playnite user can have the program and theme without ExtensionsData.
    # Never synthesize config.json, which would interfere with the first-run wizard.
    Assert-LumaAddonFolder ([IO.Path]::GetDirectoryName($Root))
    foreach($folder in $Root,"$Root\Extensions","$Root\ExtensionsData"){
        if(![IO.Directory]::Exists($folder)){
            if(!$Write){throw 'El perfil de Playnite todavía no existe.'}
            & $Guard
            Assert-LumaAddonFolder ([IO.Path]::GetDirectoryName($folder))
            [void][IO.Directory]::CreateDirectory($folder)
        }
        Assert-LumaAddonFolder $folder
    }
}
function Test-LumaAddonPresent($Item,[string]$Extensions){
    foreach($folder in [IO.Directory]::EnumerateDirectories($Extensions)){
        $name=[IO.Path]::GetFileName($folder)
        if([IO.File]::GetAttributes($folder) -band [IO.FileAttributes]::ReparsePoint){throw 'Directorio de extensiones enlazado.'}
        $claimed=($name -eq $Item.Name -or $name -eq $Item.Id)
        $module=[IO.FileInfo]::new("$folder\$($Item.Module)")
        $yaml=[IO.FileInfo]::new("$folder\extension.yaml")
        if(!$yaml.Exists){
            if($claimed -or $module.Exists){throw 'Extensión incompleta. Se conserva intacta.'}
            continue
        }
        if(($yaml.Attributes -band [IO.FileAttributes]::ReparsePoint) -or $yaml.Length -gt 262144){throw 'Manifiesto local no comprobable.'}
        $text=[IO.File]::ReadAllText($yaml.FullName)
        if($claimed -or $module.Exists -or $text -match ('(?im)^\s*Id:\s*["'']?'+[regex]::Escape($Item.Name)+'["'']?\s*(?:#.*)?$')){
            if(!$module.Exists -or !$module.Length -or ($module.Attributes -band [IO.FileAttributes]::ReparsePoint)){
                throw 'Módulo ausente o enlazado. Se conserva intacto.'
            }
            return $true
        }
    }
    return $false
}
function Receive-LumaAddon($Item,[string]$Stage,[string]$Cache){
    $file=$Item.Name+'_'+$Item.Version.Replace('.','_')+'.pext'
    if($Cache){
        Assert-LumaAddonFolder $Cache
        $path=Join-Path $Cache $file
    }else{
        $path=Join-Path $Stage $file
        $url=$Item.Source+$file
        & "$env:SystemRoot\System32\curl.exe" -q -fsSL --proto '=https' --proto-redir '=https' --max-redirs 5 --connect-timeout 10 --max-time 70 --max-filesize $Item.Size -o $path $url
        if($LASTEXITCODE){throw 'Descarga incompleta.'}
    }
    $pkg=[IO.FileInfo]::new($path)
    $pin=$Item.Hash
    if($Item.PreviousHash -and $pkg.Exists -and $pkg.Length -eq $Item.PreviousSize){$pin=$Item.PreviousHash}
    elseif(!$pkg.Exists -or $pkg.Length -ne $Item.Size){throw 'Tamaño inesperado.'}
    if($pkg.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Ubicación inesperada.'}
    $stream=[IO.File]::Open($path,'Open','Read','Read')
    try{
        if((Get-FileHash -InputStream $stream -Algorithm SHA256).Hash -ne $pin){throw 'Huella SHA-256 incorrecta.'}
        $stream.Position=0
        $archive=[IO.Compression.ZipArchive]::new($stream,[IO.Compression.ZipArchiveMode]::Read,$true)
        try{
            $destination=Join-Path $Stage $Item.Name
            [void][IO.Directory]::CreateDirectory($destination)
            foreach($entry in $archive.Entries){
                $fileName=$entry.FullName.Replace('/','\')
                $target=[IO.Path]::GetFullPath((Join-Path $destination $fileName))
                if($fileName.Contains(':') -or [IO.Path]::IsPathRooted($fileName) -or
                    !$target.StartsWith($destination+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Ruta de archivo no admitida.'}
                if($fileName.EndsWith('\')){continue}
                [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target))
                [IO.Compression.ZipFileExtensions]::ExtractToFile($entry,$target,$false)
            }
        }finally{$archive.Dispose()}
    }finally{$stream.Dispose()}
    $manifest=[IO.File]::ReadAllLines("$destination\extension.yaml")
    if("Id: $($Item.Name)" -notin $manifest -or "Version: $($Item.Version)" -notin $manifest -or
        "Module: $($Item.Module)" -notin $manifest -or ![IO.File]::Exists("$destination\$($Item.Module)")){throw 'Manifiesto no reconocido.'}
}
function Install-LumaPlayniteAddon($Item,[string]$Root,[string]$Cache,[bool]$Write,[scriptblock]$Guard){
    $extensions=Join-Path $Root 'Extensions'
    $data=Join-Path $Root 'ExtensionsData'
    foreach($folder in $Root,$extensions,$data){Assert-LumaAddonFolder $folder}
    $name=$Item.Name
    if(Test-LumaAddonPresent $Item $extensions){"Se conserva $name";return}
    $stage=Join-Path $Root ('luma-addons-'+[guid]::NewGuid().ToString('N'))
    [void](New-Item -Path $stage -ItemType Directory)
    try{
        Receive-LumaAddon $Item $stage $Cache
        if(!$Write){"Verificado $name";return}
        & $Guard
        foreach($folder in $stage,$extensions,$data){Assert-LumaAddonFolder $folder}
        if(Test-LumaAddonPresent $Item $extensions){"Se conserva $name";return}
        $settings=Join-Path $data $Item.Id
        $created=$false
        if($null -eq $Item.Config){
            # Store and metadata providers own their credentials and import defaults.
        }elseif(!(Test-Path -LiteralPath $settings)){
            [void][IO.Directory]::CreateDirectory("$stage\defaults")
            [IO.File]::WriteAllText("$stage\defaults\config.json",($Item.Config|ConvertTo-Json -Depth 5))
            [IO.Directory]::Move("$stage\defaults",$settings)
            $created=$true
        }else{Assert-LumaAddonFolder $settings}
        try{
            & $Guard
            [IO.Directory]::Move("$stage\$name","$extensions\$name")
        }catch{
            if($created -and ![IO.Directory]::Exists("$extensions\$name")){
                [IO.Directory]::Move($settings,"$stage\defaults")
            }
            throw
        }
        "Instalado $name"
    }finally{
        if([IO.Path]::GetDirectoryName($stage) -eq $Root -and [IO.Path]::GetFileName($stage) -match '^luma-addons-[a-f0-9]{32}$'){
            Assert-LumaAddonFolder $stage
            Remove-Item -LiteralPath $stage -Recurse -Force
        }
    }
}

if($MyInvocation.InvocationName -eq '.'){return}
if($SkipSocial -and !$ConsoleExtras){Write-Warning 'No se seleccionó ningún complemento.';exit 1}
$root=Join-Path ([Environment]::GetFolderPath('ApplicationData')) 'Playnite'
$program=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Playnite'
$guard={
    if(Get-Process -Name 'Playnite.FullscreenApp','Playnite.DesktopApp' -ErrorAction SilentlyContinue){throw 'Cierra Playnite.'}
    if([IO.File]::Exists("$root\extinstalls.json")){throw 'Completa las instalaciones pendientes de Playnite y ciérralo.'}
    if(![IO.File]::Exists("$program\Playnite.FullscreenApp.exe")){throw 'Instala Playnite por usuario.'}
    if(![IO.File]::Exists("$program\Playnite.dll") -or (Get-Item -LiteralPath "$program\Playnite.dll").VersionInfo.ProductVersion -notmatch '^10\.67(\.0)*$'){
        throw 'Se necesita Playnite 10.67 para estos complementos.'
    }
}
try{
    & $guard
    Assert-LumaAddonFolder $program
    Initialize-LumaAddonFolders $root ([bool]$Apply) $guard
}catch{Write-Warning $_.Exception.Message;exit 2}
$result=0
foreach($item in Get-LumaPlayniteAddons -ConsoleExtras:$ConsoleExtras -SkipSocial:$SkipSocial){
    try{Install-LumaPlayniteAddon $item $root $Packages ([bool]$Apply) $guard}
    catch{Write-Warning "$($item.Name) omitido. $($_.Exception.Message)";$result=1}
}
exit $result
