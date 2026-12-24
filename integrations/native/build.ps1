#requires -Version 5.1
[CmdletBinding()]
param([switch]$Validate,[string]$Reference)
$ErrorActionPreference='Stop'
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
Push-Location -LiteralPath $repo
try {
    $out=Join-Path $repo 'build\classic'
    if(!(Test-Path -LiteralPath $out)){[void][IO.Directory]::CreateDirectory($out)}
    if((Get-Item -LiteralPath $out).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected output path'}
    $framework=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $csc=Join-Path $framework 'csc.exe'
    $refs=@('/r:System.Xaml.dll','/r:System.Management.dll','/r:System.ServiceProcess.dll','/r:System.Security.dll','/r:System.Web.Extensions.dll',"/r:$env:WINDIR\Microsoft.NET\assembly\GAC_MSIL\System.Management.Automation\v4.0_3.0.0.0__31bf3856ad364e35\System.Management.Automation.dll")
    foreach($n in 'PresentationCore','PresentationFramework','WindowsBase','WindowsFormsIntegration'){$refs+="/r:$framework\WPF\$n.dll"}
    foreach($n in 'SharpDX','SharpDX.DXGI','SharpDX.Direct3D11','NAudio','QRCoder'){
        $lib=Get-Item -LiteralPath "build\$n.dll" -ErrorAction SilentlyContinue
        if(!$lib){throw "Missing $n. Prepare the desktop build dependencies with scripts\build.ps1 first."}
        Copy-Item -LiteralPath $lib.FullName -Destination $out -Force
        $refs+="/r:$out\$n.dll"
    }
    node integrations/native/home.cjs $out
    if($LASTEXITCODE){throw 'home.cjs'}
    node integrations/native/rail.cjs "$out\ClassicRail.xaml"
    if($LASTEXITCODE){throw 'rail.cjs'}
    node integrations/native/sky.cjs "$out\ClassicSky.xaml" "$out\ClassicLegacy.cs"
    if($LASTEXITCODE){throw 'sky.cjs'}
    node integrations/native/store.cjs "$out\ClassicStoreData.cs"
    if($LASTEXITCODE){throw 'store.cjs'}
    $assets=@('/resource:integrations\playnite\Cosmos.png,Luma.Cosmos.png')
    foreach($n in 'ClassicRail','ClassicHome','ClassicSky'){$assets+="/resource:$out\$n.xaml,$n.xaml"}
    $exe=Join-Path $out 'Luma.Native.exe'
    $files=@('src\Desktop\*.cs','src\Controller\GameExit155.cs','integrations\native\*.cs','integrations\playnite\DeepSpace155.cs','integrations\playnite\Accretion151.cs',"$out\ClassicPrompts.cs","$out\ClassicLegacy.cs","$out\ClassicStoreData.cs")
    & $csc /nologo /target:exe /platform:x64 /optimize+ /define:LUMA_PARITY /main:ClassicHost /win32manifest:src\Desktop\Luma.manifest /win32icon:src\Desktop\Luma.ico "/out:$exe" @refs @assets @files
    if($LASTEXITCODE){throw 'Native host compilation'}
    if($Validate){
        & $exe --check
        if($LASTEXITCODE){throw 'Controller and rendering checks'}
    }
    if($Reference){
        & $exe --compare (Resolve-Path -LiteralPath $Reference).Path
        if($LASTEXITCODE){throw 'Reference validation'}
    }
    Write-Host "Build only · $exe"
}finally{Pop-Location}
