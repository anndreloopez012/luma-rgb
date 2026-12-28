using System;
using System.ServiceProcess;

internal sealed class Streaming100 {
    public string host="",service="",help="Configura un servidor local compatible en tu PC.";
    public bool installed,active;
    static Streaming100 saved;
    static DateTime sampled;
    static readonly object gate=new object();
    internal static Streaming100 Read(){
        lock(gate){
            if(saved!=null&&DateTime.UtcNow-sampled<TimeSpan.FromSeconds(8))return saved;
            var result=new Streaming100();
            foreach(string name in new[]{"WinpolloService","SunshineService","ApolloService"}){
                try{
                    using(var s=new ServiceController(name)){
                        var status=s.Status;
                        result.installed=true;result.host=name.Replace("Service","");
                        result.service=name;result.active=status==ServiceControllerStatus.Running;
                        result.help=result.active?"En Moonlight elige esta PC y uno de los juegos o lanzadores compartidos.":"Inicia el servicio en tu PC para conectar desde Moonlight.";
                        if(result.active)break;
                    }
                }catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
            }
            sampled=DateTime.UtcNow;
            return saved=result;
        }
    }
}
