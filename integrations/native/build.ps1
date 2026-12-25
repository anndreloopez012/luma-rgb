#requires -Version 5.1
[CmdletBinding()]
param([switch]$LocalGames,[switch]$Validate,[switch]$Integrated,[string]$Reference,[switch]$HubLoop)
$ErrorActionPreference='Stop'
if($HubLoop){
    if($LocalGames -or $Validate -or $PSBoundParameters.ContainsKey('Reference')){throw 'Use -HubLoop without game probes, validation or a visual reference'}
    $Integrated=$true
}
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
Push-Location -LiteralPath $repo
try {
    $out=if($HubLoop){Join-Path $repo 'build\hub-loop'}else{Join-Path $repo 'build\classic'}
    if(!(Test-Path -LiteralPath $out)){[void][IO.Directory]::CreateDirectory($out)}
    if((Get-Item -LiteralPath $out).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected output path'}
    $framework=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $csc=Join-Path $framework 'csc.exe'
    $refs=@('/r:System.Xaml.dll','/r:System.Management.dll','/r:System.ServiceProcess.dll','/r:System.Security.dll','/r:System.Web.Extensions.dll',"/r:$env:WINDIR\Microsoft.NET\assembly\GAC_MSIL\System.Management.Automation\v4.0_3.0.0.0__31bf3856ad364e35\System.Management.Automation.dll")
    foreach($n in 'PresentationCore','PresentationFramework','WindowsBase','WindowsFormsIntegration','UIAutomationProvider','UIAutomationTypes'){$refs+="/r:$framework\WPF\$n.dll"}
    foreach($n in 'SharpDX','SharpDX.DXGI','SharpDX.Direct3D11','NAudio','QRCoder'){
        $lib=Get-Item -LiteralPath "build\$n.dll" -ErrorAction SilentlyContinue
        if(!$lib){throw "Missing $n. Prepare the desktop build dependencies with scripts\build.ps1 first."}
        Copy-Item -LiteralPath $lib.FullName -Destination $out -Force
        $refs+="/r:$out\$n.dll"
    }
    & "$PSScriptRoot\webview.ps1" -Output $out
    $refs+="/r:$out\Microsoft.Web.WebView2.Wpf.dll"
    $refs+="/r:$out\Microsoft.Web.WebView2.Core.dll"
    node integrations/native/home.cjs $out
    if($LASTEXITCODE){throw 'home.cjs'}
    node integrations/native/dock.cjs "$out\ClassicDock.xaml"
    if($LASTEXITCODE){throw 'dock.cjs'}
    node integrations/native/rail.cjs "$out\ClassicRail.xaml"
    if($LASTEXITCODE){throw 'rail.cjs'}
    node integrations/native/sky.cjs "$out\ClassicSky.xaml" "$out\ClassicLegacy.cs"
    if($LASTEXITCODE){throw 'sky.cjs'}
    node integrations/native/store.cjs "$out\ClassicStoreData.cs"
    if($LASTEXITCODE){throw 'store.cjs'}
    $assets=@('/resource:integrations\playnite\Cosmos.png,Luma.Cosmos.png')
    foreach($n in 'ClassicRail','ClassicHome','ClassicSky','ClassicDock'){$assets+="/resource:$out\$n.xaml,$n.xaml"}
    $exe=Join-Path $out 'Luma.Native.exe'
    $files=@('src\Desktop\*.cs','src\Controller\GameExit155.cs','integrations\native\*.cs','integrations\playnite\DeepSpace155.cs','integrations\playnite\Accretion151.cs',"$out\ClassicBoot.cs","$out\ClassicPrompts.cs","$out\ClassicLegacy.cs","$out\ClassicStoreData.cs")
    $extra=@()
    if($LocalGames){$extra+=@('/define:LUMA_OWNED_LAB','tests\native\OwnedLab.cs','tests\native\CoopLab.cs')}
    & $csc /nologo /target:exe /platform:x64 /optimize+ /define:LUMA_PARITY /main:ClassicHost /win32manifest:src\Desktop\Luma.manifest /win32icon:src\Desktop\Luma.ico "/out:$exe" @refs @assets @extra @files
    if($LASTEXITCODE){throw 'Native host compilation'}
    if($Integrated){
        $web=Get-ChildItem src\Hub -File | ForEach-Object { "/resource:$($_.FullName),Hub.$($_.Name)" }
        $web+=@('/resource:installer\OpenRGB120.txt,OpenRGB120.sha256','/resource:build\package\dist\jsQR.js,Hub.jsQR.js','/resource:build\package\LICENSE,Hub.jsQR-license.txt')
        $desktop=Join-Path $out 'Luma.exe'
        & $csc /nologo /target:winexe /platform:x64 /optimize+ /define:LUMA_PARITY /main:Luz /win32manifest:src\Desktop\Luma.manifest /win32icon:src\Desktop\Luma.ico "/out:$desktop" @web @refs @assets @files
        if($LASTEXITCODE){throw 'Integrated desktop compilation'}
        if($HubLoop){
            $loop=Join-Path $out 'HubLoop175.exe'
            & $csc /nologo /target:exe /platform:x64 /optimize+ /define:LUMA_PARITY /define:LUMA_HUB_LOOP /main:HubLoop175 /win32manifest:src\Desktop\Luma.manifest "/out:$loop" @web @refs @assets @files tests\native\HubLoop175.cs
            if($LASTEXITCODE){throw 'Loopback host compilation'}
        }
        $bridge=Join-Path $out 'ManbaConsola.exe'
        & $csc /nologo /platform:x64 /target:winexe /codepage:65001 /optimize+ /define:LUMA_PARITY /r:System.Web.Extensions.dll "/r:$framework\WPF\WindowsBase.dll" "/r:$framework\WPF\UIAutomationClient.dll" "/r:$framework\WPF\UIAutomationTypes.dll" "/out:$bridge" 'src\Controller\*.cs'
        if($LASTEXITCODE){throw 'Controller bridge compilation'}
        # Verify only the manifest. Do not run a second tray or open devices.
        & $exe --check-integrated
        if($LASTEXITCODE){throw 'Integrated desktop manifest'}
    }
    if($Validate){
        & $exe --check
        if($LASTEXITCODE){throw 'Controller and rendering checks'}
        & $exe --check-window
        if($LASTEXITCODE){throw 'WPF window integration'}
    }
    if($Reference){
        & $exe --compare (Resolve-Path -LiteralPath $Reference).Path
        if($LASTEXITCODE){throw 'Reference validation'}
        foreach($name in 'original.png','revisar.html'){
            $dest=Join-Path $out $name
            if((Test-Path -LiteralPath $dest) -and ((Get-Item -LiteralPath $dest).Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Invalid proof path'}
        }
        $original=(Resolve-Path -LiteralPath $Reference).Path
        if($original -ne (Join-Path $out 'original.png')){Copy-Item -LiteralPath $original -Destination "$out\original.png" -Force}
        Copy-Item -LiteralPath "$PSScriptRoot\review.html" -Destination "$out\revisar.html" -Force
    }
    Write-Host "Build only · $exe"
}finally{Pop-Location}
