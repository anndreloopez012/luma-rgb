# Compile the optional SDL controller bridge for Windows x64.
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$zip=Join-Path $root '.cache\SDL3-3.4.22-win32-x64.zip'
$dir=Join-Path $root 'build\Controller'
[void](New-Item -ItemType Directory -Force -Path $dir)
[void](New-Item -ItemType Directory -Force -Path "$root\.cache")
if(!(Test-Path -LiteralPath $zip)){
    & curl.exe -fSsL --proto '=https' --proto-redir '=https' --max-time 120 -o $zip 'https://github.com/libsdl-org/SDL/releases/download/release-3.4.22/SDL3-3.4.22-win32-x64.zip'
    if($LASTEXITCODE){throw 'SDL 3.4.22'}
}
if((Get-FileHash -LiteralPath $zip).Hash -ne '274A51D063F1E66DC4A529AF80E52E5F9DE382BE3F045B84F0560D76B277F417'){throw 'SDL archive mismatch'}
& tar.exe -xf $zip -C $dir SDL3.dll LICENSE.txt
if($LASTEXITCODE -or (Get-FileHash -LiteralPath "$dir\SDL3.dll").Hash -ne '6CFFCF8ABEA2D0368AC7685E1E9BDF02A4F8D02BC33F623801F5898DE70C9AA1'){throw 'SDL binary mismatch'}
# Official NuGet package, verified against the NuGet repository signature and
# SHA-512 catalog on import. Extract only its native x64 DLL. Nothing in this
# build script installs or starts a device driver.
$nuget=Join-Path $root '.cache\nefarius.vigem.client.1.21.256.nupkg'
if(!(Test-Path -LiteralPath $nuget)){
    & curl.exe -fSsL --proto '=https' --proto-redir '=https' --max-time 90 -o $nuget 'https://api.nuget.org/v3-flatcontainer/nefarius.vigem.client/1.21.256/nefarius.vigem.client.1.21.256.nupkg'
    if($LASTEXITCODE){throw 'Nefarius.ViGEm.Client 1.21.256'}
}
if((Get-FileHash -LiteralPath $nuget).Hash -ne 'FF460031B33E0882CD1166FE2D072D0FE97578480C61ED85DCCFA6C930FDB55E'){throw 'ViGEmClient package mismatch'}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive=[System.IO.Compression.ZipFile]::OpenRead($nuget)
try{
    $source=$archive.GetEntry('lib/netstandard2.0/Nefarius.ViGEm.Client.dll').Open()
    $stream=New-Object IO.MemoryStream
    try{
        $source.CopyTo($stream)
        # costura64.vigemclient.dll in this exact package. Read as data and
        # avoid executing the .NET module initializer in the build process.
        $client=New-Object byte[] 141312
        [Array]::Copy($stream.ToArray(),112596,$client,0,$client.Length)
    }finally{$source.Dispose();$stream.Dispose()}
}finally{$archive.Dispose()}
$digest=[Security.Cryptography.SHA256]::Create()
try{$hash=[BitConverter]::ToString($digest.ComputeHash($client)).Replace('-','')}finally{$digest.Dispose()}
if($hash -ne '00303F99E1968D523FBD08A7C691D60D145B7335059EC593947841D124C10875'){throw 'ViGEmClient x64 mismatch'}
[IO.File]::WriteAllBytes("$dir\ViGEmClient.dll",$client)
$notice=Join-Path $root '.cache\ViGEmClient-LICENSE.txt'
if(!(Test-Path -LiteralPath $notice)){
    & curl.exe -fSsL --proto '=https' --proto-redir '=https' --max-time 60 -o $notice 'https://raw.githubusercontent.com/nefarius/ViGEmClient/b66d02d57e32cc8595369c53418b843e958649b4/LICENSE'
    if($LASTEXITCODE){throw 'ViGEmClient license download failed'}
}
if((Get-FileHash -LiteralPath $notice).Hash -ne '445B3BCCD103D39CAB7E9B276DD966D60269CF5C44B4B8A118E48BC4C7C4F0DB'){throw 'ViGEmClient license mismatch'}
Copy-Item -LiteralPath $notice -Destination "$dir\ViGEmClient-LICENSE.txt" -Force
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /target:winexe /codepage:65001 /optimize+ /r:System.Web.Extensions.dll "/r:$env:windir\Microsoft.NET\Framework64\v4.0.30319\WPF\WindowsBase.dll" "/r:$env:windir\Microsoft.NET\Framework64\v4.0.30319\WPF\UIAutomationClient.dll" "/r:$env:windir\Microsoft.NET\Framework64\v4.0.30319\WPF\UIAutomationTypes.dll" "/out:$dir\ManbaConsola.exe" "$root\src\Controller\*.cs"
if($LASTEXITCODE){throw 'Controller build'}

# The verifier must be a distinct process outside the HidHide allowlist.
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /target:exe /codepage:65001 /optimize+ "/out:$dir\LumaFilter.exe" "$root\src\Filter\*.cs"
if($LASTEXITCODE){throw 'Filter helper build'}

& "$PSScriptRoot\EmuPads112.ps1"
