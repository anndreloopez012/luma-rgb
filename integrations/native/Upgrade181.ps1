#requires -Version 7.0
<#
.SYNOPSIS
Upgrades a stopped, per-user Luma installation in its existing directory.
.DESCRIPTION
Check is read-only. Apply needs a mounted, verified distribution and a
trusted SHA-256 map indexed by relative install paths. Never compute that
map from the download at upgrade time. Restore rolls back one transaction.
Recover replays rollback if a transition was interrupted. Retain the previous
launcher and its files until all acceptance checks have completed.
-Trial maps all destinations to a private test tree, including Startup.
#>
[CmdletBinding()]
param(
    [ValidateSet('Check','Apply','Recover','Restore')][string]$Action='Check',
    [switch]$WithStream,
    [string]$Payload,
    [System.Collections.IDictionary]$Expected,
    [string]$PosterCache,
    [switch]$LibraryDetails,
    [switch]$ClientAwards,
    [string]$Backup189,
    [ValidatePattern('\A[0-9a-f]{64}\z')][string]$BackupSHA256,
    [ValidatePattern('\A[0-9a-f]{64}\z')][string]$OfflineProbe182,
    [ValidatePattern('\A[a-f0-9]{32}\z')][string]$Trial
)
$ErrorActionPreference='Stop'
Set-StrictMode -Version 3
if(!$IsWindows){throw 'Use PowerShell 7 on Windows'}
if([bool]$Backup189 -ne [bool]$BackupSHA256 -or
   ($Backup189 -and ($Action -notin 'Apply','Check' -or $PosterCache -or $LibraryDetails -or $ClientAwards))){
    throw 'Choose either a pinned Luma backup or a fresh import, not both.'
}
$lab=$PSBoundParameters.ContainsKey('Trial')
if($PSBoundParameters.ContainsKey('OfflineProbe182') -and (!$lab -or !$OfflineProbe182)){throw 'Offline validation requires a private trial'}
if($lab){
    $repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
    $home181="$repo\build\upgrade-181\$Trial"
    $startup181="$home181\Startup"
    if($Payload -and $Payload -ine "$home181\Payload"){throw 'Unexpected lab payload'}
}else{
    $home181=[Environment]::GetFolderPath('LocalApplicationData')
    $startup181=[Environment]::GetFolderPath('Startup')
}
$install="$home181\LumaPC"
$external181="$home181\ManbaConsola"
$txn="$home181\LumaUpgrade181"
$journal="$txn\state.json"
$verified="$txn\verified.txt"
$desktop181="$install\Luma.exe"
# The optional trial renderer loads this exact assembly in check mode. A normal
# launcher would signal the live user's tray even from an isolated desktop.
$validationExe181=if($OfflineProbe182){"$install\Probe182.exe"}else{$desktop181}
$legacy="$install\Integraciones\Playnite\LumaInicio.exe"
$boot="$startup181\Luma Consola.lnk"
$tray="$startup181\Luma RGB.lnk"
$externalLink="$startup181\Manba Consola.lnk"
$internalLink="$startup181\Luma Mando.lnk"
$fixed='Luma.exe LumaUpdate.exe SharpDX.dll SharpDX.Direct3D11.dll SharpDX.DXGI.dll NAudio.dll QRCoder.dll Microsoft.Web.WebView2.Core.dll Microsoft.Web.WebView2.Wpf.dll WebView2Loader.dll Licencias\WebView2.LICENSE.txt Licencias\WebView2.NOTICE.txt'.Split(' ')
$panels181=@('Modules\Stream110.ps1','Modules\Stream110Panel.ps1','Modules\Saves110.ps1')
$bridge181='Controller\ManbaConsola.exe'
$slots=[ordered]@{}
foreach($file in $fixed+$panels181){$slots[$file]="$install\$file"}
$slots[$bridge181]="$install\$bridge181"
$slots['External']="$external181\ManbaConsola.exe"
$slots['Tray']=$tray
$slots['Console']=$boot

