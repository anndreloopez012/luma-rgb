#requires -Version 5.1
# Audit the actual Git index, not a recursive copy of the working tree.
# Optional release input: one ZIP, a Luma installer or a folder of media.
# Inno executables and disk slices are opaque. Validate their input allowlists
# during the build and compare release SHA-256 hashes independently.
[CmdletBinding()]
param([Alias('Media','PackageDirectory')][string[]]$MediaPath=@())
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
$script:checked113=0
$script:media113=0
$script:opaque113=0
$script:size113=0L
$script:scope113='Preparación'
$script:problem113='No se pudo leer el contenido de manera segura.'
function Deny-Private113([string]$Reason){
    $script:problem113=$Reason
    throw 'Private content check failed'
}
function Test-Name113([string]$Name,[bool]$Media){
    $path=$Name.Replace('\','/').TrimEnd('/')
    if(!$path -or $path.Length -gt 1024 -or $path -match '(^/|//|:|[\x00-\x1f]|(^|/)\.{1,2}(/|$)|[ .](/|$))'){return $false}
    if($path -match '(^|/)(LumaPC|EmuData|ManbaConsola|ExtensionsData|library|covers|roms?|games|juegos|dlcs?|game[-_ ]?updates?|saves?|savedata|savestates?|partidas|memorycards|firmware|bios|keys|nand)(/|$)'){return $false}
    if($path -match '(^|/)updates(/|$)' -and $path -cne 'updates/windows.json'){return $false}
    $leaf=$path.Split('/')[-1]
    if($leaf -match '^(audio(-select)?[0-9]+|state|widget|click|diagnostico|estado|juegos-locales)\.txt$'){return $false}
    if($leaf -match '^(prod|title|console|dev|bis|master)\.keys?' -or $leaf -match '\.(bak|backup|tmp|user|keys?|keyset|db|sqlite\d*|dmp|log)(\.|$)'){return $false}
    if($leaf -match '\.json$' -and $path -notmatch '^(updates/windows\.json|installer/Emu110\.lock\.json|scripts/(desktop-)?packages\.json|companions/wake/ios/App/Assets\.xcassets/(AppIcon\.appiconset/)?Contents\.json|docs/catalogo/estudio-(luces|mando)\.json)$'){return $false}
    if($leaf -match '\.bin$'){return $Media -and $leaf -match '^Luma-Bundle-\d{2,4}-[1-9]\d?\.bin$'}
    if($leaf -match '\.exe$'){return $Media -and $leaf -match '^Luma-(?:(?:Bundle|Setup)-\d{2,4}|[0-9]+(?:\.[0-9]+){1,2}-Windows-x64)\.exe$'}
    if($leaf -match '\.(pext|pthm|zip|dll|wav)$'){
        return $Media -and ($leaf -match '^Luma-(Hub|Deck)-[0-9.]+-(Windows|Playnite)\.zip$' -or
           $leaf -match '^(LumaCollections-[0-9.]+\.pext|LumaDeck-[0-9.]+\.pthm|LumaCollections\.dll)$' -or
           $path -match '(^|/)Audio/(activation|navigation|background)\.wav$')
    }
    # Source formats are an allowlist. Unknown binary and archive formats
    # (including game dumps, firmware, save states and keys) stay outside.
    return $leaf -match '^(\.gitignore|\.gitattributes|LICENSE)$' -or
        $leaf -match '\.(cs|ps1|md|png|cjs|txt|js|json|xml|swift|css|java|yml|yaml|gradle|iss|manifest|plist|ico|html|sh|svg|entitlements|webmanifest|xaml|xcprivacy|xcscheme|pbxproj)$'
}
function Assert-Content113([string]$Name,[byte[]]$Bytes){
    if($Name -match '\.png$'){
        if($Bytes.Length -lt 12 -or [BitConverter]::ToString($Bytes,0,8) -ne '89-50-4E-47-0D-0A-1A-0A'){Deny-Private113 'Imagen PNG no reconocida.'}
        return
    }
    if($Name -match '\.ico$'){
        if($Bytes.Length -lt 6 -or [BitConverter]::ToString($Bytes,0,4) -ne '00-00-01-00'){Deny-Private113 'Icono no reconocido.'}
        return
    }
    if($Name -match '\.dll$'){
        if($Bytes.Length -lt 2 -or $Bytes[0] -ne 77 -or $Bytes[1] -ne 90){Deny-Private113 'Biblioteca no reconocida.'}
        return
    }
    if($Name -match '\.wav$'){
        if($Bytes.Length -lt 12 -or [Text.Encoding]::ASCII.GetString($Bytes,0,4) -ne 'RIFF' -or [Text.Encoding]::ASCII.GetString($Bytes,8,4) -ne 'WAVE'){Deny-Private113 'Audio no reconocido.'}
        return
    }
    if($Bytes.Length -gt 1 -and $Bytes[0] -eq 255 -and $Bytes[1] -eq 254){$t=[Text.Encoding]::Unicode.GetString($Bytes)}
    else{$t=[Text.Encoding]::UTF8.GetString($Bytes)}
    if($t.Contains([string][char]0) -or $t -match '^(PFS0|NCA[0-9]|PK\x03\x04|7z\xBC\xAF)'){Deny-Private113 'Binario con extensión de texto.'}
    if($t -match '(?im)-----BEGIN (?:RSA |EC |OPENSSH |ENCRYPTED )?PRIVATE KEY-----|^\s*(?:(?:master|titlekek|key_area_key_(?:application|ocean|system))_(?:key_)?[0-9a-f]{2}|[0-9a-f]{32})\s*=\s*[0-9a-f]{32,64}\s*$'){Deny-Private113 'Posible material de claves.'}
    if($t -match '(?i)\b[a-z]:[\\/]+Users[\\/]+(?!Public[\\/]|Default[\\/]|<)[^\\/"\r\n]{1,80}[\\/]'){Deny-Private113 'Ruta de una cuenta de Windows.'}
    if($t -match '(?i)"(?:firmware|bios|updates|saves|roms|folder|keyspath)"\s*:\s*"[a-z]:[\\/]+'){Deny-Private113 'Rutas de emulación locales.'}
}
function New-GitReader113([string]$Args113){
    $p=[Diagnostics.ProcessStartInfo]::new()
    $p.FileName=$script:git113
    $p.Arguments=$Args113
    $p.WorkingDirectory=$repo
    $p.CreateNoWindow=$true
    $p.UseShellExecute=$false
    $p.RedirectStandardInput=$true
    $p.RedirectStandardOutput=$true
    $p.RedirectStandardError=$true
    $p.StandardOutputEncoding=[Text.Encoding]::UTF8
    return [Diagnostics.Process]::Start($p)
}
function Test-Index113 {
    $script:scope113='Índice Git'
    $cmd=Get-Command git.exe -CommandType Application -ErrorAction SilentlyContinue |Select-Object -First 1
    $script:git113=if($cmd){$cmd.Source}else{Join-Path $env:LOCALAPPDATA 'Programs\Git\cmd\git.exe'}
    if(![IO.File]::Exists($script:git113)){Deny-Private113 'Se requiere Git para revisar el índice.'}
    $list=New-GitReader113 'ls-files --stage -z'
    try{
        $list.StandardInput.Close()
        $rows=$list.StandardOutput.ReadToEnd().Split([char]0)
        $list.WaitForExit()
        if($list.ExitCode -or $rows.Length -lt 2){Deny-Private113 'Índice no disponible.'}
    }finally{$list.Dispose()}
    $proc=New-GitReader113 'cat-file --batch'
    try{
        $reader=$proc.StandardOutput.BaseStream
        foreach($row in $rows){
            if(!$row){continue}
            if($row -notmatch '\A100(?:644|755) ([a-f0-9]{40,64}) 0\t(.+)\z'){Deny-Private113 'Entrada no regular o conflicto sin resolver.'}
            $oid=$Matches[1];$name=$Matches[2]
            $script:scope113='Índice Git · objeto '+$oid.Substring(0,10)
            if(!(Test-Name113 $name $false)){Deny-Private113 'Archivo fuera de los formatos públicos.'}
            $proc.StandardInput.WriteLine($oid)
            $proc.StandardInput.Flush()
            $header=''
            while($header.Length -lt 128){
                $byte=$reader.ReadByte()
                if($byte -lt 0){Deny-Private113 'Lectura incompleta del índice.'}
                if($byte -eq 10){break}
                $header+=[char]$byte
            }
            if($header -notmatch '^(?:[0-9a-f]{40,64}) blob ([0-9]+)$' -or [long]$Matches[1] -gt 8MB){Deny-Private113 'Objeto no verificable o mayor de 8 MiB.'}
            $data=[byte[]]::new([int]$Matches[1])
            $at=0
            while($at -lt $data.Length){
                $read=$reader.Read($data,$at,$data.Length-$at)
                if($read -le 0){Deny-Private113 'Lectura incompleta del objeto.'}
                $at+=$read
            }
            if($reader.ReadByte() -ne 10){Deny-Private113 'Respuesta de Git no reconocida.'}
            Assert-Content113 $name $data
            $script:checked113++
        }
    }finally{
        $proc.StandardInput.Close()
        $proc.StandardOutput.Close()
        $proc.Dispose()
    }
}
function Test-ReleaseEntry113([string]$Name,[IO.Stream]$Stream,[long]$Length,[int]$Depth){
    $script:media113++
    $script:size113+=$Length
    $script:scope113='Distribución · entrada '+$script:media113
    if($Depth -gt 4 -or $script:media113 -gt 4096 -or $Length -gt 128MB -or $Length -lt 0 -or $script:size113 -gt 512MB){
        Deny-Private113 'Los medios superan los límites de revisión.'
    }
    if(!(Test-Name113 $Name $true)){Deny-Private113 'Archivo fuera de los formatos de distribución.'}
    if($Name -match '\.(exe|bin)$'){
        if($Length -lt 2){Deny-Private113 'Pieza de instalador vacía.'}
        if($Name -match '\.exe$' -and ($Stream.ReadByte() -ne 77 -or $Stream.ReadByte() -ne 90)){Deny-Private113 'Instalador no reconocido.'}
        $script:opaque113++
        return
    }
    if($Name -match '\.(zip|pext|pthm)$'){
        $archive=[IO.Compression.ZipArchive]::new($Stream,[IO.Compression.ZipArchiveMode]::Read,$true)
        try{
            if(!$archive.Entries.Count -or $archive.Entries.Count -gt 4096){Deny-Private113 'Paquete vacío o demasiado grande.'}
            $entries=@{}
            foreach($entry in $archive.Entries){
                $path=$entry.FullName.Replace('\','/')
                if($path -match '(^/|//|:|[\x00-\x1f]|(^|/)\.{1,2}(/|$)|[ .](/|$))' -or $entries.ContainsKey($path)){Deny-Private113 'Estructura de paquete no válida.'}
                if($entry.PSObject.Properties['ExternalAttributes'] -and (($entry.ExternalAttributes -shr 16) -band 61440) -eq 40960){Deny-Private113 'Enlace dentro del paquete.'}
                $entries[$path]=$true
                if(!$entry.Name){continue}
                $s=$entry.Open()
                try{Test-ReleaseEntry113 $path $s $entry.Length ($Depth+1)}finally{$s.Dispose()}
            }
        }finally{$archive.Dispose()}
        return
    }
    if($Length -gt 32MB){Deny-Private113 'Archivo interno superior a 32 MiB.'}
    $data=[byte[]]::new([int]$Length)
    $at=0
    while($at -lt $Length){
        $read=$Stream.Read($data,$at,$data.Length-$at)
        if($read -le 0){Deny-Private113 'Medio incompleto.'}
        $at+=$read
    }
    Assert-Content113 $Name $data
}
function Test-ReleasePath113($Item,[string]$Prefix,[int]$Depth){
    if($Depth -gt 16 -or ($Item.Attributes -band [IO.FileAttributes]::ReparsePoint)){Deny-Private113 'Enlaces o profundidad no válidos.'}
    if($Item.PSIsContainer){
        $folder=if($Depth -eq 0){''}else{$Prefix+$Item.Name+'/'}
        foreach($child in Get-ChildItem -Force -LiteralPath $Item.FullName){
            Test-ReleasePath113 $child $folder ($Depth+1)
        }
        return
    }
    $s=$Item.OpenRead()
    try{Test-ReleaseEntry113 ($Prefix+$Item.Name) $s $Item.Length 0}finally{$s.Dispose()}
}
try{
    foreach($bad in 'games/something.txt','firmware/list.md','dump.nsp','title.keys','game.pup','slot.sav','updates/patch.nca','dlc/game.nsp','profiles113.json','audio113.txt','EmuData/test.md','data.bin','app.db','launch.ps1.bak'){
        if((Test-Name113 $bad $false) -or (Test-Name113 $bad $true)){Deny-Private113 'Falló la prueba de exclusión.'}
    }
    foreach($good in 'updates/windows.json','installer/Emu110.lock.json','docs/licencias/example.txt','tests/Emulators110.ps1','src/Widget/Logo.png'){
        if(!(Test-Name113 $good $false)){Deny-Private113 'Falló la prueba de archivos públicos.'}
    }
    Test-Index113
    if($MediaPath.Count){
        Add-Type -AssemblyName System.IO.Compression
        foreach($path in $MediaPath){
            $script:scope113='Medios de distribución'
            $before=$script:media113
            Test-ReleasePath113 (Get-Item -LiteralPath $path -Force) '' 0
            if($script:media113 -eq $before){Deny-Private113 'Carpeta de medios vacía.'}
        }
    }
    "PASS · Índice Git $script:checked113 archivos · medios $script:media113 entradas · componentes opacos de Inno $script:opaque113"
}catch{
    # Never include a file name, local path, file content or exception text.
    [Console]::Error.WriteLine("ERROR · $script:scope113 · $script:problem113")
    exit 1
}
