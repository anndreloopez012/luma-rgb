using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;

partial class Luz
{
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr handle,int attribute,ref int value,int length);
    internal static void Caption56(IntPtr h){
        if(SystemInformation.HighContrast)return;
        int dark=1,navy=0x201310;
        DwmSetWindowAttribute(h,20,ref dark,4);
        DwmSetWindowAttribute(h,35,ref navy,4);
    }
    static void Band56(Form f,int x,int y,int w,int tone){
        f.Paint+=(o,e)=>Ribbon56(e.Graphics,x,y,w,26,lav56,C(tone),0);
    }
    static void Trim56(Form f){
        f.HandleCreated+=delegate{Caption56(f.Handle);};
        f.Paint+=(o,e)=>{
            using(var fade=new LinearGradientBrush(new Point(0,0),new Point(0,93),A(26,C(0x9e7dff)),A(0,lav56)))
                e.Graphics.FillRectangle(fade,0,0,f.ClientSize.Width,92);
            using(var edge=new LinearGradientBrush(new Point(0,0),new Point(f.Width,0),C(0x66edee),C(0xad85ff)))
                e.Graphics.FillRectangle(edge,0,0,f.Width,2);
        };
    }
    static readonly Color lav56=C(0xaf9eff);
    static void Ribbon56(Graphics canvas,int x,int y,int w,int h,Color left,Color right,double phase){
        var state56=canvas.Save();
        canvas.SmoothingMode=SmoothingMode.AntiAlias;
        using(var b=new LinearGradientBrush(new Point(x-1,y),new Point(x+w+1,y),left,right)){
            var dots=new PointF[65];
            for(int i=0;i<7;i++){
                double weight=1-Math.Abs(3-i)*0.23;
                b.LinearColors=new[]{A((int)(195*weight),left),A((int)(229*weight),right)};
                for(int j=0;j<=64;j++){
                    double t=j/64.0;
                    double v=Math.Sin(t*Math.PI)*(7*Math.Sin(t*9+i*0.44+phase)+(i-3)*2.4);
                    dots[j]=new PointF(x+(float)(t*w),y+(float)(v*h/32));
                }
                using(var pen=new Pen(b,i==3?1.75f:1f))canvas.DrawLines(pen,dots);
            }
        }
        canvas.Restore(state56);
    }
    Timer flow56;
    int frame56;
    void Enter56(){
        if(Visible)Tone129();
        if(quiet129||!Visible||!SystemInformation.IsMenuAnimationEnabled||SystemInformation.HighContrast)return;
        if(flow56==null){
            flow56=new Timer{Interval=20};
            flow56.Tick+=delegate{
                frame56=Math.Max(0,frame56-1);
                if(frame56==0||!Visible){flow56.Stop();frame56=0;}
                if(Visible)Invalidate(new Rectangle(21,57,875,67));
            };
            Disposed+=delegate{flow56.Dispose();};
        }
        frame56=10;flow56.Start();
    }
    void Heading56(string text,int symbol,int start,int width,Color end){
        Emblem55(g,symbol,24,75,41);
        Txt(text,77,95,23,white,true);
        Ribbon56(g,start,95,width,33,C(normal),end,2.6*frame56*frame56/100.0);
    }
    void Curve56(int series,Color shade){
        if(curves.Count<2)return;
        float step=454f/(curves.Count-1);
        using(var area=new LinearGradientBrush(new Point(85,323),new Point(85,490),A(74,shade),A(0,shade))){
            var vertices=new PointF[4];
            for(int i=1;i<curves.Count;i++){
                double a=curves[i-1][series],b=curves[i][series];
                if(a<0||b<0)continue;
                float x=85+i*step,y0=486-(float)Math.Min(a,100)*1.6f,y1=486-(float)Math.Min(b,100)*1.6f;
                vertices[0]=new PointF(x-step,486);vertices[1]=new PointF(x-step,y0);
                vertices[2]=new PointF(x,y1);vertices[3]=new PointF(x,486);
                g.FillPolygon(area,vertices);
                Line(x-step,y0,x,y1,shade,2.4f);
                if(i==curves.Count-1){Dot(x,y1,8,A(49,shade));Dot(x,y1,4,shade);Dot(x,y1,1.8f,white);}
            }
        }
    }
}
