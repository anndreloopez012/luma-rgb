using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Drawing;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;

// A private loopback SDK serves invented controllers. No installed drivers,
// devices, running OpenRGB servers or real user profiles are accessed.
static class RgbDiscoveryTests66
{
    static void Text(BinaryWriter w,string text)
    {
        var bytes=Encoding.UTF8.GetBytes(text+"\0");
        w.Write((ushort)bytes.Length);w.Write(bytes);
    }
    static void Mode(BinaryWriter w,string name)
    {
        Text(w,name);w.Write(32);
        for(int i=0;i<9;i++)w.Write(0);
        w.Write(1);w.Write((ushort)0);
    }
    static byte[] Describe(int id)
    {
        using(var buffer=new MemoryStream())
        using(var w=new BinaryWriter(buffer)){
            w.Write(0);w.Write(id==50?Motor.Gpu60:Motor.Keyboard60);
            Text(w,id==50?"GPU":"Keys"); Text(w,"Vendor");Text(w,"Test");Text(w,"1");
            Text(w,"Serial"+id);Text(w,"Connector"+id);
            w.Write((ushort)1);w.Write(0);Mode(w,id==81?"Custom":"Direct");
            w.Write((ushort)1);Text(w,"Zone");w.Write(0);w.Write(2);w.Write(2);w.Write(2);w.Write((ushort)0);
            w.Write((ushort)1);Text(w,"Segment");w.Write(0);w.Write(0);w.Write(2);w.Write((ushort)0);w.Write(0);
            w.Write(0);w.Write(0);w.Write((ushort)1);Mode(w,"Zone mode");Text(w,"Display");
            w.Write((ushort)2);Text(w,"One");Text(w,"Two");
            w.Write((ushort)2);w.Write(0x332211);w.Write(0x334455);
            w.Write((ushort)2);Text(w,"A");Text(w,"B");
            w.Write(id==97?9:1);Text(w,"");w.Write(0);
            w.Flush();int size=(int)buffer.Length;buffer.Position=0;w.Write(size);
            return buffer.ToArray();
        }
    }
    static void Write(BinaryWriter w,int device,int code,params byte[] bytes){
        w.Write(0x4247524f);w.Write(device);w.Write(code);w.Write(bytes.Length);w.Write(bytes);w.Flush();
    }
    static void Expect(BinaryReader r,int id,int command,int bytes){
        if(r.ReadInt32()!=0x4247524f||r.ReadInt32()!=id||r.ReadInt32()!=command||r.ReadInt32()!=bytes)
            throw new Exception("Unexpected SDK message or wrong controller");
    }
    static void Serve(TcpListener socket,bool notification){
        using(var c=socket.AcceptTcpClient()){
            c.ReceiveTimeout=3500;c.SendTimeout=3500;
            using(var r=new BinaryReader(c.GetStream()))
            using(var w=new BinaryWriter(c.GetStream())){
                Expect(r,0,40,4);if(r.ReadInt32()!=6)throw new Exception("negotiation");
                Write(w,0,40,BitConverter.GetBytes(6));
                Expect(r,0,0,0);
                Write(w,0,0,new[]{3,81,50,97}.SelectMany(i=>BitConverter.GetBytes(i)).ToArray());
                foreach(int id in new[]{81,50,97}){
                    Expect(r,id,1,4);if(r.ReadInt32()!=6)throw new Exception("description");
                    Write(w,id,1,Describe(id));
                }
                // A fake GPU is at list position 1 but SDK ID 50. The only
                // allowed write is this test frame addressed to controller 50.
                Expect(r,50,1050,14);r.ReadBytes(14);Expect(r,0,0,0);
                if(notification)Write(w,0,100);
                else Write(w,0,0,new[]{3,81,51,97}.SelectMany(i=>BitConverter.GetBytes(i)).ToArray());
            }
        }
    }
    internal static void Review(Action<bool,string> check){
        foreach(bool notice in new[]{false,true}){
            var socket=new TcpListener(IPAddress.Loopback,0);socket.Start(1);
            try{
                var server=Task.Run(()=>Serve(socket,notice));
                using(var m=new Motor()){
                    m.Open(false,((IPEndPoint)socket.LocalEndpoint).Port,true);
                    check(!m.Legacy66&&m.total==3&&m.Devices[1].Id==50,"SDK 6 usa identificadores del servidor");
                    var first=m.Devices[0];var gpu=m.Devices[1];
                    check(first.Manual&&first.Initial[0]==0x112233&&first.Labels[1]=="Two","SDK 6 modos y segmentos de zona");
                    check(Motor.Capability66(gpu)=="direct"&&Motor.Capability66(m.Devices[2])=="config","Solo luces visibles y compatibles");
                    gpu.Port=16842;m.Configure60(false,false,new string[0]);
                    check(Motor.Capability66(gpu)=="zone"&&m.ids[0]==50,"Enrutado del perfil al ID de la GPU");
                    m.Set(0,Color.White);
                    bool changed=false;
                    try{m.Count();}catch(Motor.Changed66){changed=true;}
                    check(changed,notice?"Aviso de topología del SDK":"Reemplazo del controlador sin cambiar cantidad");
                }
                if(!server.Wait(4300))throw new TimeoutException("SDK 6");
            }finally{socket.Stop();}
        }
        var g604=new Motor.Accessory{Name="G604 Wireless Gaming Mouse",Count=1,Type60=6,Key="status",Direct=true};
        var keyboard=new Motor.Accessory{Name="Logitech G915TKL Wireless RGB Mechanical Gaming Keyboard",Port=16842,
            Type60=5,Count=95,Key="fixture",Direct=true};
        using(var m=new Motor()){
            m.Devices.Add(g604);m.Disambiguate66();
            check(!g604.Direct&&Motor.Capability66(g604)=="config"&&Motor.Label66(g604).Contains("Indicador"),"G604 reserva el LED de estado");
        }
        check(Luz.LegacyKeyboard66(new[]{keyboard,g604})=="fixture"&&Luz.LegacyKeyboard66(new[]{keyboard,keyboard})==null,
            "Migración de teclado con coincidencia única");
        keyboard.Type60=6;check(Luz.LegacyKeyboard66(new[]{keyboard})==null,"No asimilar dispositivos de otra clase");
        string k=Motor.AccessoryKey66(6742,"Board",5,103,"sample","A");
        check(!k.Contains("sample")&&k==Motor.AccessoryKey66(6742,"Board",5,103,"sample","B")&&
            k!=Motor.AccessoryKey66(6742,"Board",5,103,"different","A"),"Identidad estable por serie sin mostrarla");
        using(var m=new Motor()){
            for(int i=0;i<2;i++)m.Devices.Add(new Motor.Accessory{Name="Devices",Id=i,Count=8,Type60=2,Key="same",Direct=true});
            m.Disambiguate66();
            check(!m.Devices.Any(x=>x.Direct||x.Manual),"No asociar canales indistinguibles por índice");
        }
    }
}
