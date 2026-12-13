using System;
using System.Collections.Generic;

// Standalone in-memory tests. Compile with src/Controller/*.cs and
// /main:FeedbackCheck81 /r:System.Web.Extensions.dll. No driver or SDL call.
public static class FeedbackCheck81
{
    public static int Main()
    {
        int count=0;
        Pad.CheckFeedback81((test,description)=>{
            if(!test)throw new Exception(description);
            count++;
        });
        Console.WriteLine("PASS Feedback 8.1 | "+count+" checks, no hardware");
        return 0;
    }
}

public partial class Pad
{
    internal static void CheckFeedback81(Action<bool,string> check)
    {
        var packet=new byte[48];
        packet[0]=48;packet[4]=2;packet[8]=3;packet[12]=4;packet[14]=8;
        packet[17]=160;packet[19]=47;
        ushort low,high;
        check(XboxPad.DecodeRumble81(packet,3,false,out low,out high)&&low==40960&&high==12032,"both body motors");
        packet[21]=7;packet[23]=240;
        check(XboxPad.DecodeRumble81(packet,3,false,out low,out high)&&low==40960&&high==61440,"strongest motor per side");
        packet[17]=packet[19]=0;
        check(XboxPad.DecodeRumble81(packet,3,false,out low,out high)&&low==1792&&high==61440,"trigger-only feedback");
        check(!XboxPad.DecodeRumble81(packet,4,false,out low,out high),"wrong player");
        check(!XboxPad.DecodeRumble81(new byte[47],3,false,out low,out high),"truncated message");
        foreach(int offset in new[]{0,1,4,6,9,13,14,15}){
            packet[offset]++;
            check(!XboxPad.DecodeRumble81(packet,3,false,out low,out high),"malformed header "+offset);
            packet[offset]--;
        }
        packet[12]=5;packet[14]=32;
        check(XboxPad.DecodeRumble81(packet,3,true,out low,out high)&&low==0&&high==0,"DS4 lightbar is not a trigger");
        packet[17]=123;
        check(XboxPad.DecodeRumble81(packet,3,true,out low,out high)&&low==31488&&high==0,"DS4 body rumble");
        check(!XboxPad.DecodeRumble81(packet,3,false,out low,out high),"mismatched output profile");

        var saved=sendMotor81;
        try{
            var a=new Pad{dev=new IntPtr(1),rumble=true};
            var b=new Pad{dev=new IntPtr(2),rumble=true};
            bool accept=true;
            int calls=0,owner=0,lastLow=0,lastHigh=0;
            uint duration=0;
            sendMotor81=delegate(IntPtr device,ushort left,ushort right,uint ms){
                calls++;owner=device.ToInt32();lastLow=left;lastHigh=right;duration=ms;
                return accept?(byte)1:(byte)0;
            };
            a.RouteMotor81(100,1,0x40ff,true,true,50);
            check(calls==1&&owner==1&&lastLow==32767&&lastHigh==8224&&duration==460,"profile gain");
            a.RouteMotor81(110,1,-1,true,true,50);
            check(calls==1&&a.feedback81==1&&a.motor81==1,"no busy repeats");
            a.RouteMotor81(300,1,-1,true,true,50);
            a.RouteMotor81(500,1,-1,true,true,50);
            check(calls==3&&a.motor81==3&&a.feedback81==1&&a.rumbleLink81=="active","continuous state renewed");
            a.RouteMotor81(520,1,-1,true,true,100);
            check(lastLow==65535&&a.motor81==4,"gain change applies immediately");
            a.RouteMotor81(540,1,0,true,true,100);
            check(duration==0&&lastHigh==0&&lastLow==0&&a.motorStops81==1&&a.rumbleLink81=="ready","immediate stop");
            a.RouteMotor81(550,1,0,true,true,100);
            check(a.motorStops81==1&&calls==5,"idle stop is idempotent");
            a.pulseUntil=1200;
            a.RouteMotor81(600,1,0xffff,true,true,100);
            a.RouteMotor81(810,1,-1,true,true,100);
            check(calls==5&&a.rumbleLink81=="paused","direct test protected");
            b.RouteMotor81(810,2,0x8000,true,true,100);
            check(owner==2&&b.motor81==1&&b.motorStops81==0&&b.feedback81==1,"second player is independent");
            a.RouteMotor81(1210,1,-1,true,true,100);
            check(owner==1&&lastLow==65535&&a.motor81==5,"game command pending during test");
            a.pulseUntil=1900;
            a.RouteMotor81(1280,1,0,true,true,100);
            a.RouteMotor81(1910,1,-1,true,true,100);
            check(a.motor81==5&&a.motorStops81==1&&calls==7,"stop during test cancels pending game effect only");
            b.RouteMotor81(1920,2,-1,true,false,100);
            check(owner==2&&b.motorStops81==1&&b.rumbleLink81=="paused","isolation loss stops only that player");
            b.RouteMotor81(1930,2,-1,true,true,100);
            check(b.motor81==1,"no stale replay on rearm");
            b.RouteMotor81(1950,2,0xff,true,true,100);
            b.RouteMotor81(1960,2,-1,true,true,0);
            check(b.rumbleLink81=="muted"&&b.motorStops81==2,"zero gain terminates the effect");
            b.RouteMotor81(1970,2,0xff,true,true,100);
            b.RouteMotor81(1980,3,-1,true,true,100);
            check(b.motorStops81==3&&b.rumbleLink81=="ready","new virtual connection clears previous output");
            b.RouteMotor81(2000,3,0xff,true,true,100);
            b.RouteMotor81(2010,3,-1,false,true,100);
            check(b.motorStops81==4&&b.rumbleLink81=="unavailable","provider return channel lost");
            a.RouteMotor81(2100,1,0xff,true,true,100);
            a.RouteMotor81(6000,1,-1,true,true,100);
            check(duration==100,"last renewal bounded by watchdog");
            a.RouteMotor81(6100,1,-1,true,true,100);
            check(a.motorStops81==2&&duration==0,"lost game stop expires");
            accept=false;
            a.RouteMotor81(6200,1,0xff,true,true,100);
            a.RouteMotor81(6250,1,-1,true,true,100);
            check(a.motorErrors81==1&&a.rumbleLink81=="error","bounded retry after SDL refusal");
            accept=true;
            a.RouteMotor81(6500,1,-1,true,true,100);
            check(a.rumbleLink81=="active"&&duration>0,"recover rejected output");
            a.currentStatus="ready";
            a.RouteMotor81(6600,0,-1,false,false,100);
            check(a.motorStops81==3&&a.rumbleLink81=="native","stop on return to native");
            a.rumble=false;
            a.RouteMotor81(6700,5,0xff,true,true,100);
            check(a.rumbleLink81=="unsupported"&&duration==0,"physical capability required");
        }finally{sendMotor81=saved;}
    }
}
