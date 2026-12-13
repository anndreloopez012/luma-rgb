using System;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.Collections.Generic;

partial class Luz
{
    static void Picker52(Control owner,ComboBox source)
    {
        source.Visible=false;
        var button=Btn51(owner,"Elegir",source.Left,source.Top,source.Width,30,async ()=>{
            if(!source.Enabled||source.Items.Count==0)return;
            using(var dialog=new Form{Text="Buscar y elegir",ClientSize=new Size(430,394),BackColor=C(0x151627),ForeColor=Color.White,
                Font=owner.Font,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,
                ShowInTaskbar=false,MaximizeBox=false,MinimizeBox=false,Icon=owner.FindForm().Icon}){
                Label51(dialog,"Filtrar opciones",18,10,380,25,15,true);
                var query=new TextBox{Bounds=new Rectangle(18,44,394,30),BackColor=C(0x272b41),ForeColor=Color.White,BorderStyle=BorderStyle.FixedSingle,AccessibleName="Filtrar opciones"};
                var list=new ListBox{Bounds=new Rectangle(18,84,394,248),BackColor=C(0x1e2134),ForeColor=Color.White,BorderStyle=BorderStyle.None,IntegralHeight=false,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=31};
                list.DrawItem+=(o,e)=>{
                    if(e.Index<0)return;
                    using(var fill=new SolidBrush(C((e.State&DrawItemState.Selected)!=0?0x594790:0x1e2134)))e.Graphics.FillRectangle(fill,e.Bounds);
                    TextRenderer.DrawText(e.Graphics,list.Items[e.Index].ToString(),dialog.Font,Rectangle.Inflate(e.Bounds,-9,0),Color.White,TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);
                };
                dialog.Controls.Add(query);dialog.Controls.Add(list);
                var indices=new List<int>();
                Action choose=()=>{if(list.SelectedIndex>=0){source.SelectedIndex=indices[list.SelectedIndex];dialog.Close();}};
                dialog.AcceptButton=Btn51(dialog,"Elegir",287,343,125,36,choose);
                dialog.CancelButton=Btn51(dialog,"Cancelar",150,343,125,36,dialog.Close);
                Action filter=()=>{
                    list.BeginUpdate();list.Items.Clear();indices.Clear();
                    for(int j=0;j<source.Items.Count;j++){
                        string name=source.GetItemText(source.Items[j]);
                        if(name.IndexOf(query.Text.Trim(),StringComparison.CurrentCultureIgnoreCase)<0)continue;
                        indices.Add(j);list.Items.Add(name);
                    }
                    if(indices.Count>0)list.SelectedIndex=Math.Max(0,indices.IndexOf(source.SelectedIndex));
                    ((Button)dialog.AcceptButton).Enabled=indices.Count>0;
                    list.EndUpdate();
                };
                query.TextChanged+=delegate{filter();};
                query.KeyDown+=(o,e)=>{if(list.Items.Count>0&&(e.KeyCode==Keys.Down||e.KeyCode==Keys.Up)){
                    list.SelectedIndex=Math.Max(0,Math.Min(list.Items.Count-1,list.SelectedIndex+(e.KeyCode==Keys.Down?1:-1)));e.SuppressKeyPress=true;
                }};
                list.DoubleClick+=delegate{choose();};
                Window53(dialog);Band56(dialog,233,22,170,0x8cc4ff);filter();await Detail57(dialog,owner.FindForm());
            }
        });
        button.BackColor=C(0x262a40);button.TextAlign=ContentAlignment.MiddleLeft;button.AutoEllipsis=true;
        button.UseMnemonic=false;button.Padding=new Padding(6,0,26,0);
        button.Paint+=(o,e)=>{int x=button.Width-18;using(var pen=new Pen(Color.Lavender,2))e.Graphics.DrawLines(pen,new[]{new Point(x-4,13),new Point(x,17),new Point(x+4,13)});};
        if(source.SelectedIndex>=0)button.Text=source.GetItemText(source.SelectedItem);
        source.SelectedIndexChanged+=delegate{button.Text=source.SelectedIndex<0?"Elegir":source.GetItemText(source.SelectedItem);};
        source.EnabledChanged+=delegate{button.Enabled=source.Enabled;};
    }
}
