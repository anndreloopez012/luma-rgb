using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Text;
using System.Runtime.InteropServices;
using System.Threading;
using Registry = Microsoft.Win32.Registry;

partial class Luz
{
    DateTime shutdownAt, mouseEnd, micCheck;
    string mouseOwner = "", shutdownOwner = "";
    bool inDialog;
    [DllImport("user32.dll")]
    static extern void mouse_event(uint flag, int dx, int dy, int data, UIntPtr extra);
    async void ConfigurePhone(HubServer.Phone phone)
    {
        using (var f = new Form
        {
            Text = "Luma Hub · " + phone.Name,
            BackColor = bg,
            ForeColor = white,
            ClientSize = new Size(550, 460),
            Font = new Font("Segoe UI", 14,FontStyle.Regular,GraphicsUnit.Pixel),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false
        }

        )
        using (var list = new CheckedListBox
        {
            CheckOnClick = true,
            BorderStyle = BorderStyle.None,
            BackColor = card,
            ForeColor = white,
            Left = 22,
            Top = 75,
            Width = 504,
            Height = 222
        }

        )
        {
            f.Controls.Add(new Label { Text = "Permisos del teléfono", Left = 80, Top = 23, Width = 450, Height = 38,Font=new Font("Segoe UI",19,FontStyle.Bold,GraphicsUnit.Pixel) });
            var labels = new[]
            {
                "Estadísticas, historial y juego activo",
                "Juegos, ventanas, grabación y mando",
                "Mezclador, micrófono y Discord",
                "Archivos, enlaces, capturas y portapapeles",
                "Pantalla y copia de ajustes",
                "Energía y temporizador de apagado",
                "Ratón y teclado con autorización local",
                "Modos, reglas de iluminación y automatizaciones"
            };
            for (int i = 0; i < labels.Length; i++)
                list.Items.Add(labels[i], (phone.Access & (1 << i)) != 0);
            f.Controls.Add(list);
            var help = new Label
            {
                Text = "El control remoto requiere aprobación en la PC y dura 5 minutos. Cierra las aplicaciones sensibles antes de activarlo.",
                Left = 22,
                Top = 302,
                Width = 505,
                Height = 60
            };
            f.Controls.Add(help);
            var save = new Button
            {
                Text = "Guardar permisos",
                Left = 300,
                Top = 387,
                Width = 224,
                Height = 45,
                DialogResult = DialogResult.OK,
                BackColor = accent,
                FlatStyle = FlatStyle.Flat
            };
            f.Controls.Add(save);
            var folder = new Button
            {
                Text = "Carpeta de accesos",
                Left = 20,
                Top = 387,
                Width = 224,
                Height = 45,
                BackColor = card,
                FlatStyle = FlatStyle.Flat
            };
            folder.Click += delegate
            {
                Directory.CreateDirectory(Shortcuts);
                Process.Start("explorer.exe", "\"" + Shortcuts + "\"");
            };
            f.Controls.Add(folder);
            mouseEnd = DateTime.MinValue;
            Window53(f);Band56(f,342,32,173,0x66e8e8);Decor55(f,5,18,10,48);Plaque55(f,10,65,529,235,0xa486ff);Plaque55(f,10,304,529,69,0xffbc89);help.Top=312;help.ForeColor=C(0xffd8af);
            if (await Detail57(f,hubDialog) != DialogResult.OK || hub == null)
                return;
            int flags = 0;
            foreach (int i in list.CheckedIndices)
                flags |= 1 << i;
            if (!phone.Rgb)
                flags &= ~128;
            hub.SetAccess(phone.Id, flags);
        }
    }

