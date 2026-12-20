#requires -Version 7.0
# Only build artifacts and the listed text files may enter the public ZIP.
[CmdletBinding()]
param([string]$Destination = (Join-Path $PSScriptRoot 'test'))
$ErrorActionPreference='Stop'
$module='LumaCollections_cdb8dca7-f890-4950-bcaf-89f29bf52d39'
$theme='LumaDeck_6f62a7ff-f19a-4cb7-89ab-fdd880056721'
$release='1.17.0'
$bundle=Join-Path $PSScriptRoot 'bundle'
$manifest=Join-Path $PSScriptRoot 'package.sha256'
$moduleName="LumaCollections-$release.pext"
$themeName="LumaDeck-$release.pthm"
$outer="Luma-Deck-$release-Playnite.zip"
function Read-DeckResource([string]$File){
    $entry=Get-Item -LiteralPath $File -Force
    if($entry.PSIsContainer -or ($entry.Attributes -band [IO.FileAttributes]::ReparsePoint) -or $entry.Length -lt 1 -or $entry.Length -gt 33554432){throw "Invalid resource $File"}
    $dir=$entry.Directory
    while($dir){
        if($dir.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Resource path contains a reparse point'}
        $dir=$dir.Parent
    }
    $bytes=[IO.File]::ReadAllBytes($entry.FullName)
    if($entry.Extension -ne '.wav'){
        $raw=[Text.Encoding]::UTF8.GetString($bytes)
        if($raw.Replace([string][char]0,'') -match '(?i)[a-z]:[\\/]+Users[\\/]|-----BEGIN [^\r\n]*PRIVATE[ ]KEY-----|Bearer [A-Za-z0-9_/.+-]{12,}'){
            throw "Unexpected private location or credential in $File"
        }
    }
    return ,$bytes
}
function Get-DeckSha([byte[]]$Bytes){
    $sha=[Security.Cryptography.SHA256]::Create()
    try{return [BitConverter]::ToString($sha.ComputeHash($Bytes)).Replace('-','')}
    finally{$sha.Dispose()}
}
function New-DeckArchive([Collections.IDictionary]$Files){
    $mem=[IO.MemoryStream]::new()
    try{
        $write=[IO.Compression.ZipArchive]::new($mem,[IO.Compression.ZipArchiveMode]::Create,$true)
        try{
            foreach($name in ($Files.Keys|Sort-Object -CaseSensitive)){
                $item=$write.CreateEntry($name,[IO.Compression.CompressionLevel]::Optimal)
                $item.LastWriteTime=[DateTimeOffset]::new(2000,1,1,0,0,0,[TimeSpan]::Zero)
                $stream=$item.Open()
                try{$stream.Write($Files[$name],0,$Files[$name].Length)}finally{$stream.Dispose()}
            }
        }finally{$write.Dispose()}
        $mem.Position=0
        $check=[IO.Compression.ZipArchive]::new($mem,[IO.Compression.ZipArchiveMode]::Read,$true)
        try{
            if($check.Entries.Count -ne $Files.Count){throw 'Archive count mismatch'}
            foreach($item in $check.Entries){
                $stream=$item.Open()
                try{
                    if((Get-FileHash -InputStream $stream -Algorithm SHA256).Hash -ne (Get-DeckSha $Files[$item.FullName])){throw "Archive hash mismatch $($item.FullName)"}
                }finally{$stream.Dispose()}
            }
        }finally{$check.Dispose()}
        return ,$mem.ToArray()
    }finally{$mem.Dispose()}
}
$sets=@{$module=@{};$theme=@{}}
foreach($line in [Text.Encoding]::ASCII.GetString((Read-DeckResource $manifest)).Split([char]10,[StringSplitOptions]::RemoveEmptyEntries)){
    if($line.TrimEnd() -cnotmatch '^([A-F0-9]{64})\|([a-zA-Z0-9_\-]+)\\(.+)$'){throw 'Invalid resource index'}
    $digest=$Matches[1];$folder=$Matches[2];$path=$Matches[3].Replace('\','/')
    if(!(($folder -ceq $module -and $path -cmatch '^(extension\.yaml|LumaCollections\.dll)$') -or
        ($folder -ceq $theme -and $path -cmatch '^(theme\.yaml|Constants\.xaml|(Views|DerivedStyles|DefaultControls|CustomControls)/[A-Za-z]+\.xaml|Audio/(activation|navigation|background)\.wav)$')) -or
        $sets[$folder].ContainsKey($path)){throw "Unexpected resource $path"}
    $data=Read-DeckResource (Join-Path $bundle "$folder/$path")
    if((Get-DeckSha $data) -cne $digest){throw "Resource mismatch $path"}
    if($path.EndsWith('.yaml') -and !([Text.Encoding]::ASCII.GetString($data).Split([char]10).Trim() -ccontains "Version: $release")){throw 'Version mismatch'}
    $sets[$folder].Add($path,$data)
}
if($sets[$module].Count -ne 2 -or $sets[$theme].Count -ne 36 -or !$sets[$theme].ContainsKey("Views/Main.xaml") -or !$sets[$theme].ContainsKey("theme.yaml")){throw 'Incomplete bundle'}
$package=@{}
$package.Add($moduleName,(New-DeckArchive $sets[$module]))
$package.Add($themeName,(New-DeckArchive $sets[$theme]))
foreach($file in 'README.md','Guia-Playnite.md','Playnite-license.txt'){$package.Add($file,(Read-DeckResource (Join-Path $PSScriptRoot $file)))}
$package.Add('Luma-MIT.txt',(Read-DeckResource (Join-Path $PSScriptRoot '..\..\LICENSE')))
$checks=foreach($key in ($package.Keys|Sort-Object -CaseSensitive)){"$(Get-DeckSha $package[$key])  $key"}
$package.Add('SHA256.txt',[Text.Encoding]::UTF8.GetBytes(($checks -join "`n")+"`n"))
$result=New-DeckArchive $package
$target=[IO.Directory]::CreateDirectory($Destination)
if($target.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Invalid package destination'}
$path=Join-Path $target.FullName $outer
if(Test-Path -LiteralPath $path){
    $existing=Get-Item -LiteralPath $path -Force
    if($existing.PSIsContainer -or ($existing.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Invalid output'}
}
$temp=Join-Path $target.FullName (([Guid]::NewGuid().ToString('N'))+'.tmp')
try{
    [IO.File]::WriteAllBytes($temp,$result)
    if((Get-FileHash -LiteralPath $temp).Hash -ne (Get-DeckSha $result)){throw 'ZIP verification failed'}
    [IO.File]::Move($temp,$path,$true)
}finally{if(Test-Path -LiteralPath $temp){Remove-Item -LiteralPath $temp}}
Get-FileHash -LiteralPath $path -Algorithm SHA256
