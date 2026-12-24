using System;
using System.Drawing;
using System.Drawing.Drawing2D;

partial class Luz {
    // Local, deterministic artwork. The chosen lighting colour only tints the
    // nebula. High contrast text and the focus ring are independent of RGB.
    static Bitmap HomeLandscape153(Size size,Color light){
        var scene=new Bitmap(size.Width,size.Height);
        var rng=new Random(153);
        var aqua=PanelAccent154;
        var night=PanelBase154;
        var ice=Studio117.Tint(aqua,Color.White,70);
        var veil=Studio117.Tint(light,C(0x596ec8),47);
        using(var g=Graphics.FromImage(scene))
        using(var frame=Round(1,1,size.Width-2,size.Height-2,13)){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.SetClip(frame);
            using(var sky=new LinearGradientBrush(new Point(0,0),new Point(0,size.Height),C(0x040c18),C(0x162238)))
                g.FillRectangle(sky,0,0,size.Width,size.Height);
            Halo154(g,430,86,240,146,A(115,veil));
            Halo154(g,755,53,235,125,A(96,aqua));
            using(var dot=new SolidBrush(Color.White)){
                for(int i=0;i<610;i++){
                    float d=rng.Next(3,16)*.09f;
                    int x=rng.Next(240,size.Width),y=rng.Next(0,size.Height);
                    dot.Color=A(rng.Next(46,230),i%3==0?aqua:Color.White);
                    g.FillEllipse(dot,x,y,d,d);
                    if(i%53==0){
                        Halo154(g,x,y,6,6,A(82,ice));
                        g.FillEllipse(Brushes.White,x-.8f,y-.8f,1.6f,1.6f);
                    }
                }
            }
            var state=g.Save();
            g.TranslateTransform(size.Width<700?433:635,70);
            if(size.Width<700)g.ScaleTransform(.82f,.82f);
            g.RotateTransform(-11);
            Halo154(g,0,0,117,109,A(193,ice));
            Halo154(g,0,0,306,38,A(215,aqua));
            using(var disk=new Pen(Color.White)){
                // Lensed emission behind the shadow. Keeping the core dark
                // makes the two halves read as a single curved surface.
                for(int i=0;i<140;i++){
                    float r=42f+21f*(float)Math.Pow(rng.NextDouble(),2.3);
                    disk.Color=A((int)(6+(63-r)*2.4),i%4==0?veil:i%2==0?aqua:ice);
                    disk.Width=rng.Next(4,19)*.10f;
                    g.DrawArc(disk,-r,-r,2*r,2*r,159,220);
                }
                for(int i=0;i<56;i++){
                    float r=41f+i*.19f;
                    disk.Color=A(38-i/2,ice);
                    g.DrawArc(disk,-r,-r,2*r,2*r,0,180);
                }
                // Draw distant material first so that the shadow occludes it.
                for(int i=0;i<148;i++){
                    float r=rng.Next(98,331),h=7+r*.052f;
                    float y=(float)(rng.NextDouble()*9-4);
                    disk.Color=A((int)(5+(331-r)*.14),i%3==0?aqua:ice);
                    disk.Width=rng.Next(3,13)*.1f;
                    g.DrawArc(disk,-r,y-h,2*r,h*2,180,180);
                }
                using(var shadow=new SolidBrush(C(0x020610)))g.FillEllipse(shadow,-41,-41,82,82);
                disk.Width=1.4f;disk.Color=ice;
                g.DrawEllipse(disk,-41,-41,82,82);
                // A fine, bright inner ring, then broader wisps at the edge.
                for(int i=0;i<185;i++){
                    float r=rng.Next(59,324),h=7+r*.052f;
                    float y=(float)(rng.NextDouble()*13-6);
                    disk.Color=A((int)(8+(323-r)*.23),i%9==0?veil:i%3==0?aqua:ice);
                    disk.Width=rng.Next(3,16)*.1f;
                    g.DrawArc(disk,-r,y-h,2*r,h*2,4,172);
                }
                disk.Color=A(217,Color.White);disk.Width=1.1f;
                g.DrawArc(disk,-120,-13,240,26,1,178);
                Halo154(g,-65,8,53,17,A(205,Color.White));
                Halo154(g,53,10,49,14,A(187,ice));
            }
            g.Restore(state);
            // A moon and its rim light sit in the foreground.
            var orbit=g.Save();
            if(size.Width<700)g.TranslateTransform(-263,0);
            using(var moon=new LinearGradientBrush(new Point(785,87),new Point(815,117),ice,C(0x091325))){
                moon.WrapMode=WrapMode.TileFlipXY;
                moon.InterpolationColors=new ColorBlend{
                    Positions=new[]{0f,.08f,.29f,1f},Colors=new[]{ice,C(0x4a90af),C(0x16243d),C(0x080f1c)}
                };
                g.FillEllipse(moon,779,82,39,39);
            }
            g.Restore(orbit);
            int fade=size.Width<700?374:543;
            using(var mask=new LinearGradientBrush(new Point(0,0),new Point(fade,0),night,A(0,night))){
                mask.WrapMode=WrapMode.TileFlipXY;
                mask.InterpolationColors=new ColorBlend{
                    Positions=new[]{0f,.48f,.72f,1f},
                    Colors=new[]{night,A(227,night),A(155,night),A(0,night)}
                };
                g.FillRectangle(mask,0,0,fade,size.Height);
            }
        }
        return scene;
    }

    static void Halo154(Graphics g,int x,int y,int w,int h,Color colour){
        using(var path=new GraphicsPath()){
            path.AddEllipse(x-w,y-h,2*w,2*h);
            using(var glow=new PathGradientBrush(path){CenterColor=colour,SurroundColors=new[]{A(0,colour)}})
                g.FillPath(glow,path);
        }
    }
}
