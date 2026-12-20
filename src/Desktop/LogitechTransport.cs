using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Threading;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

// HID++ 2.0 uses separate short and long collections on a LIGHTSPEED receiver.
// Open only a unique pair of vendor collections, never keyboard/mouse input.
internal interface ILogitechHid
{
    byte[] Receive(int milliseconds);
    byte[] Request(byte index,byte function,params byte[] args);
    byte Feature(int id);
}
internal sealed class LogitechTransport : ILogitechHid, IDisposable
{
    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]
    static extern int CM_Get_Device_Interface_List_SizeW(out int size,ref Guid guid,string device,int flags);
    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]
    static extern int CM_Get_Device_Interface_ListW(ref Guid guid,string device,[Out]char[] list,int size,int flags);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern SafeFileHandle CreateFileW(string path,uint mode,int share,IntPtr security,int creation,int flags,IntPtr template);
    [DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(SafeFileHandle file,out IntPtr data);
    [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr data);
    [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr data,[Out]ushort[] caps);
    [DllImport("kernel32.dll")] static extern bool CancelIoEx(SafeFileHandle file,IntPtr context);

    sealed class Endpoint:IDisposable{
        readonly FileStream stream;
        readonly byte[] data;
        IAsyncResult read;
        internal Endpoint(string path,int size){
            var file=CreateFileW(path,0xC0000000,3,IntPtr.Zero,3,0x40000000,IntPtr.Zero);
            if(file.IsInvalid)throw new IOException("HID ocupado");
            try{
                // Buffer size of one avoids FileStream prefetch on HID reports.
                stream=new FileStream(file,FileAccess.ReadWrite,1,true);
                data=new byte[size];
            }catch{file.Dispose();throw;}
        }
        internal WaitHandle Pending(){
            if(read==null)read=stream.BeginRead(data,0,data.Length,null,null);
            return read.AsyncWaitHandle;
        }
        internal byte[] Take(){
            var completed=read;
            read=null;
            int size=stream.EndRead(completed);
            if(size!=data.Length)throw new IOException("Informe HID incompleto");
            return (byte[])data.Clone();
        }
        internal void Write(byte[] packet){
            var sent=stream.BeginWrite(packet,0,packet.Length,null,null);
            if(!sent.AsyncWaitHandle.WaitOne(600)){
                CancelIoEx(stream.SafeFileHandle,IntPtr.Zero);
                throw new TimeoutException();
            }
            stream.EndWrite(sent);
        }
        public void Dispose(){
            try{CancelIoEx(stream.SafeFileHandle,IntPtr.Zero);}finally{stream.Dispose();}
        }
    }
    static string[] Paths(uint product){
        Guid g=new Guid("4d1e55b2-f16f-11cf-88cb-001111000030");
        int size;
        if(CM_Get_Device_Interface_List_SizeW(out size,ref g,null,0)!=0||size<2||size>1024*1024)return new string[0];
        var paths=new char[size];
        if(CM_Get_Device_Interface_ListW(ref g,null,paths,size,0)!=0)return new string[0];
        string prefix=@"\\?\hid#vid_046d&pid_"+product.ToString("x4")+"&mi_02&col";
        return new string(paths).Split('\0').Where(p=>p.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)).ToArray();
    }
    static int Size(string path){
        using(var file=CreateFileW(path,0,3,IntPtr.Zero,3,0,IntPtr.Zero)){
            IntPtr data;
            if(file.IsInvalid||!HidD_GetPreparsedData(file,out data))return 0;
            try{
                var caps=new ushort[32];
                if(HidP_GetCaps(data,caps)!=0x110000||caps[1]!=0xff00||caps[2]!=caps[3])return 0;
                return caps[0]==1&&caps[2]==7?7:caps[0]==2&&caps[2]==20?20:0;
            }finally{HidD_FreePreparsedData(data);}
        }
    }
    readonly Endpoint small,large;
    readonly WaitHandle[] handles=new WaitHandle[2];
    internal LogitechTransport(uint product){
        var paths=Paths(product).Select(path=>new{path,size=Size(path)}).ToArray();
        if(paths.Count(p=>p.size==7)!=1||paths.Count(p=>p.size==20)!=1)
            throw new IOException("Se requiere un único receptor HID++");
        small=new Endpoint(paths.Single(p=>p.size==7).path,7);
        try{large=new Endpoint(paths.Single(p=>p.size==20).path,20);}
        catch{small.Dispose();throw;}
        // A sleeping receiver can reply after its previous reader closed.
        // Establish a fresh IRoot exchange before trusting feature indexes.
        try{
            byte ping=Guid.NewGuid().ToByteArray()[0];
            var reply=Request(0,1,0,0,ping);
            if(reply[0]<2||reply[2]!=ping)throw new IOException("Se requiere HID++ 2.0");
        }catch{Dispose();throw;}
    }
    readonly System.Collections.Generic.Queue<byte[]> events=new System.Collections.Generic.Queue<byte[]>();
    public byte[] Receive(int ms){
        return events.Count>0?events.Dequeue():Read(ms);
    }
    byte[] Read(int ms){
        handles[0]=small.Pending();handles[1]=large.Pending();
        int index=WaitHandle.WaitAny(handles,ms);
        return index==WaitHandle.WaitTimeout?null:index==0?small.Take():large.Take();
    }
    int next=Environment.TickCount&7;
    public byte[] Request(byte index,byte function,params byte[] args){
        if(function>15||args.Length>16)throw new ArgumentException();
        var packet=new byte[20];
        packet[0]=0x11;packet[1]=1;packet[2]=index;
        next=next%7+1;
        packet[3]=(byte)(function*16+8+next);
        Array.Copy(args,0,packet,4,args.Length);
        small.Pending();large.Pending();
        large.Write(packet);
        var clock=Stopwatch.StartNew();
        bool ping=index==0&&function==1&&args.Length==3;
        int timeout=ping||function==2?1900:850;
        while(clock.ElapsedMilliseconds<timeout){
            var p=Read(Math.Max(1,timeout-(int)clock.ElapsedMilliseconds));
            if(p==null)break;
            if(p[1]!=1||p[0]!=0x10&&p[0]!=0x11)continue;
            if((p[2]==0xff||p[2]==0x8f)&&p[3]==index&&p[4]==packet[3])
                throw new IOException("HID++ "+p[5].ToString("x2"));
            if(p[2]==index&&p[3]==packet[3]&&(!ping||p[6]==args[2]))return p.Skip(4).ToArray();
            if(p[3]==0&&events.Count<64)events.Enqueue(p);
        }
        throw new TimeoutException("Sin señal del ratón");
    }
    public byte Feature(int id){return Request(0,0,(byte)(id>>8),(byte)id)[0];}
    public void Dispose(){
        try{small.Dispose();}finally{large.Dispose();}
    }
}
