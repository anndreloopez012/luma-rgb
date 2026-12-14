#requires -Version 5.1
# Synthetic tests. No downloads, game files or live configuration.
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot '..\installer\Emu110BoxArt.ps1')
$script:Requests111=[Collections.Generic.List[string]]::new()
function Get-LumaArtText111([string]$Url){
    $script:Requests111.Add($Url)
    if($Url -match '/fbneo-split/'){
        return @(
        'game ('
        ' name "Jardín Azul II (USA)"'
        ' rom ( name jard2.zip size 0 )'
        ')'
        ) -join [Environment]::NewLine
    }
    if($Url -match '/trees/master$'){return '{"tree":[{"type":"tree","path":"Named_Boxarts","sha":"0123456789abcdef0123456789abcdef01234567"}]}'}
    if($Url -match '/trees/0123456789abcdef0123456789abcdef01234567$'){
        return '{"sha":"0123456789abcdef0123456789abcdef01234567","truncated":false,"tree":[
        {"mode":"100644","type":"blob","path":"Jardín Azul II (Europe).png","size":100},
        {"mode":"100644","type":"blob","path":"Jardín Azul II (USA) (En,Es) (Rev 1).png","size":200},
        {"mode":"100644","type":"blob","path":"Bay, The - Deep Sea (Japan).png","size":200},
        {"mode":"100644","type":"blob","path":"Cobalt (Demo).png","size":200},
        {"mode":"100644","type":"blob","path":"../Unsafe.png","size":200},
        {"mode":"120000","type":"blob","path":"Link.png","size":200},
        {"mode":"100644","type":"blob","path":"Over.png","size":4194305}]}'
    }
    throw 'Petición inesperada'
}
$dir111=Join-Path ([IO.Path]::GetTempPath()) ('LumaBoxArt-'+[guid]::NewGuid().ToString('N'))
try{
    foreach($id in 'n64','nds','3ds','gamecube','snes','gb','gba','ps1','ps2','ps3','ps4','arcade','sega'){
        $out111=@(Find-LumaBoxArt111 $id 'Jardin Azul II' $dir111)
        if($out111.Count -ne 1 -or $out111[0].name -cne 'Jardín Azul II' -or $out111[0].url -cnotmatch '^https://raw\.githubusercontent\.com/libretro-thumbnails/[\w-]+/master/Named_Boxarts/Jard%C3%ADn%20Azul%20II%20(?:%28|\()USA(?:%29|\)).+\.png$'){throw "Sin coincidencia exacta para $id"}
    }
    if((Find-LumaBoxArt111 arcade 'jard2' $dir111).name -cne 'Jardín Azul II'){throw 'Código FBNeo'}
    if((Find-LumaBoxArt111 gb 'The Bay: Deep Sea' $dir111 '.gbc').url -notmatch '/Nintendo_-_Game_Boy_Color/'){throw 'GBC'}
    if((Find-LumaBoxArt111 sega 'The Bay: Deep Sea' $dir111 '.gg').url -notmatch '/Sega_-_Game_Gear/'){throw 'Game Gear'}
    if($script:Requests111.Count -ne 31 -or ($script:Requests111 -match 'Azul|jard|Deep')){throw 'Índices duplicados o nombres enviados'}
    $script:Art111Memo.Clear()
    if(!(Find-LumaBoxArt111 n64 'Jardín Azul II' $dir111)){throw 'Caché sin conexión'}
    foreach($name in 'Jardín Azul','Jardín Azul III','Cobalt','Link','Unsafe','Over','The Bay'){
        if(Find-LumaBoxArt111 n64 $name $dir111){throw "Coincidencia incorrecta para $name"}
    }
    if((Find-LumaBoxArt111 '../' 'Unknown' $dir111) -or $script:Requests111.Count -ne 31){throw 'Acceso inesperado'}
    'OK. 13 sistemas, regiones, edición, códigos FBNeo, caché y rutas.'
}finally{
    $artPath111=Join-Path $dir111 'Libretro111'
    if([IO.Directory]::Exists($artPath111)){
        foreach($path111 in [IO.Directory]::GetFiles($artPath111,'*.txt')){[IO.File]::Delete($path111)}
        [IO.Directory]::Delete($artPath111)
        [IO.Directory]::Delete($dir111)
    }
}

# Local PARAM.SFO fixtures. One string record for TITLE with a 20 byte slot.
foreach($id in 'ps3','ps4'){
    $root111=Join-Path ([IO.Path]::GetTempPath()) ('LumaTitle-'+[guid]::NewGuid().ToString('N'))
    if($id -eq 'ps3'){
        $child111=Join-Path $root111 'USRDIR'
        $file111=Join-Path $child111 'EBOOT.BIN'
        $sfo111=Join-Path $root111 'PARAM.SFO'
    }else{
        $child111=Join-Path $root111 'sce_sys'
        $file111=Join-Path $root111 'eboot.bin'
        $sfo111=Join-Path $child111 'param.sfo'
    }
    try{
        [void][IO.Directory]::CreateDirectory($child111)
        [IO.File]::WriteAllBytes($file111,[byte[]]@(0))
        $bytes111=[byte[]]::new(64)
        [byte[]]$header111=0,80,83,70,1,1,0,0,36,0,0,0,44,0,0,0,1,0,0,0,0,0,4,2,0,0,0,0,20,0,0,0,0,0,0,0,84,73,84,76,69
        $header111.CopyTo($bytes111,0)
        $title111=[Text.Encoding]::UTF8.GetBytes('Jardín Azul II')
        $title111.CopyTo($bytes111,44)
        $bytes111[24]=$title111.Length+1
        [IO.File]::WriteAllBytes($sfo111,$bytes111)
        if((Get-LumaDiscTitle111 $id $file111) -cne 'Jardín Azul II'){throw "Error de título $id"}
        $bytes111[32]=250
        [IO.File]::WriteAllBytes($sfo111,$bytes111)
        if(Get-LumaDiscTitle111 $id $file111){throw "SFO malformado $id"}
    }finally{
        [IO.File]::Delete($file111)
        [IO.File]::Delete($sfo111)
        [IO.Directory]::Delete($child111)
        [IO.Directory]::Delete($root111)
    }
}
'OK. Lectura de TITLE y rechazo de offsets fuera de rango en PS3 y PS4.'
