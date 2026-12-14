using System;
using System.IO;
using System.Net;
using System.Linq;
using System.Drawing;
using System.Net.NetworkInformation;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using Microsoft.Win32;
using QRCoder;

partial class Luz
{
    HubServer hub;
    string hubAddress = "", hubMessage = "";
    Form hubDialog;
    DateTime nextNetwork;
    [DllImport("user32.dll")]
    static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
    static readonly string[] mediaKeys =
    {
        "mute",
        "down",
        "up",
        "next",
        "prev",
        "stop",
        "play"
    };
    internal static byte[] Resource(string name)
    {
        using (var input = typeof(Luz).Assembly.GetManifestResourceStream("Hub." + name))
        using (var bytes = new MemoryStream())
        {
            input.CopyTo(bytes);
            return bytes.ToArray();
        }
    }

    internal static bool ValidControl(string action, string value)
    {
        int v;
        if (action == "media")
            return mediaKeys.Contains(value);
        if (!int.TryParse(value, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out v))
            return false;
        switch (action)
        {
            case "power":
                return v == 0 || v == 1;
            case "color":
                return v >= 0 && v <= 0xffffff;
            case "brightness":
                return v >= 1 && v <= 100;
            case "effect":
                return v >= 0 && v < effectNames.Length;
            case "mode":
                return v >= 0 && v < 3;
            default:
                return false;
        }
    }

    string RemoteCommand(string action, string value)
    {
        if (action == "state")
            return new JavaScriptSerializer().Serialize(new { theme=Summary62(), on = enabled, color = normal, mode = mode, brightness = brightness, effect = effect, activeEffect = runningEffect, game = playing, signal = smart, preset = preset, leds = LedTotal51, backend = backend, consoleName=ConsoleName });
        if (!ValidControl(action, value) || !IsHandleCreated || stop)
            return "invalid";
        BeginInvoke((Action)delegate
        {
            if (stop || hub == null)
                return;
            if (action == "media")
            {
                int index = Array.IndexOf(mediaKeys, value);
                if (index < 0)
                    return;
                byte vk = (byte)(0xad + index);
                keybd_event(vk, 0, 1, UIntPtr.Zero);
                keybd_event(vk, 0, 3, UIntPtr.Zero);
                return;
            }

            if (action != "brightness")
                ClearSmart();
            int number = int.Parse(value);
            switch (action)
            {
                case "color":
                    normal = number;
                    SetMode(0);
                    return;
                case "mode":
                    SetMode(number);
                    return;
                case "brightness":
                    brightness = number;
                    break;
                case "power":
                    enabled = number == 1;
                    break;
                case "effect":
                    effect = number;
                    mode = 0;
                    enabled = true;
                    break;
            }

            Save();
        });
        return "ok";
    }

    static IPAddress[] Addresses()
    {
        try
        {
            return NetworkInterface.GetAllNetworkInterfaces().Where(a => a.OperationalStatus == OperationalStatus.Up && (a.NetworkInterfaceType == NetworkInterfaceType.Ethernet || a.NetworkInterfaceType == NetworkInterfaceType.Wireless80211)).SelectMany(a => a.GetIPProperties().UnicastAddresses).Where(a => a.DuplicateAddressDetectionState == DuplicateAddressDetectionState.Preferred && HubServer.Local(a.Address) && a.IPv4Mask != null && a.IPv4Mask.ToString() == "255.255.255.0").Select(a => a.Address).Distinct().ToArray();
        }
        catch
        {
            return new IPAddress[0];
        }
    }

