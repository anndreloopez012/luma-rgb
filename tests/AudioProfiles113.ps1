#requires -Version 5.1
# Compile the actual profile engine with in-memory audio backends. No NAudio,
# user profiles, Game Bar folder, Windows policy or real playback are accessed.
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$source = Join-Path $PSScriptRoot '..\src\Desktop\AudioProfiles113.cs'
$csc = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $csc)) { $csc = Join-Path $env:windir 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
$engine = [IO.File]::ReadAllText($source)
$marker = $engine.IndexOf('partial class Luz', [StringComparison]::Ordinal)
if ($marker -lt 1) { throw 'No se encontró el límite de la clase AudioProfiles113.' }
$engine = $engine.Substring(0, $marker)
$fixture = @'
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Diagnostics;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using Hub = AudioProfiles113;
using Mirror = MirrorAudio113;
using Mixer = AppAudio113;

internal sealed class MirrorAudio113 : IDisposable {
    internal sealed class Endpoint { public string Id,Name; public bool Default,Console; }
    internal static volatile bool Online=true, FailDefault=false, FailMirror=false;
    internal static volatile string Media="speakers", Home="phones", Copies="";
    internal static Endpoint[] Enumerate() {
        return new[]{"speakers","phones","virtual"}.Where(x=>Online||x!="phones")
            .Select(x=>new Endpoint {Id=x,Name=x=="virtual"?"Steam Streaming Speakers":x,
                Default=x==Media,Console=x==Home}).ToArray();
    }
    internal static bool SetDefault(string id) { return RestoreDefault(id,id); }
    internal static bool RestoreDefault(string media,string console) {
        if(FailDefault)return false;
        Media=media;Home=console;return true;
    }
    internal Dsp115.Link[] Links {get{return new Dsp115.Link[0];}}
    internal void Apply(string main,string[] list,Dsp115.Settings dsp) {
        if(FailMirror){FailMirror=false;throw new InvalidOperationException("Mirror failed");}
        if(list.Contains(main)||list.Any(t=>!Enumerate().Any(e=>e.Id==t)))
            throw new InvalidOperationException("Invalid output");
        Copies=String.Join(",",list);
    }
    internal void Stop() { Copies=""; }
    public void Dispose(){Stop();}
    internal bool Running { get {return Copies!="";} }
    internal int ActiveCount { get {return Running?Copies.Split(',').Length:0;} }
    internal string Status { get {return Running?"Playing":"Idle";} }
}

internal static class AppAudio113 {
    internal sealed class App {
        public string key,name,endpoint;public string[] roles;
        public bool supported=true,active=true;
    }
    internal sealed class Result { public bool ok,pending;public string message=""; }
    internal static readonly string Music=new string('a',64),Chat=new string('b',64);
    internal static readonly string[] Initial={"phones","","speakers"};
    internal static volatile bool ChatOpen=false,MusicOpen=true,Fail=false;
    internal static volatile string[] MusicRoles=Initial.ToArray(),ChatRoles={"","speakers",""};
    internal static App[] List() {
        return new[]{new App{key=Music,name="Music",roles=MusicRoles.ToArray(),endpoint=MusicRoles[1]},
            new App{key=Chat,name="Chat",roles=ChatRoles.ToArray(),endpoint=ChatRoles[1],active=false}}
            .Where(a=>a.key==Chat?ChatOpen:MusicOpen).ToArray();
    }
    internal static Result RestoreProfile(IDictionary<string,string[]> changes) {
        if(Fail){Fail=false;return new Result{ok=false,message="Routes failed"};}
        bool pending=false;
        foreach(var p in changes) {
            if(p.Key==Music&&MusicOpen)MusicRoles=p.Value.ToArray();
            else if(p.Key==Chat&&ChatOpen)ChatRoles=p.Value.ToArray();
            else pending=true;
        }
        return new Result{ok=true,pending=pending,message=pending?"Pending":""};
    }
}

internal static class TestProfiles {
    static int count,barriers;
    static void Check(bool success,string text){
        if(!success)throw new Exception(text);
        count++;
    }
    static void Wait(Func<bool> ready,string name,bool barrier=false){
        var sw=Stopwatch.StartNew();
        while(!ready()){
            if(sw.ElapsedMilliseconds>5500)throw new Exception("Timeout: "+name);
            Thread.Sleep(20);
        }
        if(barrier)barriers++;else count++;
    }
    static void Job(Hub hub,Action submit,string name) {
        Wait(()=>!hub.Busy,name+": idle",true);submit();
        Wait(()=>!hub.Busy,name+": done",true);
    }
    static Hub.Scene NewProfile(string name){
        return new Hub.Scene{id=Guid.NewGuid().ToString("N"),name=name,main="phones",
            targets=new[]{"speakers"},rules=new[]{new Hub.Rule{key=Mixer.Music,name="Music",target="speakers"}}};
    }
    static void Commands(string id){
        long t=DateTime.UtcNow.Ticks,last=0;
        string token;
        Check(Hub.Command(t+" "+id,ref last,t,out token)&&token==id,"widget id");
        Check(!Hub.Command(t+" system",ref last,t,out token),"widget replay");
        foreach(var bad in new[]{"",null,"all", (t+1)+" speakers", (t+1)+" all extra",
            (t+1)+" all\nsystem", (t+1)+" ../../evil", (t+1)+" "+new string('a',96),
            (t+4*TimeSpan.TicksPerSecond)+" all"})
            Check(!Hub.Command(bad,ref last,t,out token)&&last==t,"invalid widget command");
        last=0;
        Check(!Hub.Command((t-13*TimeSpan.TicksPerSecond)+" system",ref last,t,out token),"widget expiration");
        var choices=Hub.Choices(new Hub.Store(),Mirror.Enumerate());
        Check(choices.Length==4&&choices.All(p=>p.main!="virtual"&&!p.targets.Contains("virtual")),"virtual exclusion");
        foreach(var item in choices)
            Check(Hub.Command((++t)+" "+item.id,ref last,t,out token)&&token==item.id,"auto choice");
    }

    static Hub.Store Disk(string file){
        return new JavaScriptSerializer().Deserialize<Hub.Store>(File.ReadAllText(file));
    }
    static void LateApps(string dir,Hub.Scene music,Hub.Scene chat) {
        string path=Path.Combine(dir,"late.json");
        Mixer.ChatOpen=false;
        using(var h=new Hub(path,"")){
            Wait(()=>h.Snapshot.outputs.Length==3,"late scan");
            Job(h,()=>h.Commit(music),"start music");
            Mixer.MusicOpen=false;
            Job(h,()=>h.Commit(chat),"both apps closed");
            Check(h.Snapshot.warning&&Disk(path).defaults.Single().key==Mixer.Music,"keep absent app for deferred reset");
            Mixer.ChatOpen=true;Mixer.MusicOpen=true;h.Refresh();
            Wait(()=>!h.Snapshot.warning&&Mixer.ChatRoles.All(x=>x=="phones")&&
                Mixer.MusicRoles.SequenceEqual(Mixer.Initial),"restore old and adopt new app in single pass");
            Check(Disk(path).defaults.Single().key==Mixer.Chat,"persist ownership change with unchanged count");
            Job(h,()=>h.Select("system"),"late restore");
            Check(Mixer.ChatRoles.SequenceEqual(new[]{"","speakers",""}),"deferred baseline");
            using(var locked=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.None)){
                Job(h,()=>h.Select(music.id),"disk failure");
                Check(h.Snapshot.warning&&h.Snapshot.active=="system"&&Mirror.Media=="speakers"&&
                    Mirror.Home=="phones"&&Mirror.Copies==""&&Mixer.MusicRoles.SequenceEqual(Mixer.Initial),
                    "rollback all if saving fails");
            }
            Check(Disk(path).active=="system"&&Directory.GetFiles(dir,"*.tmp").Length==0,"preserve prior file");
        }
    }
    static void MultiApp(string dir,Hub.Scene music,Hub.Scene chat){
        var profile=music.Copy();
        profile.id=Guid.NewGuid().ToString("N");profile.name="Voz y música";
        profile.rules=music.rules.Concat(chat.rules).ToArray();
        string path=Path.Combine(dir,"multi.json");
        using(var h=new Hub(path,dir)){
            Wait(()=>h.Snapshot.outputs.Length==3,"multi-app scan");
            Job(h,()=>h.Commit(profile),"open multi-app profile");
            Check(!h.Snapshot.warning&&Mixer.MusicRoles.All(x=>x=="speakers")&&
                Mixer.ChatRoles.All(x=>x=="phones"),"separate live and paused app routes");
            Check(Disk(path).defaults.Length==2,"two sets of saved preferences");
            Mirror.Media="speakers";h.Refresh();
            Wait(()=>h.Snapshot.warning&&Mirror.Copies=="","external primary change pauses mirror");
            Check(Mirror.Media=="speakers","do not fight Windows settings");
            Job(h,()=>h.Select(profile.id),"explicit reactivation");
            Check(Mirror.Media=="phones"&&Mirror.Copies=="speakers","recover mirror");
            var edit=profile.Copy();edit.rules=chat.rules;
            Job(h,()=>h.Commit(edit),"edit active");
            Check(h.Snapshot.profiles.Count(s=>s.id==edit.id)==1&&Mixer.MusicRoles.SequenceEqual(Mixer.Initial)&&
                Mixer.ChatRoles.All(x=>x=="phones"),"removed rule restored, retained rule applied");
            var single=h.Snapshot.profiles.Single(s=>s.id.StartsWith("o")&&s.main=="speakers");
            string cmd=Path.Combine(dir,"audio-select113.txt");
            Thread.Sleep(40);File.WriteAllText(cmd,DateTime.UtcNow.Ticks+" "+single.id);h.Refresh();
            Wait(()=>!h.Busy&&h.Snapshot.active==single.id,"Game Bar direct output");
            Check(Mirror.Media=="speakers"&&Mirror.Copies==""&&Mixer.ChatRoles.SequenceEqual(new[]{"","speakers",""}),
                "direct output restores active rules");
            Job(h,()=>h.Select("system"),"end direct");
            Check(Mirror.Home=="phones"&&Mirror.Media=="speakers","system after direct output");
        }
    }
    static void Run(string dir) {
        string path=Path.Combine(dir,"testing.json");
        var p=NewProfile("Salón");
        Commands(p.id);
        p.dsp.bands=Dsp115.Preset(1);p.dsp.trim["speakers"]=17;
        var bad=p.Copy();bad.dsp.bands[0]=13;
        Check(!Hub.Valid(bad)&&p.dsp.Selected==1,"illegal EQ or shallow copy");
        bad=p.Copy();bad.dsp.trim["speakers"]=450;
        Check(!Hub.Valid(bad)&&p.dsp.Delay("speakers")==17,"illegal delay or shallow copy");
        var invalid=p.Copy();invalid.targets=new[]{"phones"};
        Check(!Hub.Valid(invalid),"feedback loop");
        invalid.targets=new[]{"speakers","speakers"};
        Check(!Hub.Valid(invalid),"duplicate targets");
        invalid=p.Copy();invalid.rules=new[]{p.rules[0],p.rules[0]};
        Check(!Hub.Valid(invalid),"duplicate app");
        invalid=p.Copy();invalid.rules[0].roles=new[]{"phones"};
        Check(!Hub.Valid(invalid),"malformed roles length");
        invalid.rules[0].roles=new[]{"phones",null,"speakers"};
        Check(!Hub.Valid(invalid),"malformed roles value");
        invalid.rules[0].roles=Mixer.Initial.ToArray();
        Check(Hub.Valid(invalid),"distinct valid roles");
        var later=p.Copy();later.id=Guid.NewGuid().ToString("N");later.name="Chat";
        later.main="speakers";later.targets=new string[0];
        later.rules=new[]{new Hub.Rule{key=Mixer.Chat,name="Chat",target="phones"}};
        using(var h=new Hub(path,dir)){
            Wait(()=>h.Snapshot.outputs.Length==3,"initial scan");
            Job(h,()=>h.Commit(p),"save");
            Check(!h.Snapshot.warning&&h.Snapshot.active==p.id&&File.Exists(path),"activate saved profile");
            Check(Mirror.Media=="phones"&&Mirror.Home=="phones"&&Mirror.Copies=="speakers","mirror and primary");
            Check(Mixer.MusicRoles.All(x=>x=="speakers"),"three application roles");
            var payload=Hub.Encode(h.Snapshot);
            Check(payload.Contains(p.id+"\tSalón\t")&&!payload.Contains(Mixer.Music),"widget payload");
            Job(h,()=>h.Delete(p.id),"active delete");
            Check(h.Snapshot.warning&&h.Snapshot.profiles.Any(x=>x.id==p.id),"reject active delete");
            Job(h,()=>h.Commit(NewProfile("SALÓN")),"duplicate");
            Check(h.Snapshot.warning&&h.Snapshot.profiles.Count(x=>Hub.Custom(x.id))==1,"reject duplicate");
            Job(h,()=>h.Commit(later),"switch");
            Check(h.Snapshot.active==later.id&&h.Snapshot.warning&&Mirror.Copies=="","unopened app pending");
            Check(Mixer.MusicRoles.SequenceEqual(Mixer.Initial),"restore distinct per-role preferences");
            Mixer.MusicRoles=new[]{"phones","phones","phones"}; // unrelated Windows mixer edit
            Mixer.ChatOpen=true;h.Refresh();
            Wait(()=>!h.Snapshot.warning&&Mixer.ChatRoles.All(x=>x=="phones"),"paused app starts later");
            Check(Mixer.MusicRoles.All(x=>x=="phones"),"pending app does not overwrite unrelated mixer edit");
            Mixer.MusicRoles=Mixer.Initial.ToArray();
            Job(h,()=>h.Select("system"),"system");
            Check(Mirror.Media=="speakers"&&Mirror.Home=="phones","independent global roles");
            Check(Mixer.ChatRoles.SequenceEqual(new[]{"","speakers",""}),"return chat to original");
            string cmd=Path.Combine(dir,"audio-select113.txt");
            Thread.Sleep(40);File.WriteAllText(cmd,DateTime.UtcNow.Ticks+" all");h.Refresh();
            Wait(()=>!h.Busy&&h.Snapshot.active=="all"&&h.Snapshot.playing==1,"Game Bar command from file");
            Check(Mirror.Copies=="phones","only physical targets");
            Check(h.LastSelection=="all","widget is a manual selection");
            Mirror.Online=false;h.Refresh();
            Wait(()=>h.Snapshot.warning&&h.Snapshot.playing==0&&Mirror.Copies=="","unplug");
            Job(h,()=>h.Select(p.id),"missing main");
            Check(h.Snapshot.warning&&h.Snapshot.active=="all","offline profile blocked");
            Mirror.Online=true;h.Refresh();
            Wait(()=>h.Snapshot.playing==1&&Mirror.Copies=="phones"&&!h.Snapshot.warning,"reconnect clears warning");
            Job(h,()=>h.Select("system"),"exit all");
            foreach(var failure in new[]{"default","app","mirror"}){
                Mirror.FailDefault=failure=="default";Mixer.Fail=failure=="app";Mirror.FailMirror=failure=="mirror";
                Job(h,()=>h.Select(p.id),"failure: "+failure);Mirror.FailDefault=false;
                Check(h.Snapshot.warning&&h.Snapshot.active=="system","report "+failure);
                Check(Mirror.Media=="speakers"&&Mirror.Home=="phones"&&Mirror.Copies==""&&
                    Mixer.MusicRoles.SequenceEqual(Mixer.Initial),"rollback "+failure);
            }
            Job(h,()=>h.Select(p.id),"persist");
            Check(h.Snapshot.active==p.id&&!h.Snapshot.warning,"persist before restart");
        }
        using(var h=new Hub(path,"")){
            Wait(()=>h.Snapshot.active==p.id&&h.Snapshot.playing==1,"reload profile and resume mirror");
            Check(h.LastSelection==p.id&&h.Snapshot.profiles.Single(v=>v.id==p.id).dsp.Delay("speakers")==17,"restore manual EQ profile");
            long revision=h.ManualRevision;
            Check(!h.SelectAutomatic("unavailable"),"unknown automatic profile");
            Job(h,()=>Check(h.SelectAutomatic("all"),"automatic profile accepted"),"switch automatically");
            Check(h.LastSelection==p.id&&h.ManualRevision==revision&&h.Snapshot.active=="all","preserve manual selection during automation");
        }
        using(var h=new Hub(path,"")){
            Wait(()=>h.Snapshot.active=="all"&&h.LastSelection==p.id,"recover after game interruption");
            Job(h,()=>Check(h.SelectAutomatic(h.LastSelection),"restore accepted"),"restore previous profile");
            Check(h.Snapshot.active==p.id&&h.ManualRevision==0,"automatic restore not counted as manual");
            Job(h,()=>h.Select(p.id),"manual repeat");
            Check(h.ManualRevision==1&&h.LastSelection==p.id,"manual repeat carries intent");
            Job(h,()=>h.Select("system"),"restore on restart");
            Check(Mixer.MusicRoles.SequenceEqual(Mixer.Initial)&&Mirror.Home=="phones"&&Mirror.Media=="speakers","restore after restart");
            Job(h,()=>h.Delete(p.id),"delete");
            Check(!h.Snapshot.profiles.Any(x=>x.id==p.id),"delete inactive profile");
        }
        LateApps(dir,p,later);
        MultiApp(dir,p,later);
        File.WriteAllText(path,@"{""active"":""all"",""saved"":[{""id"":""aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"",""name"":""Studio"",""main"":""speakers""}]}");
        using(var h=new Hub(path,"")){
            Wait(()=>h.Snapshot.active=="all"&&h.LastSelection=="all","legacy 11.3 manual id");
            Check(h.Snapshot.profiles.Single(v=>v.name=="Studio").dsp.Selected==0,"legacy profile flat");
        }
        File.WriteAllText(path,"{broken");
        using(var h=new Hub(path,"")){
            Wait(()=>h.Snapshot.warning&&h.Snapshot.active=="system","malformed JSON");
            Check(File.ReadAllText(path)=="{broken","no implicit overwrite");
        }
    }
    public static int Main(string[] args){
        try{Run(args[0]);Console.WriteLine("PASS AudioProfiles113 - {0} assertions, {1} worker barriers, isolated devices",count,barriers);return 0;}
        catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}
    }
}
'@
$temp = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\')
$name = 'luma-audio-tests-' + [Guid]::NewGuid().ToString('N')
$stage = [IO.Directory]::CreateDirectory((Join-Path $temp $name))
try {
    $core = Join-Path $stage.FullName 'Core.cs'
    $runner = Join-Path $stage.FullName 'Runner.cs'
    $exe = Join-Path $stage.FullName 'Profiles.exe'
    [IO.File]::WriteAllText($core, $engine, [Text.Encoding]::UTF8)
    [IO.File]::WriteAllText($runner, $fixture, [Text.Encoding]::UTF8)
    $dsp=Join-Path $PSScriptRoot '..\src\Desktop\Dsp115.cs'
    & $csc /nologo /target:exe /langversion:5 /codepage:65001 /r:System.Web.Extensions.dll "/out:$exe" $core $runner $dsp
    if ($LASTEXITCODE) { throw 'Error al compilar el motor de perfiles o sus pruebas.' }
    & $exe $stage.FullName
    if ($LASTEXITCODE) { throw 'Prueba de perfiles fallida.' }
} finally {
    $check = Get-Item -LiteralPath $stage.FullName
    if ($check.Parent.FullName.TrimEnd('\') -eq $temp -and $check.Name -eq $name -and
        $name -match '^luma-audio-tests-[a-f0-9]{32}$' -and !($check.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        Remove-Item -LiteralPath $check.FullName -Recurse -Force
    }
}
