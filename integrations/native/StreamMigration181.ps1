#requires -Version 7.2
<#
.SYNOPSIS
Migra solo la biblioteca de un servidor Winpollo, Sunshine o Apollo del usuario.
.DESCRIPTION
Ejecutar como el usuario de la instalación, sin elevar. No instala ni reinicia
servicios. No publica juegos ni abre conexiones. Solo admite la entrada estándar
con UUID único y un comando Playnite conocido. Mantiene orden, UUID y ajustes.
La ruta de Luma.exe debe ser local y absoluta. Antes de cambiar el arranque,
el instalador verifica el ejecutable, abre la biblioteca y guarda la ruta y el
CatalogSHA256 original en su registro de recuperación. La huella del ejecutable
para Apply procede del manifiesto verificado de la compilación.
.EXAMPLE
$p = & $script -Action Inspect -Binary $exe
if($p.Status -eq 'Eligible'){
    & $script -Action Apply -Binary $exe -CatalogSHA256 $p.CatalogSHA256 -BinarySHA256 $verifiedBuildHash
}
.EXAMPLE
& $script -Action Restore -Binary $exe -CatalogSHA256 $previousCatalogSHA256

Restore acepta la huella original aunque el ejecutable haya desaparecido.
La copia de los bytes originales queda junto a apps.json. Los cambios posteriores
del servidor suspenden la restauración automática. En ese caso se conservan ambos
archivos. Un resultado Applied se refiere al archivo escrito, no a una recarga en
memoria. El servidor debe volver a leerlo cuando no haya transmisiones activas.
.EXAMPLE
pwsh -NoProfile -File tests/native/StreamMigration181.ps1 -LocalCatalog

El parámetro Trial solo admite un directorio de prueba bajo build\stream-181.
El ensayo no escribe en el servidor ni cambia la instalación.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('Inspect','Apply','Restore')][string]$Action,
    [Parameter(Mandatory)][string]$Binary,
    [ValidatePattern('\A[0-9A-Fa-f]{64}\z')][string]$CatalogSHA256,
    [ValidatePattern('\A[0-9A-Fa-f]{64}\z')][string]$BinarySHA256,
    [string]$InspectBuild,
    [switch]$UpgradeTrial,
    [ValidatePattern('\A[a-f0-9]{32}\z')][string]$Trial
)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
if(!$IsWindows -or ![Environment]::Is64BitProcess){throw 'Usa PowerShell de 64 bits para Windows.'}
if($Action -ne 'Inspect' -and !$CatalogSHA256){throw 'Falta la huella del catálogo original.'}
if($Action -eq 'Apply' -and !$BinarySHA256){throw 'Falta la huella de la compilación verificada.'}
if($UpgradeTrial -and !$Trial){throw 'Se requiere un ensayo de actualización.'}
if($InspectBuild -and ($Action -ne 'Inspect' -or [IO.Path]::GetFileName($InspectBuild) -ine 'Luma.exe')){throw 'El paquete se comprueba únicamente al inspeccionar.'}
$utf8=[Text.UTF8Encoding]::new($false,$true)
$maxCatalog=4MB

