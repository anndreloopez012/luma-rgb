#requires -Version 5.1
[CmdletBinding()]
param(
    [ValidateSet('Install','Configure','Refresh','Artwork','Launch')][string]$Action='Configure',
    [string]$Selection='',
    [string]$Id=''
)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'Emu110Core.ps1')
try{
    switch($Action){
        'Install'{Install-EmuSelection $Selection}
        'Refresh'{Update-EmuIndex}
        'Artwork'{Update-EmuPictures111}
        'Configure'{. (Join-Path $PSScriptRoot 'Emu110Panel.ps1');Show-EmuPanel}
        'Launch'{
            $game=Get-EmuGame $Id
            Start-EmuSession (Get-EmuProfile $game.console) $game.file
        }
    }
}catch{
    $message=if($_.Exception -is [System.Management.Automation.RuntimeException] -and $_.Exception.Message -notmatch '[A-Za-z]:\\'){ $_.Exception.Message }else{'No se pudo completar la operación. Revisa la unidad, los archivos y los permisos.'}
    if($Action -in 'Launch','Configure'){
        Add-Type -AssemblyName System.Windows.Forms
        [void][Windows.Forms.MessageBox]::Show($message,'Luma · Emuladores')
    }
    throw $message
}
