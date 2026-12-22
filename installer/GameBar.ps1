[CmdletBinding()]
param([switch]$Check,[switch]$Uninstall)
$ErrorActionPreference='Stop'
$reg='HKCU:\Software\LumaPC'
$root=$PSScriptRoot
$dev=Join-Path $root 'Widget'
$msix=Join-Path $root 'LumaWidget.msix'
$runtime=Join-Path $root 'Microsoft.NET.CoreRuntime.2.2.appx'
$name='Luma.RGB.Widget'
$version=[version]'6.7.1.0'
function Test-Widget133Read([string]$file){
    $acl=Get-Acl -LiteralPath $file
    if(!$acl.AreAccessRulesProtected){return $true}
    $rx=[Security.AccessControl.FileSystemRights]::ReadAndExecute
    foreach($rule in $acl.GetAccessRules($true,$true,[Security.Principal.SecurityIdentifier])){
        if($rule.IdentityReference.Value -like 'S-1-15-*' -and $rule.AccessControlType -eq 'Allow' -and
           ($rule.FileSystemRights -band $rx) -eq $rx){return $true}
    }
    return $false
}
function Test-Widget133Started($Package,[datetime]$Since){
    $marker=Join-Path $env:LOCALAPPDATA ("Packages\"+$Package.PackageFamilyName+"\LocalState\widget.txt")
    $shim=Join-Path $Package.InstallLocation 'LumaPanel.exe'
    for($i=0;$i -lt 32;$i++){
        Start-Sleep -Milliseconds 250
        try{
            $info=Get-Item -LiteralPath $marker -ErrorAction Stop
            if($info.LastWriteTimeUtc -lt $Since -or $info.Length -gt 256 -or ($info.Attributes -band [IO.FileAttributes]::ReparsePoint)){continue}
            if(![IO.File]::ReadAllText($info.FullName).StartsWith('Game Bar conectada')){continue}
            if(Get-Process LumaPanel -ErrorAction SilentlyContinue|Where-Object {$_.Path -eq $shim -and !$_.HasExited}){return $true}
        }catch{}
    }
    return $false
}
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
    if(!$signed -and !(Test-Widget133Read "$dev\entrypoint\LumaPanel.exe")){
        Finish-Widget 22 'Luma RGB no puede leer su ejecutable. Repara el widget desde el instalador sin borrar tus datos.'
    }
    if($Check){Finish-Widget 0 'Archivos y dependencias comprobados. La activación se verifica al instalar.'}
    if($needRuntime){Add-AppxPackage -Path $runtime}
    if($signed){
        Add-AppxPackage -Path $msix -ForceTargetApplicationShutdown
    }elseif($current.Count -and [version]$current[0].Version -eq $version){
        # A same-version development package cannot be registered twice.
        # Only accept the working local registration in the intended directory.
        if($current[0].InstallLocation -ine $dev -or $current[0].Status -ne 'Ok' -or
           $current[0].PackageFullName -cne (Get-ItemPropertyValue $reg 'WidgetOwner57' -ErrorAction SilentlyContinue)){
            Finish-Widget 16 'Ya hay un registro de Game Bar que requiere revisión.'
        }
    }else{
        Add-AppxPackage -Register "$dev\AppxManifest.xml" -ForceTargetApplicationShutdown
    }
    $p=Get-AppxPackage -Name $name|Where-Object {[version]$_.Version -eq $version -and $_.Status -eq 'Ok'}|Select-Object -First 1
    if(!$p -or (!$signed -and $p.InstallLocation -ne $dev)){Finish-Widget 19 'No se pudo validar el registro de Luma RGB.'}
    if(!(Test-Path $reg)){New-Item -Path $reg|Out-Null}
    Set-ItemProperty $reg WidgetFamily57 $p.PackageFamilyName
    Set-ItemProperty $reg WidgetOwner57 $p.PackageFullName
    $uri='ms-gamebar://launch/activateMinimized/'+$p.PackageFamilyName+'_Panel_LumaRGB'
    $since=[datetime]::UtcNow
    Start-Process $uri -WindowStyle Hidden
    if(!(Test-Widget133Started $p $since)){
        Finish-Widget 23 'Luma RGB quedó registrado. No se confirmó la apertura. Comprueba Widgets en Game Bar.'
    }
    Finish-Widget 0 'Luma RGB está registrado. Abre Windows + G y selecciona Luma RGB en Widgets.'
}catch{
    if(!$Check -and !$Uninstall){[IO.File]::WriteAllText((Join-Path $root 'registro.log'),$_.Exception.Message)}
    Finish-Widget 20 'No se pudo configurar Game Bar. Consulta el diagnóstico en la carpeta GameBar de Luma.'
}
