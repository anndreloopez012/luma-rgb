using System;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Diagnostics;
using System.IO;
using System.Linq;

internal sealed class Wake
{
    public string mac { get; set; }
    public string broadcast { get; set; }
    public string address { get; set; }
    public bool ready { get; set; }
    public string state { get; set; }
    public object relay121 {get;set;}

    static bool Listed(string query, string name)
    {
        var info = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"powercfg.exe"), "/devicequery " + query);
        info.CreateNoWindow = true;
        info.UseShellExecute = false;
        info.RedirectStandardOutput = true;
        using (var process = Process.Start(info))
        {
            var output = process.StandardOutput.ReadToEndAsync();
            return process.WaitForExit(3000) && process.ExitCode == 0 && output.Result.Split('\n').Any(x => x.Trim().Equals(name, StringComparison.OrdinalIgnoreCase));
        }
    }

    internal static string Broadcast(IPAddress ip, IPAddress mask)
    {
        var b = ip.GetAddressBytes();
        var m = mask.GetAddressBytes();
        for (int i=0;i<4;i++) b[i] = (byte)(b[i] | (255 - m[i]));
        return new IPAddress(b).ToString();
    }

    internal static Wake Detect(string bind)
    {
        var w = new Wake { state = "Sin Ethernet activa en la red seleccionada." };
        try
        {
            foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (nic.NetworkInterfaceType != NetworkInterfaceType.Ethernet || nic.OperationalStatus != OperationalStatus.Up) continue;
                var a = nic.GetIPProperties().UnicastAddresses.FirstOrDefault(x => x.Address.AddressFamily == AddressFamily.InterNetwork &&
                    (bind == null || x.Address.ToString() == bind));
                var bytes = nic.GetPhysicalAddress().GetAddressBytes();
                if (a == null || a.IPv4Mask == null || bytes.Length != 6) continue;
                bool armed = Listed("wake_armed",nic.Description);
                if (!armed && !Listed("wake_programmable",nic.Description))
                {
                    w.state = "Windows no confirma Wake-on-LAN en este adaptador.";
                    continue;
                }
                w.ready = armed;
                w.state = armed ? "Ethernet autorizada para despertar la PC. Prueba primero desde suspensión." :
                    "Ethernet compatible. Autoriza el encendido en Administración de energía del adaptador.";
                w.address = a.Address.ToString();
                w.mac = BitConverter.ToString(bytes).Replace('-',':');
                w.broadcast = Broadcast(a.Address,a.IPv4Mask);
                break;
            }
        }
        catch { w.state = "No fue posible comprobar Wake-on-LAN."; }
        return w;
    }

    internal string Describe()
    {
        return state + (mac == null ? "" : "\n\nNombre   Luma\nIP   " + address + "\nMAC   " + mac + "\nDifusión   " + broadcast + "\nUDP   9\n\nGuarda estos datos en una aplicación Wake-on-LAN del teléfono. Usa la misma red local. El arranque desde apagado depende de la BIOS.");
    }
}
