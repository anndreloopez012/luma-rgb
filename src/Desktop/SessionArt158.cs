using System;
using System.Drawing;
using System.Drawing.Drawing2D;

partial class Luz {
    sealed partial class Sheet154 {
        bool lightMat158;
        static bool DarkLogo158(Bitmap logo){
            if(logo==null)return false;
            double sum=0,weight=0;
            for(int y=0;y<logo.Height;y+=Math.Max(1,logo.Height/36))
                for(int x=0;x<logo.Width;x+=Math.Max(1,logo.Width/72)){
                    Color c=logo.GetPixel(x,y);
                    if(c.A<80)continue;
                    sum+=c.A*(.21*c.R+.72*c.G+.07*c.B);weight+=c.A;
                }
            return weight>0&&sum/weight<105;
        }
        void Logo158(Graphics g){
            float k=Math.Min(309f/logo156.Width,73f/logo156.Height);
            float w=logo156.Width*k,h=logo156.Height*k;
            var area=new RectangleF(466,92-h/2f,w,h);
            if(lightMat158){
                area.X+=12;
                using(var path=Capsule(465,area.Y-3,w+26,h+6,11))
                using(var gradient=new LinearGradientBrush(new RectangleF(464,45,w+28,97),Ink(0xffffff,246),Ink(0xd8ecf5,229),90))
                    g.FillPath(gradient,path);
            }
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.DrawImage(logo156,area);
        }
        void QuickBanner158(Graphics g){
            var wall=wideArt156??cover156;
            if(wall!=null){
                var area=new RectangleF(0,0,W,105);
                FillScene156(g,wall,area,.34f);
                using(var brush=new LinearGradientBrush(area,Ink(0x0e1d31,173),Ink(0x101d30),90))
                    g.FillRectangle(brush,area);
            }
            using(var path=Capsule(23,11,40,55,6)){
                if(cover156!=null){
                    var state=g.Save();g.SetClip(path,CombineMode.Intersect);
                    FillScene156(g,cover156,new RectangleF(23,11,40,55),.5f);g.Restore(state);
                }else Symbol(g,0xe7fc,43,38,22,Aqua);
                using(var pen=new Pen(Ink(Aqua,110)))g.DrawPath(pen,path);
            }
            Label(g,"EN PARTIDA",74,24,142,12,Aqua,true);
            Label(g,DateTime.Now.ToString("HH:mm"),257,24,89,14,White,true,-1);
            Label(g,CurrentTitle156,74,48,278,19,White,true);
        }
    }
}
