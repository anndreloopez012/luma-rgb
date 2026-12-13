using System;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Linq;

partial class Luz
{
    Form pcPanel;
    void OpenPanel()
    {
        if (pcPanel != null)
        {
            pcPanel.Activate();
            return;
        }

        mouseEnd = DateTime.MinValue;
        var f = new Form
        {
            Text = "Luma Hub 5.2.1",
            ClientSize = new Size(776, 534),
            StartPosition = FormStartPosition.CenterScreen,
            BackColor = bg,
            ForeColor = white,
            Font = new Font("Segoe UI", 10, FontStyle.Regular, GraphicsUnit.Point),
            Icon = Icon,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false
        };
        pcPanel = f;
        Action<Control, int, int, int, int> add = (control, x, y, w, h) =>
        {
            control.SetBounds(x, y, w, h);
            f.Controls.Add(control);
        };
        Func<string, int, int, int, int, Label> label = (text, x, y, w, h) =>
        {
            var l = new Label
            {
                Text = text,
                AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleLeft
            };
            add(l, x, y, w, h);
            return l;
        };
        Func<string, int, int, int, Action, Button> btn = (text, x, y, w, fn) =>
        {
            var b = new Button
            {
                Text = text,
                BackColor = card,
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat
            };
            b.FlatAppearance.BorderSize = 0;
            b.Click += delegate
            {
                try
                {
                    fn();
                }
                catch
                {
                    MessageBox.Show(f, "Función no disponible en este equipo.");
                }
            };
            add(b, x, y, w, 39);
            return b;
        };
        var banner = label("Luma Hub", 22, 12, 334, 45);
        btn("Editar Deck",371,15,182,EditDeck);
        banner.Font = new Font("Segoe UI", 17, FontStyle.Bold);
        btn("Conectar móvil", 566, 15, 186, ShowHub).BackColor = accent;
        var detail = label("Consultando el equipo…", 23, 61, 730, 52);
        detail.ForeColor = lav;
        label("MODOS", 23, 122, 350, 26).ForeColor = muted;
        var names = new[]
        {
            "Gaming",
            "Competitivo",
            "Programación",
            "Cine",
            "Nocturno",
            "Streaming",
            "Consola"
        };
        for (int i = 0; i < names.Length; i++)
        {
            int j = i;
            btn(names[i], 22 + 178 * (i % 2), 154 + 46 * (i / 2), 170, () => Profile4(Presets[j], true));
        }

        btn("Luces y zonas", 200, 292, 170, Reveal);
        label("LUZ REACTIVA", 22, 347, 345, 26).ForeColor = muted;
        var combo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor = card,
            ForeColor = white,
            FlatStyle = FlatStyle.Flat
        };
        combo.Items.AddRange(new[] { "Normal", "Temperatura GPU", "Micrófono", "Descarga", "Batería del mando", "Eventos del juego", "Bandas de música" });
        combo.SelectedIndex = Math.Max(0, Array.IndexOf(Signals, smart));
        add(combo, 22, 388, 212, 36);
        btn("Aplicar", 242, 380, 128, () => Signal(Signals[combo.SelectedIndex]));
        var cancel = btn("Cancelar apagado", 22, 469, 348, () => shutdownAt = DateTime.MinValue);
        label("BIBLIOTECA", 395, 122, 351, 26).ForeColor = muted;
        var search = new TextBox
        {
            BackColor = card,
            ForeColor = white,
            BorderStyle = BorderStyle.FixedSingle
        };
        add(search, 396, 155, 356, 29);
        var list = new ListBox
        {
            BackColor = card,
            ForeColor = white,
            BorderStyle = BorderStyle.None,
            IntegralHeight = false,
            DisplayMember = "name"
        };
        add(list, 396, 192, 356, 264);
        Action refresh = () =>
        {
            list.DataSource = library.Where(x => x.name.IndexOf(search.Text, StringComparison.CurrentCultureIgnoreCase) >= 0).OrderBy(x => x.name).ToList();
        };
        Action launch = () =>
        {
            var x = list.SelectedItem as Shortcut;
            if (x != null)
                OpenApp(x.id);
        };
        search.TextChanged += delegate
        {
            refresh();
        };
        var open = btn("Abrir", 396, 469, 174, launch);
        open.BackColor = accent;
        list.DoubleClick += delegate
        {
            open.PerformClick();
        };
        f.AcceptButton = open;
        btn("Actualizar", 578, 469, 174, () =>
        {
            LoadLibrary();
            refresh();
        });
        var pulse = new Timer
        {
            Interval = 1200
        };
        pulse.Tick += delegate
        {
            var v = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(report);
            Func<string, string, string> metric = (k, u) => v.ContainsKey(k) ? v[k] + u : "—";
            banner.Text = gameTitle == "" ? "Luma Hub" : gameTitle + "   " + metric("time", "");
            detail.Text = "CPU  " + metric("cpu", " %") + "      GPU  " + metric("gpu", " %") + "     " + metric("gpuTemp", " °C") + "      RAM  " + metric("ram", " GB") + "      FPS  " + metric("fps", "") + "\n" + metric("pad", "") + "      " + metric("watts", " W") + "     " + (preset == "" ? "" : preset);
            cancel.Visible = shutdownAt != DateTime.MinValue;
            if (cancel.Visible)
                cancel.Text = "Cancelar apagado · " + Math.Ceiling((shutdownAt - DateTime.UtcNow).TotalMinutes) + " min";
        };
        f.FormClosed += delegate
        {
            pulse.Dispose();
            pcPanel = null;
        };
        try
        {
            LoadLibrary();
            refresh();
        }
        catch
        {
            refresh();
        }

        cancel.Visible = false;
        Window53(f);Picker52(f,combo);f.Show();
        pulse.Start();
    }
}
