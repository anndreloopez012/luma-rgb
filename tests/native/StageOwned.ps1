#requires -Version 7.0
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Source,[Parameter(Mandatory)][string]$Destination)
$ErrorActionPreference='Stop'
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$root=Join-Path $repo 'build\laboratorio'
$lab=Get-Item -LiteralPath $Destination
if($lab.Parent.FullName -ne $root -or $lab.Name -notmatch '^luma-test-[a-f0-9]{32}$'){throw 'Unexpected test location'}
foreach($path in @($lab.FullName,$root,(Split-Path $root -Parent))){
    if((Get-Item -LiteralPath $path).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Lab link'}
}
$src=Get-Item -LiteralPath $Source
if(!$src.PSIsContainer -or $src.FullName -notmatch '^[A-Za-z]:\\'){throw 'A local GOG game directory is required.'}
for($p=$src;$p;$p=$p.Parent){if($p.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Source link'}}
$games=@{'1223053864'='Overcooked';'1297999995'='Overcooked2'}
$ids=@($games.Keys | Where-Object {Test-Path -LiteralPath (Join-Path $src.FullName "goggame-$_.info")})
if($ids.Count -ne 1){throw 'Only the two supported standalone GOG editions can be tested'}
$id=$ids[0];$title=$games[$id]
if(Get-Process -Name $title -ErrorAction SilentlyContinue){throw 'The game is already open'}
$info=Get-Item -LiteralPath (Join-Path $src.FullName "goggame-$id.info")
if($info.Length -gt 1MB -or $info.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Invalid game manifest'}
$m=Get-Content -LiteralPath $info.FullName -Raw|ConvertFrom-Json
if($m.gameId -ne $id -or $m.playTasks[0].path -ne "$title.exe"){throw 'Unexpected game edition'}
$target=Join-Path $lab.FullName 'Owned'
if(Test-Path -LiteralPath $target){throw 'Test already staged'}
[void](New-Item -ItemType Directory -Path $target)
$names=@("$title.exe","$($title)_Data","goggame-$id.info")
if($title -eq 'Overcooked2'){$names+=@('MonoBleedingEdge','msvcp140.dll','steam_api64.dll','UnityCrashHandler64.exe','UnityPlayer.dll','vcruntime140.dll','WinPixEventRuntime.dll')}
foreach($name in $names){
    $item=Get-Item -LiteralPath (Join-Path $src.FullName $name)
    if(($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -or ($item.PSIsContainer -and (Get-ChildItem -LiteralPath $item.FullName -Force -Recurse -Attributes ReparsePoint|Select-Object -First 1))){throw 'Game files may not contain links'}
    Copy-Item -LiteralPath $item.FullName -Destination $target -Recurse
}
if((Get-FileHash -LiteralPath (Join-Path $target "$title.exe")).Hash -ne (Get-FileHash -LiteralPath (Join-Path $src.FullName "$title.exe")).Hash){throw 'Executable mismatch'}
$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $csc /nologo /target:winexe /platform:x64 "/out:$target\Guard.exe" (Join-Path $PSScriptRoot 'ContainerCheck.cs')
if($LASTEXITCODE){throw 'Could not build the isolation test'}
Write-Host "Staged verified copy of $title. No game save was copied."
