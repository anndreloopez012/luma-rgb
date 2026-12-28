using System;
using System.Runtime.InteropServices;
using System.Threading;
using NAudio.CoreAudioApi;
using NAudio.Wave;

// Short diagnostic signal generated in memory, at most -42 dBFS.
// Open exactly one playback endpoint. Never unmute, change a master
// control, use a capture endpoint, or fall back to the default device.
internal static class AudioProbe184 {
    const int Rate=48000,Frames=Rate/4;
    internal static float[] Signal(bool soft){
        var samples=new float[Frames*2];
        double gain=soft?.002:.0075;
        for(int i=0;i<Frames;i++){
            double envelope=Math.Min(1,Math.Min(i,Frames-1-i)/(Rate*.03));
            double phase=2*Math.PI*821*i/Rate;
            samples[2*i]=samples[2*i+1]=(float)(gain*envelope*Math.Sin(phase));
        }
        return samples;
    }
    internal static void Play(string id,bool soft,Action<int> observe){
        if(String.IsNullOrEmpty(id))throw new InvalidOperationException();
        using(var mm=new MMDeviceEnumerator())
        using(var device=mm.GetDevice(id)){
            if(device==null||device.ID!=id||device.State!=DeviceState.Active||device.DataFlow!=DataFlow.Render)
                throw new InvalidOperationException();
            var volume=device.AudioEndpointVolume;
            if(volume.Mute||volume.MasterVolumeLevelScalar<=0)throw new InvalidOperationException();
            using(var client=device.AudioClient){
                var flags=(AudioClientStreamFlags)unchecked((int)0x88000000)|AudioClientStreamFlags.NoPersist;
                client.Initialize(AudioClientShareMode.Shared,flags,5000000,0,
                    WaveFormat.CreateIeeeFloatWaveFormat(Rate,2),Guid.NewGuid());
                if(client.BufferSize<Frames)throw new InvalidOperationException();
                var samples=Signal(soft);
                var render=client.AudioRenderClient;
                var address=render.GetBuffer(Frames);
                Marshal.Copy(samples,0,address,samples.Length);
                render.ReleaseBuffer(Frames,AudioClientBufferFlags.None);
                client.Start();
                try{
                    var clock=System.Diagnostics.Stopwatch.StartNew();
                    while(clock.ElapsedMilliseconds<540){
                        if(observe!=null)observe((int)clock.ElapsedMilliseconds);
                        Thread.Sleep(observe==null?20:6);
                    }
                }finally{client.Stop();}
            }
        }
    }
}
