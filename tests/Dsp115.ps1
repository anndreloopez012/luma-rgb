#requires -Version 5.1
# In-memory synthetic signals only, never opens audio endpoints.
[CmdletBinding()]param()
$ErrorActionPreference='Stop'
$source=Join-Path $PSScriptRoot '..\src\Desktop\Dsp115.cs'
$csc=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$fixture=@'
using System;
using System.Linq;
using D=Dsp115;
using EQ=Dsp115.Equalizer;
using F=Dsp115.Encoding;
static class Signals {
    static int checks;
    static void Assert(bool pass,string message){
        ++checks;if(!pass)throw new Exception(message);
    }
    static byte[] Tone(int channels,int hz,int frames){
        var floats=new float[frames*channels];
        for(int i=0;i<frames;i++)floats[i*channels]=(float)(0.125*Math.Sin(2*Math.PI*i*hz/48000));
        var bytes=new byte[floats.Length*4];
        Buffer.BlockCopy(floats,0,bytes,0,bytes.Length);
        return bytes;
    }
    static double Energy(byte[] packet,int channel){
        double total=0;
        for(int p=packet.Length/2+channel*4;p<packet.Length;p+=8){
            double s=BitConverter.ToSingle(packet,p);total+=s*s;
        }
        return total;
    }
    static void Response(){
        var cfg=new D.Settings();
        var dry=Tone(2,1000,8192);
        var exact=(byte[])dry.Clone();
        new EQ(cfg,48000,2,F.Float32,8192).Process(exact,8192);
        Assert(exact.SequenceEqual(dry),"Flat changed the source");
        for(int i=0;i<10;i++)foreach(int change in new[]{-12,6,12}){
            cfg.bands=new int[10];cfg.bands[i]=change;
            var eq=new EQ(cfg,48000,2,F.Float32,48000);
            var packet=Tone(2,D.Frequencies[i],48000);
            double before=Energy(packet,0);
            eq.Process(packet,48000);
            double gain=10*Math.Log10(Energy(packet,0)/before);
            Assert(Math.Abs(gain+eq.reduction-change)<0.05,"Frequency response "+D.Labels[i]);
            Assert(Energy(packet,1)==0,"Channel crosstalk");
            Assert(gain<0.01,"Headroom");
        }
        cfg.bands=D.Preset(1);
        var mono=Tone(1,1800,12288);
        var all=(byte[])mono.Clone();
        var filter=new EQ(cfg,48000,1,F.Float32,12288);
        filter.Process(all,12288);filter.Reset();
        var data=new byte[256*4];
        for(int p=0;p<mono.Length;p+=data.Length){
            Buffer.BlockCopy(mono,p,data,0,data.Length);
            filter.Process(data,256);Buffer.BlockCopy(data,0,mono,p,data.Length);
        }
        Assert(all.SequenceEqual(mono),"Filter discontinuity across packets");
    }
    static void Formats(){
        var cfg=new D.Settings{bands=D.Preset(2)};
        foreach(var format in new[]{F.Pcm16,F.Pcm24,F.Pcm32}){
            int size=format==F.Pcm16?2:format==F.Pcm24?3:4;
            var packet=new byte[size*2*512];
            packet[size-1]=0xc0;
            new EQ(cfg,48000,2,format,512).Process(packet,512);
            Assert(packet[size-1]>0xc0,"PCM sign or reduction "+format);
            bool ringing=false;
            for(int n=0;n<512;n++)for(int j=0;j<size;j++){
                Assert(packet[(2*n+1)*size+j]==0,"Independent PCM channels");
                if(n>0&&packet[2*n*size+j]!=0)ringing=true;
            }
            Assert(ringing,"PCM filter bypassed "+format);
        }
        var rng=new Random(115);
        foreach(int hz in new[]{8000,11025,16000,32000,44100,48000,96000,192000})
        foreach(int count in new[]{1,2,6,8})for(int preset=0;preset<D.Names.Length;preset++){
            cfg.bands=D.Preset(preset);
            Assert(cfg.Title==D.Names[preset],"Preset name");
            var eq=new EQ(cfg,hz,count,F.Float32,512);
            var samples=new byte[count*512*4];rng.NextBytes(samples);
            if(!eq.Enabled)continue;
            eq.Process(samples,512);
            for(int i=0;i<samples.Length;i+=4){
                double v=BitConverter.ToSingle(samples,i);
                if(Double.IsNaN(v)||Math.Abs(v)>1)throw new Exception("Invalid sample");
            }
            Assert(true,"Levels");
        }
        Assert(new EQ(cfg,48000,2,F.Unsupported,512).unsupported,"Unsupported format");
        var clean=D.Preview(new D.Settings());
        var music=D.Preview(new D.Settings{bands=D.Preset(3)});
        Assert(clean.Length==48000*8&&music.Length==clean.Length,"Preview duration");
        Assert(clean.Take(clean.Length/2).SequenceEqual(music.Take(music.Length/2)),"Reference tone");
        Assert(!music.SequenceEqual(clean),"Wet tone");
        for(int i=0;i<music.Length;i+=4)if(Math.Abs(BitConverter.ToSingle(music,i))>0.1)throw new Exception("Preview level");
    }
    static void Timing(){
        Assert(D.Reported(150000)==15&&D.Reported(0)==-1&&D.Reported(Int64.MaxValue)==-1,"Reported units");
        var cfg=new D.Settings();var link=D.Align(cfg,"headset",7,56,200);
        Assert(link.delay==49&&!link.limited,"Relative alignment");
        cfg.trim["headset"]=12;
        Assert(D.Align(cfg,"headset",7,56,200).delay==61,"Manual and automatic");
        Assert(D.Align(cfg,"headset",-1,56,200).delay==12,"Unavailable latency");
        cfg.automatic=false;
        Assert(D.Align(cfg,"headset",7,56,200).delay==12,"Manual only");
        cfg.trim["headset"]=-30;
        link=D.Align(cfg,"headset",7,56,200);
        Assert(link.limited&&link.delay==0,"No negative delay");
        cfg.trim["headset"]=250;cfg.automatic=true;
        link=D.Align(cfg,"headset",20,200,85);
        Assert(link.limited&&link.delay==85,"Respect queue ceiling");
        int applied=0,prime=480;
        Assert(D.Adjust(2400,480,15360,0,ref applied,ref prime)==480&&prime==2880,"Initial 50 ms");
        prime=0;
        Assert(D.Adjust(2400,480,15360,2880,ref applied,ref prime)==480&&prime==0,"No repeated silence");
        Assert(D.Adjust(2160,480,15360,2880,ref applied,ref prime)==240&&applied==2160,"Reduce by five ms");
        var rng=new Random(327);
        for(int i=0;i<25000;i++){
            int capacity=rng.Next(8,70000),used=rng.Next(0,capacity),limit=capacity-used;
            int request=rng.Next(1,limit+1),target=rng.Next(0,capacity);
            prime=used==0?Math.Min(limit-request,480):0;
            int sent=D.Adjust(target,request,capacity,used,ref applied,ref prime);
            Assert(prime>=0&&sent>=0&&sent<=request&&sent+prime<=limit&&applied>=0,"Device bounds");
        }
    }
    static int Main(){
        try{
            Response();Formats();Timing();
            Console.WriteLine("PASS EQ, PCM, headroom, delay, preview - "+checks+" synthetic checks");
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}
    }
}
'@
$stage=[IO.Directory]::CreateDirectory((Join-Path ([IO.Path]::GetTempPath()) ('Luma-EQ-'+[guid]::NewGuid().ToString('N'))))
try{
    $runner=Join-Path $stage.FullName 'Signals.cs'
    $exe=Join-Path $stage.FullName 'Signals.exe'
    [IO.File]::WriteAllText($runner,$fixture,[Text.Encoding]::UTF8)
    & $csc /nologo /warnaserror /optimize+ /langversion:5 /target:exe "/out:$exe" $runner $source
    if($LASTEXITCODE){throw 'No se pudo compilar la prueba de audio.'}
    & $exe
    if($LASTEXITCODE){throw 'Falló la prueba de audio.'}
}finally{
    foreach($path in $runner,$exe){if([IO.File]::Exists($path)){Remove-Item -LiteralPath $path}}
    Remove-Item -LiteralPath $stage.FullName
}
