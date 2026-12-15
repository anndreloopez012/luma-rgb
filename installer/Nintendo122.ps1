#requires -Version 5.1
# No implicit installation, profile changes, service restarts or security changes.
# The optional USB wizard is interactive and requires separate consent in Setup.
[CmdletBinding()]
param([switch]$Install,[switch]$AllowUsbSetup)
$ErrorActionPreference='Stop'

$script:PackagesNintendo122=@{
    VIIPER=@{
        Url='https://github.com/Alia5/VIIPER/releases/download/v0.10.0/viiper-windows-amd64.exe'
        Hash='E9E534DE9884F1DB265970AD7AE9ACBC972FB7974BAC7D011DDD428DA8FF75BE'
        Signer='9EB37F34B5FF775AC5E2348492025BE9C6F0D8E2'
    }
    USBip=@{
        Url='https://github.com/vadimgrn/usbip-win2/releases/download/v.0.9.8.1/USBip-0.9.8.1-x64.exe'
        Hash='38CAD6D4432B52D5BB9409D9AD03B72FDFFC4ADA4CD3A48FBECA1A2752A8518A'
        Signer='9AC56B6C76141395D74FFF6652818376E80B9C95'
    }
}

function Test-NintendoMachine122 {
    if(![Environment]::Is64BitProcess -or ![Environment]::UserInteractive){return $false}
    $principal=[Security.Principal.WindowsPrincipal]::new([Security.Principal.WindowsIdentity]::GetCurrent())
    if($principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){return $false}
    $os=Get-CimInstance Win32_OperatingSystem -Property BuildNumber -OperationTimeoutSec 10
    $cpu=Get-CimInstance Win32_Processor -Property Architecture -OperationTimeoutSec 10|Select-Object -First 1
    # Win32_Processor Architecture 9 is native x64. An emulated x64 shell on ARM is insufficient.
    return ($cpu.Architecture -eq 9 -and [int]$os.BuildNumber -ge 18362)
}

function Test-NintendoIntegrity122 {
    # Read the active kernel signing policy. A failed query cannot authorize Setup.
    if(!('Luma.CodeIntegrity122' -as [type])){
        Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
namespace Luma {
    public static class CodeIntegrity122 {
        [StructLayout(LayoutKind.Sequential)]
        private struct Integrity { public uint Length, Options; }
        [DllImport("ntdll.dll")]
        private static extern int NtQuerySystemInformation(int kind, ref Integrity data, uint length, out uint used);
        public static bool Enforced() {
            var data=new Integrity {Length=8};
            uint used;
            if(NtQuerySystemInformation(103,ref data,8,out used)!=0 || used!=8) return false;
            // Kernel enforcement on, test signing and kernel debugging off.
            return (data.Options & 0x83)==1;
        }
    }
}
'@
    }
    return [Luma.CodeIntegrity122]::Enforced()
}

function Get-NintendoPath122 {
    return [IO.Path]::Combine([Environment]::GetFolderPath('LocalApplicationData'),'LumaPC','Tools','VIIPER')
}

function Test-NintendoEntry122([string]$Path,[bool]$Folder){
    try{$attr=[IO.File]::GetAttributes($Path)}
    catch [IO.FileNotFoundException],[IO.DirectoryNotFoundException]{return $false}
    if(($attr -band [IO.FileAttributes]::ReparsePoint) -or [bool]($attr -band [IO.FileAttributes]::Directory) -ne $Folder){
        throw 'Unexpected path.'
    }
    return $true
}

