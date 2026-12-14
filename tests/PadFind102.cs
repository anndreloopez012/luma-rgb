using System;
using System.Collections.Generic;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Text;

// Pure inputs and an unnamed memory map. No live controller or named bridge.
partial class Luz
{
    internal static void CheckFind102(Action<bool,string> check)
    {
        var v=new Dictionary<string,object>();
        Func<int,int> never=i=>{throw new Exception("Cannot query XInput when a virtual route exists");};
        var a=new LivePad62{family="switch",activeOutput="ps",virtualOn=true,hidden=true,outputStatus="ready",
            rumble=true,session81=11,name="private",id=new string('a',24)};
        var b=new LivePad62{family="switch",activeOutput="ps",virtualOn=true,hidden=true,outputStatus="ready",
            rumble=true,session81=12,name="private",id=new string('b',24)};
        var frame=new Pads62{pads=new[]{a,b}};
        check(!DescribeFind102(v,frame,true,never)&&(int)v["padsConnected"]==2&&(int)v["padRumbleCount"]==2,"Count physical players once in PS mode");
        check((string)v["padMode"]=="ps"&&((string)v["pad"]).Contains("PlayStation")&&!Json4(v).Contains("private")&&!Json4(v).Contains(a.id),"Private metadata excluded");
        a.activeOutput=b.activeOutput="xbox";
        check(!DescribeFind102(v,frame,true,never)&&(string)v["padMode"]=="xbox","Virtual Xbox is not a physical battery");
        a.activeOutput=b.activeOutput="ns2pro";
        check(!DescribeFind102(v,frame,true,never)&&(string)v["padMode"]=="ns2pro","Switch 2 output");
        a.virtualOn=b.virtualOn=false;
        a.activeOutput=b.activeOutput="switch";
        check(!DescribeFind102(v,frame,true,never)&&(string)v["padMode"]=="switch","Direct Switch");
        b.family="ps";b.outputStatus="fallback";
        check(!DescribeFind102(v,frame,true,never)&&(string)v["padMode"]=="mixed","Passthrough uses the physical family");
        a.outputStatus=b.outputStatus="waiting";
        check(!DescribeFind102(v,frame,true,never)&&(string)v["padMode"]=="unknown","Waiting is not an active output");
        check(Targets102(frame).SequenceEqual(new long[]{11,12}),"Independent diagnostic sessions");
        b.rumble=false;
        check(Targets102(frame).SequenceEqual(new long[]{11}),"No pulse for unsupported hardware");
        b.rumble=true;b.session81=11;
        check(Targets102(frame).SequenceEqual(new long[]{11}),"Duplicate session filtered");
        b.session81=0;a.session81=-1;
        check(Targets102(frame).Length==0,"Reject missing or invalid sessions");
        check(!DescribeFind102(v,null,true,never)&&(int)v["padsConnected"]<0,"Stale bridge does not invent data");
        check(DescribeFind102(v,null,false,i=>i==1?0x102:-1)&&(int)v["padsConnected"]==1&&(string)v["padMode"]=="xbox"&&((string)v["pad"]).Contains("Baja"),"Wireless low battery fallback");
        check(!DescribeFind102(v,null,false,i=>-1)&&(int)v["padsConnected"]==0&&(string)v["padMode"]=="none","Disconnected state");
        using(var memory=MemoryMappedFile.CreateNew(null,32768))
        using(var view=memory.CreateViewAccessor()){
            var now=DateTime.UtcNow.Ticks;
            var raw=Encoding.UTF8.GetBytes(Json4(frame));
            view.WriteArray(12,raw,0,raw.Length);view.Write(8,raw.Length);view.Write(0,now);
            check(ReadFind102(view,now).pads.Length==2,"Valid frame");
            check(ReadFind102(view,now+TimeSpan.TicksPerSecond*3)==null,"Expired frame");
            check(ReadFind102(view,now-TimeSpan.TicksPerSecond*3)==null,"Future frame");
            view.Write(8,65536);
            check(ReadFind102(view,now)==null,"Oversized frame");
            view.Write(0,0L);
            check(!WriteFind102(view,11,now,0,()=>false)&&view.ReadInt64(0)==0,"No pulse after revocation");
            check(WriteFind102(view,11,now,0,()=>true)&&view.ReadInt64(8)==11&&view.ReadInt64(16)==now,"First motor session");
            check(!WriteFind102(view,12,now+1,0,()=>true)&&view.ReadInt64(8)==11,"Respect live diagnostic");
            check(!WriteFind102(view,12,now+1,now,()=>false)&&view.ReadInt64(8)==11,"Recheck permission between players");
            check(WriteFind102(view,12,now+1,now,()=>true)&&view.ReadInt64(8)==12,"Session handoff");
            EndFind102(view,now);
            check(view.ReadInt64(0)==now+1,"Never clear another test");
            EndFind102(view,now+1);
            check(view.ReadInt64(0)==0,"Release owned diagnostic");
        }
    }
}