    void StartHub()
    {
        if (!edition110.Has("mobile") || hub != null || hubAddress == "")
            return;
        IPAddress address;
        if (!IPAddress.TryParse(hubAddress, out address) || !Addresses().Contains(address))
        {
            hubMessage = "La IP configurada no está activa";
            return;
        }

        HubServer candidate = null;
        try
        {
            candidate = new HubServer(address, HubIdentity.Folder, RemoteCommand, Resource);
            candidate.Extra = HubAction;
            candidate.InventoryRevision66=()=>InventoryVersion66;
            string previous=null;int revision66=0;
            candidate.LightRevision66=()=>{
                var current=RgbSignature66();
                lock(candidate){
                    if(current!=previous){previous=current;revision66++;}
                    return revision66;
                }
            };
            candidate.Start();
            hub = candidate;
            hubMessage = "";
        }
        catch (Exception ex)
        {
            if (candidate != null)
                candidate.Dispose();
            hubMessage = "No se pudo iniciar el panel. " + ex.Message;
        }
    }

    void NetworkTick()
    {
        SuiteTick();
        if (!edition110.Has("mobile") || hubAddress == "" || DateTime.UtcNow < nextNetwork)
            return;
        nextNetwork = DateTime.UtcNow.AddSeconds(15);
        if (hub != null && !Addresses().Any(a => a.ToString() == hubAddress))
            StopHub();
        if (hub == null)
            StartHub();
    }

    void StopHub()
    {
        var old = hub;
        hub = null;
        if (old != null)
            old.Dispose();
    }

