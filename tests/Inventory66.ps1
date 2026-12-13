# Isolated desktop assembly. Runs only synthetic event and inventory cases.
# No device registration, WMI query, registry write or OpenRGB connection.
$ErrorActionPreference='Stop'
$base=Split-Path $PSScriptRoot -Parent
$folder=Join-Path $env:TEMP ('Luma-Inventory66-'+[Guid]::NewGuid().ToString('N'))
$wpf="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF"
$refs=@("/r:$wpf\WindowsFormsIntegration.dll","/r:$wpf\WindowsBase.dll","/r:$wpf\PresentationCore.dll","/r:$wpf\PresentationFramework.dll","/r:System.Xaml.dll","/r:System.Management.dll","/r:System.Security.dll","/r:System.Web.Extensions.dll")
foreach($lib in 'SharpDX','SharpDX.DXGI','SharpDX.Direct3D11','NAudio','QRCoder'){
    if(!(Test-Path -LiteralPath "$base\build\$lib.dll")){throw 'Run scripts/desktop.ps1 first.'}
    $refs+="/r:$base\build\$lib.dll"
}
[void](New-Item -ItemType Directory -Path $folder)
$binary=Join-Path $folder 'InventoryCheck66.exe'
try {
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /target:exe /main:InventoryCheck66 "/out:$binary" @refs "$base\src\Desktop\*.cs" "$base\tests\Inventory66Tests.cs"
    if($LASTEXITCODE){throw 'Inventory tests could not compile'}
    & $binary
    if($LASTEXITCODE){throw 'Inventory tests failed'}
} finally {
    if(Test-Path -LiteralPath $binary){Remove-Item -LiteralPath $binary}
    Remove-Item -LiteralPath $folder
}
