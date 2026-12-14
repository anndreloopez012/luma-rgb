#requires -Version 5.1
# ExerciseOwnSession starts a disposable, silent WASAPI test app. It sets and
# verifies only that app's Windows output preferences, restoring them on exit.
[CmdletBinding()]
param([switch]$ExerciseOwnSession)
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
$stage=Join-Path ([IO.Path]::GetTempPath()) ('luma-approute-'+[guid]::NewGuid().ToString('N'))
$test=@'
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Diagnostics;
using System.Collections.Generic;
using NAudio.CoreAudioApi;
using NAudio.Wave;

class RouteCheck113 {
    static int checkedCount;
    static void Check(bool condition,string name) {
        if(!condition) throw new InvalidOperationException(name);
        checkedCount++;
    }
    static int Child(string token) {
        using(var ready=EventWaitHandle.OpenExisting(token+"-ready"))
        using(var pause=EventWaitHandle.OpenExisting(token+"-pause"))
        using(var stop=EventWaitHandle.OpenExisting(token+"-stop"))
        using(var devices=new MMDeviceEnumerator())
        using(var dev=devices.GetDefaultAudioEndpoint(DataFlow.Render,Role.Multimedia))
        using(var stream=dev.AudioClient){
            stream.Initialize(AudioClientShareMode.Shared,(AudioClientStreamFlags)0,900000,0,stream.MixFormat,Guid.NewGuid());
            var writer=stream.AudioRenderClient;
            int frames=stream.BufferSize;
            writer.GetBuffer(frames);
            writer.ReleaseBuffer(frames,AudioClientBufferFlags.Silent);
            stream.Start();
            ready.Set();
            int action=WaitHandle.WaitAny(new WaitHandle[]{pause,stop},30000);
            stream.Stop();
            if(action==0)stop.WaitOne(30000);
        }
        return 0;
    }
    static AppAudio113.App Find(string id,bool active) {
        for(int i=0;i<26;i++){
            var row=AppAudio113.List().FirstOrDefault(a=>a.key==id);
            if(row!=null&&row.active==active)return row;
            Thread.Sleep(90);
        }
        return null;
    }
    static int WithStream() {
        string token=@"Local\LumaRouteTest"+Guid.NewGuid().ToString("N");
        string exe=typeof(RouteCheck113).Assembly.Location;
        string key=AppAudio113.KeyFor("win32:"+exe);
        using(var ready=new EventWaitHandle(false,EventResetMode.ManualReset,token+"-ready"))
        using(var pause=new EventWaitHandle(false,EventResetMode.ManualReset,token+"-pause"))
        using(var stop=new EventWaitHandle(false,EventResetMode.ManualReset,token+"-stop"))
        using(var proc=Process.Start(new ProcessStartInfo(exe,"stream "+token) {
            UseShellExecute=false,WindowStyle=ProcessWindowStyle.Hidden,CreateNoWindow=true
        })){
            var initial=new Dictionary<string,string[]>();
            try {
                Check(ready.WaitOne(9000),"silent test session startup");
                var before=Find(key,true);
                Check(before!=null&&before.name==Path.GetFileNameWithoutExtension(exe)&&before.sessions>=1,"group active stream");
                Check(before.supported&&before.current.Length>0,"route support");
                Check(before.roles.All(r=>r==""),"test app had a previous route");
                initial.Add(key,before.roles);
                string chosen=before.current;
                using(var devices=new MMDeviceEnumerator()) {
                    foreach(var output in devices.EnumerateAudioEndPoints(DataFlow.Render,DeviceState.Active))
                        using(output)if(!String.Equals(output.ID,before.current,StringComparison.OrdinalIgnoreCase))
                            chosen=output.ID;
                }
                var disconnected=AppAudio113.Apply(key,"missing-test-output");
                Check(disconnected.ok&&disconnected.pending,"unavailable endpoint stays pending");
                var pinned=AppAudio113.Apply(key,chosen);
                Check(pinned.ok&&!pinned.pending,"verify per-app assignment");
                var same=AppAudio113.Apply(key,chosen);
                Check(same.ok&&!same.pending,"idempotent role assignment");
                var after=Find(key,true);
                Check(after!=null&&after.roles.All(r=>r==chosen)&&after.endpoint==chosen,"three-role readback");
                var worker=new System.Threading.Tasks.Task<AppAudio113.App>(()=>Find(key,true));
                worker.Start();
                Check(worker.Wait(5000)&&worker.Result!=null&&worker.Result.endpoint==chosen,"read on a background thread");
                var split=AppAudio113.RestoreProfile(new Dictionary<string,string[]>{
                    {key,new[]{"",before.current,""}}
                });
                Check(split.ok&&!split.pending,"role-specific routing");
                after=Find(key,true);
                Check(after!=null&&after.roles.SequenceEqual(new[]{"",before.current,""}),"role-specific readback");
                var clear=AppAudio113.Apply(key,"");
                Check(clear.ok&&!clear.pending,"clear only this application");
                pause.Set();
                var paused=Find(key,false);
                Check(paused!=null&&paused.supported&&paused.roles.All(s=>s==""),"inactive session remains visible");
            } finally {
                try{
                    if(initial.Count!=0){
                        var reset=AppAudio113.RestoreProfile(initial);
                        Check(reset.ok&&!reset.pending,"restore initial policy");
                    }
                }finally{
                    stop.Set();
                    Check(proc.WaitForExit(4000),"silent stream stopped");
                }
            }
        }
        var closed=AppAudio113.Apply(key,"");
        Check(closed.ok&&closed.pending,"closed app stays pending");
        return 0;
    }
    [STAThread]
    public static int Main(string[] args) {
        try{
            if(args.Length==2&&args[0]=="stream")return Child(args[1]);
            string app=AppAudio113.KeyFor(@"win32:C:\Demo\Game.exe");
            Check(app.Length==64&&app==AppAudio113.KeyFor(@"WIN32:c:\demo\game.EXE"),"stable key");
            Check(app!=AppAudio113.KeyFor(@"win32:D:\Demo\Game.exe"),"distinct path");
            Check(!AppAudio113.Apply("pid:1","").ok,"no PID targeting");
            Check(!AppAudio113.Apply(app,null).ok,"missing endpoint is not a reset");
            Check(!AppAudio113.Apply(app,"a\nb").ok,"reject control characters");
            Check(!AppAudio113.RestoreProfile(new Dictionary<string,string[]>{{app,new[]{"",""}}}).ok,"validate role count");
            Check(AppAudio113.ApplyProfile(new Dictionary<string,string>()).ok,"empty profile");
            Check(!AppAudio113.ApplyProfile(new Dictionary<string,string>{{app,""},{app.ToUpperInvariant(),""}}).ok,"reject duplicates");
            if(args.Length==1&&args[0]=="live") WithStream();
            Console.WriteLine("PASS app audio | "+checkedCount+" checks | "+(args.Length==1?"silent local WASAPI fixture":"offline"));
            return 0;
        }catch(Exception ex){
            Console.Error.WriteLine(ex.GetType().Name+" "+ex.Message);
            return 1;
        }
    }
}
'@
try{
    [void][IO.Directory]::CreateDirectory($stage)
    $library=Join-Path $repo 'build\NAudio.dll'
    if(![IO.File]::Exists($library)){throw 'Primero compila Luma para preparar NAudio.'}
    Copy-Item -LiteralPath $library -Destination $stage
    $file=Join-Path $stage 'RouteCheck113.cs'
    $exe=Join-Path $stage ('LumaRouteFixture'+[guid]::NewGuid().ToString('N')+'.exe')
    [IO.File]::WriteAllText($file,$test,[Text.UTF8Encoding]::new($true))
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:exe /codepage:65001 /optimize+ "/out:$exe" "/r:$library" "$repo\src\Desktop\AppAudio113.cs" $file
    if($LASTEXITCODE){throw 'No se pudieron compilar las pruebas de audio.'}
    if($ExerciseOwnSession){& $exe live}else{& $exe}
    if($LASTEXITCODE){throw 'No se verificaron todas las preferencias de audio.'}
}finally{
    $dir=[IO.DirectoryInfo]::new($stage)
    if($dir.Exists -and $dir.Parent.FullName.TrimEnd('\') -eq [IO.Path]::GetTempPath().TrimEnd('\') -and $dir.Name -match '^luma-approute-[a-f0-9]{32}$'){
        Remove-Item -LiteralPath $stage -Recurse -Force
    }
}
