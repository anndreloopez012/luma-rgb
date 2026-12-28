#requires -Version 5.1
# Builds the release source with the packaged DLL first. The second build
# links only synthetic devices. No speaker or capture stream is opened on
# the machine, and default endpoint changes are simulated in a dictionary.
[CmdletBinding()]
param([switch]$Inventory)
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
$folder=Join-Path ([IO.Path]::GetTempPath()) ('luma-sound-'+[Guid]::NewGuid().ToString('N'))
$src=Join-Path $repo 'src\Desktop\MirrorAudio113.cs'
$dsp=Join-Path $repo 'src\Desktop\Dsp115.cs'
$lib=Join-Path $repo 'build\NAudio.dll'
if(!(Test-Path -LiteralPath $lib -PathType Leaf)){throw 'Ejecuta scripts/desktop.ps1 para preparar NAudio.'}
$csc="$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$tests=@'
using System;
using System.Threading;
using System.Collections.Generic;
using NAudio.CoreAudioApi;
class MirrorCheck
{
    static void Check(bool ok,string why) { if (!ok) throw new Exception(why); }
    static void Roles()
    {
        var map = new Dictionary<Role,string> {
            {Role.Console,"tv"}, {Role.Multimedia,"speaker"}, {Role.Communications,"headphones"}
        };
        int calls = 0;
        Func<Role,string> read = role => map[role];
        Func<string,Role,int> write = (id,role) => {
            Check(role != Role.Communications,"communications changed");
            ++calls;
            map[role] = id;
            return 0;
        };
        Action wait = delegate {};
        Check(MirrorAudio113.AssignDefaults("usb","usb",read,write,wait),"set both roles");
        Check(calls==2 && read(Role.Console)=="usb" && read(Role.Multimedia)=="usb","set failed");
        Check(MirrorAudio113.AssignDefaults("speaker","tv",read,write,wait),"restore both");
        Check(read(Role.Multimedia)=="speaker" && read(Role.Console)=="tv","order");
        calls=0;
        Check(MirrorAudio113.AssignDefaults("speaker","tv",read,write,wait) && calls==0,"idempotence");
        Check(!MirrorAudio113.AssignDefaults("usb","usb",read,(id,role) =>
            role == Role.Multimedia ? -1 : write(id,role),wait),"partial application accepted");
        Check(read(Role.Console)=="tv" && read(Role.Communications)=="headphones","rollback");
        Check(!MirrorAudio113.AssignDefaults("usb","usb",read,(id,role) => 0,wait),"unverified success");
        Check(!MirrorAudio113.AssignDefaults("usb","usb",read,(id,role) => {
            if(role==Role.Multimedia) { map[Role.Console]="external"; return -1; }
            return write(id,role);
        },wait) && read(Role.Console)=="external","external change was overwritten");
        Check(!MirrorAudio113.SetDefault("") && !MirrorAudio113.RestoreDefault("tv",null),"empty role");
    }
    static void Buffers()
    {
        int prime;
        Check(MirrorAudio113.FramesToWrite(48000,2640,0,480,out prime)==480 && prime==480,"priming");
        Check(MirrorAudio113.FramesToWrite(48000,2640,2600,480,out prime)==40 && prime==0,"newest frames");
        var random = new Random(1234);
        int cases = 0;
        foreach (var rate in new[]{8000,16000,44100,48000,88200,96000,192000})
            for(int i=0;i<5000;++i)
            {
                int capacity = random.Next(1,rate/10);
                int request = random.Next(0,rate/5);
                int used = random.Next(0,capacity+1);
                int frames = MirrorAudio113.FramesToWrite(rate,capacity,used,request,out prime);
                Check(frames>=0 && frames<=request && prime>=0 && prime<=rate/100,"packet boundaries");
                Check(prime+frames+used<=capacity && (used==0 || prime==0),"queue capacity");
                ++cases;
            }
        Console.WriteLine("PASS buffer boundaries: "+cases+" cases");
    }
    public static int Main(string[] args)
    {
        try
        {
            var ids = MirrorAudio113.Destinations("primary",new[]{"Primary","B","C","b","",null," ","C","bad\0id"});
            Check(ids.Length==2 && ids[0]=="B" && ids[1]=="C","recapture or duplicate");
            Check(MirrorAudio113.Destinations("Z",null).Length==0,"null set");
            var mirror = new MirrorAudio113();
            mirror.Apply("A",new[]{"a"});
            Check(!mirror.Running && mirror.ActiveCount==0,"self routing");
            mirror.Stop();
            mirror.Dispose();
            mirror.Dispose();
            Roles();
            Buffers();
#if SYNTHETIC
            Graph();
#else
            if (args.Length==1&&args[0]=="read-only")
            {
                var endpoints=MirrorAudio113.Enumerate();
                int readable=Array.FindAll(endpoints,o=>o.Volume>=0&&o.Volume<=100).Length;
                Console.WriteLine("Read-only render endpoints: {0}, level and mute available: {1}, unavailable: {2}",
                    endpoints.Length,readable,endpoints.Length-readable);
            }
#endif
            Console.WriteLine("PASS role selection, rollback and recapture prevention");
            return 0;
        }
        catch(Exception e) { Console.Error.WriteLine(e.ToString()); return 1; }
    }
#if SYNTHETIC
    static void Await(Func<bool> ready,string why)
    {
        for(int i=0;i<350;i++) { if(ready())return;Thread.Sleep(20); }
        throw new Exception(why);
    }
    static void Graph()
    {
        var all = MirrorAudio113.Enumerate();
        Check(all.Length==3 && all[0].Default && all[0].Console && all[2].Communications,"roles");
        Check(all[0].Volume==50&&!all[0].Muted&&all[1].Volume==79&&all[1].Muted,"read individual levels");
        Check(MirrorAudio113.ChangeLevel("B",n=>n-19,null),"set one level");
        Check(Fake.Levels[1].Mute&&Math.Abs(Fake.Levels[1].MasterVolumeLevelScalar-.60f)<.001f&&
            Fake.Levels[0].MasterVolumeLevelScalar==.5f,"isolated gain, preserve mute");
        Check(MirrorAudio113.ChangeLevel("B",null,silent=>!silent)&&!Fake.Levels[1].Mute,"unmute");
        Check(!MirrorAudio113.ChangeLevel("A",n=>-1,null)&&!MirrorAudio113.ChangeLevel("C",n=>101,null),"bounds");
        Fake.DeviceB=false;
        Check(!MirrorAudio113.ChangeLevel("B",n=>95,null)&&Fake.Levels[0].MasterVolumeLevelScalar==.5f,
            "unplugged output never redirected to primary");
        Fake.DeviceB=true;
        Console.WriteLine("PASS endpoint lookup, scalar conversion, mute and hotplug");
        var m = new MirrorAudio113();
        try
        {
            m.Apply(null,new[]{"A","B","B","C","missing"});
            Await(()=>m.ActiveCount==2 && Fake.Seen("B")>0 && Fake.Seen("C")>0,"fan-out");
            Check(Fake.Seen("A")==0 && Fake.Failures==0,"unexpected source or format");
            Check(Fake.PrimeB==480+672 && Fake.PrimeC==480,"14 ms relative alignment at 48 kHz");
            Check(Array.Exists(m.Links,x=>x.id=="B" && x.delay==14 && x.driver==8),"active delay report");
            Fake.DeviceB=false;
            Await(()=>m.ActiveCount==1,"unplug");
            Fake.DeviceB=true;
            Await(()=>m.ActiveCount==2,"reconnect");
            int sent=Fake.Seen("C");
            Fake.Primary="C";
            Await(()=>m.ActiveCount==2 && Fake.Seen("A")>0,"source change");
            Check(Fake.Seen("C")==sent && Fake.Failures==0,"feedback");
            m.Apply("A",new[]{"B"});
            Await(()=>m.ActiveCount==1,"explicit source");
            m.Stop();
            Await(()=>!m.Running && Fake.InUse==0,"stop and drain");
            for(int i=0;i<40;++i) { m.Apply("A",new[]{"B","C"}); m.Stop(); }
        }
        finally { m.Dispose(); }
        Check(Fake.InUse==0 && Fake.Failures==0,"resource leak");
        Console.WriteLine("PASS simulated fan-out, hotplug, fallback, topology and stop");
    }
#endif
}
'@
$driver=@'
using System;
using System.Runtime.InteropServices;
using System.Threading;
using NAudio.Wave;
namespace NAudio.Wave
{
    public enum WaveFormatEncoding { IeeeFloat, Pcm }
    public class WaveFormatExtensible : WaveFormat { public Guid SubFormat {get;set;} }
    public class WaveFormat
    {
        public int BitsPerSample {get{return 32;}}
        public WaveFormatEncoding Encoding {get{return WaveFormatEncoding.IeeeFloat;}}
        public int SampleRate,Channels;
        public int BlockAlign { get { return Channels*4; } }
    }
}
namespace NAudio.CoreAudioApi
{
    public enum Role { Console, Multimedia, Communications }
    public enum DataFlow { Render }
    public enum DeviceState { Active, Offline }
    public enum AudioClientShareMode { Shared }
    [Flags] public enum AudioClientStreamFlags { EventCallback=1, Loopback=2, NoPersist=4 }
    public enum AudioClientBufferFlags { None, Silent }
    public static class Fake
    {
        public static AudioEndpointVolume[] Levels={new AudioEndpointVolume(.50f),new AudioEndpointVolume(.79f){Mute=true},new AudioEndpointVolume(.30f)};
        public static volatile string Primary="A";
        public static volatile bool DeviceB=true;
        public static int InUse,Failures,PrimeB,PrimeC;
        public static string Capture="";
        static int[] frames = new int[3];
        public static int Seen(string id){return Thread.VolatileRead(ref frames[id[0]-'A']);}
        public static void Write(string id,int n){Interlocked.Add(ref frames[id[0]-'A'],n);}
        public static void Expect(bool ok){if(!ok){Interlocked.Increment(ref Failures);throw new InvalidOperationException();}}
    }
    public class MMDeviceEnumerator : IDisposable
    {
        public void Dispose(){}
        public MMDevice GetDefaultAudioEndpoint(DataFlow flow,Role role)
        {
            return GetDevice(role==Role.Communications ? "C":Fake.Primary);
        }
        public MMDevice GetDevice(string id)
        {
            if(id=="missing" || (id=="B"&&!Fake.DeviceB))throw new COMException();
            return new MMDevice {ID=id};
        }
        public MMDevice[] EnumerateAudioEndPoints(DataFlow flow,DeviceState state)
        {
            return new[]{ GetDevice("A"), GetDevice("B"), GetDevice("C") };
        }
    }
    public class AudioEndpointVolume
    {
        public bool Mute;
        float level;
        public AudioEndpointVolume(float n){level=n;}
        public float MasterVolumeLevelScalar {get{return level;}set{level=value;Mute=false;}}
    }
    public class MMDevice : IDisposable
    {
        public string ID;
        public string FriendlyName {get{return ID;}}
        public AudioEndpointVolume AudioEndpointVolume {get{return Fake.Levels[ID[0]-'A'];}}
        public DeviceState State {get{return ID=="B"&&!Fake.DeviceB ? DeviceState.Offline : DeviceState.Active;}}
        public DataFlow DataFlow {get{return DataFlow.Render;}}
        public AudioClient AudioClient {get{return new AudioClient(ID);}}
        public void Dispose(){}
    }
    public class AudioClient : IDisposable
    {
        readonly string id;
        public AudioClient(string id){this.id=id; Interlocked.Increment(ref Fake.InUse);}
        public WaveFormat MixFormat {get{return new WaveFormat{SampleRate=id=="A"?48000:44100,Channels=id=="A"?6:2};}}
        public int BufferSize {get{return 3000;}}
        public int CurrentPadding {get{return 0;}}
        public long StreamLatency {get{return id=="C"?220000:80000;}}
        public AudioRenderClient AudioRenderClient;
        public AudioCaptureClient AudioCaptureClient;
        IntPtr ready;
        [DllImport("kernel32.dll")] static extern bool SetEvent(IntPtr handle);
        public void SetEventHandle(IntPtr value){ready=value;}
        public void Initialize(AudioClientShareMode mode,AudioClientStreamFlags flags,long duration,long period,WaveFormat fmt,Guid session)
        {
            if((flags & AudioClientStreamFlags.Loopback)!=0)
            {
                Fake.Expect(Fake.Capture=="" && duration==0 && period==0);
                Fake.Capture=id;
                AudioCaptureClient=new AudioCaptureClient(fmt.BlockAlign);
            }
            else
            {
                Fake.Expect(Fake.Capture!=id && ((uint)flags & 0x88000000)==0x88000000);
                AudioRenderClient=new AudioRenderClient(id,fmt.BlockAlign);
            }
        }
        public void Start(){if(ready!=IntPtr.Zero)SetEvent(ready);}
        public void Stop(){}
        public void Dispose()
        {
            if(AudioCaptureClient!=null){AudioCaptureClient.Clear();Fake.Capture="";}
            if(AudioRenderClient!=null)AudioRenderClient.Clear();
            Interlocked.Decrement(ref Fake.InUse);
        }
    }
    public class AudioCaptureClient
    {
        IntPtr data;
        int remaining=2;
        public AudioCaptureClient(int block)
        {
            data=Marshal.AllocHGlobal(480*block);
            for(int i=0;i<480*block;++i)Marshal.WriteByte(data,i,(byte)(i%239));
        }
        public int GetNextPacketSize(){return remaining>0?480:0;}
        public IntPtr GetBuffer(out int size,out AudioClientBufferFlags flags)
        {
            size=480;
            flags=remaining==2?AudioClientBufferFlags.None:AudioClientBufferFlags.Silent;
            return remaining==2?data:IntPtr.Zero;
        }
        public void ReleaseBuffer(int frames){Fake.Expect(frames==480);--remaining;}
        public void Clear(){Marshal.FreeHGlobal(data);}
    }
    public class AudioRenderClient
    {
        readonly string id;
        readonly int block;
        int pending;
        IntPtr data;
        public AudioRenderClient(string id,int block){this.id=id;this.block=block;data=Marshal.AllocHGlobal(block*3000);}
        public IntPtr GetBuffer(int size){Fake.Expect(pending==0 && size>0 && size<=3000);pending=size;return data;}
        public void ReleaseBuffer(int frames,AudioClientBufferFlags flags)
        {
            Fake.Expect(pending==frames);pending=0;
            if(flags==AudioClientBufferFlags.Silent){
                if(id=="B")Interlocked.CompareExchange(ref Fake.PrimeB,frames,0);
                if(id=="C")Interlocked.CompareExchange(ref Fake.PrimeC,frames,0);
                return;
            }
            for(int i=0;i<frames*block;i++)Fake.Expect(Marshal.ReadByte(data,i)==(byte)(i%239));
            Fake.Write(id,frames);
        }
        public void Clear(){Marshal.FreeHGlobal(data);}
    }
}
'@
try{
    [void][IO.Directory]::CreateDirectory($folder)
    [IO.File]::WriteAllText("$folder\Check.cs",$tests)
    [IO.File]::WriteAllText("$folder\Stub.cs",$driver)
    Copy-Item -LiteralPath $lib -Destination $folder
    & $csc /nologo /warnaserror /target:exe "/out:$folder\Checks.exe" "/r:$lib" $src $dsp "$folder\Check.cs"
    if($LASTEXITCODE){throw 'NAudio ABI'}
    $options=@()
    if($Inventory){$options+=@('read-only')}
    & "$folder\Checks.exe" @options
    if($LASTEXITCODE){throw 'Audio role or buffer test'}
    & $csc /nologo /warnaserror /define:SYNTHETIC /target:exe "/out:$folder\Topology.exe" $src $dsp "$folder\Check.cs" "$folder\Stub.cs"
    if($LASTEXITCODE){throw 'Graph compilation'}
    & "$folder\Topology.exe"
    if($LASTEXITCODE){throw 'Graph test'}
}finally{
    $dir=[IO.DirectoryInfo]::new($folder)
    if($dir.Parent.FullName.TrimEnd('\') -eq [IO.Path]::GetTempPath().TrimEnd('\') -and $dir.Name -match '^luma-sound-[a-f0-9]{32}$'){
        Remove-Item -LiteralPath $dir.FullName -Recurse -Force
    }
}
