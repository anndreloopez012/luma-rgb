using System;
using System.IO;
using System.Text;
using System.Net.Sockets;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Threading;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using Microsoft.Win32;
using System.Linq;

partial class Motor : IDisposable
{
    public TcpClient c = new TcpClient();
    BinaryReader r;
    BinaryWriter w;
    public int total;
    public bool offline;
    public int[] ids = Enumerable.Repeat(-1,7).ToArray(), leds = new int[7];
    public void Dispose()
    {
        c.Close();
    }

    void Connect66(int port)
    {
        c.ReceiveTimeout = 3000;
        c.SendTimeout = 1500;
        c.NoDelay = true;
        var connection = c.BeginConnect(System.Net.IPAddress.Loopback, port, null, null);
        using (var wait = connection.AsyncWaitHandle)
        {
            if (!wait.WaitOne(550))
                throw new IOException("Tiempo de conexión agotado");
            c.EndConnect(connection);
        }
        r = new BinaryReader(c.GetStream());
        w = new BinaryWriter(c.GetStream());
    }

    public void Open(bool ram = false, int port = 16842, bool negotiate66 = false)
    {
        int endpoint=ram?16843:port;
        Connect66(endpoint);
        if(negotiate66||endpoint==16842||endpoint==16843||endpoint==6742){
            try{Negotiate66();}
            catch(Changed66){throw;}
            catch(IOException){
                // Very old SDK servers ignore a version request. Retry v0
                // only on a new connection, never downgrade a negotiated list.
                c.Close();c=new TcpClient();version66=0;
                Connect66(endpoint);
            }
        }
        int n=total=Count();
        if(ram&&n==0)throw new IOException("El servidor de RAM todavía no tiene dispositivos.");
        foreach(int id in addresses66)
        {
            int type60;
            using(var d=Info(id,out type60)){
                if(ram&&type60!=Memory60||!ram&&type60==Memory60&&Luz.SeparateRam51)continue;
                string name=Str(d);
                if(version66>=1)Str(d);
                Str(d);Str(d);
                string serial=Str(d),location=Str(d);
                int m=d.ReadUInt16(),activeMode51=d.ReadInt32();
                bool direct=false,activeDirect=false,manual=false;
                for(int k=0;k<m;k++){
                    string modeName;int flags,colorMode;
                    Mode66(d,out modeName,out flags,out colorMode);
                    if(modeName=="Direct")direct=true;
                    if(k==activeMode51){
                        activeDirect=modeName=="Direct";
                        manual=ManualMap62(modeName,flags,colorMode);
                    }
                }
                int z=d.ReadUInt16();
                for(int k=0;k<z;k++)Zone66(d);
                int l=d.ReadUInt16();
                bool valid=l>0&&l<=512&&!string.IsNullOrWhiteSpace(name);
                string key=AccessoryKey66(endpoint,name,type60,l,serial,location);
                var accessory=new Accessory{
                    Id=id,Name=name,Count=l,Key=key,Direct=direct&&valid,AlreadyDirect=activeDirect,
                    Manual=manual&&!direct&&valid,Port=endpoint,Type60=type60,Location60=location,Mode62=activeMode51
                };
                Devices.Add(accessory);
                if(!accessory.Direct&&!accessory.Manual)continue;
                accessory.Labels=new string[l];
                for(int k=0;k<l;k++){
                    string label=Str(d);
                    accessory.Labels[k]=string.IsNullOrWhiteSpace(label)?"LED "+(k+1):label;
                    if(version66<6)Skip66(d,4);
                }
                if(d.ReadUInt16()!=l){accessory.Manual=accessory.Direct=false;continue;}
                if(accessory.Manual){
                    accessory.Initial=new int[l];
                    for(int k=0;k<l;k++){
                        int packed=d.ReadInt32();
                        accessory.Initial[k]=((packed&255)<<16)|(packed&65280)|((packed>>16)&255);
                    }
                }else Skip66(d,4*l);
                if(version66>=5){
                    int names=d.ReadUInt16();
                    for(int i=0;i<names;i++)Skip66(d,d.ReadUInt16());
                    int flags=d.ReadInt32();
                    // Never take over a hidden, remote or virtual controller.
                    if((flags&14)!=0)accessory.Direct=accessory.Manual=false;
                }
            }
        }
        Disambiguate66();
    }

    static string Str(BinaryReader b)
    {
        int length=b.ReadUInt16();
        var bytes=b.ReadBytes(length);
        if(bytes.Length!=length)throw new EndOfStreamException();
        return Encoding.UTF8.GetString(bytes).TrimEnd('\0');
    }

    public int Count()
    {
        using(var response=Packet(0,0,null))return ReadAddresses66(response);
    }

    public BinaryReader Info(int id,out int type60)
    {
        var b=Packet(id,1,version66>0?BitConverter.GetBytes(version66):null,true);
        b.ReadInt32();
        type60=b.ReadInt32();
        return b;
    }

    BinaryReader Packet(int id, int op, byte[] data, bool response=false)
    {
        if(data!=null&&!response)Drain66();
        w.Write(0x4247524f);
        w.Write(id);
        w.Write(op);
        w.Write(data == null ? 0 : data.Length);
        if (data != null)
        {
            w.Write(data);
            if(!response)return null;
        }

        return Receive66(id,op);
    }

    byte[][] history = new byte[7][];
    public void Set(int i, params Color[] pixels)
    {
        if (ids[i] < 0 || pixels.Length == 0)
            return;
        byte[] data = PacketColors(leds[i], pixels);
        if (history[i] == null && !Slots60[i].AlreadyDirect)
            Packet(ids[i], 1100, new byte[0]);
        else if (history[i]!=null && history[i].SequenceEqual(data))
            return;
        Packet(ids[i], 1050, data);
        history[i] = data;
    }
}

partial class Luz : Form
{
    [DllImport("user32.dll")]
    static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    static extern int GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32.dll")]
    static extern bool GetWindowRect(IntPtr h, out Rectangle r);
    [DllImport("user32.dll")]
    static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")]
    static extern int ReleaseDC(IntPtr h, IntPtr d);
    [DllImport("gdi32.dll")]
    static extern bool StretchBlt(IntPtr dst, int x, int y, int w, int h, IntPtr src, int x1, int y1, int w1, int h1, int mode);
    [DllImport("gdi32.dll")]
    static extern int SetStretchBltMode(IntPtr h, int mode);
    static string root = AppDomain.CurrentDomain.BaseDirectory;
    static Color C(int rgb)
    {
        return Color.FromArgb(rgb >> 16 & 255, rgb >> 8 & 255, rgb & 255);
    }

    static Color Scale(Color c, int b)
    {
        return Color.FromArgb(c.R * b / 100, c.G * b / 100, c.B * b / 100);
    }

    static Color Mix(Color a, Color b)
    {
        return Color.FromArgb((a.R * 3 + b.R * 2) / 5, (a.G * 3 + b.G * 2) / 5, (a.B * 3 + b.B * 2) / 5);
    }

    static volatile string[] zones = ZoneNames60();
    static int[] group =
    {
        0,
        1,
        1,
        1,
        1,
        1,
        2,
        2,
        3,
        3,
        3,
        3
    };
    static string[] maps =
    {
        "Toda la pantalla",
        "Izquierda",
        "Centro",
        "Derecha",
        "Arriba",
        "Abajo",
        "Mantener fijo",
        "Apagar"
    };
    static int[] defaults =
    {
        5,
        1,
        4,
        3,
        2,
        2,
        1,
        3,
        1,
        2,
        2,
        3
    };
    int[] map = (int[])defaults.Clone(), tint = Enumerable.Repeat(-1, 12).ToArray(), gain = Enumerable.Repeat(100, 12).ToArray();
    volatile int identify = -1;
    volatile bool spatial = true;
    volatile string[] more = new string[0];
    Color Shade(int z, Color[] frame)
    {
        var scene = active;
        int g = (scene == null ? custom : scene.Group)[group[z]], m = (scene == null ? map : scene.Map)[z];
        if (identify >= 0)
            return identify == z ? Color.White : Color.Black;
        if (!enabled || m == 7 || g == -2)
            return Color.Black;
        int tintValue = (scene == null ? tint : scene.Tint)[z];
        Color col = C(g >= 0 ? g : tintValue >= 0 ? tintValue : scene == null ? normal : scene.Hue);
        if (m < 6 && g < 0)
        {
            if (frame != null && (tintValue < 0 || !Object.ReferenceEquals(frame, orbitFrame120)))
                col = frame[(scene == null ? spatial : scene.Spatial) ? m : 0];
            else if (runningEffect > 0)
                col = Motion(runningEffect, col, rhythm.Elapsed.TotalSeconds * (scene == null ? speed : scene.Speed) / 100.0, z / 12.0, power);
        }

        if(m<6 && g<0)col=SmartShade(z,col);
        if(night145&&m<6&&g<0&&tintValue<0)col=C(0xffaf74);
        return Scale(Scale(col, (scene == null ? gain : scene.Gain)[z]), NightCap145(scene == null ? brightness : scene.Level));
    }

