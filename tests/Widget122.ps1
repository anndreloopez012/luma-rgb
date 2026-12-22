#requires -Version 5.1
# No AppX registration, network, PowerShell policy or registry writes. Optional full test uses verified build inputs.
[CmdletBinding()]param([switch]$CheckBuild)
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
. (Join-Path $repo 'installer\Widget122.ps1')
$checked=0
function Confirm-Widget122([bool]$Value,[string]$Label){
    if(!$Value){throw "FAIL $Label"}
    $script:checked++
}
function Assert-Rejected122([scriptblock]$Operation,[string]$Label){
    $failed=$false
    try{& $Operation|Out-Null}catch{$failed=$true}
    Confirm-Widget122 $failed $Label
}
$manifest=[IO.File]::ReadAllText("$repo\installer\Widget122.iss")
$source=@($manifest -split '\r?\n' | Where-Object {$_ -match '^Source:'})
Confirm-Widget122 ($source.Count -eq 9) 'Only nine explicitly enumerated inputs'
foreach($row in $source){
    Confirm-Widget122 ($row -match 'Tasks: widgets$' -and $row -notmatch '\*|\.cache|\.dll|\.winmd|\.appx|\.pri|uwpshim') 'No Microsoft binary or wildcard'
}
Confirm-Widget122 ($manifest.Contains('..\build\Widget\entrypoint\LumaPanel.exe') -and !$manifest.Contains('..\build\Widget\LumaPanel.exe')) 'Only Luma code at the entry point'
$pins=Get-Widget122Packages
$lock=Get-Content "$repo\scripts\packages.json" -Raw|ConvertFrom-Json
Confirm-Widget122 ($pins.Count -eq 3) 'Minimal package set'
foreach($pin in $pins){
    $dep=@($lock|Where-Object {$_.alias -ceq $pin.Alias})
    Confirm-Widget122 ($dep.Count -eq 1 -and $dep[0].id -ceq $pin.Id -and $dep[0].version -ceq $pin.Version -and $dep[0].sha256 -ceq $pin.Sha256) 'Matches the build lock'
}
$base=Join-Path $repo 'build'
[void][IO.Directory]::CreateDirectory($base)
$folder=Join-Path $base ('widget-check-'+[guid]::NewGuid().ToString('N'))
if(Test-Path -LiteralPath $folder){throw 'Fixture already exists'}
[void][IO.Directory]::CreateDirectory($folder)
$runtime=Join-Path $folder 'Runtime'
$original=Join-Path $folder 'Original'
$sample=[pscustomobject]@{Name='Luma.RGB.Widget';InstallLocation='other';Status='Ok';IsDevelopmentMode=$true}
function Get-AppxPackage([string]$Name){if($Name -ne 'Luma.RGB.Widget'){throw 'Unexpected application lookup'};if($script:sample){return $script:sample}}
function Add-AppxPackage {throw 'Unexpected installation'}
function Set-Widget151Owner {throw 'Unexpected owner update'}
function Remove-AppxPackage {throw 'Unexpected removal'}
function Save-Widget122Package($Pin,[string]$Path){
    if(!$CheckBuild){throw 'No packages available'}
    $pathIn=Join-Path $repo ('.cache\'+$Pin.Id+'.'+$Pin.Version+'.zip')
    [IO.File]::Copy($pathIn,$Path,$false)
}
try{
    Confirm-Widget122 ((Get-Widget122State @()) -eq 1) 'No previous registration'
    Confirm-Widget122 ((Get-Widget122State @($sample,$sample)) -eq 16) 'Do not supersede multiple registrations'
    Confirm-Widget122 ((Invoke-Widget122 $folder $false) -eq 0 -and ![IO.Directory]::Exists($runtime)) 'Existing registration stays untouched'
    $report=Join-Path $folder 'estado.txt'
    [IO.File]::WriteAllText($report,'fixture')
    Confirm-Widget122 ((Invoke-Widget122 $folder $true) -eq 0 -and ![IO.File]::Exists($report)) 'Remove status without touching the existing package'
    [void][IO.Directory]::CreateDirectory($runtime)
    Confirm-Widget122 ((Invoke-Widget122 $folder $true) -eq 0 -and [IO.Directory]::Exists($runtime)) 'No removal of an unrelated installation'
    $sample.Status='Modified'
    Confirm-Widget122 ((Invoke-Widget122 $folder $false) -eq 16) 'Stop on damaged registration'
    Assert-Rejected122 {Remove-Widget122Runtime $folder $runtime} 'Do not clear an unknown directory'
    Assert-Rejected122 {Remove-Widget122Runtime $folder (Join-Path $folder '..\Runtime')} 'Do not escape the destination'
    [IO.Directory]::Delete($runtime,$false)
    $wrong=Join-Path $folder 'wrong.zip'
    [IO.File]::WriteAllText($wrong,'not a signed package')
    Assert-Rejected122 {Expand-Widget122Package $pins[0] $wrong $folder} 'Verify digest before use'
    $sample=$null
    function Get-Widget122Requirements {13}
    Confirm-Widget122 ((Invoke-Widget122 $folder $false) -eq 13 -and ![IO.Directory]::Exists($runtime)) 'Do not install on a standard PC'
    if($CheckBuild){
        foreach($row in $source){
            if($row -notmatch '^Source: "([^"]+)"; DestDir: "\{app\}\\GameBar\\Web-6.7\\(Original[^"]*)"'){continue}
            $inputPath=Join-Path "$repo\installer" $Matches[1]
            $target=Join-Path $folder $Matches[2]
            [void][IO.Directory]::CreateDirectory($target)
            [IO.File]::Copy($inputPath,(Join-Path $target ([IO.Path]::GetFileName($inputPath))))
        }
        $sibling=Join-Path $folder ('stage-'+[guid]::NewGuid().ToString('N'))
        [void][IO.Directory]::CreateDirectory($sibling)
        New-Widget122Runtime $original $sibling
        [IO.Directory]::Move($sibling,$runtime)
        $files=@(Get-Widget122Files "$runtime\Widget")
        Confirm-Widget122 ($files.Count -eq 179) 'All SDK, app and runtime files'
        foreach($file in $files){
            $reference=Join-Path "$repo\build\Widget" $file.FullName.Substring(("$runtime\Widget").Length+1)
            Confirm-Widget122 ((Get-FileHash -LiteralPath $reference).Hash -ceq (Get-FileHash -LiteralPath $file.FullName).Hash) 'Runtime matches a local developer build'
        }
        Confirm-Widget122 (@(Get-ChildItem -LiteralPath "$runtime\Licencias" -File).Count -eq 5) 'Licenses and third-party notices retained'
        Confirm-Widget122 ((Get-FileHash -LiteralPath "$runtime\Microsoft.NET.CoreRuntime.2.2.appx").Hash -ceq (Get-FileHash -LiteralPath "$repo\.cache\runtime\tools\Appx\Microsoft.NET.CoreRuntime.2.2.appx").Hash) 'Runtime AppX intact'
        # Simulate a previous release solely in this temporary folder. The
        # registration and all package operations are fakes defined above.
        $sample=[pscustomobject]@{Name='Luma.RGB.Widget';InstallLocation="$runtime\Widget";Status='Ok';IsDevelopmentMode=$true;Version='6.7.1.0';PackageFullName='Luma.RGB.Widget_6.7.1.0_x64__0123456789abc';PackageFamilyName='Luma.RGB.Widget_0123456789abc'}
        function Get-Widget122Requirements {0}
        function Get-Widget129Owner {$script:owner129}
        $owner129='other'
        $receipt=Join-Path $runtime 'owned122.txt'
        $entry='Widget\entrypoint\LumaPanel.exe'
        $binary=Join-Path $runtime $entry
        $releaseHash=(Get-FileHash -LiteralPath $binary).Hash
        $lines=[IO.File]::ReadAllLines($receipt)
        $index=[Array]::IndexOf($lines,($releaseHash+'  '+$entry))
        Confirm-Widget122 ($index -ge 0) 'Release entrypoint in receipt'
        [IO.File]::WriteAllText($binary,'previous release fixture')
        $oldHash=(Get-FileHash -LiteralPath $binary).Hash
        $lines[$index]=$oldHash+'  '+$entry
        [IO.File]::WriteAllLines($receipt,$lines)
        Confirm-Widget122 ((Invoke-Widget122 $folder $false) -eq 0 -and (Get-FileHash -LiteralPath $binary).Hash -eq $oldHash) 'Foreign owner preserved'
        $owner129=$sample.PackageFullName
        $sample.IsDevelopmentMode=$false
        Confirm-Widget122 ((Invoke-Widget122 $folder $false) -eq 0 -and (Get-FileHash -LiteralPath $binary).Hash -eq $oldHash) 'Signed installation preserved'
        $sample.IsDevelopmentMode=$true
        [IO.File]::Delete($receipt)
        Confirm-Widget122 ((Invoke-Widget122 $folder $false) -eq 0 -and (Get-FileHash -LiteralPath $binary).Hash -eq $oldHash) 'Missing receipt preserved'
        [IO.File]::WriteAllText($receipt,'bad')
        Confirm-Widget122 ((Invoke-Widget122 $folder $false) -eq 16 -and (Get-FileHash -LiteralPath $binary).Hash -eq $oldHash) 'Invalid receipt preserved'
        [IO.File]::WriteAllLines($receipt,$lines)
        $lease=[IO.File]::Open($receipt,'Open','Read','Read')
        try{
            Confirm-Widget122 ((Invoke-Widget122 $folder $false) -eq 16 -and (Get-FileHash -LiteralPath $binary).Hash -eq $oldHash) 'Rollback on locked receipt'
        }finally{$lease.Dispose()}
        Confirm-Widget122 ((Invoke-Widget122 $folder $false) -eq 3 -and (Get-FileHash -LiteralPath $binary).Hash -eq $releaseHash) 'Owned runtime updated'
        Confirm-Widget122 ((Invoke-Widget122 $folder $false) -eq 0) 'Second update unnecessary'
        # Exercise the fresh-file path without changing any Windows access rule.
        $normalCheck=(Get-Item Function:\Test-Widget133Detached).ScriptBlock
        try{
            function Test-Widget133Detached([string]$Path){return $true}
            $lease=[IO.File]::Open($receipt,'Open','Read','Read')
            try{Confirm-Widget122 ((Invoke-Widget122 $folder $false) -eq 16 -and (Get-FileHash -LiteralPath $binary).Hash -eq $releaseHash) 'Detached rollback when receipt busy'}
            finally{$lease.Dispose()}
            Confirm-Widget122 ((Invoke-Widget122 $folder $false) -eq 3 -and (Get-FileHash -LiteralPath $binary).Hash -eq $releaseHash) 'Fresh entry even with same checksum'
            Confirm-Widget122 (@(Get-ChildItem "$runtime\Widget\entrypoint" -File).Count -eq 1) 'No staging file in runtime'
        }finally{Set-Item Function:\Test-Widget133Detached $normalCheck}
        Confirm-Widget122 (@(Get-ChildItem $folder -Filter refresh-*).Count -eq 0) 'No leftover refresh stages'
        $unknown=Join-Path $runtime 'personal.txt'
        [IO.File]::WriteAllText($unknown,'fixture')
        Assert-Rejected122 {Remove-Widget122Runtime $folder $runtime} 'Unexpected files prevent removal'
        Confirm-Widget122 ([IO.File]::ReadAllText($unknown) -ceq 'fixture') 'Unknown data retained'
        [IO.File]::Delete($unknown)
        Remove-Widget122Runtime $folder $runtime
        Confirm-Widget122 (![IO.Directory]::Exists($runtime)) 'Remove generated files with matching inventory'
    }
    # Standalone migration fixture also runs in CI without the SDK cache. Its
    # registration is in-memory only. Never call the Windows Appx provider.
    $scenario=Join-Path $folder 'migration'
    $runtime=Join-Path $scenario 'Runtime'
    $original=Join-Path $scenario 'Original'
    $before151=[pscustomobject]@{Name='Luma.RGB.Widget';InstallLocation="$runtime\Widget";Status='Ok';IsDevelopmentMode=$true;Version='6.7.0.0';PackageFullName='Luma.RGB.Widget_6.7.0.0_x64__0123456789abc';PackageFamilyName='Luma.RGB.Widget_0123456789abc'}
    $after151=[pscustomobject]@{Name='Luma.RGB.Widget';InstallLocation="$runtime\Widget";Status='Ok';IsDevelopmentMode=$true;Version='6.7.1.0';PackageFullName='Luma.RGB.Widget_6.7.1.0_x64__0123456789abc';PackageFamilyName='Luma.RGB.Widget_0123456789abc'}
    $sample=$before151
    $owner151=$sample.PackageFullName
    $attempts151=@()
    $mode151='ok'
    $testManifest151=Join-Path $runtime 'Widget\AppxManifest.xml'
    $inputManifest151=Join-Path $original 'Widget\AppxManifest.xml'
    $receipt=Join-Path $runtime 'owned122.txt'
    $binary=Join-Path $runtime 'Widget\entrypoint\LumaPanel.exe'
    $incoming151=Join-Path $original 'Widget\entrypoint\LumaPanel.exe'
    function Get-Widget129Owner {$script:owner151}
    function Get-Widget122Requirements {0}
    function Set-Widget151Owner([string]$Before,[string]$After){
        if($Before -cne $script:owner151 -or $script:mode151 -eq 'owner'){throw 'Owner update rejected'}
        $script:owner151=$After
    }
    function Add-AppxPackage([switch]$Register,[string]$Path,[switch]$ForceTargetApplicationShutdown,[switch]$ForceUpdateFromAnyVersion){
        if(!$Register -or $Path -cne $script:testManifest151 -or !$ForceTargetApplicationShutdown){throw 'Unexpected registration'}
        $hash=(Get-FileHash -LiteralPath $Path).Hash
        $script:attempts151+=$hash
        if($hash -ceq (Get-Widget151ManifestHash)){
            if($ForceUpdateFromAnyVersion){throw 'Downgrade flag used on upgrade'}
            if($script:mode151 -eq 'fail'){throw 'Simulation of a registration error'}
            $script:sample=$script:after151
            if($script:mode151 -eq 'stale'){return}
        }else{
            if(!$ForceUpdateFromAnyVersion){throw 'Missing rollback flag'}
            $script:sample=$script:before151
        }
        $script:registered151=[IO.File]::ReadAllText($Path)
    }
    function Get-AppxPackageManifest([string]$Package){
        if($Package -cne $script:sample.PackageFullName){throw 'Wrong registration'}
        return [xml]$script:registered151
    }
    function Save-FixtureReceipt151 {
        $lines=foreach($file in Get-Widget122Files $script:runtime){
            if($file.Name -cne 'owned122.txt'){
                (Get-FileHash -LiteralPath $file.FullName).Hash+'  '+$file.FullName.Substring($script:runtime.Length+1)
            }
        }
        [IO.File]::WriteAllLines($script:receipt,[string[]]$lines)
    }
    foreach($dir in $runtime,$original){[void][IO.Directory]::CreateDirectory("$dir\Widget\entrypoint")}
    $new151=[IO.File]::ReadAllText("$repo\src\Widget\AppxManifest.xml")
    $old151=$new151.Replace('Version="6.7.1.0"','Version="6.7.0.0"').Replace('Iluminación, mando, audio y FPS','Iluminación, mando y audio').Replace(
        'Iluminación, mando, audio, rendimiento y contador FPS','Color, modos de iluminación, mando y perfiles de audio').Replace(
        '<Height>500','<Height>176').Replace('<Width>478','<Width>442').Replace('<MinHeight>365','<MinHeight>112').Replace(
        '<MaxHeight>690','<MaxHeight>204').Replace('<MaxWidth>640','<MaxWidth>540')
    [IO.File]::WriteAllText($inputManifest151,$new151,[Text.Encoding]::UTF8)
    [IO.File]::WriteAllText($testManifest151,$old151,[Text.Encoding]::UTF8)
    $registered151=$old151
    Confirm-Widget122 ((Get-FileHash -LiteralPath $inputManifest151).Hash -ceq (Get-Widget151ManifestHash)) 'Reviewed dashboard manifest'
    Confirm-Widget122 ((Get-FileHash -LiteralPath $testManifest151).Hash -ceq (Get-Widget151ManifestHash -Previous)) 'Original release manifest'
    [IO.File]::WriteAllText($binary,'old panel')
    [IO.File]::WriteAllText($incoming151,'dashboard')
    $support151=[IO.File]::ReadAllText("$repo\installer\GameBar.ps1")
    $oldSupport151=$support151.Replace("'6.7.1.0'","'6.7.0.0'")
    $start151=$oldSupport151.IndexOf('    }elseif($current.Count -and [version]$current[0].Version -eq $version){')
    $end151=$oldSupport151.IndexOf('    }else{',$start151)
    $oldSupport151=$oldSupport151.Remove($start151,$end151-$start151)
    [IO.File]::WriteAllText("$runtime\GameBar.ps1",$oldSupport151,[Text.Encoding]::UTF8)
    [IO.File]::WriteAllText("$original\GameBar.ps1",$support151,[Text.Encoding]::UTF8)
    foreach($i in 1..183){[IO.File]::WriteAllText("$runtime\fixture$i.txt",'test')}
    Save-FixtureReceipt151
    $initialReceipt=(Get-FileHash -LiteralPath $receipt).Hash
    $owner151='other'
    Confirm-Widget122 ((Invoke-Widget122 $scenario $false) -eq 0) 'Foreign dashboard owner preserved'
    $owner151=$sample.PackageFullName
    $sample.IsDevelopmentMode=$false
    Confirm-Widget122 ((Invoke-Widget122 $scenario $false) -eq 0) 'Signed dashboard preserved'
    $sample.IsDevelopmentMode=$true
    [IO.File]::WriteAllText($inputManifest151,$new151.Replace('CN=LumaLocal','CN=Unknown'),[Text.Encoding]::UTF8)
    Confirm-Widget122 ((Invoke-Widget122 $scenario $false) -eq 16) 'Modified incoming publisher rejected'
    [IO.File]::WriteAllText($inputManifest151,$new151,[Text.Encoding]::UTF8)
    [IO.File]::WriteAllText($testManifest151,$old151.Replace('<Width>442','<Width>463'),[Text.Encoding]::UTF8)
    Confirm-Widget122 ((Invoke-Widget122 $scenario $false) -eq 16) 'Modified installed manifest rejected'
    Save-FixtureReceipt151
    Confirm-Widget122 ((Invoke-Widget122 $scenario $false) -eq 16) 'Rewritten receipt cannot authorize another manifest'
    [IO.File]::WriteAllText($testManifest151,$old151,[Text.Encoding]::UTF8)
    Save-FixtureReceipt151
    $lease=[IO.File]::Open($testManifest151,'Open','Read','Read')
    try{Confirm-Widget122 ((Invoke-Widget122 $scenario $false) -eq 16) 'Busy manifest cancels migration'}
    finally{$lease.Dispose()}
    Confirm-Widget122 (!$attempts151.Count -and [IO.File]::ReadAllText($binary) -ceq 'old panel') 'No registration or binary change on rejected inputs'
    foreach($mode151 in 'fail','stale','owner','receipt'){
        $attempts151=@()
        if($mode151 -eq 'receipt'){$lease=[IO.File]::Open($receipt,'Open','Read','Read')}
        try{Confirm-Widget122 ((Invoke-Widget122 $scenario $false) -eq 16) "Reject failed migration $mode151"}
        finally{if($mode151 -eq 'receipt'){$lease.Dispose()}}
        Confirm-Widget122 ($attempts151[0] -ceq (Get-Widget151ManifestHash) -and
            (($mode151 -eq 'fail' -and $attempts151.Count -eq 1) -or ($attempts151.Count -eq 2 -and
             $attempts151[1] -ceq (Get-Widget151ManifestHash -Previous)))) "Restore only the registered previous manifest $mode151"
        Confirm-Widget122 ($sample.PackageFullName -ceq $before151.PackageFullName -and $owner151 -ceq $before151.PackageFullName -and
            [IO.File]::ReadAllText("$runtime\GameBar.ps1") -ceq $oldSupport151) "Restore original package ownership and helper $mode151"
        Confirm-Widget122 ($registered151 -ceq $old151 -and [IO.File]::ReadAllText($testManifest151) -ceq $old151 -and
            [IO.File]::ReadAllText($binary) -ceq 'old panel' -and (Get-FileHash -LiteralPath $receipt).Hash -ceq $initialReceipt) "Restore old package and receipt $mode151"
    }
    $mode151='ok'
    $attempts151=@()
    Confirm-Widget122 ((Invoke-Widget122 $scenario $false) -eq 3 -and $registered151 -ceq $new151 -and
        [IO.File]::ReadAllText($binary) -ceq 'dashboard') 'Migrate verified panel and window size together'
    Confirm-Widget122 ($owner151 -ceq $after151.PackageFullName -and $sample.PackageFullName -ceq $owner151 -and
        [IO.File]::ReadAllText("$runtime\GameBar.ps1") -ceq $support151) 'Transferred ownership to 6.7.1.0 in the original folder'
    Confirm-Widget122 ((Invoke-Widget122 $scenario $false) -eq 0 -and $attempts151.Count -eq 1) 'Idempotent update with valid receipt'
    $sample=$before151
    $owner151=$before151.PackageFullName
    $registered151=$old151
    [IO.File]::WriteAllText("$runtime\GameBar.ps1",$oldSupport151,[Text.Encoding]::UTF8)
    [IO.File]::WriteAllText($testManifest151,$old151,[Text.Encoding]::UTF8)
    Save-FixtureReceipt151
    Confirm-Widget122 ((Invoke-Widget122 $scenario $false) -eq 3 -and $attempts151.Count -eq 2) 'Manifest-only update even when binary already matches'
    Confirm-Widget122 (@(Get-ChildItem $scenario -Filter refresh-*).Count -eq 0) 'No leftover migration files'
    Remove-Widget122Runtime $scenario $runtime
    Confirm-Widget122 (![IO.Directory]::Exists($runtime)) 'Refreshed inventory verifies on cleanup'
}finally{
    $resolved=(Resolve-Path -LiteralPath $folder).Path
    if([IO.Path]::GetDirectoryName($resolved) -ne $base -or [IO.Path]::GetFileName($resolved) -notmatch '^widget-check-[0-9a-f]{32}$'){throw 'Unsafe fixture path'}
    [IO.Directory]::Delete($resolved,$true)
}
"PASS Widget 12.2 · $checked assertions · cached packages=$CheckBuild"
