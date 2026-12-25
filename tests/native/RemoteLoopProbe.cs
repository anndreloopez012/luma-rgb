using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;

// Test transport only. Return stdout/stderr to the real Luma process adapter.
// Arguments are fixtures. Never dial a host named in argv or load Moonlight.
static class RemoteLoopProbe {
    static int Main(string[] args){
        try{
            var folder=new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            int port;
            if(folder.Parent.Name!="remote-runtime"||Environment.GetEnvironmentVariable("LUMA_REMOTE_LAB")!=folder.Name||
               !int.TryParse(Environment.GetEnvironmentVariable("LUMA_TEST_PORT"),out port)||port<1024||port>65535||
               args.Length<2||args.Length>48||args[1]!="10.4.3.2:50489"||(args[0]!="list"&&args[0]!="stream"))return 3;
            using(var peer=new TcpClient()){
                peer.SendTimeout=4000;peer.ReceiveTimeout=4000;
                peer.Connect(IPAddress.Loopback,port);
                using(var stream=peer.GetStream())
                using(var writer=new StreamWriter(stream,new UTF8Encoding(false),1024,true))
                using(var reader=new StreamReader(stream,Encoding.UTF8)){
                    writer.WriteLine(folder.Name);writer.WriteLine(args.Length);
                    foreach(var arg in args)writer.WriteLine(arg);
                    writer.Flush();
                    var type=reader.ReadLine();
                    var payload=Encoding.UTF8.GetString(Convert.FromBase64String(reader.ReadLine()));
                    if(type=="ok"){Console.Write(payload);return 0;}
                    Console.Error.Write(payload);return 2;
                }
            }
        }catch{return 4;}
    }
}
