#requires -Version 7.2
<#
.SYNOPSIS
Valida o migra en una sola operación la biblioteca, el arranque y la entrada
de streaming de la cuenta actual. Usa Check antes de Apply y ejecuta la
operación sin elevar, después de cerrar los programas de uso diario.
.DESCRIPTION
Expected procede del manifiesto de compilación verificado. Recover revierte
una transición incompleta. Restore vuelve al acceso anterior y conserva los
perfiles posteriores en una carpeta separada. Ningún paso retira aplicaciones
de terceros, cambia permisos de dispositivos o reinicia el servidor.
#>
[CmdletBinding()]
param(
    [ValidateSet('Check','Apply','Restore','Recover')][string]$Action='Check',
    [string]$Payload,
    [System.Collections.IDictionary]$Expected,
    [string]$PosterCache,
    [switch]$LibraryDetails,
    [switch]$ClientAwards,
    [string]$Backup189,
    [ValidatePattern('\A[0-9a-f]{64}\z')][string]$BackupSHA256,
    [ValidatePattern('\A[0-9a-f]{64}\z')][string]$OfflineProbe182,
    [ValidatePattern('\A[a-f0-9]{32}\z')][string]$Trial
)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
if($Action -in 'Check','Apply'){
    if(!$Expected -or !$Payload -or ![IO.Path]::IsPathFullyQualified($Payload)){throw 'Faltan la carpeta o las huellas de la actualización.'}
}
if(!$Trial -and [Security.Principal.WindowsPrincipal]::new([Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){
    throw 'Abre PowerShell sin elevar con la cuenta que utiliza Luma.'
}
& "$PSScriptRoot\Upgrade181.ps1" @PSBoundParameters -WithStream
