# Compile the optional SDL controller bridge for Windows x64.
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$zip=Join-Path $root '.cache\SDL3-3.4.22-win32-x64.zip'
$dir=Join-Path $root 'build\Controller'
[void](New-Item -ItemType Directory -Force -Path $dir)
if(!(Test-Path -LiteralPath $zip)){
    & curl.exe -fSsL --proto '=https' --proto-redir '=https' --max-time 120 -o $zip 'https://github.com/libsdl-org/SDL/releases/download/release-3.4.22/SDL3-3.4.22-win32-x64.zip'
    if($LASTEXITCODE){throw 'SDL 3.4.22'}
}
if((Get-FileHash -LiteralPath $zip).Hash -ne '274A51D063F1E66DC4A529AF80E52E5F9DE382BE3F045B84F0560D76B277F417'){throw 'SDL archive mismatch'}
& tar.exe -xf $zip -C $dir SDL3.dll LICENSE.txt
if($LASTEXITCODE -or (Get-FileHash -LiteralPath "$dir\SDL3.dll").Hash -ne '6CFFCF8ABEA2D0368AC7685E1E9BDF02A4F8D02BC33F623801F5898DE70C9AA1'){throw 'SDL binary mismatch'}
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /target:winexe /codepage:65001 /optimize+ /r:System.Web.Extensions.dll "/out:$dir\ManbaConsola.exe" "$root\src\Controller\*.cs"
if($LASTEXITCODE){throw 'Controller build'}
