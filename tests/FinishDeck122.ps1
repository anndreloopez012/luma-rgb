#requires -Version 5.1
# Isolated scripts only. Never starts Playnite, opens a prompt or contacts a store.
$ErrorActionPreference='Stop'
$folder=Join-Path ([IO.Path]::GetTempPath()) ('luma-deck122-'+[guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($folder)
try{
    Copy-Item -LiteralPath "$PSScriptRoot\..\installer\FinishDeck122.ps1" -Destination $folder
    $deploy=Join-Path $folder 'deploy.ps1'
    $addons=Join-Path $folder 'PlayniteAddons.ps1'
    $seen=Join-Path $folder 'selected.txt'
    $runner=Join-Path $folder 'FinishDeck122.ps1'
    $fake=Join-Path $folder 'StartupFixture.cs'
    $signal=Join-Path $folder 'startup.txt'
    $result=Join-Path $folder 'status.txt'
    [IO.File]::WriteAllText($fake,@'
using System;
using System.IO;
class Fixture {
    static int Main(string[] args){
        string folder=AppDomain.CurrentDomain.BaseDirectory;
        if(args.Length!=1||args[0]!="--configure"||Environment.CurrentDirectory!=folder.TrimEnd('\\'))return 98;
        File.AppendAllText(Path.Combine(folder,"startup.txt"),"x");
        return int.Parse(File.ReadAllText(Path.Combine(folder,"status.txt")));
    }
}
'@)
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe "/out:$folder\LumaInicio.exe" $fake
    if($LASTEXITCODE){throw 'Cannot compile the isolated startup fixture'}
    [IO.File]::WriteAllText($result,'0')
    [IO.File]::WriteAllText($addons,'param([switch]$Apply,[switch]$ConsoleExtras,[switch]$SkipSocial);[IO.File]::WriteAllText("$PSScriptRoot\selected.txt","$Apply/$ConsoleExtras/$SkipSocial");exit 0')
    foreach($exit in 1,2,3,4){
        [IO.File]::WriteAllText($deploy,'param([switch]$Apply);exit '+$exit)
        & $runner -Social -ConsoleExtras -ConsoleStartup
        if($LASTEXITCODE -ne $exit -or [IO.File]::Exists($seen) -or [IO.File]::Exists($signal)){throw 'Did not defer startup and downloads'}
    }
    [IO.File]::WriteAllText($deploy,'param([switch]$Apply); if(!$Apply){exit 1};exit 0')
    & $runner
    if($LASTEXITCODE -ne 0 -or [IO.File]::Exists($seen)){throw 'Unselected addons'}
    foreach($s in $true,$false){
        foreach($e in $true,$false){
            if(!$s -and !$e){continue}
            & $runner -Social:$s -ConsoleExtras:$e
            if($LASTEXITCODE -ne 0 -or [IO.File]::ReadAllText($seen) -ne "True/$e/$(!$s)"){throw 'Wrong selection'}
        }
    }
    if([IO.File]::Exists($signal)){throw 'Startup configured without selection'}
    foreach($status in 0,10,11,91){
        $expected=if($status -eq 91){6}else{$status}
        [IO.File]::WriteAllText($result,"$status")
        [IO.File]::WriteAllText($signal,'')
        [IO.File]::WriteAllText($seen,'')
        & $runner -ConsoleStartup
        if($LASTEXITCODE -ne $expected -or [IO.File]::ReadAllText($signal) -cne 'x' -or [IO.File]::ReadAllText($seen)){throw "Unexpected start result $status"}
        & $runner -ConsoleStartup -Social
        if($LASTEXITCODE -ne $expected -or [IO.File]::ReadAllText($signal) -cne 'xx' -or [IO.File]::ReadAllText($seen) -ne 'True/False/False'){throw "Addons or startup lost $status"}
    }
    [IO.File]::WriteAllText($addons,'exit 1')
    & $runner -ConsoleExtras
    if($LASTEXITCODE -ne 5){throw 'Addon error reported as success'}
    foreach($status in 0,10,11,91){
        [IO.File]::WriteAllText($result,"$status")
        $expected=if($status -eq 91){26}else{20+$status}
        & $runner -ConsoleExtras -ConsoleStartup
        if($LASTEXITCODE -ne $expected){throw "Lost pending downloads and startup status $status"}
    }
    [IO.File]::Delete("$folder\LumaInicio.exe")
    & $runner -ConsoleStartup
    if($LASTEXITCODE -ne 6){throw 'Missing startup component reported as success'}
    Write-Output 'PASS 22 Deck setup cases including startup, fallback, conflict, retry and incomplete downloads'
}finally{
    if((Get-Item -LiteralPath $folder).FullName -ne $folder -or (Split-Path $folder -Leaf) -notmatch '^luma-deck122-[a-f0-9]{32}$'){throw 'Unexpected fixture'}
    Remove-Item -LiteralPath $folder -Recurse -Force
}
