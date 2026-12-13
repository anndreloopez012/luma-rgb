# Dependencias de escritorio fijadas y verificadas antes de extraerlas.
$cache = Join-Path $PWD '.cache'
New-Item -ItemType Directory -Force $cache | Out-Null
foreach ($item in (Get-Content scripts\desktop-packages.json -Raw | ConvertFrom-Json)) {
    $id, $version = $item.id, $item.version
    $package = Join-Path $cache "$id.$version.zip"
    if (!(Test-Path $package)) {
        & curl.exe -fsSL "https://api.nuget.org/v3-flatcontainer/$id/$version/$id.$version.nupkg" -o $package
        if ($LASTEXITCODE) { throw "Descarga fallida de $id" }
    }
    if ((Get-FileHash $package).Hash -ne $item.sha256) { throw "Paquete alterado o incompleto $id" }
    $framework = if ($id -eq 'naudio') { 'net35' } elseif ($id -eq 'qrcoder') { 'net40' } else { 'net45' }
    & tar.exe -xf $package -C build --strip-components 2 "lib/$framework/*.dll"
    if ($LASTEXITCODE) { throw "No se pudo extraer $id" }
}
