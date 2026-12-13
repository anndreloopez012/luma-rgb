using System;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.Collections.Generic;

partial class Luz
{
    internal static string LedKey51(Motor.Accessory d,int i)
    {
        return d.Key+"#led"+i;
    }
    internal static string ShortKey51(string label)
    {
        string name=label.StartsWith("Key: ")?label.Substring(5):label;
        switch(name){
            case "Left Arrow":return "←";
            case "Up Arrow":return "↑";
            case "Right Arrow":return "→";
            case "Down Arrow":return "↓";
            case "Escape":return "Esc";
            case "Backspace":return "⌫";
            case "Caps Lock":return "Caps";
            case "Media Play/Pause":return "▶ Ⅱ";
            case "Media Next":return "▶▶";
            case "Media Previous":return "◀◀";
            case "Media Mute":return "Mute";
            case "Left Control":return "Ctrl L";
            case "Right Control":return "Ctrl R";
            case "Left Windows":return "Win L";
            case "Right Windows":return "Win R";
            case "Left Shift":return "Shift L";
            case "Right Shift":return "Shift R";
            case "Left Alt":return "Alt L";
            case "Right Alt":return "Alt R";
            case "Page Up":return "PgUp";
            case "Page Down":return "PgDn";
            case "Print Screen":return "Print";
            case "Scroll Lock":return "Scroll";
            case "Pause/Break":return "Pause";
            case "Brightness":return "Brillo";
        }
        return name;
    }
    async void Map51(Motor.Accessory device)
    {
        if(device.Labels==null||device.Labels.Length==0)return;
        using(var dialog=new Form{Text="Luma · Mapa de luces",BackColor=C(0x11131e),ForeColor=Color.White,ClientSize=new Size(900,609),
            StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,Icon=Icon})
        using(var hint=new ToolTip())
        {
            Trim56(dialog);dialog.ControlAdded+=(s,e)=>{if(e.Control is Label)e.Control.BackColor=Color.Transparent;};
            var chosen=new HashSet<int>();
            var colors=device.Manual?(int[])device.Initial.Clone():Enumerable.Range(0,device.Count).Select(i=>Option51(LedKey51(device,i),-1)).ToArray();
            var labels=device.Labels.Select(ShortKey51).ToArray();
            Decor55(dialog,4,22,5,45);Label51(dialog,Friendly54(device.Name),79,14,794,35,20,true);
            Label51(dialog,device.Manual?"Se enviará un mapa fijo de todas las luces. El dispositivo guarda el resultado.":"Marca una o varias luces y elige su color. Las que heredan siguen al accesorio.",25,52,840,23,14,false);
            var panel=new Panel{Bounds=new Rectangle(23,138,863,312),AutoScroll=true};dialog.Controls.Add(panel);
            var count=Label51(dialog,"",652,86,222,34,14,true);
            var buttons=new Dictionary<int,Button>();
            Action repaint=()=>{
                count.Text=chosen.Count+" de "+colors.Length+" seleccionadas";
                foreach(var kv in buttons){
                    int index=kv.Key;var b=kv.Value;
                    Color tint=colors[index]<0?C(0x262b41):C(colors[index]);
                    b.BackColor=tint;
                    b.ForeColor=(tint.R*299+tint.G*587+tint.B*114)>148000?Color.Black:Color.White;
                    b.FlatAppearance.BorderSize=chosen.Contains(index)?3:1;
                    b.FlatAppearance.BorderColor=chosen.Contains(index)?C(0x7affde):C(0x464d68);
                }
            };
            Action<string[]> group=names=>{
                chosen.Clear();
                for(int i=0;i<labels.Length;i++)if(names==null||names.Contains(labels[i]))chosen.Add(i);
                repaint();
            };
            Btn51(dialog,"Todas",24,86,94,34,()=>group(null));
            Btn51(dialog,"Ninguna",126,86,100,34,()=>group(new string[0]));
            if(new[]{"W","A","S","D"}.All(labels.Contains)){
                Btn51(dialog,"WASD",234,86,88,34,()=>group(new[]{"W","A","S","D"}));
                Btn51(dialog,"Flechas",330,86,96,34,()=>group(new[]{"←","↑","→","↓"}));
                Btn51(dialog,"F1–F12",434,86,96,34,()=>group(Enumerable.Range(1,12).Select(i=>"F"+i).ToArray()));
            }
            int x=0,y=0;
            Action<int> put=i=>{
                if(buttons.ContainsKey(i))return;
                string name=labels[i];
                int w=name=="Space"?254:name=="Tab"?65:name=="Caps"?80:name=="Enter"?88:name=="⌫"?84:Math.Max(44,Math.Min(165,28+name.Length*8));
                if(name=="↑"||name=="←")x=Math.Max(x,680);
                if(x+w>836){y+=43;x=0;}
                var b=Btn51(panel,name,x,y,w,38,()=>{if(!chosen.Add(i))chosen.Remove(i);repaint();});
                b.AutoEllipsis=true;hint.SetToolTip(b,device.Labels[i]+" · LED "+(i+1));buttons.Add(i,b);x+=w+5;
            };
            if(labels.Contains("W")&&labels.Contains("Esc")){
                foreach(string line in new[]{"Esc F1 F2 F3 F4 F5 F6 F7 F8 F9 F10 F11 F12","` 1 2 3 4 5 6 7 8 9 0 - = ⌫","Tab Q W E R T Y U I O P [ ]","Caps A S D F G H J K L ; ' Enter","Z X C V B N M , . / ↑","Space ← ↓ →"}){
                    if(line.StartsWith("Z "))x=98;
                    if(line.StartsWith("Space"))x=160;
                    foreach(string token in line.Split(' ')){int i=Array.IndexOf(labels,token);if(i>=0)put(i);}
                    if(x>0){x=0;y+=43;}
                }
            }
            for(int i=0;i<device.Count;i++)put(i);
            Action<int> color=v=>{if(chosen.Count==0){count.Text="Primero elige una luz";return;}foreach(int i in chosen)colors[i]=v;repaint();};
            int left=24;
            foreach(int rgb in new[]{0xff456f,0xff9f5c,0xffdb59,0x5ff9ab,0x4eddf5,0x5987ff,0xa485ff,0xfa7ac4,0xffffff,0}){
                int v=rgb;var b=Btn51(dialog,"",left,466,42,39,()=>color(v));b.BackColor=C(v);b.AccessibleName="#"+v.ToString("X6");hint.SetToolTip(b,b.AccessibleName);left+=49;
            }
            Btn51(dialog,"Personalizado",528,466,165,39,()=>{using(var pick=new ColorDialog{FullOpen=true})if(pick.ShowDialog(dialog)==DialogResult.OK)color(pick.Color.ToArgb()&0xffffff);});
            Btn51(dialog,device.Manual?"Restaurar":"Heredar",704,466,133,39,()=>{
                if(device.Manual){foreach(int i in chosen)colors[i]=device.Initial[i];repaint();}
                else color(-1);
            });
            Btn51(dialog,"Cancelar",545,539,132,43,()=>dialog.Close());
            Btn51(dialog,"Guardar mapa",688,539,178,43,()=>{
                if(device.Manual){
                    if(colors.SequenceEqual(device.Initial))return;
                    if(MessageBox.Show(dialog,"El dispositivo puede guardar este mapa completo en su memoria. ¿Enviar a "+device.Name+"?", "Color fijo",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
                    try{Motor.SendOnce51(device,colors.Select(C).ToArray());}
                    catch(Exception ex){
                        if(!(ex is System.IO.IOException||ex is System.Net.Sockets.SocketException))throw;
                        rescan=true;wake.Set();
                        MessageBox.Show(dialog,"No se pudo confirmar el envío. Abre el mapa de nuevo para revisar los colores.","Iluminación",MessageBoxButtons.OK,MessageBoxIcon.Warning);
                        dialog.Close();return;
                    }
                    device.Initial=colors;dialog.Close();return;
                }
                var next=new Dictionary<string,int>(accents51);
                for(int i=0;i<colors.Length;i++){
                    var id=LedKey51(device,i);
                    if(colors[i]<0)next.Remove(id);else next[id]=colors[i];
                }
                accents51=next;Save();wake.Set();dialog.Close();
            }).BackColor=C(0x644dbc);
            Plaque55(dialog,12,450,876,74,0x8a76df);repaint();await Detail57(dialog,peripherals51);
        }
    }
}
