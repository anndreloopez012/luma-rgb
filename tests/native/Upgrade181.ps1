#requires -Version 7.0
# Local runs use a mock library window. The verified desktop payload is
# exercised only by the disposable hosted installer job with -Installed179.
[CmdletBinding()]
param([switch]$Installed179)
$ErrorActionPreference='Stop'
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$revision188=& "$repo\integrations\native\Revision188.ps1"
$engine="$repo\integrations\native\Upgrade181.ps1"
if($Installed179){
    # Use the already verified package only in the disposable installer job.
    if($env:GITHUB_ACTIONS -cne 'true' -or $env:RUNNER_ENVIRONMENT -cne 'github-hosted' -or
       $env:RUNNER_OS -cne 'Windows' -or $env:RUNNER_ARCH -cne 'X64' -or
       $env:GITHUB_REPOSITORY -ine 'anndreloopez012/luma-rgb' -or $env:GITHUB_RUN_ID -notmatch '^[1-9]\d+$' -or
       $env:GITHUB_WORKFLOW -cne 'Luma native lab' -or $env:GITHUB_JOB -cne 'clean' -or
       $env:GITHUB_REF -cne 'refs/heads/experiment/paridad-clasica-160' -or
       $env:GITHUB_EVENT_NAME -notin 'push','workflow_dispatch' -or $env:GITHUB_WORKSPACE -ine $repo -or
       [Environment]::OSVersion.Version.Build -ne 20348 -or ![Environment]::Is64BitProcess -or
       !('LibraryProbe179' -as [type])){throw 'CI installer job only'}
    $installedRoot=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'LumaPC'
    $registration=Get-ItemProperty -LiteralPath 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\LumaRGB.NativeCandidate179_is1'
    if($registration.DisplayVersion -cne "16.0-preview.$revision188" -or $registration.InstallLocation.TrimEnd('\') -ine $installedRoot -or
       (Get-Process -Name 'Playnite*',Luma,ManbaConsola -ErrorAction SilentlyContinue)){throw 'Expected the stopped VM candidate'}
}
$root="$repo\build\upgrade-181"
foreach($folder in "$repo\build",$root){
    if(!(Test-Path -LiteralPath $folder)){[void](New-Item -ItemType Directory -Path $folder)}
    if((Get-Item -LiteralPath $folder -Force).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected lab link'}
}
$source="$root\"+[guid]::NewGuid().ToString('N')
[void](New-Item -ItemType Directory -Path $source)
@'
using System;
using System.IO;
using System.Windows.Forms;
static class WindowFixture181 {
    [STAThread] static int Main(string[] args) {
        string folder=AppDomain.CurrentDomain.BaseDirectory;
        if(args.Length!=1 || args[0]!="--biblioteca-luma" || !File.Exists(Path.Combine(folder,@"..\owner.txt")))return 10;
        if(File.Exists(Path.Combine(folder,"fail.txt")))return 11;
        File.AppendAllText(Path.Combine(folder,"starts.txt"),"1");
        using(var form=new Form{Text="Luma · Biblioteca",ShowInTaskbar=false,Opacity=0}) {
            var timeout=new Timer{Interval=15000};timeout.Tick+=delegate{form.Close();};timeout.Start();
            Application.Run(form);
        }
        return 0;
    }
}
'@ |Set-Content -LiteralPath "$source\Probe.cs" -Encoding utf8
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /codepage:65001 /target:winexe /nologo /r:System.Windows.Forms.dll "/out:$source\Probe181.exe" "$source\Probe.cs"
if($LASTEXITCODE){throw 'Window probe compiler failed'}
$shell=New-Object -ComObject WScript.Shell
function Test-Result181([bool]$Condition,[string]$Label){
    if(!$Condition){throw "Upgrade test failed: $Label"}
    Write-Host "PASS upgrade: $Label"
}
function New-Shortcut181([string]$File,[string]$Target,[string]$Arguments){
    $link=$shell.CreateShortcut($File)
    $link.TargetPath=$Target
    $link.Arguments=$Arguments
    $link.Save()
}
function New-UpgradeCase181([switch]$SkipPanels,[switch]$Partial) {
    $id=[guid]::NewGuid().ToString('N')
    $home181="$root\$id"
    $app="$home181\LumaPC"
    $startup="$home181\Startup"
    $pad="$home181\ManbaConsola"
    $payload="$home181\Payload"
    foreach($dir in $startup,$pad,"$app\Licencias","$app\Integraciones\Playnite","$app\Controller","$app\Hub\Local","$app\Modules","$payload\Modules","$payload\Controller","$payload\Licencias"){
        [void][IO.Directory]::CreateDirectory($dir)
    }
    [IO.File]::WriteAllText("$home181\owner.txt",$id)
    [IO.File]::WriteAllText("$app\Integraciones\Playnite\LumaInicio.exe","old launcher $id")
    [IO.File]::WriteAllText("$app\Hub\Local\biblioteca-local159.json",'{"favorites":["steam_1"],"recent":["steam_1"],"history":{"steam_1":{"seconds":710}}}')
    [IO.File]::WriteAllText("$app\Hub\Local\jugador-activo160.txt",'2')
    [IO.File]::WriteAllText("$app\Hub\Local\private.txt",'never transfer')
    $hashes=@{}
    foreach($item in 'Luma.exe LumaUpdate.exe SharpDX.dll SharpDX.Direct3D11.dll SharpDX.DXGI.dll NAudio.dll QRCoder.dll Microsoft.Web.WebView2.Core.dll Microsoft.Web.WebView2.Wpf.dll WebView2Loader.dll Licencias\WebView2.LICENSE.txt Licencias\WebView2.NOTICE.txt Controller\ManbaConsola.exe Controller\SDL3.dll Controller\ViGEmClient.dll'.Split(' ')){
        if($item -eq 'Luma.exe'){[IO.File]::Copy("$source\Probe181.exe","$payload\$item")}
        else{[IO.File]::WriteAllText("$payload\$item","New $id $item")}
        if($item -notmatch 'WebView2'){
            if($item -match '(SDL3|ViGEmClient)\.dll$'){[IO.File]::Copy("$payload\$item","$app\$item")}
            else{[IO.File]::WriteAllText("$app\$item","old $item")}
        }
        $hashes[$item]=(Get-FileHash -LiteralPath "$payload\$item").Hash
        if($item.StartsWith('Controller\')){[IO.File]::Copy("$app\$item","$pad\$([IO.Path]::GetFileName($item))")}
    }
    foreach($module in 'Stream110.ps1','Stream110Panel.ps1','Saves110.ps1'){
        $item="Modules\$module"
        [IO.File]::Copy("$repo\installer\$module","$payload\$item")
        $hashes[$item]=(Get-FileHash -LiteralPath "$repo\installer\$module").Hash
        if(!$SkipPanels -and !($Partial -and $module -eq 'Stream110Panel.ps1')){
            [IO.File]::WriteAllText("$app\$item","Legacy $module")
        }
    }
    [IO.File]::WriteAllText("$app\Modules\other.ps1",'Untouched')
    New-Shortcut181 "$startup\Luma Consola.lnk" "$app\Integraciones\Playnite\LumaInicio.exe" '--inicio'
    New-Shortcut181 "$startup\Luma RGB.lnk" "$app\Luma.exe" '--bandeja'
    New-Shortcut181 "$startup\Manba Consola.lnk" "$pad\ManbaConsola.exe" ''
    New-Shortcut181 "$startup\Unrelated.lnk" "$app\unrelated.exe" 'Original'
    $before=@{}
    foreach($file in Get-ChildItem -LiteralPath $startup,$app,$pad -Recurse -File){
        $before[$file.FullName]=(Get-FileHash -LiteralPath $file.FullName).Hash
    }
    @{home=$home181;app=$app;pad=$pad;startup=$startup;backup=$before;options=@{Trial=$id;Payload=$payload;Expected=$hashes}}
}
function Assert-Original181($Case){
    foreach($file in $Case.backup.Keys){
        if((Get-FileHash -LiteralPath $file).Hash -ne $Case.backup[$file]){throw "Original diverged: $file"}
    }
    if((Test-Path -LiteralPath "$($Case.app)\Preview") -or (Test-Path -LiteralPath "$($Case.app)\WebView2Loader.dll")){throw 'New files left active'}
}
$message=''
try{[void](& $engine -Action Check -OfflineProbe182 ('0'*64))}catch{$message=$_.Exception.Message}
Test-Result181 ($message.StartsWith('Offline validation requires a private trial')) 'never accept a test renderer outside trial mode'
$probe=New-UpgradeCase181
$trialOptions=$probe.options
$extLink="$($probe.startup)\Manba Consola.lnk"
$intLink="$($probe.startup)\Luma Mando.lnk"
[IO.File]::Move($extLink,"$($probe.home)\outside.lnk")
Test-Result181 ((& $engine @trialOptions -Action Check).Controller -ceq '') 'no active startup link leaves controllers disabled'
New-Shortcut181 $intLink "$($probe.app)\Controller\ManbaConsola.exe" ''
Test-Result181 ((& $engine @trialOptions -Action Check).Controller -ceq 'Controller\ManbaConsola.exe') 'only start the configured internal controller'
[IO.File]::Move("$($probe.home)\outside.lnk",$extLink)
$duplicate=$false
try{[void](& $engine @trialOptions -Action Check)}catch{$duplicate=$_.Exception.Message -like 'Multiple controller*'}
Test-Result181 $duplicate 'do not start two controller bridges'
$case=New-UpgradeCase181
$options=$case.options
$app=$case.app
$startup=$case.startup
$txn="$($case.home)\LumaUpgrade181"
$plan=& $engine @options -Action Check
Test-Result181 ($plan.State -eq 'Ready' -and $plan.Bridges -eq 2 -and $plan.Controller -ceq 'External' -and $plan.Panels -eq 3 -and $plan.Tray -and !(Test-Path -LiteralPath $txn)) 'read-only preflight and both controller bridges'
$result=& $engine @options -Action Apply
$link=$shell.CreateShortcut("$startup\Luma Consola.lnk")
Test-Result181 ($result -ceq 'Verified' -and $link.TargetPath -ieq "$app\Luma.exe" -and $link.Arguments -ceq '--biblioteca-luma' -and
    !(Test-Path -LiteralPath "$startup\Luma RGB.lnk")) 'responsive library window and one console startup'
Test-Result181 ((Get-FileHash -LiteralPath "$($case.pad)\ManbaConsola.exe").Hash -eq $options.Expected['Controller\ManbaConsola.exe'] -and
    (Get-FileHash -LiteralPath "$app\Controller\ManbaConsola.exe").Hash -eq $options.Expected['Controller\ManbaConsola.exe']) 'preserve both controller paths'
Test-Result181 ([IO.File]::ReadAllText("$app\starts.txt") -ceq '1' -and
    (& $engine @options -Action Recover) -ceq 'Verified' -and (& $engine @options -Action Apply) -ceq 'Verified' -and
    [IO.File]::ReadAllText("$app\starts.txt") -ceq '1') 'idempotent recovery without duplicate process'
foreach($panel in 'Modules\Stream110.ps1','Modules\Stream110Panel.ps1','Modules\Saves110.ps1'){
    Test-Result181 ((Get-FileHash -LiteralPath "$app\$panel").Hash -ceq $options.Expected[$panel]) "updated installed panel $panel"
}
$other=($options.Expected).Clone()
$other['Luma.exe']='0'*64
$message=''
try{[void](& $engine -Trial $options.Trial -Payload $options.Payload -Expected $other -Action Apply)}catch{$message=$_.Exception.Message}
Test-Result181 ($message.StartsWith('Different build already installed')) 'do not reuse an earlier successful result for another build'
$prefs=[IO.File]::ReadAllText("$app\Preview\players.json")|ConvertFrom-Json
Test-Result181 ($prefs.seat -eq 2 -and (Test-Path -LiteralPath "$app\Preview\player-1.json") -and
    !(Test-Path -LiteralPath "$app\Preview\private.txt")) 'preserve player and reject unrelated data'
[IO.File]::WriteAllText("$app\Preview\player-1.json",'player changes')
Test-Result181 ((& $engine @options -Action Restore) -ceq 'Restored' -and
    [IO.File]::ReadAllText("$txn\retained-profile\player-1.json") -ceq 'player changes') 'recovery preserves later player edits'
Assert-Original181 $case
Test-Result181 ((& $engine @options -Action Restore) -ceq 'Original') 'idempotent rollback'
Test-Result181 ((& $engine @options -Action Apply) -ceq 'Verified' -and [IO.File]::ReadAllText("$app\starts.txt") -ceq '11') 'second verified startup from recovered installation'
[IO.File]::Move("$txn\verified.txt","$txn\power-loss")
Test-Result181 ((& $engine @options -Action Recover) -ceq 'Restored') 'interrupted migration recovery'
Assert-Original181 $case
$case=New-UpgradeCase181 -SkipPanels
$options=$case.options
$plan=& $engine @options -Action Check
Test-Result181 ($plan.Panels -eq 0 -and (& $engine @options -Action Apply) -ceq 'Verified' -and
    @(Get-ChildItem -LiteralPath "$($case.app)\Modules" -File).Count -eq 1) 'do not enable absent modules'
Test-Result181 ((& $engine @options -Action Restore) -ceq 'Restored') 'revert minimal installation'
Assert-Original181 $case
foreach($fault in 'altered','panel','partial','bridge','duplicate','foreign','offline','exit','lock'){
    $case=New-UpgradeCase181 -Partial:($fault -eq 'partial')
    $app=$case.app
    $options=$case.options
    $startup=$case.startup
    $lock=$null
    switch($fault){
        'altered' {[IO.File]::WriteAllText("$($options.Payload)\Luma.exe",'bad');$expected='Unverified payload'}
        'panel' {[IO.File]::WriteAllText("$($options.Payload)\Modules\Saves110.ps1",'bad');$expected='Unverified panel'}
        'partial' {$expected='Incomplete streaming module'}
        'bridge' {$options.Expected['Controller\SDL3.dll']='0'*64;$expected='Bridge dependencies'}
        'duplicate' {New-Shortcut181 "$startup\Repeat.lnk" "$app\Luma.exe" '--bandeja';$expected='Found an additional launcher'}
        'foreign' {
            $file="$startup\Luma RGB.lnk"
            New-Shortcut181 $file "$app\other.exe" '--bandeja'
            $case.backup[$file]=(Get-FileHash -LiteralPath $file).Hash
            $expected='Unexpected startup shortcut'
        }
        'offline' {
            [IO.File]::WriteAllText("$app\Probe182.exe",'untrusted')
            $case.backup["$app\Probe182.exe"]=(Get-FileHash -LiteralPath "$app\Probe182.exe").Hash
            $options.OfflineProbe182='0'*64
            $expected='Trial renderer or launcher changed'
        }
        'exit' {[IO.File]::WriteAllText("$app\fail.txt",'x');$expected='Candidate exited'}
        'lock' {$lock=[IO.File]::Open("$($case.home)\LumaUpgrade181.lock",'CreateNew','Write','None');$expected='Exception calling "Open"'}
    }
    $message=''
    try{[void](& $engine @options -Action Apply)}catch{$message=$_.Exception.Message}finally{if($lock){$lock.Dispose()}}
    Test-Result181 ($message.StartsWith($expected)) "preserve prior version on $fault"
    Assert-Original181 $case
}

$case=New-UpgradeCase181
$options=$case.options
$app=$case.app
$txn="$($case.home)\LumaUpgrade181"
[void](& $engine @options -Action Apply)
$changed="$app\LumaUpdate.exe"
[IO.File]::WriteAllText($changed,'External revision')
$before=(Get-FileHash -LiteralPath "$($case.startup)\Luma Consola.lnk").Hash
$message=''
try{[void](& $engine @options -Action Restore)}catch{$message=$_.Exception.Message}
Test-Result181 ($message.StartsWith('Preserving external change') -and [IO.File]::ReadAllText($changed) -ceq 'External revision' -and
    (Get-FileHash -LiteralPath "$($case.startup)\Luma Consola.lnk").Hash -ceq $before) 'external changes block rollback before any file is touched'

if($Installed179){
    $cutover="$repo\integrations\native\Cutover181.ps1"
    $case=New-UpgradeCase181
    $options=$case.options
    $app=$case.app
    $startup=$case.startup
    $cfg="$($case.home)\Stream\config"
    [void][IO.Directory]::CreateDirectory($cfg)
    $dir=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Playnite'
    $uuid='01234567-89ab-cdef-8123-887766554433'
    $slot=[ordered]@{name='Playnite';uuid=$uuid;cmd='';'working-dir'=$dir;'image-path'='playnite_boxart.png'
        detached=@('"'+$dir+'\Playnite.FullscreenApp.exe" --startfullscreen --hidesplashscreen')
        'allow-client-commands'=$false;elevated=$false}
    $other=[ordered]@{name='Otro';uuid='01600000-aaaa-1111-0099-123456789abc';cmd='keep';extra=@('ø',2,3)}
    $initialStream=ConvertTo-Json -Depth 12 -InputObject ([ordered]@{apps=@($other,$slot);env=@{custom='keep'};other=3})
    [IO.File]::WriteAllText("$cfg\apps.json",$initialStream)
    [IO.File]::WriteAllText("$cfg\sunshine.conf",'file_apps = "./apps.json" # default')
    $streamHash=(Get-FileHash -LiteralPath "$cfg\apps.json").Hash
    [void][IO.Directory]::CreateDirectory("$app\Console")
    $fixture=[ordered]@{version=1;games=@([ordered]@{id='f923a38e-c38c-469d-ae37-d0a548d7eeb9';name='Faro';source='Steam';storeId='32';favorite=$true;seconds=60})}
    [IO.File]::WriteAllText("$app\Console\library.json",($fixture|ConvertTo-Json -Depth 5 -Compress))
    $case.backup["$app\Console\library.json"]=(Get-FileHash -LiteralPath "$app\Console\library.json").Hash
    foreach($file in @($options.Expected.Keys)){
        $verified=if($file -eq 'LumaUpdate.exe'){"$repo\build\$file"}
        elseif($file -eq 'Controller\ManbaConsola.exe'){"$repo\build\classic\ManbaConsola.exe"}
        elseif($file.StartsWith('Controller\')){"$repo\build\$file"}
        elseif($file.StartsWith('Modules\')){"$repo\installer\$([IO.Path]::GetFileName($file))"}
        else{"$repo\build\classic\$([IO.Path]::GetFileName($file))"}
        $candidate=if($file.StartsWith('Controller\') -or $file.StartsWith('Modules\')){$verified}else{"$installedRoot\$file"}
        $hash=(Get-FileHash -LiteralPath $verified).Hash
        if((Get-FileHash -LiteralPath $candidate).Hash -ne $hash){throw "Unexpected installed bytes for $file"}
        [IO.File]::Copy($candidate,"$($options.Payload)\$file",$true)
        $options.Expected[$file]=$hash
        if($file -match '(SDL3|ViGEmClient)\.dll$'){
            foreach($dest in "$app\$file","$($case.pad)\$([IO.Path]::GetFileName($file))"){
                [IO.File]::Copy($verified,$dest,$true)
                $case.backup[$dest]=$hash
            }
        }
    }
    foreach($attempt in 1,2){
        $status=& $cutover @options -Action Apply
        $link=$shell.CreateShortcut("$startup\Luma Consola.lnk")
        Test-Result181 ($status -ceq 'Verified' -and $link.TargetPath -ieq "$app\Luma.exe" -and $link.Arguments -ceq '--biblioteca-luma' -and
            !(Test-Path -LiteralPath "$startup\Luma RGB.lnk") -and (Test-Path -LiteralPath "$app\Preview\Stores\library.dat") -and
            (Test-Path -LiteralPath "$app\Preview\Art\catalog.dat")) "installed candidate started from migrated catalog, run $attempt"
        foreach($panel in 'Modules\Stream110.ps1','Modules\Stream110Panel.ps1','Modules\Saves110.ps1'){
            if((Get-FileHash -LiteralPath "$app\$panel").Hash -cne $options.Expected[$panel]){throw "Missing migrated module: $panel"}
        }
        $apps=Get-Content -LiteralPath "$cfg\apps.json" -Raw |ConvertFrom-Json
        Test-Result181 ($apps.apps.Count -eq 2 -and $apps.apps[0].cmd -ceq 'keep' -and $apps.apps[1].uuid -ceq $uuid -and
            $apps.apps[1].detached[0] -ceq ('"'+$app+'\Luma.exe" --biblioteca-luma')) "same streaming slot targets native library, run $attempt"
        $undone=& $cutover -Trial $options.Trial -Action Restore
        Test-Result181 ($undone -ceq 'Restored' -and (Get-FileHash -LiteralPath "$cfg\apps.json").Hash -ceq $streamHash) "restore streaming and startup, run $attempt"
        Assert-Original181 $case
    }
    if(Get-Process -Name 'Playnite*',Luma,ManbaConsola -ErrorAction SilentlyContinue){throw 'The VM migration left a running process'}
}