    volatile Color[] preview;
    void Push(Motor m, Color[] frame)
    {
        preview = frame;
        for (int i = 0; i < 3; i++)
        {
            Color[] pixels = new Color[m.leds[i]];
            bool special=m.Special60(i);
            for (int k = 0; k < pixels.Length; k++)
                pixels[k] = Shade(Motor.Zone60(i,k,pixels.Length,special), frame);
            m.Set(i, pixels);
        }

        // RAM may keep streaming through its own endpoint while the bundled
        // GPU/USB server is still enumerating or temporarily unavailable.
        if (SeparateRam51) Memory(frame,!m.offline);
        else for(int i=3;i<7;i++)if(m.leds[i]>0)m.Set(i,Shade(i+5,frame));
        Extras(m, frame);
    }

    static Rectangle[] parts =
    {
        new Rectangle(0, 0, 48, 27),
        new Rectangle(0, 0, 18, 27),
        new Rectangle(13, 5, 22, 17),
        new Rectangle(30, 0, 18, 27),
        new Rectangle(0, 0, 48, 11),
        new Rectangle(0, 16, 48, 11)
    };
    [DllImport("user32.dll")]
    static extern bool GetClientRect(IntPtr h, out Rectangle r);
    [DllImport("user32.dll")]
    static extern bool ClientToScreen(IntPtr h, ref Point pt);
    static Rectangle ClientArea(IntPtr h, Rectangle monitor)
    {
        Rectangle r;
        Point p = Point.Empty;
        if (!GetClientRect(h, out r) || !ClientToScreen(h, ref p))
            return monitor;
        r.Location = p;
        r.Intersect(monitor);
        return r.Width > 100 && r.Height > 80 ? r : monitor;
    }

    static Bitmap sample = new Bitmap(48, 27, PixelFormat.Format32bppRgb);
    public static Color[] ScreenColor(Rectangle s)
    {
        using (var g = Graphics.FromImage(sample))
        {
            var src = GetDC(IntPtr.Zero);
            var dst = g.GetHdc();
            try
            {
                SetStretchBltMode(dst, 3);
                if (!StretchBlt(dst, 0, 0, 48, 27, src, s.X, s.Y, s.Width, s.Height, 0x00CC0020))
                    throw new IOException();
            }
            finally
            {
                g.ReleaseHdc(dst);
                ReleaseDC(IntPtr.Zero, src);
            }
        }

        return Analyze(sample);
    }

    public static Color[] Analyze(Bitmap bitmap)
    {
        return parts.Select(part => Extract(bitmap, part)).ToArray();
    }

    public static Color Extract(Bitmap b, Rectangle part)
    {
        double[] weight = new double[13], red = new double[13], green = new double[13], blue = new double[13];
        int best = 0;
        for (int y = part.Y; y < part.Bottom; y++)
            for (int x = part.X; x < part.Right; x++)
            {
                Color c = b.GetPixel(x, y);
                int hi = Math.Max(c.R, Math.Max(c.G, c.B)), lo = Math.Min(c.R, Math.Min(c.G, c.B));
                if (hi < 18)
                    continue;
                int n = hi - lo < 20 ? 12 : ((int)(c.GetHue() + 15) / 30) % 12;
                double w = (hi - lo + 12) * (n == 12 ? .24 : 1);
                weight[n] += w;
                red[n] += c.R * w;
                green[n] += c.G * w;
                blue[n] += c.B * w;
                if (weight[n] > weight[best])
                    best = n;
            }

        double sum = weight[best];
        if (sum == 0)
            return Color.Black;
        double f = Math.Min(1.6, 255 * sum / Math.Max(red[best], Math.Max(green[best], blue[best]))) / sum;
        return Color.FromArgb((int)Math.Round(red[best] * f), (int)Math.Round(green[best] * f), (int)Math.Round(blue[best] * f));
    }

