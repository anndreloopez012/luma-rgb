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
    static string Query(string ip, byte[] pin, string path, string cookie = "", string value = "", bool post = true)
    {
        using (var c = new TcpClient(ip, HubServer.Port))
        using (var s = new SslStream(c.GetStream(), false, (sender, cert, chain, errors) => cert != null && cert.GetRawCertData().SequenceEqual(pin)))
        {
            c.ReceiveTimeout = 8000;
            s.AuthenticateAsClient(ip, null, SslProtocols.Tls12, false);
            string host = ip + ":" + HubServer.Port;
            string data = (post ? "POST " : "GET ") + path + " HTTP/1.1\r\nHost: " + host + "\r\nConnection: close\r\n";
            if (post)
                data += "Origin: https://" + host + "\r\nX-Luma: 3\r\nX-Value: " + value + "\r\nContent-Length: 0\r\n";
            if (cookie != "")
                data += "Cookie: " + cookie + "\r\n";
            var bytes = Encoding.ASCII.GetBytes(data + "\r\n");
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
            "/hub.css",
            "/hub.js",
            "/sw.js",
            "/app.webmanifest",
            "/icon192.png",
            "/icon512.png"
        }

        )
            check(Query(ip, pin, url, "", "", false).StartsWith("HTTP/1.1 200"), url);
        check(Query(ip, pin, "/state").StartsWith("HTTP/1.1 401"), "Sin sesión");
    }

    public static void Run(Action<bool, string> check)
    {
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
                check(Query(ip, pin, "/mode", cookie, "2").StartsWith("HTTP/1.1 200"), "Modo de juego");
                check(Query(ip, pin, "/brightness", cookie, "101").StartsWith("HTTP/1.1 400"), "Límite de brillo");
                check(Query(ip, pin, "/media", cookie, "play").StartsWith("HTTP/1.1 403"), "Multimedia denegada");
                server.Revoke(id);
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