function Confirm-Path181([string]$Path,[switch]$Folder){
    if($Path -notmatch '\A[A-Za-z]:\\' -or $Path -ine [IO.Path]::GetFullPath($Path) -or
        [IO.DriveInfo]::new($Path.Substring(0,3)).DriveType -ne 'Fixed'){throw 'A fixed, local path is required'}
    $item=Get-Item -LiteralPath $Path -Force
    if($item.FullName -ine $Path -or $item.PSIsContainer -ne $Folder.IsPresent -or
        (!$Folder -and $item.LinkType)){throw 'Unexpected file or directory link'}
    while($null -ne $item){
        if($item.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Redirected installation path'}
        $item=if($item -is [IO.FileInfo]){$item.Directory}else{$item.Parent}
    }
}
function Get-Hash181([string]$Path){
    if(!(Test-Path -LiteralPath $Path)){return ''}
    Confirm-Path181 $Path
    (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash
}
function Save-Record181([string]$Path,[string]$Data){
    $temp="$txn\"+[guid]::NewGuid().ToString('N')+'.pending'
    $out=[IO.File]::Open($temp,'CreateNew','Write','None')
    try{
        $bytes=[Text.Encoding]::UTF8.GetBytes($Data)
        $out.Write($bytes,0,$bytes.Length)
        $out.Flush($true)
    }finally{$out.Dispose()}
    [IO.File]::Move($temp,$Path)
}
function Confirm-Link181([string]$Path,[string]$Target,[string]$Arguments){
    Confirm-Path181 $Path
    $link=$shell.CreateShortcut($Path)
    if($link.TargetPath -ine $Target -or $link.Arguments -cne $Arguments){throw "Unexpected startup shortcut: $([IO.Path]::GetFileName($Path))"}
}
function Confirm-Stopped181 {
    if($lab){return}
    if((Get-Process -Name Luma,LumaUpdate,ManbaConsola,LumaInicio,'Playnite*' -ErrorAction SilentlyContinue)){
        throw 'Close Luma, the controller bridge and Playnite before switching versions.'
    }
    $event=$null
    if([Threading.EventWaitHandle]::TryOpenExisting('Local\LumaPC.Open',[ref]$event)){
        $event.Dispose();throw 'Luma is still running.'
    }
}
function Select-Bridge181 {
    $outer=Test-Path -LiteralPath $externalLink
    $inner=Test-Path -LiteralPath $internalLink
    if($outer -and $inner){throw 'Multiple controller bridges at startup'}
    if($outer){Confirm-Link181 $externalLink $slots.External '';return 'External'}
    if($inner){Confirm-Link181 $internalLink $slots[$bridge181] '';return $bridge181}
    return ''
}
function Start-Bridge181([string]$Selected){
    if($Selected -cne (Select-Bridge181)){throw 'Controller startup changed during the upgrade'}
    if(!$Selected){return}
    $path=$slots[$Selected]
    $folder=Split-Path -LiteralPath $path
    foreach($part in 'ManbaConsola.exe','SDL3.dll','ViGEmClient.dll'){
        if(!$Expected["Controller\$part"] -or (Get-Hash181 "$folder\$part") -ine $Expected["Controller\$part"]){throw "Unexpected controller file: $part"}
    }
    # Trials must never open a second bridge, claim devices or change HidHide.
    if($lab){return}
    if(Get-Process -Name ManbaConsola -ErrorAction SilentlyContinue){throw 'Another controller instance appeared during migration'}
    $process=Start-Process -FilePath $path -WorkingDirectory $folder -WindowStyle Hidden -PassThru
    try{
        if($process.WaitForExit(1200) -or $process.Path -ine $path){throw 'The controller bridge did not remain active'}
        return $process
    }catch{$process.Dispose();throw}
}
function Confirm-Startup181 {
    Confirm-Link181 $boot $legacy '--inicio'
    if(Test-Path -LiteralPath $tray){Confirm-Link181 $tray $desktop181 '--bandeja'}
    [void](Select-Bridge181)
    if(!$lab){
        foreach($base in 'HKCU:', 'HKLM:'){
            $key=Get-Item -LiteralPath "$base\Software\Microsoft\Windows\CurrentVersion\Run" -ErrorAction SilentlyContinue
            if($null -ne $key){
                foreach($name in $key.GetValueNames()){
                    if([string]$key.GetValue($name) -match '(?i)\b(?:Luma|LumaInicio|Playnite\.(?:FullscreenApp|DesktopApp))\.exe\b'){
                        throw 'Another launcher is registered for logon'
                    }
                }
            }
        }
    }
    $locations=@($startup181)
    if(!$lab){$locations+=[Environment]::GetFolderPath('CommonStartup')}
    foreach($folder in $locations){
        foreach($file in Get-ChildItem -LiteralPath $folder -Filter '*.lnk' -File -Force){
            if($file.FullName -in $boot,$tray,$externalLink,$internalLink){continue}
            $link=$shell.CreateShortcut($file.FullName)
            if($link.TargetPath -match '(?i)\\(?:Luma|LumaInicio|Playnite\.(?:FullscreenApp|DesktopApp)|ManbaConsola)\.exe$'){
                throw 'Found an additional launcher shortcut'
            }
        }
    }
}
function New-Plan181 {
    Confirm-Startup181
    Confirm-Path181 $Payload -Folder
    Confirm-Path181 "$install\Licencias" -Folder
    if(!$Expected){throw 'Provide a trusted payload manifest'}
    if(!$lab -and ([Security.Principal.WindowsPrincipal]::new([Security.Principal.WindowsIdentity]::GetCurrent())).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){
        throw 'Use the non-elevated account that installed Luma.'
    }
    foreach($file in $fixed){
        if($Expected[$file] -notmatch '\A[0-9a-f]{64}\z' -or (Get-Hash181 "$Payload\$file") -ine $Expected[$file]){throw "Unverified payload file: $file"}
    }
    foreach($file in $desktop181,$legacy){Confirm-Path181 $file}
    # Embedded panels run from the installation folder. Leaving the old
    # scripts in place would still publish Playnite commands and list saves
    # from the previous export even though the launcher had been replaced.
    $payloadSlots=@($fixed)
    $present=@($panels181 | Where-Object {Test-Path -LiteralPath $slots[$_]})
    if(($panels181[0] -in $present) -ne ($panels181[1] -in $present)){
        throw 'Incomplete streaming module. Repair the existing installation before migration.'
    }
    foreach($panel in $present){
        Confirm-Path181 $slots[$panel]
        if($Expected[$panel] -notmatch '\A[0-9a-f]{64}\z' -or (Get-Hash181 "$Payload\$panel") -ine $Expected[$panel]){
            throw "Unverified panel: $panel"
        }
        $payloadSlots+=$panel
    }
    if(Test-Path -LiteralPath $slots[$bridge181]){$payloadSlots+=$bridge181}
    if(Test-Path -LiteralPath $externalLink){$payloadSlots+='External'}
    if((Test-Path -LiteralPath $internalLink) -and $bridge181 -notin $payloadSlots){throw 'Controller startup target is missing'}
    foreach($name in $payloadSlots){
        $source=if($name -eq 'External'){$bridge181}else{$name}
        if($source -eq $bridge181){
            Confirm-Path181 $slots[$name]
            $folder=Split-Path -LiteralPath $slots[$name]
            foreach($part in 'SDL3.dll','ViGEmClient.dll'){
                $digest=$Expected["Controller\$part"]
                if($digest -notmatch '\A[0-9a-f]{64}\z' -or (Get-Hash181 "$folder\$part") -ine $digest){throw 'Bridge dependencies require the full installer'}
            }
            if($Expected[$source] -notmatch '\A[0-9a-f]{64}\z' -or (Get-Hash181 "$Payload\$source") -ine $Expected[$source]){throw 'Missing trusted controller build'}
        }
        [ordered]@{slot=$name;before=Get-Hash181 $slots[$name];after=$Expected[$source]}
    }
    if(Test-Path -LiteralPath $tray){[ordered]@{slot='Tray';before=Get-Hash181 $tray;after=''}}
    [ordered]@{slot='Console';before=Get-Hash181 $boot;after=''}
}
function Read-State181 {
    Confirm-Path181 $journal
    if((Get-Item -LiteralPath $journal).Length -gt 16384){throw 'Invalid migration state'}
    $record=[IO.File]::ReadAllText($journal)|ConvertFrom-Json -Depth 6 -AsHashtable
    if(($record.profile -and $record.marker -notmatch '\A[0-9a-f]{64}\z') -or
        $record.version -ne 181 -or $record.root -ine $install -or $record.legacy -notmatch '\A[A-F0-9]{64}\z' -or
        $record.profile -isnot [bool] -or $record.files.Count -lt $fixed.Count+1 -or $record.files.Count -gt $slots.Count){
        throw 'Invalid migration state'
    }
    $seen=@{}
    foreach($f in $record.files){
        if($f.slot -isnot [string] -or !$slots.Contains($f.slot) -or $seen.ContainsKey($f.slot) -or
            $f.before -isnot [string] -or $f.after -isnot [string] -or
            ($f.before -and $f.before -notmatch '\A[0-9A-F]{64}\z') -or
            ($f.slot -eq 'Tray' -and $f.after) -or ($f.slot -ne 'Tray' -and $f.after -notmatch '\A[0-9A-F]{64}\z') -or
            (($f.slot -in 'Luma.exe','Console','Tray','External',$bridge181 -or $f.slot -in $panels181) -and !$f.before)){throw 'Invalid file record'}
        $seen[$f.slot]=$true
    }
    foreach($file in $fixed+@('Console')){if(!$seen.ContainsKey($file)){throw 'Missing migration input'}}
    $record
}
function Set-File181([int]$Index,$Row,[bool]$Undo){
    $from=if($Undo){$Row.after}else{$Row.before}
    $to=if($Undo){$Row.before}else{$Row.after}
    $path=$slots[$Row.slot]
    $actual=Get-Hash181 $path
    if($actual -eq $to){return}
    if($actual -ne $from){throw 'An external change was detected. Files were preserved.'}
    Confirm-Path181 (Split-Path -LiteralPath $path) -Folder
    $suffix=[guid]::NewGuid().ToString('N')
    $displaced="$txn\displaced-$suffix"
    if(!$to){
        [IO.File]::Move($path,$displaced)
    }else{
        $input181=if($Undo){"$txn\before-$Index"}else{"$txn\after-$Index"}
        if((Get-Hash181 $input181) -ne $to){throw 'Transaction source was modified'}
        $temp="$txn\pending-$suffix"
        [IO.File]::Copy($input181,$temp)
        if($from){[IO.File]::Replace($temp,$path,$displaced)}
        else{[IO.File]::Move($temp,$path)}
    }
    if($from -and (Get-Hash181 $displaced) -ne $from){
        if((Get-Hash181 $path) -eq $to){
            if($to){[IO.File]::Replace($displaced,$path,"$txn\rejected-$suffix")}
            else{[IO.File]::Move($displaced,$path)}
        }
        throw 'Preserved concurrent file edit'
    }
    if((Get-Hash181 $path) -ne $to){throw 'File did not match manifest after replacement'}
}
# Record the original catalogue hash before modifying even the shortcuts.
# Only a stock library entry may join the transaction.
function Invoke-Server181([string]$Operation, [string]$Hash, [string]$BuildHash){
    $script181="$PSScriptRoot\StreamMigration181.ps1"
    Confirm-Path181 $script181
    $splat=@{Action=$Operation;Binary=$desktop181}
    if($lab){$splat.Trial=$Trial;$splat.UpgradeTrial=$true}
    if($Operation -eq 'Inspect' -and !$Hash){$splat.InspectBuild="$Payload\Luma.exe"}
    if($Operation -ne 'Inspect'){$splat.CatalogSHA256=$Hash}
    if($BuildHash){$splat.BinarySHA256=$BuildHash}
    & $script181 @splat
}
function Get-Server181 {
    if(!$WithStream){return ''}
    $candidate=Invoke-Server181 Inspect '' $Expected['Luma.exe']
    if($candidate.Status -in 'Absent','NotConfigured'){return ''}
    if($candidate.Status -ne 'Eligible' -or $candidate.CatalogSHA256 -notmatch '\A[0-9a-f]{64}\z'){throw 'Unrecognized or previously migrated library entry'}
    return $candidate.CatalogSHA256
}
function Restore-Files181([bool]$OnlyIncomplete){
    $record=Read-State181
    $ready=$OnlyIncomplete -and (Test-Path -LiteralPath $verified)
    if($ready){
        Confirm-Path181 $verified
        $ready=([IO.File]::ReadAllText($verified) -ceq (Get-Hash181 $journal))
    }
    $original=$true
    foreach($i in 0..($record.files.Count-1)){
        $r=$record.files[$i]
        $actual=Get-Hash181 $slots[$r.slot]
        if($actual -ne $r.before){$original=$false}
        if($actual -ne $r.after){$ready=$false}
        if($actual -ne $r.after -and $actual -ne $r.before){throw "Preserving external change to $($r.slot)"}
        if($r.before -and (Get-Hash181 "$txn\before-$i") -ne $r.before){throw 'Damaged previous build backup'}
    }
    if($ready -and $record.profile){
        $ready=((Get-Hash181 "$install\Preview\created181.txt") -eq $record.marker)
    }
    $server=if($record.Contains('stream181')){$record.stream181}else{''}
    if($server -and $server -notmatch '\A[0-9a-f]{64}\z'){throw 'Invalid stream migration journal'}
    if($ready){
        if($server -and (Invoke-Server181 Inspect $server (Get-Hash181 $desktop181)).Status -ne 'Native'){
            throw 'Streaming entry changed since the upgrade. Preserving user changes.'
        }
        if($Action -eq 'Apply'){
            # A committed journal belongs to exactly one build. Never report
            # another payload as installed just because this one is healthy.
            foreach($f in $record.files){
                if($f.slot -in 'Console','Tray'){continue}
                $source=if($f.slot -eq 'External'){$bridge181}else{$f.slot}
                if(!$Expected -or $Expected[$source] -ine $f.after){throw 'Different build already installed'}
            }
            foreach($panel in $panels181){
                if((Test-Path -LiteralPath $slots[$panel]) -and $panel -notin $record.files.slot){
                    throw 'Installed panel is not part of the verified build'
                }
            }
        }
        return 'Verified'
    }
    if((Get-Hash181 $legacy) -ne $record.legacy){throw 'Legacy launcher changed. Refusing unsafe rollback.'}
    Confirm-Stopped181
    if($record.profile -and (Test-Path -LiteralPath "$install\Preview")){
        Confirm-Path181 "$install\Preview" -Folder
        if((Get-Hash181 "$install\Preview\created181.txt") -ne $record.marker){throw 'Unrecognized profile folder'}
    }
    # Never restore the executable while a server still relies on its new command.
    if($server -and (Invoke-Server181 Restore $server '') -notin 'Restored','Original'){
        throw 'Streaming rollback did not complete'
    }
    # Restore the desktop first, then return its shortcuts. The new profile
    # remains in the transaction directory, including any post-upgrade edits.
    foreach($i in 0..($record.files.Count-1)){
        Set-File181 $i $record.files[$i] $true
    }
    if($record.profile -and (Test-Path -LiteralPath "$install\Preview")){
        Confirm-Path181 $txn -Folder
        if((Get-Hash181 "$install\Preview\created181.txt") -ne $record.marker){throw 'Profile ownership changed'}
        [IO.Directory]::Move("$install\Preview","$txn\retained-profile")
    }
    if($original){return 'Original'}
    'Restored'
}
function Start-Checked181 {
    if(!('Window181' -as [type])){
        Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
using System.Text;
public static class Window181 {
    delegate bool Visit(IntPtr window, IntPtr arg);
    [DllImport("user32.dll")] static extern bool EnumWindows(Visit callback, IntPtr arg);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint process);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr window,StringBuilder title,int size);
    [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr window,uint msg,IntPtr w,IntPtr l,uint flags,uint ms,out IntPtr result);
    public static bool Ready(int pid) {
        bool matched=false;
        EnumWindows((window,arg)=>{
            uint id;
            if(GetWindowThreadProcessId(window,out id)==0||id!=pid)return true;
            var title=new StringBuilder(128);
            GetWindowText(window,title,title.Capacity);
            if(title.ToString()!="Luma · Biblioteca")return true;
            IntPtr result;
            matched=SendMessageTimeout(window,0,IntPtr.Zero,IntPtr.Zero,2,1000,out result)!=IntPtr.Zero;
            return !matched;
        },IntPtr.Zero);
        return matched;
    }
}
'@
    }
    Confirm-Link181 $boot $desktop181 '--biblioteca-luma'
    $window=if($lab){'Hidden'}else{'Normal'}
    if($OfflineProbe182){
        if(!$lab -or (Get-Hash181 $validationExe181) -ine $OfflineProbe182 -or
            (Get-Hash181 $desktop181) -ine $Expected['Luma.exe']){throw 'Trial renderer or launcher changed'}
        $start=[Diagnostics.ProcessStartInfo]::new($validationExe181,'--biblioteca-luma')
        $start.WorkingDirectory=$install
        $start.UseShellExecute=$false
        $start.CreateNoWindow=$true
        $child=[Diagnostics.Process]::Start($start)
    }else{
        $child=Start-Process -FilePath $desktop181 -WorkingDirectory $install -ArgumentList '--biblioteca-luma' -WindowStyle $window -PassThru
    }
    try{
        $end=[DateTime]::UtcNow.AddSeconds(40)
        do{
            Start-Sleep -Milliseconds 250
            if($child.HasExited){throw 'Candidate exited before the library opened'}
            $ok=[Window181]::Ready($child.Id)
        }until($ok -or [DateTime]::UtcNow -ge $end)
        Start-Sleep -Milliseconds 600
        if(!$ok -or $child.HasExited -or $child.Path -ine $validationExe181 -or ![Window181]::Ready($child.Id) -or
            ($child.Modules | Where-Object ModuleName -Like 'Playnite*')){throw 'Candidate failed the library window probe'}
        return $child
    }catch{
        Stop-Checked181 $child
        throw
    }
}
function Stop-Checked181($Child){
    if(!$Child){return}
    try{
        if(!$Child.HasExited -and $Child.Path -ieq $validationExe181){
            [void]$Child.CloseMainWindow()
            if(!$Child.WaitForExit(3500)){
                # Never stop a pre-existing instance or a process by name.
                if(!$Child.HasExited -and $Child.Path -ieq $validationExe181){$Child.Kill()}
                if(!$Child.WaitForExit(5000)){throw 'Candidate did not exit'}
            }
        }
    }finally{$Child.Dispose()}
}
function New-Profile181([string]$Stage){
    if(Test-Path -LiteralPath "$install\Preview"){
        Confirm-Path181 "$install\Preview" -Folder
        if(Test-Path -LiteralPath "$install\Console\library.json"){throw 'Reconcile existing native and legacy catalogues before migrating'}
        return $false
    }
    if($Backup189){
        . "$PSScriptRoot\Recovery189.ps1"
        [void](Expand-VerifiedCatalog189 -Path $Backup189 -Base $Stage -Digest $BackupSHA256)
        Confirm-Path181 "$Stage\Preview" -Folder
    }elseif(Test-Path -LiteralPath "$install\Console\library.json"){
        Confirm-Path181 "$install\Console\library.json"
        $catalogScript="$PSScriptRoot\Catalog181.ps1"
        Confirm-Path181 $catalogScript
        [void](& $catalogScript -SourceRoot $install -StageRoot $Stage -PosterCache $PosterCache -ClientAwards:$ClientAwards -LibraryDetails:$LibraryDetails)
        [void](& $catalogScript -SourceRoot $install -StageRoot $Stage -VerifyOnly)
        Confirm-Path181 "$Stage\Preview" -Folder
    }else{
        [void][IO.Directory]::CreateDirectory("$Stage\Preview")
        foreach($seat in 1..4){
            $name=if($seat -eq 1){'biblioteca-local159.json'}else{"jugador-$seat-160.json"}
            $path="$install\Hub\Local\$name"
            if(!(Test-Path -LiteralPath $path)){continue}
            $source=Get-Hash181 $path
            if((Get-Item -LiteralPath $path).Length -gt 1MB){throw 'Oversized local history'}
            $profile=[IO.File]::ReadAllText($path)|ConvertFrom-Json -AsHashtable -Depth 12
            if($profile.favorites -isnot [array] -or $profile.recent -isnot [array] -or $profile.history -isnot [System.Collections.IDictionary]){
                throw 'Invalid local player history'
            }
            $dest="$Stage\Preview\player-$seat.json"
            [IO.File]::Copy($path,$dest)
            if((Get-Hash181 $dest) -ne $source -or (Get-Hash181 $path) -ne $source){throw 'Local history changed'}
        }
        $active="$install\Hub\Local\jugador-activo160.txt"
        if(Test-Path -LiteralPath $active){
            Confirm-Path181 $active
            if((Get-Item -LiteralPath $active).Length -gt 12){throw 'Invalid local player index'}
            $seat=[IO.File]::ReadAllText($active).Trim()
            if($seat -notmatch '^[0-3]$'){throw 'Invalid local player index'}
            $prefs=@{seat=[int]$seat;avatars=@(0..7);favoritesFirst=@($false)*8;localOnly=@($false)*8}
            [IO.File]::WriteAllText("$Stage\Preview\players.json",($prefs|ConvertTo-Json -Compress))
        }
    }
    Save-Record181 "$Stage\Preview\created181.txt" ([guid]::NewGuid().ToString('N'))
    $true
}

