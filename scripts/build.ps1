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
    $refs = @("/r:$env:WINDIR\Microsoft.NET\assembly\GAC_MSIL\System.Management.Automation\v4.0_3.0.0.0__31bf3856ad364e35\System.Management.Automation.dll","/r:$wpf\WindowsFormsIntegration.dll","/r:$wpf\WindowsBase.dll", "/r:$wpf\PresentationCore.dll", "/r:$wpf\PresentationFramework.dll", "/r:System.Xaml.dll","/r:System.Management.dll","/r:System.ServiceProcess.dll","/r:System.Security.dll","/r:System.Web.Extensions.dll")
    foreach ($lib in 'SharpDX','SharpDX.DXGI','SharpDX.Direct3D11','NAudio','QRCoder') { $refs += "/r:build\$lib.dll" }
    $csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    $web = Get-ChildItem src\Hub -File | ForEach-Object { "/resource:$($_.FullName),Hub.$($_.Name)" }
    $web += '/resource:installer\OpenRGB120.txt,OpenRGB120.sha256'
    # Local QR decoding for browsers without BarcodeDetector. Apache 2.0.
    $qr = Join-Path $root '.cache\jsqr-1.4.0.tgz'
    if (!(Test-Path $qr)) {
        & curl.exe -fsSL https://registry.npmjs.org/jsqr/-/jsqr-1.4.0.tgz -o $qr
        if ($LASTEXITCODE) { throw 'No se pudo obtener jsQR' }
    }
    if ((Get-FileHash $qr).Hash -ne 'B5299B37917A1FE7A8CAB9DD5CC6B8ACCF82663ADD80ABE5BF7761A921CC6602') { throw 'Revisa jsQR' }
    & tar.exe -xf $qr -C build package/dist/jsQR.js package/LICENSE
    if ($LASTEXITCODE) { throw 'Error al extraer jsQR' }
    $web += @('/resource:build\package\dist\jsQR.js,Hub.jsQR.js','/resource:build\package\LICENSE,Hub.jsQR-license.txt')
    & $csc /nologo /optimize+ @web /target:winexe /win32manifest:src\Desktop\Luma.manifest /win32icon:src\Desktop\Luma.ico /out:build\Luma.exe @refs src\Desktop\*.cs src\Controller\GameExit155.cs
    if ($LASTEXITCODE) { throw 'Error al compilar el panel' }
    & $csc /nologo /optimize+ /target:winexe /define:WORKER /out:build\LumaUpdate.exe src\Desktop\UpdateWorker100.cs
    if($LASTEXITCODE){throw "Error al compilar el actualizador"}
    if ($Test) {
        & $csc /nologo @web /main:Checks /win32manifest:src\Desktop\Luma.manifest /out:build\Checks.exe @refs src\Desktop\*.cs src\Controller\GameExit155.cs tests\*.cs
        if ($LASTEXITCODE) { throw 'Error al compilar pruebas' }
        & .\build\Checks.exe
        if ($LASTEXITCODE) { throw 'Fallaron las pruebas' }
    }
    if ($Widget) { & "$PSScriptRoot\widget.ps1" }
} finally {
    Pop-Location
}
