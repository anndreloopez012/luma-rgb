using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

// A private loopback responder speaks SDK protocol 0 to the real motor. No
// installed OpenRGB process, profile, controller or network adapter is used.
static class TestsRgb62
{
    static void Text(BinaryWriter w,string value){
        var bytes=Encoding.UTF8.GetBytes(value+"\0");
        w.Write((ushort)bytes.Length);w.Write(bytes);
    }
    static byte[] Controller(int id){
        using(var bytes=new MemoryStream())
        using(var w=new BinaryWriter(bytes)){
            w.Write(0);w.Write(id==0?0:10);
            Text(w,"Panel "+id);Text(w,"Test");Text(w,"1.0");Text(w,"");Text(w,"virtual/"+id);
            w.Write((ushort)2);w.Write(id==4?1:0);
            for(int mode=0;mode<2;mode++){
                Text(w,mode==0?"Mapa individual":id==3?"Direct":"Estático");
                w.Write(mode);w.Write(mode==0&&id!=2?32:0);
                for(int i=0;i<6;i++)w.Write(0);
                w.Write(mode==0&&id!=1?1:2);w.Write((ushort)0);
            }
            w.Write((ushort)0);w.Write((ushort)2);
            Text(w,"Uno");w.Write(0);Text(w,"Dos");w.Write(1);
            w.Write((ushort)(id==5?1:2));w.Write(0x332211);w.Write(0xddaa11);
            w.Flush();int size=(int)bytes.Length;bytes.Position=0;w.Write(size);return bytes.ToArray();
        }
    }
    static void Reply(TcpListener socket){
        using(var c=socket.AcceptTcpClient()){
            c.ReceiveTimeout=3500;c.SendTimeout=3500;
            using(var r=new BinaryReader(c.GetStream()))
            using(var w=new BinaryWriter(c.GetStream()))
            for(int i=-1;i<6;i++){
                if(r.ReadInt32()!=0x4247524f||r.ReadInt32()!=Math.Max(0,i)||r.ReadInt32()!=(i<0?0:1)||r.ReadInt32()!=0)
                    throw new Exception("Unexpected write during discovery");
                var packet=i<0?BitConverter.GetBytes(6):Controller(i);
                w.Write(0x4247524f);w.Write(Math.Max(0,i));w.Write(i<0?0:1);w.Write(packet.Length);w.Write(packet);w.Flush();
            }
        }
    }
    static Motor.Accessory Copy(Motor.Accessory item){
        return new Motor.Accessory{Id=item.Id,Key=item.Key,Count=item.Count,Port=item.Port,Type60=item.Type60,
            Name=item.Name,Location60=item.Location60,Mode62=item.Mode62,Manual=true,
            Initial=(int[])item.Initial.Clone(),Labels=(string[])item.Labels.Clone()};
    }
    internal static void Review(Action<bool,string> check){
        check(Motor.ManualMap62("Custom",32|512,1)&&Motor.ManualMap62("Individual",32|256,1),"manual con o sin guardado automático");
        check(!Motor.ManualMap62("Direct",32,1)&&!Motor.ManualMap62("Custom",32|512,0)&&!Motor.ManualMap62("Fijo",64,1),
            "solo capacidad y selección por LED");
        var socket=new TcpListener(IPAddress.Loopback,0);
        socket.Start(1);
        try{
            var reply=Task.Run(()=>Reply(socket));
            using(var m=new Motor()){
                m.Open(false,((IPEndPoint)socket.LocalEndpoint).Port);
                if(!reply.Wait(4000))throw new TimeoutException("SDK fixture");
                check(m.Devices.Count==6&&m.Devices.Count(d=>d.Manual)==1,"solo se ofrece el mapa activo y completo");
                var first=m.Devices[0];
                check(first.Manual&&!first.Direct&&first.Mode62==0&&first.Initial.SequenceEqual(new[]{0x112233,0x11aadd}),
                    "placa genérica con LED manuales, orden de canal RGB");
                check(m.Devices[3].Direct&&!m.Devices[3].Manual,"se conserva la preferencia por Direct");
                check(!m.Devices[4].Manual&&!m.Devices[5].Manual,"modo inactivo o tabla incompleta");
                var next=Copy(first);
                check(Motor.SameMap62(first,next,2)&&!Motor.SameMap62(first,next,1),"tamaño de mapa verificado");
                next.Mode62=1;check(!Motor.SameMap62(first,next,2),"modo sustituido");
                next=Copy(first);next.Initial[1]=0;check(!Motor.SameMap62(first,next,2),"color cambiado desde la apertura del editor");
                next=Copy(first);next.Location60="otro";check(!Motor.SameMap62(first,next,2),"canal físico cambiado");
                var fresh=m.Devices.ToList();fresh[0]=next;
                m.ReplaceManual62(fresh);
                check(m.Devices[0]==first,"ignorar canal ajeno al actualizar");
                var direct=m.Devices[3];fresh[3]=first;
                fresh[0]=Copy(first);fresh[0].Initial[0]=0xCCF0FF;
                m.ReplaceManual62(fresh);
                check(first.Initial[0]==0x112233&&m.Devices[0].Initial[0]==0xCCF0FF&&m.Devices[3]==direct,
                    "actualiza solo manuales y conserva ediciones abiertas y canales Direct");
            }
        }finally{socket.Stop();}
    }
}
