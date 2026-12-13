using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;

partial class Motor
{
    public sealed class Accessory
    {
        public string Key, Name;
        public int Id, Count;
        public bool Direct;
        internal byte[] Last;
    }

    public readonly List<Accessory> Devices = new List<Accessory>();
    public void Link(Accessory device, Color color)
    {
        if (!device.Direct)
            return;
        var data = PacketColors(device.Count, new[] { color });
        if (device.Last == null)
            Packet(device.Id, 1100, new byte[0]);
        else if (device.Last.SequenceEqual(data))
            return;
        Packet(device.Id, 1050, data);
        device.Last = data;
    }

    public static byte[] PacketColors(int length, Color[] pixels)
    {
        using (var stream = new MemoryStream())
        using (var writer = new BinaryWriter(stream))
        {
            writer.Write(6 + 4 * length);
            writer.Write((ushort)length);
            for (int k = 0; k < length; k++)
            {
                Color color = pixels[k % pixels.Length];
                writer.Write(color.R + 256 * color.G + 65536 * color.B);
            }

            return stream.ToArray();
        }
    }
}

partial class Luz
{
    volatile string[] linked = new string[0];
    int LedTotal51 {get {return counts.Sum()+ramLeds+found.Where(d=>d.Direct&&linked.Contains(d.Key)).Sum(d=>d.Count);}}
    volatile bool external, rescan;
    volatile Motor.Accessory[] found = new Motor.Accessory[0];
    Motor extra;
    long nextScan;
    volatile string sdkStatus = "Inactivo";
    void Extras(Motor primary, Color[] frame)
    {
        long time = rhythm.ElapsedMilliseconds;
        if (rescan || !external && extra != null)
        {
            if (extra != null)
                extra.Dispose();
            extra = null;
            nextScan = 0;
            rescan = false;
        }

        if (time >= nextScan)
        {
            nextScan = time + 10000;
            if (external)
            {
                try
                {
                    if (extra != null && extra.Count() != extra.total)
                    {
                        extra.Dispose();
                        extra = null;
                    }

                    if (extra == null)
                    {
                        extra = new Motor();
                        extra.Open(false, 6742);
                    }

                    sdkStatus = "Conectado";
                }
                catch
                {
                    if (extra != null)
                        extra.Dispose();
                    extra = null;
                    sdkStatus = "Sin servidor";
                }
            }
            else
                sdkStatus = "Inactivo";
            found = primary.Devices.Concat(extra == null ? new Motor.Accessory[0] : extra.Devices.ToArray()).ToArray();
        }

        Color col = Shade(0, frame);
        foreach (var d in primary.Devices)
            if (d.Direct && linked.Contains(d.Key))
                primary.Link(d, DeviceColor51(d,col));
        if (extra == null)
            return;
        try
        {
            foreach (var d in extra.Devices)
                if (d.Direct && linked.Contains(d.Key))
                    extra.Link(d, DeviceColor51(d,col));
        }
        catch
        {
            extra.Dispose();
            extra = null;
            sdkStatus = "Desconectado";
        }
    }

    void HardwareMenu()
    {
        var menu = DarkMenu();
        menu.Items.Add("Periféricos · luces, audio y controles",null,delegate{Devices51();});
        menu.Items.Add((gpu ? "●  " : "    ") + "Captura GPU automática  ·  " + backend, null, delegate
        {
            gpu = !gpu;
            Save();
        });
        menu.Items.Add((external ? "●  " : "    ") + "OpenRGB SDK  ·  6742  ·  " + sdkStatus, null, delegate
        {
            external = !external;
            rescan = true;
            Save();
        });
        menu.Items.Add("Encendido remoto · Ethernet", null, delegate
        {
            MessageBox.Show(Wake.Detect(null).Describe(), "Wake-on-LAN");
        });
        if (!Portable) menu.Items.Add("Cómo vincular luces", null, delegate
        {
            MessageBox.Show("Abre OpenRGB y activa su servidor SDK local en el puerto 6742. En Luma activa OpenRGB SDK, actualiza el inventario y marca las luces compatibles con modo Direct. Puedes usar el resto de Luma sin luces.", "Hardware");
        });
        menu.Items.Add("Actualizar inventario", null, delegate
        {
            rescan = true;
            wake.Set();
        });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Luces detectadas  ·  " + LedTotal51 + " LED de referencia").Enabled = false;
        foreach (var d in found)
        {
            var item = d;
            string title = (item.Direct ? (linked.Contains(item.Key) ? "●  " : "○  ") : "") + item.Name + "  ·  " + item.Count + " LED";
            if (!item.Direct)
            {
                menu.Items.Add(title).Enabled = false;
                continue;
            }

            menu.Items.Add(title, null, delegate
            {
                var links = new HashSet<string>(linked);
                if (!links.Add(item.Key))
                    links.Remove(item.Key);
                linked = links.ToArray();
                Save();
            }).ToolTipText = "Vincular al color de la gráfica. Desvincular detiene los envíos.";
        }

        if (ramLeds > 0)
            menu.Items.Add("RAM  ·  " + ramLeds + " LED").Enabled = false;
        Popup(menu, 360);
    }
}
