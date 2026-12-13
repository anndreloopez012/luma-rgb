$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$pn="$env:LOCALAPPDATA\Playnite"
$net="$env:windir\Microsoft.NET\Framework\v4.0.30319"
$plug="$PSScriptRoot\bundle\LumaCollections_cdb8dca7-f890-4950-bcaf-89f29bf52d39"
[void](New-Item -ItemType Directory "$PSScriptRoot\test" -Force)
Copy-Item "$pn\Playnite.SDK.dll","$plug\LumaCollections.dll","$pn\Newtonsoft.Json.dll" "$PSScriptRoot\test" -Force
& "$net\csc.exe" /nologo /codepage:65001 /platform:x86 /optimize+ "/r:$PSScriptRoot\test\LumaCollections.dll" "/r:$PSScriptRoot\test\Playnite.SDK.dll" "/r:$net\WPF\WindowsBase.dll" "/r:$net\WPF\PresentationFramework.dll" "/out:$PSScriptRoot\test\Fixtures.exe" fixtures.cs
if($LASTEXITCODE){throw 'Compile'}
& "$PSScriptRoot\test\Fixtures.exe"
if($LASTEXITCODE){throw 'Fixture'}
& "$env:WINDIR\SysWOW64\WindowsPowerShell\v1.0\powershell.exe" -ExecutionPolicy RemoteSigned -STA -NoProfile -File .\validate-seal.ps1
if($LASTEXITCODE){throw 'Theme'}

& "$env:WINDIR\SysWOW64\WindowsPowerShell\v1.0\powershell.exe" -ExecutionPolicy RemoteSigned -STA -NoProfile -File .\validate-rail.ps1
if($LASTEXITCODE){throw 'Rail'}
& "$PSScriptRoot\manage.ps1" -Action Trial
& "$PSScriptRoot\theme-only.ps1" -Trial
& "$PSScriptRoot\collections-update.ps1" -Trial

$net="$env:windir\Microsoft.NET\Framework\v4.0.30319"
& "$net\csc.exe" /nologo /codepage:65001 /target:exe /platform:x86 /optimize+ "/r:$pn\Playnite.SDK.dll" "/r:$net\WPF\WindowsBase.dll" "/r:$net\WPF\PresentationFramework.dll" "/r:$net\WPF\PresentationCore.dll" /r:System.Xaml.dll /r:System.Windows.Forms.dll "/out:$PSScriptRoot\test\SteamArtTests.exe" LumaCollections.cs Social.cs SteamArt.cs SteamArtTests.cs
if($LASTEXITCODE){throw 'Arte'}
& "$PSScriptRoot\test\SteamArtTests.exe"
if($LASTEXITCODE){throw 'Prueba de arte'}
