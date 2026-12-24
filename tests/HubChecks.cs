using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Text;

static class HubChecks
{
    static string Query(string ip, byte[] pin, string path, string cookie = "", string value = "", bool post = true, string payload = "")
    {
        using (var c = new TcpClient(ip, HubServer.Port))
        using (var s = new SslStream(c.GetStream(), false, (sender, cert, chain, errors) => cert != null && cert.GetRawCertData().SequenceEqual(pin)))
        {
            c.ReceiveTimeout = 8000;
            s.AuthenticateAsClient(ip, null, SslProtocols.Tls12, false);
            string host = ip + ":" + HubServer.Port;
            string data = (post ? "POST " : "GET ") + path + " HTTP/1.1\r\nHost: " + host + "\r\nConnection: close\r\n";
            if (post)
                data += "Origin: https://" + host + "\r\nX-Luma: 3\r\nX-Value: " + value + "\r\nContent-Length: " + payload.Length + "\r\n";
            if (cookie != "")
                data += "Cookie: " + cookie + "\r\n";
            var bytes = Encoding.ASCII.GetBytes(data + "\r\n" + payload);
            s.Write(bytes, 0, bytes.Length);
            using (var reader = new StreamReader(s))
                return reader.ReadToEnd();
        }
    }

    public static void Probe(string ip, byte[] pin, Action<bool, string> check)
    {
        foreach (string url in new[]
        {
            "/",
            "/actualizar",
            "/fuse.js?v=600",
            "/ux.js?v=600",
            "/ux.css?v=600",
            "/fuse-license.txt",
            "/?tab=0",
            "/?tab=1",
            "/?tab=2",
            "/?tab=3",
            "/?tab=4",
            "/?tab=5",
            "/?tab=6",
            "/wake120.js?v=1200", "/suite.js?v=1200", "/hub.js?v=1200", "/?tab=7", "/?tab=8", "/pad62.js?v=620", "/pad62.css?v=620", "/pad62.css?v=630", "/pad62.js?v=630", "/pad62.css?v=640","/pad62.js?v=640", "/pad62.js?v=650", "/pad62.css?v=650", "/devices.js?v=1170", "/suite.js?v=1170", "/ux.css?v=1170", "/devices.js?v=1160", "/suite.js?v=1160", "/ux.css?v=1160", "/devices.js?v=1150", "/suite.js?v=1150", "/ux.css?v=1150", "/devices.js?v=1130", "/suite.js?v=1130", "/ux.css?v=1130", "/devices.js?v=1120", "/suite.js?v=1120", "/ux.css?v=1120", "/devices.js?v=1110", "/suite.js?v=1110", "/ux.css?v=1110", "/devices.js?v=1100", "/suite.js?v=1100", "/ux.css?v=1100", "/devices.js?v=1020", "/suite.js?v=1020", "/ux.css?v=1020", "/devices.js?v=1010", "/suite.js?v=1010", "/ux.css?v=1010", "/devices.js?v=1000", "/suite.js?v=1000", "/devices.js?v=800", "/suite.js?v=800", "/devices.js?v=670", "/suite.js?v=670", "/devices.js?v=660", "/suite.js?v=660",
            "/devices.js?v=600",
            "/hub.css?v=511",
            "/gestures156.js?v=1560","/hub.css?v=1560","/suite.js?v=1560","/wake120.js?v=1560",
            "/deck.css?v=511",
            "/suite.js?v=511",
            "/connect.js?v=511",
            "/hub.js?v=511",
            "/app.webmanifest?v=511",
            "/hub.css",
            "/hub.js",
            "/connect.js",
            "/jsQR.js",
            "/jsQR-license.txt",
            "/deck.css",
            "/suite.js",
            "/sw.js",
            "/app.webmanifest",
            "/icon5-192.png?v=1200", "/icon5-180.png?v=1200", "/icon5-512.png?v=1200",
            "/favicon.ico", "/apple-touch-icon.png", "/apple-touch-icon-precomposed.png",
            "/icon192.png",
            "/icon512.png"
        }

        )
            check(Query(ip, pin, url, "", "", false).StartsWith("HTTP/1.1 200"), url);
        check(Query(ip, pin, "/state").StartsWith("HTTP/1.1 401"), "Sin sesión");
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll",SetLastError=true)]
    static extern bool GetHandleInformation(IntPtr handle,out uint flags);
    [System.Runtime.InteropServices.DllImport("kernel32.dll",SetLastError=true)]
    static extern bool SetHandleInformation(IntPtr handle,uint mask,uint flags);
    static void VerifySocket150(Action<bool,string> check){
        var listener=new TcpListener(IPAddress.Loopback,0);
        Action<Socket> isolate=socket=>{
            uint flags;
            check(SetHandleInformation(socket.Handle,1,1)&&GetHandleInformation(socket.Handle,out flags)&&(flags&1)!=0,"Fixture simulates inherited Winsock socket");
            HubServer.OwnSocket150(socket);
            check(GetHandleInformation(socket.Handle,out flags)&&(flags&1)==0,"Hub socket stays private on process launch");
        };
        try{
            isolate(listener.Server);listener.Start();
            using(var phone=new TcpClient()){
                phone.Connect((IPEndPoint)listener.LocalEndpoint);
                using(var client=listener.AcceptTcpClient())isolate(client.Client);
            }
        }finally{listener.Stop();}
    }
    public static void Run(Action<bool, string> check)
    {
        VerifySocket150(check);
        var dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test-" + Guid.NewGuid().ToString("N"));
        var address = IPAddress.Loopback;
        string ip = address.ToString(), cookie, id;
        Func<string, string, string> command = (a, v) => a == "state" ? "{\"ok\":true}" : Luz.ValidControl(a, v) ? "ok" : "invalid";
        try
        {
            byte[] pin;
            using (var cert = HubIdentity.Get(dir, address))
                pin = cert.RawData;
            using (var server = new HubServer(address, dir, command, Luz.Resource))
            {
                server.Start();
                Probe(ip, pin, check);
                string token = server.Pair().Split('#')[1];
                string response = Query(ip, pin, "/pair", "", token);
                check(response.Contains("Secure; HttpOnly; SameSite=Strict"), "Cookie segura");
                cookie = response.Split(new[] { "Set-Cookie: " }, StringSplitOptions.None)[1].Split(';')[0];
                id = server.Pending.Id;
                check(Query(ip, pin, "/pair", "", token).StartsWith("HTTP/1.1 403"), "QR usado");
                check(Query(ip, pin, "/mode", cookie, "1").StartsWith("HTTP/1.1 401"), "Pendiente");
                check(!server.Approve("other", true, true) && !server.Approve(id, false, false), "Código y permisos");
                check(server.Approve(id, true, false), "Autorizar RGB");
                check(Query(ip, pin, "/state", cookie).Contains("\"media\":false"), "Permisos");
                server.InventoryRevision66=()=>113;
                server.LightRevision66=()=>6;
                check(server.RevisionFields66(0,false)=="","Sin cambios de hardware para invitados");
                check(server.RevisionFields66(1,false).Contains("\"inventory66\":113"),"Inventario para estadísticas");
                check(server.RevisionFields66(0,true)==",\"lighting66\":6","Solo RGB sin exponer el inventario");
                check(Query(ip, pin, "/mode", cookie, "2").StartsWith("HTTP/1.1 200"), "Modo de juego");
                check(Query(ip, pin, "/brightness", cookie, "101").StartsWith("HTTP/1.1 400"), "Límite de brillo");
                check(Query(ip, pin, "/media", cookie, "play").StartsWith("HTTP/1.1 403"), "Multimedia denegada");
                server.Extra = (phone, route, value, data) => route == "upload" && Encoding.ASCII.GetString(data) != "hello" ? null : "{}";
                check(Query(ip, pin, "/stats", cookie).StartsWith("HTTP/1.1 403"), "No ampliar sesiones antiguas");
                check(Query(ip,pin,"/inventory",cookie).StartsWith("HTTP/1.1 403"),"Inventario sin permiso");
                check(Query(ip,pin,"/lights52",cookie).StartsWith("HTTP/1.1 200"),"Luces con RGB");
                check(Query(ip,pin,"/lights52").StartsWith("HTTP/1.1 403"),"Luces sin sesión");
                check(Query(ip,pin,"/sound52",cookie).StartsWith("HTTP/1.1 403"),"Audio sin permiso");
                check(Query(ip,pin,"/input52",cookie).StartsWith("HTTP/1.1 403"),"Entrada sin permiso");
                check(Query(ip,pin,"/mouse",cookie,"1,1").StartsWith("HTTP/1.1 403"),"Mouse without permission denied");
                check(Query(ip,pin,"/review127",cookie,"game").StartsWith("HTTP/1.1 403"),"No installation review without game permission");
                check(HubServer.Permission("review127")==2,"Review uses the library grant");
                check(Luz.SteamPercent127("\"BytesDownloaded\" \"50\" \"BytesToDownload\" \"125\"")==40&&
                    Luz.SteamPercent127("\"BytesDownloaded\" \"900\" \"BytesToDownload\" \"125\"")==-1,"Exact Steam progress");
                check(Luz.StreamIdentity127("pninvalid")==""&&Luz.StreamIdentity127("pn"+new string('a',32))=="pn3d3f7c4798756a46c7fc536b0d0d3aae","Exact stream reference");
                string prefix121, key121=new string('a',43), target121="https://192.168.1.9:8790/luma/wake/";
                check(HubServer.Receiver121("192.168.1.8",target121+key121,out prefix121)&&prefix121==target121,"Local receiver without token in CSP");
                check(HubServer.Receiver121("192.168.1.8","https://192.168.1.9:8123/api/webhook/"+key121,out prefix121),"HA local");
                foreach(string invalid in new[]{target121+"a",target121+key121+"?x",target121+key121+"\n",target121.Replace("https:","http:")+key121,target121.Replace(".9:",".8:")+key121,target121.Replace(".9:",".255:")+key121,target121.Replace(".1.",".2.")+key121,target121.Replace(".9:",".09:")+key121})
                    check(!HubServer.Receiver121("192.168.1.8",invalid,out prefix121),"Reject unsafe receiver");
                check(!server.SetReceiver121(id,32,target121+key121)&&server.WakeGrant121(id)==null,"No off-subnet grant");
                string fake121=Path.Combine(dir,"relay");
                Directory.CreateDirectory(fake121);
                var pc121=IPAddress.Parse("192.168.1.8");
                string db121=Path.Combine(fake121,"phones-"+pc121+".json");
                File.WriteAllText(db121,"[{\"Id\":\"demo\",\"End\":"+DateTime.UtcNow.AddDays(1).Ticks+",\"Access\":32}]");
                using(var local121=new HubServer(pc121,fake121,command,n=>new byte[0])){
                    check(local121.SetReceiver121("demo",32,target121+key121),"Allow scoped relay");
                    check(local121.WakeGrant121("demo")!=null && local121.WakeGrant121("unpaired")==null,"Paired receiver only");
                    check(!File.ReadAllText(db121).Contains(key121)&&local121.WakePolicy121==" "+target121,"Protected receiver and scoped policy");
                }
                using(var local121=new HubServer(pc121,fake121,command,n=>new byte[0])){
                    check(local121.WakeGrant121("demo")!=null,"Restore receiver");
                    local121.SetAccess("demo",64);
                    local121.SetAccess("demo",96);
                    check(local121.WakeGrant121("demo")==null && local121.WakePolicy121=="","Revoked receiver stays removed");
                }
                server.SetAccess(id,64);
                check(Query(ip,pin,"/mouse",cookie,"1,1").StartsWith("HTTP/1.1 200"),"Direct mouse");
                check(Query(ip,pin,"/type",cookie,"hola").StartsWith("HTTP/1.1 200"),"Direct keyboard");
                check(Query(ip,pin,"/input52",cookie).StartsWith("HTTP/1.1 200"),"Entrada con permiso");
                var original120=server.Extra;
                server.Extra=(phone,route,value,data)=>"{\"input120\":\"focus\"}";
                check(Query(ip,pin,"/mouse",cookie,"left").StartsWith("HTTP/1.1 423"),"Protected target reports blocked input");
                server.Extra=original120;
                server.SetAccess(id,4);
                check(Query(ip,pin,"/type",cookie,"hola").StartsWith("HTTP/1.1 403"),"Keyboard revoked");
                check(Query(ip,pin,"/sound52",cookie).StartsWith("HTTP/1.1 200"),"Audio con permiso");
                server.SetAccess(id, 1);
                check(Query(ip,pin,"/inventory",cookie).StartsWith("HTTP/1.1 200"),"Inventario con permiso");
                check(Query(ip, pin, "/stats", cookie).StartsWith("HTTP/1.1 200"), "Estadísticas autorizadas");
                check(Query(ip, pin, "/energy", cookie, "off").StartsWith("HTTP/1.1 403"), "Sin permiso de energía");
                check(Query(ip, pin, "/mouse", cookie, "left").StartsWith("HTTP/1.1 403"), "Entrada denegada");
                check(Query(ip, pin, "/upload", cookie, "a.txt", true, "hello").StartsWith("HTTP/1.1 403"), "Transferencia denegada");
                server.SetAccess(id, 8);
                check(Query(ip,pin,"/inventory",cookie).StartsWith("HTTP/1.1 403"),"Inventario revocado");
                check(Query(ip, pin, "/upload", cookie, "a.txt", true, "hello").StartsWith("HTTP/1.1 200"), "Transferencia binaria");
                check(Query(ip, pin, "/stats", cookie).StartsWith("HTTP/1.1 403"), "Retirada de permiso");
                check(HubServer.Permission("pad62")==64&&HubServer.Permission("theme62")==128,"Permisos de mando y apariencia");
                check(HubServer.Permission("health")==1&&HubServer.Permission("cover")==2&&HubServer.Permission("events")==2,"Lectura limitada del panel y biblioteca");
                check(HubServer.Permission("execute") == 0, "No ejecutar rutas desconocidas");
                check(Luz.Low(Enumerable.Repeat(10000u, 99).Concat(new uint[] { 40000 }).ToArray()) == 25, "1 % low");
                check(Luz.Low(new uint[] { 10000 }) == 0, "Muestras insuficientes");
                check(Query(ip, pin, "/layout").StartsWith("HTTP/1.1 403"), "Deck privado");
                check(Query(ip, pin, "/layout", cookie).Contains("\"cols\":3"), "Deck inicial");
                check(server.Linked120, "Teléfono aprobado");
                string qr120 = server.Pair().Split('#')[1];
                check(!server.Linked120 && Query(ip, pin, "/linked", "", qr120).StartsWith("HTTP/1.1 401"), "Sin sesión no confirma QR");
                check(Query(ip, pin, "/linked", cookie, "expired").StartsWith("HTTP/1.1 403") && !server.Linked120, "Rechaza QR incorrecto");
                check(Query(ip, pin, "/linked", cookie, qr120).StartsWith("HTTP/1.1 200") && server.Linked120 && server.Devices.Length == 1, "Reconoce equipo vinculado sin duplicarlo");
                check(Query(ip, pin, "/pair", "", qr120).StartsWith("HTTP/1.1 403"), "QR confirmado consumido");
                var grid = server.ReadLayout(id);
                grid.panels[0].cols = 4;
                grid.favorites.AddRange(new[] { "steam", "xbox" });
                check(server.WriteLayout(id, grid) == 200, "Guardar desde PC");
                check(Query(ip, pin, "/layout", cookie).Contains("\"cols\":4"), "Leer el panel de Windows");
                check(Query(ip, pin, "/state", cookie).Contains("\"revision\":1"), "Cambio de revisión");
                grid.favorites.Reverse();
                string updated = new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(grid);
                check(Query(ip, pin, "/layout", cookie, "", true, updated).StartsWith("HTTP/1.1 200"), "Guardar desde móvil");
                check(Query(ip, pin, "/layout", cookie, "", true, updated).StartsWith("HTTP/1.1 409"), "Ediciones simultáneas");
                using (var reader = new HubServer(address, dir, command, Luz.Resource))
                    check(reader.ReadLayout(id).favorites.SequenceEqual(new[] { "xbox", "steam" }), "Orden persistente");
                grid = server.ReadLayout(id);
                grid.panels[0].cols = 9;
                check(server.WriteLayout(id, grid) == 400, "Tamaño inadmisible");
                grid.panels[0].cols = 3;
                grid.panels[0].keys[0].id = "execute";
                check(server.WriteLayout(id, grid) == 400, "Acción fuera de catálogo");
                check(server.ReadLayout(id).panels[0].cols == 4, "Edición aislada");
                server.Revoke(id);
                check(Query(ip, pin, "/layout", cookie).StartsWith("HTTP/1.1 403"), "Revocar Deck");
                check(!server.Granted(id, 8), "Revocación avanzada");
                var token120=server.Pair().Split('#')[1];
                var issued120=Query(ip,pin,"/pair","",token120);
                var onlyInput=server.Pending.Id;
                check(issued120.StartsWith("HTTP/1.1 200")&&server.Approve(onlyInput,false,false,true),"Approve direct input when pairing");
                check(server.Granted(onlyInput,64)&&!server.Granted(onlyInput,32)&&!server.Granted(onlyInput,256),"Pairing grants only the selected permission");
                server.Revoke(onlyInput);
                check(!server.Granted(onlyInput,64),"Input permission revoked");
                check(Query(ip, pin, "/state", cookie).StartsWith("HTTP/1.1 401"), "Revocación");
            }

            using (var server = new HubServer(address, dir, command, Luz.Resource))
                check(server.Devices.Length == 0, "Revocación persistente");
        }
        finally
        {
            if (Directory.Exists(dir))
                Directory.Delete(dir, true);
        }
    }
}
