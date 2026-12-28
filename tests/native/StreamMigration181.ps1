#requires -Version 7.2
<#
.SYNOPSIS
Comprueba sustitución y restauración en una carpeta temporal del laboratorio.
Con -LocalCatalog se ensaya también una copia local privada. No se ejecutan
comandos del catálogo, no se abren aplicaciones ni se reinician servicios.
#>
[CmdletBinding()]
param([switch]$LocalCatalog)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$engine=Join-Path $repo 'integrations\native\StreamMigration181.ps1'
$exe=Join-Path $repo 'build\classic\Luma.exe'
if(!(Test-Path -LiteralPath $exe)){throw 'Primero ejecuta integrations/native/build.ps1 -Integrated.'}
$verified=(Get-FileHash -LiteralPath $exe).Hash
$trial=[guid]::NewGuid().ToString('N')
$base=Join-Path $repo "build\stream-181\$trial"
$binary=Join-Path $base 'Native trial\Luma.exe'
$file=Join-Path $base 'config\apps.json'
$conf=Join-Path $base 'config\sunshine.conf'
$trialArgs=@{Trial=$trial;Binary=$binary}
$encoding=[Text.UTF8Encoding]::new($false,$true)
foreach($dir in (Join-Path $repo 'build'),(Join-Path $repo 'build\stream-181')){
    [void][IO.Directory]::CreateDirectory($dir)
    if((Get-Item -LiteralPath $dir).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected lab directory.'}
}
[void](New-Item -ItemType Directory -Path $base)
[void][IO.Directory]::CreateDirectory((Split-Path $file -Parent))
[void][IO.Directory]::CreateDirectory((Split-Path $binary -Parent))
[IO.File]::WriteAllText("$base\owner.txt",$trial,$encoding)
[IO.File]::Copy($exe,$binary)

function Assert-Stream181([bool]$ok,[string]$label){
    if(!$ok){throw "FAIL stream migration $label"}
    Write-Output "PASS stream migration $label"
}
function Assert-Reject181([scriptblock]$test,[string]$label){
    $before=(Get-FileHash -LiteralPath $file).Hash
    $denied=$false
    try{$null=& $test}catch{$denied=$true}
    Assert-Stream181 ($denied -and (Get-FileHash -LiteralPath $file).Hash -eq $before) $label
}
function Read-Tree181([byte[]]$bytes){
    [Text.Json.JsonDocument]::Parse($encoding.GetString($bytes).TrimStart([char]0xfeff))
}
function Compare-Stream181([byte[]]$before,[byte[]]$after,[string]$label){
    $old=Read-Tree181 $before
    $new=Read-Tree181 $after
    try{
        $a=$old.RootElement.GetProperty('apps')
        $b=$new.RootElement.GetProperty('apps')
        if($a.GetArrayLength() -ne $b.GetArrayLength()){throw 'Unexpected catalog length'}
        $replaced=0
        for($i=0;$i -lt $a.GetArrayLength();$i++){
            if($a[$i].GetProperty('name').GetString() -ine 'Playnite'){
                if($a[$i].GetRawText() -cne $b[$i].GetRawText()){throw 'Unexpected game change'}
                continue
            }
            $replaced++
            $id=$a[$i].GetProperty('uuid').GetString()
            $token=([guid]$id).ToString('N').Substring(0,16)
            if($b[$i].GetProperty('uuid').GetString() -cne $id -or
               $b[$i].GetProperty('name').GetString() -cne "Luma - Biblioteca [$token]" -or
               $b[$i].GetProperty('detached')[0].GetString() -cne ('"'+$binary+'" --biblioteca-luma') -or
               $b[$i].GetProperty('working-dir').GetString() -cne [IO.Path]::GetDirectoryName($binary)){
                throw 'Unexpected library target'
            }
            foreach($prop in $a[$i].EnumerateObject()){
                if($prop.Name -cin 'detached','name','working-dir'){continue}
                $v=$b[$i].GetProperty($prop.Name)
                if($prop.Name -ceq 'image-path' -and $prop.Value.GetString() -ieq 'playnite_boxart.png'){
                    if($v.GetString() -cne ''){throw 'Old stock cover'}
                }elseif($prop.Value.GetRawText() -cne $v.GetRawText()){throw 'Unexpected option change'}
            }
            $x=$encoding.GetString($before).Replace($a[$i].GetRawText(),'*')
            $y=$encoding.GetString($after).Replace($b[$i].GetRawText(),'*')
            if($x -cne $y){throw 'Changed bytes outside the library'}
        }
        Assert-Stream181 ($replaced -eq 1) "$label · UUID preserved, $($a.GetArrayLength()-1) other slots byte-identical"
    }finally{$old.Dispose();$new.Dispose()}
}
function Check-RoundTrip181([string]$label,[switch]$Stress){
    $bytes=[IO.File]::ReadAllBytes($file)
    $p=& $engine @trialArgs -Action Inspect
    Assert-Stream181 ($p.Status -eq 'Eligible' -and $p.BinarySHA256 -ceq $verified) "$label · inspection"
    $old=$p.CatalogSHA256
    $backup=$file+'.luma-'+$old+'.bak'
    if($Stress){
        Assert-Reject181 {& $engine @trialArgs -Action Apply -CatalogSHA256 $old -BinarySHA256 ('D'*64)} 'reject stale executable'
        Assert-Reject181 {& $engine @trialArgs -Action Apply -CatalogSHA256 ('A'*64) -BinarySHA256 $verified} 'reject stale catalog'
        $busy=[IO.File]::Open($file+'.luma181.lock','CreateNew','ReadWrite','None')
        try{Assert-Reject181 {& $engine @trialArgs -Action Apply -CatalogSHA256 $old -BinarySHA256 $verified} 'reject concurrent writers'}
        finally{$busy.Dispose();[IO.File]::Delete($file+'.luma181.lock')}
    }
    $status=& $engine @trialArgs -Action Apply -CatalogSHA256 $old -BinarySHA256 $verified
    Assert-Stream181 ($status -eq 'Applied' -and (Get-FileHash -LiteralPath $backup).Hash -ceq $old) "$label · atomic swap and recovery copy"
    $after=[IO.File]::ReadAllBytes($file)
    Compare-Stream181 $bytes $after $label
    $state=& $engine @trialArgs -Action Inspect
    $status=& $engine @trialArgs -Action Apply -CatalogSHA256 $old -BinarySHA256 $verified
    Assert-Stream181 ($state.Status -eq 'Native' -and $status -eq 'Native') "$label · idempotent apply"
    if($Stress){
        [IO.File]::AppendAllText($file,' ')
        Assert-Reject181 {& $engine @trialArgs -Action Restore -CatalogSHA256 $old} 'preserve edits after migration'
        [IO.File]::WriteAllBytes($file,$after)
        [IO.File]::AppendAllText($backup,' ')
        Assert-Reject181 {& $engine @trialArgs -Action Restore -CatalogSHA256 $old} 'refuse tampered backup'
        [IO.File]::WriteAllBytes($backup,$bytes)
        [IO.File]::Delete($binary)
    }
    $status=& $engine @trialArgs -Action Restore -CatalogSHA256 $old
    $again=& $engine @trialArgs -Action Restore -CatalogSHA256 $old
    Assert-Stream181 ($status -eq 'Restored' -and $again -eq 'Original' -and (Get-FileHash -LiteralPath $file).Hash -eq $old) "$label · exact rollback and retry"
    if($Stress){[IO.File]::Copy($exe,$binary)}
}
try{
    $dir=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Playnite'
    $uuid='01234567-89ab-cdef-8123-887766554433'
    $slot=[ordered]@{name='Playnite';uuid=$uuid;cmd='';'working-dir'=$dir;'image-path'='mi portada.png'
        detached=@('"'+$dir+'\Playnite.FullscreenApp.exe" --startfullscreen --hidesplashscreen')
        'allow-client-commands'=$false;elevated=$false}
    $other=[ordered]@{name='Otro';uuid='01600000-aaaa-1111-0099-123456789abc';cmd='keep';extra=@('ø',2,3)}
    $inputText=ConvertTo-Json -Depth 12 -InputObject ([ordered]@{apps=@($other,$slot);env=@{custom='2026-11-01T06:05:00Z'};other=3})
    $inputText=$inputText.Replace('"other": 3','"other": 3.00000')
    [IO.File]::WriteAllText($file,$inputText,[Text.UTF8Encoding]::new($true))
    [IO.File]::WriteAllText($conf,'file_apps = "./apps.json" # default')
    Check-RoundTrip181 'synthetic' -Stress
    [IO.File]::WriteAllText($conf,'file_apps = mycustom.json')
    Assert-Reject181 {& $engine @trialArgs -Action Inspect} 'reject nonstandard catalog location'
    [IO.File]::Delete($conf)
    $cases=[ordered]@{
        'duplicate library'=$inputText.Replace('Otro','Playnite')
        'running app'=$inputText.Replace('"apps":','"current_app":"active","apps":')
        'escaped second launcher'=$inputText.Replace('"keep"','["\u0050laynite.FullscreenApp.exe"]')
        'second launcher in commands'=$inputText.Replace('"keep"','{"do":"x","undo":"--biblioteca-luma"}')
        'duplicate UUID'=$inputText.Replace($other.uuid,$uuid)
        'alias collision'=$inputText.Replace($other.uuid,'01234567-89ab-cdef-8888-121212121212')
        'duplicate JSON fields'=$inputText.Replace('"Playnite"','"Playnite", "name":"Playnite"')
        'elevated command'=$inputText.Replace('"elevated": false','"elevated": true')
        'additional commands'=$inputText.Replace('"Playnite"','"Playnite", "prep-cmd":[]')
        'unexpected path'=$inputText.Replace('FullscreenApp.exe','External.exe')
        'another native library'=$inputText.Replace('keep','other --biblioteca-luma')
        'another legacy game'=$inputText.Replace('keep','Playnite.FullscreenApp.exe --start test')
    }
    foreach($case in $cases.Keys){
        [IO.File]::WriteAllText($file,$cases[$case],$encoding)
        Assert-Reject181 {& $engine @trialArgs -Action Inspect} "reject $case"
    }
    [IO.File]::WriteAllText($file,'{"apps":[{"name":"Desktop","cmd":""}]}')
    Assert-Stream181 ((& $engine @trialArgs -Action Inspect).Status -eq 'Absent') 'no library means no published title'
    if($LocalCatalog){
        # The live endpoint is used for read-only inspection only. All mutation
        # calls above and below always carry the randomly generated trial ID.
        $live=& $engine -Action Inspect -Binary $exe
        if($live.Status -ne 'Eligible'){throw 'No unambiguous standard launcher on the live host.'}
        $matches181=@(foreach($root in "$env:LOCALAPPDATA\WinhancedStreamingCompanion\Winpollo","$env:ProgramFiles\Sunshine","$env:ProgramFiles\Apollo"){
            $path=Join-Path $root 'config\apps.json'
            if([IO.File]::Exists($path) -and (Get-FileHash -LiteralPath $path).Hash -ceq $live.CatalogSHA256){$path}
        })
        if($matches181.Count -ne 1){throw 'No unique readable source.'}
        [IO.File]::Copy($matches181[0],$file,$true)
        if((Get-FileHash -LiteralPath $file).Hash -cne $live.CatalogSHA256){throw 'Changed catalog.'}
        Check-RoundTrip181 'private copy'
        Assert-Stream181 ((Get-FileHash -LiteralPath $matches181[0]).Hash -ceq $live.CatalogSHA256) 'live catalog untouched'
    }
}finally{
    # Only files in this test's owned scratch directory. Never recurse into
    # child directories or delete any supplied path.
    if([IO.File]::ReadAllText("$base\owner.txt") -ceq $trial){
        foreach($item in Get-ChildItem -File -LiteralPath (Join-Path $base 'config') -Force){
            if($item.Name -match '^apps\.json(\.luma-[0-9a-f]{64}\.bak|\.[0-9a-f]{32}(\.backup|\.previous|\.rejected)?|\.luma181\.lock)?$|^sunshine\.conf$'){
                [IO.File]::Delete($item.FullName)
            }
        }
        [IO.File]::Delete($binary)
        [IO.Directory]::Delete("$base\config")
        [IO.Directory]::Delete("$base\Native trial")
        [IO.File]::Delete("$base\owner.txt")
        [IO.Directory]::Delete($base)
    }
}
