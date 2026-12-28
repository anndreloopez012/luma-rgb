using System;
using System.Linq;
using Keys=System.Windows.Forms.Keys;
using Frame=Luz.Pads62;
using Seat=Luz.LivePad62;

internal sealed partial class ClassicHost {
    // All frames are in-memory. Do not attach to a live controller bridge.
    static void CheckCoop183(){
        CheckCoop184();
        var controller=new ClassicController();
        var pads=Enumerable.Range(1,8).Select(i=>new Seat{session81=i,player132=i,
            mask161=0,route81=i+50,virtualOn=true}).ToArray();
        var frame=new Frame{sample68=TimeSpan.TicksPerSecond*10,pads=pads};
        long ms=0;
        Func<Keys> scan=()=>{
            Keys k;
            Require(controller.ReadBridge(frame,frame.sample68,ms+=50,out k),"bridge keeps exclusive ownership");
            return k;
        };
        Require(scan()==Keys.None,"eight neutral sessions");
        pads[0].mask161=8;
        Require(scan()==Keys.Right&&controller.LastSeat==1,"first player navigation");
        ms+=600;pads[7].mask161=4096;
        Require(scan()==Keys.Enter&&controller.LastSeat==8&&controller.FreshAccept181,"fresh J8 action outranks J1 repeat");
        pads[0].mask161=pads[7].mask161=0;scan();
        pads[0].mask161=4096;pads[7].mask161=8192;
        Require(scan()==Keys.Escape&&controller.LastSeat==8&&!controller.FreshAccept181,"cancel wins over simultaneous A");
        pads[0].mask161=pads[7].mask161=0;scan();
        frame.sample68+=TimeSpan.TicksPerMillisecond*20;
        pads[0].stamp161=2;pads[0].edge161=4;
        Require(scan()==Keys.Left,"edge before stale sample");
        frame.sample68-=TimeSpan.TicksPerMillisecond*20;pads[0].mask161=4096;
        Require(scan()==Keys.None&&controller.LastSeat==0,"out-of-order A ignored");
        pads[0].mask161=0;frame.sample68+=TimeSpan.TicksPerMillisecond*20;
        Require(scan()==Keys.None,"no replay on resuming");
        for(int kind=0;kind<3;kind++){
            if(kind==0)pads[1].session81=1;
            if(kind==1)pads[1].player132=1;
            if(kind==2)pads[1].route81=51;
            pads[0].mask161=4096;pads[1].mask161=16384;pads[7].mask161=8;
            Require(scan()==Keys.Right&&controller.LastSeat==8,"collision leaves independent J8 usable");
            pads[1].session81=pads[1].player132=2;pads[1].route81=52;
            pads[7].mask161=0;
            Require(scan()==Keys.None,"repaired seats require neutral");
            pads[0].mask161=pads[1].mask161=0;scan();
            pads[1].mask161=4096;
            Require(scan()==Keys.Enter&&controller.LastSeat==2,"independent action on repaired J2");
            pads[1].mask161=0;scan();
        }
        // Exercise the unbridged readers with sparse indices. Reusing the
        // Windows slot must not re-use its previous confirmation authority.
        CheckWindowsSeats183(true);
        CheckWindowsSeats183(false);
        Luz.PanelSeats183(Require);
    }
    static void CheckWindowsSeats183(bool xbox){
        var pad=new ClassicController();
        int max=xbox?4:8,active=(1<<max)-1;
        var masks=new int[max];
        var seats=new long[max];
        long ms=0;
        Func<uint,byte[],int> xi=(i,bytes)=>{
            if((active&(1<<((int)i)))==0)return 1167;
            Array.Clear(bytes,0,bytes.Length);
            bytes[4]=(byte)masks[i];bytes[5]=(byte)(masks[i]>>8);
            return 0;
        };
        Func<uint,uint[],int> mm=(i,data)=>{
            if((active&(1<<((int)i)))==0)return 1;
            data[2]=data[3]=32768;
            data[8]=(uint)masks[i]>>12;
            if(masks[i]==2)data[10]=18000;
            return 0;
        };
        Func<Keys> scan=()=>{
            ms+=45;
            if(!xbox)return pad.ReadGeneric175(mm,ms);
            Keys key;
            Require(pad.ReadX183(xi,ms,out key),"XInput connected");
            return key;
        };
        Require(scan()==Keys.None&&pad.xOnline==active,"Windows neutral");
        for(int i=0;i<max;i++){
            masks[i]=4096;
            Require(scan()==Keys.Enter&&pad.FreshAccept181&&pad.LastSeat<0,"fresh Windows A");
            seats[i]=pad.LastSeat;
            masks[i]=0;scan();
        }
        Require(seats.Distinct().Count()==max,"distinct Windows owners");
        int end=max-1;
        masks[0]=2;
        Require(scan()==Keys.Down&&pad.LastSeat==seats[0],"first Windows seat navigates");
        masks[end]=4096;ms+=600;
        Require(scan()==Keys.Enter&&pad.LastSeat==seats[end],"Windows action beats a held direction");
        active&=~1;
        Require(scan()==Keys.None&&pad.xOnline==active,"Windows disconnect");
        Require(!pad.Connected185(seats[0])&&pad.Connected185(seats[end]),"only the disconnected owner loses authority");
        masks[0]=4096;active|=1;
        Require(scan()==Keys.None,"ignore held button on reassigned slot");
        masks[0]=masks[end]=0;scan();
        masks[0]=4096;
        Require(scan()==Keys.Enter&&pad.LastSeat!=seats[0]&&pad.FreshAccept181,"new Windows owner cannot confirm old selection");
        masks[end]=8192;
        Require(scan()==Keys.Escape&&pad.LastSeat==seats[end],"other Windows slot retains owner");
        masks[0]=masks[end]=0;scan();
        masks[end]=2;
        Require(pad.PanelAction183(scan(),true)==Keys.Down,"last Windows slot can choose in the overlay");
        ms+=600;
        Require(pad.PanelAction183(scan(),true)==Keys.None,"held selection never repeats during confirmation");
        masks[end]=4096;
        Require(pad.PanelAction183(scan(),true)==Keys.None,"overlay requires a neutral state after selection");
        masks[end]=0;scan();masks[end]=4096;
        Require(pad.PanelAction183(scan(),true)==Keys.Enter&&pad.LastSeat==seats[end],"fresh overlay A belongs to choosing slot");
    }
}

