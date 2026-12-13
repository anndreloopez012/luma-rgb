# Stage only the precompiled application resources and user-facing documentation.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Source,[Parameter(Mandatory)][string]$BuildDirectory)
$ErrorActionPreference='Stop'
$sourceDir=(Resolve-Path -LiteralPath $Source).ProviderPath
$build=(Resolve-Path -LiteralPath $BuildDirectory).ProviderPath
$module='LumaCollections_cdb8dca7-f890-4950-bcaf-89f29bf52d39'
$theme='LumaDeck_6f62a7ff-f19a-4cb7-89ab-fdd880056721'
$manifest=Join-Path $sourceDir 'package.sha256'
$bundle=Join-Path $sourceDir 'bundle'
function Assert-RegularPath([string]$Path,[bool]$Directory){
    $item=Get-Item -LiteralPath $Path -Force
    if($item.PSIsContainer -ne $Directory -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)){
        throw "Ruta de paquete no permitida en $Path"
    }
}
foreach($dir in $sourceDir,$build,$bundle){Assert-RegularPath $dir $true}
$extra=@('deploy.ps1','package.sha256','Guia-Playnite.md','Playnite-license.txt')
foreach($name in $extra){
    $f=Join-Path $sourceDir $name
    Assert-RegularPath $f $false
    if(!(Get-Item -LiteralPath $f).Length){throw "Archivo vacío en $name"}
}
$hashes=@{}
$modulePattern='^'+[regex]::Escape($module)+'\\(extension\.yaml|LumaCollections\.dll)$'
$themePattern='^'+[regex]::Escape($theme)+'\\(theme\.yaml|[A-Za-z]+\.xaml|(Views|DerivedStyles|DefaultControls|CustomControls)\\[A-Za-z]+\.xaml|Audio\\(activation|navigation|background)\.wav)$'
foreach($row in Get-Content -LiteralPath $manifest){
    if($row -notmatch '^([0-9A-Fa-f]{64})\|([^|]+)$'){throw 'Línea no válida en package.sha256'}
    $sha=$Matches[1]
    $name=$Matches[2]
    if(($name -cnotmatch $modulePattern -and $name -cnotmatch $themePattern) -or $hashes.ContainsKey($name)){
        throw "Recurso desconocido o repetido en $name"
    }
    $hashes[$name]=$sha
}
if($hashes.Count -ne 38){throw 'Se requieren 38 archivos de Playnite. Compila y prueba integrations/playnite antes de crear el bundle.'}
foreach($name in "$module\extension.yaml","$module\LumaCollections.dll","$theme\theme.yaml","$theme\Views\Main.xaml"){
    if(!$hashes.ContainsKey($name)){throw "Falta el recurso obligatorio $name"}
}
# Reject links before reading any payload. Do not traverse libraries or profiles.
foreach($name in $hashes.Keys){
    $f=Join-Path $bundle $name
    $dir=Split-Path $f -Parent
    while($dir -ne $bundle){
        if(!$dir.StartsWith($bundle+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Ruta de destino inesperada'}
        Assert-RegularPath $dir $true
        $dir=Split-Path $dir -Parent
    }
    Assert-RegularPath $f $false
}
$version=$null
foreach($id in $module,$theme){
    $name=if($id -eq $module){'extension.yaml'}else{'theme.yaml'}
    $lines=Get-Content -LiteralPath "$bundle\$id\$name"
    if("Id: $id" -cnotin $lines){throw "Identificador incorrecto de $name"}
    $line=@($lines | Where-Object {$_ -cmatch '^Version: [0-9]+\.[0-9]+\.[0-9]+$'})
    if($line.Count -ne 1 -or ($version -and $line[0] -ne $version)){throw 'Las versiones del tema y del complemento deben coincidir'}
    $version=$line[0]
}
$stage=Join-Path $build ('playnite-'+[guid]::NewGuid().ToString('N'))
[void](New-Item -ItemType Directory -Path $stage)
foreach($name in $hashes.Keys){
    $dest=Join-Path $stage "bundle\$name"
    [void](New-Item -ItemType Directory -Path (Split-Path $dest -Parent) -Force)
    Copy-Item -LiteralPath (Join-Path $bundle $name) -Destination $dest
    if((Get-FileHash -Algorithm SHA256 -LiteralPath $dest).Hash -ne $hashes[$name]){throw "SHA-256 incorrecto en $name"}
}
foreach($name in $extra){Copy-Item -LiteralPath (Join-Path $sourceDir $name) -Destination $stage}
# In the installer only, four reversible differences per channel help LZMA
# compress the long ambient waveform. The original WAV hash is authoritative.
if(!('LumaAudioPack' -as [type])){
    Add-Type -TypeDefinition @'
using System;
public static class LumaAudioPack {
    public static void Encode(byte[] b){
        if(b.Length<48||b.Length>32000000||b.Length%4!=0||BitConverter.ToInt32(b,0)!=0x46464952||
            BitConverter.ToInt32(b,8)!=0x45564157||BitConverter.ToInt16(b,20)!=1||BitConverter.ToInt16(b,22)!=2||
            BitConverter.ToInt16(b,34)!=16||BitConverter.ToInt32(b,36)!=0x61746164)throw new ArgumentException();
        var samples=new short[(b.Length-44)/2];
        Buffer.BlockCopy(b,44,samples,0,b.Length-44);
        for(int n=0;n<4;n++)for(int i=samples.Length-1;i>=2;i--)
            samples[i]=unchecked((short)(samples[i]-samples[i-2]));
        for(int i=0;i<samples.Length;i++){
            int s=samples[i];
            int z=(s<<1)^(s>>15);
            b[44+i]=(byte)z;b[44+i+samples.Length]=(byte)(z>>8);
        }
        b[0]=68;b[1]=80;b[2]=67;b[3]=52;
    }
}
'@
}
$sound=Join-Path $stage "bundle\$theme\Audio\background.wav"
$pcm=[IO.File]::ReadAllBytes($sound)
[LumaAudioPack]::Encode($pcm)
[IO.File]::WriteAllBytes([IO.Path]::ChangeExtension($sound,'.dpcm'),$pcm)
Remove-Item -LiteralPath $sound
$stage
