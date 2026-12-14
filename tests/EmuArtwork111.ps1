#requires -Version 5.1
# Offline exercise of the actual serialised worker, including a locale collision.
$ErrorActionPreference='Stop'
$base=Join-Path ([IO.Path]::GetTempPath()) ('luma-art-'+[guid]::NewGuid().ToString('N'))
function Confirm-Art111($Ok,$Reason){if(!$Ok){throw $Reason}}
try{
    [void][IO.Directory]::CreateDirectory($base)
    $src=Join-Path (Split-Path $PSScriptRoot -Parent) 'installer'
    Copy-Item "$src\Emu110*","$src\SaveVolume110.ps1" $base
    . "$base\Emu110Core.ps1"
    [void](New-EmuFolder $script:EmuData)
    $rom=New-EmuFolder "$base\rom"
    Save-LumaJson110 $script:EmuStates @{profiles=@(@{id='switch';enabled=$true;folder=$rom})}
    $title='Orion.Rise.v1.0.0'
    foreach($file in "$title.nsp",'Orion [0100000000000800].nsp','Dawn [0100000000000000][v0].nsp'){
        [IO.File]::WriteAllText((Join-Path $rom $file),'fixture')
    }
    Update-EmuIndex -NoNetwork
    $rows=([IO.File]::ReadAllText($script:EmuIndex)|ConvertFrom-Json).games
    $first=$rows|Where-Object previousName -eq $title
    Confirm-Art111 ($rows.Count -eq 2 -and $first.name -eq 'Orion Rise' -and $first.generated) 'Filename or update recognition'
    Confirm-Art111 (Test-EmuPicture111 $first.cover) 'Missing poster'
    Confirm-Art111 (!(Test-EmuPicture111 "$rom\$title.nsp")) 'Unrecognised image accepted'
    $xml='<datafile><game><id>C000A</id><locale lang="EN"><title>Orion Rise!</title></locale><locale lang="ES"><title>Orion y Alba</title></locale></game><game><id>C000B</id><locale lang="EN"><title>Orion Rise!</title></locale></game></datafile>'
    $pack=New-EmuFolder "$base\pack"
    [IO.File]::WriteAllText("$pack\switchtdb.xml",$xml)
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [IO.Compression.ZipFile]::CreateFromDirectory($pack,"$script:EmuData\switchtdb.zip")
    $index=Get-SwitchCatalog111
    Confirm-Art111 ($index.orionrise.codes.Count -eq 2 -and $index.orionyalba.codes[0] -ceq 'C000A') 'Locale or region'
    $denied=$false
    try{Get-EmuResource111 'https://invalid.invalid/image.png' "$base\ignored"}catch{$denied=$true}
    Confirm-Art111 $denied 'Origin allowlist'
    $fixture=$first.cover
    function Get-EmuResource111($Uri,$Path){
        if($Uri -ceq 'https://art.gametdb.com/switch/coverHQ/US/C000B.jpg'){
            [IO.File]::Copy($fixture,$Path)
            return $true
        }
        return $false
    }
    Update-EmuPictures111
    Update-EmuIndex -NoNetwork
    $rows=([IO.File]::ReadAllText($script:EmuIndex)|ConvertFrom-Json).games
    $next=$rows|Where-Object id -eq $first.id
    Confirm-Art111 ($next.name -ceq 'Orion Rise!' -and !$next.generated -and $next.cover.EndsWith('.catalog.jpg')) 'Automated refresh'
    Confirm-Art111 (($rows|Where-Object name -eq 'Dawn').generated) 'Missing match'
    [IO.File]::Copy($fixture,"$rom\$title.png")
    Update-EmuIndex -NoNetwork
    $rescan=([IO.File]::ReadAllText($script:EmuIndex)|ConvertFrom-Json).games|Where-Object id -eq $first.id
    Confirm-Art111 ($rescan.cover.EndsWith($first.id+'.png') -and !$rescan.generated -and $rescan.name -ceq $next.name) 'Sidecar precedence'
    'PASS · Artwork, locales, invalid data, catalog replacement, local preference, stable identity and patch exclusion.'
}finally{
    $folder=[IO.DirectoryInfo]::new($base)
    if($folder.Parent.FullName.TrimEnd('\') -eq [IO.Path]::GetTempPath().TrimEnd('\') -and $folder.Name -match '^luma-art-[a-f0-9]{32}$'){
        Remove-Item -LiteralPath $folder.FullName -Recurse -Force
    }
}
