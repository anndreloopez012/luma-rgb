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
        internal int Type60=-1, Mode62=-1;
        internal string Location60;
        internal bool Zoned60;
        public bool Direct, AlreadyDirect, Manual;
        public int Port;
        public int[] Initial;
        public string[] Labels;
        internal string[] Addresses;
        internal byte[] Last;
    }

    public readonly List<Accessory> Devices = new List<Accessory>();
    public void Link(Accessory device, Color[] colors)
    {
        if (!device.Direct)
            return;
        var data = PacketColors(device.Count, colors);
        if (device.Last == null && !device.AlreadyDirect)
            Packet(device.Id, 1100, new byte[0]);
        else if (device.Last != null && device.Last.SequenceEqual(data))
            return;
        Packet(device.Id, 1050, data);
        device.Last = data;
    }

    // SDK v0. The controller must already be in PER_LED mode and advertise
    // HAS_PER_LED_COLOR. Never select another mode or issue a SAVE operation.
    // The Direct path has priority in Open and retains its own pairing rules.
    internal static bool ManualMap62(string modeName,int flags,int colorMode)
    {
        const int perLed=1<<5;
        return !string.IsNullOrWhiteSpace(modeName)&&modeName!="Direct"&&
            flags>=0&&(flags&perLed)!=0&&colorMode==1;
    }

    // SDK UPDATELEDS sends a complete map. If another editor changed even one
    // LED while this preview was open, decline rather than overwrite its edit.
    internal static bool SameMap62(Accessory target,Accessory current,int count)
    {
        return target!=null&&current!=null&&target.Manual&&current.Manual&&
            !target.Direct&&!current.Direct&&count>0&&count<=512&&
            target.Count==count&&current.Count==count&&
            target.Port==current.Port&&target.Key==current.Key&&target.Id==current.Id&&
            target.Type60==current.Type60&&target.Mode62>=0&&target.Mode62==current.Mode62&&
            target.Name==current.Name&&target.Location60==current.Location60&&
            target.Labels!=null&&current.Labels!=null&&target.Labels.Length==count&&
            target.Labels.SequenceEqual(current.Labels)&&target.Initial!=null&&
            current.Initial!=null&&target.Initial.Length==count&&target.Initial.SequenceEqual(current.Initial);
    }

    internal static void SendOnce51(Accessory target, Color[] colors)
    {
        using(var fresh=new Motor()){
            fresh.Open(false,target.Port);
            var current=fresh.Devices.FirstOrDefault(d=>d.Manual&&d.Key==target.Key&&d.Id==target.Id);
            if(!SameMap62(target,current,colors.Length))
                throw new IOException("Cambió el dispositivo o su mapa de color. Actualiza el inventario antes de guardar.");
            fresh.Packet(current.Id,1050,PacketColors(current.Count,colors));
            fresh.Count();
        }
    }
    // A map editor may be open while another lighting program changes a mode.
    // Publish new objects for manual channels only. Older editors retain their
    // snapshot so SendOnce51 can reject stale edits. Never disturb routed LEDs.
    internal void ReplaceManual62(List<Accessory> fresh)
    {
        if(fresh.Count!=Devices.Count)return;
        for(int i=0;i<Devices.Count;i++){
            var old=Devices[i];var next=fresh[i];
            if(old.Zoned60||old.Direct||next.Zoned60||next.Direct||(!old.Manual&&!next.Manual))continue;
            if(old.Key==next.Key&&old.Port==next.Port&&old.Type60==next.Type60&&old.Id==next.Id&&
                old.Location60==next.Location60&&old.Count==next.Count&&old.Name==next.Name)Devices[i]=next;
        }
    }
    internal void RescanManual62()
    {
        if(offline||!Devices.Any(d=>d.Port==16842&&!d.Zoned60&&!d.Direct))return;
        try{
            using(var fresh=new Motor()){
                fresh.Open(false,16842);
                ReplaceManual62(fresh.Devices);
            }
        }
        catch(IOException){}
        catch(System.Net.Sockets.SocketException){}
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
    long nextScan, nextAccessories51;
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
            bool updatePrimary=rescan;
            rescan = false;
            if(updatePrimary)primary.RescanManual62();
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

        // Allow USB enumeration to settle before sending live frames to new controllers.
        if(time<nextAccessories51)return;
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
        foreach (var family54 in Groups54(found.Where(x=>!x.Zoned60)))
        {
            if(family54.Count()>1){
                menu.Items.Add(Friendly54(family54.First().Name)+"   ·   "+family54.Count()+" canales",null,delegate{Devices51();});
                continue;
            }
            var item=family54.First();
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
