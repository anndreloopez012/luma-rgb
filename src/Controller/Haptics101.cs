using System;
using System.Runtime.InteropServices;

// Optional session-local measurement. SDL acceptance, motion and the
// player's perception are separate evidence. Never infer one from another.
public partial class Pad
{
    const uint SensorEvent101 = 0x659;
    [StructLayout(LayoutKind.Explicit,Size=128)]
    struct Reading101 {
        [FieldOffset(16)] public uint device;
        [FieldOffset(20)] public int type;
        [FieldOffset(24)] public float x;
        [FieldOffset(28)] public float y;
        [FieldOffset(32)] public float z;
        [FieldOffset(40)] public ulong time;
    }
    [DllImport(lib,CallingConvention=CallingConvention.Cdecl)]
    static extern int SDL_PeepEvents([Out] Reading101[] events,int count,int action,uint min,uint max);
    static readonly Reading101[] readings101=new Reading101[96];
    internal sealed class Movement101 {
        double energy,x,y,z;
        int n;
        ulong last;
        internal void Reset(){n=0;last=0;energy=x=y=z=0;}
        internal void Add(ulong stamp,double a,double b,double c){
            if(stamp!=0&&stamp==last)return;
            if(Double.IsNaN(a+b+c)||Math.Abs(a)+Math.Abs(b)+Math.Abs(c)>600)return;
            last=stamp;
            n++;
            // Welford sum of variance removes static gravity on all axes.
            var dx=a-x;var dy=b-y;var dz=c-z;
            x+=dx/n;y+=dy/n;z+=dz/n;
            energy+=dx*(a-x)+dy*(b-y)+dz*(c-z);
        }
        internal int Read(){
            int value=n<3?-1:(int)Math.Round(1000*Math.Sqrt(Math.Max(0,energy)/n));
            n=0;energy=x=y=z=0;
            return value;
        }
    }
    readonly Movement101 movement101=new Movement101();
    long window101,second101;
    int accel101=-1;
    static void ReadProbe101(long now){
        var p=probing81;
        if(p==null||!p.accelerometer)return;
        if(p.window101==0||now-p.window101>200){
            p.window101=now;p.accel101=-1;p.movement101.Reset();
        }
        // Bounded even if other sensors are producing events faster than
        // the message loop. Otherwise they would all be flushed by SDL.
        int count=SDL_PeepEvents(readings101,readings101.Length,2,SensorEvent101,SensorEvent101);
        for(int i=0;i<count;i++){
            var r=readings101[i];
            if(r.device==p.id&&r.type==1)p.movement101.Add(r.time,r.x,r.y,r.z);
        }
        if(now-p.window101>=65){p.accel101=p.movement101.Read();p.window101=now;}
    }
    bool StartProbe101(long now){
        if(!rumble||now<pulseUntil||SDL_RumbleGamepad(dev,54000,54000,460)==0)return false;
        second101=now+800;pulseUntil=now+1420;
        return true;
    }
    void ContinueProbe101(long now){
        if(second101==0)return;
        if(this!=probing81||now-second101>100||now>=pulseUntil){second101=0;return;}
        if(now<second101)return;
        second101=0;
        if(SDL_RumbleGamepad(dev,60000,60000,480)==0)pulseAccepted81=false;
    }
}
