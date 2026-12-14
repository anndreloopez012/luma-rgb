# Build the read-only SDL observer. It must use a separate process from
# the allowlisted bridge to see the same devices as the emulator.
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
$dest=Join-Path $repo 'build\EmuPads'
[void][IO.Directory]::CreateDirectory($dest)
$zip2=Join-Path $repo '.cache\SDL2-2.32.10-win32-x64.zip'
if(![IO.File]::Exists($zip2)){
    & curl.exe -q -fSsL --proto '=https' --proto-redir '=https' --max-time 120 -o $zip2 'https://github.com/libsdl-org/SDL/releases/download/release-2.32.10/SDL2-2.32.10-win32-x64.zip'
    if($LASTEXITCODE){throw 'SDL2'}
}
if((Get-FileHash -LiteralPath $zip2).Hash -ne '6CF9706EEFD0A4A06DC764007934D428AFAF029FABDD408A9E646048C91E18FB'){throw 'SDL2 archive mismatch'}
& tar.exe -xf $zip2 -C $dest SDL2.dll README-SDL.txt
if($LASTEXITCODE -or (Get-FileHash "$dest\SDL2.dll").Hash -ne 'B37740A72A7A9706216DF9F0134894BB7A850B356FD149398C67D874CBCFACB4'){throw 'SDL2 binary mismatch'}
$license2=Join-Path $repo '.cache\SDL2-LICENSE.txt'
if(![IO.File]::Exists($license2)){
    & curl.exe -q -fSsL --proto '=https' --proto-redir '=https' --max-time 60 -o $license2 'https://raw.githubusercontent.com/libsdl-org/SDL/release-2.32.10/LICENSE.txt'
    if($LASTEXITCODE){throw 'SDL2 license'}
}
if((Get-FileHash $license2).Hash -ne '97F35B302B361680EC1E891E95D2D52097BB95ABFF361434916D99DC1305F127'){throw 'SDL2 license mismatch'}
Copy-Item -LiteralPath $license2 -Destination "$dest\SDL2-LICENSE.txt" -Force
Copy-Item -LiteralPath "$repo\build\Controller\SDL3.dll","$repo\build\Controller\LICENSE.txt" -Destination $dest -Force
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /target:exe /codepage:65001 /optimize+ /r:System.Web.Extensions.dll "/out:$dest\LumaEmuPads.exe" "$repo\src\Emulation\PadProbe112.cs"
if($LASTEXITCODE){throw 'Failed to build the emulator controller probe.'}
