using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Threading;

partial class Luz
{
    // Hub requests and metric samples run on worker threads. Don't read or
    // mutate the form's selected player, calibration or cached telemetry.
    static Pads62 ReadFind102(MemoryMappedViewAccessor view,long utc)
    {
        for(int attempt=0;attempt<3;attempt++){
            long tick=view.ReadInt64(0);
            if(tick==0)continue;
            if(tick>utc+TimeSpan.TicksPerSecond||tick<utc-25000000L)return null;
            int size=view.ReadInt32(8);
            if(size<2||size>32756)return null;
            byte[] bytes=new byte[size];
            if(view.ReadArray(12,bytes,0,size)!=size)continue;
            Thread.MemoryBarrier();
            if(view.ReadInt64(0)==tick)return Decode62(bytes);
        }
        return null;
    }

    static Pads62 FindFrame102(out bool present)
    {
        present=true;
        try{
            using(var map=MemoryMappedFile.OpenExisting(@"Local\Luma.Pads62",MemoryMappedFileRights.Read))
            using(var view=map.CreateViewAccessor(0,32768,MemoryMappedFileAccess.Read))
                return ReadFind102(view,DateTime.UtcNow.Ticks);
        }catch(FileNotFoundException){present=false;}
        catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
        return null;
    }

    static string PadMode102(LivePad62 p)
    {
        if(p.outputStatus!="ready"&&p.outputStatus!="fallback"&&p.outputStatus!="release")return "unknown";
        // The legacy "switch" route also means passthrough on other models.
        string mode=p.virtualOn?p.activeOutput:p.family;
        return mode=="xbox"||mode=="ps"||mode=="switch"||mode=="ns2pro"?mode:"unknown";
    }

    static bool DescribeFind102(Dictionary<string,object> stats,Pads62 frame,bool present,Func<int,int> getBattery)
    {
        // Publish aggregates only. Never export device names, paths, profiles or session IDs.
        int count=0,capable=-1;
        string mode="none",battery="";
        bool low=false;
        if(frame!=null&&frame.pads.Length!=0){
            var pads=frame.pads;
            count=pads.Length;
            capable=pads.Count(p=>p.rumble);
            mode=PadMode102(pads[0]);
            if(pads.Any(p=>PadMode102(p)!=mode))mode="mixed";
        }else if(present&&frame==null){
            count=-1;mode="unknown";
        }
        // XInput numbers refer to virtual slots too. Avoid counting a
        // controller twice or reporting a virtual target's battery as real.
        if(count==0||(mode=="xbox"&&frame.pads.All(p=>!p.virtualOn))){
            int n=0;
            for(int i=0;i<4;i++){
                int b=getBattery(i);
                if(b<0||(b&255)==0)continue;
                n++;
                int type=b&255,charge=b>>8;
                if((type==2||type==3)&&charge<4){
                    low|=charge<2;
                    battery=new[]{"Vacía","Baja","Media","Alta"}[charge];
                }
            }
            if(count==0&&n>0){count=n;mode="xbox";}
            if(n!=1||count!=1)battery="";
        }
        string name=mode=="xbox"?"Xbox":mode=="ps"?"PlayStation":mode=="switch"?"Nintendo":
            mode=="ns2pro"?"Switch 2 Pro":mode=="mixed"?"Mixtos":"Conectado";
        stats["padsConnected"]=count;
        stats["padMode"]=mode;
        stats["padRumbleCount"]=capable;
        stats["pad"]=count<0?"Sin lectura":count==0?"Sin mando":count==1?
            name+(battery==""?"":" · "+battery):count+" · "+(mode=="unknown"?"Conectados":name)+(low?" · Baja":"");
        return low;
    }

    static bool PadMetrics102(Dictionary<string,object> stats)
    {
        bool present;
        var frame=FindFrame102(out present);
        return DescribeFind102(stats,frame,present,i=>{
            ushort b;
            return XInputGetBatteryInformation(i,0,out b)==0?(int)b:-1;
        });
    }

    // One lease at a time. A local diagnostic or a newly selected player
    // always wins. Don't overwrite its request or release its lease.
    static long[] Targets102(Pads62 frame)
    {
        if(frame==null)return new long[0];
        return frame.pads.Where(p=>p.rumble&&p.session81>0).Select(p=>p.session81)
            .Distinct().Take(16).ToArray();
    }

