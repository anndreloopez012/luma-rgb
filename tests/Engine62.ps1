# Process-local SDL emulation only. No user settings or virtual Windows bus.
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
$folder=Join-Path $env:TEMP ('Luma-Engine62-' + [guid]::NewGuid().ToString('N'))
[void](New-Item -ItemType Directory -Path $folder)
$lib="$repo\build\Controller\SDL3.dll"
if (!(Test-Path -LiteralPath $lib) -or
    (Get-FileHash -LiteralPath $lib).Hash -ne '6CFFCF8ABEA2D0368AC7685E1E9BDF02A4F8D02BC33F623801F5898DE70C9AA1') {
    throw 'Run scripts/controller.ps1 first to prepare SDL 3.4.22'
}
Copy-Item -LiteralPath $lib -Destination $folder
$csc="$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /platform:x64 /target:exe /define:ENGINE_FIXTURES /main:EngineCheck62 /codepage:65001 /optimize+ /r:System.Web.Extensions.dll "/r:$env:windir\Microsoft.NET\Framework64\v4.0.30319\WPF\WindowsBase.dll" "/r:$env:windir\Microsoft.NET\Framework64\v4.0.30319\WPF\UIAutomationClient.dll" "/r:$env:windir\Microsoft.NET\Framework64\v4.0.30319\WPF\UIAutomationTypes.dll" "/out:$folder\EngineCheck62.exe" "$repo\src\Controller\*.cs" "$repo\tests\Engine62\Engine62Checks.cs" "$repo\tests\Engine62\Feedback81.cs"
if ($LASTEXITCODE){ throw 'Engine checks could not compile' }
& "$folder\EngineCheck62.exe"
if ($LASTEXITCODE){ throw 'Engine checks failed' }
Remove-Item -LiteralPath "$folder\EngineCheck62.exe","$folder\SDL3.dll"
Remove-Item -LiteralPath $folder
