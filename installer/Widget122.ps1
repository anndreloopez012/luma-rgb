#requires -Version 5.1
# Optional developer widget. This script never changes Windows security settings.
[CmdletBinding()]
param([switch]$Uninstall)
$ErrorActionPreference='Stop'

# These pins match scripts/packages.json. Keep the compiler and reference assemblies out of the installer.
function Get-Widget122Packages {
    @(
        @{Alias='sdk';Id='microsoft.gaming.xboxgamebar';Version='7.3.2511061';Sha256='05A86D90EB647B12D49C83F6D115D1957F30AF99178641D656E49FABAEF12011'}
        @{Alias='runtime';Id='runtime.win10-x64.microsoft.net.uwpcoreruntimesdk';Version='2.2.14';Sha256='7630FA4EAE54E969930CD2C3FDFD63BD21754034D6B44598A900A1409A465C90'}
        @{Alias='libs';Id='runtime.win10-x64.microsoft.netcore.universalwindowsplatform';Version='6.2.15';Sha256='3508569B98D34558FAF50EF3B2C6485FCB0172FA5E9323E79BE0351FB35A7744'}
    )
}
function Assert-Widget122Plain([string]$Path){
    $item=Get-Item -LiteralPath $Path -Force
    if($item.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Ruta enlazada.'}
}
function Get-Widget122Files([string]$Root){
    # Reject links before descending. Never traverse unknown directories during cleanup.
    Assert-Widget122Plain $Root
    foreach($item in Get-ChildItem -LiteralPath $Root -Force){
        if($item.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Enlace inesperado.'}
        if($item.PSIsContainer){
            if($item.Name -notin 'Widget','GameBar','entrypoint','Licencias'){throw 'Carpeta desconocida.'}
            Get-Widget122Files $item.FullName
        }else{$item}
    }
}
function Get-Widget122Plan([string]$Alias,$Archive){
    $plan=@{}
    switch($Alias){
        'sdk' {
            $plan['lib/uap10.0/Microsoft.Gaming.XboxGameBar.winmd']='Widget\Microsoft.Gaming.XboxGameBar.winmd'
            $plan['private/Microsoft.Gaming.XboxGameBar.Private.winmd']='Widget\Microsoft.Gaming.XboxGameBar.Private.winmd'
            $plan['runtimes/win10-x64/native/Microsoft.Gaming.XboxGameBar.dll']='Widget\Microsoft.Gaming.XboxGameBar.dll'
            $plan['runtimes/win10-x64/native/Microsoft.Gaming.XboxGameBar.pri']='Widget\Microsoft.Gaming.XboxGameBar.pri'
            $plan['license.txt']='Licencias\GameBar-SDK.txt'
        }
        'runtime' {
            $plan['tools/AppLocal/uwpshim.exe']='Widget\LumaPanel.exe'
            $plan['tools/Appx/Microsoft.NET.CoreRuntime.2.2.appx']='Microsoft.NET.CoreRuntime.2.2.appx'
            $plan['LICENSE.TXT']='Licencias\Widget-Runtime.txt'
            $plan['THIRD-PARTY-NOTICES.TXT']='Licencias\Widget-Runtime-ThirdParty.txt'
        }
        'libs' {
            foreach($entry in $Archive.Entries){
                if($entry.FullName -cmatch '\Aruntimes/win10-x64/lib/uap10\.0\.15138/([A-Za-z0-9][A-Za-z0-9_.-]*\.dll)\z'){
                    $plan.Add($entry.FullName,'Widget\'+$Matches[1])
                }
            }
            if($plan.Count -ne 167){throw 'Bibliotecas UWP incompletas.'}
            $plan['LICENSE.TXT']='Licencias\Widget-Libs.txt'
            $plan['THIRD-PARTY-NOTICES.TXT']='Licencias\Widget-Libs-ThirdParty.txt'
        }
        default {throw 'Paquete no compatible.'}
    }
    $plan
}
function Expand-Widget122Package($Pin,[string]$File,[string]$Stage){
    Add-Type -AssemblyName System.IO.Compression,System.IO.Compression.FileSystem
    Assert-Widget122Plain $File
    $stream=[IO.File]::Open($File,'Open','Read','Read')
    try{
        if((Get-FileHash -InputStream $stream -Algorithm SHA256).Hash -cne $Pin.Sha256){throw 'SHA-256 de NuGet incorrecto.'}
        $stream.Position=0
        $archive=[IO.Compression.ZipArchive]::new($stream,[IO.Compression.ZipArchiveMode]::Read,$true)
        try{
            $plan=Get-Widget122Plan $Pin.Alias $archive
            foreach($name in $plan.Keys){
                $entry=$archive.GetEntry($name)
                if(!$entry -or $entry.Length -le 0){throw 'Componente de Microsoft ausente.'}
                [IO.Compression.ZipFileExtensions]::ExtractToFile($entry,(Join-Path $Stage $plan[$name]),$false)
            }
        }finally{$archive.Dispose()}
    }finally{$stream.Dispose()}
}
function Save-Widget122Package($Pin,[string]$Path){
    $id=$Pin.Id
    $version=$Pin.Version
    $url="https://api.nuget.org/v3-flatcontainer/$id/$version/$id.$version.nupkg"
    & "$env:SystemRoot\System32\curl.exe" -q -fsSL --proto '=https' --proto-redir '=https' --connect-timeout 12 --retry 1 --max-time 120 --max-filesize 24000000 -o $Path $url
    if($LASTEXITCODE){throw 'No se completó la descarga.'}
}
# Reviewed UTF-8/LF development manifests, pinned independently of the user's
# receipt. The larger panel requires an AppX version change in the same family.
function Get-Widget151ManifestHash([switch]$Previous){
    if($Previous){return '86D41B115E1326310148C8A6118DF3F800FE3C2A9D7322990518D45A89A505FF'}
    return 'F458390EE1A3EB81E1BC0D9C8EFD60CE9636021A3AEB3E178BB51526D000C423'
}
function New-Widget122Runtime([string]$Original,[string]$Stage){
    Assert-Widget122Plain $Original
    foreach($dir in 'Widget','Widget\GameBar','Widget\entrypoint','Licencias'){
        [void][IO.Directory]::CreateDirectory((Join-Path $Stage $dir))
        if($dir -ne 'Licencias'){Assert-Widget122Plain (Join-Path $Original $dir)}
    }
    foreach($name in 'GameBar.ps1','Widget\AppxManifest.xml','Widget\Logo.png','Widget\Small.png','Widget\Splash.png','Widget\Store.png','Widget\GameBar\icon.png','Widget\entrypoint\LumaPanel.exe'){
        $inputPath=Join-Path $Original $name
        Assert-Widget122Plain $inputPath
        [IO.File]::Copy($inputPath,(Join-Path $Stage $name),$false)
    }
    $xmlPath=Join-Path $Stage 'Widget\AppxManifest.xml'
    if((Get-FileHash -LiteralPath $xmlPath).Hash -cne (Get-Widget151ManifestHash)){throw 'Manifiesto sin verificar.'}
    [xml]$manifest=[IO.File]::ReadAllText($xmlPath)
    $identity=$manifest.Package.Identity
    if($identity.Name -cne 'Luma.RGB.Widget' -or $identity.Version -ne '6.7.1.0' -or $identity.Publisher -cne 'CN=LumaLocal' -or $identity.ProcessorArchitecture -ne 'x64' -or $manifest.Package.Applications.Application.Executable -cne 'LumaPanel.exe'){throw 'Manifiesto no compatible.'}
    foreach($pin in Get-Widget122Packages){
        $package=Join-Path $Stage ($pin.Alias+'.nupkg')
        try{
            Save-Widget122Package $pin $package
            Expand-Widget122Package $pin $package $Stage
        }finally{if([IO.File]::Exists($package)){[IO.File]::Delete($package)}}
    }
    $entries=foreach($f in Get-Widget122Files $Stage){
        (Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256).Hash+'  '+$f.FullName.Substring($Stage.Length+1)
    }
    if($entries.Count -ne 186){throw 'Carga del widget incompleta.'}
    [IO.File]::WriteAllLines((Join-Path $Stage 'owned122.txt'),[string[]]$entries)
}

function Remove-Widget122Runtime([string]$Base,[string]$Folder){
    Assert-Widget122Plain $Base
    if([IO.Path]::GetDirectoryName($Folder) -ine [IO.Path]::GetFullPath($Base) -or
       [IO.Path]::GetFileName($Folder) -cnotmatch '\A(Runtime|stage-[a-f0-9]{32})\z'){throw 'Carpeta ajena al widget.'}
    if(![IO.Directory]::Exists($Folder)){return}
    $files=@(Get-Widget122Files $Folder)
    if([IO.Path]::GetFileName($Folder) -ceq 'Runtime'){
        # Compare local paths to a receipt. Never turn a receipt entry into a path to remove.
        $receipt=Join-Path $Folder 'owned122.txt'
        $owned=[IO.File]::ReadAllLines($receipt)
        if($owned.Count -ne 186){throw 'Inventario incompleto.'}
        foreach($file in $files){
            $relative=$file.FullName.Substring($Folder.Length+1)
            if($relative -in 'owned122.txt','estado.txt','registro.log'){continue}
            $line=(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash+'  '+$relative
            if($line -cnotin $owned){throw 'Se conservó una carpeta modificada.'}
        }
    }
    foreach($file in $files){Remove-Item -LiteralPath $file.FullName -Force}
    foreach($dir in 'Widget\entrypoint','Widget\GameBar','Widget','Licencias','.'){
        $path=Join-Path $Folder $dir
        if([IO.Directory]::Exists($path)){[IO.Directory]::Delete([IO.Path]::GetFullPath($path),$false)}
    }
}
function Get-Widget122State([object[]]$Packages){
    if(!$Packages.Count){return 1}
    if($Packages.Count -eq 1 -and $Packages[0].Status -eq 'Ok'){return 0}
    return 16
}
function Get-Widget122Requirements {
    if([Environment]::OSVersion.Version.Build -lt 19041 -or ![Environment]::Is64BitProcess){return 10}
    if((Get-ItemPropertyValue -LiteralPath 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\AppModelUnlock' -Name AllowDevelopmentWithoutDevLicense -ErrorAction SilentlyContinue) -ne 1){return 13}
    if(!(Get-AppxPackage Microsoft.XboxGamingOverlay | Where-Object Status -eq 'Ok')){return 11}
    if(!(Get-AppxPackage Microsoft.VCLibs.140.00|Where-Object {$_.Architecture -eq 'X64' -and $_.Status -eq 'Ok'})){return 17}
    return 0
}
function Get-Widget129Owner {
    Get-ItemPropertyValue -LiteralPath 'HKCU:\Software\LumaPC' -Name WidgetOwner57 -ErrorAction SilentlyContinue
}
function Test-Widget133Detached([string]$Path){
    $acl=Get-Acl -LiteralPath $Path
    if(!$acl.AreAccessRulesProtected){return $false}
    foreach($rule in $acl.GetAccessRules($true,$true,[Security.Principal.SecurityIdentifier])){
        if($rule.AccessControlType -eq 'Deny' -or $rule.IdentityReference.Value -like 'S-1-15-*'){return $false}
    }
    $parent=Get-Acl -LiteralPath ([IO.Path]::GetDirectoryName($Path))
    $rx=[Security.AccessControl.FileSystemRights]::ReadAndExecute
    foreach($rule in $parent.GetAccessRules($true,$true,[Security.Principal.SecurityIdentifier])){
        if($rule.AccessControlType -eq 'Allow' -and $rule.IdentityReference.Value -like 'S-1-15-*' -and
           ($rule.FileSystemRights -band $rx) -eq $rx){return $true}
    }
    return $false
}
function Set-Widget151Owner([string]$Before,[string]$After){
    if((Get-Widget129Owner) -cne $Before){throw 'Cambió el propietario del widget.'}
    Set-ItemProperty -LiteralPath 'HKCU:\Software\LumaPC' -Name WidgetOwner57 -Value $After -ErrorAction Stop
}
function Test-Widget151Registration($Package,[switch]$Recover,[switch]$Upgraded){
    $next=$Package.PackageFullName.Replace('_6.7.0.0_','_6.7.1.0_')
    $owner=Get-Widget129Owner
    if($owner -cne $Package.PackageFullName -and !($Recover -and $owner -ceq $next)){return $false}
    $now=@(Get-AppxPackage Luma.RGB.Widget -ErrorAction Stop)
    if($Recover -and !$now.Count){return $true}
    $newVersion=$Upgraded -or ($Recover -and $now.Count -eq 1 -and $now[0].PackageFullName -ceq $next)
    $expected=if($newVersion){$next}else{$Package.PackageFullName}
    $version=if($newVersion){'6.7.1.0'}else{"$($Package.Version)"}
    return $now.Count -eq 1 -and $now[0].IsDevelopmentMode -and
        $now[0].PackageFullName -ceq $expected -and $now[0].Name -ceq 'Luma.RGB.Widget' -and
        $now[0].PackageFamilyName -ceq $Package.PackageFamilyName -and "$($now[0].Version)" -ceq $version -and
        $now[0].InstallLocation -ieq $Package.InstallLocation -and
        ($Recover -or $now[0].Status -eq 'Ok')
}
function Register-Widget151Manifest($Package,[string]$Path,[switch]$Recover){
    $approved=Get-Widget151ManifestHash -Previous:$Recover
    $next=$Package.PackageFullName.Replace('_6.7.0.0_','_6.7.1.0_')
    Assert-Widget122Plain $Path
    if(!(Test-Widget151Registration $Package -Recover:$Recover) -or
       (Get-FileHash -LiteralPath $Path).Hash -cne $approved){throw 'Cambió el registro del widget.'}
    if($Recover){
        if((Get-Widget129Owner) -ceq $next){Set-Widget151Owner $next $Package.PackageFullName}
        # A rejected upgrade normally leaves the original registration intact.
        if(!(Test-Widget151Registration $Package)){
            Add-AppxPackage -Register -Path $Path -ForceTargetApplicationShutdown -ForceUpdateFromAnyVersion -ErrorAction Stop | Out-Null
        }
        $fullName=$Package.PackageFullName
    }else{
        Add-AppxPackage -Register -Path $Path -ForceTargetApplicationShutdown -ErrorAction Stop | Out-Null
        $fullName=$next
    }
    if(!(Test-Widget151Registration $Package -Upgraded:(!$Recover))){throw 'No se confirmó el registro del widget.'}
    [xml]$registered=Get-AppxPackageManifest -Package $fullName -ErrorAction Stop
    [xml]$expected=[IO.File]::ReadAllText($Path)
    if($registered.Package.Identity.Version -cne $expected.Package.Identity.Version){throw 'Versión de panel inesperada.'}
    $xpath='//*[local-name()="GameBarWidget"]/*[local-name()="Window"]/*[local-name()="Size"]'
    $size=$registered.SelectSingleNode($xpath)
    $wanted=$expected.SelectSingleNode($xpath)
    foreach($dimension in 'Height','Width','MinHeight','MinWidth','MaxHeight','MaxWidth'){
        if(!$size -or !$wanted.$dimension -or $size.$dimension -cne $wanted.$dimension){
            throw 'Windows no confirmó el tamaño del panel.'
        }
    }
    if(!$Recover){
        Set-Widget151Owner $Package.PackageFullName $next
        if((Get-Widget129Owner) -cne $next){throw 'No se confirmó el propietario del panel.'}
    }
}
function Update-Widget129Runtime([string]$Base,$Package){
    # The web installer owns only its registered development package. Never
    # move, unregister, or replace an MSIX, manual setup, or a modified copy.
    $runtime=Join-Path $Base 'Runtime'
    $original=Join-Path $Base 'Original'
    $receipt=Join-Path $runtime 'owned122.txt'
    $entry='Widget\entrypoint\LumaPanel.exe'
    $xml='Widget\AppxManifest.xml'
    $manifest=Join-Path $runtime $xml
    $incoming=Join-Path $original $xml
    $helper=Join-Path $runtime 'GameBar.ps1'
    $newHelper=Join-Path $original 'GameBar.ps1'
    if(!$Package.IsDevelopmentMode -or $Package.Name -cne 'Luma.RGB.Widget' -or
        $Package.InstallLocation -ine (Join-Path $runtime 'Widget') -or
        "$($Package.Version)" -cnotin '6.7.0.0','6.7.1.0' -or
        $Package.PackageFullName -cnotmatch '\ALuma\.RGB\.Widget_6\.7\.[01]\.0_x64__[a-z0-9]{13}\z' -or
        $Package.PackageFullName.Replace(('_'+$Package.Version+'_x64__'),'_') -cne $Package.PackageFamilyName -or
        (Get-Widget129Owner) -cne $Package.PackageFullName -or ![IO.File]::Exists($receipt)){return 0}
    $stage=Join-Path $Base ('refresh-'+[guid]::NewGuid().ToString('N'))
    $target=Join-Path $runtime $entry
    $source=Join-Path $original $entry
    $pending=Join-Path $stage 'new.exe'
    $backup=Join-Path $stage 'previous.exe'
    $next=Join-Path $stage 'next.txt'
    $nextXml=Join-Path $stage 'new.xml'
    $previousXml=Join-Path $stage 'previous.xml'
    $swappedXml=$false
    $swappedHelper=$false
    $keep=$false
    $created=$false
    try{
        foreach($path in @($Base,$runtime,$receipt,$original,(Join-Path $original 'Widget'),
            (Join-Path $original 'Widget\entrypoint'),(Join-Path $original 'Widget\AppxManifest.xml'),$source)){
            Assert-Widget122Plain $path
        }
        if((Get-Item -LiteralPath $receipt).Length -gt 131072){return 16}
        $receiptHash=(Get-FileHash -LiteralPath $receipt).Hash
        $approved=Get-Widget151ManifestHash
        if((Get-FileHash -LiteralPath $incoming).Hash -cne $approved){return 16}
        $lines=[IO.File]::ReadAllLines($receipt)
        if($lines.Length -ne 186){return 16}
        $files=@(Get-Widget122Files $runtime|Where-Object {$_.FullName.Substring($runtime.Length+1) -notin 'owned122.txt','estado.txt','registro.log'})
        if($files.Count -ne $lines.Length){return 16}
        $index=-1
        $xmlIndex=-1
        $helperIndex=-1
        foreach($file in $files){
            $relative=$file.FullName.Substring($runtime.Length+1)
            $hash=(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
            $i=[Array]::IndexOf($lines,($hash+'  '+$relative))
            if($i -lt 0){return 16}
            if($relative -ceq $entry){$index=$i;$old=$hash}
            if($relative -ceq $xml){$xmlIndex=$i;$oldXml=$hash}
            if($relative -ceq 'GameBar.ps1'){$helperIndex=$i;$helperHash=$hash}
        }
        if($index -lt 0 -or $xmlIndex -lt 0 -or $helperIndex -lt 0){return 16}
        $migrate="$($Package.Version)" -ceq '6.7.0.0'
        if($oldXml -cne (Get-Widget151ManifestHash -Previous:$migrate)){return 16}
        Assert-Widget122Plain $newHelper
        $helperUpdate=(Get-FileHash -LiteralPath $newHelper).Hash
        if($migrate){
            if($helperHash -cne '1533F06B30335CEBC265E50EA520150BFB883FB6E3F972D425BCE0954257A906' -or
               $helperUpdate -cne '71B3A92AA75ECAF87A5859A7637CC794048DE0CB98EAB82DD6B50DA4740B784F'){return 16}
        }elseif($helperHash -cne $helperUpdate){return 16}
        $updated=(Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash
        $detached=Test-Widget133Detached $target
        if($updated -ceq $old -and !$detached -and !$migrate){return 0}
        $prereq=Get-Widget122Requirements
        if($prereq){return $prereq}
        if(Test-Path -LiteralPath $stage){return 16}
        [void][IO.Directory]::CreateDirectory($stage)
        Assert-Widget122Plain $stage
        $created=$true
        # ReplaceFile preserves a protected ACL. For the verified orphaned
        # entrypoint only, create its replacement inside the registered tree.
        if($detached){
            $pending=Join-Path ([IO.Path]::GetDirectoryName($target)) ('Luma-'+[guid]::NewGuid().ToString('N')+'.new')
        }
        [IO.File]::Copy($source,$pending,$false)
        if($detached -and (Get-Acl -LiteralPath $pending).AreAccessRulesProtected){return 16}
        if((Get-FileHash -LiteralPath $pending).Hash -cne $updated){return 16}
        $lines[$index]=$updated+'  '+$entry
        if($migrate){
            [IO.File]::Copy($incoming,$nextXml,$false)
            if((Get-FileHash -LiteralPath $nextXml).Hash -cne $approved){return 16}
            $lines[$xmlIndex]=$approved+'  '+$xml
            [IO.File]::Copy($newHelper,(Join-Path $stage 'new.ps1'),$false)
            if((Get-FileHash -LiteralPath (Join-Path $stage 'new.ps1')).Hash -cne $helperUpdate){return 16}
            $lines[$helperIndex]=$helperUpdate+'  GameBar.ps1'
        }
        [IO.File]::WriteAllLines($next,$lines)
        if(!(Test-Widget151Registration $Package) -or
            (Get-FileHash -LiteralPath $manifest).Hash -cne $oldXml -or
            (Get-FileHash -LiteralPath $helper).Hash -cne $helperHash -or
            (Get-FileHash -LiteralPath $receipt).Hash -cne $receiptHash -or
            (Get-FileHash -LiteralPath $target).Hash -cne $old){return 16}
        if($detached){
            [IO.File]::Move($target,$backup)
            $keep=$true
            try{[IO.File]::Move($pending,$target)}
            catch{[IO.File]::Move($backup,$target);$keep=$false;throw}
            $keep=$false
        }else{[IO.File]::Replace($pending,$target,$backup)}
        try{
            if((Get-FileHash -LiteralPath $target).Hash -cne $updated){throw 'El archivo cambió durante la actualización.'}
            if($migrate){
                [IO.File]::Replace((Join-Path $stage 'new.ps1'),$helper,(Join-Path $stage 'previous.ps1'))
                $swappedHelper=$true
                [IO.File]::Replace($nextXml,$manifest,$previousXml)
                $swappedXml=$true
                Register-Widget151Manifest $Package $manifest
                if((Get-FileHash -LiteralPath $manifest).Hash -cne $approved -or
                    (Get-FileHash -LiteralPath $helper).Hash -cne $helperUpdate -or
                    (Get-FileHash -LiteralPath $target).Hash -cne $updated -or
                    (Get-FileHash -LiteralPath $receipt).Hash -cne $receiptHash){throw 'Cambió la copia registrada.'}
            }
            [IO.File]::Replace($next,$receipt,(Join-Path $stage 'old.txt'))
        }catch{
            $keep=$true
            # Keep both backups for manual recovery if another writer changed
            # a file during Appx registration. Never overwrite that new copy.
            if((Get-FileHash -LiteralPath $target).Hash -cne $updated){throw 'El ejecutable cambió durante el registro.'}
            if($swappedXml){
                if((Get-FileHash -LiteralPath $manifest).Hash -cne $approved){throw 'El manifiesto cambió durante el registro.'}
                [IO.File]::Replace($previousXml,$manifest,(Join-Path $stage 'failed.xml'))
            }
            if($swappedHelper){
                if((Get-FileHash -LiteralPath $helper).Hash -cne $helperUpdate){throw 'Cambió el archivo de soporte.'}
                [IO.File]::Replace((Join-Path $stage 'previous.ps1'),$helper,(Join-Path $stage 'failed.ps1'))
            }
            if($detached){
                [IO.File]::Move($target,(Join-Path $stage 'failed.exe'))
                [IO.File]::Move($backup,$target)
            }else{[IO.File]::Replace($backup,$target,(Join-Path $stage 'failed.exe'))}
            if($swappedXml){Register-Widget151Manifest $Package $manifest -Recover}
            $keep=$false
            return 16
        }
        return 3
    }catch{return 16}
    finally{
        if($created -and !$keep){
            if($detached -and [IO.File]::Exists($pending)){[IO.File]::Delete($pending)}
            foreach($name in 'new.exe','previous.exe','next.txt','old.txt','failed.exe','new.xml','previous.xml','failed.xml','new.ps1','previous.ps1','failed.ps1'){[IO.File]::Delete((Join-Path $stage $name))}
            [IO.Directory]::Delete($stage,$false)
        }
    }
}
function Invoke-Widget122([string]$Base,[bool]$Remove){
    $original=Join-Path $Base 'Original'
    $runtime=Join-Path $Base 'Runtime'
    $dir=Join-Path $runtime 'Widget'
    $helper=Join-Path $runtime 'GameBar.ps1'
    $packages=@(Get-AppxPackage Luma.RGB.Widget -ErrorAction Stop)
    if($Remove){
        # The status file also exists when an existing widget was left in its original location.
        $report=Join-Path $Base 'estado.txt'
        if([IO.File]::Exists($report)){Assert-Widget122Plain $report;Remove-Item -LiteralPath $report}
        if(![IO.Directory]::Exists($runtime)){return 0}
        Assert-Widget122Plain $runtime
        if($packages.Count){
            if($packages.Count -ne 1 -or !$packages[0].IsDevelopmentMode -or $packages[0].InstallLocation -ine $dir){return 0}
            Assert-Widget122Plain $helper
            if((Get-FileHash -LiteralPath $helper).Hash -ne (Get-FileHash -LiteralPath (Join-Path $original 'GameBar.ps1')).Hash){return 16}
            & $helper -Uninstall | Out-Null
            if($LASTEXITCODE -or (Get-AppxPackage Luma.RGB.Widget -ErrorAction Stop)){return 16}
        }
        Remove-Widget122Runtime $Base $runtime

        return 0
    }
    $existing=Get-Widget122State $packages
    if($existing -eq 0){return Update-Widget129Runtime $Base $packages[0]}
    if($existing -ne 1){return $existing}
    $prereq=Get-Widget122Requirements
    if($prereq){return $prereq}
    # No registered application. Only clear files from an interrupted setup with matching hashes.
    if([IO.Directory]::Exists($runtime)){Remove-Widget122Runtime $Base $runtime}
    $stage=Join-Path $Base ('stage-'+[guid]::NewGuid().ToString('N'))
    if(Test-Path -LiteralPath $stage){throw 'Preparación en curso.'}
    [void][IO.Directory]::CreateDirectory($stage)
    try{
        New-Widget122Runtime $original $stage
        # A different registration may have completed during the downloads.
        $existing=Get-Widget122State @(Get-AppxPackage Luma.RGB.Widget -ErrorAction Stop)
        if($existing -ne 1){return $existing}
        [IO.Directory]::Move($stage,$runtime)
    }finally{
        if([IO.Directory]::Exists($stage)){Remove-Widget122Runtime $Base $stage}
    }
    & $helper -Check | Out-Null
    if($LASTEXITCODE){return $LASTEXITCODE}
    $existing=Get-Widget122State @(Get-AppxPackage Luma.RGB.Widget -ErrorAction Stop)
    if($existing -ne 1){return $existing}
    & $helper | Out-Null
    if($LASTEXITCODE){return $LASTEXITCODE}
    return 2
}

if($MyInvocation.InvocationName -eq '.'){return}
try{
    Assert-Widget122Plain $PSScriptRoot
    $principal=[Security.Principal.WindowsPrincipal]::new([Security.Principal.WindowsIdentity]::GetCurrent())
    if($principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){$result=14}
    else{$result=Invoke-Widget122 $PSScriptRoot ([bool]$Uninstall)}
}catch{$result=21}
if(!$Uninstall){
    $message=switch($result){
        0 {'Se conservó el widget registrado. Abre Windows + G para usarlo.'}
        2 {'Widget de prueba registrado. Abre Windows + G y selecciona Luma RGB en Widgets.'}
        3 {'Widget actualizado. Vuelve a abrir Luma RGB desde Windows + G para ver el rendimiento.'}
        10 {'El widget requiere Windows 10 2004 o posterior y PowerShell de 64 bits.'}
        11 {'Game Bar no está disponible. Comprueba Xbox Game Bar en Microsoft Store.'}
        13 {'El widget de prueba solo está disponible en equipos de desarrollo ya habilitados.'}
        14 {'Vuelve a ejecutar el instalador de Luma con tu cuenta habitual, sin elevar permisos.'}
        16 {'Se conservó la copia de Game Bar existente. Revisa su estado en Windows.'}
        17 {'Falta Microsoft.VCLibs.140.00 x64. Actualiza Game Bar y sus dependencias.'}
        18 {'No se pudo verificar la firma de Microsoft del componente UWP.'}
        21 {'Widget pendiente. Revisa el acceso a NuGet, el espacio y la carpeta GameBar\Web-6.7 de Luma.'}
        22 {'No se confirmó acceso al ejecutable de Luma RGB. Usa la reparación del widget.'}
        23 {'Luma RGB registrado. Comprueba su apertura desde Widgets en Game Bar.'}
        default {'Windows no pudo registrar el widget. Revisa el estado de Game Bar.'}
    }
    $report=Join-Path $PSScriptRoot 'estado.txt'
    if(Test-Path -LiteralPath $report){Assert-Widget122Plain $report}
    [IO.File]::WriteAllText($report,$message,[Text.Encoding]::UTF8)
    Write-Output $message
}
if($result -in 2,3){exit 0}
exit $result
