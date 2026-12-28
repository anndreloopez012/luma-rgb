#requires -Version 7.2
<#
.SYNOPSIS
Save an encrypted recovery copy of the migrated library, verify it without
the old launcher, or extract it to a new private folder for recovery.
.DESCRIPTION
Runs only the catalogue converter of a verified build. Never installs Luma
or modifies Startup, the game clients or existing user data. The data is
bound to this Windows user. Emulator modules and store clients stay external.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('Save','Verify','Extract')][string]$Action,
    [Parameter(Mandatory)][ValidatePattern('^[a-f0-9]{12}$')][string]$Candidate,
    [Parameter(Mandatory)][ValidatePattern('^[a-f0-9]{64}$')][string]$ManifestSHA256,
    [Parameter(Mandatory)][string]$File,
    [string]$PosterCache,
    [switch]$LibraryDetails,
    [switch]$ClientAwards,
    [ValidatePattern('^[a-f0-9]{64}$')][string]$CompareSHA256,
    [string]$Destination
)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
if(!$IsWindows -or ![Environment]::Is64BitProcess){throw 'Use Windows x64 and PowerShell 7.'}
if($ClientAwards -and $Action -ne 'Save'){throw 'Local store progress can only be added during Save.'}
if($CompareSHA256 -and $Action -ne 'Verify'){throw 'A temporary catalogue comparison requires Verify.'}
if(($Action -eq 'Extract') -ne [bool]$Destination -or ($Action -ne 'Save' -and ($PosterCache -or $LibraryDetails))){throw 'Invalid action arguments.'}
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$build="$repo\build"
$dir="$build\candidate-179\$Candidate"
$catalog="$PSScriptRoot\Catalog181.ps1"
$live=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'LumaPC'
function Test-Location182([string]$Path,[switch]$Folder){
    if($Path -notmatch '^[A-Za-z]:\\' -or [IO.Path]::GetFullPath($Path) -ine $Path -or
        [IO.DriveInfo]::new($Path.Substring(0,3)).DriveType -ne 'Fixed'){throw 'Local absolute path required.'}
    $entry=Get-Item -LiteralPath $Path -Force
    if($entry.FullName -ine $Path -or $entry.PSIsContainer -ne $Folder.IsPresent -or
       (!$entry.PSIsContainer -and $entry.LinkType)){throw 'Unexpected recovery path.'}
    while($entry){
        if($entry.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Recovery refuses redirected paths.'}
        $entry=if($entry -is [IO.DirectoryInfo]){$entry.Parent}else{$entry.Directory}
    }
}
function Confirm-New182([string]$Path){
    if(![IO.Path]::IsPathFullyQualified($Path) -or [IO.Path]::GetFullPath($Path) -ine $Path -or
        $Path.StartsWith("$live\",'OrdinalIgnoreCase') -or $Path.StartsWith("$repo\",'OrdinalIgnoreCase') -or
        [IO.Path]::GetFileName($Path) -notmatch '^[\p{L}0-9_ -][\p{L}0-9._ -]{0,125}[\p{L}0-9_-]$' -or
        (Test-Path -LiteralPath $Path)){throw 'Choose a new local path outside the installation and Git checkout.'}
    Test-Location182 (Split-Path -LiteralPath $Path) -Folder
}
if([IO.Path]::GetExtension($File) -ine '.lumacatalog'){throw 'Expected a .lumacatalog file.'}
if($Action -eq 'Save'){Confirm-New182 $File}else{Test-Location182 $File}
if($Destination){
    Confirm-New182 $Destination
    if([IO.Path]::GetPathRoot($Destination) -ine [IO.Path]::GetPathRoot($build)){throw 'Extract to the build volume for an atomic move.'}
}
$manifest="$dir\upgrade-181.json"
Test-Location182 $manifest
if((Get-FileHash -LiteralPath $manifest).Hash -ine $ManifestSHA256){throw 'Untrusted build manifest.'}
$expected=Get-Content -LiteralPath $manifest -Raw|ConvertFrom-Json -AsHashtable
$entropy=[Text.Encoding]::UTF8.GetBytes('Luma.Catalog.Recovery.182')
$scope=[Security.Cryptography.DataProtectionScope]::CurrentUser
$pattern='\A(?:catalog-proof181\.dat|Art\\(?:catalog\.dat|facts187\.dat|[a-f0-9]{32}\.(?:image|wall))|Community\\awards-[a-f0-9]{32}\.dat|Stores\\library\.dat|players\.json|(?:player|collections)-[1-8]\.json)\z'
$owned=[Collections.Generic.List[string]]::new()
function New-Lab182 {
    $base=Join-Path $build ('rescue-'+[guid]::NewGuid().ToString('N'))
    [void](New-Item -ItemType Directory -Path $base)
    Test-Location182 $base -Folder
    $owned.Add($base)
    foreach($fileName in 'Luma.exe','NAudio.dll','QRCoder.dll','SharpDX.dll','SharpDX.Direct3D11.dll','SharpDX.DXGI.dll','Microsoft.Web.WebView2.Wpf.dll','Microsoft.Web.WebView2.Core.dll','WebView2Loader.dll'){
        $src="$dir\Payload\$fileName"
        Test-Location182 $src
        [IO.File]::Copy($src,"$base\$fileName")
        if((Get-FileHash -LiteralPath "$base\$fileName").Hash -ine $expected[$fileName]){throw 'Staged assembly mismatch.'}
    }
    $base
}
function Save-Catalog182([string]$Source,[string]$Target){
    $container=[IO.Compression.ZipFile]::Open($Target,[IO.Compression.ZipArchiveMode]::Create)
    try{
        $size=0L;$count=0
        foreach($item in Get-ChildItem -LiteralPath $Source -File -Recurse -Force){
            Test-Location182 $item.FullName
            $rel=[IO.Path]::GetRelativePath($Source,$item.FullName)
            if($rel -cnotmatch $pattern -or $item.Length -lt 1 -or $item.Length -gt 16MB -or
               ($size+=$item.Length) -gt 1536MB -or (++$count) -gt 40032){throw 'Unexpected library component.'}
            # Protect both the relative name and the payload. The archive contains
            # neither editable entry paths nor raw user data in the ZIP directory.
            $prefix=[Text.Encoding]::UTF8.GetBytes($rel+[char]0)
            $plain=[byte[]]::new($prefix.Length+$item.Length)
            $prefix.CopyTo($plain,0)
            [IO.File]::ReadAllBytes($item.FullName).CopyTo($plain,$prefix.Length)
            $enc=[Security.Cryptography.ProtectedData]::Protect($plain,$entropy,$scope)
            $out=$container.CreateEntry([string]$count,[IO.Compression.CompressionLevel]::NoCompression).Open()
            try{$out.Write($enc,0,$enc.Length)}finally{$out.Dispose()}
        }
    }finally{$container.Dispose()}
}
function Read-Catalog182([string]$Path,[string]$Base){
    Test-Location182 $Path
    if((Get-Item -LiteralPath $Path).Length -gt 2GB){throw 'Archive too large.'}
    $container=[IO.Compression.ZipFile]::OpenRead($Path)
    $dst="$Base\Preview"
    [void](New-Item -ItemType Directory -Path $dst)
    try{
        $size=0L;$count=0
        if(!$container.Entries.Count -or $container.Entries.Count -gt 40032){throw 'Invalid catalogue length.'}
        foreach($entry in $container.Entries){
            if($entry.FullName -cne [string](++$count) -or $entry.Length -lt 1 -or $entry.Length -gt 17MB -or
               ($size+=$entry.Length) -gt 2GB){throw 'Invalid catalogue entry.'}
            $inputStream=$entry.Open()
            try{
                $buffer=[byte[]]::new($entry.Length)
                for($offset=0;$offset -lt $buffer.Length;$offset+=$n){
                    $n=$inputStream.Read($buffer,$offset,$buffer.Length-$offset)
                    if(!$n){throw 'Truncated recovery record.'}
                }
                if($inputStream.ReadByte() -ne -1){throw 'Oversized recovery record.'}
            }finally{$inputStream.Dispose()}
            $plain=[Security.Cryptography.ProtectedData]::Unprotect($buffer,$entropy,$scope)
            $index=[Array]::IndexOf($plain,[byte]0)
            if($index -lt 1 -or $index -gt 100 -or $plain.Length-$index-1 -gt 16MB){throw 'Invalid record header.'}
            $name=[Text.UTF8Encoding]::new($false,$true).GetString($plain,0,$index)
            if($name -cnotmatch $pattern){throw 'Unexpected catalogue record.'}
            $parent=Split-Path -LiteralPath "$dst\$name"
            [void][IO.Directory]::CreateDirectory($parent)
            Test-Location182 $parent -Folder
            $out=[IO.File]::Open("$dst\$name",'CreateNew','Write','None')
            try{$out.Write($plain,$index+1,$plain.Length-$index-1)}finally{$out.Dispose()}
        }
    }finally{$container.Dispose()}
    $proofFile="$dst\catalog-proof181.dat"
    Test-Location182 $proofFile
    $proof=[Security.Cryptography.ProtectedData]::Unprotect([IO.File]::ReadAllBytes($proofFile),[Text.Encoding]::UTF8.GetBytes('Luma.CatalogProof.181'),$scope)
    $indexDoc=[Text.Encoding]::UTF8.GetString($proof)|ConvertFrom-Json -AsHashtable
    if($count -ne 1+$indexDoc.hashes.Count){throw 'Extra records outside the verified inventory.'}
    & $catalog -StageRoot $Base -VerifyOnly
}
Test-Location182 $build -Folder
try{
    $inputFile=$File
    if($Action -eq 'Save'){
        $source=New-Lab182
        $summary=& $catalog -SourceRoot $live -StageRoot $source -PosterCache $PosterCache -ClientAwards:$ClientAwards -LibraryDetails:$LibraryDetails
        $inputFile="$source\pending.lumacatalog"
        Save-Catalog182 "$source\Preview" $inputFile
    }
    $check=New-Lab182
    $verified=Read-Catalog182 $inputFile $check
    if($Action -eq 'Save'){
        if($summary -cne $verified){throw 'Archive readback failed.'}
        [IO.File]::Copy($inputFile,$File)
        if((Get-FileHash -LiteralPath $inputFile).Hash -ne (Get-FileHash -LiteralPath $File).Hash){throw 'Final digest mismatch.'}
    }
    if($CompareSHA256){
        # Read-only comparison against store discovery, with the recovered
        # catalogue as the reference. Do not mark a partial match as success.
        $hostPath="$build\classic\Luma.Native.exe"
        Test-Location182 $hostPath
        $staged="$check\Luma.Native.exe"
        [IO.File]::Copy($hostPath,$staged)
        if((Get-FileHash -LiteralPath $staged).Hash -ine $CompareSHA256){throw 'Unexpected laboratory binary.'}
        Push-Location -LiteralPath $check
        try{
            & $staged --compare-local-catalog
            $result=$LASTEXITCODE
        }finally{Pop-Location}
        if($result -eq 4){throw 'Store discovery alone does not reproduce the restored library.'}
        if($result -ne 0){throw 'Incomplete local store comparison.'}
    }
    if($Action -eq 'Extract'){[IO.Directory]::Move("$check\Preview",$Destination)}
    Write-Host $verified
    Write-Host ('PASS recovery '+$Action+' SHA256 '+(Get-FileHash -LiteralPath $File).Hash)
}finally{
    foreach($base in $owned){
        Test-Location182 $base -Folder
        if((Split-Path -LiteralPath $base) -ine $build -or [IO.Path]::GetFileName($base) -cnotmatch '^rescue-[a-f0-9]{32}$' -or
            (Get-ChildItem -LiteralPath $base -Force -Recurse -Attributes ReparsePoint|Select-Object -First 1)){throw 'Unexpected temporary folder.'}
        Remove-Item -LiteralPath $base -Recurse -Force
    }
}
