using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Threading.Tasks;
using System.Windows.Automation;
using System.Windows.Controls;
using Library=NativeLibrary159;

internal static partial class ClassicRemote {
    // Opt-in, read-only check. Use only the configured client target or the
    // loopback address of the one active host. Never send pairing credentials.
    enum Live185 { Unknown, Available, Occupied }
    static Live185 ServerState185(string xml) {
        if(String.IsNullOrWhiteSpace(xml)||xml.Length>32768)return Live185.Unknown;
        try {
            var safe=new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,
                MaxCharactersInDocument=32768,IgnoreComments=true};
            var doc=new XmlDocument{XmlResolver=null};
            using(var input=XmlReader.Create(new StringReader(xml),safe))doc.Load(input);
            var root=doc.DocumentElement;
            if(root==null||root.Name!="root"||root.NamespaceURI!=""||root.GetAttribute("status_code")!="200")return Live185.Unknown;
            var states=root.SelectNodes("state");var games=root.SelectNodes("currentgame");
            if(states.Count!=1||games.Count!=1||root.SelectNodes("appversion").Count!=1||
               states[0].ChildNodes.Count!=1||games[0].ChildNodes.Count!=1||
               !Regex.IsMatch(games[0].InnerText,@"\A[0-9]{1,10}\z")||
               !Regex.IsMatch(root["appversion"].InnerText,@"\A[0-9]{1,5}(?:\.-?[0-9]{1,6}){1,4}\z"))return Live185.Unknown;
            string state=states[0].InnerText;
            if(state=="SUNSHINE_SERVER_BUSY"||state=="MJOLNIR_SERVER_BUSY")return Live185.Occupied;
            if(state!="SUNSHINE_SERVER_FREE"&&state!="MJOLNIR_SERVER_FREE")return Live185.Unknown;
            return games[0].InnerText=="0"?Live185.Available:Live185.Occupied;
        }catch(XmlException){return Live185.Unknown;}
    }
    static int Port185(string body,int fallback){
        var lines=Regex.Matches(body,@"(?im)^[ \t]*port[ \t]*=[ \t]*([^#\r\n]*)");
        if(lines.Count==0)return fallback;
        int port;
        if(lines.Count>1||!Int32.TryParse(lines[0].Groups[1].Value.Trim(),out port)||port<1024||port>65510)return 0;
        return port;
    }
    static Live185 Read185(string host,int port){
        if(port<1024||port>65510||host!="127.0.0.1"&&!Private(host+":"+port))return Live185.Unknown;
        try{
            var req=(HttpWebRequest)WebRequest.Create("http://"+host+":"+port+"/serverinfo");
            req.AllowAutoRedirect=false;req.Proxy=null;req.UseDefaultCredentials=false;
            req.Timeout=req.ReadWriteTimeout=1800;req.KeepAlive=false;
            using(var res=(HttpWebResponse)req.GetResponse()){
                if(res.StatusCode!=HttpStatusCode.OK||res.ContentLength>32768)return Live185.Unknown;
                byte[] bytes=new byte[32769];int used=0,n;
                var clock=System.Diagnostics.Stopwatch.StartNew();
                using(var stream=res.GetResponseStream()){
                    while(used<bytes.Length&&(n=stream.Read(bytes,used,bytes.Length-used))>0){
                        used+=n;
                        if(clock.ElapsedMilliseconds>2500)return Live185.Unknown;
                    }
                }
                if(used>=bytes.Length)return Live185.Unknown;
                return ServerState185(new UTF8Encoding(false,true).GetString(bytes,0,used).TrimStart('\uFEFF'));
            }
        }catch(WebException e){if(e.Response!=null)e.Response.Close();return Live185.Unknown;}
        catch{return Live185.Unknown;}
    }
    static int ServerPort188(Streaming100 service){
        var catalog=Server();
        if(String.IsNullOrEmpty(catalog))return 0;
        string config=Path.Combine(Path.GetDirectoryName(catalog),"sunshine.conf");
        if(File.Exists(config)&&!Library.LocalFile(config,1<<20))return 0;
        return Port185(File.Exists(config)?File.ReadAllText(config):"",service.host=="Winpollo"?50489:47989);
    }
    // The authenticated activity endpoint only permits an explicit local check.
    // Never accept a network address, service name or port from the handset.
    static readonly object gate188=new object();
    static readonly System.Diagnostics.Stopwatch clock188=System.Diagnostics.Stopwatch.StartNew();
    static long next188;
    static string lastHost188="";
    static Live185 cached188;
    static string State188(bool active,Live185 state){
        return !active?"stopped":state==Live185.Available?"ready":state==Live185.Occupied?"busy":"unknown";
    }
    internal static object Mobile188(){
        var service=Streaming100.Read();
        var status=Live185.Unknown;
        if(service.active&&Desktop(Edition110.Read())){
            lock(gate188){
                if(clock188.ElapsedMilliseconds>=next188||lastHost188!=service.host){
                    lastHost188=service.host;cached188=Live185.Unknown;
                    try{
                        int port=ServerPort188(service);
                        if(port>0)cached188=Read185("127.0.0.1",port);
                    }catch(Exception){cached188=Live185.Unknown;}
                    next188=clock188.ElapsedMilliseconds+3500;
                }
                status=cached188;
            }
        }
        return new{service.host,service.installed,service.active,probe188=State188(service.active,status)};
    }
    internal static string Inspect185(out bool live){
        live=false;
        try{
            var edition=Edition110.Read();
            bool local=Desktop(edition);
            string brand,address;int port;Client requested=null;
            if(local){
                var service=Streaming100.Read();
                if(!service.active)return "Inicia el servidor en este equipo.";
                brand=service.host;
                port=ServerPort188(service);
                address="127.0.0.1";
            }else if(Handheld(edition)){
                var settings=Settings();
                if(settings==null)return "Configura el escritorio en Moonlight.";
                requested=Resolve(settings);
                if(requested==null)return "Selecciona el cliente Moonlight.";
                var parts=settings.address.Split(':');address=parts[0];
                port=parts.Length==1?47989:Int32.Parse(parts[1]);
                brand="Escritorio";
            }else return "Activa Streaming en los módulos de Luma.";
            if(port==0)return "Revisa el puerto del servidor.";
            var result=Read185(address,port);
            if(!local&&result==Live185.Available)return Verify186(requested,out live);
            if(!local&&!Matches186(requested,Resolve(Settings())))return "Cambió el escritorio. Vuelve a comprobarlo.";
            live=result!=Live185.Unknown;
            if(result==Live185.Occupied)return brand+"   ·   Sesión en curso";
            if(result==Live185.Available)return brand+"   ·   Disponible en esta PC";
            return brand+(local?"   ·   Sin respuesta. Revisa el servicio.":"   ·   Revisa la red y el puerto.");
        }catch{return "Revisa la configuración de streaming.";}
    }
    static void CheckHost185(Action<bool,string> ok){
        string free="<root status_code=\"200\"><appversion>7.1.431.-1</appversion><state>SUNSHINE_SERVER_FREE</state><currentgame>0</currentgame></root>";
        ok(ServerState185(free)==Live185.Available,"host idle");
        ok(State188(true,ServerState185(free))=="ready"&&State188(true,ServerState185(free.Replace("FREE","BUSY")))=="busy"&&
            State188(true,ServerState185("<root/>"))=="unknown"&&State188(false,Live185.Available)=="stopped","mobile host state");
        ok(ServerState185(free.Replace("FREE","BUSY"))==Live185.Occupied,"host busy");
        ok(ServerState185(free.Replace(">0<",">1<"))==Live185.Occupied,"preserve suspended session");
        foreach(var text in new[]{null,"<html/>",free.Replace("200","401"),free.Replace("FREE","UNKNOWN"),
            free.Replace("</root>","<state>FREE</state></root>"),free.Replace("appversion","other"),
            free.Replace(">0<",">off<"),free+free,"<!DOCTYPE root>"+free,free+new string(' ',32768)})
            ok(ServerState185(text)==Live185.Unknown,"unknown reply never indicates a ready server");
        ok(Port185("#port = 5000",47989)==47989&&Port185("port=50489 # host",47989)==50489,"host port");
        ok(Port185("port=10",47989)==0&&Port185("port=2000\nport=3000",47989)==0,"ambiguous port");
    }
}
internal sealed partial class ClassicHost {
    void Status185(){
        Row("Comprobar conexión de streaming",InspectConnection185);
    }
    bool probing185;
    async void InspectConnection185(){
        if(probing185||!toolOpen||menu!="modules"||disposed||pending)return;
        var button=tools[focus];
        var label=(TextBlock)button.Content;
        probing185=true;
        try{
            label.Text="Comprobando conexión…";
            string result=test?"Prueba local   ·   Sin conexión de red":await Task.Run(()=>{
                bool live;return ClassicRemote.Inspect185(out live);
            });
            if(disposed||!toolOpen||menu!="modules"||!tools.Contains(button))return;
            label.Text=result;
            AutomationProperties.SetName(button,result+". Pulsa para repetir la prueba.");
        }finally{probing185=false;}
    }
}
