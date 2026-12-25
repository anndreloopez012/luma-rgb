#requires -Version 7.0
[CmdletBinding()]
param([switch]$Eden,[switch]$Moonlight,[ValidatePattern('^[A-Za-z0-9_-]+$')][string]$BuildName='classic')
# Run after integrations/native/build.ps1 -Integrated -LocalGames.
# -Eden takes only the CLI from the pinned cached ZIP. No ROM, NAND or keys.
# -Moonlight uses a local CLI fixture to exercise Luma's client protocol, not
# a real server, authentication, video encoding, networking hardware or input.
$ErrorActionPreference='Stop'
if(!$IsWindows -or !($Eden -or $Moonlight)){throw 'Choose -Eden or -Moonlight on Windows.'}
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$source=Join-Path $repo "build\$BuildName"
$base=Join-Path $repo 'build\remote-runtime'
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
        Write-Host "Staged Eden $version command-line executable only."
    }
    $env:LUMA_REMOTE_LAB=$name
    & "$dir\DesktopLab.exe"
    if($LASTEXITCODE){throw 'Private desktop returned an error.'}
    $report=Get-Content -LiteralPath "$dir\report.log" -Raw
    if(!$report.Contains('PASS isolated remote lab') -or ($Eden -and !$report.Contains('PASS isolated Eden CLI --version')) -or
        ($Moonlight -and !$report.Contains('PASS local Moonlight CLI contract'))){throw 'Remote checks missing. Compile with -Integrated -LocalGames.'}
}finally{
    $env:LUMA_REMOTE_LAB=$old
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
