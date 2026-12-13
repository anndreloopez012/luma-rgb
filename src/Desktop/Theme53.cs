using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Linq;

partial class Luz
{
    static void Title54(Graphics canvas,string text,Rectangle rect,int maxSize,Color color,bool center=false){
        if(string.IsNullOrEmpty(text)||rect.Width<2||rect.Height<2)return;
        using(var brush=new SolidBrush(color))
        using(var fmt=new StringFormat{LineAlignment=StringAlignment.Center,Alignment=center?StringAlignment.Center:StringAlignment.Near,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.LineLimit}){
            for(int n=Math.Max(10,maxSize);n>=10;n--){
                using(var font=new Font("Segoe UI Semibold",n,GraphicsUnit.Pixel)){
                    if(n>10&&canvas.MeasureString(text,font,rect.Width,fmt).Height>rect.Height)continue;
                    canvas.DrawString(text,font,brush,rect,fmt);break;
                }
            }
        }
    }
    static void Radius53(Control c,int radius){
        if(c.Width<10||c.Height<10)return;
        using(var path=Round(0,0,c.Width,c.Height,Math.Min(radius,c.Height/2f)))c.Region=new Region(path);
    }
    static void Soft53(Button b){
        b.FlatStyle=FlatStyle.Flat;
        b.FlatAppearance.BorderSize=0;
        b.FlatAppearance.MouseOverBackColor=C(0x524883);
        b.FlatAppearance.MouseDownBackColor=C(0x6853bc);
        b.Cursor=Cursors.Hand;
        Radius53(b,10);
        b.Paint+=delegate(object o,PaintEventArgs e){
            if(b.Width<14||b.Height<14)return;
            if(!b.Enabled&&b.Text.Length>0){
                e.Graphics.Clear(C(0x24283c));
                Title54(e.Graphics,b.Text,Rectangle.Inflate(b.ClientRectangle,-5,-2),14,C(0xb8bcd1),true);
            }
            e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
            using(var path=Round(0.6f,0.6f,b.Width-1.5f,b.Height-1.5f,Math.Min(10,b.Height/2f)))
            using(var edge=new Pen(b.Focused?C(0xb399ff):A(29,Color.White)))e.Graphics.DrawPath(edge,path);
        };
    }
    static void Window53(Form f){
        Trim56(f);
        f.BackColor=C(0x101320);
        f.ForeColor=C(0xf3f3ff);
        foreach(var c in f.Controls.Cast<Control>().ToArray()){
            if(c is Label||c is CheckBox)c.BackColor=Color.Transparent;
            if(c is Label)FitLabel57((Label)c);
            var b=c as Button;
            if(b!=null){
                if(b.BackColor==SystemColors.Control||b.BackColor==f.BackColor)b.BackColor=C(0x333958);
                b.ForeColor=Color.White;
                b.UseVisualStyleBackColor=false;
                Soft53(b);
            }
            if(c is ListBox||c is TextBox){
                c.BackColor=C(0x20243a);
                c.ForeColor=C(0xe9e8ff);
                if(c is ListBox)((ListBox)c).BorderStyle=BorderStyle.None;
                if(c is TextBox)((TextBox)c).BorderStyle=BorderStyle.FixedSingle;
            }
        }
        f.Paint+=(o,e)=>{
            using(var brush=new LinearGradientBrush(new Point(0,0),new Point(f.Width,0),C(0x58dddf),C(0xa078ff)))
                e.Graphics.FillRectangle(brush,0,0,f.Width,3);
        };
    }
    static void Mark53(Control p,int glyph,int y){
        var panel=new Panel{Bounds=new Rectangle(15,y,35,34),BackColor=C(0x343354)};
        Radius53(panel,11);
        panel.Paint+=(o,e)=>{
            using(var ft=new Font("Segoe MDL2 Assets",17,GraphicsUnit.Pixel))
                TextRenderer.DrawText(e.Graphics,((char)glyph).ToString(),ft,panel.ClientRectangle,C(0xb8b2ff),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
        };
        p.Controls.Add(panel);
    }
    void Surface53(int x,int y,int w,int h,Color ink,bool hover){
        using(var path=Round(x,y,w,h,16))
        using(var brush=new LinearGradientBrush(new Rectangle(x,y,w,h),hover?C(0x353451):C(0x22263b),C(0x171927),38f))
        using(var edge=new Pen(hover?ink:A(68,ink))){
            g.FillPath(brush,path);
            using(var wash=new LinearGradientBrush(new Rectangle(x,y,w,h),A(0,ink),A(hover?60:28,ink),4f))g.FillPath(wash,path);
            g.DrawPath(edge,path);
        }
    }
}
