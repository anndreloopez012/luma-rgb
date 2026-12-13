using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Linq;

partial class Luz
{
    void Accessory52(Panel p,Motor.Accessory item,bool sync)
    {
        var image=new Panel{Bounds=new Rectangle(12,10,119,59),BackColor=C(0x111425)};
        Radius53(image,12);p.Controls.Add(image);
        image.Paint+=(o,e)=>{
            Graphics canvas=e.Graphics;
            canvas.SmoothingMode=SmoothingMode.AntiAlias;
            int rgb=Option51(item.Key,-1);
            Color tone=sync?Scale(C(rgb<0?normal:rgb),Math.Max(0,Math.Min(100,Option51(item.Key+"#level",100)))):C(0x8986a8);
            string kind=item.Name.ToLowerInvariant();
            using(var glow=new Pen(tone,2))
            using(var shadow=new SolidBrush(C(0x292d47)))
            using(var ink=new SolidBrush(tone))
            {
                if(item.Type60==Motor.Mouse60||kind.Contains("mouse")||kind.Contains("ratón")){
                    canvas.TranslateTransform(59,29);
                    canvas.RotateTransform(17);
                    using(var shell=Round(-17,-25,34,50,16)){
                        canvas.FillPath(shadow,shell);
                        canvas.DrawPath(glow,shell);
                    }
                    canvas.DrawLine(Pens.Black,-16,-6,16,-6);
                    canvas.DrawLine(Pens.Black,0,-24,0,-6);
                    canvas.FillRectangle(ink,-2,-18,4,10);
                    canvas.DrawArc(glow,-5,5,10,10,40,280);
                }else if(item.Type60==Motor.Keyboard60||kind.Contains("keyboard")||kind.Contains("teclado")){
                    using(var shell=Round(4,7,110,45,6)){
                        canvas.FillPath(shadow,shell);
                        canvas.DrawPath(glow,shell);
                    }
                    for(int i=0;i<Math.Min(102,item.Count);i++){
                        int x=9+i%17*6,y=12+i/17*6;
                        int led=Option51(LedKey51(item,i),-1);
                        using(var brush=new SolidBrush(led<0?tone:C(led)))canvas.FillRectangle(brush,x,y,4,4);
                    }
                }else if(item.Type60==8||kind.Contains("head")||kind.Contains("audio")){
                    canvas.DrawArc(glow,38,8,42,48,165,210);
                    canvas.FillRectangle(ink,37,30,10,19);
                    canvas.FillRectangle(ink,71,30,10,19);
                }else{
                    for(int i=0;i<3;i++)canvas.DrawEllipse(glow,12+33*i,15,28,28);
                }
            }
        };
        if(item.Manual||(sync&&item.Direct)){
            image.Cursor=Cursors.Hand;
            image.Click+=delegate{Map51(item);p.Invalidate(true);};
        }
    }
    void Zones52(Panel head)
    {
        var hints=new ToolTip();
        head.Disposed+=delegate{hints.Dispose();};
        for(int j=0;j<12;j++){
            int index=j;
            var b=Btn51(head,"",17+j*49,71,44,22,()=>{peripherals51.Close();Reveal();Edit(index);});
            b.Enabled=Present52(j);
            b.AccessibleName=zones[j];
            hints.SetToolTip(b,zones[j]);
            b.BackColor=ZoneColor(j);
        }
    }
}
