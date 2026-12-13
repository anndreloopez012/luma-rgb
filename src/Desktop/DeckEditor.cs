using System;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.Collections.Generic;

partial class Luz
{
    static int DeckGlyph(string id)
    {
        switch (id)
        {
            case "mic":
                return 0xe720;
            case "mute":
            case "silent":
                return 0xe74f;
            case "capture":
                return 0xe722;
            case "discord":
                return 0xe8bd;
            case "console":
                return 0xe80f;
            case "xbox":
            case "games":
            case "game":
                return 0xe7fc;
            case "down":
                return 0xe738;
            case "play":
                return 0xe768;
            case "up":
                return 0xe710;
            case "lights":
                return 0xe793;
            case "monitor":
                return 0xe9d9;
            case "record":
                return 0xe7c8;
            case "next":
                return 0xe893;
            case "previous":
                return 0xe892;
            case "spotify":
                return 0xe8d6;
            case "mix":
            case "tools":
                return 0xe713;
            default:
                return 0xe8a7;
        }
    }

    void DeckFace(Button cell, Graphics canvas, HubServer.PadKey item, bool active)
    {
        canvas.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        canvas.Clear(bg);
        var rect = cell.ClientRectangle;
        var tints = new[]
        {
            0xcab5ff,
            0x66e1da,
            0x8ec1ff,
            0xffa1cf,
            0xffcd80,
            0x99e58d,
            0xc7cada
        };
        Color tint = item == null ? muted : C(tints[item.tone]);
        using (var shape = Round(2, 2, rect.Width - 5, rect.Height - 5, 14))
        using (var fill = new System.Drawing.Drawing2D.LinearGradientBrush(rect, item==null?card:Color.FromArgb(48+tint.R/5,43+tint.G/5,62+tint.B/5), C(0x141728), 90f))
        using (var border = new Pen(active || cell.Focused ? tint : C(0x363747), active ? 2 : 1))
        {
            canvas.FillPath(fill, shape);
            canvas.DrawPath(border, shape);
            if(item!=null)using(var light=new Pen(tint,3))canvas.DrawLine(light,rect.Width/3,4,rect.Width*2/3,4);
        }

        var fmt = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
        if (item == null)
        {
            TextRenderer.DrawText(canvas, "＋", cell.Font, rect, muted, fmt);
            return;
        }

        using (var glyph = new Font("Segoe MDL2 Assets", rect.Height < 75 ? 16 : 21, FontStyle.Regular, GraphicsUnit.Pixel))
        {
            TextRenderer.DrawText(canvas, ((char)DeckGlyph(item.id)).ToString(), glyph, new Rectangle(0, 4, rect.Width, rect.Height - 28), tint, fmt);
        }

        Title54(canvas,item.title,new Rectangle(4,rect.Height/2,rect.Width-8,rect.Height/2-5),rect.Width<125?12:14,white,true);
    }