    void SuiteTick()
    {
        MetricsTick();
        if (hub != null)
            RunRules();
        if (smart == "mic" && DateTime.UtcNow > micCheck)
        {
            micCheck = DateTime.UtcNow.AddSeconds(1);
            try
            {
                mutedMic = Mic(false);
            }
            catch
            {
                mutedMic = false;
            }
        }

        if (shutdownAt != DateTime.MinValue)
        {
            if (hub == null || !hub.Granted(shutdownOwner, 32))
                shutdownAt = DateTime.MinValue;
            else if (DateTime.UtcNow >= shutdownAt)
            {
                shutdownAt = DateTime.MinValue;
                Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "shutdown.exe"), "/s /t 0") { CreateNoWindow = true, UseShellExecute = false });
            }
        }
    }

    static bool Confirm4(string message)
    {
        return MessageBox.Show(message, "Luma · Solicitud del teléfono", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2, MessageBoxOptions.DefaultDesktopOnly) == DialogResult.Yes;
    }

    static void Keys4(params byte[] keys)
    {
        foreach (byte k in keys)
            keybd_event(k, 0, 0, UIntPtr.Zero);
        foreach (byte k in keys.Reverse())
            keybd_event(k, 0, 2, UIntPtr.Zero);
    }

    static string FileResult(string name, byte[] data)
    {
        if (data.Length > 16777216)
            return null;
        return Json4(new { name = name, data = Convert.ToBase64String(data) });
    }

    string Backup4()
    {
        Directory.CreateDirectory(DataDir);
        var dict = new Dictionary<string, object>();
        using (var k = Registry.CurrentUser.OpenSubKey(key))
            foreach (string name in k.GetValueNames())
                if (name != "HubAddress")
                    dict[name] = k.GetValue(name);
        string path = Path.Combine(DataDir, "Luma-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".json");
        File.WriteAllText(path, Json4(dict));
        BackupDeck60(path);
        return Json4(new { note = "Ajustes y Deck guardados en LumaPC · Hub · Local" });
    }

    static string Transfer(string route, string value, byte[] data)
    {
        if (route == "upload")
        {
            if (data == null || data.Length == 0)
                return null;
            using (var save = new SaveFileDialog
            {
                FileName = "Luma-" + DateTime.Now.ToString("HHmmss") + ".bin",
                Title = "Archivo del móvil · " + Path.GetFileName(value) + " · " + data.Length + " bytes",
                Filter = "Datos recibidos|*.bin",
                OverwritePrompt = true
            }

            )
            {
                if (save.ShowDialog() != DialogResult.OK || !save.FileName.EndsWith(".bin", StringComparison.OrdinalIgnoreCase))
                    return null;
                File.WriteAllBytes(save.FileName, data);
                return "{}";
            }
        }

        if (route == "download")
        {
            using (var open = new OpenFileDialog
            {
                Title = "Elige un archivo para enviar al teléfono (16 MiB como máximo)"
            }

            )
            {
                if (open.ShowDialog() != DialogResult.OK || new FileInfo(open.FileName).Length > 16777216)
                    return null;
                return FileResult(Path.GetFileName(open.FileName), File.ReadAllBytes(open.FileName));
            }
        }

        if (route == "capture")
        {
            if (!Confirm4("¿Enviar al teléfono una captura de la pantalla principal?"))
                return null;
            var r = Screen.PrimaryScreen.Bounds;
            using (var image = new Bitmap(r.Width, r.Height))
            using (var g = Graphics.FromImage(image))
            using (var stream = new MemoryStream())
            {
                g.CopyFromScreen(r.Location, Point.Empty, r.Size);
                image.Save(stream, ImageFormat.Jpeg);
                return FileResult("Luma-" + DateTime.Now.ToString("HHmmss") + ".jpg", stream.ToArray());
            }
        }

        if (route == "copy")
        {
            if (!Confirm4("¿Compartir con el teléfono el texto del portapapeles de Windows?"))
                return null;
            string text = Clipboard.GetText();
            return text.Length <= 65536 ? Json4(new { text = text }) : null;
        }

        if (route == "paste" && value != "" && Confirm4("¿Reemplazar el texto del portapapeles de Windows?"))
        {
            Clipboard.SetText(value);
            return "{}";
        }

        Uri link;
        if (route == "link" && Uri.TryCreate(value, UriKind.Absolute, out link) && link.Scheme == "https" && link.UserInfo == "" && !link.IsLoopback && Confirm4("¿Abrir en el navegador de la PC?\n" + link.IdnHost + "\n" + link.AbsoluteUri))
        {
            Process.Start(new ProcessStartInfo(link.AbsoluteUri) { UseShellExecute = true });
            return "{}";
        }

        return null;
    }

    string HubAction(string id, string action, string encoded, byte[] data)
    {
        if(action=="events"||action=="cover"){
            var source=hub;
            if(source==null||!source.Granted(id,2))return null;
            var payload=action=="events"?Json4(new{events=ConsoleLibrary80.Read().events}):Art80(encoded);
            return source==hub&&source.Granted(id,2)?payload:null;
        }
        if (action == "inventory"){
            var source=hub;
            if(source==null||!source.Granted(id,1))return null;
            bool sound=source.Granted(id,4);
            var devices=Inventory511(sound);
            return source==hub&&source.Granted(id,sound?5:1)?Json4(devices):null;
        }
        if (action == "stats")
            return Stats60(report);
        if (action == "mix")
            return Mixer("");
        string value = Uri.UnescapeDataString(encoded);
        if (value.Length > 2048 || value.Contains("\0"))
            return null;
        if (action == "wake" && hub != null)
            return Json4(Wake.Detect(hub.WakeAddress));
        if (action == "sound52")return Sound52(value);
        if (action == "volume")
            return Mixer(value);
        if (action == "find")
            return Vibrate() ? "{}" : null;
        if (!IsHandleCreated || stop)
            return null;
        var requested = DateTime.UtcNow;
        var server = hub;
        var job = BeginInvoke((Func<string>)delegate
        {
            if ((DateTime.UtcNow - requested).TotalSeconds > 4 || inDialog || stop || hub == null || hub != server || !hub.Granted(id, HubServer.Permission(action)))
                return null;
            inDialog = true;
            try
            {
                if (action == "health")return Json4(new{version="8.0",checks=Health80()});
                if (action == "pad62")return MobilePad62(value);
                if (action == "theme62")return MobileLook62(value);
                if (action == "input52")return InputStudio52(id,value);
                if (action == "lights52")return Lights52(value,id);
                if (action == "mouse")
                    return Mouse4(id, value);
                if (action == "display" || action == "link" || action == "upload" || action == "download")
                    mouseEnd = DateTime.MinValue;
                if (action == "library")
                {
                    LoadLibrary();
                    return "{\"apps\":" + Json4(library) + ",\"windows\":" + Windows4("") + "}";
                }

                if (action == "open")
                    return OpenApp(value) ? "{}" : null;
                if (action == "switch")
                    return Windows4(value);
                if (action == "microphone")
                    return Json4(new { note = Mic(true) ? "Micrófono silenciado" : "Micrófono activo" });
                if (action == "discord")
                {
                    if (value != "mute" && value != "deaf")
                        return null;
                    if (Windows4("discord") == null)
                        return null;
                    int pid;
                    GetWindowThreadProcessId(GetForegroundWindow(), out pid);
                    using (var p = Process.GetProcessById(pid))
                        if (p.ProcessName != "Discord")
                            return null;
                    Keys4(17, 16, (byte)(value == "mute" ? 77 : 68));
                    return "{}";
                }

                if (action == "desktop")
                {
                    Keys4(91, 68);
                    return "{}";
                }

                if (action == "clip" || action == "record")
                {
                    Keys4(91, 18, (byte)(action == "clip" ? 71 : 82));
                    return Json4(new { note = "Atajo enviado a Game Bar" });
                }

                if (action == "obs")
                {
                    if (Process.GetProcessesByName("obs64").Length == 0 || !new[]
                    {
                        "1",
                        "2",
                        "3",
                        "4"
                    }.Contains(value))
                        return null;
                    Keys4(17, 18, (byte)(111 + int.Parse(value)));
                    return Json4(new { note = "Atajo de escena enviado a OBS" });
                }

                if (action == "automation")
                {
                    if (!Presets.Contains(value))
                        return null;
                    if (value == "console" && !hub.Granted(id, 2) || value == "night" && !hub.Granted(id, 4))
                        return null;
                    Profile4(value, true);
                    return "{}";
                }

                if (action == "smart")
                {
                    if (value == "mic" && !hub.Granted(id, 4))
                        return null;
                    return Signal(value) ? "{}" : null;
                }

                if (action == "rules")
                {
                    SaveRule(value);
                    return "{}";
                }

                if (action == "backup")
                    return Backup4();
                if (action == "displays")
                    return DisplayOptions("");
                if (action == "display" && value != "" && Confirm4("¿Aplicar este ajuste en el monitor principal?\n" + value))
                    return DisplayOptions(value);
                if (action == "arm" || action == "type" || action == "energy" || HubServer.Permission(action) == 8)
                    mouseEnd = DateTime.MinValue;
                if (action == "arm")
                {
                    if (value == "off")
                        return "{}";
                    if (!Confirm4("¿Permitir que el teléfono controle el ratón y el teclado durante cinco minutos? Cierra primero las ventanas sensibles."))
                        return null;
                    mouseOwner = id;
                    mouseEnd = DateTime.UtcNow.AddMinutes(5);
                    return "{}";
                }

                if (action == "type")
                {
                    if (value.Length == 0 || value.Length > 300 || value.Any(char.IsControl))
                        return null;
                    var target = GetForegroundWindow();
                    if (!Confirm4("¿Pegar este texto en la ventana activa?\n" + value) || target != GetForegroundWindow())
                        return null;
                    Clipboard.SetText(value);
                    Keys4(17, 86);
                    return "{}";
                }

                if (action == "energy")
                    return Power4(id, value);
                if (HubServer.Permission(action) == 8)
                    return Transfer(action, value, data);
                return null;
            }
            finally
            {
                inDialog = false;
            }
        });
        return (string)EndInvoke(job);
    }

    string Power4(string id, string value)
    {
        if (value == "cancel")
        {
            shutdownAt = DateTime.MinValue;
            return "{}";
        }

        int mins;
        if (int.TryParse(value, out mins) && mins > 0 && mins <= 240)
        {
            if (!Confirm4("¿Apagar el equipo en " + mins + " minutos? Guarda tu trabajo."))
                return null;
            shutdownOwner = id;
            shutdownAt = DateTime.UtcNow.AddMinutes(mins);
            return "{}";
        }

        var actions = new Dictionary<string, string>
        {
            {
                "sleep",
                "suspender"
            },
            {
                "off",
                "apagar"
            },
            {
                "restart",
                "reiniciar"
            }
        };
        if (!actions.ContainsKey(value) || !Confirm4("¿Quieres " + actions[value] + " la PC ahora? Guarda primero tu trabajo."))
            return null;
        shutdownAt = DateTime.MinValue;
        if (value == "sleep")
            return Application.SetSuspendState(PowerState.Suspend, false, false) ? "{}" : null;
        Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "shutdown.exe"), value == "off" ? "/s /t 0" : "/r /t 0") { UseShellExecute = false, CreateNoWindow = true });
        return "{}";
    }

    string Mouse4(string id, string value)
    {
        if (value == "status")
            return Json4(new {seconds = id == mouseOwner ? Math.Max(0,(int)(mouseEnd-DateTime.UtcNow).TotalSeconds) : 0});
        if (id != mouseOwner || DateTime.UtcNow >= mouseEnd || hubDialog != null)
            return null;
        int pid;
        GetWindowThreadProcessId(GetForegroundWindow(), out pid);
        if (pid == Process.GetCurrentProcess().Id)
            return null;
        if (value.StartsWith("key-", StringComparison.Ordinal))
            return Key5(value) ? "{}" : null;
        if (value == "wheelUp" || value == "wheelDown")
        {
            mouse_event(2048, 0, 0, value == "wheelUp" ? 120 : -120, UIntPtr.Zero);
            return "{}";
        }
        if (value == "left" || value == "right" || value == "middle")
        {
            uint flag = value == "left" ? 2u : value == "middle" ? 32u : 8u;
            mouse_event(flag, 0, 0, 0, UIntPtr.Zero);
            mouse_event(flag * 2, 0, 0, 0, UIntPtr.Zero);
        }
        else
        {
            int x, y;
            var parts = value.Split(',');
            if (parts.Length != 2 || !int.TryParse(parts[0], out x) || !int.TryParse(parts[1], out y) || x < -400 || x > 400 || y < -400 || y > 400)
                return null;
            mouse_event(1, x, y, 0, UIntPtr.Zero);
        }

        return "{}";
    }
}
