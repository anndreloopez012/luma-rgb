# Opt-in integration test. Does not start the controller bridge, install SDL or switch desktops.
param([switch]$CompileOnly)
$ErrorActionPreference='Stop'
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$folder=Join-Path $repo ('build\home-test-'+[guid]::NewGuid().ToString('N'))
[void](New-Item -ItemType Directory -Path $folder)
$net="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$src=Join-Path $repo 'src\Controller'

# Compile only this private copy. Refuse to run if the production stop path changes.
$hold=[IO.File]::ReadAllText("$src\HomeHold150.cs")
$end='\bTerminateProcess\(\s*handle\s*,\s*1\s*\)'
if([regex]::Matches($hold,$end).Count -ne 1 -or [regex]::Matches($hold,'\bTerminateProcess\s*\(').Count -ne 2){
    throw 'Review the test-only child process guard before testing a new close path.'
}
$hold=[regex]::Replace($hold,$end,'(PermitFixture150(handle) && $0)')
$hold=$hold.Replace('GetForegroundWindow()','FixtureFocus150()')
[IO.File]::WriteAllText("$folder\HomeHold150.cs",$hold)
$other=Get-ChildItem -LiteralPath $src -File -Filter '*.cs' | Where-Object Name -ne 'HomeHold150.cs' | Select-Object -ExpandProperty FullName
& "$net\csc.exe" /nologo /platform:x64 /target:exe /main:OrbitFixture /codepage:65001 /optimize+ /r:System.Web.Extensions.dll "/r:$net\WPF\WindowsBase.dll" "/r:$net\WPF\UIAutomationClient.dll" "/r:$net\WPF\UIAutomationTypes.dll" "/out:$folder\OrbitFixture.exe" @other "$folder\HomeHold150.cs" "$PSScriptRoot\HomeDesktop150.cs"
if($LASTEXITCODE){throw 'Home fixture build'}
if($CompileOnly){Write-Output $folder;return}
& "$folder\OrbitFixture.exe"
if($LASTEXITCODE){throw 'Home fixture failed'}
Write-Output "Preview $folder\home-card.png"
