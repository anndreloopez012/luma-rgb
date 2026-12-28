#requires -Version 7.2
# Mirror only the module indexes and the image used for the PE presence check.
# No launch scripts, game files, firmware, keys or saves enter the test profile.
[CmdletBinding()]
param(
    [ValidatePattern('\A[a-zA-Z0-9_-]{1,32}\z')][string]$Label='187',
    [ValidateRange(1,100000)][int]$ExpectedTitles
)
$ErrorActionPreference='Stop'
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$lab=Join-Path (Split-Path $repo -Parent) "Luma-Nativa-$Label\Motor"
function Assert-Plain187([string]$Path){
    $item=Get-Item -LiteralPath $Path -Force
    while($item){
        if($item.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected path redirection.'}
        if($item.PSIsContainer){$item=$item.Parent}else{$item=$item.Directory}
    }
}
Assert-Plain187 "$lab\Luma.Native.exe"
Assert-Plain187 "$lab\Preview"
$source=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'LumaPC\Modules'
$target=Join-Path $lab 'scratch\USERPROFILE\AppData\Local\LumaPC\Modules'
Assert-Plain187 "$lab\scratch\USERPROFILE"
[void][IO.Directory]::CreateDirectory("$lab\scratch\USERPROFILE\AppData\Local")
Assert-Plain187 "$lab\scratch\USERPROFILE\AppData\Local"
if(Test-Path -LiteralPath "$lab\scratch\USERPROFILE\AppData\Local\LumaPC"){throw 'Use a fresh, unmodified preview.'}
foreach($name in 'observed187.txt','report.log','DesktopLab.exe'){
    if(Test-Path -LiteralPath "$lab\$name"){throw 'Earlier test files present.'}
}
$owned=@{}
try{
    foreach($relative in 'emulators.json','Emu110.lock.json','EmuData\games.json','EmuData\profiles.json','EmuData\Engines\eden\eden.exe'){
        $path="$source\$relative"
        $dest="$target\$relative"
        Assert-Plain187 $path
        if((Get-Item -LiteralPath $path).Length -gt 512MB){throw 'Unexpected file size.'}
        [void][IO.Directory]::CreateDirectory((Split-Path $dest -Parent))
        Assert-Plain187 (Split-Path $dest -Parent)
        $hash=(Get-FileHash -LiteralPath $path).Hash
        [IO.File]::Copy($path,$dest)
        $owned[$dest]=$hash
        if((Get-FileHash -LiteralPath $dest).Hash -cne $hash){throw 'Inconsistent test input.'}
    }
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /target:exe "/out:$lab\DesktopLab.exe" "$PSScriptRoot\DesktopLab.cs"
    if($LASTEXITCODE){throw 'Desktop lab compilation failed.'}
    $owned["$lab\DesktopLab.exe"]=(Get-FileHash -LiteralPath "$lab\DesktopLab.exe").Hash
    Push-Location -LiteralPath $lab
    try{
        & .\DesktopLab.exe parallel
        if($LASTEXITCODE){throw 'Private startup failed.'}
        foreach($name in 'observed187.txt','report.log'){
            Assert-Plain187 "$lab\$name"
            $owned["$lab\$name"]=(Get-FileHash -LiteralPath "$lab\$name").Hash
        }
        $observed=[int](Get-Content -LiteralPath "$lab\observed187.txt" -Raw)
        Write-Host "Private startup with Eden metadata, titles=$observed."
        if($observed -lt 1 -or ($ExpectedTitles -and $ExpectedTitles -ne $observed)){throw 'Catalogue size mismatch.'}
    }finally{Pop-Location}
}finally{
    foreach($path in $owned.Keys){
        Assert-Plain187 $path
        if(!$path.StartsWith("$lab\",[StringComparison]::OrdinalIgnoreCase) -or
           (Get-FileHash -LiteralPath $path).Hash -cne $owned[$path]){throw 'Changed test path.'}
        Remove-Item -LiteralPath $path
    }
    foreach($folder in "$target\EmuData\Engines\eden","$target\EmuData\Engines","$target\EmuData",$target,"$lab\scratch\USERPROFILE\AppData\Local\LumaPC"){
        if(Test-Path -LiteralPath $folder){
            Assert-Plain187 $folder
            if(!(Get-ChildItem -LiteralPath $folder -Force)){[IO.Directory]::Delete($folder,$false)}
        }
    }
}
Write-Host 'PASS private library with emulator metadata. The copied inputs have been removed.'
