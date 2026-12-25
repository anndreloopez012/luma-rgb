using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

internal sealed partial class HubServer : IDisposable
{
#if LUMA_HUB_LOOP
    // Compiled only into the isolated HTTPS probe, never either app binary.
    internal int Port {get;private set;}
    internal byte[] TestPublic175(){return cert.RawData;}
#else
    internal const int Port = 8787;
#endif
    internal sealed class Phone
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public long End { get; set; }
        public bool Rgb { get; set; }
        public bool Media { get; set; }
        public int Access { get; set; }
        public Layout Grid { get; set; }
        public string Receiver121 {get;set;}

        public override string ToString()
        {
            if(Id=="local")return "Esta PC  ·  Local";
            return Name + "  ·  " + (Rgb ? "RGB " : "") + (Media ? "Audio" : "");
        }
    }

    readonly string dir, db;
    readonly IPAddress ip;
    internal string WakeAddress { get { return ip.ToString(); } }
    readonly byte[] subnet;
    readonly object gate = new object ();
    readonly List<Phone> devices = new List<Phone>();
    readonly Func<string, string, string> dispatch;
    readonly Func<string, byte[]> asset;
    readonly X509Certificate2 cert;
    readonly SemaphoreSlim slots = new SemaphoreSlim(10, 10);
    TcpListener listener;
    volatile bool closed;
    Phone pending;
    string ticket;
    bool confirmed120;
    internal bool Linked120 { get { lock(gate) return confirmed120; } }
    DateTime valid;
    int attempts;
    DateTime window;
    const string Cookie = "__Host-Luma=";
    public string Origin
    {
        get
        {
            return "https://" + ip + ":" + Port;
        }
    }

    public readonly string Fingerprint;
    public string CertificatePath
    {
        get
        {
            return HubIdentity.PublicPath(dir, ip);
        }
    }

    public static bool Local(IPAddress address)
    {
        var b = address.GetAddressBytes();
        return b.Length == 4 && (b[0] == 10 || b[0] == 192 && b[1] == 168 || b[0] == 172 && b[1] >= 16 && b[1] <= 31);
    }

    public HubServer(IPAddress address, string directory, Func<string, string, string> command, Func<string, byte[]> resource)
    {
#if LUMA_HUB_LOOP
        if(!IPAddress.Loopback.Equals(address))throw new ArgumentException("Loopback only");
#endif
        ip = address;
        subnet = ip.GetAddressBytes();
        dir = directory;
        db = Path.Combine(dir, "phones-" + ip + ".json");
        dispatch = command;
        asset = resource;
        cert = HubIdentity.Get(dir, ip);
        Fingerprint = HubIdentity.Fingerprint(File.ReadAllBytes(CertificatePath));
        if (File.Exists(db))
        {
            var existing = new JavaScriptSerializer().Deserialize<Phone[]>(File.ReadAllText(db));
            devices.AddRange(existing.Where(p => p.End > DateTime.UtcNow.Ticks).Take(8));
        }
        RebuildPolicy121();
    }

    // A lighting engine launched by the same .NET Framework process can outlive
    // us. It must never retain the HTTPS listener or an accepted phone socket.
    // Clear the Windows inheritance bit before binding or dispatching.
    internal static readonly object SocketGate150=new object();
    [System.Runtime.InteropServices.DllImport("kernel32.dll",SetLastError=true)]
    static extern bool SetHandleInformation(IntPtr handle,uint mask,uint flags);
    internal static void OwnSocket150(Socket socket){
        if(!SetHandleInformation(socket.Handle,1,0)){
            int error=System.Runtime.InteropServices.Marshal.GetLastWin32Error();
            socket.Dispose();
            throw new System.ComponentModel.Win32Exception(error);
        }
    }
    public void Start()
    {
        lock(SocketGate150){
            listener = new TcpListener(ip, Port);
            OwnSocket150(listener.Server);
        }
        listener.ExclusiveAddressUse = true;
        listener.Start(10);
#if LUMA_HUB_LOOP
        var endpoint=(IPEndPoint)listener.LocalEndpoint;
        if(!endpoint.Address.Equals(IPAddress.Loopback)||endpoint.Port<=0||endpoint.Port==8787){
            listener.Stop();throw new IOException("Unexpected test endpoint");
        }
        Port=endpoint.Port;
#endif
        new Thread(Accept)
        {
            IsBackground = true,
            Name = "Luma HTTPS"
        }.Start();
    }

    void Accept()
    {
        while (!closed)
        {
            try
            {
                var client = listener.AcceptTcpClient();
                OwnSocket150(client.Client);
                var remote = ((IPEndPoint)client.Client.RemoteEndPoint).Address.GetAddressBytes();
                if (!remote.Take(3).SequenceEqual(subnet.Take(3)) || !slots.Wait(0))
                {
                    client.Close();
                    continue;
                }

                ThreadPool.QueueUserWorkItem(delegate
                {
                    try
                    {
                        using (client)
                            Serve(client);
                    }
                    catch (Exception)
                    {
                    }
                    finally
                    {
                        slots.Release();
                    }
                });
            }
            catch
            {
                if (!closed)
                    Thread.Sleep(300);
            }
        }
    }

    public string Pair()
    {
        lock (gate)
        {
            pending = null;
            confirmed120 = false;
            ticket = HubIdentity.Token();
            valid = DateTime.UtcNow.AddMinutes(3);
            return Origin + "/#" + ticket;
        }
    }

    public void Cancel()
    {
        lock (gate)
        {
            ticket = null;
            pending = null;
            valid = DateTime.MinValue;
        }
    }

    public Phone Pending
    {
        get
        {
            lock (gate)
            {
                return pending != null && pending.End > DateTime.UtcNow.Ticks ? pending : null;
            }
        }
    }

    public Phone[] Devices
    {
        get
        {
            lock (gate)
            {
                return devices.Where(p => p.End > DateTime.UtcNow.Ticks).ToArray();
            }
        }
    }

    public int Seconds
    {
        get
        {
            lock (gate)
            {
                return Math.Max(0, (int)(valid - DateTime.UtcNow).TotalSeconds);
            }
        }
    }

    void Save()
    {
        string tmp = db + ".tmp";
        File.WriteAllText(tmp, new JavaScriptSerializer().Serialize(devices));
        if (File.Exists(db))
            File.Replace(tmp, db, null);
        else
            File.Move(tmp, db);
        RebuildPolicy121();
    }

    public bool Approve(string id, bool rgb, bool media,bool input120=false)
    {
        lock (gate)
        {
            if (Pending == null || pending.Id != id || !rgb && !media && !input120)
                return false;
            devices.RemoveAll(p => p.End <= DateTime.UtcNow.Ticks);
            if (devices.Count >= 8)
                return false;
            pending.End = DateTime.UtcNow.AddDays(30).Ticks;
            pending.Rgb = rgb;
            pending.Access=input120?64:0;
            pending.Media = media;
            devices.Add(pending);
            Cancel();
            confirmed120 = true;
            Save();
            return true;
        }
    }

    public Func<string, string, string, byte[], string> Extra;
