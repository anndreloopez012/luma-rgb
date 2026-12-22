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

    void DeckFace(Button cell, Graphics canvas, HubServer.PadKey item, bool active,Rectangle? projected=null)
    {
        canvas.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        if(!projected.HasValue)canvas.Clear(bg);
        var rect = projected??cell.ClientRectangle;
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
        using (var fill = new System.Drawing.Drawing2D.LinearGradientBrush(rect, item==null?card:Color.FromArgb(22+tint.R/9,25+tint.G/9,42+tint.B/9), C(0x101523), 50f))
        using (var border = new Pen(active || (!projected.HasValue&&cell.Focused) ? tint : C(0x363747), active ? 2 : 1))
        {
            canvas.FillPath(fill, shape);
            canvas.DrawPath(border, shape);
            if(item!=null){
                var state=canvas.Save();
                canvas.SetClip(shape);
                var aura=new Rectangle(rect.Width/3,-rect.Height*2/3,rect.Width,rect.Height*3/2);
                using(var circle=new System.Drawing.Drawing2D.GraphicsPath()){
                    circle.AddEllipse(aura);
                    using(var wash=new System.Drawing.Drawing2D.PathGradientBrush(circle)){
                        wash.CenterColor=A(!projected.HasValue&&cell.ClientRectangle.Contains(cell.PointToClient(Cursor.Position))?85:39,tint);
                        wash.SurroundColors=new[]{A(0,tint)};canvas.FillPath(wash,circle);
                    }
                }
                if(string.IsNullOrEmpty(item.metric))using(var light=new Pen(tint,2))canvas.DrawLine(light,rect.Width/2-11,8,rect.Width/2+11,8);
                canvas.Restore(state);
            }
        }

        var fmt = TextFormatFlags.PreserveGraphicsTranslateTransform | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
        if (item == null)
        {
            TextRenderer.DrawText(canvas, "＋", cell.Font, rect, muted, fmt);
            return;
        }

        if(!string.IsNullOrEmpty(item.metric)&&HubServer.Indicators57.ContainsKey(item.metric)){
            Readout57(canvas,rect,item,tint);return;
        }
        var icon102=String.IsNullOrWhiteSpace(item.badge)?DeckIcon102(item.id):null;
        if(icon102!=null){
            int size=Math.Min(78,Math.Min(rect.Width-20,Math.Max(19,rect.Height/2-13)));
            int y=13+Math.Max(0,(rect.Height/2-12-size)/2);
            AppImage102(canvas,icon102,new Rectangle((rect.Width-size)/2,y,size,size));
        }
        else if(!string.IsNullOrWhiteSpace(item.badge))
            Title54(canvas,item.badge,new Rectangle(5,6,rect.Width-10,rect.Height/2-6),18,tint,true);
        else using (var glyph = new Font("Segoe MDL2 Assets", rect.Height < 75 ? 16 : 21, FontStyle.Regular, GraphicsUnit.Pixel))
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
        devices=devices.Concat(new[]{new HubServer.Phone{Name="Esta PC",Id="local"}}).ToArray();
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
            ClientSize = new Size(900, 600),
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
            Func<int, int, int, bool, ComboBox> makeCombo = (x, y, w, useIcons) =>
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
                if(useIcons)c.Visible=false;else Picker52(f,c);
                return c;
            };
            Func<int,int,int,ComboBox> combo=(x,y,w)=>makeCombo(x,y,w,false);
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
            var heading = label("Deck", 70, 16, 64);
            heading.ForeColor = white;
            heading.Font = new Font("Segoe UI", 23, FontStyle.Bold, GraphicsUnit.Pixel);
            var sofa=btn("Consola",148,15,111);sofa.BackColor=C(0x28557c);
            var phone = combo(270, 20, 247);
            phone.Items.AddRange(devices);
            phone.SelectedIndex = 0;
            var gallery=btn("Widgets",532,15,138);
            gallery.BackColor=C(0x205653);
            var save = btn("Guardar en el móvil", 684, 15, 196);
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
            var pages = label("", 758, 82, 66);Info57(pages,()=>pages.AccessibleDescription??pages.Text);
            var next = btn("›", 832, 80, 48);
            var board = new Panel
            {
                BackColor = bg
            };
            put(board, 18, 128, 530, 412);
            board.AutoScroll=true;
            var tabKey=btn("Tecla 01",574,138,147);
            var tabFav=btn("Favoritos",729,138,151);
            int startKey=f.Controls.Count;
            label("MOSTRAR EN LA TECLA",574,184,306);
            var display=combo(574,215,306);
            display.Name="Widget57";
            var signals=new[]{""}.Concat(HubServer.Indicators57.Keys).ToArray();
            display.Items.Add("Icono de la acción");
            foreach(string token in signals.Skip(1))display.Items.Add("Widget  ·  "+HubServer.Indicators57[token]);
            label("AL PULSAR", 574, 251, 306);
            var actions = makeCombo(574, 282, 306,true);
            // Keep the aliases and selection indexes stable if the phone reloads its library.
            var snapshot102=library.ToArray();
            var apps102=snapshot102.GroupBy(a=>a.id).ToDictionary(g=>g.Key,g=>g.First());
            var catalog = new Dictionary<string, string>(HubServer.Commands);
            foreach(var cmd in HubServer.Commands.Keys)
                if(NamedApp152(cmd)&&!apps102.ContainsKey(cmd))catalog.Remove(cmd);
            foreach (var app in snapshot102)
                catalog["app" + app.id] = app.name;
            string[] ids = catalog.Keys.OrderBy(k => catalog[k]).ToArray();
            actions.Items.AddRange(ids.Select(x => catalog[x]).ToArray());
            bool manual102=false;
            DeckPicker102(f,actions,"Acción de la tecla",i=>ids[i],apps102,false,()=>manual102=true);
            label("NOMBRE VISIBLE", 574, 317, 300);
            var title = new TextBox
            {
                MaxLength = 60,
                BackColor = card,
                ForeColor = white,
                BorderStyle = BorderStyle.FixedSingle
            };
            put(title, 574, 348, 306, 29);
            label("COLOR",574,382,306);
            var tones = combo(574, 414, 306);
            tones.Items.AddRange(new[] { "Violeta", "Turquesa", "Azul", "Rosa", "Ámbar", "Verde", "Gris" });
            var size58=btn("Tamaño   1 × 1",574,450,180);
            var move58=btn("Mover",762,450,118);
            size58.BackColor=C(0x24454e);
            var clear = btn("Vaciar", 574, 494, 78);
            var more = btn("Secuencia", 660, 494, 112);
            var apply = btn("Asignar", 780, 494, 100);
            apply.BackColor = accent;
            var keyControls=f.Controls.Cast<Control>().Skip(startKey).Where(c=>!(c is ComboBox)).ToArray();
            int startFav=f.Controls.Count;
            label("ORDEN EN LA BIBLIOTECA",574,187,305);
            var favorites = new ListBox
            {
                BackColor = card,
                ForeColor = white,
                IntegralHeight = false,
                BorderStyle = BorderStyle.None
            };
            put(favorites, 574, 222, 306, 178);
            var up = btn("↑", 574, 410, 51);
            var down = btn("↓", 632, 410, 51);
            var add = btn("Añadir", 690, 410, 88);
            var drop = btn("Quitar", 785, 410, 95);
            var apps = makeCombo(574, 476, 306,true);
            apps.Items.AddRange(snapshot102.Select(x => x.name).ToArray());
            DeckPicker102(f,apps,"Añadir a favoritos",i=>"app"+snapshot102[i].id,apps102,true,null);
            if (apps.Items.Count > 0)
                apps.SelectedIndex = 0;
            var favControls=f.Controls.Cast<Control>().Skip(startFav).Where(c=>!(c is ComboBox)).ToArray();
            Action<bool> side=fav=>{
                foreach(var c in keyControls)c.Visible=!fav;
                foreach(var c in favControls)c.Visible=fav;
                tabKey.BackColor=fav?card:accent;tabFav.BackColor=fav?accent:card;
            };
            tabKey.Click+=delegate{side(false);};tabFav.Click+=delegate{side(true);};side(false);
            var info = label("Arrastra el centro para mover o una esquina para cambiar el tamaño.",24,553,513);
            var manage=btn("Organizar",541,550,111);manage.BackColor=C(0x314978);
            var undo59=btn("Deshacer",661,550,106);
            undo59.Visible=false;
            var redo60=btn("Rehacer",775,550,105);redo60.Visible=false;
            History60 log=null;Action<bool> step60=null;
            info.ForeColor = lav;
            int index = 0, page = 0, selected = 0;
            int wide=1,tall=1,moving=-1;
            bool sizing=false;
            Func<HubServer.PadKey> draft58=()=>null;
            Action render=null;
            bool loading = false, dirty = false, preview=false;
            HubServer.Layout layout = null;
            HubServer.Pad pad = null;
            undo59.Click+=delegate{if(!preview&&log!=null&&log.Undo)step60(false);};
            redo60.Click+=delegate{if(!preview&&log!=null&&log.Redo)step60(true);};
            Action showDraft=()=>{
                if(loading||actions.SelectedIndex<0||tones.SelectedIndex<0)return;
                if(moving>=0){moving=-1;move58.Text="Mover";}
                preview=true;undo59.Visible=redo60.Visible=false;clear.Text="Deshacer";
                board.Invalidate(true);
                info.Text="Vista previa de la tecla "+(selected+1)+"   ·   Pulsa Asignar y luego Guardar.";
            };
            Func<string> metric57=()=>display.SelectedIndex>0?signals[display.SelectedIndex]:"";
            display.SelectedIndexChanged+=delegate{
                if(loading)return;
                if(display.SelectedIndex>0){
                    bool empty=pad==null||selected>=pad.keys.Count||pad.keys[selected]==null;
                    if(empty&&!manual102){
                        int chosen=Array.IndexOf(ids,DefaultAction102(metric57()));
                        actions.SelectedIndex=chosen>=0?chosen:Array.IndexOf(ids,"monitor");
                    }
                    title.Text=HubServer.Indicators57[metric57()];
                }else title.Text=actions.Text;
                showDraft();
            };
            title.TextChanged+=delegate{showDraft();};
            tones.SelectedIndexChanged+=delegate{showDraft();};
            gallery.Click+=async delegate{
                var choice=await Catalog57(f,selected);
                if(string.IsNullOrEmpty(choice)||f.IsDisposed||pad==null)return;
                display.SelectedIndex=Array.IndexOf(signals,choice);
                tones.SelectedIndex=tones57[Group57(choice)];
                showDraft();
            };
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
            Action record=()=>{
                dirty=log.Dirty;undo59.Visible=log.Undo;redo60.Visible=log.Redo;
                try{log.Store();info.Text=dirty?"Borrador local guardado   ·   Pendiente de aplicar":"Sin cambios pendientes";}
                catch{info.Text="No se guardó el borrador. Guarda antes de salir."; }
            };
            Action changed=()=>{log.Push(layout);record();};
            FavoriteRows102(favorites,i=>layout!=null&&i<layout.favorites.Count?"app"+layout.favorites[i]:"");
            Action<int> showFav = i =>
            {
                favorites.Items.Clear();
                foreach (var id in layout.favorites)
                    favorites.Items.Add(catalog.ContainsKey("app" + id) ? catalog["app" + id] : id);
                if (i >= 0 && i < favorites.Items.Count)
                    favorites.SelectedIndex = i;
            };
            draft58=()=>{
                if(actions.SelectedIndex<0||tones.SelectedIndex<0)return null;
                var old=selected<pad.keys.Count?pad.keys[selected]:null;
                return new HubServer.PadKey{
                    wide=wide,tall=tall,metric=metric57(),id=ids[actions.SelectedIndex],
                    title=title.Text.Trim()==""?actions.Text.Substring(0,Math.Min(60,actions.Text.Length)):title.Text.Trim(),
                    tone=tones.SelectedIndex,badge=old==null?null:old.badge,
                    hold=old==null?null:old.hold,alternate=old==null?null:old.alternate,
                    steps=old==null?null:old.steps,folder=old==null||old.id!=ids[actions.SelectedIndex]?null:old.folder
                };
            };
            Action<int,int> place58=(from,to)=>{
                moving=-1;
                var item=pad.keys[from];
                int anchor=HubServer.Anchor58(pad,to,HubServer.Width58(item),HubServer.Height58(item));
                var arranged=HubServer.Arrange58(pad,from,anchor,item);
                if(arranged==null){render();info.Text="No hay espacio para mover la tecla. Prueba otra posición.";return;}
                pad.keys=arranged;selected=anchor;side(false);changed();render();
            };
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
                undo59.Visible=log.Undo&&!sizing;redo60.Visible=log.Redo&&!sizing;
                var matrix=pad.keys;
                var current=selected<pad.keys.Count?pad.keys[selected]:null;
                int focus=selected;
                if(!sizing&&current==null){
                    for(int j=start;j<selected;j++){
                        if(j<matrix.Count&&matrix[j]!=null&&HubServer.Slots58(pad,j,matrix[j]).Contains(selected)){
                            selected=focus=j;current=matrix[j];break;
                        }
                    }
                }
                if(sizing){
                    focus=HubServer.Anchor58(pad,selected,wide,tall);
                    matrix=HubServer.Arrange58(pad,selected,focus,draft58());
                    if(matrix==null){loading=false;info.Text="No cabe en el panel. Prueba un tamaño menor.";return;}
                }else{
                    wide=HubServer.Width58(current);tall=HubServer.Height58(current);
                    preview=false;clear.Text="Vaciar";
                }
                size58.Text="Tamaño    "+wide+" × "+tall+"    ▾";
                move58.Text=moving<0?"Mover":"Cancelar";
                move58.Enabled=moving>=0||current!=null;
                pages.Text = (page + 1) + " / " + Math.Max(Math.Max(page + 1,Pages60(pad)),(matrix.Count + count - 1) / count);
                pages.AccessibleDescription=PageLabel60(pad,page);
                prev.Enabled = page > 0;
                next.Enabled = start + count < 90;
                next.Text = page+1>=Pages60(pad) ? "+" : "›";
                board.SuspendLayout();
                while (board.Controls.Count > 0)
                    board.Controls[0].Dispose();
                board.AutoScrollPosition=Point.Empty;
                int h=board.Height/pad.rows;
                int narrow=(board.Width-SystemInformation.VerticalScrollBarWidth)/pad.cols-24;
                using(var type=new Font("Segoe UI Semibold",12,GraphicsUnit.Pixel))
                    foreach(var key57 in matrix.Skip(start).Take(count).Where(k=>k!=null))
                        h=Math.Max(h,2*Row57(key57.title,narrow,type,0)+4);
                int w = (board.Width-(h*pad.rows>board.Height?SystemInformation.VerticalScrollBarWidth:0))/pad.cols;
                HubServer.Direct59 plan59=null;
                Canvas59 layer59=null;
                int lastDX=999,lastDY=999;
                string prior59=null;
                var hidden58=new HashSet<int>();
                Control focus58=null;
                for (int i = 0; i < count && i + start < 90; i++)
                {
                    int at = start + i;
                    if(hidden58.Contains(at))continue;
                    var key=at<matrix.Count?matrix[at]:null;
                    if(key!=null)foreach(int j in HubServer.Slots58(pad,at,key))hidden58.Add(j);
                    var cell = new Key59
                    {
                        Text = key == null ? "+" : key.title,
                        FlatStyle = FlatStyle.Flat,
                        BackColor = key == null ? card : C(colors[key.tone]),
                        ForeColor = key == null ? muted : white,
                        AutoEllipsis = true,
                        Cursor = Cursors.Hand,
                        UseMnemonic = false
                    };
                    cell.Tag=at;
                    if(at==focus)focus58=cell;
                    Info57(cell,()=>cell.Text);
                    cell.FlatAppearance.BorderSize = 0;
                    cell.Paint += (sender, e) =>{
                        var face=key;
                        if(at==focus&&preview)face=draft58()??key;
                        DeckFace(cell,e.Graphics,face,at==(moving<0?focus:moving));
                        if(face!=null&&moving<0&&(!preview||at==focus))Corners59(e.Graphics,cell.ClientRectangle,at==focus);
                    };
                    cell.SetBounds(i % pad.cols * w + 4, i / pad.cols * h + 4, w*HubServer.Width58(key)-8,h*HubServer.Height58(key)-8);
                    board.Controls.Add(cell);
                    cell.Ready=()=>moving<0&&(preview?at==focus&&draft58()!=null:key!=null);
                    cell.Project=(edge,px,py)=>{
                        int dx=(int)Math.Round(px/(double)w,MidpointRounding.AwayFromZero);
                        int dy=(int)Math.Round(py/(double)h,MidpointRounding.AwayFromZero);
                        if(layer59!=null&&dx==lastDX&&dy==lastDY)return;
                        lastDX=dx;lastDY=dy;
                        var original=preview?draft58():key;
                        var plan=HubServer.Project59(pad,preview?selected:at,at,original,edge,dx,dy);
                        if(layer59==null){
                            prior59=info.Text;
                            layer59=new Canvas59{Bounds=new Rectangle(board.AutoScrollPosition,new Size(w*pad.cols,h*pad.rows)),Name="Direct59"};
                            layer59.Paint+=(sender,e)=>Draw59(e.Graphics,cell,pad,plan59,start,w,h);
                            board.Controls.Add(layer59);layer59.BringToFront();
                        }
                        bool valid=plan.Keys!=null;
                        plan59=valid?plan:new HubServer.Direct59{At=at,Keys=matrix};
                        info.Text=valid?("Columna "+(plan.At%pad.cols+1)+"   ·   Fila "+(plan.At/pad.cols%pad.rows+1)+"   ·   "+plan.Item.wide+" × "+plan.Item.tall+
                            "   ·   "+((plan.Keys.Count+count-1)/count)+" pág.   ·   Esc para cancelar"):"No cabe aquí. Al soltar se conservará el diseño.";
                        size58.Text=valid?"Tamaño    "+plan.Item.wide+" × "+plan.Item.tall:"Sin espacio";
                        layer59.Invalidate();
                    };
                    cell.End=commit=>{
                        if(layer59==null)return;
                        var plan=plan59;
                        layer59.Dispose();layer59=null;
                        if(f.IsDisposed||board.IsDisposed)return;
                        info.Text=prior59;
                        size58.Text="Tamaño    "+wide+" × "+tall+"    ▾";
                        var original=preview?draft58():key;
                        if(!commit||plan==null||plan.Item==null||plan.At==at&&plan.Item.wide==HubServer.Width58(original)&&plan.Item.tall==HubServer.Height58(original))return;
                        pad.keys=plan.Keys;selected=plan.At;
                        side(false);changed();
                        render();info.Text="Vista previa   ·   "+plan.Item.wide+" × "+plan.Item.tall+"   ·   Guarda para aplicar.";
                    };
                    cell.Click += delegate
                    {
                        if(moving>=0){place58(moving,at);return;}
                        if(preview&&at!=focus){info.Text="Pulsa Asignar o descarta la vista previa con Deshacer.";return;}
                        if(preview)return;
                        side(false);selected = at;
                        render();
                    };
                }

                board.ResumeLayout();
                if(focus58!=null)board.ScrollControlIntoView(focus58);
                if(sizing){loading=false;return;}
                if(moving>=0)info.Text="Selecciona el destino. Puedes pasar a otra página.";
                else if(info.Text.StartsWith("Selecciona el destino"))info.Text="Elige una tecla.";
                if(!sizing&&info.Text.StartsWith("Vista previa"))info.Text=dirty?"Cambios sin guardar":"Elige una tecla para editarla.";
                preview=false;manual102=false;

                tabKey.Text="Tecla "+(selected+1).ToString("00");
                display.SelectedIndex=current==null?0:Math.Max(0,Array.IndexOf(signals,current.metric));
                actions.SelectedIndex = current == null ? Array.IndexOf(ids,"monitor") : Array.IndexOf(ids, current.id);
                title.Text = current == null ? actions.Text : current.title;
                tones.SelectedIndex = current == null ? 0 : current.tone;
                loading = false;
            };
            Action<int> refresh60=n=>{
                loading=true;choose.Items.Clear();choose.Items.AddRange(layout.panels.Select(v=>v.name=="home"?"General":v.name).ToArray());
                n=Math.Max(0,Math.Min(n,layout.panels.Count-1));choose.SelectedIndex=n;pad=layout.panels[n];moving=-1;
                showFav(0);render();
            };
            step60=redo=>{int n=choose.SelectedIndex;layout=log.Step(redo);record();refresh60(n);};
            manage.Click+=async delegate{
                if(preview){info.Text="Asigna la tecla antes de organizar.";return;}
                try{
                    var pick=await Manage60(f,layout,choose.SelectedIndex,page);if(f.IsDisposed||pick==null)return;
                    layout=pick.Item1;page=pick.Item3;selected=page*layout.panels[pick.Item2].cols*layout.panels[pick.Item2].rows;
                    changed();refresh60(pick.Item2);
                }catch{info.Text="No se pudo abrir el organizador. Revisa el tamaño del Deck.";}
            };
            Action load = () =>
            {
                bool pc=devices[index].Id=="local";save.Text=pc?"Guardar en la PC":"Guardar en el móvil";
                try{layout = pc?LocalDeck60(Local60):server.ReadLayout(devices[index].Id);}catch{layout=null;MessageBox.Show("No se pudo leer el Deck. Conservamos el archivo original.");}
                if (layout == null)
                {
                    f.Close();
                    return;
                }

                log=new History60(pc?System.IO.Path.Combine(DataDir,"Draft-PC.json"):server.Draft60(devices[index].Id),layout);
                dirty=false;page=selected=0;
                if(System.IO.File.Exists(log.path))try{
                    var draft=Decode60(System.IO.File.ReadAllText(log.path));
                    if(draft!=null){
                        bool conflict=draft.revision!=layout.revision;
                        var answer=MessageBox.Show(conflict?"Hay una versión más reciente. ¿Recuperar el borrador para compararlo? Conservaremos una copia de cada versión.":"¿Recuperar la última edición sin guardar? Se guardará una copia si eliges No.","Luma Deck",MessageBoxButtons.YesNo);
                        if(conflict||answer==DialogResult.No){
                            var archived=new History60(log.path,layout);archived.Push(draft);archived.SaveConflict();
                            if(conflict)log.SaveConflict();
                        }
                        if(answer==DialogResult.Yes){draft.revision=layout.revision;layout=draft;changed();}else log.Store();
                    }
                }catch{info.Text="No se pudo recuperar el borrador local."; }
                refresh60(0);
            };
            Func<bool> discard = () => (!dirty&&!preview) || MessageBox.Show(f, "¿Salir de la edición? Se conservarán los cambios asignados en el borrador. La vista previa sin asignar se perderá.", "Luma Deck", MessageBoxButtons.YesNo) == DialogResult.Yes;
            sofa.Click+=delegate{if(dirty||preview){info.Text="Guarda tus cambios antes de abrir la consola de esta PC.";return;}ConsoleDeck60();};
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
                if(!loading&&preview){loading=true;choose.SelectedIndex=layout.panels.IndexOf(pad);loading=false;info.Text="Asigna o descarta los cambios primero.";return;}
                if (loading || choose.SelectedIndex < 0)
                    return;
                moving=-1;pad = layout.panels[choose.SelectedIndex];
                page = selected = 0;
                render();
            };
            game.Click += delegate
            {
                if(preview){info.Text="Asigna o descarta los cambios primero.";return;}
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
                var resized=new HubServer.Pad{cols=(int)cols.SelectedItem,rows=(int)rows.SelectedItem,keys=pad.keys};
                var packed=HubServer.Arrange58(resized,-1,-1,null);
                if(packed==null||preview||pad.pageNames!=null&&pad.pageNames.Length>1+89/(resized.cols*resized.rows)){
                    loading=true;cols.SelectedItem=pad.cols;rows.SelectedItem=pad.rows;loading=false;
                    info.Text=preview?"Asigna o descarta la vista previa antes de cambiar la cuadrícula.":"Reduce primero las teclas que no caben.";return;
                }
                moving=-1;pad.cols=resized.cols;pad.rows=resized.rows;pad.keys=packed;
                page = selected / (pad.cols * pad.rows);
                changed();
                render();
            };
            cols.SelectedIndexChanged += resize;
            rows.SelectedIndexChanged += resize;
            actions.SelectedIndexChanged += delegate
            {
                if (!loading)
                    {if(display.SelectedIndex<=0)title.Text = actions.Text;showDraft();}
            };
            prev.Click += delegate
            {
                if(preview){info.Text="Asigna o descarta los cambios primero.";return;}
                page--;
                render();
            };
            next.Click += delegate
            {
                if(preview){info.Text="Asigna o descarta los cambios primero.";return;}
                page++;
                render();
            };
            move58.Click+=delegate{
                if(preview){info.Text="Asigna o descarta los cambios primero.";return;}
                moving=moving>=0?-1:selected;render();
                info.Text=moving<0?"Movimiento cancelado.":"Elige una posición en esta página o en otra.";
            };
            size58.Click+=async delegate{
                if(moving>=0){info.Text="Elige primero el destino o cancela el movimiento.";return;}
                if(draft58()==null){info.Text="Elige una acción antes de cambiar el tamaño.";return;}
                var size=await PickSize58(f,pad,selected,wide,tall);
                if(size.IsEmpty||f.IsDisposed)return;
                wide=size.Width;tall=size.Height;
                showDraft();sizing=true;render();sizing=false;
            };
            apply.Click += delegate
            {
                var item=draft58();if(item==null)return;
                int anchor=HubServer.Anchor58(pad,selected,wide,tall);
                var packed=HubServer.Arrange58(pad,selected,anchor,item);
                if(packed==null){info.Text="No cabe en el panel. Prueba un tamaño menor.";return;}
                moving=-1;pad.keys=packed;selected=anchor;
                changed();
                render();
            };
            more.Click += async delegate
            {
                if(preview){info.Text="Pulsa Asignar antes de editar la secuencia.";return;}
                var key5 = selected >= 0 && selected < pad.keys.Count ? pad.keys[selected] : null;
                if (key5 == null) { MessageBox.Show(f, "Asigna primero la acción principal."); return; }
                if (await EditSequence(f, key5, catalog, layout, pad,this,apps102)) { changed(); render(); }
            };
            clear.Click += delegate
            {
                moving=-1;
                if(preview){render();info.Text="Vista previa descartada.";return;}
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
                var id = snapshot102[apps.SelectedIndex].id;
                if (!layout.favorites.Contains(id))
                {
                    if(layout.favorites.Count>=250){info.Text="Ya tienes 250 favoritos. Quita uno para añadir otro.";return;}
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
                    bool pc=devices[index].Id=="local";int result = pc?SaveLocal60(Local60,layout):server.WriteLayout(devices[index].Id, layout);
                    if (result == 200)
                    {
                        log=new History60(log.path,layout);dirty=false;undo59.Visible=redo60.Visible=false;log.Store();
                        info.Text = pc?"Guardado en esta PC.":"Guardado. El móvil se actualiza automáticamente.";
                        return;
                    }

                    if(result==409)
                    {
                        log.SaveConflict();log=new History60(log.path,layout);log.Store();load();
                        info.Text="Hay otra versión. Tu edición se guardó en Hub · Local como Conflicto.";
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
            Window53(f);Decor55(f,8,21,8,48);Plaque55(f,560,122,333,414,0xab93ff);
            WatchArt102(f,()=>{board.Invalidate(true);favorites.Invalidate();});
            using(var pulse57=new Timer{Interval=1000})
            using(var motion102=new Timer{Interval=30}){
                var clock102=new System.Diagnostics.Stopwatch();
                motion102.Tick+=delegate{
                    if(f.IsDisposed||!f.Visible){motion102.Stop();return;}
                    if(clock102.ElapsedMilliseconds>=320)motion102.Stop();
                    board.Invalidate(true);
                };
                pulse57.Tick+=delegate{
                    if(!f.Visible||pad==null)return;
                    int capacity=pad.cols*pad.rows;
                    if(!(preview&&display.SelectedIndex>0)&&!pad.keys.Skip(page*capacity).Take(capacity).Any(k=>k!=null&&!string.IsNullOrEmpty(k.metric)))return;
                    Update42();board.Invalidate(true);
                    if(StartWidgetMotion102()){clock102.Restart();motion102.Start();}
                };
                pulse57.Start();
            if (layout != null)
                if(standalone57)f.ShowDialog();else await Page57(f,2);
            }
        }
    }
}
