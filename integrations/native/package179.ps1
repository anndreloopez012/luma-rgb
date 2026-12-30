#requires -Version 5.1
# Compile only. The resulting preview may be exercised on a clean Windows VM.
# Prepare scripts/setup.ps1 dependencies, then integrations/native/build.ps1 -Integrated.
[CmdletBinding()]
param([switch]$NativeCandidate179,[string]$Compiler='ISCC.exe')
$ErrorActionPreference='Stop'
if(!$NativeCandidate179){throw 'Explicit opt-in required: -NativeCandidate179'}
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$revision188=& "$repo\integrations\native\Revision188.ps1"
$iscc=Get-Item -LiteralPath (Get-Command $Compiler -CommandType Application).Source
if($iscc.Name -ine 'ISCC.exe' -or (Get-AuthenticodeSignature -LiteralPath $iscc.FullName).Status -ne 'Valid'){
    throw 'Use a signed copy of ISCC.exe.'
}
function Assert-CandidateFile([string]$Path){
    $item=Get-Item -LiteralPath $Path -Force
    if($item.Attributes -band [IO.FileAttributes]::ReparsePoint){throw "Unexpected link: $Path"}
}
function Assert-CandidateDigest([string]$Path,[string]$Expected){
    if((Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash -ne $Expected){throw "Unexpected SHA-256: $Path"}
}
$build=Join-Path $repo 'build'
Assert-CandidateFile $build
$root=Join-Path $build 'candidate-179'
[void][IO.Directory]::CreateDirectory($root)
Assert-CandidateFile $root
$out=Join-Path $root ([guid]::NewGuid().ToString('N').Substring(0,12))
if(Test-Path -LiteralPath $out){throw 'Exclusive directory required'}
$stage=Join-Path $out 'input'
[void][IO.Directory]::CreateDirectory($stage)
# A fixed allowlist, even for legacy wildcard entries in the regular installer.
# In particular there is no way to stage profiles, caches, save data or captures.
$inputs=[ordered]@{
    '.'='LICENSE'
    'build\classic'='Luma.exe ManbaConsola.exe Luma.Native.exe SharpDX.dll SharpDX.Direct3D11.dll SharpDX.DXGI.dll NAudio.dll QRCoder.dll Microsoft.Web.WebView2.Core.dll Microsoft.Web.WebView2.Wpf.dll WebView2Loader.dll WebView2.LICENSE.txt WebView2.NOTICE.txt'
    'build'='LumaUpdate.exe WakeScan.exe'
    'build\Controller'='LumaFilter.exe SDL3.dll ViGEmClient.dll LICENSE.txt ViGEmClient-LICENSE.txt'
    'build\EmuPads'='LumaEmuPads.exe SDL2.dll SDL3.dll README-SDL.txt SDL2-LICENSE.txt LICENSE.txt'
    'build\Widget\entrypoint'='LumaPanel.exe'
    'src\Desktop'='Luma.ico'
    'src\Hub'='fuse-license.txt'
    'src\Widget'='AppxManifest.xml Logo.png Small.png Splash.png Store.png'
    'src\Widget\GameBar'='icon.png'
    'installer'='Luma.iss Modules110.iss Presets122.iss Readiness120.iss Widget122.iss Avisos.txt Avisos-Widget.txt NAudio-license.txt QRCoder-license.txt SharpDX-license.txt Panel110.ps1 Route116.ps1 PrepareSaves122.ps1 Saves110.ps1 SaveVolume110.ps1 Emu110Artwork.ps1 Emu110BoxArt.ps1 Emu110Core.ps1 Emu110EdenPads.ps1 Emu110History.ps1 Emu110Language.ps1 Emu110Pads.ps1 Emu110Panel.ps1 Emu110Poster.ps1 Emu110RetroPads.ps1 Emu110SonyPads.ps1 Emu110Panel.xaml Emu110.lock.json Emulators110.ps1 Stream110.ps1 Stream110Panel.ps1 Lamp110.ps1 Nintendo122.ps1 Deps65.ps1 Rgb120.ps1 OpenRGB120.txt GameBar.ps1 Widget122.ps1'
    'docs'='HUB-152.md GALERIA-152.md MANDO-64.md PRIVACIDAD.md STREAM-110.md MANDO-81.md MANDOS-112.md IDIOMAS-113.md AUDIO-113.md PERFILES-115.md SONIDO-115.md COMPATIBILIDAD-115.md DISTRIBUCION-115.md AUDIO-MIRROR-113.md AUDIO-APPS-113.md SONYPADS-112.md RETROPADS-112.md LIBRETRO-111.md EMULADORES-110.md CONTINUIDAD-127.md RENDIMIENTO-128.md ALMACENAMIENTO-125.md WIDGET-129.md TERCEROS.md Guia-Luma.txt'
    'docs\licencias'='HIDAPI-0.15.0-BSD.txt HidHide-1.5.230.0-MIT.txt Legendary-0.21.1-GPL-3.txt libusb-1.0.27-LGPL-2.1.txt OpenRGB-1.1-GPL-2.txt Qt-6.8.3-GPL-3.txt Qt-6.8.3-LGPL-3.txt ViGEmBus-1.22.0-BSD-3-Clause.txt'
    'scripts'='Notices117.ps1'
    '.cache'='HidHide_1.5.230_x64.exe'
    '.cache\sdk'='license.txt'
    '.cache\libs'='LICENSE.TXT'
    '.cache\runtime'='LICENSE.TXT'
}
$expected=@{}
foreach($folder in $inputs.Keys){
    $source=$repo
    foreach($segment in $folder.Split('\')){$source=Join-Path $source $segment; Assert-CandidateFile $source}
    $destination=Join-Path $stage $folder
    [void][IO.Directory]::CreateDirectory($destination)
    foreach($name in $inputs[$folder].Split(' ')){
        $file=Join-Path $source $name
        Assert-CandidateFile $file
        $copy=[IO.Path]::GetFullPath((Join-Path $destination $name))
        [IO.File]::Copy($file,$copy)
        if($folder -notin '.cache\sdk','.cache\libs','.cache\runtime','scripts' -and
           $name -notin 'Luma.Native.exe','Avisos-Widget.txt' -and $name -notlike '*.iss'){
            $expected[$copy]=(Get-FileHash -LiteralPath $file).Hash
        }
    }
}
Push-Location -LiteralPath $stage
try{
    # Keep the standard verification and notice generation isolated from build/.
    & "$stage\installer\Deps65.ps1" -Component Prepare
    & "$stage\scripts\Notices117.ps1" -IncludeWidget
    $web=Join-Path $stage 'verified'
    [void][IO.Directory]::CreateDirectory($web)
    $archive='microsoft.web.webview2.1.0.4443.33.nupkg'
    [IO.File]::Copy("$build\classic\$archive","$web\$archive")
    & "$PSScriptRoot\webview.ps1" -Output $web
    foreach($name in 'Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.Wpf.dll','WebView2Loader.dll','WebView2.LICENSE.txt','WebView2.NOTICE.txt'){
        Assert-CandidateDigest "build\classic\$name" (Get-FileHash -LiteralPath "$web\$name").Hash
        if($name.EndsWith('.txt')){
            [IO.File]::AppendAllText("$stage\build\Luma-Notices.txt",[Environment]::NewLine+"Microsoft WebView2 ($name)"+[Environment]::NewLine+[IO.File]::ReadAllText("$web\$name"),[Text.Encoding]::Unicode)
        }
    }
    Assert-CandidateDigest "$repo\.cache\jsqr-1.4.0.tgz" 'B5299B37917A1FE7A8CAB9DD5CC6B8ACCF82663ADD80ABE5BF7761A921CC6602'
    & tar.exe -xf "$repo\.cache\jsqr-1.4.0.tgz" -C "$stage\build" package/LICENSE package/dist/jsQR.js
    if($LASTEXITCODE){throw 'Missing jsQR license'}
    foreach($folder in 'EmuPads','Controller'){
        Assert-CandidateDigest "build\$folder\SDL3.dll" '6CFFCF8ABEA2D0368AC7685E1E9BDF02A4F8D02BC33F623801F5898DE70C9AA1'
    }
    Assert-CandidateDigest 'build\EmuPads\SDL2.dll' 'B37740A72A7A9706216DF9F0134894BB7A850B356FD149398C67D874CBCFACB4'
    Assert-CandidateDigest 'build\EmuPads\SDL2-LICENSE.txt' '97F35B302B361680EC1E891E95D2D52097BB95ABFF361434916D99DC1305F127'
    Assert-CandidateDigest 'build\Controller\ViGEmClient.dll' '00303F99E1968D523FBD08A7C691D60D145B7335059EC593947841D124C10875'
    Assert-CandidateDigest 'build\Controller\ViGEmClient-LICENSE.txt' '445B3BCCD103D39CAB7E9B276DD966D60269CF5C44B4B8A118E48BC4C7C4F0DB'
    foreach($path in 'build\Luma-Notices.txt','build\package\LICENSE'){
        $expected["$stage\$path"]=(Get-FileHash -LiteralPath $path).Hash
    }
    # The desktop build embeds Hub resources. Reject an unexpected resource
    # (e.g. a test fixture copied into src/Hub) even when its file isn't staged.
    $allowed='ClassicDock.xaml ClassicHome.xaml ClassicRail.xaml ClassicSky.xaml Luma.Cosmos.png OpenRGB120.sha256 Hub.jsQR.js Hub.jsQR-license.txt'.Split(' ')
    $hub='app.webmanifest connect.js deck.css devices.js fuse-license.txt fuse.js gestures156.js hub.css hub.js icon192.png icon5-180.png icon5-192.png icon5-512.png icon512.png index.html pad62.css pad62.js suite.js sw.js ux.css ux.js wake120.js'
    $allowed+=@($hub.Split(' ') | ForEach-Object {"Hub.$_"})
    $resources=& "$env:WINDIR\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -NonInteractive -Command '
        $ErrorActionPreference="Stop"
        $app=[Reflection.Assembly]::ReflectionOnlyLoadFrom((Resolve-Path "build\classic\Luma.exe").Path)
        $app.GetManifestResourceNames()
        foreach($entry in @{"Hub.jsQR.js"="build\package\dist\jsQR.js";"Hub.jsQR-license.txt"="build\package\LICENSE"}.GetEnumerator()){
            $stream=$app.GetManifestResourceStream($entry.Key)
            try{if((Get-FileHash -InputStream $stream).Hash -ne (Get-FileHash $entry.Value).Hash){exit 1}}finally{$stream.Dispose()}
        }'
    if($LASTEXITCODE -or !$resources -or (Compare-Object $allowed $resources -CaseSensitive)){throw 'Unexpected desktop resources'}
    & "$stage\build\classic\Luma.Native.exe" --check-integrated
    if($LASTEXITCODE){throw 'Desktop + bridge manifest failed'}
    $flags=@('/DNativeCandidate179=1','/DOnlineWidget=1',"/O$out")
    & $iscc.FullName /Q @flags 'installer\Luma.iss'
    if($LASTEXITCODE){throw 'ISCC failed'}
    $result=Join-Path $out "Luma-Native-Candidate-$revision188.exe"
    Assert-CandidateFile $result
    # Compare every input, including optional modules, to ISCC's own indexed
    # list and checksums. Keep only relative names in the retained manifest.
    $manifest=Join-Path $out "Luma-Native-Candidate-$revision188.manifest.txt"
    $rows=@(Import-Csv -LiteralPath $manifest -Delimiter ([char]9) -Encoding UTF8)
    $lines=foreach($row in $rows){
        $source=[IO.Path]::GetFullPath($row.SourceFilename)
        if(!$expected.ContainsKey($source) -or $expected[$source] -ne $row.SHA256Sum){throw 'Unexpected, duplicate or changed package input'}
        $expected.Remove($source)
        $row.SHA256Sum+'  '+$source.Substring($stage.Length+1)
    }
    if($expected.Count){throw "Missing $($expected.Count) package inputs"}
    [IO.File]::WriteAllLines($manifest,[string[]]$lines,[Text.UTF8Encoding]::new($false))
    Write-Host "Verified $($rows.Count) files, $($resources.Count) embedded resources. No install or startup."
    Get-FileHash -LiteralPath $result -Algorithm SHA256
} finally {Pop-Location}
