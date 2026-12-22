using System;
using System.Windows.Media;
using System.Windows.Media.Imaging;

public sealed partial class LumaCollections {
    // A transparent field of sheared plasma, independent of the background art.
    // Sample only the annulus. The angular noise is periodic, including across
    // the atan2 seam. Different shells rotate at different rates in the compositor.
    internal static class Accretion151 {
        const int Side=768,Period=2048;
        static double Clamp(double x){return Math.Max(0,Math.Min(1,x));}
        static double Noise(double[] v,double x,int period=Period,int offset=0){
            int i=(int)Math.Floor(x);
            double t=x-i;
            i=((i%period)+period)%period;
            return v[offset+i]+(v[offset+(i+1)%period]-v[offset+i])*t*t*(3-2*t);
        }
        internal static BitmapSource Bake(){
            var random=new Random(4715);
            var lut=new double[Period];
            for(int i=0;i<lut.Length;i++)lut[i]=random.NextDouble()-.5;
            var pixels=new byte[Side*Side*4];
            const double center=(Side-1)*.5;
            for(int y=0;y<Side;y++)for(int x=0;x<Side;x++){
                double u=x-center,v=y-center,rr=u*u+v*v;
                if(rr<205*205||rr>=379*379)continue;
                double r=Math.Sqrt(rr);
                double angle=Math.Atan2(v,u)/(2*Math.PI);
                double depth=(r-205)/174;
                // Differential shear and three frequencies of turbulence.
                double arc=angle*8+Math.Log(r/205)*6.4;
                double gas=Noise(lut,arc,8)+.42*Noise(lut,3*arc,24,72)+.19*Noise(lut,9*arc,72,231);
                double bent=r+gas*(6+depth*12)+2*Noise(lut,angle*16+depth*4,16,638);
                double dust=Noise(lut,bent*.32+1070)+.54*Noise(lut,bent*.93+1198);
                double fine=Noise(lut,angle*128+depth*30,128,1520)*.28;
                double e=Clamp(.46+gas*.87+dust*.97+fine);
                double envelope=Clamp((r-205)/10)*Math.Pow(1-depth,1.75);
                double a=Clamp((.055+e*e*.94)*envelope);
                int p=(y*Side+x)*4;
                pixels[p+3]=(byte)(a*255);
                pixels[p+2]=(byte)(a*(45+210*Clamp(e*1.68)));
                pixels[p+1]=(byte)(a*(16+228*e));
                pixels[p]=(byte)(a*(10+199*e*e));
            }
            var bitmap=BitmapSource.Create(Side,Side,96,96,PixelFormats.Pbgra32,null,pixels,Side*4);
            bitmap.Freeze();
            return bitmap;
        }
    }
}
