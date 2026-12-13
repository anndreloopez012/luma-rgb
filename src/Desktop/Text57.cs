using System;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;

partial class Luz
{
    static int Row57(string s,int width,Font font,int minimum){
        return Math.Max(minimum,TextRenderer.MeasureText(s,font,new Size(Math.Max(32,width),0),
            TextFormatFlags.WordBreak|TextFormatFlags.TextBoxControl|TextFormatFlags.NoPrefix).Height+14);
    }
    static void FitLabel57(Label l){
        l.AutoEllipsis=false;l.UseMnemonic=false;
        Font basis=l.Font,scaled=null;
        Action adjust=()=>{
            if(l.IsDisposed||l.Width<18||l.Height<12)return;
            float px=basis.Unit==GraphicsUnit.Pixel?basis.Size:Math.Max(12,basis.SizeInPoints*96/72);
            Font next=basis;
            while(px>11&&Row57(l.Text,l.Width-3,next,0)>l.Height+14){
                if(next!=basis)next.Dispose();
                next=new Font(basis.FontFamily,--px,basis.Style,GraphicsUnit.Pixel);
            }
            if(l.Font!=next)l.Font=next;
            if(scaled!=null)scaled.Dispose();
            scaled=next==basis?null:next;
        };
        l.SizeChanged+=delegate{adjust();};l.TextChanged+=delegate{adjust();};
        l.Disposed+=delegate{if(scaled!=null)scaled.Dispose();};
        adjust();
    }
    static void Info57(Control c,Func<string> text){
        var tip=new ToolTip{ShowAlways=true,AutoPopDelay=12000,InitialDelay=350};
        Action update=()=>{
            var name=text()??"";
            c.AccessibleName=name;
            tip.SetToolTip(c,name);
        };
        update();
        c.TextChanged+=delegate{update();};
        c.Disposed+=delegate{tip.Dispose();};
    }
}
