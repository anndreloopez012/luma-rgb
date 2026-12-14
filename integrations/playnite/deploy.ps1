#requires -Version 5.1
# Local, per-user deployment. 0 OK, 1 error, 2 running, 3 first run, 4 incompatible.
[CmdletBinding(DefaultParameterSetName='Check')]
param(
    [Parameter(ParameterSetName='Apply',Mandatory=$true)][switch]$Apply,
    [Parameter(ParameterSetName='Trial',Mandatory=$true)][switch]$Trial,
    [switch]$Interactive
)
$ErrorActionPreference='Stop'
$tid='LumaDeck_6f62a7ff-f19a-4cb7-89ab-fdd880056721'
$pidLuma='LumaCollections_cdb8dca7-f890-4950-bcaf-89f29bf52d39'
$source=Join-Path $PSScriptRoot 'bundle'
$homeData=Join-Path $env:APPDATA 'Playnite'
$binary=Join-Path $env:LOCALAPPDATA 'Playnite'
$utf=[Text.UTF8Encoding]::new($false)
$trialDir=$null
function Test-PlayerOpen {
    return [bool](!$Trial -and (Get-Process Playnite.DesktopApp,Playnite.FullscreenApp -ErrorAction SilentlyContinue))
}
function Assert-PlainPath([string]$Name){
    $item=[IO.Path]::GetFullPath($Name)
    while($item){
        if([IO.File]::Exists($item) -or [IO.Directory]::Exists($item)){
            if(([IO.File]::GetAttributes($item) -band [IO.FileAttributes]::ReparsePoint) -ne 0){throw 'Se encontro una ruta enlazada.'}
        }
        $item=[IO.Path]::GetDirectoryName($item)
    }
}
$script:audioTemp=$null
function Expand-LumaThemeAudio([string]$Encoded){
    if($script:audioTemp){return $script:audioTemp}
    Assert-PlainPath $Encoded
    if((Get-Item -LiteralPath $Encoded).Length -gt 32000000){throw 'Audio demasiado grande.'}
    if(!('LumaAudioUnpack' -as [type])){
        Add-Type -TypeDefinition @'
using System;
public static class LumaAudioUnpack {
    public static void Decode(byte[] b){
        if(b.Length<48||b.Length>32000000||b.Length%4!=0||BitConverter.ToInt32(b,0)!=0x34435044)
            throw new ArgumentException("Audio no valido.");
        var samples=new short[(b.Length-44)/2];
        for(int i=0;i<samples.Length;i++){
            int z=b[44+i]|(b[44+i+samples.Length]<<8);
            samples[i]=unchecked((short)((z>>1)^-(z&1)));
        }
        for(int n=0;n<4;n++)for(int i=2;i<samples.Length;i++)
            samples[i]=unchecked((short)(samples[i]+samples[i-2]));
        Buffer.BlockCopy(samples,0,b,44,b.Length-44);
        b[0]=82;b[1]=73;b[2]=70;b[3]=70;
    }
}
'@
    }
    $data=[IO.File]::ReadAllBytes($Encoded)
    [LumaAudioUnpack]::Decode($data)
    $script:audioTemp=[IO.Path]::GetTempFileName()
    [IO.File]::WriteAllBytes($script:audioTemp,$data)
    return $script:audioTemp
}
function Get-LumaItems{
    $index=@(Get-Content -LiteralPath "$PSScriptRoot\package.sha256")
    if($index.Count -ne 38 -or @(Get-ChildItem -LiteralPath $source -File -Force -Recurse).Count -ne 38){throw 'Faltan recursos.'}
    $seen=@{}
    foreach($line in $index){
        $hash,$rel=$line.Split('|')
        if($hash -notmatch '^[0-9a-f]{64}$' -or $seen.ContainsKey($rel)){throw 'Inventario no valido.'}
        $seen[$rel]=$true
        $prefix,$name=$rel.Split('\',2)
        if($prefix -eq $tid -and $name -match '^([a-z]+\\)?[a-z]+\.(yaml|xaml|wav)$'){$dir='Themes\Fullscreen'}
        elseif($prefix -eq $pidLuma -and $name -in 'LumaCollections.dll','extension.yaml'){$dir='Extensions'}
        else{throw 'Ruta de paquete desconocida.'}
        $src=Join-Path $source $rel
        $dest=Join-Path "$homeData\$dir" $rel
        if($rel -eq "$tid\Audio\background.wav" -and ![IO.File]::Exists($src)){
            $src=Expand-LumaThemeAudio ([IO.Path]::ChangeExtension($src,".dpcm"))
        }
        Assert-PlainPath $src
        Assert-PlainPath $dest
        if((Get-FileHash -LiteralPath $src -Algorithm SHA256).Hash -ne $hash){throw 'La huella de un recurso no coincide.'}
        [pscustomobject]@{From=$src;To=$dest;Hash=$hash;Relative="$dir\$rel"}
    }
    foreach($record in @(@($tid,'theme.yaml'),@($pidLuma,'extension.yaml'))){
        $manifest="$($record[0])\$($record[1])"
        if(!$seen[$manifest] -or "Id: $($record[0])" -notin (Get-Content -LiteralPath "$source\$manifest")){throw 'Identificador no valido.'}
    }
}
function New-LumaFirstProfile110([string]$Config){
    Assert-PlainPath $Config
    if((Test-PlayerOpen) -or [IO.File]::Exists($Config)){return}
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($Config))
    # Minimal Playnite 10.67 profile. Never write a new default over an existing profile.
    $text='{"Theme":"Default","Columns":5,"EnableGameControllerSupport":true,"HorizontalLayout":true,"ShowGameTitles":false,"EnableMainBackgroundImage":true,"MainBackgroundImageDarkAmount":3,"MainBackgroundImageBlurAmount":0,"ShowClock":true,"SmoothScrolling":true,"MinimizeAfterGameStartup":false,"BackgroundVolume":0.12,"InterfaceVolume":0.38,"MuteInBackground":true}'
    $st=[IO.File]::Open($Config,'CreateNew','Write','None')
    try{$b=$utf.GetBytes($text);$st.Write($b,0,$b.Length);$st.Flush($true)}finally{$st.Dispose()}
}
function Install-LumaProfile{
    $cfg="$homeData\fullscreenConfig.json"
    if(!$Trial){
        if((Test-PlayerOpen) -or (Test-Path -LiteralPath "$homeData\extinstalls.json")){return 2}
        if(!(Test-Path -LiteralPath "$binary\Playnite.FullscreenApp.exe") -or !(Test-Path -LiteralPath "$binary\Playnite.dll") -or
            (Get-Item -LiteralPath "$binary\Playnite.dll").VersionInfo.ProductVersion -notmatch '^10\.67(\.0)*$'){return 4}
        if($Apply -and !(Test-Path -LiteralPath $cfg)){New-LumaFirstProfile110 $cfg}
        if(!(Test-Path -LiteralPath $cfg)){return 3}
    }
    Assert-PlainPath $cfg
    $items=@(Get-LumaItems)
    $original=[IO.File]::ReadAllText($cfg)
    $c=ConvertFrom-Json -InputObject $original
    $pairs=[ordered]@{Theme='"'+$tid+'"';Columns='8';HorizontalLayout='true';EnableGameControllerSupport='true';ShowGameTitles='false';EnableMainBackgroundImage='true';MainBackgroundImageDarkAmount='3';MainBackgroundImageBlurAmount='0';ShowClock='true';SmoothScrolling='true';MinimizeAfterGameStartup='false'}
    if($c.Theme -ne $tid){
        $pairs['BackgroundVolume']='0.12';$pairs['InterfaceVolume']='0.38';$pairs['MuteInBackground']='true'
    }
    $new=$original
    foreach($key in $pairs.Keys){
        # Leave the rest of the JSON byte-for-byte intact (including unknown options).
        $pat='("'+$key+'"\s*:\s*)("[^"]*"|true|false|-?\d+(?:\.\d+)?)(?=\s*[,}])'
        $matchesFound=[regex]::Matches($new,$pat)
        if(!$matchesFound.Count -and $key -notin 'Theme','Columns','HorizontalLayout','EnableGameControllerSupport'){continue}
        if($matchesFound.Count -ne 1){return 3}
        $value=$pairs[$key]
        $new=[regex]::Replace($new,$pat,{param($m) $m.Groups[1].Value+$value})
    }
    $parsed=ConvertFrom-Json -InputObject $new
    if($parsed.Theme -ne $tid -or !$parsed.EnableGameControllerSupport -or !$parsed.HorizontalLayout){throw 'Perfil no valido.'}
    foreach($pair in @(@("Themes\Fullscreen\$tid",'theme.yaml',$tid),@("Extensions\$pidLuma",'extension.yaml',$pidLuma))){
        $folder="$homeData\$($pair[0])"
        if(!(Test-Path -LiteralPath $folder)){continue}
        if("Id: $($pair[2])" -notin (Get-Content -LiteralPath "$folder\$($pair[1])")){throw 'Directorio ocupado por otra extension.'}
        $installed=(Get-Content -LiteralPath "$folder\$($pair[1])"|Where-Object {$_ -match '^Version: '}) -replace '^Version: ',''
        $target=(Get-Content -LiteralPath "$source\$($pair[2])\$($pair[1])"|Where-Object {$_ -match '^Version: '}) -replace '^Version: ',''
        if([version]$installed -gt [version]$target){throw 'Ya existe una version mas reciente.'}
    }
    $pending=@($items|Where-Object {!(Test-Path -LiteralPath $_.To) -or (Get-FileHash -LiteralPath $_.To).Hash -ne $_.Hash})
    if(!$pending.Count -and $new -ceq $original){return 0}
    if(!$Apply -and !$Trial){return 0}
    $backupBase=if($Trial){$trialDir}else{"$env:LOCALAPPDATA\LumaConsole\Playnite-6"}
    $backup="$backupBase\bundle-$([guid]::NewGuid().ToString('N'))"
    Assert-PlainPath $backup
    [void][IO.Directory]::CreateDirectory($backup)
    [IO.File]::Copy($cfg,"$backup\fullscreenConfig.json")
    $changed=New-Object System.Collections.ArrayList
    $cfgWritten=$false
    try{
        if((Test-PlayerOpen) -or [IO.File]::ReadAllText($cfg) -cne $original){return 2}
        foreach($item in $pending){
            $target=$item.To
            $prev="$backup\$($item.Relative)"
            [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target))
            if([IO.File]::Exists($target)){
                [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($prev))
                [IO.File]::Copy($target,$prev)
            }
            [void]$changed.Add($item)
            [IO.File]::Copy($item.From,$target,$true)
            if((Get-FileHash -LiteralPath $target).Hash -ne $item.Hash){throw 'Error al copiar un recurso.'}
        }
        if(Test-PlayerOpen){throw 'Playnite se abrio durante la instalacion.'}
        if($new -cne $original){
            $cfgWritten=$true
            [IO.File]::WriteAllText($cfg,$new,$utf)
            if([IO.File]::ReadAllText($cfg) -cne $new){throw 'Perfil incompleto.'}
        }
    }catch{
        if($cfgWritten){[IO.File]::Copy("$backup\fullscreenConfig.json",$cfg,$true)}
        foreach($item in $changed){
            $prev="$backup\$($item.Relative)"
            if([IO.File]::Exists($prev)){[IO.File]::Copy($prev,$item.To,$true)}
            elseif([IO.File]::Exists($item.To) -and (Get-FileHash -LiteralPath $item.To).Hash -eq $item.Hash){
                [IO.File]::Move($item.To,"$backup\$([guid]::NewGuid()).new")
            }
        }
        throw
    }
    return 0
}
try{
    if($Trial){
        $trialDir=Join-Path ([IO.Path]::GetTempPath()) ("LumaProfile-"+[guid]::NewGuid().ToString('N'))
        $homeData="$trialDir\Playnite"
        [void][IO.Directory]::CreateDirectory($homeData)
        [IO.File]::WriteAllText("$homeData\fullscreenConfig.json",'{"Theme":"Default","Columns":5,"EnableGameControllerSupport":false,"HorizontalLayout":false,"MinimizeAfterGameStartup":true,"Other":"ok"}',$utf)
    }
    $code=Install-LumaProfile
    if($Trial){
        if($code -ne 0 -or (Install-LumaProfile) -ne 0){throw 'Trial failed'}
        $c=[IO.File]::ReadAllText("$homeData\fullscreenConfig.json")|ConvertFrom-Json
        if($c.MinimizeAfterGameStartup -ne $false -or $c.Theme -ne $tid -or $c.Other -ne 'ok' -or !(Test-Path "$homeData\Extensions\$pidLuma\LumaCollections.dll")){throw 'Trial mismatch'}
        $homeData="$trialDir\NewUser"
        New-LumaFirstProfile110 "$homeData\fullscreenConfig.json"
        if((Install-LumaProfile) -ne 0){throw 'First run'}
        New-LumaFirstProfile110 "$homeData\fullscreenConfig.json"
        $new=([IO.File]::ReadAllText("$homeData\fullscreenConfig.json")|ConvertFrom-Json)
        if($new.Theme -ne $tid -or !$new.EnableGameControllerSupport){throw 'First run settings'}
        Write-Output 'PASS standalone Luma Deck install and second run'
    }
    if($Interactive){
        Add-Type -AssemblyName System.Windows.Forms
        $status=@('Luma Deck listo. Abre Playnite en pantalla completa.','No se pudo configurar Luma Deck.','Cierra Playnite y completa las actualizaciones pendientes antes de reintentar.','Abre Playnite en pantalla completa una vez, sal desde su menu y vuelve a ejecutar Configurar Luma Deck.','Instala Playnite 10.67 para tu usuario y vuelve a ejecutar Configurar Luma Deck.')
        [void][Windows.Forms.MessageBox]::Show($status[$code],'Luma Deck')
    }
    exit $code
}catch{
    [Console]::Error.WriteLine($_.Exception.Message)
    if($Interactive){Add-Type -AssemblyName System.Windows.Forms;[void][Windows.Forms.MessageBox]::Show($_.Exception.Message,'Luma Deck')}
    exit 1
}
finally{
    if($script:audioTemp){[IO.File]::Delete($script:audioTemp)}
    if($Trial -and $trialDir -and (Test-Path -LiteralPath $trialDir)){
        $path=(Resolve-Path -LiteralPath $trialDir).ProviderPath
        if([IO.Path]::GetDirectoryName($path) -eq [IO.Path]::GetTempPath().TrimEnd('\') -and [IO.Path]::GetFileName($path) -match '^LumaProfile-[a-f0-9]{32}$'){
            Remove-Item -LiteralPath $path -Recurse -Force
        }
    }
}
