using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using Keys=System.Windows.Forms.Keys;

// The receiver can stay plugged in while its controller sleeps. Count only
// present USB parents, separately from live bridge sessions and Xbox outputs.
internal static class ClassicPadHealth179 {
    const uint UsbPresent=0x101, BufferSmall=0x1A;
    const string Parent=@"USB\VID_057E&PID_2009\";
    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern uint CM_Get_Device_ID_List_SizeW(out uint chars,string filter,uint flags);
    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern uint CM_Get_Device_ID_ListW(string filter,[Out] char[] ids,uint chars,uint flags);

    internal static int Parents(char[] ids){
        int total=0;
        for(int start=0;start<ids.Length;){
            int end=Array.IndexOf(ids,'\0',start);
            if(end<0)return -1;
            if(end==start)return total;
            // Never retain, log or expose an instance identifier.
            if(end-start>Parent.Length&&Array.IndexOf(ids,'\\',start+Parent.Length,end-start-Parent.Length)<0){
                int i=0;
                while(i<Parent.Length&&Char.ToUpperInvariant(ids[start+i])==Parent[i])i++;
                if(i==Parent.Length)total++;
            }
            start=end+1;
        }
        return -1;
    }
    internal static int UsbCount(){
        try{
            for(int attempt=0;attempt<2;attempt++){
                uint chars;
                if(CM_Get_Device_ID_List_SizeW(out chars,"USB",UsbPresent)!=0||chars==0||chars>524288)return -1;
                var ids=new char[chars];
                uint result=CM_Get_Device_ID_ListW("USB",ids,chars,UsbPresent);
                if(result==0)return Parents(ids);
                if(result!=BufferSmall)break; // hotplug between size and read
            }
        }catch(DllNotFoundException){}catch(EntryPointNotFoundException){}
        return -1;
    }
    // A slow driver cannot block the UI or create a backlog of pending work.
    // Drawing the active test drives polling. No timer outlives the panel.
    static readonly Stopwatch clock=Stopwatch.StartNew();
    static int busy,usb=-1,xbox=-1;
    static long due,usbAt=-5000,xboxAt=-5000;
    internal static void Sample(out int receivers,out int outputs){
        long ms=clock.ElapsedMilliseconds;
        if(ms>=due&&Interlocked.CompareExchange(ref busy,1,0)==0){
            due=ms+1500;
            if(!ThreadPool.QueueUserWorkItem(delegate{
                try{
                    Keys unused;int owner;
                    // A disposable input reader, never the launcher's edge state.
                    xbox=new ClassicController().PassiveXInput(clock.ElapsedMilliseconds,false,out unused,out owner);
                    Interlocked.Exchange(ref xboxAt,clock.ElapsedMilliseconds);
                    usb=UsbCount();
                    Interlocked.Exchange(ref usbAt,clock.ElapsedMilliseconds);
                }finally{Interlocked.Exchange(ref busy,0);}
            }))Interlocked.Exchange(ref busy,0);
        }
        receivers=ms-Interlocked.Read(ref usbAt)>4000?-1:usb;
        outputs=ms-Interlocked.Read(ref xboxAt)>4000?-1:xbox;
    }
}
