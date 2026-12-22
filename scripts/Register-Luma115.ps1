#requires -Version 5.1
<#
.SYNOPSIS
Verifica la entrada existente de Luma en Aplicaciones instaladas.
Sin -Apply muestra una vista previa. Para las compilaciones de prueba
sin certificado se exige -AllowUnsignedTrial. No crea una instalación.
#>
[CmdletBinding(SupportsShouldProcess=$true)]
param([switch]$Apply,[switch]$AllowUnsignedTrial)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
$installer=[IO.File]::ReadAllText((Join-Path $repo 'installer\Luma.iss'))
$label=[regex]::Match($installer,'(?m)^AppVersion=([1-9][0-9]?\.[0-9](?:\.[1-9][0-9]{0,3})?)\r?$').Groups[1].Value
if(!$label){throw 'No se pudo identificar la versión del instalador.'}
$shouldWrite=$Apply -and $PSCmdlet.ShouldProcess("Luma Hub $label · HKCU","Sincronizar la versión")
if($WhatIfPreference){return}
$digests=@{}
$pin=$null
foreach($name in 'Luma.exe','LumaUpdate.exe'){
    if($AllowUnsignedTrial){
        $check=& "$PSScriptRoot\Sign-Luma80.ps1" -Core $name -CheckInputs
        $digests[$name]=$check.InputSha256
    }else{
        $path=Join-Path $repo ('build\signed\'+$name)
        $item=Get-Item -LiteralPath $path -Force
        if($item.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'No se permiten enlaces como binarios de referencia.'}
        $digest=(Get-FileHash -Algorithm SHA256 -LiteralPath $path).Hash
        $sig=Get-AuthenticodeSignature -LiteralPath $path
        if($sig.Status -ne 'Valid' -or $sig.SignatureType -ne 'Authenticode' -or !$sig.TimeStamperCertificate -or
           $sig.SignerCertificate.Subject -eq $sig.SignerCertificate.Issuer -or
           (Get-FileHash -Algorithm SHA256 -LiteralPath $path).Hash -ne $digest){throw 'Binario firmado no válido.'}
        $cert=[Convert]::ToBase64String($sig.SignerCertificate.RawData)
        if($pin -and $cert -cne $pin){throw 'El panel y el actualizador tienen editores distintos.'}
        $pin=$cert
        $digests[$name]=$digest
    }
}
$src=[IO.File]::ReadAllText((Join-Path $repo 'src\Desktop\UpdateWorker100.cs'))
$part=[regex]::Match($src,'(?s)#region Registration115\s+(.*?)#endregion')
if(!$part.Success){throw 'No se encontró el comprobador del registro.'}
if(!('LumaSetup115.Registration' -as [type])){Add-Type -TypeDefinition $part.Groups[1].Value}

[LumaSetup115.Registration]::Sync($label,$digests['Luma.exe'],$digests['LumaUpdate.exe'],$shouldWrite,$true)
