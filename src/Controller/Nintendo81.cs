using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Linq;
using System.Security.Cryptography;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using Microsoft.Win32;

// Optional, independent client of the VIIPER v0.10.0 loopback protocol.
// No downloads or driver installation. The optional local copy is checked before launch.
public partial class Pad
{
    [DllImport("cfgmgr32.dll")] static extern int CM_Get_Child(out uint child,uint node,uint flags);
    [DllImport("cfgmgr32.dll")] static extern int CM_Get_Sibling(out uint sibling,uint node,uint flags);
    [DllImport("cfgmgr32.dll")] static extern int CM_Get_DevNode_Status(out uint status,out uint problem,uint node,uint flags);

    static bool UsbIpRoot81(uint node,string id)
    {
        if(id.StartsWith(@"ROOT\USBIP_WIN2\",StringComparison.OrdinalIgnoreCase))return true;
        // A root-enumerated host can have ROOT\USB\xxxx as its instance
        // name even though its hardware ID is ROOT\USBIP_WIN2\UDE.
        if(!id.StartsWith(@"ROOT\",StringComparison.OrdinalIgnoreCase))return false;
        foreach(var hw in IdList65(node,2))
            if(hw.Equals(@"ROOT\USBIP_WIN2\UDE",StringComparison.OrdinalIgnoreCase))return true;
        return false;
    }

    static bool NintendoParent81(uint node)
    {
        var id=new StringBuilder(512);
        for(int i=0;i<12;i++){
            uint parent;
            if(CM_Get_Parent(out parent,node,0)!=0||CM_Get_Device_IDW(parent,id,512,0)!=0)return false;
            if(UsbIpRoot81(parent,id.ToString()))return true;
            node=parent;
        }
        return false;
    }

    internal static bool NintendoUsage100(string[] hardware,string[] compatible)
    {
        // On 25H2 the HID game usage is in HardwareIds and CompatibleIds is empty.
        return GameCollection65(hardware.Concat(compatible));
    }
    static bool NintendoHid81(uint node,int remaining)
    {
        uint child;
        if(remaining<=0||CM_Get_Child(out child,node,0)!=0)return false;
        var id=new StringBuilder(512);
        for(int i=0;i<32;i++){
            uint status,problem;
            if(CM_Get_Device_IDW(child,id,512,0)==0&&
               id.ToString().StartsWith(@"HID\VID_057E&PID_2069",StringComparison.OrdinalIgnoreCase)&&
               CM_Get_DevNode_Status(out status,out problem,child,0)==0&&(status&8)!=0&&problem==0&&
               NintendoUsage100(IdList65(child,2),IdList65(child,3)))return true;
            if(NintendoHid81(child,remaining-1))return true;
            uint next;
            if(CM_Get_Sibling(out next,child,0)!=0)break;
            child=next;
        }
        return false;
    }

    // VIIPER 0.10 uses just the last two characters of its per-device serial
    // for the Windows USB descriptor. Reserve different suffixes per worker.
    static bool NintendoPresent81(string suffix,bool verified)
    {
        uint node;
        if(CM_Locate_DevNodeW(out node,@"USB\VID_057E&PID_2069\"+suffix,0)!=0)return false;
        return !verified||NintendoParent81(node)&&NintendoHid81(node,4);
    }

    static readonly int[] SwitchButtons81={
        0x800,0x100,0x400,0x200,0x40,0x4000,0x8000,0x80,
        0x1000,0x10,0,0,0x2,0x1,0x8,0x4
    };
    static void WriteShort81(byte[] data,int offset,int value)
    {
        data[offset]=(byte)(value&255);data[offset+1]=(byte)((value>>8)&255);
    }
    static int Axis81(int value){return (Clamp(value,-32768,32767)+32768)>>4;}
    internal static void NintendoPacket81(InputFrame frame,byte[] data)
    {
        // InputWireSize is 24 in the pinned server, not the 27 shown in its
        // prose documentation. Battery metadata is separate from the stream.
        var b=frame.buttons;
        int keys=0;
        for(int i=0;i<16;i++)if((b.keys&(1<<i))!=0)keys|=SwitchButtons81[i];
        if(b.l>=30)keys|=0x2000;
        if(b.r>=30)keys|=0x20;
        WriteShort81(data,0,keys);
        data[2]=data[3]=0; // Luma retains the Home and Capture shortcuts.
        WriteShort81(data,4,Axis81(b.lx));WriteShort81(data,6,Axis81(b.ly));
        WriteShort81(data,8,Axis81(b.rx));WriteShort81(data,10,Axis81(b.ry));
        // Inverse of SDL 3.4 Switch 2 sensor coordinates, in m/s² and rad/s.
        const double a=32767.0/(8*9.80665),g=32767.0/34.8;
        WriteShort81(data,12,frame.accel?Unit(a*frame.ax):0);
        WriteShort81(data,14,frame.accel?Unit(-a*frame.az):0);
        WriteShort81(data,16,frame.accel?Unit(a*frame.ay):0);
        WriteShort81(data,18,frame.motion?Unit(g*frame.gx):0);
        WriteShort81(data,20,frame.motion?Unit(-g*frame.gz):0);
        WriteShort81(data,22,frame.motion?Unit(g*frame.gy):0);
    }
    static int NintendoMotor81(byte[] data,int offset)
    {
        if((data[offset]&0xf0)!=0x50)return -1;
        int high=((data[offset+2]&252)<<4)|((data[offset+3]&15)<<12);
        int low=(data[offset+4]&192)|(data[offset+5]<<8);
        return Clamp(low*255/29000,0,255)|(Clamp(high*255/29000,0,255)<<8);
    }
    internal static int NintendoFeedback81(byte[] data)
    {
        if(data.Length!=34||(data[32]&1)==0)return -1;
        int a=NintendoMotor81(data,0),b=NintendoMotor81(data,16);
        if(a<0||b<0)return Math.Max(a,b);
        return Math.Max(a&255,b&255)|Math.Max(a&65280,b&65280);
    }

    // One socket per command. No configurable host, paths, shell commands,
    // local credentials, emulated keyboard or mouse. Limits apply off the SDL
    // polling thread. All test transports are isolated in memory.
    internal sealed class NintendoBus81:IBus
    {
        static readonly HashSet<string> slots=new HashSet<string>();
        readonly Func<bool> cancelled;
        readonly byte[] packet=new byte[24],feedback=new byte[34];
        readonly Stopwatch age=Stopwatch.StartNew();
        int motor=-1,received;
        long nextVerify;
        string slot="",bus="",device="",serial="";
        TcpClient socket;
        NetworkStream stream;
        internal Func<string,bool,bool> present=NintendoPresent81;
        internal Func<string,string> request=Command;
        public NintendoBus81(Func<bool> cancel){cancelled=cancel;}
        public string Provider{get{return "viiper";}}
        public bool MotionSupported{get{return true;}}
        public int Feedback(){return Interlocked.Exchange(ref motor,-1);}

        static TcpClient Open(string command)
        {
            var client=new TcpClient(AddressFamily.InterNetwork){NoDelay=true,SendTimeout=240,ReceiveTimeout=500};
            try{
                var attempt=client.BeginConnect(IPAddress.Loopback,3242,null,null);
                using(var wait=attempt.AsyncWaitHandle){
                    if(!wait.WaitOne(1000))throw new TimeoutException();
                    client.EndConnect(attempt);
                }
                var bytes=Encoding.ASCII.GetBytes(command+"\0");
                client.GetStream().Write(bytes,0,bytes.Length);
                return client;
            }catch{client.Close();throw;}
        }
        static string Command(string command)
        {
            using(var client=Open(command)){
                // Windows auto-attach can block during enumeration of the new HID.
                int deadline=command.Contains("/add ")?12000:2200;
                client.ReceiveTimeout=deadline;
                var s=client.GetStream();
                var buffer=new byte[4096];
                int n=0;
                var duration=Stopwatch.StartNew();
                while(n<buffer.Length&&duration.ElapsedMilliseconds<deadline){
                    int value=s.ReadByte();
                    if(value<0||value==10||value==0)return Encoding.UTF8.GetString(buffer,0,n);
                    buffer[n++]=(byte)value;
                }
                throw new IOException();
            }
        }
        Dictionary<string,object> Reply(string command)
        {
            string json=request(command);
            if(String.IsNullOrEmpty(json)||json.Length>4096||json.Contains("__type"))throw new InvalidDataException();
            var response=new JavaScriptSerializer{MaxJsonLength=4096,RecursionLimit=6}.Deserialize<Dictionary<string,object>>(json);
            if(response==null||response.ContainsKey("status"))throw new InvalidDataException();
            return response;
        }
        static string Number(object value)
        {
            string text=Convert.ToString(value,System.Globalization.CultureInfo.InvariantCulture);
            if(text.Length==0||text.Length>9)throw new InvalidDataException();
            foreach(char c in text)if(c<'0'||c>'9')throw new InvalidDataException();
            return text;
        }
        // A private copy is optional. Never search PATH or start a different release.
        const string Pinned="E9E534DE9884F1DB265970AD7AE9ACBC972FB7974BAC7D011DDD428DA8FF75BE";
        static readonly object hostGate=new object();
        static Process managed;
        static int users;
        bool claimed;
        static bool Listening100(int port){
            // Some USB/IP sockets survive briefly in TIME_WAIT. Require an actual
            // listening socket, otherwise switching away and back can skip launch.
            using(var tcp=new TcpClient(AddressFamily.InterNetwork)){
                try{
                    var attempt=tcp.BeginConnect(IPAddress.Loopback,port,null,null);
                    using(var w=attempt.AsyncWaitHandle){
                        if(!w.WaitOne(300))return false;
                        tcp.EndConnect(attempt);
                        return tcp.Connected;
                    }
                }catch(SocketException){return false;}
            }
        }
        void AcquireHost(){
            lock(hostGate){
                if(managed!=null&&managed.HasExited){managed.Dispose();managed=null;}
                if(managed==null){
                    string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LumaPC","Tools","VIIPER");
                    string binary=Path.Combine(folder,"viiper.exe");
                    if(!File.Exists(binary))return;
                    if(Listening100(3242)||Listening100(3241))return;
                    using(var identity=System.Security.Principal.WindowsIdentity.GetCurrent())
                        if(new System.Security.Principal.WindowsPrincipal(identity).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator))return;
                    using(var file=File.OpenRead(binary))using(var sha=SHA256.Create()){
                        if(BitConverter.ToString(sha.ComputeHash(file)).Replace("-","")!=Pinned)return;
                        managed=Process.Start(new ProcessStartInfo(binary,"server --usb.addr=127.0.0.1:3241 --api.addr=127.0.0.1:3242 --api.auto-attach-local-client=true --api.auto-attach-windows-native=true --update-notify=none --log.level=error"){
                            WorkingDirectory=folder,UseShellExecute=false,CreateNoWindow=true
                        });
                    }
                }
                if(!claimed){users++;claimed=true;}
            }
            for(int i=0;i<32&&!cancelled();i++){
                try{if(!String.IsNullOrEmpty(Command("ping")))return;}catch(SocketException){}catch(TimeoutException){}catch(IOException){}
                Thread.Sleep(80);
            }
        }
        void ReleaseHost(){
            lock(hostGate){
                if(!claimed)return;
                claimed=false;
                if(--users!=0||managed==null)return;
                try{if(!managed.HasExited){managed.Kill();managed.WaitForExit(1200);}}
                catch{}finally{managed.Dispose();managed=null;}
            }
        }
        internal bool Create()
        {
            if(cancelled())return false;
            var ping=Reply("ping");
            string version=Convert.ToString(ping["version"]);
            if(Convert.ToString(ping["server"])!="VIIPER"||(version!="0.10.0"&&version!="v0.10.0"))return false;
            lock(slots){
                for(int n=0xa0;n<=0xbf;n++){
                    string suffix=n.ToString("X2");
                    if(!slots.Contains(suffix)&&!present(suffix,false)){
                        slots.Add(suffix);slot=suffix;break;
                    }
                }
            }
            if(slot==""||cancelled())return false;
            bus=Number(Reply("bus/create")["busId"]);
            if(cancelled())return false;
            serial="LUMA"+Guid.NewGuid().ToString("N").Substring(0,8).ToUpperInvariant()+slot;
            var info=Reply("bus/"+bus+"/add {\"type\":\"ns2pro\",\"deviceSpecific\":{\"serial_number\":\""+serial+"\"}}");
            if(!Owned(info))return false;
            device=Number(info["devId"]);
            return true;
        }
        bool Owned(Dictionary<string,object> info)
        {
            if(info==null||Number(info["busId"])!=bus||Convert.ToString(info["type"])!="ns2pro")return false;
            var meta=info["deviceSpecific"] as Dictionary<string,object>;
            return meta!=null&&Convert.ToString(meta["serial_number"])==serial;
        }
        internal bool Enumerated(){return slot!=""&&device!=""&&present(slot,true);}
        public bool Connect(bool sony)
        {
            if(sony||cancelled())return false;
            using(var service=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\usbip2_ude"))
                if(service==null)return false;
            AcquireHost();
            if(!Create()||cancelled())return false;
            socket=Open("bus/"+bus+"/"+device);stream=socket.GetStream();
            NintendoPacket81(new InputFrame(),packet);
            stream.Write(packet,0,packet.Length);
            long deadline=age.ElapsedMilliseconds+8500;
            while(!cancelled()&&age.ElapsedMilliseconds<deadline){
                if(Enumerated()){nextVerify=age.ElapsedMilliseconds+400;return true;}
                if(socket.Client.Poll(0,SelectMode.SelectRead)&&socket.Available==0)return false;
                Thread.Sleep(65);
            }
            return false;
        }
        public bool Send(InputFrame input)
        {
            if(stream==null)return false;
            if(age.ElapsedMilliseconds>=nextVerify){
                if(!Enumerated())return false;
                nextVerify=age.ElapsedMilliseconds+400;
            }
            NintendoPacket81(input,packet);
            stream.Write(packet,0,packet.Length);
            for(int n=0;n<12&&socket.Client.Poll(0,SelectMode.SelectRead);n++){
                if(socket.Available==0)return false;
                int count=stream.Read(feedback,received,feedback.Length-received);
                if(count<=0)return false;
                received+=count;
                if(received==feedback.Length){
                    int value=NintendoFeedback81(feedback);
                    if(value>=0)Interlocked.Exchange(ref motor,value);
                    received=0;
                }
            }
            return true;
        }
        public void Dispose()
        {
            if(stream!=null)try{
                NintendoPacket81(new InputFrame(),packet);stream.Write(packet,0,packet.Length);
            }catch{}
            if(socket!=null)socket.Close();
            // Release only the device created above. Never remove a bus in
            // use by a different application, even if it was initially ours.
            if(bus!="")try{
                var list=Reply("bus/"+bus+"/list");
                object devices;
                if(device!=""&&list.TryGetValue("devices",out devices)&&devices is System.Collections.IEnumerable){
                    foreach(var item in (System.Collections.IEnumerable)devices){
                        var info=item as Dictionary<string,object>;
                        if(!Owned(info)||Number(info["devId"])!=device)continue;
                        request("bus/"+bus+"/remove "+device);
                        list=Reply("bus/"+bus+"/list");break;
                    }
                }
                if(list.TryGetValue("devices",out devices)&&devices is System.Collections.ICollection&&
                   ((System.Collections.ICollection)devices).Count==0)request("bus/remove "+bus);
            }catch{}
            lock(slots)slots.Remove(slot);
            slot=bus=device=serial="";
            ReleaseHost();
        }
    }
}
