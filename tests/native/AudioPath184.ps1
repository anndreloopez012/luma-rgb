#requires -Version 7.2
# Without -PlayProbe this exercises only the mathematical signal envelope.
# Real mode mirrors the main mix briefly to the selected output. Keep the
# computer quiet. No microphone, file recording, volume or role changes.
[CmdletBinding()]
param([switch]$PlayProbe,[string]$Secondary)
$ErrorActionPreference='Stop'
if($PlayProbe.IsPresent -ne (![string]::IsNullOrWhiteSpace($Secondary))){throw 'Use both -PlayProbe and -Secondary, or neither.'}
$root=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$build=Get-Item -LiteralPath "$root\build"
if($build.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected build path'}
$run=Join-Path $build.FullName ('speakers-'+[guid]::NewGuid().ToString('N'))
[void](New-Item -ItemType Directory -Path $run)
[IO.File]::Copy("$root\build\NAudio.dll","$run\NAudio.dll")
$src="$root\src\Desktop"
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /codepage:65001 "/out:$run\probe.exe" "/r:$run\NAudio.dll" "$src\AudioProbe184.cs" "$src\MirrorAudio113.cs" "$src\Dsp115.cs" "$PSScriptRoot\AudioPath184.cs"
if($LASTEXITCODE){throw 'Probe compilation failed'}
if($PlayProbe){& "$run\probe.exe" --play-probe $Secondary}else{& "$run\probe.exe"}
if($LASTEXITCODE){throw 'Speaker test incomplete.'}
