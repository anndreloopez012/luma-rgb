#requires -Version 7.2
# Only run during an explicit one-time transfer. The reader and database
# snapshots never ship with Luma. Read the approved library in memory.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$StageRoot)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$base=Join-Path ([Environment]::GetFolderPath('ApplicationData')) 'Playnite\library'
$out=Join-Path $StageRoot 'details187.bin'
if((Test-Path -LiteralPath $out) -or (Get-Process -Name Playnite.FullscreenApp,Playnite.DesktopApp -ErrorAction SilentlyContinue)){throw 'Close the previous launcher before reading a snapshot.'}
function Read-Approved187([string]$Path,[long]$Limit){
    $f=Get-Item -LiteralPath $Path -Force
    if($f.PSIsContainer -or $f.Length -lt 1 -or $f.Length -gt $Limit -or $f.LinkType -or $f.FullName -notmatch '^[A-Za-z]:\\'){throw 'Unexpected library source'}
    for($p=$f;$null -ne $p;){
        if($p.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Linked source refused'}
        if($p -is [IO.DirectoryInfo]){$p=$p.Parent}else{$p=$p.Directory}
    }
    return ,([IO.File]::ReadAllBytes($f.FullName))
}
$reader=Read-Approved187 "$env:LOCALAPPDATA\Playnite\LiteDB.dll" 1MB
if([Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($reader)) -cne 'E72ACDDF47586BC0999D598E3BD125A254BB6F4AE151C076993304F6E31FBBED'){
    throw 'This version of the optional LiteDB reader has not been validated.'
}
$assembly=[Reflection.Assembly]::Load($reader)
function Read-Table187([string]$Kind,[string]$Name){
    $bytes=Read-Approved187 "$base\$Name.db" 96MB
    $stream=[IO.MemoryStream]::new()
    try{
        $stream.Write($bytes,0,$bytes.Length);$stream.Position=0
        $db=[Activator]::CreateInstance($assembly.GetType('LiteDB.LiteDatabase'),[object[]]@($stream,$null,$null,$false))
        try{
            if($Kind -cnotin $db.GetCollectionNames()){throw 'Unexpected schema'}
            $collection=$db.GetCollection($Kind)
            if($collection.Count() -gt 50000){throw 'Unexpected row count'}
            foreach($doc in $collection.FindAll()){Write-Output -NoEnumerate $doc}
        }finally{$db.Dispose()}
    }finally{$stream.Dispose()}
}
$genres=@{};$companies=@{}
foreach($row in (Read-Table187 Genre genres)){$genres[$row['_id'].AsGuid]=$row['Name'].AsString}
foreach($row in (Read-Table187 Company companies)){$companies[$row['_id'].AsGuid]=$row['Name'].AsString}
function Get-Labels187($Row,[string]$Field,$Dictionary,[int]$Count){
    if(!$Row.ContainsKey($Field) -or !$Row[$Field].IsArray){return ''}
    $entries=foreach($n in $Row[$Field].AsArray){if($n.IsGuid -and $Dictionary[$n.AsGuid]){$Dictionary[$n.AsGuid]}}
    return (@($entries|Select-Object -First $Count) -join ', ')
}
$records=@(foreach($g in (Read-Table187 Game games)){
    if($g.ContainsKey('Hidden') -and $g['Hidden'].AsBoolean){continue}
    $id=$g['_id'].AsGuid.ToString('D')
    $r=[ordered]@{id=$id;genre=Get-Labels187 $g GenreIds $genres 1;developer=Get-Labels187 $g DeveloperIds $companies 3;publisher=Get-Labels187 $g PublisherIds $companies 3}
    if($g.ContainsKey('Description')){$r.description=$g['Description'].AsString}
    if($g.ContainsKey('ReleaseDate') -and $g['ReleaseDate'].AsString -match '^([12][0-9]{3})(?:-|$)'){$r.year=$Matches[1]}
    foreach($score in 'CommunityScore','CriticScore'){
        if($g.ContainsKey($score) -and $g[$score].IsInt32){$r.rating=[string]$g[$score].AsInt32;break}
    }
    if($g.ContainsKey('BackgroundImage')){
        $path=$g['BackgroundImage'].AsString
        if($path -match ('^'+[regex]::Escape($id)+'\\([a-f0-9-]{36}\.(?:jpg|jpeg|png))\z')){$r.wall=$Matches[1]}
    }
    $r
})
if(Get-Process -Name Playnite.FullscreenApp,Playnite.DesktopApp -ErrorAction SilentlyContinue){throw 'The library was reopened during transfer.'}
if($records.Count -lt 1 -or $records.Count -gt 20000){throw 'Unexpected library size'}
$content=[Text.Encoding]::UTF8.GetBytes((ConvertTo-Json -InputObject $records -Compress -Depth 4))
if($content.Length -gt 15MB){throw 'Description export too large'}
$blob=[Security.Cryptography.ProtectedData]::Protect($content,[Text.Encoding]::UTF8.GetBytes('Luma.DetailInput.187'),[Security.Cryptography.DataProtectionScope]::CurrentUser)
$handle=[IO.File]::Open($out,'CreateNew','Write','None')
try{$handle.Write($blob,0,$blob.Length)}finally{$handle.Dispose()}
