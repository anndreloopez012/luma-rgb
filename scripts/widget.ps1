# Se invoca desde build.ps1 en la raíz. Solo produce archivos de desarrollo.
$ErrorActionPreference = 'Stop'
$cache = Join-Path $PWD '.cache'
New-Item -Type Directory -Force $cache | Out-Null
foreach ($item in (Get-Content scripts\packages.json -Raw | ConvertFrom-Json)) {
    $name = $item.id
    $version = $item.version
    $file = Join-Path $cache "$name.$version.zip"
    if (!(Test-Path $file)) {
        $url = "https://api.nuget.org/v3-flatcontainer/$name/$version/$name.$version.nupkg"
        & curl.exe -fsSL $url -o $file
        if ($LASTEXITCODE) { throw "No se pudo descargar $name" }
    }
    if ((Get-FileHash $file).Hash -ne $item.sha256) { throw "SHA-256 incorrecto en $file" }
    $dir = Join-Path $cache $item.alias
    New-Item -Type Directory -Force $dir | Out-Null
    & tar.exe -xf $file -C $dir
    if ($LASTEXITCODE) { throw "No se pudo extraer $name" }
}
$target = 'build\Widget'
New-Item -Type Directory -Force "$target\entrypoint" | Out-Null
$refs = Get-ChildItem '.cache\uwp\ref\uap10.0.15138\*.dll', '.cache\contracts\ref\netstandard2.0\*.winmd', '.cache\sdk\lib\uap10.0\*.winmd'
$refs | ForEach-Object { '/r:"' + $_.FullName + '"' } | Set-Content build\references.rsp -Encoding UTF8
& .\.cache\compiler\tasks\net472\csc.exe /nologo /nowarn:1701 /noconfig /nostdlib /optimize+ /target:winexe /platform:x64 /out:build\Widget\entrypoint\LumaPanel.exe '@build\references.rsp' src\Widget\LumaPanel.cs src\Widget\LightPanel.cs src\Widget\AudioPanel113.cs src\Widget\Prism67.cs src\Widget\Monitor145.cs src\Widget\Dashboard151.cs src\Widget\Preferences151.cs
if ($LASTEXITCODE) { throw 'Error al compilar el widget' }
Copy-Item '.cache\runtime\tools\AppLocal\uwpshim.exe' "$target\LumaPanel.exe" -Force
Copy-Item '.cache\libs\runtimes\win10-x64\lib\uap10.0.15138\*.dll','.cache\sdk\lib\uap10.0\*.winmd','.cache\sdk\private\*.winmd','.cache\sdk\runtimes\win10-x64\native\*.dll','.cache\sdk\runtimes\win10-x64\native\Microsoft.Gaming.XboxGameBar.pri','src\Widget\*.png','src\Widget\AppxManifest.xml' $target -Force
Copy-Item 'src\Widget\GameBar' $target -Recurse -Force