    // Libraries may live on any drive, including after moving a game.
    static readonly string[] gameFolders66 =
    {
        @"\steamapps\common\", @"\XboxGames\", @"\Epic Games\", @"\GOG Games\"
    };
    public static bool Game(string name, string path, bool full)
    {
        string n = name.ToLowerInvariant();
        if (n == "xboxpcapp" || n == "gamingapp")
            return full;
        if (new[]
        {
            "eden",
            "shadps4",
            "pcsx2",
            "gw2-64",
            "ryujinx",
            "yuzu",
            "cemu",
            "dolphin",
            "pcsx2-qt",
            "retroarch",
            "rpcs3",
            "ppssppwindows64",
            "minecraft.windows",
            "valorant-win64-shipping",
            "league of legends",
            "fortniteclient-win64-shipping"
        }.Contains(n))
            return true;
        if (new[]
        {
            "launcher",
            "setup",
            "helper",
            "crash",
            "wallpaper",
            "overlay",
            "webview",
            "installer",
            "updater",
            "redist",
            "unins",
            "anticheat"
        }.Any(n.Contains))
            return false;
        if(n.EndsWith("-win64-shipping",StringComparison.Ordinal))return true;
        if(string.IsNullOrEmpty(path))return false;
        string file=path.Replace('/','\\');
        if(file.IndexOf(@"\Epic Games\Launcher\",StringComparison.OrdinalIgnoreCase)>=0)return false;
        return gameFolders66.Any(x=>file.IndexOf(x,StringComparison.OrdinalIgnoreCase)>=0)||
            file.Length>3&&file[1]==':'&&(
                file.IndexOf(@"\Epic\",StringComparison.OrdinalIgnoreCase)==2||
                file.IndexOf(@"\GOG\",StringComparison.OrdinalIgnoreCase)==2||
                file.IndexOf(@"\XBOX\",StringComparison.OrdinalIgnoreCase)==2);
    }

    bool Playing(IntPtr h, Rectangle s)
    {
        // The gamepad profile reader runs on the UI thread. Publish only
        // the completed lookup, never a temporary empty path during polling.
        string path = "";
        int pid;
        GetWindowThreadProcessId(h, out pid);
        Rectangle r;
        bool full = GetWindowRect(h, out r) && r.X <= s.Left + 2 && r.Y <= s.Top + 2 && r.Width >= s.Right - 2 && r.Height >= s.Bottom - 2;
        try
        {
            using (var p = Process.GetProcessById(pid))
            {
                string n = p.ProcessName;
                try
                {
                    path = p.MainModule.FileName ?? "";
                }
                catch
                {
                    return Game(n, "", full);
                }

                return profiles.ContainsKey(path) || more.Contains(path, StringComparer.OrdinalIgnoreCase) || Game(n, path, full);
            }
        }
        catch
        {
            return false;
        }
        finally { currentPath=path; }
    }

    internal static readonly bool SeparateRam51 = File.Exists(root + @"Memoria\OpenRGB.json") && File.Exists(root + @"Motor\OpenRGB.exe");
    static readonly bool Bundled51 = Directory.Exists(root + "Rgb51");
    static volatile bool repairRgb120;
    static readonly string Engine51 = root + (Bundled51 ? "Rgb51" : "Motor");
    static bool Portable { get { return File.Exists(Engine51 + @"\OpenRGB.exe"); } }
    static Motor Connect()
    {
        var m = new Motor();
        try
        {
            if (!Portable) { m.offline = true; return m; }
            m.OpenStable66();
            return m;
        }
        catch(Motor.Changed66)
        {
            m.Dispose();
            throw;
        }
        catch
        {
            m.Dispose();
            return new Motor { offline = true };
        }
    }

    static Process StartMotor()
    {
        if (Bundled51 && !EngineManifest120.Check(Engine51))
        {
            repairRgb120 = true;
            return null;
        }
        repairRgb120 = false;
        string config=Path.Combine(root,Bundled51?"Config51":"Config");
        Directory.CreateDirectory(config);
        lock(HubServer.SocketGate150)
            return Process.Start(new ProcessStartInfo(Path.Combine(Engine51,"OpenRGB.exe"), "--server --server-host 127.0.0.1 --server-port 16842 --noautoconnect --config \"" + config + "\"") { UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden, WorkingDirectory = Engine51 });
    }

    volatile bool stop, enabled = true, playing;
    volatile int mode = 2, brightness = 70, normal = 0x6755ff, live = 0x6755ff;
    int[] custom =
    {
        -1,
        -1,
        -1,
        -1
    };
    volatile int[] counts = new int[3];
    volatile string status = "Conectando con las luces…";
    AutoResetEvent wake = new AutoResetEvent(false);
    Motor ram;
    volatile int ramLeds;
    long retryRam;
    volatile bool requested;
    void Memory(Color[] frame,bool primaryConnected)
    {
        if (!SeparateRam51) return;
        if (requested)
        {
            retryRam = 0;
            requested = false;
        }

        if (ram == null && DateTime.UtcNow.Ticks < retryRam)
            return;
        try
        {
            if (ram == null)
            {
                retryRam = DateTime.UtcNow.AddSeconds(8).Ticks;
                if(primaryConnected && Process.GetProcessesByName("OpenRGB").Length < 2)
                    return;
                ram = new Motor();
                ram.OpenStable66(true);
                ram.Configure60(true,true,new string[0]);
                Profiles60(ram,true);
                if (ramLeds == 0)
                    throw new IOException("El servidor de RAM aún no tiene zonas disponibles.");
            }

            ram.Drain66();
            if (DateTime.UtcNow.Ticks >= retryRam)
            {
                ram.Count();
                retryRam = DateTime.UtcNow.AddSeconds(8).Ticks;
            }

            for (int k = 0; k < 4; k++)
                ram.Set(k+3, Shade(k + 8, frame));
        }
        catch(Exception e)
        {
            if (ram != null)
                ram.Dispose();
            ram = null;
            Profiles60(null,true);
            retryRam = DateTime.UtcNow.AddMilliseconds(e is Motor.Changed66?200:6000).Ticks;
        }
    }

    void RequestRam()
    {
        try
        {
            if (!SeparateRam51)
            {
                MessageBox.Show("Consulta Periféricos para vincular las memorias detectadas en modo Direct. Algunos módulos requieren un controlador de acceso al bus compatible.", "Luma");
                return;
            }
            Process.Start(new ProcessStartInfo(root + @"Motor\OpenRGB.exe", "--server --server-host 127.0.0.1 --server-port 16843 --noautoconnect --config \"" + root + "Memoria\"") { UseShellExecute = true, Verb = "runas", WindowStyle = ProcessWindowStyle.Hidden, WorkingDirectory = root + "Motor" });
            requested = true;
        }
        catch
        {
            MessageBox.Show("La RAM queda sin cambios. Las demás luces siguen disponibles.");
        }
    }

    void Worker()
    {
        Process own = null;
        try
        {
            while (!stop)
            {
                try
                {
                    bool starting66=false;
                    if (edition110.Has("lighting") && Portable && !Process.GetProcessesByName("OpenRGB").Any(p =>
                    {
                        try
                        {
                            return p.MainModule.FileName.Equals(Path.Combine(Engine51,"OpenRGB.exe"), StringComparison.OrdinalIgnoreCase);
                        }
                        catch
                        {
                            return false;
                        }
                    }))
                    {
                        try { own = StartMotor(); nextAccessories51=rhythm.ElapsedMilliseconds+1500; } catch { own = null; }
                        starting66=own!=null;
                    }

                    using (var m = edition110.Has("lighting") ? ConnectAtStartup66(starting66) : new Motor{offline=true})
                    {
                        MigrateKeyboard66(m);
                        m.Configure60(false,SeparateRam51,linked);
                        Profiles60(m,false);
                        counts = m.leds.Take(3).ToArray();
                        nextScan = 0;
                        var watch = Stopwatch.StartNew();
                        long next = 0, check = 8000;
                        Rectangle area = Screen.PrimaryScreen.Bounds;
                        Color[] frame = null;
                        IntPtr seen = IntPtr.Zero;
                        int lastMode = -1;
                        bool lastEnabled = false;
                        while (!stop)
                        {
                            if(edition110.Has("lighting")&&Reconnect66(m))break;
                            if (watch.ElapsedMilliseconds >= check)
                            {
                                if (edition110.Has("lighting") && m.offline && Portable && watch.ElapsedMilliseconds >= 8000) break;
                                if (!m.offline && m.Legacy66 && watch.ElapsedMilliseconds >= 16000) break;
                                if (!m.offline)m.Count();
                                check = watch.ElapsedMilliseconds + 8000;
                            }

                            var h = ProfileWindow154(GetForegroundWindow());
                            if (seen != h || watch.ElapsedMilliseconds >= next || lastMode != mode || lastEnabled != enabled)
                            {
                                if (seen != h)
                                    frame = null;
                                seen = h;
                                lastMode = mode;
                                lastEnabled = enabled;
                                area = Screen.FromHandle(h).Bounds;
                                bool inGame=Playing(h,area)||currentPath!=""&&String.Equals(foregroundExe115,currentPath,StringComparison.OrdinalIgnoreCase);
                                gameTitle=inGame?Path.GetFileNameWithoutExtension(currentPath)??"":"";
                                playing = mode == 2 && enabled && inGame;
                                if (playing||smartLight115!=null&&inGame)
                                    area = ClientArea(h, area);
                                next = watch.ElapsedMilliseconds + 900;
                            }

                            if(!edition110.Has("lighting")){status="Panel activo";wake.WaitOne(450);continue;}
                            var linkedScene=enabled?smartLight115:null;
                            if(linkedScene!=null&&linkedScene.Effect<0&&String.IsNullOrEmpty(gameTitle))linkedScene=null;
                            Scene scene = linkedScene??Scene.Match(profiles, currentPath, enabled && mode == 2 && playing);
                            active = scene;
                            bool sync = !night145 && enabled && (linkedScene!=null ? linkedScene.Effect<0 : mode == 1 || mode == 2 && playing && (scene == null || scene.Effect < 0));
                            runningEffect = night145 || !enabled || sync ? 0 : scene != null ? scene.Effect : mode == 1 ? 0 : effect;
                            if (runningEffect == 5)
                                power = (float)audio.Read();
                            else if (audio.Connected)
                                audio.Dispose();
                            if (!sync && backend != "En reposo")
                            {
                                feed.Dispose();
                                backend = feed.Backend;
                            }

                            status = !enabled ? "Luces apagadas" : night145 ? "Modo noche" : runningEffect == 5 && !audio.Connected ? "Sin salida de audio" : scene != null ? "Perfil · " + Path.GetFileNameWithoutExtension(currentPath) : sync ? "Pantalla · " + backend : runningEffect > 0 ? effectNames[runningEffect] : mode == 2 ? "Esperando un juego" : "Color fijo";
                            if (m.offline && !found.Any(d => d.Direct && linked.Contains(d.Key)))
                                status = external && extra != null ? "Vincula luces en Hardware" : "RGB opcional · Hardware";
                            if (m.offline && Bundled51 && (!Portable || repairRgb120))
                                status = "Repara RGB en el instalador";
                            if (status.Length > 30)
                                status = status.Substring(0, 27) + "…";
                            if (sync && identify < 0)
                            {
                                try
                                {
                                    Color[] goal = feed.Read(area, gpu);
                                    backend = feed.Backend;
                                    if (frame == null)
                                        frame = goal;
                                    else
                                        for (int i = 0; i < 6; i++)
                                            frame[i] = Mix(frame[i], goal[i]);
                                }
                                catch
                                {
                                    frame = null;
                                    status = "Captura no disponible";
                                }
                            }
                            else
                                frame = null;
                            bool orbit120 = false;
                            if(!night145 && !sync && frame == null){
                                frame = OrbitFrame120(h);
                                orbit120 = frame != null;
                                if(orbit120 && !m.offline)status = "Ambiente · Luma Deck";
                            }
                            live = frame == null ? normal : frame[0].ToArgb() & 0xffffff;
                            if(!rescan)Push(m, frame);
                            wake.WaitOne(sync ? 80 : orbit120 ? 120 : runningEffect > 0 || smart=="music" ? 65 : 430);
                        }

                        active = null;
                        runningEffect = 0;
                        identify = -1;
                        if(stop&&!rescan&&edition110.Has("lighting")){m.Drain66();Push(m, null);}
                    }
                }
                catch(Motor.Changed66)
                {
                    // The list changed while a frame or query was in flight.
                    // Discard all addresses before another frame can be sent.
                    DropExtra66();
                    found=new Motor.Accessory[0];
                    wake.WaitOne(140);
                }
                catch (Exception ex)
                {
                    feed.Dispose();
                    backend = feed.Backend;
                    audio.Dispose();
                    counts = new int[3];
                    found = new Motor.Accessory[0];
                    status = "Reconectando con OpenRGB…";
                    try
                    {
                        File.WriteAllText(root + "diagnostico.txt", ex.Message);
                    }
                    catch
                    {
                    }

                    wake.WaitOne(3000);
                }
            }
        }
        finally
        {
            feed.Dispose();
            audio.Dispose();
            if (extra != null)
                extra.Dispose();
            if (ram != null)
                ram.Dispose();
            try
            {
                if (own != null && !own.HasExited)
                    own.Kill();
            }
            catch
            {
            }
        }
    }

    static int[] palette =
    {
        0x6755ff,
        0x237bff,
        0x00dcff,
        0x22efaa,
        0xaff34e,
        0xffb243,
        0xff593e,
        0xff489e,
        0xcc79ff,
        0xffffff
    };
    static string[] modes =
    {
        "Fijo",
        "Pantalla",
        "Solo en juegos"
    };
    static string[] groups =
    {
        "Gráfica",
        "Refrigeración",
        "Gabinete",
        "Memoria RAM"
    };
    readonly string[] model = new string[4];
    const string key = @"Software\LumaPC";
    NotifyIcon tray;
    Thread thread;
    bool quit;
    Color white = C(0xf4f6ff), muted = C(0xa9abbe), surface = C(0x222737), accent = C(0x7454ea);
    System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    static EventWaitHandle show;
    void AddGame()
    {
        using (var file = new System.Windows.Forms.OpenFileDialog
        {
            Title = "Añadir o quitar un juego de la detección automática",
            Filter = "Ejecutable de juego (*.exe)|*.exe"
        }

        )
        {
            if (file.ShowDialog(this) != DialogResult.OK)
                return;
            var games = new HashSet<string>(more, StringComparer.OrdinalIgnoreCase);
            bool add = games.Add(file.FileName);
            if (!add)
            {
                if (MessageBox.Show("¿Quitar este ejecutable de tu lista personalizada?", "Luma", MessageBoxButtons.YesNo) != DialogResult.Yes)
                    return;
                games.Remove(file.FileName);
            }

            more = games.ToArray();
            Save();
            if (add)
                MessageBox.Show("Juego añadido a la detección automática.", "Luma");
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (WindowState == FormWindowState.Minimized)
        {
            Hide();
        }
    }

    static readonly string wd = WidgetFolder57();
    static string WidgetFolder57(){
        var family="Luma.RGB.Widget_y2wv709yx9gvp";
        using(var settings=Registry.CurrentUser.OpenSubKey(key)){
            var package=settings==null?null:settings.GetValue("WidgetFamily57") as string;
            if(package!=null&&System.Text.RegularExpressions.Regex.IsMatch(package,@"\ALuma\.RGB\.Widget_[a-z0-9]{13}\z"))family=package;
        }
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Packages",family,"LocalState");
    }
    long used = DateTime.UtcNow.Ticks - TimeSpan.TicksPerSecond * 2;
    DateTime change;
    string published = "";
    void Publish()
    {
        try
        {
            string v = normal + " " + mode;
            if (v == published)
                return;
            File.WriteAllText(Path.Combine(wd, "state.txt"), v);
            published = v;
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    void Quick()
    {
        try
        {
            string file = Path.Combine(wd, "click.txt");
            DateTime stamp = File.GetLastWriteTimeUtc(file);
            if (stamp == change)
                return;
            if (stamp.Year < 2025 || new FileInfo(file).Length > 120)
            {
                change = stamp;
                return;
            }

            var p = File.ReadAllText(file).Split(' ');
            long at;
            int color, m;
            if (p.Length != 4 || !long.TryParse(p[0], out at) || !int.TryParse(p[1], out color) || !int.TryParse(p[2], out m))
                return;
            change = stamp;
            if (at <= used || at > DateTime.UtcNow.AddSeconds(3).Ticks || m < 0 || m > 2)
                return;
            used = at;
            if (p[3] == "C" && palette.Contains(color))
            {
                normal = color;
                m = 0;
            }
            else if (p[3] != "M")
                return;
            enabled = true;
            ClearSmart();
            mode = m;
            if (m == 0)
                effect = 0;
            published = "";
            Save();
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    void LoadValues()
    {
        using (var k = Registry.CurrentUser.CreateSubKey(key))
        {
            LoadStudio(k);
            hubAddress=k.GetValue("HubAddress","") as string ?? "";
            spatial = (int)k.GetValue("Spatial", 1) != 0;
            more = k.GetValue("Games") as string[] ?? new string[0];
            for (int i = 0; i < 12; i++)
            {
                map[i] = Math.Max(0, Math.Min(7, (int)k.GetValue("Map" + i, defaults[i])));
                gain[i] = Math.Max(0, Math.Min(100, (int)k.GetValue("Gain" + i, 100)));
                tint[i] = (int)k.GetValue("Tint" + i, -1);
            }

            mode = Math.Max(0, Math.Min(2, (int)k.GetValue("Mode", 2)));
            normal = (int)k.GetValue("Color", normal);
            enabled = (int)k.GetValue("Power", 1) != 0;
            brightness = Math.Min(100, Math.Max(1, (int)k.GetValue("Brightness", 70)));
            for (int i = 0; i < 4; i++)
                custom[i] = (int)k.GetValue("Group" + i, -1);
        }
    }

    void Save()
    {
        using (var k = Registry.CurrentUser.CreateSubKey(key))
        {
            SaveStudio(k);
            k.SetValue("Spatial", spatial ? 1 : 0);
            k.SetValue("Games", more, RegistryValueKind.MultiString);
            for (int i = 0; i < 12; i++)
            {
                k.SetValue("Map" + i, map[i]);
                k.SetValue("Gain" + i, gain[i]);
                k.SetValue("Tint" + i, tint[i]);
            }

            k.SetValue("Mode", mode);
            k.SetValue("Power", enabled ? 1 : 0);
            k.SetValue("Brightness", brightness);
            k.SetValue("Color", normal);
            for (int i = 0; i < 4; i++)
                k.SetValue("Group" + i, custom[i]);
        }

        Publish();
        wake.Set();
        Render();
    }

    void Choose(int index)
    {
        using (var dlg = new ColorDialog
        {
            FullOpen = true,
            Color = C(index < 0 || custom[index] < 0 ? normal : custom[index])
        }

        )
        {
            if (dlg.ShowDialog(this) != DialogResult.OK)
                return;
            int v = dlg.Color.ToArgb() & 0xffffff;
            if (index < 0)
                normal = v;
            else
                custom[index] = v;
            enabled = true;
            Save();
        }
    }

    sealed class DarkColors : ProfessionalColorTable
    {
        public override Color MenuItemSelected
        {
            get
            {
                return C(0x403567);
            }
        }

        public override Color MenuItemBorder
        {
            get
            {
                return C(0x554883);
            }
        }

        public override Color MenuBorder
        {
            get
            {
                return C(0x434356);
            }
        }

        public override Color ToolStripDropDownBackground
        {
            get
            {
                return C(0x1c1e29);
            }
        }

        public override Color SeparatorDark
        {
            get
            {
                return C(0x38394a);
            }
        }

        public override Color SeparatorLight
        {
            get
            {
                return C(0x38394a);
            }
        }
    }

    ContextMenuStrip DarkMenu()
    {
        var ctx = new ContextMenuStrip
        {
            ShowImageMargin = false,
            ForeColor = white,
            BackColor = card,
            Renderer = new ToolStripProfessionalRenderer(new DarkColors()),
            Font = new Font("Segoe UI", 10)
        };
        ctx.ItemAdded += (s, e) =>
        {
            e.Item.ForeColor = white;
            if (e.Item is ToolStripMenuItem)
                e.Item.Padding = new Padding(8, 6, 8, 6);
        };
        ctx.Opened += delegate { popup153 = ctx; };
        ctx.Closed += delegate { if (popup153 == ctx) popup153 = null; };
        return ctx;
    }

    void Options(int i)
    {
        if (!Require110("lighting"))return;
        if (i == 3 && ramLeds == 0)
        {
            if (System.IO.File.Exists(@"C:\Program Files\LumaRAM\OpenRGB.exe"))
            {
                try
                {
                    Process.Start(new ProcessStartInfo("schtasks.exe", "/Run /TN \"Luma RGB - RAM\"") { UseShellExecute = false, CreateNoWindow = true });
                    requested = true;
                }
                catch
                {
                    RequestRam();
                }
            }
            else
                RequestRam();
            return;
        }

        var menu = DarkMenu();
        menu.Items.Add("Personalizar por zona…", null, delegate
        {
            Edit(Array.IndexOf(group, i));
        });
        menu.Items.Add("Seguir el modo general", null, delegate
        {
            custom[i] = -1;
            Save();
        });
        menu.Items.Add("Elegir color independiente…", null, delegate
        {
            Choose(i);
        });
        menu.Items.Add("Apagar esta zona", null, delegate
        {
            custom[i] = -2;
            Save();
        });
        menu.Closed += delegate
        {
            BeginInvoke((Action)(() => menu.Dispose()));
        };
        menu.Show(this, new Point(878, 372 + i * 48), ToolStripDropDownDirection.AboveLeft);
    }

    void SetMode(int i)
    {
        ClearSmart();
        mode = i;
        if (i == 0)
            effect = 0;
        enabled = true;
        Save();
    }

    void OpenWindow153(){
        bool showHome=!Visible&&start129&&Front57==null;
        Reveal();
        if(showHome)HomeScreen129();
    }

    void Reveal()
    {
        if(stage155&&!Visible&&wide154==null){
            var fg=GetForegroundWindow();
            stageArea155=(fg==IntPtr.Zero?Screen.FromPoint(Cursor.Position):Screen.FromHandle(fg)).WorkingArea;
        }
        WindowState = FormWindowState.Normal;
        Align155(!Visible);
        Show();
        Activate();
        BringToFront();
    }

    public Luz()
    {
        Read129();
        LoadNight145();
        PadNavigation153();
        ReadLook62();
        LoadValues();
        Publish();
        ShowInTaskbar = false;
        Text = "Luma Hub 16.0";
        BackColor = C(KeyColor62(0x111522));
        DoubleBuffered = true;
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(920, 625);
        using (var border = Round(0, 0, 920, 625, 16))
            Region = new Region(border);
        InitStage155();
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        var ctx = DarkMenu();
        ctx.Items.Add("Menú de juego",null,delegate{Panel154(false);});
        ctx.Items.Add("Ajustes rápidos",null,delegate{Panel154(true);});
        ctx.Items.Add(new ToolStripSeparator());
        MenuTray115(ctx);
        ctx.Items.Add(new ToolStripSeparator());
        for (int j = 0; j < 3; j++)
        {
            int i = j;
            ctx.Items.Add(modes[i], null, delegate
            {
                SetMode(i);
            });
        }

        ctx.Items.Add("Encender / apagar", null, delegate
        {
            enabled = !enabled;
            Save();
        });
        StartCounter151(ctx);
        ctx.Items.Add("Salir de Luma", null, delegate
        {
            quit = true;
            Close();
        });
        tray = new NotifyIcon
        {
            Icon = Icon,
            Text = "Luma · Juegos y dispositivos",
            Visible = true,
            ContextMenuStrip = ctx
        };
        tray.MouseClick += (s, e) =>
        {
            if (e.Button == MouseButtons.Left)
                OpenWindow153();
        };
        timer.Interval = 350;
        timer.Tick += delegate
        {
            TickNight145();
            TickCounter151();
            StartupReport140();
            RulesTick115();
            if(edition110.Has("controllers"))PadTick61();
            NetworkTick();
            if (Visible && Front57==null) {Update42();if(setup80&&(DateTime.UtcNow-sampled80).TotalSeconds>=3)Render();}
            Quick();
            if (identify >= 0 && DateTime.Now >= until)
            {
                identify = -1;
                wake.Set();
            }

            ReadRoute116();
            if (show.WaitOne(0))
                OpenWindow153();
            if (Visible && Front57==null && desktopTab == 0 && (identify < 0 && (preview != null || runningEffect > 0) || status != lastStatus || counts.Sum() + ramLeds != lastCount || identify != lastIdentify))
            {
                Render();
            }

            lastIdentify = identify;
            lastCount = counts.Sum() + ramLeds;
            if (lastStatus != status)
            {
                lastStatus = status;
                tray.Text = "Luma · " + status;
            }
        };
        if(edition110.handheld||!edition110.Has("lighting")){desktopTab=4;modules110=true;}
        timer.Start();
        Render();
        thread = new Thread(Worker)
        {
            IsBackground = true
        };
        thread.Start();
    }

    static Color A(int a, Color c)
    {
        return Color.FromArgb(a, c);
    }

    static GraphicsPath Round(float x, float y, float w, float h, float r)
    {
        var p = new GraphicsPath();
        float d = Math.Min(2 * r, Math.Min(w, h));
        p.AddArc(x, y, d, d, 180, 90);
        p.AddArc(x + w - d, y, d, d, 270, 90);
        p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        p.AddArc(x, y + h - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    Graphics g;
    void Box(int x, int y, int w, int h, int r, Color c, Color edge = default(Color))
    {
        using (var p = Round(x, y, w, h, r))
        {
            using (var b = new SolidBrush(c))
                g.FillPath(b, p);
            if (edge.A > 0)
                using (var pen = new Pen(edge))
                    g.DrawPath(pen, p);
        }
    }

    void Dot(float x, float y, float r, Color c)
    {
        using (var b = new SolidBrush(c))
            g.FillEllipse(b, x - r, y - r, r * 2, r * 2);
    }

    void Ring(float x, float y, float r, Color c, float width)
    {
        using (var p = new Pen(c, width))
            g.DrawEllipse(p, x - r, y - r, r * 2, r * 2);
    }

    void Line(float x, float y, float a, float b, Color c, float w = 1)
    {
        using (var p = new Pen(c, w)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        }

        )
            g.DrawLine(p, x, y, a, b);
    }

    void Glow(float x, float y, float w, float h, Color c)
    {
        using (var p = new GraphicsPath())
        {
            p.AddEllipse(x - w / 2, y - h / 2, w, h);
            using (var b = new PathGradientBrush(p)
            {
                CenterColor = c,
                SurroundColors = new[]
                {
                    A(0, c)
                }
            }

            )
                g.FillPath(b, p);
        }
    }

    void Txt(string t, int x, int y, int size, Color c, bool bold = false, int center = 0, string family = "Segoe UI")
    {
        using (var f = new Font(bold && family == "Segoe UI" ? "Segoe UI Semibold" : family, size, FontStyle.Regular, GraphicsUnit.Pixel))
        using (var b = new SolidBrush(c))
        using (var fmt = new StringFormat(StringFormat.GenericTypographic)
        {
            Alignment = center > 0 ? StringAlignment.Center : StringAlignment.Near,
            LineAlignment = StringAlignment.Center,
            FormatFlags = StringFormatFlags.NoWrap
        }

        )
            g.DrawString(t, f, b, x + center / 2, y, fmt);
    }

    void Ico(int code, int x, int y, int size, Color c)
    {
        Txt(((char)code).ToString(), x - 13, y, size, c, false, 26, "Segoe MDL2 Assets");
    }

    void Fan(int x, int y, int r, Color color)
    {
        var save = g.Save();
        g.TranslateTransform(x, y);
        g.ScaleTransform(r / 32f, r / 32f);
        Box(-34, -34, 68, 68, 9, C(0x121521), C(0x37394a));
        Dot(0, 0, 31, C(0x080913));
        Glow(0, 0, 93, 93, A(126, color));
        for (int i = 0; i < 9; i++)
        {
            using (var p = new GraphicsPath())
            {
                p.AddBezier(1, 5, 10, 7, 30, 4, 25, -10);
                p.AddBezier(25, -10, 15, -7, 9, -6, 1, 5);
                using (var brush = new LinearGradientBrush(new Point(4, 2), new Point(25, -8), A(195, color), C(0x262735)))
                    g.FillPath(brush, p);
            }

            g.RotateTransform(40);
        }

        Ring(0, 0, 28, A(85, color), 8);
        Ring(0, 0, 28, color, 3);
        Ring(0, 0, 29, A(120, white), 1);
        Dot(0, 0, 8, C(0x151522));
        Ring(0, 0, 8, A(175, color), 1.5f);
        g.Restore(save);
    }

    void Tower(Color[] c)
    {
        Color edge = C(0x4a4d68), dark = C(0x0b0c15);
        var save = g.Save();
        g.TranslateTransform(75, 175);
        Glow(117, 220, 338, 64, A(105, c[6]));
        Glow(115, 90, 385, 345, A(65, c[4]));
        using (var m = new Matrix(1, .18f, -.88f, .48f, 0, 0))
        {
            g.MultiplyTransform(m);
            Box(0, -84, 177, 84, 4, C(0x252738), edge);
            for (int i = 0; i < 16; i++)
                Line(11, -74 + i * 4, 163, -74 + i * 4, C(0x11111a), 2);
            g.Restore(save);
        }

        save = g.Save();
        g.TranslateTransform(75, 175);
        using (var m = new Matrix(1, .18f, 0, 1, 0, 0))
        {
            g.MultiplyTransform(m);
            Box(5, 191, 20, 14, 2, dark);
            Box(153, 191, 20, 14, 2, dark);
            Box(0, 0, 177, 198, 4, C(0x191b29), edge);
            Box(6, 7, 165, 182, 2, dark, C(0x343650));
            Box(12, 23, 143, 120, 4, C(0x171925));
            for (int i = 0; i < 12; i++)
                Line(55, 37 + i * 5, 133, 37 + i * 5, C(0x292b3a));
            Fan(34, 55, 21, c[6]);
            for (int i = 0; i < 3; i++)
            {
                Box(16 + i * 49, 10, 46, 9, 3, C(0x303448));
                Line(18 + i * 49, 16, 59 + i * 49, 16, c[i + 1], 3);
            }

            for (int i = 0; i < 4; i++)
            {
                int x = 111 + i * 8;
                Box(x - 2, 36, 6, 53, 2, C(0x373852));
                Glow(x, 61, 25, 84, A(99, c[i + 8]));
                Line(x, 40, x, 85, c[i + 8], 3);
            }

            for (int i = 0; i < 2; i++)
            {
                using (var p = new Pen(C(0x464962), 5))
                    g.DrawBezier(p, 81, 60 + i * 7, 129, 132, 162 + i * 7, 84, 154 + i * 7, 20);
                using (var p = new Pen(C(0x181923), 3))
                    g.DrawBezier(p, 81, 60 + i * 7, 129, 132, 162 + i * 7, 84, 154 + i * 7, 20);
            }

            Glow(80, 62, 80, 82, A(112, c[4]));
            Dot(80, 62, 22, dark);
            Ring(80, 62, 19, c[4], 3);
            Ring(80, 62, 15, A(125, c[4]), 1);
            Txt("AIO", 62, 62, 9, c[5], true, 36);
            Box(10, 104, 148, 32, 3, C(0x303246), edge);
            Box(14, 109, 139, 21, 2, C(0x151725));
            for (int i = 0; i < 7; i++)
                Line(21 + 4 * i, 113, 18 + 4 * i, 126, edge);
            Txt("GPU", 58, 119, 9, white, true);
            Line(126, 116, 146, 116, c[0], 3);
            Glow(95, 134, 168, 33, A(127, c[0]));
            Line(20, 133, 143, 133, c[0], 3);
            Box(8, 151, 160, 36, 2, C(0x242637));
            for (int i = 0; i < 11; i++)
                Line(17 + i * 4, 161, 17 + i * 4, 178, dark, 2);
            Line(75, 181, 161, 181, c[7], 2);
            for (int i = 0; i < 4; i++)
                Dot(i % 2 == 0 ? 5 : 171, i < 2 ? 5 : 192, 1.6f, edge);
            g.Restore(save);
        }

        save = g.Save();
        g.TranslateTransform(252, 207);
        using (var m = new Matrix(.88f, -.48f, 0, 1, 0, 0))
        {
            g.MultiplyTransform(m);
            Box(0, -1, 84, 199, 3, C(0x171a28), edge);
            Box(6, 6, 72, 184, 3, dark);
            for (int i = 0; i < 3; i++)
                Fan(42, 38 + 60 * i, 28, c[1 + i]);
            Line(80, 12, 80, 183, A(166, c[7]), 2);
            g.Restore(save);
        }
    }

    Color bg = C(0x101117), card = C(0x1c1e29), stroke = C(0x2e3041), lav = C(0xb7a9ff), mint = C(0x60e6ba);
    int zone = -1, focus = -1, dragY = -1;
    Point mouse = new Point(-1, -1);
    bool keys;
    List<Tuple<Rectangle, Action>> hits = new List<Tuple<Rectangle, Action>>();
    DateTime until;
    int lastCount, lastIdentify;
    string lastStatus;
    bool Hit(int x, int y, int w, int h, Action action)
    {
        var rect = new Rectangle(x, y, w, h);
        hits.Add(Tuple.Create(rect, action));
        return rect.Contains(mouse) || keys && focus == hits.Count - 1;
    }

    void Chip(string text, int x, int y, int w, Action act, bool sel = false, int icon = 0, int height = 36)
    {
        bool hot = Hit(x, y, w, height, act);
        Box(x, y, w, height, 10, sel ? (hot ? C(0x825ef4) : accent) : hot ? C(0x323548) : card, sel ? C(0x9379fc) : hot ? lav : stroke);
        if(sel){
            using(var path56=Round(x+1,y+1,w-2,height-2,9))
            using(var shine56=new LinearGradientBrush(new Rectangle(x,y,w,height),A(33,white),A(56,C(0x261481)),27f))g.FillPath(shine56,path56);
        }
        if (icon != 0)
            Ico(icon, x + 21, y + height / 2, 16, sel ? white : lav);
        Txt(text, x + (icon != 0 ? 21 : 0), y + height / 2, 14, sel || hot ? white : C(0xd1d2e2), true, w - (icon != 0 ? 21 : 0));
    }

    void Switch(int x, int y, bool on, Action act)
    {
        bool hot = Hit(x - 6, y - 5, 55, 34, act);
        Box(x, y, 44, 24, 12, on ? accent : stroke, hot ? lav : Color.Transparent);
        Dot(x + (on ? 32 : 12), y + 12, 8.5f, white);
    }

    void Edit(int i)
    {
        EndSearch42();
        desktopTab = 0;
        if(i>=0&&i<12&&!Present52(i)){
            int step=(zone+11)%12==i?-1:1;
            for(int n=0;n<12&&!Present52(i);n++)i=(i+step+12)%12;
        }
        zone = i;
        focus = -1;
        identify = -1;
        wake.Set();
        Render();
    }

    void Render()
    {
        if (Visible)
            Invalidate();
    }

    void Change()
    {
        custom[group[zone]] = -1;
        enabled = true;
        Save();
    }

    void SetHue(int v)
    {
        if (zone < 0)
        {
            normal = v;
            if (mode == 0)
                effect = 0;
            enabled = true;
            Save();
        }
        else
        {
            tint[zone] = v;
            if (map[zone] == 7)
                map[zone] = defaults[zone];
            Change();
        }
    }

    void ColorRow(int y)
    {
        int current = zone < 0 || tint[zone] < 0 ? normal : tint[zone];
        for (int j = 0; j < palette.Length; j++)
        {
            int v = palette[j], x = 422 + 37 * j;
            bool hot = Hit(x - 17, y - 18, 34, 36, () => SetHue(v));
            if (current == v || hot)
                Ring(x, y, 16, hot ? white : C(v), 1.6f);
            Dot(x, y, 12, C(v));
            if (current == v)
                Ico(0xe73e, x, y, 12, j < 2 || j == 8 ? white : bg);
        }

        Chip("#" + current.ToString("X6"), 783, y - 17, 109, () =>
        {
            using (var d = new ColorDialog
            {
                FullOpen = true,
                Color = C(current)
            }

            )
                if (d.ShowDialog(this) == DialogResult.OK)
                    SetHue(d.Color.ToArgb() & 0xffffff);
        }, false, 0xe790, 34);
    }

    void Adjust(int x)
    {
        int n = Math.Max(0, Math.Min(100, (int)Math.Round((x - 495) / 3.36)));
        if (zone < 0)
            brightness = Math.Max(1, n);
        else
            gain[zone] = n;
        wake.Set();
        Render();
    }

    void Slider(int y)
    {
        int val = zone < 0 ? brightness : gain[zone];
        Txt("Brillo", 406, y, 15, white, true);
        bool hot = Hit(483, y - 16, 361, 32, () =>
        {
            if (keys)
            {
                Adjust(495 + (int)((val + 5) % 105 * 3.36));
                Save();
            }
            else
            {
                dragY = y;
                Capture = true;
                Adjust(mouse.X);
            }
        });
        int end = 495 + (int)(val * 3.36);
        Line(495, y, 831, y, stroke, 6);
        if (val > 0)
            Line(495, y, end, y, accent, 6);
        Dot(end, y, hot || dragY > 0 ? 10 : 8, lav);
        Dot(end, y, 5, white);
        Txt(val + " %", 844, y, 14, lav, true, 51);
    }

    void Dashboard()
    {
        Txt("Modo de iluminación", 406, 87, 18, white, true);
        bool add = Hit(735, 71, 158, 33, ShowHub);
        Ico(0xe8ea,753,87,17,add?white:lav); Txt("Conectar móvil", 763, 87, 14, add ? white : lav, true, 128);
        for (int i = 0; i < 3; i++)
        {
            int k = i;
            Chip(modes[i], 406 + 164 * i, 115, 158, () => SetMode(k), mode == i && (i != 0 || effect == 0), new[] { 0xe793, 0xe7f4, 0xe7fc }[i], 43);
        }

        Txt("Color habitual", 406, 191, 15, white, true);
        ColorRow(230);
        Slider(279);
        Line(406, 313, 892, 313, stroke);
        Txt("Dispositivos", 406, 342, 18, white, true);
        bool hot = Hit(730, 326, 165, 33, () => Edit(0));
        Txt("Personalizar zonas  ›", 746, 342, 14, hot ? white : lav, true, 146);
        for (int j = 0; j < 4; j++)
        {
            int i = j, y = 370 + j * 48, n = i == 3 ? ramLeds : counts[i], z = Array.IndexOf(group, i);
            bool over = Hit(406, y, 437, 44, () =>
            {
                if (i == 3 && ramLeds == 0)
                    Options(i);
                else
                    Edit(z);
            });
            bool menu = Hit(844, y, 48, 44, () => Options(i));
            Box(406, y, 486, 43, 10, over || menu ? C(0x272a3b) : card, over ? stroke : Color.Transparent);
            Ico(new[] { 0xe950, 0xe9ca, 0xe977, 0xe964 }[i], 431, y + 22, 19, lav);
            Txt(groups[i], 454, y + 21, 14, white, true);
            Txt(n > 0 ? model[i] : "Sin vincular", 595, y + 21, 13, muted,false,154);
            if (n == 0)
                Txt(i == 3 ? "Activar RAM" : "Sin conexión", 745, y + 21, 13, lav, true);
            else
                for (int k = z; k < 12 && group[k] == i; k++)
                {
                    int x = 830 - 15 * (group.Count(v => v == i) - 1 - (k - z));
                    Dot(x, y + 22, 6, ZoneColor(k));
                    Ring(x, y + 22, 6, A(40, white), 1);
                }

            Ico(0xe712, 869, y + 22, 18, menu ? white : muted);
        }
    }

    void Editor()
    {
        int z = zone;
        Chip("Volver", 406, 72, 105, () => Edit(-1), false, 0xe72b, 34);
        Txt("Zona " + (z + 1) + " de 12", 532, 89, 14, muted);
        Chip("Identificar", 746, 72, 146, () =>
        {
            identify = z;
            until = DateTime.Now.AddSeconds(2);
            wake.Set();
        }, identify == z, 0xe7b3, 34);
        Chip("‹", 406, 125, 42, () => Edit((z + 11) % 12));
        Chip("›", 850, 125, 42, () => Edit((z + 1) % 12));
        Txt(zones[z], 452, 142, 20, white, true, 394);
        Txt("Color de la zona", 406, 192, 15, white, true);
        bool gen = Hit(718, 176, 174, 32, () =>
        {
            tint[z] = -1;
            Change();
        });
        Txt(tint[z] < 0 ? "Usa el color general" : "Usar color general", 724, 192, 14, gen ? white : lav, true, 168);
        ColorRow(230);
        Slider(278);
        Line(406, 308, 892, 308, stroke);
        Txt("Al sincronizar", 406, 334, 17, white, true);
        Txt("Por regiones", 731, 334, 14, muted, true);
        Switch(846, 322, spatial, () =>
        {
            spatial = !spatial;
            Save();
        });
        for (int j = 0; j < 8; j++)
        {
            int k = j;
            Chip(j == 0 ? "Pantalla" : j == 6 ? "Fijo" : maps[j], 406 + j % 4 * 123, 362 + j / 4 * 43, 117, () =>
            {
                map[z] = k;
                Change();
            }, map[z] == j);
        }

        Txt(map[z] == 7 ? "La zona permanece apagada." : map[z] == 6 ? "Conserva este color mientras juegas." : spatial ? "La zona sigue la región elegida al sincronizar." : "Todas las zonas sincronizadas siguen el mismo color.", 406, 466, 14, muted);
        Chip("Restablecer zona", 406, 505, 185, () =>
        {
            map[z] = defaults[z];
            tint[z] = -1;
            gain[z] = 100;
            Change();
        });
        Chip("Listo", 743, 505, 149, () => Edit(-1), true, 0xe73e);
    }

    Color ZoneColor(int i)
    {
        return Present52(i) ? Shade(i, preview) : stroke;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        hits.Clear();
        g.Clear(bg);
        Box(0, 0, 919, Height-1, 15, bg, stroke);
        for(int band=0;band<3;band++){
            int left=16+band*9;
            using(var b=new SolidBrush(C(new[]{0x65f5dd,0x76d5e9,0xafa9ff}[band])))
                g.FillPolygon(b,new[]{new Point(left,40),new Point(left+8,21),new Point(left+14,21),new Point(left+6,40)});
        }
        Txt("LUMA", 54, 30, 18, white, true);
        Line(121,20,121,42,stroke);
        Header42();
        headerCount153 = hits.Count;
        using(var edge56=new LinearGradientBrush(new Point(22,55),new Point(900,55),A(160,C(normal)),A(64,mint)))
            g.FillRectangle(edge56,25,58,868,1);
        Line(817, 20, 817, 42, stroke);
        if(wide154!=null){
            bool close=Hit(821,10,90,42,()=>LeaveWide156(true));
            if(close)Box(822,11,88,40,10,card);
            Ico(0xe8bb,839,31,13,close?mint:white);
            Studio117.Text(g,"Cerrar",new Rectangle(848,11,61,40),14,close?white:Studio117.Dim,true,true);
        }
        else for (int i = 0; i < 2; i++)
        {
            int x = 847 + 40 * i;
            if (Hit(x - 18, 12, 36, 36, () => Hide()))
                Box(x - 17, 13, 34, 34, 8, i == 1 ? C(0xba3453) : card);
            Ico(i == 0 ? 0xe921 : 0xe8bb, x, 30, 13, white);
        }

        if(Front57!=null){
            // La cabecera ya ofrece volver en una posición común.
            PadRing153();
            return;
        }
        if(desktopTab==4&&modules110)ModulesView110();
        else if (desktopTab == 1) Monitor42();
        else if (desktopTab == 3) Library42();
        else if (desktopTab == 4&&(setup80||maintenanceOpen80)) Workspace80();
        else if (desktopTab == 4&&healthOpen80) HealthScreen80();
        else if (desktopTab == 4) Tools42();
        else PaintLights42();
        Footer42();
        PadRing153();
    }

    void PaintLights42()
    {
        Box(22, 70, 354, 482, 20, C(0x191924), stroke);
        var cs = Enumerable.Range(0, 12).Select(ZoneColor).ToArray();
        Glow(200, 278, 343, 396, A(54, cs[4]));
        if (zone < 0)
        {
            using(var path=Round(23,71,352,480,19))
            using(var glass=new LinearGradientBrush(new Point(25,80),new Point(389,556),C(0x292446),C(0x101424)))g.FillPath(glass,path);
            for(int px=39;px<370;px+=14)for(int py=132;py<431;py+=14)Dot(px,py,0.8f,A(49,lav));
            Glow(138,256,263,282,A(76,cs[4]));
            Glow(267,299,198,259,A(60,cs[2]));
            Txt("Mi gabinete", 45, 104, 20, white, true);
            Box(270,89,87,30,14,C(0x15192b),A(75,lav));
            Dot(282,104,3,enabled?mint:muted);
            int total = LedTotal51;
            Txt(total + " LED", 285, 104, 12, white, true, 69);
            Ribbon56(g,190,104,65,20,C(normal),mint,0);
            Tower(cs);
            int hover = -1;
            Rectangle[] partsPC =
            {
                new Rectangle(83, 292, 149, 45),
                new Rectangle(256, 216, 65, 57),
                new Rectangle(256, 273, 65, 60),
                new Rectangle(256, 333, 65, 60),
                new Rectangle(131, 227, 48, 49),
                new Rectangle(139, 244, 32, 16),
                new Rectangle(85, 212, 47, 46),
                new Rectangle(82, 350, 160, 40),
                new Rectangle(181, 227, 9, 61),
                new Rectangle(190, 227, 8, 61),
                new Rectangle(198, 227, 8, 61),
                new Rectangle(206, 227, 9, 61)
            };
            for (int j = 11; j >= 0; j--)
            {
                int k = j;
                if(!Present52(j))continue;
                var r = partsPC[j];
                if (Hit(r.X, r.Y, r.Width, r.Height, () => Edit(k)) && hover < 0)
                {
                    hover = k;
                    Box(r.X, r.Y, r.Width, r.Height, 4, A(24, white), A(164, lav));
                }
            }

            if (hover >= 0)
                Txt("Editar  ·  " + zones[hover], 24, 443, 14, lav, true, 350);
            else {
                Chip("Editar zonas",42,423,148,()=>Edit(0),false,0xe70f);
                Chip("Vista 3D",201,423,151,OpenModel,false,0xe7f4);
            }
            Line(46, 470, 352, 470, stroke);
            Dot(54, 494, 4, enabled && total > 0 ? mint : muted);
            Txt(status, 68, 493, 16, white, true);
            Txt(enabled ? (mode == 2 ? "Solo en juegos" : mode == 0 && effect > 0 ? "Efecto activo" : modes[mode]) + "   ·   " + (spatial ? "Por regiones" : "Color uniforme") : "Enciende las luces con el interruptor superior", 48, 522, 13, muted);
            Dashboard();
        }
        else
        {
            Txt("Zonas de luz", 44, 103, 20, white, true);
            for (int i = 0; i < 12; i++)
            {
                int k = i, y = 131 + i * 34;
                bool hi = Present52(i) && Hit(35, y, 328, 33, () => Edit(k));
                if (i == zone || hi)
                    Box(35, y, 328, 32, 8, i == zone ? C(0x403567) : stroke);
                Dot(54, y + 16, 6, cs[i]);
                Ring(54, y + 16, 6, A(50, white), 1);
                Txt(zones[i], 73, y + 16, 14, !Present52(i)?muted:i == zone || hi ? white : C(0xc1bfd5), true,257);
                if (i == zone)
                    Ico(0xe76c, 340, y + 16, 12, white);
            }

            Editor();
        }
    }

    [DllImport("user32.dll")]
    static extern bool ReleaseCapture();
    [DllImport("user32.dll")]
    static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
    Point lastPointer153;
    void BeginNavigation153(){
        lastPointer153=Control.MousePosition;
        mouse=new Point(-1,-1);
        keys=true;
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        // Xbox fullscreen may move or maximize the window under a stationary
        // pointer. Keep the pad ring until the pointer really moves or clicks.
        if(keys&&dragY<0&&e.Button==MouseButtons.None){
            var point=PointToScreen(e.Location);
            if(Math.Abs(point.X-lastPointer153.X)<=3&&Math.Abs(point.Y-lastPointer153.Y)<=3)return;
        }
        if (mouse == e.Location)
            return;
        bool update56=keys||dragY>=0||hits.Exists(h=>h.Item1.Contains(mouse)!=h.Item1.Contains(e.Location));
        mouse = e.Location;
        if(!update56)return;
        keys = false;
        if (dragY >= 0)
            Adjust(e.X);
        Cursor = hits.Any(h => h.Item1.Contains(mouse)) ? Cursors.Hand : Cursors.Default;
        Render();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        mouse = new Point(-1, -1);
        Render();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
            return;
        mouse = e.Location;
        keys = false;
        int index = hits.FindIndex(h => h.Item1.Contains(mouse));
        if (index >= 0)
        {
            focus = index;
            hits[index].Item2();
            Render();
            return;
        }

        if (e.Y < 60)
        {
            ReleaseCapture();
            SendMessage(Handle, 161, (IntPtr)2, IntPtr.Zero);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (dragY >= 0)
        {
            dragY = -1;
            Capture = false;
            Save();
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys k)
    {
        if(Front57!=null){
            if(k==(Keys.Control|Keys.K)){Explore153(true);return true;}
            if(k==Keys.Escape){Back57();return true;}
            return base.ProcessCmdKey(ref msg,k);
        }
        if(k==(Keys.Control|Keys.K)){Explore153(true);return true;}
        if (k == (Keys.Control | Keys.F)){
            if(desktopTab!=3)Tab42(3);
            StartSearch42();return true;
        }
        if(k==Keys.Escape&&modules110&&energy110){energy110=false;Render();return true;}
        if(k==Keys.Escape&&zone<0&&(ReturnPanel154()||ReturnWide154()))return true;
        if(k==Keys.Escape&&(modules110||healthOpen80||setup80||maintenanceOpen80)){Navigate57(4);return true;}
        if(findGame!=null && findGame.Visible && k==Keys.Escape){EndSearch42();return true;}
        if(findGame!=null && findGame.Focused)return base.ProcessCmdKey(ref msg,k);
        if (k == Keys.Escape)
        {
            if (zone < 0)
                Hide();
            else
                Edit(-1);
            return true;
        }

        int n = hits.Count;
        if (n == 0)
            return false;
        if (k == Keys.Tab || k == (Keys.Shift | Keys.Tab) || k == Keys.Right || k == Keys.Left || k == Keys.Down || k == Keys.Up)
        {
            bool back = k == Keys.Left || k == Keys.Up || k == (Keys.Shift | Keys.Tab);
            BeginNavigation153();
            if (focus >= 0 && focus < n && hits[focus].Item1.Width == 361 && (k == Keys.Left || k == Keys.Right))
            {
                int v = zone < 0 ? brightness : gain[zone];
                Adjust(495 + (int)Math.Round((v + (back ? -1 : 1)) * 3.36));
                Save();
            }
            else
                focus = (focus + n + (back ? -1 : 1)) % n;
            Render();
            return true;
        }

        if ((k == Keys.Enter || k == Keys.Space) && focus >= 0 && focus < n)
        {
            BeginNavigation153();
            hits[focus].Item2();
            return true;
        }

        return base.ProcessCmdKey(ref msg, k);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!quit && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        if(quit&&e.CloseReason==CloseReason.UserClosing&&!Home57()){quit=false;e.Cancel=true;Reveal();return;}
        StopPanels154();
        if(night145)ApplyNight145(false);
        if(counter151!=null)counter151.Dispose();
        StopRules115();
        if(audioHub113!=null)audioHub113.Dispose();
        ClearPosters80();
        ClearDeckIcons102();
        StopInventory66();
        StopMacros51();
        stop = true;
        bands.Dispose();
        StopHub();
        wake.Set();
        thread.Join(3500);
        tray.Visible = false;
        tray.Dispose();
        base.OnFormClosing(e);
    }

    [STAThread]
    static void Main(string[] args)
    {
#if LUMA_PARITY
        if(CatalogTransfer181.Dispatch(args))return;
#endif
        SetProcessDPIAware();
        bool recovering80=Wait80(args);
        if(args.Length>0&&args[0]=="--seguro"){
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using(var recovery=SafeWindow140())Application.Run(recovery);
            return;
        }
        bool first;
        show = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\LumaPC.Open", out first);
        var dock154=PanelArg154(args);
#if LUMA_PARITY
        Guid streamKey;
        if(StreamKey161(args,out streamKey)){
            if(!ClassicRemote.Published(streamKey))return;
            if(!first){SendStream161(streamKey);return;}
        }else if(args.Contains("--stream-game"))return;
#endif
        if(!first&&args.Contains("--biblioteca-luma")){
            // A tray shortcut may still be creating the first instance's event.
            for(int n=0;n<80&&!Signal154("Library159");n++)System.Threading.Thread.Sleep(100);
            return;
        }
        if(!first&&dock154!=null){Signal154(dock154);return;}
        Route116(args);
        if (!first)
        {
            if (args.Length == 0)
                show.Set();
            return;
        }

        if(Core100.Resume130(args))return;
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        AppDomain.CurrentDomain.UnhandledException+=delegate(object sender,UnhandledExceptionEventArgs e){if(e.IsTerminating)Fault80(e.ExceptionObject as Exception);};
        if(args.Contains("--probar-inicio"))Interlocked.Exchange(ref restarting80,1);
        var restored80=RestorePending80();
        var f = new Luz();
        f.BeginAudio113();
        f.BeginRules115();
        f.FormClosed += delegate
        {
            Application.ExitThread();
        };
        var h = f.Handle;
        f.StartInventory66();
        if(args.Length==1 && args[0]=="--equipo")f.BeginInvoke((Action)delegate{f.Devices51();});
        f.StartMacros51();
        f.BeginPanels154(dock154);
        f.BindLibrary159(args.Contains("--biblioteca-luma"));
#if LUMA_PARITY
        f.BeginStream161(streamKey);
#endif
        f.StartApps155();
        if (args.Length == 0||args.Contains("--bienvenida"))f.Show();
        if(args.Contains("--bienvenida"))f.Tour80();
        else if(args.Length==0&&f.start129)f.BeginInvoke((Action)f.HomeScreen129);
        Guid token;
        if(args.Length==2&&args[0]=="--probar-inicio"&&Guid.TryParseExact(args[1],"N",out token)){
            Interlocked.Exchange(ref restarting80,1);
            var timer=new System.Windows.Forms.Timer{Interval=8000};
            timer.Tick+=delegate{
                timer.Stop();timer.Dispose();
                try{using(var ready=EventWaitHandle.OpenExisting(@"Local\LumaCore."+token.ToString("N")))ready.Set();}catch{}
                Interlocked.Exchange(ref restarting80,0);
            };
            timer.Start();
        }else if(args.Contains("--revertida"))f.tray.ShowBalloonTip(8000,"Luma · Versión anterior","La actualización no se completó. Se conservó la versión anterior.",ToolTipIcon.Warning);
        else if(f.auto80)f.Updates80(false,true);
        if(recovering80)f.tray.ShowBalloonTip(7000,"Luma se ha recuperado","Abre Diagnóstico para revisar tus dispositivos.",ToolTipIcon.Info);
        if(restored80!=null)f.tray.ShowBalloonTip(6000,"Luma · Recuperación",restored80,ToolTipIcon.Info);
        Application.Run();
        GC.KeepAlive(show);
    }
}
