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
    [IO.File]::WriteAllText($addons,'param([switch]$Apply,[switch]$ConsoleExtras,[switch]$SkipSocial);[IO.File]::WriteAllText("$PSScriptRoot\selected.txt","$Apply/$ConsoleExtras/$SkipSocial");exit 0')
    foreach($exit in 1,2,3,4){
        [IO.File]::WriteAllText($deploy,'param([switch]$Apply);exit '+$exit)
        & $runner -Social -ConsoleExtras
        if($LASTEXITCODE -ne $exit -or [IO.File]::Exists($seen)){throw 'Did not defer optional downloads'}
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
    [IO.File]::WriteAllText($addons,'exit 1')
    & $runner -ConsoleExtras
    if($LASTEXITCODE -ne 5){throw 'Addon error reported as success'}
    Write-Output 'PASS 9 Deck setup cases including retry after an open session, add-on selection and incomplete downloads'
}finally{
    if((Get-Item -LiteralPath $folder).FullName -ne $folder -or (Split-Path $folder -Leaf) -notmatch '^luma-deck122-[a-f0-9]{32}$'){throw 'Unexpected fixture'}
    Remove-Item -LiteralPath $folder -Recurse -Force
}
