#requires -Version 7.2
<#
.SYNOPSIS
Offline migration rehearsal on a private desktop. Use a previously verified
build\candidate-179\<Candidate> and the trusted SHA-256 of upgrade-181.json.
.DESCRIPTION
Clones only local migration inputs. No Start menu / Startup of the current
user, no hardware, shell activation, store clients, games or server. Uses the
user's DPAPI context, actual cover and achievement sources read-only. This is
a simulated profile, not a second Windows account or a live installer test.
The two renderer passes use the candidate's WPF resources in check mode.
PosterCache, when supplied, must be a path below build, relative to build.
Use a dedicated cache containing just the Xbox posters absent from the source.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('\A[0-9a-f]{12}\z')][string]$Candidate,
    [Parameter(Mandatory)][ValidatePattern('\A[0-9a-f]{64}\z')][string]$ManifestSHA256,
    [ValidatePattern('\A[a-z0-9_-]+(?:\\[a-z0-9_-]+)*\z')][string]$PosterCache,
    [switch]$LibraryDetails,
    [switch]$ClientAwards,
    [string]$Backup189,
    [ValidatePattern('\A[0-9a-f]{64}\z')][string]$BackupSHA256,
    [ValidatePattern('\A[0-9a-f]{32}\z')][string]$Trial
)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
if(!$IsWindows -or ![Environment]::Is64BitProcess){throw 'Requires Windows and PowerShell 7 x64'}
$repo=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$source="$repo\build\candidate-179\$Candidate"
$manifest="$source\upgrade-181.json"
$worker=$PSBoundParameters.ContainsKey('Trial')
if(!$worker){$Trial=[guid]::NewGuid().ToString('N')}
$tree="$repo\build\upgrade-181"
$base="$tree\$Trial"
$desktop="LumaTrial182$Trial"

