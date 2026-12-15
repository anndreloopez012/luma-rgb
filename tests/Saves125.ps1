#requires -Version 5.1
$ErrorActionPreference='Stop'
. "$PSScriptRoot\..\installer\Saves110.ps1" -Action Support
# Keep the real Playnite session independent of this two-PC fixture.
$script:playing125=$false
function Test-Playing125 {return $script:playing125}
$root=Join-Path ([IO.Path]::GetTempPath()) ('LumaVersions-'+[guid]::NewGuid().ToString('N'))
$id125=[guid]::NewGuid().ToString('D')
$key125=Get-GameKey110 'GOG' 'mock' 'fixture'
$usb="$root\vault"
$a="$root\a.json"
$b="$root\b.json"
$file="$root\a\game\save.dat"
$script:checks125=0
function Assert125($ok,[string]$why){if(!$ok){throw $why};$script:checks125++}
function Reject125([scriptblock]$fn){$bad=$false;try{&$fn}catch{$bad=$true};Assert125 $bad 'Expected refusal'}
function View125 {Invoke-GameSaves110 $a $id125 Inspect125}
function Pick125($info,$slot){Invoke-GameSaves110 $a $id125 Restore125 $info.token $slot.hash}
try{
    foreach($n in 'a','b'){
        $folder="$root\$n\game"
        [void][IO.Directory]::CreateDirectory($folder)
        $config="$root\$n.json"
        Set-LumaSaveRoot110 $config $usb
        $prefs=[IO.File]::ReadAllText($config)|ConvertFrom-Json
        $prefs.games=@(@{id=$id125;key=$key125;dir=$folder;last='';session=''})
        Save-LumaJson110 $config $prefs
    }
    Assert125 ((View125).versions.Count -eq 0) 'empty vault'
    Invoke-GameSaves110 $a $id125 Before
    [IO.File]::WriteAllText($file,'original')
    Invoke-GameSaves110 $a $id125 After
    $first=View125
    Assert125 ($first.identical -and $first.versions[0].bytes -eq 8 -and $first.versions[1].count -eq 1) 'verified identical'
    Invoke-GameSaves110 $b $id125 Before
    [IO.File]::WriteAllText("$root\b\game\save.dat",'remote')
    Invoke-GameSaves110 $b $id125 After
    [IO.File]::WriteAllText($file,'local')
    Reject125 {Invoke-GameSaves110 $a $id125 Before}
    $v=View125
    Assert125 ($v.conflict -and $v.versions.Count -eq 3) 'divergent histories'
    Assert125 ($v.versions[2].hash -eq $first.versions[0].hash) 'original in archive'
    $script:playing125=$true
    Assert125 ((View125).running) 'playing'
    Reject125 {Pick125 $v $v.versions[1]}
    $script:playing125=$false
    Reject125 {Pick125 $v @{hash='..\..\a'}}
    [IO.File]::WriteAllText($file,'newer')
    Reject125 {Pick125 $v $v.versions[1]}
    Assert125 ([IO.File]::ReadAllText($file) -eq 'newer') 'stale preview does not overwrite'
    $v=View125
    $resolved=Pick125 $v $v.versions[1]
    Assert125 ($resolved.restored -and (View125).identical -and [IO.File]::ReadAllText($file) -eq 'remote') 'pick memory'
    $recover=View125
    Assert125 ($recover.versions.Count -eq 4 -and $recover.versions.hash -contains $v.versions[0].hash) 'local preserved'
    Assert125 ((Pick125 $recover $first.versions[0]).restored -and [IO.File]::ReadAllText($file) -eq 'original') 'restore original'
    [IO.File]::WriteAllText($file,'edited')
    $local=View125
    Assert125 ((Pick125 $local $local.versions[0]).restored -and (View125).identical) 'choose local'
    $chosen=View125
    $selected=$chosen.versions[2]
    $slot="$usb\PC\$key125\$($selected.hash)\save.dat"
    [IO.File]::WriteAllText($slot,'broken')
    Reject125 {Pick125 $chosen $selected}
    Assert125 ((View125).identical -and [IO.File]::ReadAllText($file) -eq 'edited') 'corrupt archive rejected'
    $valid=$chosen.versions[3]
    $writer=(Get-Command Save-LumaJson110).ScriptBlock
    function Save-LumaJson110($Path,$Data){if($Path -eq $a){throw 'configuration file busy'};& $writer $Path $Data}
    Reject125 {Pick125 $chosen $valid}
    Assert125 ((View125).identical -and [IO.File]::ReadAllText($file) -eq 'edited') 'rollback both stores'
    [IO.File]::WriteAllText("$usb\.luma-volume",'invalid')
    Reject125 {View125}
    "PASS Saves125 | $script:checks125 checks | two clients, conflict, archive, rollback, permissions"
}finally{
    $path=[IO.Path]::GetFullPath($root)
    if([IO.Path]::GetDirectoryName($path) -eq [IO.Path]::GetTempPath().TrimEnd('\') -and [IO.Path]::GetFileName($path) -match '^LumaVersions-[0-9a-f]{32}$' -and [IO.Directory]::Exists($path)){
        [IO.Directory]::Delete($path,$true)
    }
}