    static bool WriteFind102(MemoryMappedViewAccessor view,long session,long tick,long previous,Func<bool> allowed)
    {
        if(!allowed())return false;
        long owner=view.ReadInt64(0);
        if(previous!=0?owner!=previous:owner!=0&&owner>tick-6*TimeSpan.TicksPerSecond)return false;
        view.Write(0,0L);
        Thread.MemoryBarrier();
        view.Write(8,session);
        view.Write(16,tick);
        Thread.MemoryBarrier();
        view.Write(0,tick);
        return true;
    }

    static void EndFind102(MemoryMappedViewAccessor view,long tick)
    {
        if(tick!=0&&view.ReadInt64(0)==tick)view.Write(0,0L);
    }

    static int finding102;
    static long nextFind102;
    static bool Vibrate(Func<bool> permission=null)
    {
        Func<bool> allowed=permission??(()=>true);
        if(!allowed()||Interlocked.CompareExchange(ref finding102,1,0)!=0)return false;
        bool queued=false;
        try{
            if(Stopwatch.GetTimestamp()<nextFind102)return false;
            bool present;
            var frame=FindFrame102(out present);
            if(present&&frame==null)return false;
            if(frame==null||frame.pads.Length==0){
                queued=FindXInput102(allowed);
                return queued;
            }
            var targets=Targets102(frame);
            if(targets.Length==0)return false;
            using(var map=MemoryMappedFile.OpenExisting(@"Local\Luma.Probe81",MemoryMappedFileRights.ReadWrite))
            using(var view=map.CreateViewAccessor(0,24)){
                long tick=DateTime.UtcNow.Ticks;
                if(!WriteFind102(view,targets[0],tick,0,allowed))return false;
                try{
                    queued=ThreadPool.QueueUserWorkItem(delegate{FindSequence102(targets,tick,allowed);});
                    return queued;
                }finally{if(!queued)EndFind102(view,tick);}
            }
        }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}catch(ArgumentException){return false;}
        finally{if(!queued)Interlocked.Exchange(ref finding102,0);}
    }

    static void FinishFind102()
    {
        nextFind102=Stopwatch.GetTimestamp()+Stopwatch.Frequency;
        Interlocked.Exchange(ref finding102,0);
    }

    static void FindSequence102(long[] sessions,long tick,Func<bool> allowed)
    {
        try{
            using(var map=MemoryMappedFile.OpenExisting(@"Local\Luma.Probe81",MemoryMappedFileRights.ReadWrite))
            using(var view=map.CreateViewAccessor(0,24)){
                try{
                    for(int i=0;i<sessions.Length;i++){
                        if(i!=0){
                            bool present;
                            var frame=FindFrame102(out present);
                            if(frame==null)return;
                            if(!Targets102(frame).Contains(sessions[i]))continue;
                            long next=DateTime.UtcNow.Ticks;
                            if(next<=tick||!WriteFind102(view,sessions[i],next,tick,allowed))return;
                            tick=next;
                        }
                        // Leave time for both bounded bursts. Recheck the phone's
                        // permission before the second burst and every handoff.
                        var timer=Stopwatch.StartNew();
                        while(timer.ElapsedMilliseconds<1420){
                            if(!allowed()||view.ReadInt64(0)!=tick)return;
                            Thread.Sleep(60);
                        }
                    }
                }finally{EndFind102(view,tick);}
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
        finally{FinishFind102();}
    }

    static bool FindXInput102(Func<bool> allowed)
    {
        var slots=new List<int>();
        bool queued=false;
        try{
            for(int i=0;i<4&&allowed();i++){
                uint value=0x60606060;
                if(XInputSetState(i,ref value)==0)slots.Add(i);
            }
            if(slots.Count==0)return false;
            queued=ThreadPool.QueueUserWorkItem(delegate{
                try{for(int n=0;n<16&&allowed();n++)Thread.Sleep(50);}
                finally{StopFind102(slots);FinishFind102();}
            });
            return queued;
        }finally{if(!queued)StopFind102(slots);}
    }

    static void StopFind102(IEnumerable<int> slots)
    {
        uint value=0;
        foreach(int i in slots)XInputSetState(i,ref value);
    }
}