#if LUMA_PARITY
    internal const string ChangedPlayer177="{\"changedPlayer177\":true}";
#endif
    // Only counters cross the network, always under the component's own permission.
    internal Func<int> InventoryRevision66, LightRevision66;
    internal string RevisionFields66(int access,bool rgb)
    {
        string json="";
        if((access&1)!=0&&InventoryRevision66!=null)json+=",\"inventory66\":"+InventoryRevision66();
        if((rgb||(access&1)!=0)&&LightRevision66!=null)json+=",\"lighting66\":"+LightRevision66();
        return json;
    }
    public bool Granted(string id, int bit)
    {
        lock (gate)
            return !closed && devices.Any(p => p.Id == id && p.End > DateTime.UtcNow.Ticks && (bit==256?p.Rgb:(p.Access & bit)==bit));
    }

    public void SetAccess(string id, int access)
    {
        lock (gate)
        {
            var phone = devices.Find(p => p.Id == id);
            if (phone == null)
                return;
            phone.Access = access & 255;
            if((phone.Access&32)==0)phone.Receiver121=null;
            Save();
        }
    }

    internal static int Permission(string route)
    {
        switch (route)
        {
            case "lights52":
                return 256;
            case "inventory":
            case "health":
            case "stats":
                return 1;
            case "events":
            case "icon":
            case "cover":
            case "library":
            case "review127":
            case "open":
            case "switch":
            case "find":
            case "desktop":
            case "clip":
            case "record":
            case "obs":
                return 2;
            case "sound52":
            case "mix":
            case "volume":
            case "discord":
            case "microphone":
                return 4;
            case "upload":
            case "download":
            case "copy":
            case "paste":
            case "link":
            case "capture":
                return 8;
            case "displays":
            case "display":
            case "backup":
                return 16;
            case "wake":
            case "energy":
                return 32;
            case "pad62":
            case "input52":
            case "mouse":
            case "type":
                return 64;
            case "theme62":
            case "automation":
            case "smart":
            case "rules":
                return 128;
            default:
                return 0;
        }
    }

    public void Revoke(string id)
    {
        lock (gate)
        {
            devices.RemoveAll(p => p.Id == id);
            Save();
        }
    }

    static string Get(Dictionary<string, string> h, string key)
    {
        string result;
        return h.TryGetValue(key, out result) ? result : "";
    }

    static Dictionary<string, string> Headers(Stream stream, out string line, out byte[] first)
    {
        var data = new byte[12288];
        int n = 0;
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (n < data.Length && DateTime.UtcNow < deadline)
        {
            int got = stream.Read(data, n, data.Length - n);
            if (got == 0)
                break;
            n += got;
            string header = Encoding.ASCII.GetString(data, 0, n);
            int end = header.IndexOf("\r\n\r\n", StringComparison.Ordinal);
            if (end < 0)
                continue;
            first = new byte[n - end - 4];
            Array.Copy(data, end + 4, first, 0, first.Length);
            header = header.Substring(0, end + 4);
            var list = header.Split(new[] { "\r\n" }, StringSplitOptions.None);
            line = list[0];
            var h = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int j = 1; j < list.Length - 2; j++)
            {
                int colon = list[j].IndexOf(':');
                if (colon < 1)
                    throw new IOException();
                h.Add(list[j].Substring(0, colon).Trim(), list[j].Substring(colon + 1).Trim());
            }

            return h;
        }

        throw new IOException();
    }

    static void Reply(Stream s, int status, byte[] body, string type, string cookie,string paths="")
    {
        string headers = "HTTP/1.1 " + status + (status == 200 ? " OK" : " Error") + "\r\nConnection: close\r\nCache-Control: no-store\r\n" + "Content-Type: " + type + "\r\nContent-Length: " + body.Length + "\r\nReferrer-Policy: no-referrer\r\n" + "Content-Security-Policy: default-src 'self'; connect-src 'self'"+paths+"; img-src 'self' blob: data:; media-src 'self' blob:; object-src 'none'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'; style-src 'self' 'unsafe-inline'\r\n" + "X-Content-Type-Options: nosniff\r\nX-Frame-Options: DENY\r\n" + (cookie == null ? "" : "Set-Cookie: " + Cookie + cookie + "; Path=/; Secure; HttpOnly; SameSite=Strict; Max-Age=2592000\r\n") + "\r\n";
        var head = Encoding.ASCII.GetBytes(headers);
        s.Write(head, 0, head.Length);
        s.Write(body, 0, body.Length);
        s.Flush();
    }

    static void Json(Stream s, int code, string body, string cookie = null)
    {
        Reply(s, code, Encoding.UTF8.GetBytes(body), "application/json; charset=utf-8", cookie);
    }

    void Serve(TcpClient client)
    {
        client.ReceiveTimeout = 5000;
        client.SendTimeout = 5000;
        using (var ssl = new SslStream(client.GetStream(), false))
        {
            ssl.AuthenticateAsServer(cert, false, SslProtocols.Tls12, false);
            string line;
            byte[] first;
            var h = Headers(ssl, out line, out first);
            var request = line.Split(' ');
            if (closed || request.Length != 3 || request[2] != "HTTP/1.1" || Get(h, "Host") != ip + ":" + Port || h.ContainsKey("Transfer-Encoding") || request[1] != "/upload" && request[1] != "/layout" && (first.Length != 0 || h.ContainsKey("Content-Length") && Get(h, "Content-Length") != "0"))
            {
                Json(ssl, 400, "{}");
                return;
            }

            string path = request[1];
            if (request[0] == "GET")
            {
                // Match only known navigation links and versioned public assets.
                if (path == "/actualizar" || System.Text.RegularExpressions.Regex.IsMatch(path, @"^/\?tab=[0-8]$"))
                    path = "/";
                if (path.EndsWith("?v=1600", StringComparison.Ordinal) || path.EndsWith("?v=1560", StringComparison.Ordinal) || path.EndsWith("?v=1550", StringComparison.Ordinal) || path.EndsWith("?v=1540", StringComparison.Ordinal) || path.EndsWith("?v=1530", StringComparison.Ordinal) || path.EndsWith("?v=1520", StringComparison.Ordinal) || path.EndsWith("?v=1500", StringComparison.Ordinal) || path.EndsWith("?v=1320", StringComparison.Ordinal) || path.EndsWith("?v=1310", StringComparison.Ordinal) || path.EndsWith("?v=1300", StringComparison.Ordinal) || path.EndsWith("?v=1220", StringComparison.Ordinal) || path.EndsWith("?v=1210", StringComparison.Ordinal) || path.EndsWith("?v=1200", StringComparison.Ordinal) || path.EndsWith("?v=1170", StringComparison.Ordinal) || path.EndsWith("?v=1160", StringComparison.Ordinal) || path.EndsWith("?v=1150", StringComparison.Ordinal) || path.EndsWith("?v=1130", StringComparison.Ordinal) || path.EndsWith("?v=1120", StringComparison.Ordinal) || path.EndsWith("?v=1110", StringComparison.Ordinal) || path.EndsWith("?v=1100", StringComparison.Ordinal) || path.EndsWith("?v=1020", StringComparison.Ordinal) || path.EndsWith("?v=1010", StringComparison.Ordinal) || path.EndsWith("?v=1000", StringComparison.Ordinal) || path.EndsWith("?v=511", StringComparison.Ordinal) || path.EndsWith("?v=520", StringComparison.Ordinal) || path.EndsWith("?v=530", StringComparison.Ordinal) || path.EndsWith("?v=540", StringComparison.Ordinal) || path.EndsWith("?v=550", StringComparison.Ordinal) || path.EndsWith("?v=560", StringComparison.Ordinal) || path.EndsWith("?v=570", StringComparison.Ordinal) || path.EndsWith("?v=580", StringComparison.Ordinal) || path.EndsWith("?v=590", StringComparison.Ordinal) || path.EndsWith("?v=591", StringComparison.Ordinal) || path.EndsWith("?v=800", StringComparison.Ordinal) || path.EndsWith("?v=670", StringComparison.Ordinal) || path.EndsWith("?v=660", StringComparison.Ordinal) || path.EndsWith("?v=650", StringComparison.Ordinal) || path.EndsWith("?v=640", StringComparison.Ordinal) || path.EndsWith("?v=630", StringComparison.Ordinal) || path.EndsWith("?v=620", StringComparison.Ordinal) || path.EndsWith("?v=600", StringComparison.Ordinal))
                    path = path.Substring(0, path.LastIndexOf('?'));
                if(path=="/favicon.ico")path="/icon5-192.png";
                if(path=="/apple-touch-icon.png"||path=="/apple-touch-icon-precomposed.png")path="/icon5-180.png";
                string type = null;
                switch (path)
                {
                    case "/":
                        path = "/index.html";
                        type = "text/html; charset=utf-8";
                        break;
                    case "/pad62.css":
                    case "/deck.css":
                    case "/ux.css":
                    case "/hub.css":
                        type = "text/css";
                        break;
                    case "/pad62.js":
                    case "/fuse.js":
                    case "/devices.js":
                    case "/ux.js":
                    case "/gestures156.js":
                    case "/jsQR.js":
                    case "/connect.js":
                    case "/wake120.js":
                    case "/suite.js":
                    case "/hub.js":
                    case "/sw.js":
                        type = "text/javascript";
                        break;
                    case "/fuse-license.txt":
                    case "/jsQR-license.txt":
                        type = "text/plain; charset=utf-8";
                        break;
                    case "/app.webmanifest":
                        type = "application/manifest+json";
                        break;
                    case "/icon5-192.png":
                    case "/icon5-180.png":
                    case "/icon5-512.png":
                    case "/icon192.png":
                    case "/icon512.png":
                        type = "image/png";
                        break;
                }

                if (type == null)
                {
                    Json(ssl, 404, "{}");
                    return;
                }

                Reply(ssl, 200, asset(path.Substring(1)), type, null, path=="/index.html"?WakePolicy121:"");
                return;
            }

            if (request[0] != "POST" || Get(h, "Origin") != Origin || Get(h, "X-Luma") != "3")
            {
                Json(ssl, 403, "{}");
                return;
            }

            string value = Get(h, "X-Value");
            string token = null;
            foreach (var part in Get(h, "Cookie").Split(';'))
                if (part.Trim().StartsWith(Cookie, StringComparison.Ordinal))
                    token = part.Trim().Substring(Cookie.Length);
            string hash = token == null ? "" : HubIdentity.Hash(token);
            string issued = null, result = "{}";
            int status = 200;
            string route = path.StartsWith("/") ? path.Substring(1) : "";
            int grant = Permission(route);
            bool layout = path == "/layout";
            if (grant != 0 || layout)
            {
                if (!Granted(hash, grant) || Extra == null)
                {
                    Json(ssl, 403, "{}");
                    return;
                }

                lock (gate)
                {
                    if (DateTime.UtcNow >= window)
                    {
                        window = DateTime.UtcNow.AddSeconds(5);
                        attempts = 0;
                    }

                    if (++attempts > 140)
                        status = 429;
                }

                if (status != 200)
                {
                    Json(ssl, status, "{}");
                    return;
                }

                byte[] body = null;
                if (route == "upload" || layout && Get(h, "Content-Length") != "0" && Get(h, "Content-Length") != "")
                {
                    int size;
                    if (!int.TryParse(Get(h, "Content-Length"), out size) || size < 1 || size > (layout ? 65536 : 16777216) || first.Length > size)
                    {
                        Json(ssl, 413, "{}");
                        return;
                    }

                    body = new byte[size];
                    first.CopyTo(body, 0);
                    var limit = DateTime.UtcNow.AddSeconds(40);
                    for (int n = first.Length; n < size;)
                    {
                        int got = ssl.Read(body, n, size - n);
                        if (got <= 0 || DateTime.UtcNow > limit)
                            return;
                        n += got;
                    }
                }

                if (!Granted(hash, grant))
                {
                    Json(ssl, 403, "{}");
                    return;
                }

                try
                {
                    if (layout)
                    {
                        var js = new JavaScriptSerializer
                        {
                            MaxJsonLength = 100000,
                            RecursionLimit = 14
                        };
                        var data = body == null ? ReadLayout(hash) : js.Deserialize<Layout>(Encoding.UTF8.GetString(body));
                        status = body == null ? (data == null ? 403 : 200) : WriteLayout(hash, data);
                        result = status == 200 ? js.Serialize(data) : "{}";
                    }
                    else
                        result = Extra(hash, route, value, body);
                }
                catch
                {
                    result = null;
                }

                if((route=="mouse"||route=="type")&&result!=null&&result.StartsWith("{\"input120\":",StringComparison.Ordinal))status=423;
#if LUMA_PARITY
                if((route=="open"||route=="review127")&&result==ChangedPlayer177)status=409;
#endif
                Json(ssl, result == null ? 400 : status, result ?? "{}");
                return;
            }

            lock (gate)
            {
                if (closed)
                    return;
                if (DateTime.UtcNow >= window)
                {
                    window = DateTime.UtcNow.AddSeconds(5);
                    attempts = 0;
                }

                if (++attempts > 100)
                    status = 429;
                else if (path == "/pair")
                {
                    if (ticket == null || ticket != value || valid <= DateTime.UtcNow)
                        status = 403;
                    else
                    {
                        ticket = null;
                        issued = HubIdentity.Token();
                        string key = HubIdentity.Hash(issued);
                        string ua = Get(h, "User-Agent");
                        string label = ua.Contains("Android") ? "Android" : ua.Contains("iPhone") ? "iPhone" : ua.Contains("iPad") ? "iPad" : "Navegador";
                        pending = new Phone
                        {
                            Id = key,
                            Name = label + " · " + key.Substring(0, 6),
                            End = valid.Ticks
                        };
                        result = "{\"pending\":\"" + key.Substring(0, 6) + "\"}";
                    }
                }
                else
                {
                    var phone = devices.Find(p => p.Id == hash && p.End > DateTime.UtcNow.Ticks);
                    if (phone == null)
                    {
                        if (path == "/state" && Pending != null && Pending.Id == hash)
                            result = "{\"pending\":\"" + hash.Substring(0, 6) + "\"}";
                        else
                            status = 401;
                    }
                    else if (path == "/linked")
                    {
                        // Only an authorised browser that actually read the active QR can confirm it.
                        if (ticket == null || ticket != value || valid <= DateTime.UtcNow)
                            status = 403;
                        else
                        {
                            Cancel();
                            confirmed120 = true;
                        }
                    }
                    else if (path == "/logout")
                    {
                        devices.Remove(phone);
                        Save();
                        issued = "";
                    }
                    else if (path == "/state")
                        result = dispatch("state", "").TrimEnd('}') + RevisionFields66(phone.Access,phone.Rgb) + ((phone.Access&4)!=0?",\"mic60\":"+Luz.Mic60+",\"sound60\":"+Luz.Sound60:"") + ",\"deckScope\":\"" + Scope60(hash) + "\",\"revision\":" + (phone.Grid == null ? 0 : phone.Grid.revision) + ",\"access\":" + phone.Access + ",\"rgb\":" + (phone.Rgb ? "true" : "false") + ",\"media\":" + (phone.Media ? "true" : "false") + "}";
                    else if ((path == "/media" && phone.Media) || (phone.Rgb && new[]
                    {
                        "/power",
                        "/color",
                        "/effect",
                        "/brightness",
                        "/mode"
                    }.Contains(path)))
                    {
                        if (value.Length > 10 || dispatch(path.Substring(1), value) != "ok")
                            status = 400;
                    }
                    else
                        status = 403;
                }
            }

            Json(ssl, status, result, issued);
        }
    }

    public void Dispose()
    {
        closed = true;
        if (listener != null)
            listener.Stop();
        Cancel();
        cert.Dispose();
    }
}