partial class Luz {
    internal static void PanelSeats183(Action<bool,string> check){
        // The preview has no active hub or signal source. Only synthetic frames
        // can be submitted and neither the real desktop nor a game is targeted.
        using(var sheet=new Sheet154(null,new Destination154(IntPtr.Zero),true))sheet.ExerciseSeats183(check);
    }
    sealed partial class Sheet154 {
        internal void ExerciseSeats183(Action<bool,string> check){
            var a=new Seat{id="same",session81=7,player132=1};
            var b=new Seat{id="same",session81=8,player132=2};
            var frame=new Frame{pads=new[]{a,b}};
            long seat=0,ms=0;
            Func<int,int,Keys> read=(u,v)=>{
                a.menu152=u;b.menu152=v;
                return SampleFrame183(frame,ms+=500,true,out seat);
            };
            check(read(0,0)==Keys.None&&read(32,0)==Keys.Down&&seat==7,"independent side panel inputs");
            check(read(32,1)==Keys.Enter&&seat==8,"side panel accepts guest over owner repeat");
            read(0,0);b.player132=1;
            check(read(1,2)==Keys.None,"ambiguous side panel seats blocked");
            b.player132=2;
            check(read(1,2)==Keys.None,"held actions ignored after conflict");
            read(0,0);Sub("quit");read(0,0);
            int calls=0;
            entries[1].run=()=>{calls++;};
            Action<int,int> press=(u,v)=>{
                var k=read(u,v);if(k!=Keys.None)NavigatePad158(k,seat);
            };
            press(32,0);press(0,0);press(0,1);press(0,0);
            check(selected==1&&choicePad158==7&&calls==0,"second pad cannot confirm a first pad selection");
            press(1,2);
            check(page==""&&calls==0,"side panel cancel beats concurrent confirm");
            Sub("quit");entries[1].run=()=>{calls++;};
            press(0,0);press(32,0);press(0,0);
            check(selected==1&&choicePad158==7,"new choice armed");
            ForgetPanel184(); // focus transfer before the sheet would dismiss
            check(selected==0&&choicePad158==0&&feeds.Count==0,"focus loss revokes selection");
            Choose(1); // pointer moved over confirm
            press(0,0);press(0,1);
            check(calls==0&&selected==0&&page=="quit","an unowned choice cannot transfer to another pad");
            press(0,0);press(32,0);press(0,0);a.session81=9;
            press(0,1);
            check(calls==0&&selected==0&&choicePad158==0,"bridge replacement revokes the pending command");
            frame.sample68=DateTime.UtcNow.Ticks;
            press(0,0);press(0,32);press(0,0);
            check(selected==1&&choicePad158==8,"guest can initiate a new choice");
            frame.sample68-=10000;press(0,1);
            check(calls==0&&selected==0&&choicePad158==0,"older frame cannot replay an accept");
            frame.sample68=0;
            press(0,0);press(32,0);press(0,0);press(1,0);
            check(calls==1,"fresh same-seat confirmation still runs once");
        }
    }
}
