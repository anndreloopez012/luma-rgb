# Pinned, unmodified upstream distribution. Only the temporary extraction feeds ISCC.
$ErrorActionPreference='Stop'
function Get-LumaPayload([string]$Url,[string]$Path,[string]$Hash) {
    if (!(Test-Path -LiteralPath $Path)) {
        & curl.exe --proto '=https' --proto-redir '=https' -fsSL --max-time 150 $Url -o $Path
        if ($LASTEXITCODE) { throw "No se pudo obtener $Path" }
    }
    if ((Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash -ne $Hash) { throw "Hash inesperado en $Path" }
}
Get-LumaPayload 'https://codeberg.org/OpenRGB/OpenRGB/releases/download/release_1.1/OpenRGB_1.1_Windows_64_8e16de2.zip' '.cache\rgb11.zip' '63291726C6FC84EB479EF2EE752E97E1187F6CE9C49FD27EEE40DED588A8172A'
Get-LumaPayload 'https://codeberg.org/OpenRGB/OpenRGB/archive/release_1.1.tar.gz' '.cache\rgb-source51.tar.gz' '8B919AD446DE7F0415E2271A1881F94CD4F14E384A3C59ACFCB3F540125F0107'
$stage=Join-Path (Resolve-Path build).Path ('engine-'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $stage | Out-Null
& tar.exe -xf .cache\rgb11.zip -C $stage
if ($LASTEXITCODE) { throw 'No se pudo extraer el motor' }
& tar.exe -xf .cache\rgb-source51.tar.gz -C $stage openrgb/LICENSE
if ($LASTEXITCODE) { throw 'Falta la licencia del motor' }
if ((Get-FileHash -LiteralPath "$stage\OpenRGB Windows 64-bit\OpenRGB.exe").Hash -ne 'E26AE71162795A8ABCFB90C05C1572A00BA06CA63B886ACA57392A0138963B1E') { throw 'Motor inesperado' }
$stage