if($Backup189){
    if([IO.Path]::GetExtension($Backup189) -ine '.lumacatalog' -or
       $Backup189.StartsWith("$install\",'OrdinalIgnoreCase') -or $Backup189.StartsWith("$txn\",'OrdinalIgnoreCase') -or
       (Test-Path -LiteralPath "$install\Preview")){throw 'Use a separate backup. An existing player profile cannot be replaced.'}
    Confirm-Path181 $Backup189
    if((Get-Item -LiteralPath $Backup189).Length -gt 2GB -or (Get-Hash181 $Backup189) -ine $BackupSHA256){
        throw 'The selected backup has changed.'
    }
}
Confirm-Path181 $home181 -Folder
Confirm-Path181 $startup181 -Folder
Confirm-Path181 $install -Folder
if($home181.Substring(0,3) -ine $startup181.Substring(0,3)){throw 'Startup and installation must be on the same volume'}
if($lab){
    Confirm-Path181 "$home181\owner.txt"
    if([IO.File]::ReadAllText("$home181\owner.txt") -cne $Trial){throw 'Not an upgrade test'}
}
$shell=New-Object -ComObject WScript.Shell
if($Action -eq 'Check'){
    $plan=@(New-Plan181)
    $server=Get-Server181
    return [pscustomobject]@{State='Ready';Controller=Select-Bridge181;Stream=[bool]$server;Files=$plan.Count;Panels=@($plan|Where-Object slot -In $panels181).Count;Bridges=@($plan|Where-Object slot -In @($bridge181,'External')).Count;Tray=(Test-Path -LiteralPath $tray)}
}
if(Test-Path -LiteralPath $txn){Confirm-Path181 $txn -Folder}
$lockPath="$home181\LumaUpgrade181.lock"
if(Test-Path -LiteralPath $lockPath){Confirm-Path181 $lockPath}
$lock=[IO.File]::Open($lockPath,'OpenOrCreate','ReadWrite','None')
try{
    if(Test-Path -LiteralPath $journal){
        $state=Restore-Files181 ($Action -ne 'Restore')
        # A repeat request after an interruption only completes recovery.
        # Start a fresh attempt on the next explicit Apply, keeping backups.
        if($Action -ne 'Apply' -or $state -ne 'Original'){return $state}
    }
    if($Action -ne 'Apply'){return 'Untouched'}
    Confirm-Stopped181
    $files=@(New-Plan181)
    $selectedBridge=Select-Bridge181
    $startedBridge=$null
    $server=Get-Server181
    if(Test-Path -LiteralPath $txn){
        Confirm-Path181 $txn -Folder
        $archive="$home181\LumaUpgrade181-"+[guid]::NewGuid().ToString('N')
        [IO.Directory]::Move($txn,$archive)
    }
    [void](New-Item -ItemType Directory -Path $txn)
    $stage="$txn\staged"
    [void](New-Item -ItemType Directory -Path $stage)
    foreach($i in 0..($files.Count-1)){
        $row=$files[$i]
        if($row.before){
            [IO.File]::Copy($slots[$row.slot],"$txn\before-$i")
            if((Get-Hash181 "$txn\before-$i") -ne $row.before){throw 'Backup verification failed'}
        }
        if($row.slot -eq 'Tray'){continue}
        if($row.slot -eq 'Console'){
            $next="$txn\native.lnk"
            $link=$shell.CreateShortcut($next)
            $link.TargetPath=$desktop181
            $link.WorkingDirectory=$install
            $link.Arguments='--biblioteca-luma'
            $link.Description='Luma · Biblioteca'
            $link.Save()
            $row.after=Get-Hash181 $next
            [IO.File]::Copy($next,"$txn\after-$i")
        }else{
            $source=if($row.slot -eq 'External'){$bridge181}else{$row.slot}
            [IO.File]::Copy("$Payload\$source","$txn\after-$i")
            if($row.slot -in $fixed -and !$row.slot.Contains('\')){[IO.File]::Copy("$txn\after-$i","$stage\$source")}
        }
        if((Get-Hash181 "$txn\after-$i") -ne $row.after){throw 'Candidate changed during staging'}
    }
    $hadProfile=New-Profile181 $stage
    $record=[ordered]@{version=181;stream181=$server;root=$install;legacy=Get-Hash181 $legacy;files=$files;profile=$hadProfile;marker=Get-Hash181 "$stage\Preview\created181.txt"}
    Save-Record181 $journal ($record|ConvertTo-Json -Depth 5 -Compress)
    $child=$null
    try{
        Confirm-Stopped181
        Confirm-Startup181
        if($hadProfile){
            Confirm-Path181 "$stage\Preview" -Folder
            Confirm-Path181 $install -Folder
            [IO.Directory]::Move("$stage\Preview","$install\Preview")
        }
        foreach($i in 0..($files.Count-1)){Set-File181 $i $files[$i] $false}
        if(Test-Path -LiteralPath $tray){throw 'Duplicate tray startup during upgrade'}
        $child=Start-Checked181
        foreach($r in $files){if((Get-Hash181 $slots[$r.slot]) -ne $r.after){throw 'Candidate changed after launch'}}
        if($server){
            $trusted=$Expected['Luma.exe']
            if((Invoke-Server181 Apply $server $trusted) -notin 'Native','Applied' -or
               (Invoke-Server181 Inspect $server $trusted).Status -ne 'Native'){throw 'Streaming transition was not verified'}
        }
        $startedBridge=Start-Bridge181 $selectedBridge
        Save-Record181 $verified (Get-Hash181 $journal)
        if($startedBridge){$startedBridge.Dispose();$startedBridge=$null}
        if($lab){Stop-Checked181 $child}else{$child.Dispose()}
        $child=$null
        return 'Verified'
    }catch{
        if($startedBridge){
            try{
                if(!$startedBridge.HasExited -and $startedBridge.Path -ieq $slots[$selectedBridge]){
                    $startedBridge.Kill()
                    if(!$startedBridge.WaitForExit(5000)){throw 'The new controller process has not released its files'}
                }
            }finally{$startedBridge.Dispose()}
        }
        Stop-Checked181 $child
        [void](Restore-Files181 $false)
        throw
    }
}finally{$lock.Dispose()}