function Assert-Local181([string]$Path,[long]$MaxBytes){
    if($Path -notmatch '\A[A-Za-z]:\\' -or $Path.IndexOf(':',2) -ge 0 -or [IO.Path]::GetFullPath($Path) -cne $Path -or
        [IO.DriveInfo]::new([IO.Path]::GetPathRoot($Path)).DriveType -notin 'Fixed','Removable'){throw 'Ruta local no válida.'}
    $item=Get-Item -LiteralPath $Path -Force
    if($item.PSIsContainer -or $item.Length -lt 1 -or $item.Length -gt $MaxBytes -or $item.LinkType -or
        ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Archivo no válido o enlazado.'}
    for($dir=$item.Directory;$null -ne $dir;$dir=$dir.Parent){
        if(!$dir.Exists -or ($dir.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Directorio enlazado.'}
    }
}
function Get-Host181 {
    if($Trial){
        $repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
        if($UpgradeTrial){
            $base=Join-Path $repo "build\upgrade-181\$Trial"
            Assert-Local181 "$base\owner.txt" 32
            if([IO.File]::ReadAllText("$base\owner.txt") -cne $Trial -or $Binary -cne "$base\LumaPC\Luma.exe"){throw 'Ensayo de actualización no reconocido.'}
            if(!(Test-Path -LiteralPath "$base\Stream\config")){return}
            return "$base\Stream\config"
        }
        $base=Join-Path $repo "build\stream-181\$Trial"
        Assert-Local181 "$base\owner.txt" 32
        if([IO.File]::ReadAllText("$base\owner.txt") -cne $Trial -or $Binary -cne "$base\Native trial\Luma.exe"){throw 'Ensayo no reconocido.'}
        return "$base\config"
    }
    $local=[Environment]::GetFolderPath('LocalApplicationData')
    $programs=[Environment]::GetFolderPath('ProgramFiles')
    $services=@{
        WinpolloService="$local\WinhancedStreamingCompanion\Winpollo\config"
        SunshineService="$programs\Sunshine\config"
        ApolloService="$programs\Apollo\config"
    }
    $found=@(foreach($key in $services.Keys){
        if((Get-Service -Name $key -ErrorAction SilentlyContinue) -or [IO.File]::Exists("$($services[$key])\apps.json")){
            $services[$key]
        }
    })
    if($found.Count -gt 1){throw 'Hay varios servidores posibles. Se conserva el catálogo.'}
    if($found.Count -eq 1){return $found[0]}
}
function Assert-Config181 {
    $conf=Join-Path $folder 'sunshine.conf'
    if(![IO.File]::Exists($conf)){return}
    Assert-Local181 $conf 1MB
    foreach($line in [IO.File]::ReadAllLines($conf,$utf8)){
        if($line -match '^\s*file_apps\b' -and ($line -notmatch '^\s*file_apps\s*=\s*([^#]+?)\s*(#.*)?$' -or
            $Matches[1].Trim('"') -notin 'apps.json','./apps.json','.\apps.json',$file)){
            throw 'El servidor utiliza otra ruta de catálogo.'
        }
    }
}
function Get-Digest181([byte[]]$Bytes){[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($Bytes))}
function Read-Catalog181([string]$Path){
    Assert-Local181 $Path $maxCatalog
    $bytes=[IO.File]::ReadAllBytes($Path)
    if($bytes.Length -gt $maxCatalog){throw 'El catálogo excede el límite.'}
    return ,$bytes
}
function Get-Fields181([Text.Json.JsonElement]$Element){
    $fields=@{}
    foreach($p in $Element.EnumerateObject()){
        if($fields.ContainsKey($p.Name)){throw 'Campo JSON repetido.'}
        $fields[$p.Name]=$p
    }
    return $fields
}
function Test-Launcher181([Text.Json.JsonElement]$Node){
    # Test decoded strings too, including escaped names in the host's JSON.
    switch($Node.ValueKind.ToString()){
        String {return ($Node.GetString() -match 'Playnite\.(FullscreenApp|DesktopApp)\.exe|--biblioteca-luma')}
        Array {foreach($part in $Node.EnumerateArray()){if(Test-Launcher181 $part){return $true}}}
        Object {foreach($prop in $Node.EnumerateObject()){if(Test-Launcher181 $prop.Value){return $true}}}
    }
    return $false
}
function Get-Plan181([byte[]]$Bytes){
    # GetRawText preserves formatting, ordering and unknown fields. Never
    # serialize an entire hosting configuration after passing it through PS.
    $text=$utf8.GetString($Bytes)
    $raw=if($text.StartsWith([string][char]0xfeff,[StringComparison]::Ordinal)){$text.Substring(1)}else{$text}
    $doc=[Text.Json.JsonDocument]::Parse($raw)
    try{
        $top=Get-Fields181 $doc.RootElement
        if($top['apps'].Name -cne 'apps'){throw 'Se esperaba el catálogo de aplicaciones del servidor.'}
        if($top.ContainsKey('current_app') -and $top['current_app'].Value.ToString() -notin '','0'){
            throw 'El catálogo indica una transmisión activa. Se conserva el archivo.'
        }
        $apps=$top['apps'].Value
        $count=$apps.GetArrayLength()
        if($count -gt 2000){throw 'Demasiadas entradas.'}
        $seen=@{}
        $tagged=@{}
        $target=$null
        foreach($row in $apps.EnumerateArray()){
            $props=Get-Fields181 $row
            $name=$props['name'].Value.GetString()
            $uuid=[guid]::Empty
            if($props.ContainsKey('uuid')){
                $uuid=[guid]::ParseExact($props['uuid'].Value.GetString(),'D')
                $key=$uuid.ToString('N').Substring(0,16)
                if($seen.ContainsKey($uuid) -or $uuid -eq [guid]::Empty){throw 'Identificador duplicado o vacío.'}
                $seen[$uuid]=$true
                $tagged[$key]=1+[int]$tagged[$key]
            }
            if($name -ieq 'Playnite' -or $name -match '^Luma - Biblioteca \['){
                if($null -ne $target -or $uuid -eq [guid]::Empty){throw 'No hay una única biblioteca identificada.'}
                $target=$row
                $fields=$props
                $tag=$uuid.ToString('N').Substring(0,16)
                $label='Luma - Biblioteca ['+$tag+']'
                continue
            }
            if($name -match '^Luma - .* \[([0-9a-f]{16})\]$'){$tagged[$Matches[1]]=1+[int]$tagged[$Matches[1]]}
            foreach($key in 'cmd','detached','prep-cmd','undo-cmd'){
                if($props.ContainsKey($key) -and (Test-Launcher181 $props[$key].Value)){
                    throw 'Otra entrada del catálogo depende del lanzador.'
                }
            }
        }
        if($null -eq $target){return @{Status='Absent';Count=$count}}
        if($tagged[$tag] -ne 1){throw 'El identificador abreviado de la biblioteca es ambiguo.'}
        foreach($p in $target.EnumerateObject()){
            if($p.Name -cnotin 'name','uuid','cmd','detached','working-dir','image-path','allow-client-commands','elevated'){
                throw 'La biblioteca tiene opciones personalizadas.'
            }
        }
        if($fields['cmd'].Value.GetString() -cne '' -or $fields['allow-client-commands'].Value.GetBoolean() -or
            ($fields.ContainsKey('elevated') -and $fields['elevated'].Value.GetBoolean()) -or
            $fields['detached'].Value.GetArrayLength() -ne 1){throw 'Comando o permisos personalizados.'}
        $launch=$fields['detached'].Value[0].GetString()
        $work=$fields['working-dir'].Value.GetString()
        $libraryDir=[IO.Path]::GetDirectoryName($Binary)
        $libraryCmd='"'+$Binary+'" --biblioteca-luma'
        if($fields['name'].Value.GetString() -ceq $label -and $launch -ieq $libraryCmd -and $work -ieq $libraryDir){
            return @{Status='Native';Count=$count}
        }
        $old=[IO.Path]::Combine([Environment]::GetFolderPath('LocalApplicationData'),'Playnite')
        $stock='"'+$old+'\Playnite.FullscreenApp.exe" --startfullscreen --hidesplashscreen'
        if($fields['name'].Value.GetString() -ine 'Playnite' -or $launch -ine $stock -or $work -ine $old){
            throw 'La entrada no corresponde al acceso estándar de este usuario.'
        }
        $values=@{name=$label;detached=@($libraryCmd);'working-dir'=$libraryDir}
        if($fields.ContainsKey('image-path') -and $fields['image-path'].Value.GetString() -ieq 'playnite_boxart.png'){
            $values['image-path']=''
        }
        $source=$target.GetRawText()
        $offset=$text.IndexOf($source,[StringComparison]::Ordinal)
        if($offset -lt 0 -or $offset -ne $text.LastIndexOf($source,[StringComparison]::Ordinal)){throw 'Entrada ambigua.'}
        $patch=$source
        foreach($key in $values.Keys){
            $pair=$fields[$key].ToString()
            $pos=$patch.IndexOf($pair,[StringComparison]::Ordinal)
            if($pos -lt 0){throw 'No se pudo ubicar el campo.'}
            $length=$fields[$key].Value.GetRawText().Length
            $value=ConvertTo-Json -Compress -InputObject $values[$key]
            $pos+=$pair.Length-$length
            $patch=$patch.Remove($pos,$length).Insert($pos,$value)
        }
        $result=$utf8.GetBytes($text.Remove($offset,$source.Length).Insert($offset,$patch))
        if($result.Length -gt $maxCatalog){throw 'El catálogo nuevo excede el límite.'}
        return @{Status='Eligible';Count=$count;Bytes=$result}
    }finally{$doc.Dispose()}
}

function Write-Exclusive181([string]$Path,[byte[]]$Bytes){
    $out=[IO.File]::Open($Path,'CreateNew','Write','None')
    try{$out.Write($Bytes);$out.Flush($true)}finally{$out.Dispose()}
}
function Switch-Catalog181([string]$Before,[byte[]]$After){
    $afterHash=Get-Digest181 $After
    $temp=$file+'.'+[guid]::NewGuid().ToString('N')
    $displaced=$temp+'.previous'
    Write-Exclusive181 $temp $After
    try{
        Assert-Config181
        if((Get-Digest181 (Read-Catalog181 $temp)) -ne $afterHash -or
           (Get-Digest181 (Read-Catalog181 $file)) -ne $Before){throw 'El catálogo cambió durante la preparación.'}
        [IO.File]::Replace($temp,$file,$displaced)
        # Check what ReplaceFile displaced, including a change in the small
        # interval after the last read. Do not undo a subsequent external edit.
        if((Get-Digest181 (Read-Catalog181 $displaced)) -ne $Before){
            if((Get-Digest181 (Read-Catalog181 $file)) -eq $afterHash){
                [IO.File]::Replace($displaced,$file,$temp+'.rejected')
            }
            throw 'Se ha conservado una edición simultánea.'
        }
        if((Get-Digest181 (Read-Catalog181 $file)) -ne $afterHash){throw 'Se detectó una edición posterior.'}
        [IO.File]::Delete($displaced)
    }finally{if([IO.File]::Exists($temp)){[IO.File]::Delete($temp)}}
}
function Confirm-Binary181 {
    # During preflight the real target may still be the previous launcher.
    # Apply and recovery never use the staged executable as a launch target.
    if($Action -eq 'Inspect' -and $InspectBuild){$Binary=$InspectBuild}
    Assert-Local181 $Binary 512MB
    # Inspect the manifest without loading or starting the executable. The
    # older desktop application also used the assembly name Luma.
    $stream=[IO.File]::OpenRead($Binary)
    try{
        $pe=[Reflection.PortableExecutable.PEReader]::new($stream)
        try{
            $reader=[Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($pe)
            if($reader.GetString($reader.GetAssemblyDefinition().Name) -cne 'Luma'){throw 'El ejecutable no es Luma.'}
            $resources=@(foreach($r in $reader.ManifestResources){$reader.GetString($reader.GetManifestResource($r).Name)})
            foreach($name in 'ClassicRail.xaml','ClassicHome.xaml','ClassicSky.xaml','ClassicDock.xaml'){
                if($name -cnotin $resources){throw 'El ejecutable carece de la biblioteca integrada.'}
            }
        }finally{$pe.Dispose()}
    }finally{$stream.Dispose()}
    $hash=(Get-FileHash -LiteralPath $Binary -Algorithm SHA256).Hash
    if($BinarySHA256 -and $hash -ne $BinarySHA256){throw 'Cambió el ejecutable verificado.'}
    return $hash
}
if($Binary -notmatch '\A[A-Za-z]:\\.+\\Luma\.exe\z' -or $Binary -match '[\x00-\x1F"%$]' -or
    $Binary.IndexOf(':',2) -ge 0 -or [IO.Path]::GetFullPath($Binary) -cne $Binary){throw 'Destino de Luma no válido.'}
$folder=Get-Host181
if(!$folder){
    if($Action -ne 'Inspect'){throw 'No se localizó el servidor.'}
    return [pscustomobject]@{Status='NotConfigured';Count=0;CatalogSHA256=$null;BinarySHA256=$null}
}
$file=Join-Path $folder 'apps.json'
Assert-Config181
$original=Read-Catalog181 $file
$hash=Get-Digest181 $original
if($Action -eq 'Inspect'){
    $plan=Get-Plan181 $original
    return [pscustomobject]@{Status=$plan.Status;Count=$plan.Count;CatalogSHA256=$hash;BinarySHA256=(Confirm-Binary181)}
}
$backup=$file+'.luma-'+$CatalogSHA256.ToUpperInvariant()+'.bak'
$lock=[IO.FileStream]::new($file+'.luma181.lock','CreateNew','ReadWrite','None',1,[IO.FileOptions]::DeleteOnClose)
try{
    if((Get-Digest181 (Read-Catalog181 $file)) -ne $hash){throw 'El servidor cambió antes de adquirir el bloqueo.'}
    if($Action -eq 'Apply'){$null=Confirm-Binary181}
    if($hash -eq $CatalogSHA256){
        if($Action -eq 'Restore'){return 'Original'}
        $saved=$original
    }else{
        $saved=Read-Catalog181 $backup
        if((Get-Digest181 $saved) -ne $CatalogSHA256){throw 'La copia de recuperación ha cambiado.'}
    }
    $plan=Get-Plan181 $saved
    if($plan.Status -ne 'Eligible' -or (Get-Plan181 $plan.Bytes).Status -ne 'Native'){throw 'No se puede verificar el cambio.'}
    $nextHash=Get-Digest181 $plan.Bytes
    if($Action -eq 'Restore'){
        if($hash -ne $nextHash){throw 'Se conserva el catálogo actual porque recibió cambios adicionales.'}
        Switch-Catalog181 $nextHash $saved
        return 'Restored'
    }
    if($hash -eq $nextHash){return 'Native'}
    if($hash -ne $CatalogSHA256){throw 'El catálogo cambió después de la revisión.'}
    if(![IO.File]::Exists($backup)){
        $new=$file+'.'+[guid]::NewGuid().ToString('N')+'.backup'
        Write-Exclusive181 $new $saved
        [IO.File]::Move($new,$backup)
    }
    if((Get-Digest181 (Read-Catalog181 $backup)) -ne $hash){throw 'Copia de recuperación no válida.'}
    $null=Confirm-Binary181
    Switch-Catalog181 $hash $plan.Bytes
    return 'Applied'
}finally{$lock.Dispose()}
