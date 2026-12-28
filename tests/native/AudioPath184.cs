using System;
using System.Linq;
using System.Threading;
using NAudio.CoreAudioApi;

static class AudioPath184 {
    static void Check(bool ok,string where){if(!ok)throw new InvalidOperationException(where);}
    static string[] State(){
        return MirrorAudio113.Enumerate().OrderBy(x=>x.Id,StringComparer.Ordinal)
            .Select(x=>x.Id+"|"+x.Default+"|"+x.Console+"|"+x.Communications+"|"+x.Muted+"|"+x.Volume).ToArray();
    }
    static void Quiet(AudioMeterInformation a,AudioMeterInformation b){
        for(int i=0;i<22;i++){
            Check(a.MasterPeakValue<.00001&&b.MasterPeakValue<.00001,"Other audio detected; no reliable result.");
            Thread.Sleep(10);
        }
    }
    static float[] Test(string label,string id,AudioMeterInformation a,AudioMeterInformation b,bool expectA,bool expectB,bool soft){
        Quiet(a,b);
        var peaks=new float[2];int overlap=0;
        AudioProbe184.Play(id,soft,ms=>{
            float x=a.MasterPeakValue,y=b.MasterPeakValue;
            peaks[0]=Math.Max(peaks[0],x);peaks[1]=Math.Max(peaks[1],y);
            if(x>.00001&&y>.00001)overlap++;
        });
        Console.WriteLine("{0} | A={1:F7} B={2:F7} simultaneous samples={3}",label,peaks[0],peaks[1],overlap);
        Check((peaks[0]>.00001)==expectA&&(peaks[1]>.00001)==expectB,"Unexpected route or no measured signal.");
        Check(!expectA||!expectB||overlap>=3,"No simultaneous output observed.");
        return peaks;
    }
    static void Run(string secondary){
        var list=MirrorAudio113.Enumerate();
        var first=list.Single(x=>x.Default);
        var second=list.Single(x=>x.Name==secondary);
        Check(first.Id!=second.Id&&!first.Muted&&!second.Muted&&first.Volume>0&&second.Volume>0,"Distinct audible outputs required.");
        var saved=State();
        using(var mm=new MMDeviceEnumerator())
        using(var source=mm.GetDevice(first.Id))
        using(var destination=mm.GetDevice(second.Id)){
            var va=source.AudioEndpointVolume;var vb=destination.AudioEndpointVolume;
            float initialA=va.MasterVolumeLevelScalar,initialB=vb.MasterVolumeLevelScalar;
            var a=source.AudioMeterInformation;var b=destination.AudioMeterInformation;
            try{
                Test("Primary only",first.Id,a,b,true,false,false);
                Test("Secondary only",second.Id,a,b,false,true,true);
                using(var mirror=new MirrorAudio113()){
                    mirror.Apply(first.Id,new[]{second.Id,first.Id,second.Id});
                    for(int n=0;n<50&&!mirror.Running;n++)Thread.Sleep(40);
                    Check(mirror.ActiveCount==1&&mirror.Links.Length==1&&mirror.Links[0].id==second.Id,"One unique link required.");
                    var high=Test("Shared",first.Id,a,b,true,true,false);
                    var low=Test("Shared attenuated",first.Id,a,b,true,true,true);
                    for(int i=0;i<2;i++)Check(high[i]>low[i]*2.8&&high[i]<low[i]*4.7,"Unexpected gain response.");
                    mirror.Stop();
                    Check(!mirror.Running&&mirror.Links.Length==0,"Stale route.");
                    Thread.Sleep(160);
                    Test("Primary after stop",first.Id,a,b,true,false,true);
                }
            }finally{
                Check(saved.SequenceEqual(State())&&initialA==va.MasterVolumeLevelScalar&&initialB==vb.MasterVolumeLevelScalar,
                    "Device, role, level or mute changed while testing.");
                Console.WriteLine("PASS unchanged endpoints, roles, levels and mute");
            }
        }
    }
    [MTAThread] static int Main(string[] args){
        try{
            foreach(bool soft in new[]{false,true}){
                float[] s=AudioProbe184.Signal(soft);
                Check(s.Length==24000&&s[0]==0&&s[s.Length-1]==0&&s.Max()>.001f&&
                    s.All(x=>Math.Abs(x)<=.00751f)&&Enumerable.Range(0,12000).All(i=>s[i*2]==s[i*2+1]),"Bounded stereo signal.");
            }
            if(args.Length==0){Console.WriteLine("PASS stereo signal only. No device opened.");return 0;}
            Check(args.Length==2&&args[0]=="--play-probe","Explicit playback required.");
            Run(args[1]);
            Console.WriteLine("PASS independent playback, duplicate suppression, attenuation, shared playback and return.");
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e.GetType().Name+" "+e.Message);return 1;}
    }
}
