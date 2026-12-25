#requires -Version 7.0
[CmdletBinding()]
param([switch]$Eden,[switch]$Moonlight,[ValidatePattern('^[A-Za-z0-9_-]+$')][string]$BuildName='classic')
# Run after integrations/native/build.ps1 -Integrated -LocalGames.
# -Eden takes only the CLI from the pinned cached ZIP and loads generated
# 2/8 player configurations twice. No ROM, NAND, real controllers or keys.
# -Moonlight uses a local CLI fixture to exercise Luma's client protocol, not
# a real server, authentication, video encoding, networking hardware or input.
$ErrorActionPreference='Stop'
if(!$IsWindows -or !($Eden -or $Moonlight)){throw 'Choose -Eden or -Moonlight on Windows.'}
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$source=Join-Path $repo "build\$BuildName"
$base=Join-Path $repo 'build\remote-runtime'
if($BuildName -ne 'classic'){$base=Join-Path $source 'remote-runtime'}
function Assert-Offline([string]$Path){
    if($Path -notmatch '^[A-Za-z]:\\' -or [IO.DriveInfo]::new($Path).DriveType -notin 'Fixed','Removable'){throw 'Local path required.'}
    $cur=Get-Item -LiteralPath $Path
    while($cur){
        if($cur.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected link.'}
        if($cur.PSIsContainer){$cur=$cur.Parent}else{$cur=$cur.Directory}
    }
}
Assert-Offline $source
if(!(Test-Path -LiteralPath $base)){[void](New-Item -Path $base -ItemType Directory)}
Assert-Offline $base
$name='luma-test-'+[guid]::NewGuid().ToString('N')
$dir=Join-Path $base $name
[void](New-Item -Path $dir -ItemType Directory)
$files=@('Luma.Native.exe','Luma.exe','ManbaConsola.exe','NAudio.dll','QRCoder.dll','SharpDX.dll','SharpDX.Direct3D11.dll','SharpDX.DXGI.dll',
    'Microsoft.Web.WebView2.Wpf.dll','Microsoft.Web.WebView2.Core.dll','WebView2Loader.dll','WebView2.LICENSE.txt','WebView2.NOTICE.txt')
foreach($leaf in $files){
    $path=Join-Path $source $leaf
    Assert-Offline $path
    Copy-Item -LiteralPath $path -Destination $dir
}
$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
function New-LocalProbe([string]$File,[string]$Output,[string]$Type='winexe'){
    $inputPath=Join-Path $PSScriptRoot $File
    Assert-Offline $inputPath
    & $csc /nologo /platform:x64 "/target:$Type" "/out:$dir\$Output" $inputPath
    if($LASTEXITCODE){throw "Failed to build $File"}
}
New-LocalProbe DesktopLab.cs DesktopLab.exe exe
if($Moonlight){New-LocalProbe RemoteLoopProbe.cs LoopProbe.exe exe}
$stage=Join-Path $dir 'Owned'
$old=$env:LUMA_REMOTE_LAB
$sessions=@{}
try{
    if($Eden){
        $zip=Join-Path $env:LOCALAPPDATA 'LumaPC\Modules\EmuData\Cache\eden.zip'
        $lock=Join-Path $repo 'installer\Emu110.lock.json'
        Assert-Offline $zip
        Assert-Offline $lock
        $pin=(Get-Content -LiteralPath $lock -Raw|ConvertFrom-Json).packages.eden
        if($pin.sha256 -notmatch '^[0-9a-f]{64}$' -or $pin.url -notmatch '/v(\d+\.\d+\.\d+)/'){throw 'Invalid Eden lock.'}
        $version=$Matches[1]
        [void](New-Item -ItemType Directory -Path $stage)
        [void](New-Item -ItemType Directory -Path (Join-Path $stage 'user'))
        $stream=[IO.File]::OpenRead($zip)
        try{
            if($stream.Length -gt 512MB -or (Get-FileHash -InputStream $stream).Hash -ne $pin.sha256){throw 'Eden SHA-256 mismatch.'}
            $stream.Position=0
            $archive=[IO.Compression.ZipArchive]::new($stream,[IO.Compression.ZipArchiveMode]::Read)
            try{
                $items=@($archive.Entries|Where-Object FullName -ceq 'eden-cli.exe')
                if($items.Count -ne 1 -or $items[0].Length -lt 1MB -or $items[0].Length -gt 128MB){throw 'Unexpected CLI entry.'}
                [IO.Compression.ZipFileExtensions]::ExtractToFile($items[0],(Join-Path $stage 'eden-cli.exe'),$false)
            }finally{$archive.Dispose()}
        }finally{$stream.Dispose()}
        [IO.File]::WriteAllText((Join-Path $stage 'version.txt'),$version)
        New-LocalProbe ContainerCheck.cs 'Owned\Guard.exe'
        New-LocalProbe RemoteEdenCheck.cs 'Owned\Inspector.exe'
        $driver=Join-Path $repo 'installer\Emu110EdenPads.ps1'
        Assert-Offline $driver
        . $driver
        foreach($n in 2,8){
            # Keep journals and locks outside the AppContainer's writable
            # subtree. Only the generated text is copied into the fixture.
            $ini=Join-Path $dir "Seats $n.ini"
            [IO.File]::WriteAllLines($ini,[string[]]@('[Audio]','volume=0','volume\default=false','[Controls]',
                'player_0_button_a="engine:keyboard,code:17"','player_1_connected=false'))
            $pads=@(for($i=0;$i -lt $n;$i++){
                [pscustomobject]@{
                    port=$i;guid='0300abcd7e0500000920000000000000'
                    motion=($n -eq 2 -or $i%2 -eq 0);letters112=($n -eq 2 -or $i%2 -eq 1)
                    mapping='a:b0,b:b1,x:b2,y:b3,back:b4,start:b5,leftstick:b6,rightstick:b7,leftshoulder:b8,rightshoulder:b9,dpup:h0.1,dpright:h0.2,dpdown:h0.4,dpleft:h0.8,leftx:a0,lefty:a1,rightx:a2,righty:a3,lefttrigger:a4,righttrigger:a5'
                }
            })
            $sessions[$n]=Set-LumaEdenPads -ConfigPath $ini -Pads $pads
            $mapped=[IO.File]::ReadAllLines($ini)
            for($i=0;$i -lt 8;$i++){
                $on=($i -lt $n).ToString().ToLowerInvariant()
                if($mapped -cnotcontains "player_${i}_connected=$on"){throw 'Wrong seat count.'}
                if($i -ge $n){continue}
                $device='"engine:sdl,port:'+$i+',guid:030000007e0500000920000000000000,'
                $bindings=@($mapped | Where-Object { $_.StartsWith("player_${i}_") -and $_.Contains('engine:sdl') })
                if($bindings.Count -lt 22 -or @($bindings|Where-Object {!$_.Contains($device)}).Count){throw 'Wrong port.'}
                $button=if($pads[$i].letters112){0}else{1}
                if($mapped -cnotcontains ("player_${i}_button_a="+$device+'button:'+$button+'"')){throw 'Wrong button.'}
                $motion=if($pads[$i].motion){$device+'motion:0"'}else{'[empty]'}
                if($mapped -cnotcontains ("player_${i}_motionleft="+$motion)){throw 'Wrong motion.'}
            }
            Copy-Item -LiteralPath $ini -Destination $stage
        }
        Write-Host "Staged Eden $version command-line executable only."
    }
    $env:LUMA_REMOTE_LAB=$name
    & "$dir\DesktopLab.exe"
    if($LASTEXITCODE){throw 'Private desktop returned an error.'}
    $report=Get-Content -LiteralPath "$dir\report.log" -Raw
    if(!$report.Contains('PASS isolated remote lab') -or ($Eden -and !$report.Contains('PASS isolated Eden CLI --version')) -or
        ($Moonlight -and !$report.Contains('PASS local Moonlight CLI contract'))){throw 'Remote checks missing. Compile with -Integrated -LocalGames.'}
    if($Eden){
        if(!$report.Contains("PASS Eden CLI --default-2 /")){throw 'Missing negative control.'}
        foreach($n in 2,8){
            if(!$report.Contains("PASS Eden CLI --pads-$n /") -or !$report.Contains("PASS Eden CLI --reload-$n /")){throw 'Missing Eden readback.'}
            $ini=$sessions[$n].ConfigPath
            $output=Join-Path $stage "user\config\Seats $n.ini"
            Assert-Offline $output
            if((Get-Item -LiteralPath $output).Length -gt 256KB){throw 'Oversized INI.'}
            # Replay the actual normalized configuration through the normal
            # session teardown (2) and crash-recovery journal (8).
            [IO.File]::WriteAllBytes($ini,[IO.File]::ReadAllBytes($output))
            if($n -eq 2){Restore-LumaEdenPads $sessions[$n]}
            else{$sessions[$n].Lease.Dispose();Set-LumaEdenPads -ConfigPath $ini}
            $sessions.Remove($n)
            $restored=[IO.File]::ReadAllLines($ini)
            if($restored -cnotcontains 'player_0_button_a="engine:keyboard,code:17"' -or
               $restored -cnotcontains 'player_1_connected=false' -or $restored -cnotcontains 'volume=0' -or
               $restored -cnotcontains '[LibraryApplet]' -or @($restored -match 'guid:030000007e0500000920000000000000').Count -or
               (Test-Path -LiteralPath "$ini.luma-pads112.json")){throw 'Eden profile restoration failed.'}
            Write-Host "PASS Eden $n synthetic players restored after native INI rewrite."
        }
    }
}finally{
    $env:LUMA_REMOTE_LAB=$old
    foreach($session in $sessions.Values){$session.Lease.Dispose()}
    if($Eden -and (Test-Path -LiteralPath $stage)){
        Assert-Offline $stage
        $target=Get-Item -LiteralPath $stage
        if($target.FullName -ne $stage -or $target.Name -ne 'Owned' -or $target.Parent.Name -ne $name -or
            $name -notmatch '^luma-test-[0-9a-f]{32}$' -or $target.Parent.Parent.FullName -ne $base -or
            (Get-ChildItem -LiteralPath $stage -Force -Recurse -Attributes ReparsePoint|Select-Object -First 1)){throw 'Unexpected staging tree.'}
        if(Get-Process -Name 'eden-cli','Inspector','Guard' -ErrorAction SilentlyContinue|Where-Object {
            $_.Path -and $_.Path.StartsWith($stage+'\',[StringComparison]::OrdinalIgnoreCase)}){throw 'Staged probe still running.'}
        Remove-Item -LiteralPath $stage -Force -Recurse
    }
}
