using System;
using System.Linq;
using Keys=System.Windows.Forms.Keys;
using Frame=Luz.Pads62;
using Seat=Luz.LivePad62;

internal sealed partial class ClassicController {
    internal Func<Frame> Bridge;
    internal bool RepeatUp;
    readonly long[] session=new long[8],route188=new long[8];
    readonly int[] player188=new int[8];
    readonly bool[] legacy188=new bool[8];
    readonly int[] seen=new int[8];
    bool bridged;
    long lastFrame183;
    static bool Active183(Seat p){
        return p!=null&&p.session81>0&&(p.mask161>=0&&p.mask161<=65535||Legacy(p));
    }
    internal static bool Conflict183(Seat a,Seat b){
        return a.session81==b.session81||a.player132>0&&a.player132==b.player132||
            a.virtualOn&&b.virtualOn&&a.route81>0&&a.route81==b.route81;
    }
    void Drop(int i){
        last[i]=-1;repeat[i]=0;session[i]=0;seen[i]=0;
    }
    static int Axis(int percent){return Math.Max(-100,Math.Min(100,percent))*327;}
    // Bridges before 16 expose the mapped face buttons and menu directions,
    // but no mask161. Require a complete SDL seat before consuming that ABI.
    // Never infer a Favorite gesture from the left stick (menu152 merges both).
    internal static bool Legacy(Seat p){
        return p!=null&&p.mask161==-1&&p.sdl&&p.session81>0&&p.player132>0&&
            p.id!=null&&p.id.Length==24&&p.menu152>=0&&p.menu152<2048;
    }
    static int LegacyMask(int menu,int ty){
        int mask=((menu&15)<<12)|((menu&240)>>4)|(menu&768);
        // Menu152 uses 19000 raw units, rounded to a 58% telemetry value.
        // Keep the upward stick gesture even at that exact threshold.
        if(ty<=-58&&(mask&1)!=0)mask=(mask&~1)|((mask&14)==0?65536:0);
        if((menu&1024)!=0)mask|=16;
        return mask;
    }
    readonly int[] oldAccept=new int[8];
    internal long LastSeat{get;private set;}
    // The bridge reports physical sessions, including DS4 and Switch modes.
    // While it owns input, do not poll another copy of the same controller.
    internal bool ReadBridge(Frame frame,long utc,long now,out Keys result){
        result=Keys.None;LastSeat=0;FreshAccept181=false;
        if(frame==null||frame.pads==null||frame.pads.Length==0||frame.pads.Length>8||
           !Array.Exists(frame.pads,Active183)){
            if(bridged){Reset();bridged=false;}
            return false;
        }
        if(!bridged){Reset();bridged=true;fallback=false;}
        if(frame.sample68<=0||frame.sample68>utc+TimeSpan.TicksPerMillisecond*200||
            utc-frame.sample68>TimeSpan.TicksPerSecond){Reset();return true;}
        // Ignore an older sample that arrived after a newer one. A clock
        // correction invalidates the old selection and requires neutral.
        if(frame.sample68<lastFrame183){
            long latest=lastFrame183;
            Reset();
            if(latest<=utc+TimeSpan.TicksPerMillisecond*200){
                // Preserve the watermark, but revoke any pending choice.
                lastFrame183=latest;return true;
            }
        }
        lastFrame183=frame.sample68;
        // Invalid and conflicting seats cannot own shortcuts. Keep valid
        // peers live, even while another pair is being re-enumerated.
        int usable=0;
        for(int n=0;n<frame.pads.Length;n++){
            var p=frame.pads[n];
            if(!Active183(p))continue;
            bool conflict=false;
            for(int m=0;m<frame.pads.Length;m++){
                if(n!=m&&Active183(frame.pads[m])&&Conflict183(p,frame.pads[m])){conflict=true;break;}
            }
            if(!conflict)usable|=1<<n;
        }
        // A disconnected seat can be reused only after a neutral sample.
        for(int i=0;i<8;i++){
            long id=session[i];if(id==0)continue;
            int n=0;
            for(;n<frame.pads.Length;n++)if((usable&(1<<n))!=0&&frame.pads[n].session81==id)break;
            // A route or player may be reassigned without a USB disconnect.
            // The new owner has to return to neutral before it can act.
            if(n==frame.pads.Length){Drop(i);continue;}
            if(player188[i]!=frame.pads[n].player132||route188[i]!=frame.pads[n].route81||
               legacy188[i]!=Legacy(frame.pads[n])){
                Drop(i);usable&=~(1<<n);
            }
        }
        var pick=new Choice183();
        for(int n=0;n<frame.pads.Length;n++){
            if((usable&(1<<n))==0)continue;
            var p=frame.pads[n];
            bool legacy=Legacy(p);
            int slot=Array.IndexOf(session,p.session81);
            if(slot<0){
                slot=Array.IndexOf(session,0L);
                if(slot<0)continue;
                session[slot]=p.session81;seen[slot]=legacy?p.sequence152:p.stamp161;oldAccept[slot]=p.accept152;
                player188[slot]=p.player132;route188[slot]=p.route81;legacy188[slot]=legacy;
            }
            int mask=p.mask161;
            if(legacy){
                mask=LegacyMask(p.menu152,p.ty);
                if(p.tl>=63)mask|=1024;
                if(p.tr>=63)mask|=2048;
                if(mask==0&&last[slot]==0){
                    if(p.accept152>oldAccept[slot])mask=4096;
                    // An old Up edge does not distinguish stick and D-pad.
                    // Ignore that one ambiguous released edge to protect favorites.
                    else if(p.sequence152>seen[slot]&&p.press152>0&&p.press152<=1024&&
                        p.press152!=16&&(p.press152&(p.press152-1))==0)mask=LegacyMask(p.press152,0);
                }
                oldAccept[slot]=p.accept152;seen[slot]=p.sequence152;
            }else{
                if(p.stamp161!=seen[slot]&&mask==0&&p.edge161>0&&p.edge161<=32768&&
                   (p.edge161&(p.edge161-1))==0&&last[slot]==0)mask=p.edge161;
                seen[slot]=p.stamp161;
            }
            int before=last[slot];
            var pressed=Step(slot,mask,Axis(p.tx),-Axis(p.ty),Axis(p.ux),-Axis(p.uy),0,0,now);
            pick.Offer(pressed,before,last[slot],p.session81);
        }
        result=Select183(pick);
        return true;
    }
}
internal sealed partial class ClassicHost {
    static void CheckLibraryPads(){
        CheckCoop183();
        CheckPreviewPads188();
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
        var old=new Seat{session81=45,sdl=true,player132=1,id=new string('0',24),accept152=4,sequence152=2};
        frame.pads=new[]{old,pads[1]};pads[1].mask161=0;
        Require(sample()==Keys.None,"mixed bridge neutral");
        old.menu152=16;old.ty=-58;
        Require(sample()==Keys.F2&&control.LastSeat==45,"old stick opens menu");
        old.ty=-70;Require(sample()==Keys.None,"legacy threshold stays one gesture");
        old.menu152=old.ty=0;sample();old.press152=16;old.sequence152++;
        Require(sample()==Keys.None,"old ambiguous release cannot favorite");
        old.menu152=16;Require(sample()==Keys.Up,"old physical d-pad up");
        old.menu152=0;sample();old.accept152++;
        Require(sample()==Keys.Enter&&sample()==Keys.None,"old short confirm once");
        old.menu152=128;Require(sample()==Keys.Right,"old right");
        old.menu152=0;sample();Array.Reverse(frame.pads);pads[1].mask161=4;
        Require(sample()==Keys.Left&&control.LastSeat==pads[1].session81,"mixed seats reorder");
        pads[1].mask161=0;sample();old.press152=32;old.sequence152++;
        Require(sample()==Keys.Down&&sample()==Keys.None,"old short down once");
        old.tr=67;Require(sample()==Keys.BrowserForward,"old trigger");
        old.tr=0;sample();
        using(var host=new ClassicHost(true)){
            var view=host.Canvas();host.BuildPhysicalGrid();
            var size=new System.Windows.Size(1280,720);
            view.Measure(size);view.Arrange(new System.Windows.Rect(size));view.UpdateLayout();
            var start=host.grid.Current;
            old.menu152=128;
            Require(host.PhysicalMove(sample())&&control.LastSeat==old.session81,"legacy WPF right");
            old.menu152=0;sample();pads[1].mask161=4;
            Require(host.PhysicalMove(sample())&&control.LastSeat==pads[1].session81&&host.grid.Current==start,
                "second seat WPF left");
            Require(!host.PhysicalMove(Keys.X)&&!host.PhysicalMove(Keys.Enter)&&host.grid.Current==start,
                "observer cannot activate actions");
        }
    }
}
