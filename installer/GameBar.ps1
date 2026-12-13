[CmdletBinding()]
param([switch]$Check,[switch]$Uninstall)
$ErrorActionPreference='Stop'
$reg='HKCU:\Software\LumaPC'
$root=$PSScriptRoot
$dev=Join-Path $root 'Widget'
$msix=Join-Path $root 'LumaWidget.msix'
$runtime=Join-Path $root 'Microsoft.NET.CoreRuntime.2.2.appx'
$name='Luma.RGB.Widget'
$version=[version]'6.4.0.0'
function Finish-Widget([int]$Code,[string]$Status){
    Write-Output $Status
    if(!$Check -and !$Uninstall){
        [IO.File]::WriteAllText((Join-Path $root 'estado.txt'),$Status,[Text.Encoding]::UTF8)
    }
    exit $Code
}
try{
    $current=@(Get-AppxPackage -Name $name)
    if($Uninstall){
        $registered=Get-ItemPropertyValue $reg 'WidgetOwner57' -ErrorAction SilentlyContinue
        foreach($p in $current){
            if($p.PackageFullName -eq $registered -and $p.IsDevelopmentMode -and $p.InstallLocation -eq $dev){
                Remove-AppxPackage -Package $p.PackageFullName -ErrorAction Stop
            }
        }
        exit 0
    }
    if([Environment]::OSVersion.Version.Build -lt 19041){Finish-Widget 10 'El widget requiere Windows 10 2004 o posterior.'}
    if(!(Get-AppxPackage Microsoft.XboxGamingOverlay|Where-Object Status -eq 'Ok')){Finish-Widget 11 'Instala Xbox Game Bar desde Microsoft Store y vuelve a ejecutar la integración.'}
    $signed=Test-Path -LiteralPath $msix
    if($signed){
        if((Get-AuthenticodeSignature -LiteralPath $msix).Status -ne 'Valid'){Finish-Widget 12 'Windows no reconoce la firma de este paquete.'}
    }else{
        $unlocked=Get-ItemPropertyValue 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\AppModelUnlock' AllowDevelopmentWithoutDevLicense -ErrorAction SilentlyContinue
        if($unlocked -ne 1){Finish-Widget 13 'Este equipo necesita la edición firmada del widget. El resto de Luma está disponible.'}
        if(!(Test-Path "$dev\entrypoint\LumaPanel.exe") -or !(Test-Path "$dev\AppxManifest.xml")){Finish-Widget 14 'El paquete local está incompleto.'}
        [xml]$manifest=Get-Content "$dev\AppxManifest.xml" -Raw
        if($manifest.Package.Identity.Name -ne $name -or [version]$manifest.Package.Identity.Version -ne $version){Finish-Widget 15 'Identidad del widget incorrecta.'}
    }
    if($current.Count -gt 1 -or ($current.Count -and ([version]$current[0].Version -gt $version -or ($current[0].IsDevelopmentMode -eq $signed)))){
        Finish-Widget 16 'Se conservó la edición existente de Luma RGB para evitar un conflicto de versiones.'
    }
    if(!(Get-AppxPackage Microsoft.VCLibs.140.00|Where-Object {$_.Architecture -eq 'X64' -and $_.Status -eq 'Ok'})){
        Finish-Widget 17 'Falta Microsoft.VCLibs.140.00 x64. Actualiza Game Bar y sus dependencias en Microsoft Store.'
    }
    $needRuntime=!(Get-AppxPackage Microsoft.NET.CoreRuntime.2.2|Where-Object {$_.Architecture -eq 'X64' -and $_.Status -eq 'Ok'})
    if($needRuntime){
        $signature=Get-AuthenticodeSignature -LiteralPath $runtime
        if($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Subject -notmatch 'CN=Microsoft Corporation,'){Finish-Widget 18 'La dependencia de Microsoft no se pudo verificar.'}
    }
    if($Check){Finish-Widget 0 'Comprobación correcta. No se ha instalado ningún paquete.'}
    if($needRuntime){Add-AppxPackage -Path $runtime}
    if($signed){
        Add-AppxPackage -Path $msix -ForceTargetApplicationShutdown
    }else{
        Add-AppxPackage -Register "$dev\AppxManifest.xml" -ForceTargetApplicationShutdown
    }
    $p=Get-AppxPackage -Name $name|Where-Object {[version]$_.Version -eq $version -and $_.Status -eq 'Ok'}|Select-Object -First 1
    if(!$p -or (!$signed -and $p.InstallLocation -ne $dev)){Finish-Widget 19 'No se pudo validar el registro de Luma RGB.'}
    if(!(Test-Path $reg)){New-Item -Path $reg|Out-Null}
    Set-ItemProperty $reg WidgetFamily57 $p.PackageFamilyName
    Set-ItemProperty $reg WidgetOwner57 $p.PackageFullName
    $uri='ms-gamebar://launch/activateMinimized/'+$p.PackageFamilyName+'_Panel_LumaRGB'
    Start-Process $uri -WindowStyle Hidden
    Finish-Widget 0 'Luma RGB está registrado. Abre Windows + G y selecciona Luma RGB en Widgets.'
}catch{
    if(!$Check -and !$Uninstall){[IO.File]::WriteAllText((Join-Path $root 'registro.log'),$_.Exception.Message)}
    Finish-Widget 20 'No se pudo configurar Game Bar. Consulta el diagnóstico en la carpeta GameBar de Luma.'
}
