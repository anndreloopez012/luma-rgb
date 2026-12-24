using System;
using System.Linq;
using Keys=System.Windows.Forms.Keys;
using Frame=Luz.Pads62;
using Seat=Luz.LivePad62;

internal sealed partial class ClassicController {
    internal Func<Frame> Bridge;
    internal bool RepeatUp;
    readonly long[] session=new long[8];
    readonly int[] seen=new int[8];
    bool bridged;
    void Drop(int i){
        last[i]=-1;repeat[i]=0;session[i]=0;seen[i]=0;
    }
    static int Axis(int percent){return Math.Max(-100,Math.Min(100,percent))*327;}
    // The bridge reports physical sessions, including DS4 and Switch modes.
    // While it owns input, do not poll another copy of the same controller.
    internal bool ReadBridge(Frame frame,long utc,long now,out Keys result){
        result=Keys.None;
        if(frame==null||frame.pads==null||frame.pads.Length==0||frame.pads.Length>8||
           !Array.Exists(frame.pads,p=>p!=null&&p.mask161>=0&&p.session81>0)){
            if(bridged){Reset();bridged=false;}
            return false;
        }
        if(!bridged){Reset();bridged=true;fallback=false;}
        if(frame.sample68<=0||frame.sample68>utc+TimeSpan.TicksPerMillisecond*200||
            utc-frame.sample68>TimeSpan.TicksPerSecond){Reset();return true;}
        // Locate by session instead of enumeration index. A disconnected
        // seat can be reused only after a complete neutral reading.
        for(int i=0;i<8;i++){
            long id=session[i];if(id==0)continue;
            if(!Array.Exists(frame.pads,p=>p!=null&&p.session81==id))Drop(i);
        }
        int used=0;
        foreach(var p in frame.pads){
            if(p==null||p.mask161<0||p.mask161>65535||p.session81<=0)continue;
            int slot=Array.IndexOf(session,p.session81);
            if(slot<0){
                slot=Array.IndexOf(session,0L);
                if(slot<0)continue;
                session[slot]=p.session81;seen[slot]=p.stamp161;
            }
            if((used&(1<<slot))!=0)continue;
            used|=1<<slot;
            int mask=p.mask161;
            if(p.stamp161!=seen[slot]&&mask==0&&p.edge161>0&&p.edge161<=32768&&
               (p.edge161&(p.edge161-1))==0&&last[slot]==0)mask=p.edge161;
            seen[slot]=p.stamp161;
            var pressed=Step(slot,mask,Axis(p.tx),-Axis(p.ty),Axis(p.ux),-Axis(p.uy),0,0,now);
            if(result==Keys.None)result=pressed;
        }
        return true;
    }
}
internal sealed partial class ClassicHost {
    static void CheckLibraryPads(){
        long now=10*TimeSpan.TicksPerSecond;
        var control=new ClassicController();
        var pads=Enumerable.Range(1,8).Select(i=>new Seat{session81=i,mask161=0}).ToArray();
        var frame=new Frame{sample68=now,pads=pads};
        long time=0;
        Func<Keys> sample=()=>{Keys k;Require(control.ReadBridge(frame,now,time+=27,out k),"native bridge input");return k;};
        Require(sample()==Keys.None,"neutral bridge");
        for(int i=0;i<8;i++){
            pads[i].mask161=4096;Require(sample()==Keys.Enter,"accept per controller "+i);
            Array.Reverse(frame.pads);Require(sample()==Keys.None,"hold after reordering");Array.Reverse(frame.pads);
            pads[i].mask161=0;sample();
        }
        pads[2].stamp161=1;pads[2].edge161=512;
        Require(sample()==Keys.PageDown&&sample()==Keys.None,"short tap consumed once");
        pads[0].mask161=1;pads[1].mask161=1;
        Require(sample()==Keys.Up,"single shared navigation event");
        time+=600;Require(sample()==Keys.None,"favorite never repeats on hold");
        control.RepeatUp=true;time+=600;Require(sample()==Keys.Up,"repeat in menus");
        pads[0].mask161=pads[1].mask161=0;sample();
        pads[7].uy=-90;Require(sample()==Keys.F7,"right stick awards");
        pads[7].uy=0;sample();pads[7].ty=-85;Require(sample()==Keys.F2,"left stick never toggles favorite");
        pads[7].ty=0;sample();pads[7].mask161=16384;pads[7].session81=808;
        Require(sample()==Keys.None,"hotplug already pressed");
        pads[7].mask161=0;sample();pads[7].mask161=16384;Require(sample()==Keys.X,"reconnected eighth controller");
        frame.sample68=1;Require(sample()==Keys.None,"stale");
        frame.sample68=now;Require(sample()==Keys.None,"resume needs neutral");
        control.Reset();Require(sample()==Keys.None,"foreground requires neutral");
        Keys ignored;
        Require(!control.ReadBridge(new Frame{pads=new[]{new Seat{session81=43}}},now,0,out ignored),"old bridge uses existing route");
    }
}
