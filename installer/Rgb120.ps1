#requires -Version 5.1
# OpenRGB 1.1 Windows x64 8e16de2, from the exact ZIP pinned in Deps65.ps1.
# Per-file digests enable verification of an existing installation without a download.
$LumaRgb120=@{}
foreach($line in [IO.File]::ReadAllLines((Join-Path $PSScriptRoot 'OpenRGB120.txt'))){
    if($line -cnotmatch '^([A-F0-9]{64})  ((?:[a-z]+\\)?[A-Za-z0-9_-]+(?:\.[0-9]+)?\.(?:exe|dll|bin))$'){throw 'Inventario de OpenRGB no válido.'}
    $LumaRgb120.Add($Matches[2],$Matches[1])
}
if($LumaRgb120.Count -ne 22 -or !$LumaRgb120.ContainsKey('OpenRGB.exe')){throw 'Inventario de OpenRGB incompleto.'}

function Assert-PlainRgb120([string]$Path){
    $entry=Get-Item -LiteralPath $Path -Force
    if($entry.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Ruta enlazada. Se conserva el motor original.'}
}
function Get-LumaRgbState120([string]$Target){
    if(!(Test-Path -LiteralPath $Target)){return 20}
    Assert-PlainRgb120 $Target
    if(![IO.Directory]::Exists($Target)){throw 'La ruta de OpenRGB no es una carpeta.'}
    foreach($rel in $LumaRgb120.Keys){
        $item=Join-Path $Target $rel
        $folder=Split-Path $item -Parent
        if(!(Test-Path -LiteralPath $folder -PathType Container)){return 21}
        Assert-PlainRgb120 $folder
        if(!(Test-Path -LiteralPath $item -PathType Leaf)){return 21}
        Assert-PlainRgb120 $item
        if((Get-FileHash -LiteralPath $item -Algorithm SHA256).Hash -ne $LumaRgb120[$rel]){return 21}
    }
    return 10
}

function Install-LumaRgb120([string]$App,[string]$Archive,[string]$Digest,[bool]$Repair){
    Assert-PlainRgb120 $App
    $target=Join-Path $App 'Rgb51'
    $state=Get-LumaRgbState120 $target
    if($state -eq 10){return 10}
    if($state -eq 21 -and !$Repair){return 21}
    $id=[guid]::NewGuid().ToString('N')
    $stage=Join-Path $App "rgb-stage-$id"
    $backup=Join-Path $App "Rgb51-backup-$id"
    if([IO.Directory]::Exists($stage)){throw 'Otra operación en curso.'}
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $lock=[IO.File]::Open($Archive,'Open','Read','Read')
    try{
        if((Get-FileHash -LiteralPath $Archive -Algorithm SHA256).Hash -ne $Digest){throw 'Descarga de OpenRGB no verificada.'}
        [IO.Compression.ZipFile]::ExtractToDirectory($Archive,$stage)
    }finally{$lock.Dispose()}
    $engine=Join-Path $stage 'OpenRGB Windows 64-bit'
    if((Get-LumaRgbState120 $engine) -ne 10){throw 'El motor descargado está incompleto.'}
    if((Get-LumaRgbState120 $target) -ne $state){throw 'La carpeta cambió durante la preparación.'}
    if($state -eq 21){[IO.Directory]::Move($target,$backup)}
    try{
        [IO.Directory]::Move($engine,$target)
    }catch{
        if($state -eq 21 -and !(Test-Path -LiteralPath $target)){[IO.Directory]::Move($backup,$target)}
        throw
    }
    [IO.Directory]::Delete($stage,$false)
    if($state -eq 21){return 22}
    return 10
}
