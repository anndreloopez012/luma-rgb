#requires -Version 5.1
[CmdletBinding()]param([string]$Screens)
$ErrorActionPreference='Stop'
$root125=Split-Path $PSScriptRoot -Parent
$sandbox125=Join-Path ([IO.Path]::GetTempPath()) ('Storage125-'+[guid]::NewGuid().ToString('N'))
$sample=[guid]::NewGuid().ToString('D')
$env125=$env:LUMA_SAMPLE125
$screens125=$env:LUMA_REVIEW125
Push-Location $root125
try{
    if(!(Test-Path 'build\QRCoder.dll')){throw 'Run scripts/build.ps1 first'}
    [void][IO.Directory]::CreateDirectory("$sandbox125\Modules")
    [void][IO.Directory]::CreateDirectory("$sandbox125\Local\game")
    [IO.File]::WriteAllText("$sandbox125\Local\game\save.dat",'save fixture')
    Copy-Item -LiteralPath 'installer\Saves110.ps1','installer\SaveVolume110.ps1' -Destination "$sandbox125\Modules"
    . "$sandbox125\Modules\Saves110.ps1" -Action Support
    $config="$sandbox125\Modules\saves.json"
    Set-LumaSaveRoot110 $config "$sandbox125\vault"
    $data=[IO.File]::ReadAllText($config)|ConvertFrom-Json
    $data.games=@(@{id=$sample;key=(Get-GameKey110 'Epic' 'demo' 'local');dir="$sandbox125\Local\game";last='';session=''})
    Save-LumaJson110 $config $data
    $net="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
    $refs=@("/r:$env:WINDIR\Microsoft.NET\assembly\GAC_MSIL\System.Management.Automation\v4.0_3.0.0.0__31bf3856ad364e35\System.Management.Automation.dll")
    $refs+='WindowsFormsIntegration','WindowsBase','PresentationCore','PresentationFramework'|ForEach-Object {"/r:$net\WPF\$_.dll"}
    $refs+='System.Xaml','System.Management','System.ServiceProcess','System.Security','System.Web.Extensions'|ForEach-Object {"/r:$_.dll"}
    foreach($dll in 'SharpDX','SharpDX.DXGI','SharpDX.Direct3D11','NAudio','QRCoder'){
        Copy-Item -LiteralPath "build\$dll.dll" -Destination $sandbox125
        $refs+="/r:$sandbox125\$dll.dll"
    }
    & "$net\csc.exe" /nologo /codepage:65001 /target:exe /main:StorageTest125 "/out:$sandbox125\StorageTest125.exe" @refs src\Desktop\*.cs src\Controller\GameExit155.cs tests\Storage125.cs
    if($LASTEXITCODE){throw 'Storage fixture did not compile'}
    $env:LUMA_SAMPLE125=$sample
    $env:LUMA_REVIEW125=$Screens
    & "$sandbox125\StorageTest125.exe"
    if($LASTEXITCODE){throw 'Storage fixture did not pass'}
}finally{
    Pop-Location
    $env:LUMA_SAMPLE125=$env125
    $env:LUMA_REVIEW125=$screens125
    $path=[IO.Path]::GetFullPath($sandbox125)
    if([IO.Path]::GetDirectoryName($path) -eq [IO.Path]::GetTempPath().TrimEnd('\') -and [IO.Path]::GetFileName($path) -match '^Storage125-[0-9a-f]{32}$' -and [IO.Directory]::Exists($path)){
        [IO.Directory]::Delete($path,$true)
    }
}
