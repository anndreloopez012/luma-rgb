$ErrorActionPreference='Stop'
. "$PSScriptRoot\..\installer\Saves110.ps1" -Action Support
$testroot=Join-Path ([IO.Path]::GetTempPath()) ('LumaSaveTest-'+[guid]::NewGuid().ToString('N'))
$stick=Join-Path $testroot 'USB'
$id=[guid]::NewGuid().ToString('D')
$key=Get-GameKey110 'Epic' 'abc' 'A'
function Assert-Save110([bool]$v,[string]$message){if(!$v){throw $message}}
function Assert-SaveError110([scriptblock]$block){$caught=$false;try{&$block}catch{$caught=$true};Assert-Save110 $caught 'Expected refusal'}
try{
    foreach($n in 'a','b'){
        $c="$testroot\$n.json";$path="$testroot\$n\game"
        [void][IO.Directory]::CreateDirectory($path)
        Set-LumaSaveRoot110 $c $stick
        $prefs=[IO.File]::ReadAllText($c)|ConvertFrom-Json
        $prefs.games=@(@{id=$id;key=$key;dir=$path;last='';session=''})
        Save-LumaJson110 $c $prefs
        Assert-Save110 ((Get-LumaSaveRoot110 $c) -eq $stick) 'Volume'
    }
    $a="$testroot\a.json";$b="$testroot\b.json";$one="$testroot\a\game\slot.dat";$two="$testroot\b\game\slot.dat"
    Invoke-GameSaves110 $a 'unknown' 'Before'
    Invoke-GameSaves110 $a $id 'Before'
    [IO.File]::WriteAllText($one,'aaa')
    Invoke-GameSaves110 $a $id 'After'
    Invoke-GameSaves110 $b $id 'Before'
    Assert-Save110 ([IO.File]::ReadAllText($two) -eq 'aaa') 'Import to second PC'
    [IO.File]::WriteAllText($two,'bbb')
    Invoke-GameSaves110 $b $id 'After'
    Invoke-GameSaves110 $a $id 'Before'
    Assert-Save110 ([IO.File]::ReadAllText($one) -eq 'bbb') 'Return save'
    Invoke-GameSaves110 $b $id 'Before'
    [IO.File]::WriteAllText($two,'ccc')
    Invoke-GameSaves110 $b $id 'After'
    [IO.File]::WriteAllText($one,'ddd')
    Assert-SaveError110 {Invoke-GameSaves110 $a $id 'After'}
    Assert-SaveError110 {Invoke-GameSaves110 $a $id 'Before'}
    Assert-Save110 ([IO.File]::ReadAllText($one) -eq 'ddd') 'Preserve conflict'
    Assert-Save110 ([IO.File]::ReadAllText($two) -eq 'ccc') 'Preserve other'
    [IO.File]::WriteAllText("$stick\.luma-volume",'00')
    Assert-SaveError110 {Invoke-GameSaves110 $b $id 'Before'}
    [IO.File]::WriteAllText("$testroot\b\game\fake.cmd",'data')
    Assert-SaveError110 {Get-GameTree110 "$testroot\b\game"}
    Assert-SaveError110 {Assert-LumaFolder110 '\\host\share'}
    'PASS Saves110 · two clients, roundtrip, conflicts, marker, invalid content'
}finally{
    $actual=[IO.Path]::GetFullPath($testroot)
    if([IO.Path]::GetDirectoryName($actual) -eq [IO.Path]::GetTempPath().TrimEnd('\') -and [IO.Path]::GetFileName($actual) -match '^LumaSaveTest-[0-9a-f]{32}$' -and [IO.Directory]::Exists($actual)){[IO.Directory]::Delete($actual,$true)}
}
