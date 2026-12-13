#requires -Version 5.1
# Per-user installer. Mirror integrations/playnite/game-services.ps1 pins and
# fresh-install defaults, without importing the user's account or changing market.
[CmdletBinding()]
param([switch]$Apply,[string]$Packages)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

function Get-LumaPlayniteAddons {
    @(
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
function Test-LumaAddonPresent($Item,[string]$Extensions){
    foreach($folder in [IO.Directory]::EnumerateDirectories($Extensions)){
        $name=[IO.Path]::GetFileName($folder)
        if($name -eq $Item.Name -or $name -eq $Item.Id){return $true}
        if([IO.File]::GetAttributes($folder) -band [IO.FileAttributes]::ReparsePoint){throw 'Directorio de extensiones enlazado.'}
        if([IO.File]::Exists("$folder\$($Item.Module)")){return $true}
        $yaml=[IO.FileInfo]::new("$folder\extension.yaml")
        if(!$yaml.Exists){continue}
        if(($yaml.Attributes -band [IO.FileAttributes]::ReparsePoint) -or $yaml.Length -gt 262144){throw 'Manifiesto local no comprobable.'}
        $text=[IO.File]::ReadAllText($yaml.FullName)
        if($text -match ('(?im)^\s*Id:\s*["'']?'+[regex]::Escape($Item.Name)+'["'']?\s*(?:#.*)?$')){return $true}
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
    if(!$pkg.Exists -or $pkg.Length -ne $Item.Size -or ($pkg.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Tamaño o ubicación inesperados.'}
    $stream=[IO.File]::Open($path,'Open','Read','Read')
    try{
        if((Get-FileHash -InputStream $stream -Algorithm SHA256).Hash -ne $Item.Hash){throw 'Huella SHA-256 incorrecta.'}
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
        if(!(Test-Path -LiteralPath $settings)){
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
$root=Join-Path ([Environment]::GetFolderPath('ApplicationData')) 'Playnite'
$program=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Playnite'
$guard={
    if(Get-Process -Name 'Playnite.FullscreenApp','Playnite.DesktopApp' -ErrorAction SilentlyContinue){throw 'Cierra Playnite.'}
    if(![IO.File]::Exists("$program\Playnite.FullscreenApp.exe")){throw 'Instala Playnite por usuario.'}
}
try{
    & $guard
    foreach($folder in $program,$root,"$root\Extensions","$root\ExtensionsData"){Assert-LumaAddonFolder $folder}
}catch{Write-Warning $_.Exception.Message;exit 2}
$result=0
foreach($item in Get-LumaPlayniteAddons){
    try{Install-LumaPlayniteAddon $item $root $Packages ([bool]$Apply) $guard}
    catch{Write-Warning "$($item.Name) omitido. $($_.Exception.Message)";$result=1}
}
exit $result
