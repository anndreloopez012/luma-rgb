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
    internal bool FreshAccept181{get;private set;}
    internal void Reset(){for(int i=0;i<8;i++)Drop(i);LastSeat=0;FreshAccept181=false;lastFrame183=0;}
    // A Windows slot can be reassigned immediately after disconnect. Negative
    // identities are local to this reader and valid only for one connection.
    long windowsGeneration183;
    internal bool Connected185(long owner){
        return owner!=0&&Array.IndexOf(session,owner)>=0;
    }
    long WindowsSeat183(int i){
        if(session[i]>=0)session[i]=--windowsGeneration183;
        return session[i];
    }
    // A held direction must not consume a second controller's fresh edge.
    // Resolve only one library action per sample. A simultaneous cancel wins
    // over confirmation, including when enumeration order changes.
    internal static int Rank183(Keys key,bool held){
        return key==Keys.None?0:key==Keys.Escape?3:held?1:2;
    }
    struct Choice183 {
        internal Keys key;
        internal long owner;
        internal bool clean;
        int rank;
        internal void Offer(Keys action,int before,int current,long seat){
            if(action==Keys.None)return;
            int priority=Rank183(action,before==current);
            if(priority<=rank)return;
            key=action;owner=seat;clean=before==0&&current==4096;rank=priority;
        }
    }
    Keys Select183(Choice183 pick){
        LastSeat=pick.owner;FreshAccept181=pick.clean;
        return pick.key;
    }
    // Keep the connection identities when a confirmation dialogue requires
    // every pad to return to neutral. An actual disconnect still calls Drop.
    internal Keys PanelAction183(Keys key,bool confirm){
        if(key==Keys.F2)key=Keys.Up;
        if(confirm&&key!=Keys.None){
            for(int i=0;i<8;i++){last[i]=-1;repeat[i]=0;}
            if(key==Keys.Enter&&!FreshAccept181)return Keys.None;
        }
        return key;
    }
    static readonly Func<uint,byte[],int> readX183=XInputGetState;
    internal Keys Read(){
        Keys result;
        shownFrame=null;xOnline=xMoving=0;LastSeat=0;FreshAccept181=false;
        if(Bridge!=null){
            var frame=Bridge();
            if(ReadBridge(frame,DateTime.UtcNow.Ticks,clock.ElapsedMilliseconds,out result)){
                shownFrame=frame;
                return result;
            }
        }
        if(ReadX183(readX183,clock.ElapsedMilliseconds,out result))return result;
        return ReadGeneric175(readWinMM,clock.ElapsedMilliseconds);
    }
    internal bool ReadX183(Func<uint,byte[],int> read,long now,out Keys result){
        xOnline=xMoving=0;
        var pick=new Choice183();
        try{
            for(int i=0;i<4;i++){
                if(read((uint)i,data)!=0){if(!fallback)Drop(i);continue;}
                if(fallback){Reset();fallback=false;}
                xOnline|=1<<i;
                if(data[4]!=0||data[5]!=0||data[6]>63||data[7]>63||Math.Abs((int)BitConverter.ToInt16(data,8))>9800||
                    Math.Abs((int)BitConverter.ToInt16(data,10))>9800||Math.Abs((int)BitConverter.ToInt16(data,12))>9800||
                    Math.Abs((int)BitConverter.ToInt16(data,14))>9800)xMoving|=1<<i;
                int before=last[i];
                var next=Step(i,BitConverter.ToUInt16(data,4),BitConverter.ToInt16(data,8),
                    BitConverter.ToInt16(data,10),BitConverter.ToInt16(data,12),BitConverter.ToInt16(data,14),
                    data[6],data[7],now);
                pick.Offer(next,before,last[i],WindowsSeat183(i));
            }
        }catch(DllNotFoundException){}catch(EntryPointNotFoundException){}
        result=Select183(pick);
        return xOnline!=0;
    }
    // Last resort only. WinMM can expose the same pad as XInput.
    // Never merge these channels with either higher-priority input source.
    readonly uint[] generic=new uint[13];
    static readonly Func<uint,uint[],int> readWinMM=Luz.GenericClassic;
    internal Keys ReadGeneric175(Func<uint,uint[],int> read,long now){
        if(!fallback){Reset();fallback=true;}
        xOnline=xMoving=0;LastSeat=0;FreshAccept181=false;
        var pick=new Choice183();
        for(int i=0;i<8;i++){
            Array.Clear(generic,0,generic.Length);
            generic[0]=52;generic[1]=255;generic[10]=65535;
            if(read((uint)i,generic)!=0){Drop(i);continue;}
            uint buttons=generic[8],pov=generic[10];
            int mask=pov>=36000?0:pov<4500||pov>=31500?1:pov<13500?8:pov<22500?2:4;
            // Preserve the existing generic A, B, X, Y, shoulder and back mapping.
            mask|=(int)((buttons&15)<<12|(buttons&48)<<4|(buttons&64)>>1|(buttons&128)>>3);
            int x=(int)Math.Min(65535U,generic[2])-32768;
            int y=32767-(int)Math.Min(65535U,generic[3]);
            xOnline|=1<<i;
            if(buttons!=0||mask!=0||Math.Abs(x)>9800||Math.Abs(y)>9800)xMoving|=1<<i;
            int before=last[i];
            var key=Step(i,mask,x,y,0,0,0,0,now);
            pick.Offer(key,before,last[i],WindowsSeat183(i));
        }
        return Select183(pick);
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
    internal static int GenericClassic(uint index,uint[] data){
        try{return joyGetPosEx(index,data);}
        catch(DllNotFoundException){return -1;}
        catch(EntryPointNotFoundException){return -1;}
    }
}
