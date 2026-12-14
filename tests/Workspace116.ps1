#requires -Version 5.1
# Interactive Windows session, run after scripts/build.ps1 -Test.
# Sample outputs stay in a new temporary directory, outside the distribution.
[CmdletBinding()]param()
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
$qa=Join-Path ([IO.Path]::GetTempPath()) ('Luma-Workspace-'+[guid]::NewGuid().ToString('N'))
[void](New-Item -ItemType Directory -Path "$qa\Modules","$qa\Sample","$qa\Roaming" -Force)
Copy-Item -Path "$repo\build\Checks.exe","$repo\build\*.dll","$repo\docs\Guia-Luma.txt" -Destination $qa
foreach($pattern in 'Route116.ps1','*110*.ps1','Emu*.ps1','Emu*.json','Emu*.xaml'){
    Copy-Item -Path "$repo\installer\$pattern" -Destination "$qa\Modules" -Force
}
[IO.File]::WriteAllText("$qa\sample-116",'sample')
$start=New-Object Diagnostics.ProcessStartInfo
$start.FileName="$qa\Checks.exe"
$start.WorkingDirectory=$qa
$start.Arguments='--review-workspace'
$start.UseShellExecute=$false
$start.CreateNoWindow=$true
$start.RedirectStandardOutput=$true
$start.RedirectStandardError=$true
$start.EnvironmentVariables['LOCALAPPDATA']="$qa\Sample"
$start.EnvironmentVariables['APPDATA']="$qa\Roaming"
$p=[Diagnostics.Process]::Start($start)
try{
    $log=$p.StandardOutput.ReadToEndAsync()
    $why=$p.StandardError.ReadToEndAsync()
    if(!$p.WaitForExit(60000)){
        if($p.MainModule.FileName -eq $start.FileName){$p.Kill()}
        throw 'Timeout al abrir las pantallas de prueba.'
    }
    $log.Result
    if($p.ExitCode -or $log.Result -notmatch 'PASS workspace'){throw $why.Result}
}finally{$p.Dispose()}
