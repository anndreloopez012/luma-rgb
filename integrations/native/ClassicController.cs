using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Keys=System.Windows.Forms.Keys;

// Scoped to the focused window. Only direction buttons repeat. A held button
// cannot confirm the screen it just opened. Different pads never share edges.
internal sealed partial class ClassicController {
    [DllImport("xinput1_4.dll")] static extern int XInputGetState(uint index,[Out] byte[] value);
    readonly int[] last={-1,-1,-1,-1,-1,-1,-1,-1};
    readonly long[] repeat=new long[8];
    readonly byte[] data=new byte[16];
    readonly Stopwatch clock=Stopwatch.StartNew();
    bool fallback;
    internal void Reset(){for(int i=0;i<8;i++)Drop(i);}
    internal Keys Read(){
        Keys result=Keys.None;bool found=false;
        shownFrame=null;xOnline=xMoving=0;
        if(Bridge!=null){
            var frame=shownFrame=Bridge();
            if(ReadBridge(frame,DateTime.UtcNow.Ticks,clock.ElapsedMilliseconds,out result))return result;
        }
        try{
            for(int i=0;i<4;i++){
                if(XInputGetState((uint)i,data)!=0){if(!fallback||i!=0)last[i]=-1;continue;}
                if(fallback){Reset();fallback=false;}
                xOnline|=1<<i;
                if(data[4]!=0||data[5]!=0||data[6]>63||data[7]>63||Math.Abs((int)BitConverter.ToInt16(data,8))>9800||
                    Math.Abs((int)BitConverter.ToInt16(data,10))>9800||Math.Abs((int)BitConverter.ToInt16(data,12))>9800||
                    Math.Abs((int)BitConverter.ToInt16(data,14))>9800)xMoving|=1<<i;
                found=true;
                var next=Step(i,BitConverter.ToUInt16(data,4),BitConverter.ToInt16(data,8),
                    BitConverter.ToInt16(data,10),BitConverter.ToInt16(data,12),BitConverter.ToInt16(data,14),
                    data[6],data[7],clock.ElapsedMilliseconds);
                if(result==Keys.None)result=next;
            }
        }catch(DllNotFoundException){}
        if(found){fallback=false;return result;}
        int bits=Luz.GenericClassic();
        if(!fallback){Reset();fallback=true;}
        return Step(0,bits,0,0,0,0,0,0,clock.ElapsedMilliseconds);
    }
    internal Keys Step(int i,int buttons,int lx,int ly,int rx,int ry,int lt,int rt,long now){
        if(buttons<0){last[i]=-1;return Keys.None;}
        int s=buttons;
        if((buttons&15)==0&&Math.Max(Math.Abs(lx),Math.Abs(ly))>19000)
            s|=Math.Abs(lx)>Math.Abs(ly)?(lx>0?8:4):(ly>0?65536:2);
        if(Math.Max(Math.Abs(rx),Math.Abs(ry))>21000)
            s|=Math.Abs(rx)>Math.Abs(ry)?(rx>0?131072:262144):(ry>0?524288:1048576);
        if(lt>=160)s|=1024;if(rt>=160)s|=2048;
        int old=last[i];if(old<0&&s!=0)return Keys.None;
        last[i]=s;if(s==0)return Keys.None;
        int edge=s&~old;
        if((edge&8192)!=0)return Keys.Escape;
        if((edge&16)!=0)return Keys.Home;
        if((edge&32)!=0)return Keys.Escape;
        if((edge&64)!=0)return Keys.Tab;
        if((edge&128)!=0)return Keys.F6;
        if((edge&256)!=0)return Keys.PageUp;
        if((edge&512)!=0)return Keys.PageDown;
        if((edge&1024)!=0)return Keys.BrowserBack;
        if((edge&2048)!=0)return Keys.BrowserForward;
        if((edge&4096)!=0)return Keys.Enter;
        if((edge&16384)!=0)return Keys.X;
        if((edge&32768)!=0)return Keys.Y;
        if((edge&131072)!=0)return Keys.F10;
        if((edge&262144)!=0)return Keys.F11;
        if((edge&524288)!=0)return Keys.F7;
        if((edge&1048576)!=0)return Keys.F9;
        if((s&~(15|65536))!=0||s!=old&&edge==0||s==old&&now<repeat[i])return Keys.None;
        repeat[i]=now+(s==old?105:390);
        if((s&65536)!=0)return edge==0&&!RepeatUp?Keys.None:Keys.F2;
        if((s&1)!=0)return edge==0&&!RepeatUp?Keys.None:Keys.Up;
        if((s&2)!=0)return Keys.Down;
        if((s&4)!=0)return Keys.Left;
        if((s&8)!=0)return Keys.Right;
        return Keys.None;
    }
}
partial class Luz {
    internal static int GenericClassic(){
        try{return PadInput60(true);}catch{return -1;}
    }
}
