# Build cache and per-user integration. All URLs, digests and target paths are fixed.
[CmdletBinding()]
param([Parameter(Mandatory)][ValidateSet('Prepare','HidHide','ViGEmBus','Legendary','OpenRGB','CheckRGB','RepairRGB')][string]$Component)
$ErrorActionPreference='Stop'
$hidName='HidHide_1.5.230_x64.exe'
$hidHash='F4BBBCB82E6258641B887C74BC81C4C5F66E4AA811808DFC304347687B7605F6'
$busHash='89220A7865076B342892F98865F3499FB7C4CFD673159E89D352C360FD014C6A'
$hidUrl="https://github.com/nefarius/HidHide/releases/download/v1.5.230.0/$hidName"
$epicHash='6BE77857DC0A6DD33EA7442CE8B5291944EC6DA53757F81CA95B57CE794BAF5B'
$epicUrl='https://github.com/legendary-gl/legendary/releases/download/0.21.1/legendary_windows_x64.exe'
$rgbHash='63291726C6FC84EB479EF2EE752E97E1187F6CE9C49FD27EEE40DED588A8172A'
. (Join-Path $PSScriptRoot 'Rgb120.ps1')

function Test-LumaPackage([string]$File,[string]$Hash){
    if((Get-FileHash -LiteralPath $File -Algorithm SHA256).Hash -ne $Hash){throw 'SHA-256 inesperado'}
    if($Hash -eq $hidHash -or $Hash -eq $busHash){
        $signature=Get-AuthenticodeSignature -LiteralPath $File
        if($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Thumbprint -ne '1F431092EC96A80B41AB5317F53AC02EA6F9B89B'){
            throw 'Firma de Nefarius no válida'
        }
    }
}
function Get-LumaPackage([string]$File,[string]$Url,[string]$Hash){
    if(!(Test-Path -LiteralPath $File)){
        $dir=[IO.Path]::GetDirectoryName($File)
        [void][IO.Directory]::CreateDirectory($dir)
        $part=Join-Path $dir ([Guid]::NewGuid().ToString('N')+[IO.Path]::GetExtension($File))
        try{
            & "$env:SystemRoot\System32\curl.exe" -q -fsSL --proto '=https' --proto-redir '=https' --max-time 100 -o $part $Url
            if($LASTEXITCODE){throw 'Descarga incompleta'}
            Test-LumaPackage $part $Hash
            [IO.File]::Move($part,$File)
        } finally {
            if(Test-Path -LiteralPath $part){Remove-Item -LiteralPath $part}
        }
    }
    Test-LumaPackage $File $Hash
}
if($Component -eq 'Prepare'){
    Get-LumaPackage (Join-Path (Split-Path $PSScriptRoot -Parent) ".cache\$hidName") $hidUrl $hidHash
    return
}
try{
    $principal=[Security.Principal.WindowsPrincipal]::new([Security.Principal.WindowsIdentity]::GetCurrent())
    if($principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){exit 14}
    if($Component -in 'OpenRGB','CheckRGB','RepairRGB'){
        $app=(Get-Location).Path
        if(!(Test-Path -LiteralPath "$app\Luma.exe" -PathType Leaf)){throw 'Falta la aplicación'}
        if($Component -eq 'CheckRGB'){exit (Get-LumaRgbState120 (Join-Path $app 'Rgb51'))}
        $archive=Join-Path $PSScriptRoot 'OpenRGB-1.1.zip'
        exit (Install-LumaRgb120 $app $archive $rgbHash ($Component -eq 'RepairRGB'))
    }
    if($Component -eq 'Legendary'){
        $file=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'LumaConsole\Tools\Legendary\legendary-0.21.1.exe'
        Get-LumaPackage $file $epicUrl $epicHash
        exit 10
    }
    # Kernel drivers are not enumerated consistently by Get-Service on Windows.
    if(Test-Path -LiteralPath "HKLM:\SYSTEM\CurrentControlSet\Services\$Component"){exit 10}
    $bus=$Component -eq 'ViGEmBus'
    $file=if($bus){Join-Path $PSScriptRoot 'ViGEmBus_1.22.0_x64_x86_arm64.exe'}else{Join-Path $PSScriptRoot $hidName}
    $lock=[IO.File]::Open($file,[IO.FileMode]::Open,[IO.FileAccess]::Read,[IO.FileShare]::Read)
    try{
        if($bus){
            Test-LumaPackage $file $busHash
            # Preserve the official wizard and Windows' own consent prompt.
            $process=Start-Process -FilePath $file -ArgumentList '/norestart','REBOOT=ReallySuppress' -WorkingDirectory $PSScriptRoot -Verb Open -WindowStyle Normal -Wait -PassThru
        }else{
            Test-LumaPackage $file $hidHash
            $process=Start-Process -FilePath $file -ArgumentList '/exenoui','/qn','/norestart','REBOOT=ReallySuppress' -WorkingDirectory $PSScriptRoot -Verb RunAs -Wait -PassThru
        }
        switch($process.ExitCode){
            0 {exit 10}
            3010 {exit 11}
            1602 {exit 12}
            default {exit 15}
        }
    } finally {$lock.Dispose()}
}catch{
    if($_.Exception.NativeErrorCode -eq 1223 -or $_.Exception.InnerException.NativeErrorCode -eq 1223){exit 12}
    exit 13
}
