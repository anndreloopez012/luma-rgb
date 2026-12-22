$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$pn="$env:LOCALAPPDATA\Playnite"
$net="$env:windir\Microsoft.NET\Framework\v4.0.30319"
$plug="$PSScriptRoot\bundle\LumaCollections_cdb8dca7-f890-4950-bcaf-89f29bf52d39"
[void](New-Item -ItemType Directory "$PSScriptRoot\test" -Force)
Copy-Item "$pn\Playnite.SDK.dll","$plug\LumaCollections.dll","$pn\Newtonsoft.Json.dll","$pn\System.Net.Http.dll" "$PSScriptRoot\test" -Force
& "$net\csc.exe" /nologo /codepage:65001 /platform:x86 /optimize+ "/r:$PSScriptRoot\test\LumaCollections.dll" "/r:$PSScriptRoot\test\Playnite.SDK.dll" "/r:$net\WPF\WindowsBase.dll" "/r:$net\WPF\PresentationFramework.dll" "/out:$PSScriptRoot\test\Fixtures.exe" fixtures.cs
if($LASTEXITCODE){throw 'Compile'}
& "$PSScriptRoot\test\Fixtures.exe"
if($LASTEXITCODE){throw 'Fixture'}
& "$env:WINDIR\SysWOW64\WindowsPowerShell\v1.0\powershell.exe" -ExecutionPolicy RemoteSigned -STA -NoProfile -File .\validate-seal.ps1
if($LASTEXITCODE){throw 'Theme'}
& "$env:WINDIR\SysWOW64\WindowsPowerShell\v1.0\powershell.exe" -ExecutionPolicy RemoteSigned -STA -NoProfile -File .\validate-launch-animation.ps1
if($LASTEXITCODE){throw 'Launch'}

& "$env:WINDIR\SysWOW64\WindowsPowerShell\v1.0\powershell.exe" -ExecutionPolicy RemoteSigned -STA -NoProfile -File .\validate-rail.ps1
if($LASTEXITCODE){throw 'Rail'}
& "$env:WINDIR\SysWOW64\WindowsPowerShell\v1.0\powershell.exe" -ExecutionPolicy RemoteSigned -STA -NoProfile -File .\validate-empty.ps1
if($LASTEXITCODE){throw 'Empty collection'}
& "$PSScriptRoot\manage.ps1" -Action Trial
& "$PSScriptRoot\theme-only.ps1" -Trial
& "$PSScriptRoot\collections-update.ps1" -Trial

. "$PSScriptRoot\compile.ps1"
Copy-Item "$pn\SDL2.dll","$pn\SDL3.dll","$pn\CefSharp.dll","$pn\CefSharp.Core.dll","$pn\CefSharp.Wpf.dll" "$PSScriptRoot\test" -Force
foreach($name in "SalonTests","GalleryTests","Orbit120Tests","Players120Tests","Smart145Tests","Resume145Tests","Trailers120Tests","ManbaGenericTests","LookTests","SteamArtTests","SteamProgressTests","AchievementsTests","StoreDataTests","DealsTests","DetailsTests","CenterTests","MusicTests","InstallPointerTests","Library70Tests","Console90Tests","Modules110Tests"){
    Build-LumaModule -Output "$PSScriptRoot\test\$name.exe" -Fixture "$name.cs"
    Copy-Item -LiteralPath "$pn\Playnite.FullscreenApp.exe.config" -Destination "$PSScriptRoot\test\$name.exe.config" -Force
    & "$PSScriptRoot\test\$name.exe"
    if($LASTEXITCODE){throw "Prueba fallida $name"}
}
