using System;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.Collections.Generic;

partial class Luz
{
    static async System.Threading.Tasks.Task<bool> EditSequence(Form parent, HubServer.PadKey key, Dictionary<string,string> catalog, HubServer.Layout layout, HubServer.Pad pad,Luz editor=null,Dictionary<string,Shortcut> apps102=null)
    {
        using (var d = new Form { Text = "Deck  ·  " + key.title, ClientSize = new Size(470,558), BackColor = Color.FromArgb(24,26,39), ForeColor = Color.White,
            StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, FormBorderStyle = FormBorderStyle.FixedDialog, Font = parent.Font })
        {
            int y = 16;
            Action<string,Control> add = (title, control) =>
            {
                d.Controls.Add(new Label {Text=title, Left=18, Top=y+4, Width=160, Height=29});
                control.SetBounds(182,y,268,30);
                d.Controls.Add(control);
                y+=38;
            };
            var badge = new TextBox {Text=key.badge ?? "", MaxLength=8};
            add("Icono o iniciales",badge);
            Func<string,string,Dictionary<string,string>,ComboBox> pick = (title,value,source) =>
            {
                var box = new ComboBox {DropDownStyle=ComboBoxStyle.DropDownList};
                box.AccessibleName=title;
                var all = new Dictionary<string,string>{{"","—"}};
                foreach (var item in source) all[item.Key] = item.Value;
                if (!string.IsNullOrEmpty(value) && !all.ContainsKey(value)) all[value] = value;
                box.DisplayMember = "Value";
                box.ValueMember = "Key";
                box.DataSource = all.ToArray();
                add(title,box);
                box.SelectedValue = value ?? "";
                return box;
            };
            var folder = pick("Abrir panel¹",key.folder,layout.panels.Where(p=>p!=pad).ToDictionary(p=>p.name,p=>p.name));
            var hold = pick("Al mantener",key.hold,catalog);
            var alt = pick("Segundo toque²",key.alternate,catalog);
            var steps = new Dictionary<string,string>(catalog);
            foreach (int ms in new[]{250,500,1000,2000}) steps.Add("wait"+ms,"Pausa · "+ms+" ms");
            var boxes = Enumerable.Range(0,8).Select(i=>pick("Paso "+(i+2), (key.steps??new string[0]).ElementAtOrDefault(i),steps)).ToList();
            d.Controls.Add(new Label {Text="¹ Sustituye el toque normal.   ² Alterna con la secuencia.", Left=18, Top=y, Width=440, Height=34});
            var ok = new Button {Text="Aplicar", DialogResult=DialogResult.OK, BackColor=Color.FromArgb(87,67,188), Left=312,Top=508,Width=138,Height=36,FlatStyle=FlatStyle.Flat};
            d.Controls.Add(ok);
            Window53(d);Plaque55(d,7,7,456,154,0x9f8cff);Plaque55(d,7,165,456,304,0x74dfdf);
            foreach(var combo53 in d.Controls.OfType<ComboBox>().ToArray()){
                if(editor==null||apps102==null||combo53==folder)Picker52(d,combo53);
                else{
                    var options=(KeyValuePair<string,string>[])combo53.DataSource;
                    editor.DeckPicker102(d,combo53,combo53.AccessibleName,i=>options[i].Key,apps102,false,null);
                }
            }
            if (await Detail57(d,parent)!=DialogResult.OK) return false;
            key.badge=badge.Text.Trim();
            key.hold=(string)hold.SelectedValue;
            key.alternate=(string)alt.SelectedValue;
            key.folder=(string)folder.SelectedValue;
            key.steps=boxes.Select(b=>(string)b.SelectedValue).Where(s=>!string.IsNullOrEmpty(s)).ToArray();
            return true;
        }
    }
}