function Test-NintendoPackage122([string]$Path,[string]$Kind){
    $pin=$script:PackagesNintendo122[$Kind]
    if(!$pin -or !(Test-NintendoEntry122 $Path $false)){return $false}
    if((Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash -ne $pin.Hash){return $false}
    $sig=Get-AuthenticodeSignature -LiteralPath $Path
    return ($sig.Status -eq 'Valid' -and $sig.SignerCertificate.Thumbprint -eq $pin.Signer)
}

function Test-NintendoDriver122($Driver){
    if($Driver.Name -notin 'usbip2_ude','usbip2_filter' -or $Driver.ServiceType -ne 'Kernel Driver'){return $false}
    $base=[Environment]::SystemDirectory.TrimEnd('\')+'\'
    $path=[string]$Driver.PathName
    if(!$path.StartsWith($base,[StringComparison]::OrdinalIgnoreCase)){return $false}
    $name=[regex]::Escape($Driver.Name)
    $pattern='\A(?:drivers|DriverStore\\FileRepository\\'+$name+'\.inf_amd64_[a-f0-9]+)\\'+$name+'\.sys\z'
    if($path.Substring($base.Length) -notmatch $pattern -or !(Test-NintendoEntry122 $path $false)){return $false}
    $sig=Get-AuthenticodeSignature -LiteralPath $path
    return ($sig.Status -eq 'Valid' -and $sig.SignerCertificate.Subject -match '\ACN=Microsoft Windows Hardware Compatibility Publisher, O=Microsoft Corporation,')
}

function Get-NintendoDrivers122 {
    $drivers=@(Get-CimInstance Win32_SystemDriver -Filter "Name='usbip2_ude' OR Name='usbip2_filter'" -OperationTimeoutSec 10)
    if(!$drivers.Count){
        foreach($name in 'usbip2_ude','usbip2_filter'){
            if(Test-Path -LiteralPath "HKLM:\SYSTEM\CurrentControlSet\Services\$name"){return 'Partial'}
        }
        return 'Missing'
    }
    if($drivers.Count -ne 2 -or $drivers.Name -notcontains 'usbip2_ude' -or $drivers.Name -notcontains 'usbip2_filter'){return 'Partial'}
    $state='Ready'
    foreach($driver in $drivers){
        if(!(Test-NintendoDriver122 $driver)){return 'Partial'}
        if($driver.State -ne 'Running' -or !$driver.Started){$state='Stopped'}
    }
    return $state
}

function Receive-Nintendo122([string]$Path,[string]$Kind){
    $url=$script:PackagesNintendo122[$Kind].Url
    if(!$url -or [IO.File]::Exists($Path)){throw 'Invalid staging request.'}
    $curl=Join-Path ([Environment]::SystemDirectory) 'curl.exe'
    & $curl -q -fsSL --proto '=https' --proto-redir '=https' --retry 1 --connect-timeout 20 --max-time 300 --max-filesize 33554432 -o $Path $url
    if($LASTEXITCODE -ne 0 -or !(Test-NintendoPackage122 $Path $Kind)){throw 'Package verification failed.'}
}

function Start-NintendoUsb122([string]$File){
    $setup=Start-Process -FilePath $File -ArgumentList '/NORESTART','/RESTARTEXITCODE=3010' -WorkingDirectory ([IO.Path]::GetDirectoryName($File)) -Verb Open -WindowStyle Normal -Wait -PassThru
    return $setup.ExitCode
}

function Invoke-Nintendo122([switch]$Install,[switch]$AllowUsbSetup){
    if(!$Install){return 15}
    try{
        if(!(Test-NintendoMachine122)){return 14}
        $drivers=Get-NintendoDrivers122
        if($drivers -notin 'Ready','Missing'){return 16}
        if($drivers -eq 'Missing'){
            if(!$AllowUsbSetup){return 15}
            if(!(Test-NintendoIntegrity122)){return 14}
        }
    }catch{return 14}
    try{
        $dir=Get-NintendoPath122
        $parent=[IO.DirectoryInfo]::new($dir)
        while($parent){[void](Test-NintendoEntry122 $parent.FullName $true);$parent=$parent.Parent}
        $viiper=Join-Path $dir 'viiper.exe'
        $exists=Test-NintendoEntry122 $viiper $false
        if($exists -and !(Test-NintendoPackage122 $viiper 'VIIPER')){return 16}
        if($exists -and $drivers -eq 'Ready'){return 0}
    }catch{return 16}
    $stage=Join-Path $dir ('setup-'+[guid]::NewGuid().ToString('N'))
    $server=Join-Path $stage 'viiper.exe'
    $usb=Join-Path $stage 'USBip-0.9.8.1-x64.exe'
    $code=0
    try{
        [void][IO.Directory]::CreateDirectory($stage)
        if(!$exists){Receive-Nintendo122 $server 'VIIPER'}
        if($drivers -eq 'Missing'){
            Receive-Nintendo122 $usb 'USBip'
            $lock=[IO.File]::Open($usb,'Open','Read','Read')
            try{
                if(!(Test-NintendoPackage122 $usb 'USBip')){return 13}
                if(!$AllowUsbSetup -or (Get-NintendoDrivers122) -ne 'Missing'){return 16}
                if(!(Test-NintendoIntegrity122)){return 14}
                try{$result=Start-NintendoUsb122 $usb}
                catch{
                    if($_.Exception.NativeErrorCode -eq 1223 -or $_.Exception.InnerException.NativeErrorCode -eq 1223){return 12}
                    return 17
                }
            }finally{$lock.Dispose()}
            if($result -in 2,5,1223,1602){return 12}
            if($result -notin 0,3010){return 17}
            try{$after=Get-NintendoDrivers122}catch{return 17}
            if($result -eq 3010 -and $after -in 'Ready','Stopped'){$code=11}
            elseif($after -ne 'Ready'){return 17}
        }
        if(!$exists){
            if(!(Test-NintendoPackage122 $server 'VIIPER')){return 13}
            [IO.File]::Move($server,$viiper)
        }
        if(!(Test-NintendoPackage122 $viiper 'VIIPER')){return 13}
        return $code
    }catch{return 13}
    finally{
        # Only the two files from this attempt, never a recursive removal.
        try{
            if(Test-NintendoEntry122 $stage $true){
                foreach($file in $server,$usb){if(Test-NintendoEntry122 $file $false){[IO.File]::Delete($file)}}
                [IO.Directory]::Delete($stage,$false)
            }
        }catch{Write-Verbose 'Could not remove temporary installation files.'}
    }
}

if($MyInvocation.InvocationName -ne '.'){exit (Invoke-Nintendo122 -Install:$Install -AllowUsbSetup:$AllowUsbSetup)}
