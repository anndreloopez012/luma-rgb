#requires -Version 5.1
[CmdletBinding()]
param(
    [ValidateSet('Install')][string]$Action='Install',
    [AllowEmptyString()][string]$Selection=''
)
$ErrorActionPreference='Stop'

function Test-SaveEntry122([string]$Path,[bool]$Directory){
    try{$attributes=[IO.File]::GetAttributes($Path)}
    catch [IO.FileNotFoundException],[IO.DirectoryNotFoundException]{return $false}
    if(($attributes -band [IO.FileAttributes]::ReparsePoint) -or
       [bool]($attributes -band [IO.FileAttributes]::Directory) -ne $Directory){
        throw 'Se esperaba una ruta directa de partidas.'
    }
    return $true
}

function Initialize-LocalSaves122 {
    Assert-LumaFolder110 $PSScriptRoot
    $config=Join-Path $PSScriptRoot 'saves.json'
    $local=Join-Path $PSScriptRoot 'LocalSaves'
    $legacy=Join-Path $PSScriptRoot 'EmuData'
    $known=Test-SaveEntry122 $config $false
    if($known){
        $saved=[IO.File]::ReadAllText($config)|ConvertFrom-Json
        if(!$saved.root -or $saved.volume -notmatch '^[a-f0-9]{32}$'){throw 'Revisa la carpeta guardada.'}
        # Never follow an existing removable/custom destination during Setup.
        if($saved.root -notin @($local,$legacy)){return}
        $root=[string]$saved.root
    }else{
        # Older emulator profiles used EmuData\Partidas without a saves.json.
        $root=$local
        if((Test-SaveEntry122 $legacy $true) -and (Test-SaveEntry122 (Join-Path $legacy 'Partidas') $true)){
            $root=$legacy
        }
    }
    $marker=Join-Path $root '.luma-volume'
    [void](Test-SaveEntry122 $root $true)
    if(Test-SaveEntry122 $marker $false){
        if(([IO.FileInfo]::new($marker)).Length -gt 64){throw 'Marcador no reconocido.'}
        $tag=[IO.File]::ReadAllText($marker).Trim()
        if($tag -notmatch '^[a-f0-9]{32}$' -or ($known -and $tag -ne $saved.volume)){
            throw 'El marcador de esta carpeta no coincide.'
        }
    }elseif($known){throw 'Falta el marcador de tus partidas locales.'}

    $games=Join-Path $root 'Partidas'
    $folders=@($games,(Join-Path $root 'PC'))
    if(![string]::IsNullOrWhiteSpace($Selection)){
        $catalog=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'Emu110.lock.json'))|ConvertFrom-Json
        $ids=@($Selection.Split(',')|ForEach-Object {$_.Trim().ToLowerInvariant()}|Select-Object -Unique)
        foreach($id in $ids){
            if($id -cnotmatch '\A[a-z0-9]{1,16}\z' -or $id -cnotin $catalog.catalog.id){throw 'Consola desconocida.'}
            $folders+=Join-Path $games $id
        }
    }
    foreach($folder in $folders){[void](Test-SaveEntry122 $folder $true)}
    foreach($folder in $folders){
        Assert-LumaFolder110 $folder
        [void][IO.Directory]::CreateDirectory($folder)
    }
    if($known){return}
    # Move without replacement so that a concurrent selection in Luma wins.
    $stage=Join-Path $PSScriptRoot ('.local-saves-'+[guid]::NewGuid().ToString('N')+'.tmp')
    try{
        Set-LumaSaveRoot110 $stage $root
        [IO.File]::Move($stage,$config)
    }finally{
        if([IO.File]::Exists($stage)){[IO.File]::Delete($stage)}
    }
}

try{
    . (Join-Path $PSScriptRoot 'SaveVolume110.ps1')
    Initialize-LocalSaves122
    exit 0
}catch{
    Write-Output 'No se pudo preparar la carpeta local. Revisa Partidas en Luma. Se conserva la ruta anterior.'
    exit 1
}
