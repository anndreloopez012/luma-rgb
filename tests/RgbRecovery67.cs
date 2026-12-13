using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

// This peer owns a random loopback port. It never contacts the live SDK.
static class RgbRecovery67
{
    enum Scenario { Replace, Removed, Complete, Layout, MissingId, Denied, Restore }
    static byte[] Words(params int[] words)
    {
        return words.SelectMany(word=>BitConverter.GetBytes(word)).ToArray();
    }
    static void Emit(BinaryWriter w,int id,int op,byte[] data)
    {
        w.Write(Words(0x4247524f,id,op,data.Length));
        w.Write(data);
    }
    static void Expect(BinaryReader r,int id,int op,byte[] data)
    {
        if(!r.ReadBytes(16).SequenceEqual(Words(0x4247524f,id,op,data.Length))||
            !r.ReadBytes(data.Length).SequenceEqual(data))
            throw new Exception("Petición inesperada al SDK, controlador o color incorrectos.");
    }
    static void Text(BinaryWriter w,string value)
    {
        byte[] utf=Encoding.UTF8.GetBytes(value+"\0");
        w.Write((ushort)utf.Length);
        w.Write(utf);
    }
    static byte[] Device()
    {
        using(var stream=new MemoryStream())
        using(var w=new BinaryWriter(stream)){
            w.Write(Words(0,Motor.Gpu60));
            foreach(string s in new[]{"Card","Maker","Test","1","sample","port"})Text(w,s);
            w.Write((ushort)1);w.Write(0);Text(w,"Direct");
            w.Write(32);w.Write(new byte[36]);w.Write(1);w.Write((ushort)0);
            w.Write((ushort)0);w.Write((ushort)1);Text(w,"Logo");
            w.Write((ushort)1);w.Write(0);w.Write((ushort)0);w.Write(1);
            stream.Position=0;w.Write((int)stream.Length);return stream.ToArray();
        }
    }
    static void Serve(TcpListener listener,Scenario scenario)
    {
        using(var peer=listener.AcceptTcpClient()){
            peer.NoDelay=true;peer.ReceiveTimeout=4000;peer.SendTimeout=4000;
            using(var r=new BinaryReader(peer.GetStream()))
            using(var w=new BinaryWriter(peer.GetStream())){
                int id=scenario==Scenario.Restore?88:57;
                Expect(r,0,40,Words(6));
                Emit(w,0,40,Words(6));
                Emit(w,0,10,Words(40,0));
                Expect(r,0,0,Words());
                // Real v6 discovery may deliver many progress events during a count.
                for(int i=0;i<48;i++)Emit(w,0,102,Words(12,i,0));
                Emit(w,0,0,Words(1,id));
                Emit(w,0,10,Words(0,0));
                Expect(r,id,1,Words(6));
                Emit(w,id,1,Device());
                Emit(w,id,10,Words(1,0));
                Expect(r,0,0,Words());
                if(scenario==Scenario.Replace){
                    Emit(w,0,0,Words(1,88));
                }else{
                    Emit(w,0,0,Words(1,id));
                    Expect(r,id,1050,Motor.PacketColors(1,new[]{Color.Red}));
                    if(scenario==Scenario.Restore){
                        // ACKs and color echoes are harmless. Draining them must not
                        // produce more requests, or duplicate the cached red frame.
                        Emit(w,id,10,Words(1050,0));
                        Emit(w,id,1150,Words(12,0,0));
                        Expect(r,id,1050,Motor.PacketColors(1,new[]{Color.Blue}));
                        Expect(r,0,0,Words());
                        for(int i=0;i<16;i++)Emit(w,id,1150,Words(12,0,0));
                        Emit(w,0,0,Words(1,id));
                        return;
                    }
                    if(scenario==Scenario.MissingId||scenario==Scenario.Denied)
                        Emit(w,id,10,Words(1050,scenario==Scenario.MissingId?4:5));
                    else if(scenario==Scenario.Layout)Emit(w,id,1150,Words(8,3));
                    else Emit(w,0,scenario==Scenario.Complete?103:100,Words());
                }
                if(peer.GetStream().ReadByte()!=-1)throw new Exception("Envío después de invalidar la tabla SDK.");
            }
        }
    }
    internal static void Review(Action<bool,string> check)
    {
        foreach(Scenario scenario in Enum.GetValues(typeof(Scenario))){
            var listener=new TcpListener(IPAddress.Loopback,0);listener.Start(1);
            try{
                var server=Task.Run(()=>Serve(listener,scenario));
                bool changed=false,denied=false;
                using(var motor=new Motor()){
                    try{
                        motor.OpenStable66(false,((IPEndPoint)listener.LocalEndpoint).Port);
                        var card=motor.Devices.Single();
                        motor.Link(card,new[]{Color.Red});
                        int minimum=scenario==Scenario.Restore?52:16;
                        if(!SpinWait.SpinUntil(()=>motor.c.Available>=minimum,3000))
                            throw new TimeoutException("Falta la respuesta al primer color.");
                        motor.Drain66();
                        motor.Link(card,new[]{Color.Red});
                        motor.Link(card,new[]{Color.Blue});
                        check(!motor.NeedsReopen66()&&card.Id==88,"Conserva la sesión tras conectar un mando sin repetir fotogramas.");
                    }catch(Motor.Changed66){changed=true;}
                    catch(IOException e){
                        if(!e.Message.Contains("1050")||!e.Message.Contains("estado 5"))throw;
                        denied=true;
                    }
                }
                if(!server.Wait(4500))throw new TimeoutException("Simulador de OpenRGB.");
                check(scenario==Scenario.Denied?denied:scenario==Scenario.Restore?!changed&&!denied:changed,
                    "Recuperación de OpenRGB · "+scenario);
            }finally{listener.Stop();}
        }
        using(var offline=new Motor{offline=true})
            check(offline.NeedsReopen66(),"Vuelve a buscar el SDK al conectar un accesorio sin motor activo.");
        check(Luz.Game("Furi",@"F:\Juegos\Steam\SteamApps\Common\Furi\Furi.exe",false)&&
              Luz.Game("Demo",@"E:\XboxGames\Demo\Content\Demo.exe",false)&&
              Luz.Game("Demo","G:/GOG Games/Demo/Demo.exe",false)&&
              Luz.Game("Demo",@"H:\Epic Games\Demo\Demo.exe",false),
            "Detección de juegos al mover sus bibliotecas a otra unidad.");
        check(!Luz.Game("Tool",@"F:\Respaldos\XboxGames2\Tool.exe",true)&&
              !Luz.Game("Tool",@"F:\Epic Games\Launcher\Tool.exe",true)&&
              !Luz.Game("GameOverlay",@"F:\Steam\steamapps\common\GameOverlay.exe",true),
            "Un lanzador o una superposición no activan el perfil.");
    }
}
