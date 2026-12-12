[CmdletBinding()]
param([switch]$Widget, [switch]$Test)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
Push-Location $root
try {
    $out = Join-Path $root 'build'
    New-Item -ItemType Directory -Force $out | Out-Null
    & "$PSScriptRoot\desktop.ps1"
    $wpf = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF"
    $refs = @("/r:$wpf\WindowsBase.dll", "/r:$wpf\PresentationCore.dll", "/r:$wpf\PresentationFramework.dll", "/r:System.Xaml.dll")
    foreach ($lib in 'SharpDX','SharpDX.DXGI','SharpDX.Direct3D11','NAudio') { $refs += "/r:build\$lib.dll" }
    $csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    & $csc /nologo /optimize+ /target:winexe /win32icon:src\Desktop\Luma.ico /out:build\Luma.exe @refs src\Desktop\*.cs
    if ($LASTEXITCODE) { throw 'Error al compilar el panel' }
    if ($Test) {
        & $csc /nologo /main:Checks /out:build\Checks.exe @refs src\Desktop\*.cs tests\Checks.cs
        if ($LASTEXITCODE) { throw 'Error al compilar pruebas' }
        & .\build\Checks.exe
        if ($LASTEXITCODE) { throw 'Fallaron las pruebas' }
    }
    if ($Widget) { & "$PSScriptRoot\widget.ps1" }
} finally {
    Pop-Location
}