function Confirm-Local182([string]$Path){
    if($Path -notmatch '\A[A-Za-z]:\\' -or $Path -ine [IO.Path]::GetFullPath($Path) -or
       [IO.DriveInfo]::new($Path.Substring(0,3)).DriveType -ne 'Fixed'){throw 'Expected a local fixed drive'}
    $entry=Get-Item -LiteralPath $Path -Force
    if($entry.FullName -ine $Path -or (!$entry.PSIsContainer -and $entry.LinkType)){throw 'Unexpected file link'}
    while($entry){
        if($entry.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Refusing a redirected path'}
        $entry=if($entry -is [IO.FileInfo]){$entry.Directory}else{$entry.Parent}
    }
}
function Hash182([string]$Path){
    Confirm-Local182 $Path
    (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash
}
function Copy-Checked182([string]$File,[string]$To,[string]$Digest){
    $before=Hash182 $File
    if($Digest -and $Digest -ine $before){throw 'Unverified input'}
    [void][IO.Directory]::CreateDirectory((Split-Path -LiteralPath $To))
    [IO.File]::Copy($File,$To)
    if((Hash182 $To) -ine $before -or (Hash182 $File) -ine $before){throw 'Source changed during rehearsal'}
}
if((Hash182 $manifest) -ine $ManifestSHA256){throw 'Check the trusted manifest digest'}
if([bool]$Backup189 -ne [bool]$BackupSHA256 -or
   ($Backup189 -and ($LibraryDetails -or $ClientAwards -or $PosterCache -or
    $Backup189 -notmatch '\A[A-Za-z]:\\[^"\r\n]+\.lumacatalog\z' -or (Hash182 $Backup189) -ine $BackupSHA256))){
    throw 'Invalid standalone recovery parameters.'
}
$native=@'
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
public static class Desktop182 {
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct Startup {
        public int size;
        public string reserved,desktop,title;
        public int x,y,w,h,cols,rows,fill,flags;
        public short show,extra;
        public IntPtr bytes,input,output,error;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Child { public IntPtr process,thread; public int pid,tid; }
    [DllImport("user32",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern IntPtr CreateDesktop(string name,string device,IntPtr mode,int flags,uint access,IntPtr security);
    [DllImport("user32")] static extern bool CloseDesktop(IntPtr desktop);
    [DllImport("user32")] static extern IntPtr GetThreadDesktop(uint tid);
    [DllImport("user32",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern bool GetUserObjectInformation(IntPtr handle,int which,StringBuilder value,int bytes,out int count);
    [DllImport("kernel32")] static extern uint GetCurrentThreadId();
    [DllImport("kernel32",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern bool CreateProcess(string app,StringBuilder cmd,IntPtr proc,IntPtr thread,bool inherit,uint flags,
        IntPtr env,string cwd,ref Startup start,out Child child);
    [DllImport("kernel32")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32")] static extern uint WaitForSingleObject(IntPtr h,uint ms);
    [DllImport("kernel32")] static extern bool GetExitCodeProcess(IntPtr h,out int code);
    public static string Current(){
        int size; var name=new StringBuilder(256);
        if(!GetUserObjectInformation(GetThreadDesktop(GetCurrentThreadId()),2,name,512,out size))throw new Win32Exception();
        return name.ToString();
    }
    public static int Run(string name,string exe,string cmd,string cwd){
        var desktop=CreateDesktop(name,null,IntPtr.Zero,0,0x000F01FF,IntPtr.Zero);
        if(desktop==IntPtr.Zero)throw new Win32Exception();
        try{
            var start=new Startup{size=Marshal.SizeOf(typeof(Startup)),desktop=name};
            Child child; int code;
            if(!CreateProcess(exe,new StringBuilder("\""+exe+"\" "+cmd),IntPtr.Zero,IntPtr.Zero,false,
                0x08000000,IntPtr.Zero,cwd,ref start,out child))throw new Win32Exception();
            try{
                if(WaitForSingleObject(child.process,1200000)!=0||!GetExitCodeProcess(child.process,out code))
                    throw new TimeoutException("Rehearsal did not finish. Keeping trial data.");
                return code;
            }finally{CloseHandle(child.thread);CloseHandle(child.process);}
        }finally{CloseDesktop(desktop);}
    }
}
'@
if(!('Desktop182' -as [type])){Add-Type -TypeDefinition $native}
if(!$worker){
    Confirm-Local182 "$repo\build"
    if(!(Test-Path -LiteralPath $tree)){[void][IO.Directory]::CreateDirectory($tree)}
    Confirm-Local182 $tree
    [void](New-Item -ItemType Directory -Path $base)
    [IO.File]::WriteAllText("$base\owner.txt",$Trial)
    $cmd='-NoLogo -NoProfile -NonInteractive -File "'+$PSCommandPath+'" -Trial '+$Trial+' -Candidate '+$Candidate+' -ManifestSHA256 '+$ManifestSHA256
    if($LibraryDetails){$cmd+=' -LibraryDetails'}
    if($ClientAwards){$cmd+=' -ClientAwards'}
    if($PosterCache){$cmd+=' -PosterCache '+$PosterCache}
    if($Backup189){$cmd+=' -Backup189 "'+$Backup189+'" -BackupSHA256 '+$BackupSHA256}
    $exitCode=[Desktop182]::Run($desktop,"$PSHOME\pwsh.exe",$cmd,$base)
    try{
        if(Test-Path -LiteralPath "$base\result.txt"){Get-Content -LiteralPath "$base\result.txt"}
        if($exitCode -ne 0 -or !(Test-Path -LiteralPath "$base\done.txt")){throw "Cutover rehearsal failed ($exitCode)"}
    }finally{
        # Only the disposable copy just created here may be removed.
        Confirm-Local182 $base
        if([IO.Path]::GetFullPath($base) -cne "$repo\build\upgrade-181\$Trial" -or
           [IO.File]::ReadAllText("$base\owner.txt") -cne $Trial -or
           (Get-ChildItem -LiteralPath $base -Recurse -Force -Attributes ReparsePoint | Select-Object -First 1)){
            throw 'Unexpected trial path, leaving it untouched'
        }
        Remove-Item -LiteralPath $base -Recurse -Force
    }
    return
}
if([Desktop182]::Current() -cne $desktop -or [IO.File]::ReadAllText("$base\owner.txt") -cne $Trial){
    throw 'The private desktop and trial marker must agree'
}
Confirm-Local182 $base
function Report182([string]$Line){[IO.File]::AppendAllText("$base\result.txt",$Line+[Environment]::NewLine)}
try{
    $app="$base\LumaPC"
    $startup="$base\Startup"
    $external="$base\ManbaConsola"
    $payload="$base\Payload"
    $cfg="$base\Stream\config"
    $local=[Environment]::GetFolderPath('LocalApplicationData')
    $live="$local\LumaPC"
    $scratch="$base\Scratch"
    foreach($folder in $app,"$app\Licencias",$startup,$external,$payload,$cfg,$scratch){
        [void][IO.Directory]::CreateDirectory($folder)
    }
    $env:TEMP=$env:TMP=$scratch
    $expected=Get-Content -LiteralPath $manifest -Raw|ConvertFrom-Json -AsHashtable
    if((Hash182 $manifest) -ine $ManifestSHA256){throw 'Changed payload manifest'}
    $binaryFiles='Luma.exe LumaUpdate.exe SharpDX.dll SharpDX.Direct3D11.dll SharpDX.DXGI.dll NAudio.dll QRCoder.dll Microsoft.Web.WebView2.Core.dll Microsoft.Web.WebView2.Wpf.dll WebView2Loader.dll Licencias\WebView2.LICENSE.txt Licencias\WebView2.NOTICE.txt'.Split(' ')
    $panels='Modules\Stream110.ps1','Modules\Stream110Panel.ps1','Modules\Saves110.ps1'
    $bridge='Controller\ManbaConsola.exe','Controller\SDL3.dll','Controller\ViGEmClient.dll'
    $allowed=$binaryFiles+$panels+$bridge
    foreach($file in $allowed){
        if($expected[$file] -notmatch '\A[0-9a-f]{64}\z'){throw 'Missing verified component'}
        Copy-Checked182 "$source\Payload\$file" "$payload\$file" $expected[$file]
    }
    $profiles='Hub\Local\biblioteca-local159.json','Hub\Local\jugador-activo160.txt','Hub\Local\jugador-2-160.json','Hub\Local\jugador-3-160.json','Hub\Local\jugador-4-160.json'
    $exports='Integraciones\Playnite\LumaInicio.exe','Console\library.json','Console\players120.json','Modules\emulators.json'
    if($Backup189){
        $profiles=@()
        $exports=@('Integraciones\Playnite\LumaInicio.exe')
    }
    foreach($file in $allowed+$profiles+$exports){
        if(Test-Path -LiteralPath "$live\$file"){Copy-Checked182 "$live\$file" "$app\$file"}
    }
    foreach($file in 'ManbaConsola.exe','SDL3.dll','ViGEmClient.dll'){
        Copy-Checked182 "$local\ManbaConsola\$file" "$external\$file"
    }
    # The games exported without a cover can still have module-local art.
    # Copy only the exact cover names permitted by NativeEmu159, never game
    # binaries, ROM directories, saves, key material, firmware or credentials.
    $emuImages=0
    $emuIndex="$app\Modules\emulators.json"
    if(Test-Path -LiteralPath $emuIndex){
        if((Get-Item -LiteralPath $emuIndex).Length -gt 8MB){throw 'Oversized emulator index'}
        $games=(Get-Content -LiteralPath $emuIndex -Raw | ConvertFrom-Json -Depth 20).games
        if($games.Count -gt 10000){throw 'Oversized emulator list'}
        $coverBudget=512MB
        foreach($row in $games){
            if(!$row.PSObject.Properties['cover'] -or !$row.cover){continue}
            $leaf=[IO.Path]::GetFileName($row.cover)
            if($row.id -cnotmatch '\A[a-z0-9]+_[a-f0-9]{24}\z' -or $row.id.Length -gt 36 -or
               $leaf -notmatch ('\A'+[regex]::Escape($row.id)+'(?:\.catalog|\.[0-9a-f]{24}\.generated)?\.(?:png|jpe?g)\z') -or
               $row.cover -ine "$live\Modules\EmuData\Covers\$leaf"){throw 'Unexpected local emulator cover reference'}
            Confirm-Local182 $row.cover
            $length=(Get-Item -LiteralPath $row.cover).Length
            $coverBudget-=$length
            if($length -gt 24MB -or $coverBudget -lt 0){throw 'Emulator image budget exceeded'}
            Copy-Checked182 $row.cover "$app\Modules\EmuData\Covers\$leaf"
            $emuImages++
        }
    }
    # Only the three shortcuts of the synthetic account and a synthetic host.
    $shell=New-Object -ComObject WScript.Shell
    function Link182([string]$Name,[string]$Path,[string]$Arguments){
        Confirm-Local182 $Path
        $link=$shell.CreateShortcut("$startup\$Name.lnk")
        $link.TargetPath=$Path
        $link.WorkingDirectory=Split-Path -LiteralPath $Path
        $link.Arguments=$Arguments
        $link.Save()
    }
    Link182 'Luma Consola' "$app\Integraciones\Playnite\LumaInicio.exe" '--inicio'
    Link182 'Luma RGB' "$app\Luma.exe" '--bandeja'
    Link182 'Manba Consola' "$external\ManbaConsola.exe" ''
    $dir="$local\Playnite"
    $uuid='01234567-89ab-cdef-8123-887766554433'
    $slot=[ordered]@{name='Playnite';uuid=$uuid;cmd='';'working-dir'=$dir;'image-path'='playnite_boxart.png'
        detached=@('"'+$dir+'\Playnite.FullscreenApp.exe" --startfullscreen --hidesplashscreen')
        'allow-client-commands'=$false;elevated=$false}
    $other=[ordered]@{name='Otro';uuid='01600000-aaaa-1111-0099-123456789abc';cmd='keep';extra=@('ø',2,3)}
    $fixture=ConvertTo-Json -Depth 12 -InputObject ([ordered]@{apps=@($other,$slot);env=@{custom='keep'};other=3})
    [IO.File]::WriteAllText("$cfg\apps.json",$fixture)
    [IO.File]::WriteAllText("$cfg\sunshine.conf",'file_apps = "./apps.json" # default')
    Report182 'PASS private desktop, isolated Startup and local copies (no shell or bridge started)'
    # Rehearse the renderer using its real XAML and native data layer. Never
    # run Main --biblioteca-luma in a shared login session. That would signal
    # the live tray even on a second desktop.
    $probeSource=$native+[Environment]::NewLine+@'
public static class Probe182 {
    const System.Reflection.BindingFlags Static=System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic;
    [STAThread] public static int Main(string[] args){
        string root=AppDomain.CurrentDomain.BaseDirectory;
        var trial=System.IO.Directory.GetParent(root.TrimEnd('\\'));
        Guid id;
        if(!Guid.TryParseExact(trial.Name,"N",out id)||Desktop182.Current()!="LumaTrial182"+trial.Name||
           args.Length!=1||args[0]!="--biblioteca-luma")return 8;
        string report=System.IO.Path.Combine(trial.FullName,"renderer.txt");
        try{
            System.Windows.Media.RenderOptions.ProcessRenderMode=System.Windows.Interop.RenderMode.SoftwareOnly;
            var asm=System.Reflection.Assembly.LoadFrom(System.IO.Path.Combine(root,"Luma.exe"));
            string profile=System.IO.Path.Combine(root,"Preview");
            var host=asm.GetType("ClassicHost",true);
            var archive=asm.GetType("ClassicArchive",true);
            host.GetField("labProfileHome",Static).SetValue(null,profile);
            archive.GetMethod("Load",Static).Invoke(null,null);
            var rows=(System.Collections.IDictionary)archive.GetField("records",Static).GetValue(null);
            if(rows.Count<1||host.GetMethod("TrayOrder",Static).Invoke(null,null)==null)return 9;
            var fields=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
            int emu=0;
            string covers=System.IO.Path.Combine(root,@"Modules\EmuData\Covers");
            if(System.IO.Directory.Exists(covers)){
                var read=asm.GetType("ClassicArt",true).GetMethod("Read",Static);
                foreach(string file in System.IO.Directory.EnumerateFiles(covers)){
                    string key="emu_"+System.IO.Path.GetFileName(file).Split('.')[0];
                    if(!rows.Contains(key)||read.Invoke(null,new object[]{file,"thumbnail"})==null)return 11;
                    emu++;
                }
            }
            using(var engine=(IDisposable)Activator.CreateInstance(host,fields,null,new object[]{true},null)){
                var rootView=(System.Windows.Controls.Grid)host.GetField("surface",fields).GetValue(engine);
                foreach(var name in new[]{"NativeSky","NativeCategories","LumaShelf131","PART_ButtonPlay","Details","Collection"})
                    if(rootView.FindName(name)==null)throw new Exception("Missing view");
                var shell=new System.Windows.Window{Width=1280,Height=720,ShowActivated=false,ShowInTaskbar=false,
                    Title="Luma · Biblioteca",Content=rootView};
                var timeout=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(18)};
                timeout.Tick+=delegate{timeout.Stop();shell.Close();};
                shell.Loaded+=delegate{
                    if(rootView.ActualHeight<1||rootView.ActualWidth<1)throw new Exception("Missing layout");
                    System.IO.File.WriteAllText(report,"Native WPF + player + art index: "+rows.Count+" emu="+emu);
                };
                timeout.Start();
                shell.ShowDialog();
                timeout.Stop();
            }
            return 0;
        }catch(Exception error){
            var e=error.GetBaseException();
            System.IO.File.WriteAllText(report,"Failed: "+e.GetType().Name+" at "+e.TargetSite.Name);
            return 10;
        }
    }
}
'@
    $fw="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
    [IO.File]::WriteAllText("$scratch\Probe182.cs",$probeSource)
    $probe="$app\Probe182.exe"
    $compileLog=& "$fw\csc.exe" /nologo /platform:x64 /target:winexe /codepage:65001 "/out:$probe" "/r:$fw\WPF\WindowsBase.dll" "/r:$fw\WPF\PresentationCore.dll" "/r:$fw\WPF\PresentationFramework.dll" "/r:$fw\System.Xaml.dll" "$scratch\Probe182.cs"
    if($LASTEXITCODE -ne 0){throw ('Probe compiler: '+($compileLog -join ' '))}
    $offlineHash=Hash182 $probe
    $args182=@{Trial=$Trial;Payload=$payload;Expected=$expected;OfflineProbe182=$offlineHash}
    $posters=@{}
    if($PosterCache){
        $cache="$repo\build\$PosterCache"
        Confirm-Local182 $cache
        $args182.PosterCache="$base\Posters"
        foreach($poster in Get-ChildItem -LiteralPath $cache -Filter '*.jpg' -File){
            if($poster.Name -cnotmatch '\Axbox_[0-9a-f]{32}\.jpg\z' -or $poster.Length -gt 4MB -or
               $posters.Count -ge 200){throw 'Invalid or oversized poster cache'}
            $hash=Hash182 $poster.FullName
            Copy-Checked182 $poster.FullName "$base\Posters\$($poster.Name)" $hash
            $key=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($poster.BaseName)))
            $posters[$key.Substring(0,32)]=$hash
        }
        if(!$posters.Count){throw 'No eligible local posters'}
    }
    $cutover="$repo\integrations\native\Cutover181.ps1"
    $catalog="$repo\integrations\native\Catalog181.ps1"
    $before=@{}
    foreach($file in Get-ChildItem -LiteralPath $app,$external,$startup,$cfg -File -Recurse){
        $before[$file.FullName]=Hash182 $file.FullName
    }
    if($LibraryDetails){$args182.LibraryDetails=$true}
    if($ClientAwards){$args182.ClientAwards=$true}
    if($Backup189){
        $args182.Backup189=$Backup189
        $args182.BackupSHA256='0'*64
        $failed=$false
        try{[void](& $cutover @args182 -Action Check)}catch{if($_.Exception.Message -eq 'The selected backup has changed.'){$failed=$true}else{throw}}
        if(!$failed -or (Test-Path -LiteralPath "$base\LumaUpgrade181") -or (Test-Path -LiteralPath "$app\Preview")){throw 'Unpinned backup was accepted.'}
        $args182.BackupSHA256=$BackupSHA256
        Report182 'PASS rejected changed archive before editing the installation'
        Report182 'PASS native backup only, no exported catalogue, player files or emulator index supplied'
    }
    $plan=& $cutover @args182 -Action Check
    if($plan.State -cne 'Ready' -or $plan.Panels -ne 3 -or $plan.Bridges -ne 2 -or
        !$plan.Tray -or !$plan.Stream -or $plan.Controller -cne 'External'){throw 'Plan differs from expected installation'}
    Report182 ("PASS complete plan: {0} files, {1} panels, {2} bridge paths" -f $plan.Files,$plan.Panels,$plan.Bridges)
    $renderer="$base\renderer.txt"
    foreach($pass in 1,2){
        [IO.File]::WriteAllText($renderer,'')
        $state=& $cutover @args182 -Action Apply
        $link=$shell.CreateShortcut("$startup\Luma Consola.lnk")
        if($state -cne 'Verified' -or $link.TargetPath -ine "$app\Luma.exe" -or $link.Arguments -cne '--biblioteca-luma' -or
           (Test-Path -LiteralPath "$startup\Luma RGB.lnk")){throw 'Legacy startup remains'}
        foreach($file in $allowed){
            if((Hash182 "$app\$file") -ine $expected[$file]){throw 'Unverified installed component'}
        }
        if((Hash182 "$external\ManbaConsola.exe") -ine $expected['Controller\ManbaConsola.exe']){throw 'External bridge differs'}
        $apps=Get-Content -LiteralPath "$cfg\apps.json" -Raw |ConvertFrom-Json
        if($apps.apps.Count -ne 2 -or $apps.apps[0].cmd -cne 'keep' -or $apps.apps[1].uuid -cne $uuid -or
           $apps.apps[1].detached[0] -cne ('"'+$app+'\Luma.exe" --biblioteca-luma')){throw 'Invalid local stream command'}
        $status=& $catalog -StageRoot $app -VerifyOnly
        if($status -notmatch 'identities=(\d+) '){throw 'Unverified identities'}
        $rows=[int]$Matches[1]
        if([IO.File]::ReadAllText($renderer) -cne "Native WPF + player + art index: $rows emu=$emuImages"){throw 'WPF did not load every transferred record'}
        if($emuImages){Report182 "PASS module-local covers matched to emulator IDs and decoded by the native renderer: $emuImages"}
        foreach($id in $posters.Keys){
            if(!(Test-Path -LiteralPath "$app\Preview\Art\$id.image") -or
               (Hash182 "$app\Preview\Art\$id.image") -ine $posters[$id]){throw 'Expected Xbox image missing or changed'}
        }
        if($posters.Count){Report182 ("PASS retained Xbox image hashes: "+$posters.Count)}
        Report182 "Run $pass · $status"
        Report182 'PASS WPF on private desktop, player and index loaded, shortcuts, files, controller hashes, offline stream entry'
        if((& $cutover -Action Recover -Trial $Trial) -cne 'Verified'){throw 'Recovery rejected committed state'}
        $undo='Restore'
        if($pass -eq 1){
            [IO.File]::Move("$base\LumaUpgrade181\verified.txt","$scratch\interrupt.txt")
            $undo='Recover'
        }
        if((& $cutover -Action $undo -Trial $Trial) -cne 'Restored'){throw 'Previous state was not restored'}
        if((Test-Path -LiteralPath "$app\Preview") -or !(Test-Path -LiteralPath "$base\LumaUpgrade181\retained-profile\players.json")){
            throw 'Rollback misplaced profile data'
        }
        foreach($file in $before.Keys){
            if((Hash182 $file) -ine $before[$file]){throw 'Rollback did not restore original bytes'}
        }
        foreach($file in Get-ChildItem -LiteralPath $app,$external,$startup -File -Recurse){
            if(!$before.ContainsKey($file.FullName)){throw 'Rollback left an unexpected component'}
        }
        Report182 "PASS $undo · exact original hashes restored and native profile retained"
    }
    [IO.File]::WriteAllText("$base\done.txt",'pass')
}catch{
    # Aggregates and diagnostics only. Never dump library records or profile data.
    $where=$_.InvocationInfo.ScriptLineNumber
    $why=$_.Exception.Message.Replace($base,'<trial>').Replace($repo,'<repo>').Replace($env:USERPROFILE,'<user>')
    Report182 ("FAIL line $where · $why")
    if(Test-Path -LiteralPath "$base\renderer.txt"){Report182 ([IO.File]::ReadAllText("$base\renderer.txt"))}
    exit 1
}
