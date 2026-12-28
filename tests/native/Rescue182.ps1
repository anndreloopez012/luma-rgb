#requires -Version 7.2
# Run against an existing recovery file owned by the calling user.
# Only the first encrypted record is used in the incomplete test copies.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Candidate,
    [Parameter(Mandatory)][string]$ManifestSHA256,
    [Parameter(Mandatory)][string]$File
)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$engine="$repo\integrations\native\Rescue182.ps1"
$settings=@{Candidate=$Candidate;ManifestSHA256=$ManifestSHA256}
$before=(Get-FileHash -LiteralPath $File).Hash
& $engine @settings -Action Verify -File $File
function Assert-Refused182([scriptblock]$Run,[string]$Reason){
    try{& $Run}catch{
        if($_.Exception.Message -notmatch $Reason){throw}
        return
    }
    throw 'A prohibited recovery was accepted.'
}
Assert-Refused182 {& $engine @settings -Action Save -File $File} 'Choose a new local path'
$build=Get-Item -LiteralPath "$repo\build" -Force
if($build.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Invalid build folder.'}
$path=Join-Path $build.FullName ('test-rescue-'+[guid]::NewGuid().ToString('N'))
[void](New-Item -ItemType Directory -Path $path)
try{
    $source=[IO.Compression.ZipFile]::OpenRead($File)
    try{
        if($source.Entries.Count -lt 2){throw 'Test needs at least two records.'}
        foreach($name in '1','unexpected'){
            $copy="$path\$name.lumacatalog"
            $test=[IO.Compression.ZipFile]::Open($copy,[IO.Compression.ZipArchiveMode]::Create)
            try{
                $stream=$source.Entries[0].Open()
                try{
                    $out=$test.CreateEntry($name).Open()
                    try{$stream.CopyTo($out)}finally{$out.Dispose()}
                }finally{$stream.Dispose()}
            }finally{$test.Dispose()}
            $reason=if($name -eq '1'){'catalog-proof181\.dat|Extra records outside'}else{'Invalid catalogue entry'}
            Assert-Refused182 {& $engine @settings -Action Verify -File $copy} $reason
        }
    }finally{$source.Dispose()}
    Assert-Refused182 {& $engine @settings -Action Extract -File $File -Destination $path} 'Choose a new local path'
    if((Get-FileHash -LiteralPath $File).Hash -ne $before){throw 'Original recovery file changed.'}
    Write-Host 'PASS recovery guards | overwrite, incomplete, unexpected, destination, original digest'
}finally{
    $item=Get-Item -LiteralPath $path -Force
    if($item.FullName -ine $path -or $item.Parent.FullName -ine $build.FullName -or
       $item.Name -cnotmatch '^test-rescue-[a-f0-9]{32}$' -or
       ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Unexpected temporary directory.'}
    foreach($fileName in '1.lumacatalog','unexpected.lumacatalog'){
        $temp=Join-Path $path $fileName
        if(Test-Path -LiteralPath $temp -PathType Leaf){Remove-Item -LiteralPath $temp -Force}
    }
    [IO.Directory]::Delete($path)
}