    async void ShowHub()
    {
        if(!Require110("mobile")||!Start57(7))return;
        if (hubDialog != null)
        {
            hubDialog.Activate();
            return;
        }

        using (var f = new Form
        {
            Text = "Luma Hub 12.0   ·   Acceso móvil",
            BackColor = bg,
            ForeColor = white,
            Font = new Font("Segoe UI", 14,FontStyle.Regular,GraphicsUnit.Pixel),
            ClientSize = new Size(766, 514),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            ShowInTaskbar = false,
            MaximizeBox = false,
            MinimizeBox = false,
            StartPosition = FormStartPosition.CenterScreen
        }

        )
        using (var clock = new System.Windows.Forms.Timer
        {
            Interval = 450
        }

        )
        {
            hubDialog = f;
            Action<Control, int, int, int, int> put = (c, x, y, w, h) =>
            {
                c.SetBounds(x, y, w, h);
                f.Controls.Add(c);
            };
            Func<string, int, int, int, int, Label> label = (t, x, y, w, h) =>
            {
                var l = new Label
                {
                    Text = t,
                    ForeColor = muted
                };
                put(l, x, y, w, h);
                return l;
            };
            Func<string, int, int, int, Button> btn = (t, x, y, w) =>
            {
                var b = new Button
                {
                    Text = t,
                    BackColor = card,
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand
                };
                b.FlatAppearance.BorderSize = 0;
                put(b, x, y, w, 36);
                return b;
            };
            var header = label("Conectar móvil", 81, 12, 420, 37);
            header.Font = new Font("Segoe UI", 21, FontStyle.Bold,GraphicsUnit.Pixel);
            header.ForeColor = white;
            var location = label("", 82, 49, 449, 38);
            var toggle = btn("", 538, 23, 200);
            var qr = new PictureBox
            {
                BackColor = card,
                SizeMode = PictureBoxSizeMode.Zoom
            };
            put(qr, 24, 92, 260, 260);
            var lifetime = label("", 24, 355, 260, 53);
            var renew = btn("Generar otro QR", 24, 410, 260);
            var cert = btn("Ver certificado público", 24, 454, 260);
            label("1. Usa la misma red Wi-Fi que la PC o su Ethernet.\n2. Verifica el certificado antes de conectarte.\n3. Escanea el QR y compara los códigos si se piden.", 311, 92, 432, 72);
            var code = label("", 310, 168, 430, 34);
            code.Font = new Font("Segoe UI", 17, FontStyle.Bold,GraphicsUnit.Pixel);
            code.ForeColor = lav;
            var lights = new CheckBox
            {
                Text = "Iluminación",
                Checked = true
            };
            put(lights, 312, 201, 110, 30);
            var media = new CheckBox
            {
                Text = "Multimedia",
                Checked = true
            };
            put(media, 431, 201, 112, 30);
            var input120 = new CheckBox { Text="Ratón y teclado", Checked=false };
            put(input120, 554, 201, 183, 30);
            var yes = btn("Autorizar 30 días", 311, 240, 203);
            yes.BackColor = accent;
            var no = btn("Rechazar", 528, 240, 210);
            label("TELÉFONOS VINCULADOS", 311, 303, 425, 24);
            var list = new ListBox
            {
                BackColor = card,
                ForeColor = white,
                BorderStyle = BorderStyle.None,
                IntegralHeight = false
            };
            put(list, 311, 331, 427, 105);
            var permissions = btn("Permisos", 311, 454, 137);
            permissions.BackColor = accent;
            permissions.Click += delegate
            {
                var item = list.SelectedItem as HubServer.Phone;
                if (item != null && hub != null)
                    ConfigurePhone(item);
            };
            var remove = btn("Revocar", 455, 454, 135);
            var done = btn("Listo", 597, 454, 141);
            done.DialogResult = DialogResult.OK;
            f.CancelButton = done;
            string pendingId = null;
            HubServer seen = null;
            Action clear = () =>
            {
                if (qr.Image != null)
                {
                    var img = qr.Image;
                    qr.Image = null;
                    img.Dispose();
                }
            };
            Action pair = () =>
            {
                clear();
                if (hub == null)
                    return;
                using (var generator = new QRCodeGenerator())
                using (var data = generator.CreateQrCode(hub.Pair(), QRCodeGenerator.ECCLevel.M))
                using (var image = new QRCode(data))
                    qr.Image = image.GetGraphic(6, Color.Black, Color.White, true);
            };
            Action refresh = () =>
            {
                if (seen != hub)
                {
                    seen = hub;
                    pair();
                }

                bool online = hub != null;
                location.Text = online ? hub.Origin+"   ·   Red "+hub.WakeAddress.Substring(0,hub.WakeAddress.LastIndexOf('.'))+".x" : hubAddress != "" ? hubMessage : "Acceso móvil desactivado";
                toggle.Text = hubAddress == "" ? "Activar en mi red" : "Desactivar acceso";
                renew.Enabled = cert.Enabled = online;
                var p = online ? hub.Pending : null;
                pendingId = p == null ? null : p.Id;
                bool linked120=online && hub.Linked120;
                if (!online || p != null || hub.Seconds == 0)
                    clear();
                lifetime.Text = !online ? "Servidor detenido" : linked120 ? "Para añadir otro móvil, genera un nuevo QR." : p != null ? "Compara el código con tu teléfono." : hub.Seconds > 0 ? "QR de un solo uso   ·   " + hub.Seconds + " s" : "Genera otro QR para vincular un teléfono.";
                code.Text = p != null ? p.Name : linked120 ? "Teléfono vinculado  ·  Listo" : online ? (hub.Seconds>0 ? "Esperando el escaneo" : "QR inactivo") : "Sin conexión";
                code.ForeColor = linked120 ? C(0x75eedb) : lav;
                yes.Enabled = p != null && (lights.Checked || media.Checked || input120.Checked);
                no.Enabled = p != null;
                var all = online ? hub.Devices : new HubServer.Phone[0];
                if (!all.SequenceEqual(list.Items.Cast<HubServer.Phone>()))
                {
                    list.Items.Clear();
                    list.Items.AddRange(all);
                }

                permissions.Enabled = remove.Enabled = online && list.SelectedItem != null;
            };
            toggle.Click += delegate
            {
                if (hubAddress != "")
                {
                    StopHub();
                    hubAddress = "";
                    hubMessage = "";
                }
                else
                {
                    var ips = Addresses();
                    if (ips.Length == 0)
                    {
                        MessageBox.Show(f, "Conecta una red LAN IPv4 privada /24.");
                        return;
                    }

                    string ip = ips[0].ToString();
                    if (ips.Length > 1)
                    {
                        using (var pick = new Form { Text="Red del teléfono", ClientSize=new Size(408,156), BackColor=bg, ForeColor=white, Font=f.Font, StartPosition=FormStartPosition.CenterParent, FormBorderStyle=FormBorderStyle.FixedDialog, MaximizeBox=false, MinimizeBox=false })
                        {
                            var title = new Label { Text="Elige la IP de la PC que comparte los tres primeros números con tu teléfono.", Bounds=new Rectangle(16,10,375,42) };
                            var options = new ComboBox { Bounds=new Rectangle(16,60,375,34), DropDownStyle=ComboBoxStyle.DropDownList };
                            foreach (var address in ips) options.Items.Add(address.ToString());
                            options.SelectedIndex=0;
                            var confirm = new Button { Text="Usar esta red", BackColor=accent, FlatStyle=FlatStyle.Flat, Bounds=new Rectangle(205,99,186,40), DialogResult=DialogResult.OK };
                            pick.Controls.AddRange(new Control[]{title,options,confirm});
                            pick.AcceptButton=confirm;
                            if(pick.ShowDialog(f)!=DialogResult.OK)return;
                            ip=options.SelectedItem.ToString();
                        }
                    }
                    if (MessageBox.Show(f, "¿Escuchar en " + ip + ":8787 para teléfonos de confianza de tu subred?", "Luma Hub", MessageBoxButtons.YesNo) != DialogResult.Yes)
                        return;
                    hubAddress = ip;
                    StartHub();
                }

                using (var k = Registry.CurrentUser.CreateSubKey(key))
                    k.SetValue("HubAddress", hubAddress);
                refresh();
            };
            cert.Click += delegate
            {
                if (hub == null)
                    return;
                MessageBox.Show(f, "Transfiere únicamente el archivo .crt a tu teléfono por un medio de confianza. Verifica su huella SHA-256 antes de confiar en él.\n\n" + hub.Fingerprint + "\n\nNunca compartas archivos .bin ni credenciales.", "Luma Hub");
                using (var save = new System.Windows.Forms.SaveFileDialog
                {
                    FileName = Path.GetFileName(hub.CertificatePath),
                    Filter = "Certificado público (*.crt)|*.crt"
                }

                )
                    if (save.ShowDialog(f) == DialogResult.OK && hub != null)
                        File.Copy(hub.CertificatePath, save.FileName, true);
            };
            renew.Click += delegate
            {
                input120.Checked=false;
                pair();
                refresh();
            };
            yes.Click += delegate
            {
                if (hub != null && pendingId != null && !hub.Approve(pendingId, lights.Checked, media.Checked,input120.Checked))
                    MessageBox.Show(f, "Solicitud caducada o límite de ocho teléfonos alcanzado.");
                refresh();
            };
            no.Click += delegate
            {
                if (hub != null)
                    hub.Cancel();
                refresh();
            };
            remove.Click += delegate
            {
                var item = list.SelectedItem as HubServer.Phone;
                if (item != null && hub != null)
                    hub.Revoke(item.Id);
                refresh();
            };
            clock.Tick += delegate
            {
                refresh();
            };
            refresh();
            clock.Start();
            try
            {
                Window53(f);Band56(f,324,34,184,0x8cf1e1);Decor55(f,5,18,13,54);
                Plaque55(f,12,80,285,426,0x9f8bff);
                Plaque55(f,301,80,450,209,0x74eedb);
                Plaque55(f,301,295,450,211,0xb4a1ff);
                List55(list,5,35);remove.ForeColor=C(0xffb9cf);
                if(standalone57)f.ShowDialog(this);else await Page57(f,7);
            }
            finally
            {
                clock.Stop();
                if (hub != null)
                    hub.Cancel();
                clear();
                hubDialog = null;
            }
        }
    }
}
