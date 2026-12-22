# Run from the project root after scripts/widget.ps1. Does not register a package.
$ErrorActionPreference='Stop'
$refs=Get-ChildItem ".cache\contracts\ref\netstandard2.0\*.winmd","$env:windir\Microsoft.NET\Framework64\v4.0.30319\System.Runtime*.dll","$env:windir\Microsoft.NET\assembly\GAC_MSIL\System.Runtime.WindowsRuntime\*\*.dll","$env:windir\Microsoft.NET\assembly\GAC_MSIL\System.Runtime.WindowsRuntime.UI.Xaml\*\*.dll"
$refs|ForEach-Object {'/r:"'+$_.FullName+'"'}|Set-Content build\island.rsp -Encoding utf8
& .\.cache\compiler\tasks\net472\csc.exe /nologo /platform:x64 /win32manifest:tests\widget\qaWidget.manifest /out:build\qaWidget.exe '@build\island.rsp' tests\widget\qaWidget.cs src\Widget\LightPanel.cs src\Widget\AudioPanel113.cs src\Widget\Prism67.cs src\Widget\Monitor145.cs src\Widget\Dashboard151.cs src\Widget\Preferences151.cs
if($LASTEXITCODE){throw "compile"}
& .\build\qaWidget.exe
if($LASTEXITCODE){throw 'Widget review failed'}
