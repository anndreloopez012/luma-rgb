using System;
using System.Linq;
using System.Collections.Generic;

// Bounded processing for *render copies only*. Never feeds the source back
// into itself. Coefficients and buffers are prepared outside the render loop.
internal static class Dsp115 {
    internal static readonly int[] Frequencies={31,63,125,250,500,1000,2000,4000,8000,16000};
    internal static readonly string[] Labels={"31","63","125","250","500","1k","2k","4k","8k","16k"};
    internal static readonly string[] Names={"Plano","Juegos","Cine","Música","Voces","Noche"};
    static readonly int[][] Curves={
        new int[10], new[]{-5,-4,-3,-2,0,2,4,3,1,0},
        new[]{4,4,2,0,-1,0,2,2,1,2}, new[]{2,2,1,0,-1,0,0,1,2,1},
        new[]{-8,-6,-4,-1,1,3,4,2,-1,-3},new[]{-7,-6,-4,-2,0,1,2,0,-3,-5}
    };
    internal static int[] Preset(int which){return (int[])Curves[which].Clone();}
    internal sealed class Settings {
        public int[] bands=new int[10];
        public bool automatic=true;
        public Dictionary<string,int> trim=new Dictionary<string,int>();
        internal Settings Copy(){
            return new Settings{bands=(int[])bands.Clone(),automatic=automatic,trim=new Dictionary<string,int>(trim)};
        }
        internal bool Valid(){
            return bands!=null&&bands.Length==10&&bands.All(v=>v>=-12&&v<=12)&&trim!=null&&trim.Count<=64&&
                trim.All(p=>!String.IsNullOrWhiteSpace(p.Key)&&p.Key.Length<512&&p.Value>=-250&&p.Value<=250);
        }
        internal int Delay(string device){int v;return trim.TryGetValue(device,out v)?v:0;}
        internal int Selected {get{return Array.FindIndex(Curves,row=>bands.SequenceEqual(row));}}
        internal string Title {get{int i=Selected;return i<0?"Personalizado":Names[i];}}
        internal string Signature(IEnumerable<string> targets){
            return (automatic?"a":"m")+String.Join(",",bands)+";"+String.Join(",",targets.Select(Delay));
        }
    }
    internal sealed class Link {
        internal readonly string id;
        internal readonly int driver,delay;
        internal readonly bool limited;
        internal Link(string output,int reported,int actual,bool clamped){
            id=output;driver=reported;delay=actual;limited=clamped;
        }
    }
    // WASAPI reports the maximum stream latency in 100-ns units. It does not
    // include the receiver's acoustic or wireless processing.
    internal static int Reported(long latency){
        return latency<=0||latency>20000000L?-1:(int)((latency+5000L)/10000L);
    }
    internal static Link Align(Settings settings,string id,int driver,int slowest,int capacityMs){
        int auto=settings.automatic&&driver>=0?Math.Max(0,slowest-driver):0;
        int requested=auto+settings.Delay(id);
        int actual=Math.Max(0,Math.Min(requested,Math.Min(250,capacityMs)));
        return new Link(id,driver,actual,actual!=requested);
    }
    // Adjust the initial silence in the device queue. On topology changes
    // increase padding once or discard only the corresponding surplus frames.
    // Keeping the delay in WASAPI allows it to drain at the end of a sound.
    internal static int Adjust(int desired,int size,int capacity,int used,ref int applied,ref int prime){
        if(size<=0)return 0;
        if(used==0)applied=0;
        if(desired<applied){
            int skip=Math.Min(size,applied-desired);
            applied-=skip;return size-skip;
        }
        int add=Math.Max(0,Math.Min(desired-applied,capacity-used-prime-size));
        applied+=add;prime+=add;return size;
    }

