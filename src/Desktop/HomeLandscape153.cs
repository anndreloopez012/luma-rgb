using System;
using System.Drawing;
using System.Drawing.Drawing2D;

partial class Luz {
    // Render the landscape once per page. It needs neither a network connection
    // nor a Playnite library, including on the first launch after setup.
    static Bitmap HomeLandscape153(Size size){
        var scene=new Bitmap(size.Width,size.Height);
        var rng=new Random(153);
        var violet=Studio117.Violet;
        var sea=Studio117.Sea;
        var dark=Studio117.Tint(Studio117.Base,violet,9);
        using(var g=Graphics.FromImage(scene))
        using(var frame=Round(1,1,size.Width-2,size.Height-2,18)){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.SetClip(frame);
            using(var sky=new LinearGradientBrush(new Point(0,0),new Point(0,210),dark,violet)){
                sky.InterpolationColors=new ColorBlend{
                    Positions=new[]{0f,.32f,.68f,.73f,1f},
                    Colors=new[]{C(0x171842),Studio117.Tint(C(0x393886),violet,25),Studio117.Tint(C(0xffb9b6),violet,36),C(0x525199),C(0x171737)}
                };
                g.FillRectangle(sky,0,0,874,210);
            }
            using(var halo=new GraphicsPath()){
                halo.AddEllipse(410,-83,477,340);
                using(var glow=new PathGradientBrush(halo){CenterColor=A(178,sea),SurroundColors=new[]{A(0,sea)}})
                    g.FillPath(glow,halo);
            }
            using(var dot=new SolidBrush(Color.White)){
                for(int i=0;i<140;i++){
                    float r=rng.Next(4,18)*.1f;
                    dot.Color=A(rng.Next(70,240),Color.White);
                    g.FillEllipse(dot,rng.Next(300,875),rng.Next(0,107),r,r);
                }
            }
            var state=g.Save();
            g.TranslateTransform(633,91);g.RotateTransform(-15);
            using(var ring=new Pen(A(150,Color.White),1.3f))
            using(var band=new Pen(A(64,sea),7))
            using(var planet=new LinearGradientBrush(new Point(-35,-59),new Point(24,55),Studio117.Tint(sea,Color.White,65),violet)){
                g.DrawEllipse(ring,-154,-20,308,40);
                g.DrawEllipse(band,-140,-17,280,34);
                g.FillEllipse(planet,-58,-58,116,116);
                g.DrawEllipse(ring,-58,-58,116,116);
                g.DrawArc(band,-140,-17,280,34,0,180);
                g.DrawArc(ring,-154,-20,308,40,0,180);
                g.DrawArc(ring,-124,-15,248,30,8,156);
            }
            g.Restore(state);
            // The water and each ridge occupy different depth planes.
            using(var streak=new Pen(Color.White)){
                for(int i=0;i<125;i++){
                    int y=rng.Next(149,210),x=632+rng.Next(-60,61);
                    streak.Color=A(rng.Next(25,148),i%2==0?sea:violet);
                    g.DrawLine(streak,x,y,x+rng.Next(2,23),y);
                }
            }
            using(var far=new SolidBrush(C(0x605796)))
                g.FillPolygon(far,new[]{new Point(230,149),new Point(399,80),new Point(487,126),new Point(554,98),new Point(594,124),new Point(616,119),new Point(653,139),new Point(691,111),new Point(705,117),new Point(764,77),new Point(874,144),new Point(874,149)});
            using(var ridge=new SolidBrush(C(0x363668))){
                g.FillPolygon(ridge,new[]{new Point(230,69),new Point(460,107),new Point(517,97),new Point(602,148),new Point(627,154),new Point(230,154)});
                g.FillPolygon(ridge,new[]{new Point(673,155),new Point(724,139),new Point(788,95),new Point(817,107),new Point(874,72),new Point(874,155)});
            }
            using(var pines=new SolidBrush(C(0x191a3b))){
                for(int side=0;side<2;side++){
                    int sign=side==0?-1:1,origin=side==0?593:685;
                    for(int i=0;i<330;i+=3){
                        int x=origin+i*sign;
                        int y=169-i*i/1100,h=rng.Next(6,10+i/6);
                        g.FillRectangle(pines,x-2,y-2,5,10+i/12);
                        for(int j=0;j<4;j++){
                            int top=y-h+j*h/5,bottom=top+h*2/5+1,w=1+h*(4+j)/32;
                            g.FillPolygon(pines,new[]{new Point(x,top),new Point(x-w,bottom),new Point(x+w,bottom)});
                        }
                    }
                    g.FillPolygon(pines,new[]{new Point(origin,175),new Point(origin+100*sign,167),new Point(origin+225*sign,136),
                        new Point(origin+335*sign,80),new Point(origin+335*sign,210),new Point(origin+115*sign,210)});
                }
            }
            using(var shore=new SolidBrush(C(0x10132c))){
                g.FillPolygon(shore,new[]{new Point(230,139),new Point(495,175),new Point(524,188),new Point(558,191),new Point(614,210),new Point(230,210)});
                g.FillPolygon(shore,new[]{new Point(691,209),new Point(755,193),new Point(799,187),new Point(874,148),new Point(874,210)});
            }
            using(var mask=new LinearGradientBrush(new Point(0,0),new Point(875,0),dark,A(0,dark))){
                mask.InterpolationColors=new ColorBlend{
                    Positions=new[]{0f,.34f,.47f,.64f,1f},
                    Colors=new[]{dark,dark,A(170,dark),A(0,dark),A(0,dark)}
                };
                g.FillRectangle(mask,0,0,874,210);
            }
        }
        return scene;
    }
}
