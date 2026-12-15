#requires -Version 5.1
# Isolated doubles only. Never download, start an installer, query the real
# service list, or write into the user's controller folder.
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot '..\installer\Nintendo122.ps1')
$base122=[IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\')
$tmp122=Join-Path $base122 ('LumaNintendo-'+[guid]::NewGuid().ToString('N'))
$checks122=0
function Assert-Nintendo122([bool]$Check,[string]$Label){
    if(!$Check){throw "Nintendo122 failed: $Label"}
    $script:checks122++
}
function Get-NintendoHomeTest122 {
    $script:root122=Join-Path $tmp122 ([guid]::NewGuid().ToString('N'))
    $script:target122=Join-Path $root122 'viiper.exe'
    $script:fixture122=@{driver='Missing';after='Ready';machine=$true;integrity=$true;wizard=0;launch=0;downloads='';fail='';change='';calls=0}
}
function Test-NintendoSignatures122 {
    function Test-NintendoEntry122([string]$Path,[bool]$Folder){return $true}
    function Get-FileHash([string]$LiteralPath,[string]$Algorithm){return @{Hash=$mockHash}}
    function Get-AuthenticodeSignature([string]$LiteralPath){return @{Status=$mockStatus;SignerCertificate=@{Thumbprint=$mockSigner;Subject=$mockSubject}}}
    foreach($kind in 'VIIPER','USBip'){
        $pin=$script:PackagesNintendo122[$kind]
        $mockHash=$pin.Hash
        $mockSigner=$pin.Signer
        $mockStatus='Valid'
        Assert-Nintendo122 ($pin.Url -cmatch '\Ahttps://github\.com/(Alia5/VIIPER|vadimgrn/usbip-win2)/releases/download/[^/]+/[^/]+\.exe\z') "Official HTTPS host $kind"
        Assert-Nintendo122 ($mockHash -cmatch '^[0-9A-F]{64}$' -and $mockSigner -cmatch '^[0-9A-F]{40}$') "SHA and signer pins $kind"
        Assert-Nintendo122 (Test-NintendoPackage122 'fixture.exe' $kind) "Valid signature $kind"
        $mockStatus='NotTrusted'
        Assert-Nintendo122 (!(Test-NintendoPackage122 'fixture.exe' $kind)) "Untrusted signature $kind"
        $mockStatus='Valid';$mockSigner='other'
        Assert-Nintendo122 (!(Test-NintendoPackage122 'fixture.exe' $kind)) "Other signer $kind"
        $mockSigner=$pin.Signer;$mockHash='other'
        Assert-Nintendo122 (!(Test-NintendoPackage122 'fixture.exe' $kind)) "Wrong hash $kind"
    }
    $mockSubject='CN=Microsoft Windows Hardware Compatibility Publisher, O=Microsoft Corporation, C=US'
    $mockDrivers=@(foreach($name in 'usbip2_filter','usbip2_ude'){
        @{Name=$name;PathName=([Environment]::SystemDirectory+"\DriverStore\FileRepository\$name.inf_amd64_012abc\$name.sys");ServiceType='Kernel Driver';State='Running';Started=$true}
    })
    function Get-CimInstance {return $mockDrivers}
    function Test-Path {return $residual}
    Assert-Nintendo122 ((Get-NintendoDrivers122) -eq 'Ready') 'Both drivers verified'
    $mockDrivers[0].Started=$false
    Assert-Nintendo122 ((Get-NintendoDrivers122) -eq 'Stopped') 'Installed but not running'
    $mockDrivers[0].Started=$true;$mockStatus='UnknownError'
    Assert-Nintendo122 ((Get-NintendoDrivers122) -eq 'Partial') 'Missing signature'
    $mockStatus='Valid';$mockDrivers[0].PathName='outside'
    Assert-Nintendo122 ((Get-NintendoDrivers122) -eq 'Partial') 'Unexpected driver path'
    $mockDrivers=@($mockDrivers[1])
    Assert-Nintendo122 ((Get-NintendoDrivers122) -eq 'Partial') 'One missing driver'
    $mockDrivers=@();$residual=$true
    Assert-Nintendo122 ((Get-NintendoDrivers122) -eq 'Partial') 'Stale service registration'
    $residual=$false
    Assert-Nintendo122 ((Get-NintendoDrivers122) -eq 'Missing') 'Clean machine'
}
function Test-NintendoScenarios122 {
    function Get-NintendoPath122 {return $root122}
    function Test-NintendoMachine122 {return $fixture122.machine}
    function Test-NintendoIntegrity122 {return $fixture122.integrity}
    function Get-NintendoDrivers122 {
        $fixture122.calls++
        if($fixture122.launch){return $fixture122.after}
        if($fixture122.calls -gt 1 -and $fixture122.change){return $fixture122.change}
        return $fixture122.driver
    }
    function Test-NintendoPackage122([string]$Path,[string]$Kind){
        return ([IO.File]::Exists($Path) -and [IO.File]::ReadAllText($Path) -ceq $Kind)
    }
    function Receive-Nintendo122([string]$Path,[string]$Kind){
        if(!$Path.StartsWith($root122+'\')){throw 'Wrong staging folder'}
        $fixture122.downloads+=$Kind
        if($fixture122.fail -eq $Kind){throw 'fixture verification failure'}
        [IO.File]::WriteAllText($Path,$Kind)
    }
    function Start-NintendoUsb122([string]$File){
        $fixture122.launch++
        if(!(Test-NintendoPackage122 $File 'USBip')){throw 'Wrong payload'}
        return $fixture122.wizard
    }
    function Confirm-NintendoCase122([int]$Code,[string]$Downloads,[int]$Count,[bool]$Ready,[bool]$Allow=$true,[bool]$Install=$true){
        $result=Invoke-Nintendo122 -Install:$Install -AllowUsbSetup:$Allow
        Assert-Nintendo122 ($result -eq $Code) "Expected $Code, got $result"
        Assert-Nintendo122 ($fixture122.launch -eq $Count) 'Wizard invocation count'
        Assert-Nintendo122 ($fixture122.downloads -ceq $Downloads) 'Downloads requested'
        Assert-Nintendo122 ((Test-NintendoPackage122 $target122 'VIIPER') -eq $Ready) 'Verified server in place'
        if([IO.Directory]::Exists($root122)){
            Assert-Nintendo122 (@(Get-ChildItem -LiteralPath $root122 -Force -Filter 'setup-*').Count -eq 0) 'No staging artifacts'
        }
    }
    Get-NintendoHomeTest122
    Confirm-NintendoCase122 15 '' 0 $false $true $false
    Confirm-NintendoCase122 15 '' 0 $false $false
    $fixture122.machine=$false
    Confirm-NintendoCase122 14 '' 0 $false
    $fixture122.machine=$true;$fixture122.integrity=$false
    Confirm-NintendoCase122 14 '' 0 $false
    foreach($status in 'Stopped','Partial'){
        Get-NintendoHomeTest122
        $fixture122.driver=$status
        Confirm-NintendoCase122 16 '' 0 $false
    }
    Get-NintendoHomeTest122
    $fixture122.driver='Ready'
    Confirm-NintendoCase122 0 'VIIPER' 0 $true $false
    $fixture122.downloads=''
    Confirm-NintendoCase122 0 '' 0 $true
    $fixture122.driver='Missing'
    Confirm-NintendoCase122 0 'USBip' 1 $true
    [IO.File]::WriteAllText($target122,'older version')
    $fixture122.launch=0;$fixture122.downloads=''
    Confirm-NintendoCase122 16 '' 0 $false
    Assert-Nintendo122 ([IO.File]::ReadAllText($target122) -ceq 'older version') 'Existing server untouched'
    Get-NintendoHomeTest122
    Confirm-NintendoCase122 0 'VIIPERUSBip' 1 $true
    foreach($item in 'VIIPER','USBip'){
        Get-NintendoHomeTest122
        $fixture122.fail=$item
        $expected=if($item -eq 'VIIPER'){'VIIPER'}else{'VIIPERUSBip'}
        Confirm-NintendoCase122 13 $expected 0 $false
    }
    Get-NintendoHomeTest122
    $fixture122.change='Ready'
    Confirm-NintendoCase122 16 'VIIPERUSBip' 0 $false
    foreach($cancel in 2,5,1223,1602){
        Get-NintendoHomeTest122
        $fixture122.wizard=$cancel
        Confirm-NintendoCase122 12 'VIIPERUSBip' 1 $false
    }
    Get-NintendoHomeTest122
    $fixture122.wizard=3
    Confirm-NintendoCase122 17 'VIIPERUSBip' 1 $false
    foreach($status in 'Missing','Partial','Stopped'){
        Get-NintendoHomeTest122
        $fixture122.after=$status
        Confirm-NintendoCase122 17 'VIIPERUSBip' 1 $false
    }
    Get-NintendoHomeTest122
    $fixture122.wizard=3010;$fixture122.after='Stopped'
    Confirm-NintendoCase122 11 'VIIPERUSBip' 1 $true
    Get-NintendoHomeTest122
    $fixture122.wizard=3010;$fixture122.after='Partial'
    Confirm-NintendoCase122 17 'VIIPERUSBip' 1 $false
}
try{
    Test-NintendoSignatures122
    Test-NintendoScenarios122
    "PASS Nintendo122 | $checks122 isolated checks, no downloads or driver installation"
}finally{
    $actual=[IO.Path]::GetFullPath($tmp122)
    if([IO.Path]::GetDirectoryName($actual) -eq $base122 -and [IO.Path]::GetFileName($actual) -cmatch '^LumaNintendo-[0-9a-f]{32}$' -and [IO.Directory]::Exists($actual)){
        [IO.Directory]::Delete($actual,$true)
    }
}