    // Normalized peaking biquads, constant Q across the ten octave bands.
    // https://www.w3.org/TR/audio-eq-cookbook/
    sealed class Section {
        readonly double b0,b1,b2,a1,a2;
        readonly double[] z1,z2;
        internal Section(int rate,int frequency,int db,int channels){
            z1=new double[channels];z2=new double[channels];
            double w=2*Math.PI*frequency/rate,a=Math.Pow(10,db/40.0),alpha=Math.Sin(w)/(2*1.40);
            double scale=1/(1+alpha/a);
            b0=(1+alpha*a)*scale;b1=a1=-2*Math.Cos(w)*scale;
            b2=(1-alpha*a)*scale;a2=(1-alpha/a)*scale;
        }
        internal double Power(double w){
            double c=Math.Cos(w),s=Math.Sin(w),c2=2*c*c-1,s2=2*s*c;
            double x=b0+b1*c+b2*c2,y=b1*s+b2*s2;
            double u=1+a1*c+a2*c2,v=a1*s+a2*s2;
            return (x*x+y*y)/(u*u+v*v);
        }
        internal double Next(int channel,double sample){
            double result=b0*sample+z1[channel];
            z1[channel]=b1*sample-a1*result+z2[channel];
            z2[channel]=b2*sample-a2*result;
            return result;
        }
        internal void Reset(){Array.Clear(z1,0,z1.Length);Array.Clear(z2,0,z2.Length);}
    }
    internal enum Encoding { Unsupported, Float32, Pcm16, Pcm24, Pcm32 }
    internal sealed class Equalizer {
        readonly Section[] filters;
        readonly Encoding encoding;
        readonly int channels,width;
        readonly float[] scratch;
        readonly double inputGain;
        internal readonly bool unsupported;
        internal readonly double reduction;
        internal bool Enabled {get{return filters.Length!=0;}}
        internal Equalizer(Settings settings,int rate,int count,Encoding format,int maxFrames){
            if(!settings.Valid())throw new ArgumentException("EQ");
            encoding=format;channels=count;
            unsupported=rate<8000||rate>384000||count<1||count>32||format==Encoding.Unsupported;
            filters=new Section[0];
            if(unsupported||settings.Selected==0)return;
            var bank=new List<Section>();
            for(int i=0;i<Frequencies.Length;i++)
                if(settings.bands[i]!=0&&Frequencies[i]<rate*0.49)
                    bank.Add(new Section(rate,Frequencies[i],settings.bands[i],count));
            filters=bank.ToArray();
            width=format==Encoding.Pcm16?2:format==Encoding.Pcm24?3:4;
            scratch=new float[checked(maxFrames*count)];
            // Measure total gain, including overlap between adjacent filters.
            double peak=1;
            for(int i=0;i<=384;i++){
                double w=Math.PI*Math.Pow(2.0,(i-384)/32.0),g=1;
                foreach(var filter in filters)g*=filter.Power(w);
                peak=Math.Max(peak,g);
            }
            reduction=10*Math.Log10(peak)+0.5;
            inputGain=Math.Pow(10,-reduction/20.0);
        }
        internal void Reset(){foreach(var f in filters)f.Reset();}
        internal void Process(byte[] packet,int frames){
            if(!Enabled)return;
            int samples=checked(frames*channels),length=checked(samples*width);
            if(frames<0||length>packet.Length||samples>scratch.Length)throw new ArgumentException("Packet");
            if(encoding==Encoding.Float32)Buffer.BlockCopy(packet,0,scratch,0,length);
            int channel=0;
            for(int i=0,p=0;i<samples;i++,p+=width){
                double sample;
                if(encoding==Encoding.Float32)sample=scratch[i];
                else if(width==2)sample=(short)(packet[p]|packet[p+1]<<8)/32768.0;
                else if(width==3)sample=(packet[p]<<8|packet[p+1]<<16|packet[p+2]<<24)/2147483648.0;
                else sample=(packet[p]|packet[p+1]<<8|packet[p+2]<<16|packet[p+3]<<24)/2147483648.0;
                if(Double.IsNaN(sample)||Double.IsInfinity(sample))sample=0;
                sample=Math.Max(-4,Math.Min(4,sample))*inputGain;
                for(int j=0;j<filters.Length;j++)sample=filters[j].Next(channel,sample);
                sample=Math.Max(-1,Math.Min(1,sample));
                if(encoding==Encoding.Float32)scratch[i]=(float)sample;
                else{
                    int value=(int)Math.Round(sample*(width==2?32767:width==3?8388607:2147483647));
                    for(int b=0;b<width;b++)packet[p+b]=(byte)(value>>(b*8));
                }
                if(++channel==channels)channel=0;
            }
            if(encoding==Encoding.Float32){
                Buffer.BlockCopy(scratch,0,packet,0,length);
                Array.Clear(scratch,0,samples);
            }
        }
    }
    // A quiet, deterministic arpeggio for explicit A/B preview. Generated
    // in memory, never read from a user's device or stored on disk.
    internal static byte[] Preview(Settings settings){
        const int rate=48000,frames=rate*2;
        var samples=new float[frames];
        var notes=new[]{98,146.83,196,293.66};
        for(int i=0;i<frames/2;i++){
            double t=(i%(rate/4))/(double)rate;
            double w=2*Math.PI*notes[i/(rate/4)]*t;
            double envelope=Math.Min(1,t*80)*Math.Exp(-13*t)*Math.Min(1,(0.25-t)*75);
            double sample=Math.Sin(w)+0.54*Math.Sin(3*w)+0.5*Math.Sin(9*w)+0.28*Math.Sin(23*w)+0.19*Math.Sin(41*w);
            samples[i]=samples[i+rate]=(float)(sample*envelope*0.012);
        }
        var pair=new byte[frames*4];
        Buffer.BlockCopy(samples,0,pair,0,pair.Length);
        var second=new byte[rate*4];
        Buffer.BlockCopy(pair,rate*4,second,0,second.Length);
        new Equalizer(settings,rate,1,Encoding.Float32,rate).Process(second,rate);
        Buffer.BlockCopy(second,0,pair,rate*4,second.Length);
        return pair;
    }
}