    async void EditDeck()
    {
        if(!Start57(2))return;
        var server = hub;
        var devices = server == null ? new HubServer.Phone[0] : server.Devices;
        if (devices.Length == 0)
        {
            MessageBox.Show("Vincula un móvil desde Conectar móvil para editar su panel.", "Luma Deck");
            return;
        }

        mouseEnd = DateTime.MinValue;
        try
        {
            LoadLibrary();
        }
        catch
        {
        }

        using (var f = new Form
        {
            Text = "Luma Deck · Editor",
            ClientSize = new Size(900, 646),
            StartPosition = FormStartPosition.CenterScreen,
            BackColor = bg,
            ForeColor = white,
            Font = new Font("Segoe UI", 14, FontStyle.Regular, GraphicsUnit.Pixel),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            Icon = Icon
        }

        )
        {
            Action<Control, int, int, int, int> put = (c, x, y, w, h) =>
            {
                c.SetBounds(x, y, w, h);
                f.Controls.Add(c);
            };
            Func<string, int, int, int, Label> label = (s, x, y, w) =>
            {
                var l = new Label
                {
                    Text = s,
                    ForeColor = muted,
                    AutoEllipsis = true,
                    TextAlign = ContentAlignment.MiddleLeft
                };
                put(l, x, y, w, 32);
                return l;
            };
            Func<int, int, int, ComboBox> combo = (x, y, w) =>
            {
                var c = new ComboBox
                {
                    BackColor = card,
                    ForeColor = white,
                    FlatStyle = FlatStyle.Flat,
                    DropDownStyle = ComboBoxStyle.DropDownList
                };
                c.DrawMode = DrawMode.OwnerDrawFixed;
                c.ItemHeight = 23;
                c.DrawItem += (sender, e) =>
                {
                    if (e.Index < 0)
                        return;
                    var color = (e.State & DrawItemState.Selected) != 0 && c.DroppedDown ? accent : card;
                    using (var b = new SolidBrush(color))
                        e.Graphics.FillRectangle(b, e.Bounds);
                    TextRenderer.DrawText(e.Graphics, c.GetItemText(c.Items[e.Index]), c.Font, e.Bounds, white, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                };
                put(c, x, y, w, 32);
                Picker52(f,c);
                return c;
            };
            Func<string, int, int, int, Button> btn = (s, x, y, w) =>
            {
                var b = new Button
                {
                    Text = s,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = card,
                    Cursor = Cursors.Hand
                };
                b.FlatAppearance.BorderSize = 0;
                put(b, x, y, w, 36);
                return b;
            };
            var heading = label("Luma Deck", 76, 16, 172);
            heading.ForeColor = white;
            heading.Font = new Font("Segoe UI", 23, FontStyle.Bold, GraphicsUnit.Pixel);
            var phone = combo(256, 20, 314);
            phone.Items.AddRange(devices);
            phone.SelectedIndex = 0;
            var save = btn("Guardar en el móvil", 654, 15, 226);
            save.BackColor = accent;
            var choose = combo(24, 84, 222);
            var game = btn("+ Juego", 255, 80, 142);
            label("Columnas", 408, 81, 89);
            var cols = combo(495, 84, 60);
            cols.Items.AddRange(new object[] { 2, 3, 4, 5 });
            label("Filas", 575, 81, 55);
            var rows = combo(623, 84, 60);
            rows.Items.AddRange(new object[] { 2, 3, 4, 5, 6 });
            var prev = btn("‹", 706, 80, 46);
            var pages = label("", 758, 82, 66);
            var next = btn("›", 832, 80, 48);
            var board = new Panel
            {
                BackColor = bg
            };
            put(board, 20, 137, 530, 420);
            label("ACCIÓN", 574, 127, 290);
            var actions = combo(574, 159, 306);
            var catalog = new Dictionary<string, string>(HubServer.Commands);
            foreach (var app in library)
                catalog["app" + app.id] = app.name;
            string[] ids = catalog.Keys.OrderBy(k => catalog[k]).ToArray();
            actions.Items.AddRange(ids.Select(x => catalog[x]).ToArray());
            label("TEXTO DEL BOTÓN", 574, 195, 300);
            var title = new TextBox
            {
                MaxLength = 60,
                BackColor = card,
                ForeColor = white,
                BorderStyle = BorderStyle.FixedSingle
            };
            put(title, 574, 229, 306, 29);
            var tones = combo(574, 268, 306);
            tones.Items.AddRange(new[] { "Violeta", "Turquesa", "Azul", "Rosa", "Ámbar", "Verde", "Gris" });
            var clear = btn("Vaciar", 574, 309, 78);
            var more = btn("Secuencia", 660, 309, 112);
            var apply = btn("Asignar", 780, 309, 100);
            apply.BackColor = accent;
            label("FAVORITOS · ORDEN", 574, 356, 304);
            var favorites = new ListBox
            {
                BackColor = card,
                ForeColor = white,
                IntegralHeight = false,
                BorderStyle = BorderStyle.None
            };
            put(favorites, 574, 390, 306, 111);
            var up = btn("↑", 574, 511, 51);
            var down = btn("↓", 632, 511, 51);
            var add = btn("Añadir", 690, 511, 88);
            var drop = btn("Quitar", 785, 511, 95);
            var apps = combo(574, 556, 306);
            apps.Items.AddRange(library.Select(x => x.name).ToArray());
            if (apps.Items.Count > 0)
                apps.SelectedIndex = 0;
            label("Elige una casilla y asigna una acción. Arrastra para intercambiar.", 24, 562, 530);
            var info = label("Los cambios se aplican al guardar.", 24, 601, 852);
            info.ForeColor = lav;
            int index = 0, page = 0, selected = 0;
            bool loading = false, dirty = false, preview=false;
            Action showDraft=()=>{
                if(loading||actions.SelectedIndex<0||tones.SelectedIndex<0)return;
                preview=true;
                board.Invalidate(true);
                info.Text="Vista previa de la tecla "+(selected+1)+"   ·   Pulsa Asignar y luego Guardar en el móvil.";
            };
            title.TextChanged+=delegate{showDraft();};
            tones.SelectedIndexChanged+=delegate{showDraft();};
            HubServer.Layout layout = null;
            HubServer.Pad pad = null;
            var colors = new[]
            {
                0x393055,
                0x1b3e43,
                0x22375a,
                0x4d2944,
                0x493621,
                0x223e34,
                0x303240
            };
            Action changed = () =>
            {
                dirty = true;
                info.Text = "Cambios sin guardar";
            };
            Action<int> showFav = i =>
            {
                favorites.Items.Clear();
                foreach (var id in layout.favorites)
                    favorites.Items.Add(catalog.ContainsKey("app" + id) ? catalog["app" + id] : id);
                if (i >= 0 && i < favorites.Items.Count)
                    favorites.SelectedIndex = i;
            };
            Action render = null;
            render = () =>
            {
                loading = true;
                cols.SelectedItem = pad.cols;
                rows.SelectedItem = pad.rows;
                int count = pad.cols * pad.rows;
                page = Math.Max(0, Math.Min(page, 89 / count));
                int start = page * count;
                if (selected < start || selected >= Math.Min(start + count, 90))
                    selected = start;
                pages.Text = (page + 1) + " / " + Math.Max(page + 1, (pad.keys.Count + count - 1) / count);
                prev.Enabled = page > 0;
                next.Enabled = start + count < 90;
                next.Text = start + count >= pad.keys.Count ? "+" : "›";
                board.SuspendLayout();
                while (board.Controls.Count > 0)
                    board.Controls[0].Dispose();
                int w = board.Width / pad.cols, h = board.Height / pad.rows;
                for (int i = 0; i < count && i + start < 90; i++)
                {
                    int at = start + i;
                    var key = at < pad.keys.Count ? pad.keys[at] : null;
                    var cell = new Button
                    {
                        Text = key == null ? "+" : key.title,
                        FlatStyle = FlatStyle.Flat,
                        BackColor = key == null ? card : C(colors[key.tone]),
                        ForeColor = key == null ? muted : white,
                        AllowDrop = true,
                        AutoEllipsis = true,
                        Cursor = Cursors.Hand,
                        UseMnemonic = false
                    };
                    cell.FlatAppearance.BorderSize = 0;
                    cell.Paint += (sender, e) =>{
                        var face=key;
                        if(at==selected&&preview&&actions.SelectedIndex>=0&&tones.SelectedIndex>=0)
                            face=new HubServer.PadKey{id=ids[actions.SelectedIndex],title=String.IsNullOrWhiteSpace(title.Text)?actions.Text:title.Text.Trim(),tone=tones.SelectedIndex};
                        DeckFace(cell,e.Graphics,face,at==selected);
                    };
                    cell.SetBounds(i % pad.cols * w + 4, i / pad.cols * h + 4, w - 8, h - 8);
                    board.Controls.Add(cell);
                    Point origin = Point.Empty;
                    cell.MouseDown += (s, e) =>
                    {
                        origin = e.Location;
                    };
                    cell.MouseMove += (s, e) =>
                    {
                        if (e.Button == MouseButtons.Left && key != null && (Math.Abs(e.X - origin.X) + Math.Abs(e.Y - origin.Y)) > 9)
                            cell.DoDragDrop(at, DragDropEffects.Move);
                    };
                    cell.DragEnter += (s, e) =>
                    {
                        if (e.Data.GetDataPresent(typeof(int)))
                            e.Effect = DragDropEffects.Move;
                    };
                    cell.DragDrop += (s, e) =>
                    {
                        int src = (int)e.Data.GetData(typeof(int));
                        if (src < 0 || src >= pad.keys.Count)
                            return;
                        while (pad.keys.Count <= at)
                            pad.keys.Add(null);
                        var tmp = pad.keys[src];
                        pad.keys[src] = pad.keys[at];
                        pad.keys[at] = tmp;
                        selected = at;
                        changed();
                        render();
                    };
                    cell.Click += delegate
                    {
                        selected = at;
                        render();
                    };
                }

                board.ResumeLayout();
                if(preview&&info.Text.StartsWith("Vista previa"))info.Text=dirty?"Cambios sin guardar":"Elige una tecla para editarla.";
                preview=false;
                var current = selected < pad.keys.Count ? pad.keys[selected] : null;
                actions.SelectedIndex = current == null ? 0 : Array.IndexOf(ids, current.id);
                title.Text = current == null ? actions.Text : current.title;
                tones.SelectedIndex = current == null ? 0 : current.tone;
                loading = false;
            };
            Action load = () =>
            {
                layout = server.ReadLayout(devices[index].Id);
                if (layout == null)
                {
                    f.Close();
                    return;
                }

                loading = true;
                choose.Items.Clear();
                choose.Items.AddRange(layout.panels.Select(p => p.name == "home" ? "General" : p.name).ToArray());
                choose.SelectedIndex = 0;
                pad = layout.panels[0];
                page = selected = 0;
                showFav(0);
                dirty = false;
                render();
            };
            Func<bool> discard = () => !dirty || MessageBox.Show(f, "¿Descartar los cambios sin guardar?", "Luma Deck", MessageBoxButtons.YesNo) == DialogResult.Yes;
            phone.SelectedIndexChanged += delegate
            {
                if (loading || phone.SelectedIndex == index)
                    return;
                if (!discard())
                {
                    phone.SelectedIndex = index;
                    return;
                }

                index = phone.SelectedIndex;
                load();
            };
            choose.SelectedIndexChanged += delegate
            {
                if (loading || choose.SelectedIndex < 0)
                    return;
                pad = layout.panels[choose.SelectedIndex];
                page = selected = 0;
                render();
            };
            game.Click += delegate
            {
                string name = gameTitle;
                using (var pick = new OpenFileDialog
                {
                    Title = "Selecciona el ejecutable del juego para crear su panel",
                    Filter = "Juego (*.exe)|*.exe"
                }

                )
                {
                    if (name == "")
                    {
                        if (pick.ShowDialog(f) != DialogResult.OK)
                            return;
                        name = System.IO.Path.GetFileNameWithoutExtension(pick.FileName);
                    }
                }

                int pos = layout.panels.FindIndex(p => p.name.Equals(name, StringComparison.OrdinalIgnoreCase));
                if (pos < 0)
                {
                    if (layout.panels.Count >= 32 || name.Length > 96)
                    {
                        info.Text = "Límite de paneles o nombre demasiado largo.";
                        return;
                    }

                    pos = layout.panels.Count;
                    layout.panels.Add(HubServer.DefaultPad(name));
                    choose.Items.Add(name);
                    changed();
                }

                choose.SelectedIndex = pos;
            };
            EventHandler resize = delegate
            {
                if (loading)
                    return;
                pad.cols = (int)cols.SelectedItem;
                pad.rows = (int)rows.SelectedItem;
                page = selected / (pad.cols * pad.rows);
                changed();
                render();
            };
            cols.SelectedIndexChanged += resize;
            rows.SelectedIndexChanged += resize;
            actions.SelectedIndexChanged += delegate
            {
                if (!loading)
                    {title.Text = actions.Text;showDraft();}
            };
            prev.Click += delegate
            {
                page--;
                render();
            };
            next.Click += delegate
            {
                page++;
                render();
            };
            apply.Click += delegate
            {
                if (actions.SelectedIndex < 0)
                    return;
                while (pad.keys.Count <= selected)
                    pad.keys.Add(null);
                var old = pad.keys[selected];
                pad.keys[selected] = new HubServer.PadKey
                {
                    id = ids[actions.SelectedIndex],
                    title = title.Text.Trim() == "" ? actions.Text.Substring(0, Math.Min(60, actions.Text.Length)) : title.Text.Trim(),
                    tone = tones.SelectedIndex,
                    badge = old == null ? null : old.badge,
                    hold = old == null ? null : old.hold,
                    alternate = old == null ? null : old.alternate,
                    steps = old == null ? null : old.steps,
                    folder = old == null || old.id != ids[actions.SelectedIndex] ? null : old.folder
                };
                changed();
                render();
            };
            more.Click += async delegate
            {
                var key5 = selected >= 0 && selected < pad.keys.Count ? pad.keys[selected] : null;
                if (key5 == null) { MessageBox.Show(f, "Asigna primero la acción principal."); return; }
                if (await EditSequence(f, key5, catalog, layout, pad)) { changed(); render(); }
            };
            clear.Click += delegate
            {
                if (selected < pad.keys.Count)
                {
                    pad.keys[selected] = null;
                    changed();
                    render();
                }
            };
            Action<int> move = delta =>
            {
                int i = favorites.SelectedIndex, j = i + delta;
                if (i < 0 || j < 0 || j >= layout.favorites.Count)
                    return;
                var id = layout.favorites[i];
                layout.favorites.RemoveAt(i);
                layout.favorites.Insert(j, id);
                showFav(j);
                changed();
            };
            up.Click += delegate
            {
                move(-1);
            };
            down.Click += delegate
            {
                move(1);
            };
            drop.Click += delegate
            {
                int i = favorites.SelectedIndex;
                if (i < 0)
                    return;
                layout.favorites.RemoveAt(i);
                showFav(Math.Min(i, layout.favorites.Count - 1));
                changed();
            };
            add.Click += delegate
            {
                if (apps.SelectedIndex < 0)
                    return;
                var id = library[apps.SelectedIndex].id;
                if (!layout.favorites.Contains(id))
                {
                    layout.favorites.Add(id);
                    changed();
                }

                showFav(layout.favorites.IndexOf(id));
            };
            save.Click += delegate
            {
                try
                {
                    if(preview){info.Text="Pulsa Asignar antes de guardar esta tecla.";return;}
                    int result = server.WriteLayout(devices[index].Id, layout);
                    if (result == 200)
                    {
                        dirty = false;
                        info.Text = "Guardado. El móvil se actualiza automáticamente.";
                        return;
                    }

                    if (result == 409 && MessageBox.Show(f, "El móvil hizo cambios. ¿Recargar su versión y descartar esta edición?", "Luma Deck", MessageBoxButtons.YesNo) == DialogResult.Yes)
                    {
                        load();
                        info.Text = "Versión del móvil cargada.";
                        return;
                    }

                    info.Text = "No se guardó. Revisa la vinculación y el tamaño del panel.";
                }
                catch
                {
                    info.Text = "No se pudo guardar la configuración.";
                }
            };
            f.FormClosing += (s, e) =>
            {
                if (!discard())
                    e.Cancel = true;
            };
            load();
            Window53(f);Band56(f,209,32,34,0x8dccff);Decor55(f,8,21,8,48);Plaque55(f,560,122,333,230,0xab93ff);Plaque55(f,560,356,333,240,0x72d6ff);List55(favorites,6,37);
            if (layout != null)
                if(standalone57)f.ShowDialog();else await Page57(f,2);
        }
    }
}
