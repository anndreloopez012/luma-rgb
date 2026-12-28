#requires -Version 7.0
[CmdletBinding()]
param([switch]$CheckMachine,[switch]$CleanMachine,[switch]$PrivateDesktop,[switch]$PublicServices,
    [switch]$InteractiveCoop,[switch]$LivePanels,[ValidateSet("Controllers","Community","Owned","Hub","Recovery","Lists")][string]$LocalProbe,
    [ValidateRange(1,300)][int]$Seconds=60,[string]$GameFolder)
$ErrorActionPreference='Stop'
if(!$IsWindows){throw 'Use a Windows test machine.'}
function Test-LumaCleanMachine {
    # This command is only for the disposable Windows runner. Refuse to start
    # when a real installation or a prior user profile can affect the result.
    if($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted' -or $env:RUNNER_OS -ne 'Windows'){throw 'Expected a disposable GitHub-hosted Windows runner.'}
    foreach($folder in @("$env:LOCALAPPDATA\Playnite","$env:APPDATA\Playnite","$env:ProgramFiles\Playnite","$env:LOCALAPPDATA\LumaPC","$env:LOCALAPPDATA\LumaConsole")){
        if(Test-Path -LiteralPath $folder){throw 'An existing launcher profile was found.'}
    }
    if(Get-Process -Name 'Playnite*','Luma','ManbaConsola' -ErrorAction SilentlyContinue){throw 'A launcher or controller bridge was already running.'}
    if(Get-Command Playnite.FullscreenApp.exe,Playnite.DesktopApp.exe -ErrorAction SilentlyContinue){throw 'Found Playnite on PATH.'}
    Write-Host "Windows $([Environment]::OSVersion.Version) without a launcher or prior profile."
}
function Clear-LumaStagedGame([string]$Lab,[string]$Root){
    $folder=Get-Item -LiteralPath $Lab
    if($folder.Name -notmatch '^luma-test-[a-f0-9]{32}$' -or $folder.Parent.FullName -ne $Root){throw 'Unknown lab'}
    $path=Join-Path $folder.FullName 'Owned'
    if(!(Test-Path -LiteralPath $path)){return}
    foreach($part in @($path,$folder.FullName,$Root,(Split-Path $Root -Parent))){
        if((Get-Item -LiteralPath $part).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected link during cleanup'}
    }
    $target=(Get-Item -LiteralPath $path).FullName
    if($target -ne $path -or (Get-ChildItem -LiteralPath $target -Force -Recurse -Attributes ReparsePoint|Select-Object -First 1)){throw 'Invalid game staging path'}
    if(Get-Process -Name Overcooked,Overcooked2,Guard,UnityCrashHandler64 -ErrorAction SilentlyContinue|Where-Object {$_.Path -and $_.Path.StartsWith($target+'\',[StringComparison]::OrdinalIgnoreCase)}){throw 'A staged process is still running'}
    Remove-Item -LiteralPath $target -Force -Recurse
    Write-Host 'Temporary game files removed. The test report is retained.'
}
if($InteractiveCoop -and ($PrivateDesktop -or $LocalProbe -or $CheckMachine -or $CleanMachine -or $PublicServices -or !$GameFolder)){throw 'Use -InteractiveCoop alone with an Overcooked 2 folder.'}
if($LivePanels -and ($LocalProbe -ne 'Owned' -or !$PrivateDesktop -or $Seconds -gt 100)){throw 'Use -LivePanels with -PrivateDesktop -LocalProbe Owned and up to 100 seconds.'}
if($Seconds -gt 120 -and !$InteractiveCoop){throw 'Only interactive sessions can exceed two minutes.'}
if($LocalProbe -and (!$PrivateDesktop -or $CheckMachine -or $CleanMachine -or $PublicServices)){throw 'Local probes require -PrivateDesktop alone.'}
if($CheckMachine -or $CleanMachine){Test-LumaCleanMachine}
if($CheckMachine){return}
if(!$CleanMachine -and !$PrivateDesktop -and !$InteractiveCoop){throw 'Choose -CheckMachine, -CleanMachine, -InteractiveCoop or -PrivateDesktop.'}
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$built=Join-Path $repo 'build\classic'
$root=if($CleanMachine){$env:RUNNER_TEMP}else{Join-Path $repo 'build\laboratorio'}
$dir=Join-Path $root ("luma-test-"+[guid]::NewGuid().ToString('N'))
[void](New-Item -Path $dir -ItemType Directory)
$files=@('Luma.Native.exe','Luma.exe','ManbaConsola.exe','NAudio.dll','QRCoder.dll','SharpDX.dll','SharpDX.Direct3D11.dll','SharpDX.DXGI.dll',
    'Microsoft.Web.WebView2.Wpf.dll','Microsoft.Web.WebView2.Core.dll','WebView2Loader.dll','WebView2.LICENSE.txt','WebView2.NOTICE.txt')
foreach($name in $files){
    $file=Get-Item -LiteralPath (Join-Path $built $name)
    if($file.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected link'}
    Copy-Item -LiteralPath $file.FullName -Destination $dir
}
Push-Location -LiteralPath $dir
try {
    if(Test-Path -LiteralPath Preview){throw 'Profile already present'}
    $csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    & $csc /nologo /target:exe /platform:x64 /out:DesktopLab.exe (Join-Path $repo 'tests\native\DesktopLab.cs')
    if($LASTEXITCODE){throw 'Failed to compile desktop harness'}
    if($InteractiveCoop){
        & (Join-Path $repo 'tests\native\StageOwned.ps1') -Source $GameFolder -Destination $dir
        $env:LUMA_LAB_SECONDS=if($PSBoundParameters.ContainsKey('Seconds')){$Seconds}else{240}
        Write-Host "Isolated interactive run ($dir). Close the game normally when done."
        & .\DesktopLab.exe coop
        if(Test-Path -LiteralPath trial.log){Get-Content trial.log -Tail 3}
    }elseif($LocalProbe){
        if($LocalProbe -eq 'Lists'){
            $seed=Join-Path $built 'Preview\Stores\library.dat'
            foreach($node in @($seed,(Split-Path $seed -Parent),(Join-Path $built 'Preview'),$built)){
                if((Get-Item -LiteralPath $node).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected catalog link'}
            }
            if((Get-Item -LiteralPath $seed).Length -gt 16MB){throw 'Unexpected catalog size'}
            Copy-Item -LiteralPath $seed -Destination (Join-Path $dir 'source.dat')
        }
        if($LocalProbe -eq 'Recovery'){
            $seed=Join-Path $built 'Preview'
            if((Get-Item -LiteralPath $seed).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Invalid seed'}
            foreach($part in 'Art','Stores','Library','Library\art','.'){
                $source=Join-Path $seed $part
                if(!(Test-Path -LiteralPath $source)){continue}
                if((Get-Item -LiteralPath $source).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected seed link'}
                $target=Join-Path "$dir\Preview" $part
                [void][IO.Directory]::CreateDirectory($target)
                $pattern=switch($part){
                    'Art' {'^(catalog\.dat|[a-f0-9]{32,64}\.image)$'}
                    'Stores' {'^library\.dat$'}
                    'Library\art' {'^[a-f0-9]{32,64}\.png$'}
                    '.' {'^player-1\.json$'}
                    default {'(?!)'}
                }
                foreach($file in Get-ChildItem -LiteralPath $source -File){
                    if($file.Name -notmatch $pattern){continue}
                    if($file.Length -gt 48MB -or $file.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Invalid seed data'}
                    Copy-Item -LiteralPath $file.FullName -Destination $target
                }
            }
            & .\Luma.Native.exe --lab-inventory
            if($LASTEXITCODE){throw 'Failed to inventory local library'}
        }
        if($LocalProbe -eq 'Owned'){
            & (Join-Path $repo 'tests\native\StageOwned.ps1') -Source $GameFolder -Destination $dir
        }
        $env:LUMA_LAB_LIVE_PANELS=if($LivePanels){1}else{0}
        $env:LUMA_LAB_SECONDS=$Seconds
        Write-Host "Private lab ready: $LocalProbe ($dir)"
        & .\DesktopLab.exe ($LocalProbe.ToLowerInvariant())
    }elseif($PublicServices){& .\DesktopLab.exe public}else{& .\DesktopLab.exe}
    if($InteractiveCoop -and $LASTEXITCODE -eq 4){
        Write-Warning 'Pending: two controllers with movement in the game. Check trial.log.'
        exit 4
    }
    if(($LocalProbe -eq 'Controllers' -or $LivePanels) -and $LASTEXITCODE -in 3,4){
        Write-Warning 'Incomplete controller test. See report.log for the missing input.'
        exit $LASTEXITCODE
    }
    if($LASTEXITCODE){throw "Lab error $LASTEXITCODE"}
    if($CleanMachine){
        Test-LumaCleanMachine
        & (Join-Path $repo 'tests\native\SaveLab.ps1')
        & (Join-Path $repo 'tests\native\Catalog181.ps1')
        & (Join-Path $repo 'tests\native\Catalog184.ps1')
        & (Join-Path $repo 'tests\native\Catalog184.ps1') -Portable
        & (Join-Path $repo 'tests\native\AudioMix183.ps1')
        & (Join-Path $repo 'tests\native\AudioPath184.ps1')
        foreach($soundTest in 'AudioProfiles113','MirrorAudio113'){
            & pwsh -NoProfile -File (Join-Path $repo "tests\$soundTest.ps1")
            if($LASTEXITCODE){throw "Isolated sound check failed ($soundTest)."}
        }
        & (Join-Path $repo 'tests\native\StreamMigration181.ps1')
        & (Join-Path $repo 'tests\native\StreamPanel181.ps1')
        & (Join-Path $repo 'tests\native\XboxArt181.ps1')
        & (Join-Path $repo 'tests\native\EdenPadsLab.ps1')
        & (Join-Path $repo 'tests\native\StoreTransfer177.ps1')
        if($LASTEXITCODE){throw 'Local transfer check failed'}
        foreach($area in 'Summary','Hero'){
            & pwsh -NoProfile -File (Join-Path $repo "tests\native\Detail${area}Lab.ps1")
            if($LASTEXITCODE){throw "Classic detail comparison failed: $area"}
        }
        foreach($test in 'tests\native\Hub175.cjs','tests\Deck58.cjs'){
            & node (Join-Path $repo $test)
            if($LASTEXITCODE){throw "Failed $test"}
        }
        $wpf=Join-Path (Split-Path $csc -Parent) WPF
        & $csc /nologo /target:exe /platform:x64 /out:HostedLibrary.exe "/r:$wpf\UIAutomationClient.dll" "/r:$wpf\UIAutomationTypes.dll" "/r:$wpf\WindowsBase.dll" (Join-Path $repo 'tests\native\HostedLibrary.cs')
        if($LASTEXITCODE){throw 'Failed to compile the hosted probe'}
        & $csc /nologo /target:winexe /platform:x64 /out:HostedGame.exe (Join-Path $repo 'tests\native\HostedGame.cs')
        if($LASTEXITCODE){throw 'Failed to compile the hosted window fixture'}
        $app=Start-Process -FilePath (Join-Path $dir 'Luma.exe') -ArgumentList '--biblioteca-luma' -WorkingDirectory $dir -WindowStyle Hidden -PassThru
        try {
            & .\HostedLibrary.exe $app.Id
            if($LASTEXITCODE){throw "Library probe error $LASTEXITCODE"}
            if(Get-Process -Name 'Playnite*' -ErrorAction SilentlyContinue){throw 'Unexpected launcher'}
        } finally {
            # Only the process just started on this single-use VM.
            if(!$app.HasExited){$app.Kill();[void]$app.WaitForExit(6000)}
            $app.Dispose()
        }
    }
} finally {
    Pop-Location
    if($InteractiveCoop -or $LocalProbe -eq 'Owned'){Clear-LumaStagedGame $dir $root}
}
