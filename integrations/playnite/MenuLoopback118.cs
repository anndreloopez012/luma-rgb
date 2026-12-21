using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

public sealed partial class LumaCollections
{
    // COM must be able to query the completion interface on the managed callback.
    [ComVisible(true), Guid("41D949AB-9862-444A-80F6-C261334DA5EB"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IMenuActivation118 {
        [PreserveSig] int ActivateCompleted(IntPtr operation);
    }
    [ComVisible(true),Guid("94EA2B94-E9CC-49E0-C0FF-EE64CA8F5B90"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAgileMenu118 {}

    // WASAPI process loopback. There is deliberately no endpoint enumerator,
    // capture device or system-wide fallback. The caller supplies the game PID.
    internal static class MenuLoopback118
    {
        const int Rate=44100,FrameBytes=4,Header=44;
        const string ProcessLoopback=@"VAD\Process_Loopback";
        const uint Loopback=0x20000,EventCallback=0x40000,AutoConvertPcm=0x80000000;
        const uint Silent=2;
        static readonly bool supported=HasProcessLoopback();
        internal static bool Supported { get { return supported; } }

        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
        struct VersionInfo {
            internal int size,major,minor,build,platform;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] internal string servicePack;
        }
        [DllImport("ntdll.dll")] static extern int RtlGetVersion(ref VersionInfo version);
        static bool HasProcessLoopback(){
            try{
                var v=new VersionInfo{size=Marshal.SizeOf(typeof(VersionInfo))};
                return RtlGetVersion(ref v)==0&&v.major>=10&&v.build>=20348;
            }catch{return false;}
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Variant {
            internal ushort type,reserved1,reserved2,reserved3;
            internal int size;
            internal IntPtr data;
        }
        [StructLayout(LayoutKind.Sequential,Pack=2)]
        struct Wave {
            internal ushort format,channels;
            internal uint rate,bytes;
            internal ushort alignment,bits,extra;
        }
        [ComImport,Guid("72A22D78-CDE4-431D-B8CC-843A71199B6D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IActivation {
            [PreserveSig] int GetActivateResult(out int hr,[MarshalAs(UnmanagedType.IUnknown)] out object instance);
        }
        [ComImport,Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IClient {
            [PreserveSig] int Initialize(int share,uint flags,long buffer,long period,ref Wave format,IntPtr session);
            [PreserveSig] int GetBufferSize(out uint size);
            [PreserveSig] int GetStreamLatency(out long value);
            [PreserveSig] int GetCurrentPadding(out uint value);
            [PreserveSig] int IsFormatSupported(int share,ref Wave format,out IntPtr closest);
            [PreserveSig] int GetMixFormat(out IntPtr format);
            [PreserveSig] int GetDevicePeriod(out long normal,out long minimum);
            [PreserveSig] int Start();
            [PreserveSig] int Stop();
            [PreserveSig] int Reset();
            [PreserveSig] int SetEventHandle(IntPtr handle);
            [PreserveSig] int GetService(ref Guid id,[MarshalAs(UnmanagedType.IUnknown)] out object service);
        }
        [ComImport,Guid("C8ADBD64-E71E-48A0-A4DE-185C395CD317"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IPackets {
            [PreserveSig] int GetBuffer(out IntPtr data,out uint frames,out uint flags,IntPtr pos,IntPtr time);
            [PreserveSig] int ReleaseBuffer(uint frames);
            [PreserveSig] int GetNextPacketSize(out uint count);
        }
        [ComVisible(true),ClassInterface(ClassInterfaceType.None)]
        sealed class Completion:IMenuActivation118,IAgileMenu118 {
            // No handles to dispose here: a late callback after cancellation
            // can safely complete without retaining a game or a UI reference.
            internal volatile bool done;
            public int ActivateCompleted(IntPtr unused){done=true;return 0;}
        }

        [DllImport("mmdevapi.dll",ExactSpelling=true,CharSet=CharSet.Unicode)]
        static extern int ActivateAudioInterfaceAsync(string path,ref Guid iid,ref Variant parameters,
            [MarshalAs(UnmanagedType.Interface)] IMenuActivation118 callback,out IActivation operation);
        [DllImport("ole32.dll")] static extern int CoInitializeEx(IntPtr reserved,uint mode);
        [DllImport("ole32.dll")] static extern void CoUninitialize();
        [DllImport("kernel32.dll",SetLastError=true)] static extern SafeWaitHandle OpenProcess(uint access,bool inherit,int pid);
        [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(SafeWaitHandle process,uint ms);
        [DllImport("kernel32.dll")] static extern bool ProcessIdToSessionId(int pid,out uint session);
        [DllImport("kernel32.dll")] static extern int GetCurrentProcessId();
        static void Check(int hr){if(hr<0)Marshal.ThrowExceptionForHR(hr,new IntPtr(-1));}
        static void Release(object instance){if(instance!=null&&Marshal.IsComObject(instance))Marshal.ReleaseComObject(instance);}
        static void EnsureAlive(SafeWaitHandle game,Func<bool> cancel){
            if((cancel!=null&&cancel())||WaitForSingleObject(game,0)!=258)throw new OperationCanceledException();
        }
        internal static byte[] Record(int pid,int seconds,Func<bool> cancel){
            if(!Supported)throw new PlatformNotSupportedException("Esta versión de Windows no permite aislar el audio de un juego.");
            if(seconds<1||seconds>25)throw new ArgumentOutOfRangeException("seconds");
            if(pid<=0)throw new ArgumentOutOfRangeException("pid");
            if(Thread.CurrentThread.GetApartmentState()!=ApartmentState.MTA)throw new InvalidOperationException("La captura se ejecuta en un hilo MTA.");
            using(var game=OpenProcess(0x00100000,false,pid)){ // SYNCHRONIZE only
                uint mine,target;
                if(game.IsInvalid||!ProcessIdToSessionId(pid,out target)||!ProcessIdToSessionId(GetCurrentProcessId(),out mine)||target!=mine)
                    throw new InvalidOperationException("No se pudo verificar el proceso del juego.");
                EnsureAlive(game,cancel);
                Check(CoInitializeEx(IntPtr.Zero,0));
                try{return Activate(game,pid,seconds,cancel);}
                finally{CoUninitialize();}
            }
        }
        static byte[] Activate(SafeWaitHandle game,int pid,int seconds,Func<bool> cancel){
            IActivation operation=null;
            object audio=null,packets=null;
            var callback=new Completion();
            using(var ready=new AutoResetEvent(false)){
                try{
                    // VT_BLOB containing AUDIOCLIENT_ACTIVATION_PARAMS:
                    // PROCESS_LOOPBACK, PID, INCLUDE_TARGET_PROCESS_TREE (zero).
                    var payload=GCHandle.Alloc(new int[]{1,pid,0},GCHandleType.Pinned);
                    try{
                        var args=new Variant{type=65,size=12,data=payload.AddrOfPinnedObject()};
                        var iid=typeof(IClient).GUID;
                        Check(ActivateAudioInterfaceAsync(ProcessLoopback,ref iid,ref args,callback,out operation));
                        var wait=Stopwatch.StartNew();
                        while(!callback.done){
                            EnsureAlive(game,cancel);
                            if(wait.ElapsedMilliseconds>=5000)throw new TimeoutException("Windows no pudo preparar el audio del juego.");
                            Thread.Sleep(10);
                        }
                    }finally{payload.Free();}
                    int result;
                    Check(operation.GetActivateResult(out result,out audio));Check(result);
                    EnsureAlive(game,cancel);
                    var client=(IClient)audio;
                    var format=new Wave{format=1,channels=2,rate=Rate,bytes=Rate*FrameBytes,alignment=FrameBytes,bits=16};
                    Check(client.Initialize(0,Loopback|EventCallback|AutoConvertPcm,200000,0,ref format,IntPtr.Zero));
                    var sid=typeof(IPackets).GUID;
                    Check(client.GetService(ref sid,out packets));
                    Check(client.SetEventHandle(ready.SafeWaitHandle.DangerousGetHandle()));
                    return Read(client,(IPackets)packets,game,ready,seconds,cancel);
                }finally{
                    Release(packets);Release(audio);Release(operation);
                    GC.KeepAlive(callback);
                }
            }
        }
        static byte[] Read(IClient client,IPackets packets,SafeWaitHandle game,AutoResetEvent ready,int seconds,Func<bool> cancel){
            int used=0,maximum=seconds*Rate;
            var bytes=new byte[Header+maximum*FrameBytes];
            EnsureAlive(game,cancel);
            Check(client.Start());
            try{
                var elapsed=Stopwatch.StartNew();
                while(used<maximum&&elapsed.ElapsedMilliseconds<seconds*1000){
                    EnsureAlive(game,cancel);
                    ready.WaitOne(25);
                    while(used<maximum){
                        uint count;Check(packets.GetNextPacketSize(out count));if(count==0)break;
                        IntPtr src;uint frames,flags;
                        int result=packets.GetBuffer(out src,out frames,out flags,IntPtr.Zero,IntPtr.Zero);
                        Check(result);
                        if(frames==0)break;
                        try{
                            int take=(int)Math.Min((uint)(maximum-used),frames);
                            if((flags&Silent)==0){
                                if(src==IntPtr.Zero)throw new InvalidDataException();
                                Marshal.Copy(src,bytes,Header+used*FrameBytes,take*FrameBytes);
                            }
                            used+=take;
                        }finally{Check(packets.ReleaseBuffer(frames));}
                        EnsureAlive(game,cancel);
                    }
                }
            }finally{client.Stop();}
            EnsureAlive(game,cancel);
            return Finish(bytes,used);
        }
        internal static byte[] Finish(byte[] data,int count){
            // Ignore empty packets, dither and isolated clicks. Keep pauses
            // inside the excerpt, trimming only its empty head and tail.
            int first=-1,last=-1,active=0;
            for(int n=0;n<count;n++){
                int i=Header+FrameBytes*n;
                if(Math.Abs((int)BitConverter.ToInt16(data,i))<12&&Math.Abs((int)BitConverter.ToInt16(data,i+2))<12)continue;
                if(first<0)first=n;
                last=n;active++;
            }
            if(active<Rate/10||last-first<Rate/3)throw new InvalidDataException("No se detectó audio suficiente del juego.");
            first=Math.Max(0,first-Rate/40);last=Math.Min(count,last+Rate/40+1);
            int length=(last-first)*FrameBytes;
            if(first>0)Buffer.BlockCopy(data,Header+first*FrameBytes,data,Header,length);
            Array.Resize(ref data,Header+length);
            // Unlike authored soundtracks the captured segment may loop
            // in the middle of a sustained note. Fade both stereo edges.
            int frames=length/FrameBytes,edge=Math.Min(Rate/12,frames/24);
            for(int i=0;i<edge;i++){
                double gain=.5-.5*Math.Cos(Math.PI*i/edge);
                for(int c=0;c<FrameBytes;c+=2){
                    Scale(data,Header+i*FrameBytes+c,gain);
                    Scale(data,Header+(frames-i-1)*FrameBytes+c,gain);
                }
            }
            using(var writer=new BinaryWriter(new MemoryStream(data,0,Header,true))){
                writer.Write(0x46464952);writer.Write(length+36);writer.Write(0x45564157);
                writer.Write(0x20746d66);writer.Write(16);writer.Write((short)1);writer.Write((short)2);
                writer.Write(Rate);writer.Write(Rate*FrameBytes);writer.Write((short)FrameBytes);writer.Write((short)16);
                writer.Write(0x61746164);writer.Write(length);
            }
            return data;
        }
        static void Scale(byte[] data,int offset,double gain){
            short sample=(short)Math.Round(BitConverter.ToInt16(data,offset)*gain);
            data[offset]=unchecked((byte)sample);data[offset+1]=unchecked((byte)(sample>>8));
        }
    }
}
