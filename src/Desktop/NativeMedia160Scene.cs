using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Title160=NativeLibrary159.Entry;

// An original deep-sky plate in linear light. Compute dust, the photon ring,
// far-side light bent around the shadow and the near-side disk just once.
// The foreground orbits and stellar scintillation have independent clocks.
internal static class NativeSky160 {
    static double Hash(int x,int y){
        unchecked{
            uint h=(uint)x*2654435761u^(uint)y*2246822519u;
            h=(h^(h>>16))*0x7feb352du;h=(h^(h>>15))*0x846ca68bu;
            return (h^(h>>16))*(1.0/4294967296.0);
        }
    }
    static double Noise(double x,double y){
        int a=(int)Math.Floor(x),b=(int)Math.Floor(y);
        x-=a;y-=b;x*=x*(3-2*x);y*=y*(3-2*y);
        double u=Hash(a,b)*(1-x)+Hash(a+1,b)*x;
        double v=Hash(a,b+1)*(1-x)+Hash(a+1,b+1)*x;
        return u+(v-u)*y;
    }
    static double Sq(double x){return x*x;}
    static int Film(double light){
        // A shoulder retains colour in the outer glow without clipping the core.
        return (int)(255.0*Math.Sqrt(light/(1.0+light))+.5);
    }
    internal static Bitmap Plate(){
        const int w=1640,h=640;
        var raster=new int[w*h];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            double dx=(x-960)/114.0,dy=(y-278)/114.0;
            double u=dx*.975897-dy*.21823,v=dx*.21823+dy*.975897;
            double r=Math.Sqrt(u*u+v*v),outside=Math.Max(0,r-1);
            double a=Noise(x*.0037+20,y*.0057),b=Noise(x*.014,y*.018+a*2.7),c=Noise(x*.05+b,y*.038);
            double grit=Hash(x,y);
            double cloud=Sq(.38*a+.30*b+.22*c+.10*grit);
            double belt=cloud/(1+Sq((dy-.34*dx+.10+(a-.5)*2.4)*.88));
            double dust=(.68+.32*grit)*(.22+cloud+4*belt)/(1+.28*r*r);
            double red=.00065+.014*dust+.012*belt,green=.0022+.063*dust+.036*belt,blue=.0067+.129*dust+.085*belt;
            double core=1/(1+Sq((r-.998)*12));
            if(r>.988){
                // Warm Doppler side, cold limb and narrow lens streaks.
                double hot=.56-.33*u/(r+.04)-.18*v/(r+.2);
                double glow=.31/(1+4*outside)+.9*core;
                double turbulence=.75+cloud*.6+.08*Math.Sin(119*r+6*b)+.05*Math.Sin(198*r+u*5);
                double bend=Math.Abs(r-1.05-.24*Sq(v/r));
                double shell=1/(1+Sq(6.3*bend));
                double fibers=Noise(r*84+b*1.7,v*5+u*3);
                double rim=(.37+1.56*hot)*(.04+.91*hot*hot)*glow*turbulence;
                double spark=(1.8*shell*(.09+Sq(fibers)*.56)+.4*glow)*hot;
                double filament=12/(1+Sq(240*(r-1.007)))+2.5/(1+Sq(100*(r-1.04)));
                red+=rim*1.39+spark*1.6+filament;
                green+=rim*.60+spark*.5+filament*.70;
                blue+=rim*.20+spark*.13+filament*.36+.18*(1-hot)*glow;
            }else{
                double inner=.25/(1+Sq(32*(r-.989)));
                red=.00025+inner;green=.00045+.51*inner;blue=.0013+.25*inner;
            }
            // A tilted, optically thin band crosses the event horizon.
            double offset=v-.31/(1+.47*u*u);
            double width=.082+.115/(1+.27*u*u);
            double dist=offset/width;
            double spread=1/(1+.134*u*u);
            double f=Noise(1.8*u+9,dist*9+.57*b);
            double line=Noise(4.1*u+7,dist*24+.45*b);
            double twist=.21*Math.Sin(u*2.6+dist*36+2.6*b)+.22*Math.Sin(dist*16-3*u+3*a);
            double lane=(.36+1.8*f*f+.84*line+.8*grit+twist)/(1+Sq(dist*1.8));
            double disk=spread*(1-.43*u/(1+Math.Abs(u)))*(.18/(1+Sq(dist*.42))+1.8*lane);
            double ray=spread*.67/(1+Sq((offset+.018)*110));
            if(r<1){double front=.018+.982/(1+Sq(1.48*dist));disk*=front;ray*=front;}
            double blueEnd=.62+.37*Math.Tanh((u-1.2)*1.3);
            red+=disk*2.32+ray*3.8;green+=disk*(.72+.30*blueEnd)+ray*2.96;blue+=disk*(.21+.51*blueEnd)+ray*1.54;
            raster[y*w+x]=unchecked((int)0xff000000)|(Film(red)<<16)|(Film(green)<<8)|Film(blue);
        }
        var sky=new Bitmap(w,h,PixelFormat.Format32bppPArgb);
        var bits=sky.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
        try{Marshal.Copy(raster,0,bits.Scan0,raster.Length);}finally{sky.UnlockBits(bits);}
        using(var paint=Graphics.FromImage(sky)){
            var random=new Random(231680);
            using(var ink=new SolidBrush(Color.White))for(int i=0;i<5400;i++){
                int x=random.Next(w),y=random.Next(h);
                if(Sq(x-960)+Sq(y-278)<13000)continue;
                ink.Color=Color.FromArgb(random.Next(17,153),i%7==0?Color.Bisque:Color.AliceBlue);
                paint.FillRectangle(ink,x,y,1,1);
            }
        }
        return sky;
    }
}

partial class Luz {
    sealed partial class NativeView159 {
        Bitmap universe160,skyStage160,skyLast160;
        // GDI+ ColorMatrix transforms every pixel, including the blank area
        // beneath the shelf. A pair of opaque, constant-alpha surfaces avoids
        // doing that conversion on each step of the short dissolve.
        static class Mix160 {
            [DllImport("gdi32.dll")]internal static extern IntPtr CreateCompatibleDC(IntPtr reference);
            [DllImport("gdi32.dll")]internal static extern IntPtr SelectObject(IntPtr dc,IntPtr bitmap);
            [DllImport("gdi32.dll")]internal static extern bool DeleteDC(IntPtr dc);
            [DllImport("gdi32.dll")]internal static extern bool DeleteObject(IntPtr handle);
            [DllImport("gdi32.dll")]internal static extern bool BitBlt(IntPtr dc,int dx,int dy,int w,int h,IntPtr src,int sx,int sy,int op);
            [DllImport("msimg32.dll")]internal static extern bool AlphaBlend(IntPtr dc,int dx,int dy,int w,int h,IntPtr src,int sx,int sy,int sw,int sh,int alpha);
        }
        IntPtr newSurface160,priorSurface160;
        void UnbindMix160(){
            if(newSurface160!=IntPtr.Zero)Mix160.DeleteObject(newSurface160);
            if(priorSurface160!=IntPtr.Zero)Mix160.DeleteObject(priorSurface160);
            newSurface160=priorSurface160=IntPtr.Zero;
        }
        bool Dissolve160(Graphics g,Point top,int w,int h,int dx,int dy,float progress){
            if(skyLast160==null||skyLast160.Size!=skyStage160.Size)return false;
            IntPtr dc=IntPtr.Zero,source=IntPtr.Zero,before=IntPtr.Zero;
            try{
                if(newSurface160==IntPtr.Zero)newSurface160=skyStage160.GetHbitmap();
                if(priorSurface160==IntPtr.Zero)priorSurface160=skyLast160.GetHbitmap();
                dc=g.GetHdc();
                source=Mix160.CreateCompatibleDC(dc);
                if(source==IntPtr.Zero)return false;
                before=Mix160.SelectObject(source,newSurface160);
                if(before==IntPtr.Zero||!Mix160.BitBlt(dc,top.X,top.Y,w,h,source,12-dx,8-dy,0xcc0020))return false;
                if(Mix160.SelectObject(source,priorSurface160)==IntPtr.Zero)return false;
                return Mix160.AlphaBlend(dc,top.X,top.Y,w,h,source,12,8,w,h,((int)(255*(1-progress)))<<16);
            }catch{return false;}
            finally{
                if(before!=IntPtr.Zero)Mix160.SelectObject(source,before);
                if(source!=IntPtr.Zero)Mix160.DeleteDC(source);
                if(dc!=IntPtr.Zero)g.ReleaseHdc(dc);
            }
        }
        bool generating160;
        long transition160=-1000;
        string scene160;
        async void PrepareSky160(){
            if(generating160||preview||universe160!=null)return;
            generating160=true;
            try{
                var image=await Task.Run(()=>NativeSky160.Plate());
                if(IsDisposed||ending159){image.Dispose();return;}
                universe160=image;Invalidate();
            }catch{}
        }
        void FreeScene160(){
            UnbindMix160();
            if(universe160!=null)universe160.Dispose();
            if(skyStage160!=null)skyStage160.Dispose();
            if(skyLast160!=null)skyLast160.Dispose();
            universe160=skyStage160=skyLast160=null;
        }
        static void Composite160(Graphics g,Image image,Rectangle rect,float opacity){
            if(image==null||opacity<=.001f)return;
            if(opacity>.997f){g.DrawImage(image,rect,0,0,image.Width,image.Height,GraphicsUnit.Pixel);return;}
            using(var attrs=new ImageAttributes()){
                var matrix=new ColorMatrix();matrix.Matrix33=Math.Min(1,opacity);
                attrs.SetColorMatrix(matrix);
                attrs.SetWrapMode(WrapMode.TileFlipXY);
                g.DrawImage(image,rect,0,0,image.Width,image.Height,GraphicsUnit.Pixel,attrs);
            }
        }
        static float Ease160(float n){
            n=Math.Max(0,Math.Min(1,n));
            return n*n*(3-2*n);
        }
        static void Orbit160(Graphics g,float x,float y,float time){
            var state=g.Save();
            g.TranslateTransform(x,y);g.RotateTransform(-12.6f);
            using(var star=new SolidBrush(Color.White))
            using(var pen=new Pen(Color.White,1.35f)){
                var rng=new Random(3113);
                for(int i=0;i<102;i++){
                    float dx=rng.Next(-590,670),dy=rng.Next(-378,360);
                    if(dx*dx+dy*dy<17800)continue;
                    float pulse=.5f+.5f*(float)Math.Sin(i*13.6+time*(.67+i%6*.24));
                    star.Color=Tone(i%5==0?0xffdb9b:0xc8f3ff,61+(int)(155*pulse));
                    float radius=1.05f+(.26f+i%4*.53f)*pulse;
                    g.FillEllipse(star,dx,dy,radius,radius);
                    if(i%8==1){
                        dx+=radius*.5f;dy+=radius*.5f;
                        pen.Color=Tone(0x93efff,(int)(75*pulse));
                        g.DrawLine(pen,dx-radius*3,dy,dx+radius*3,dy);
                        g.DrawLine(pen,dx,dy-radius*2,dx,dy+radius*2);
                    }
                }
                // Angular velocity falls with radius; the far side disappears
                // behind the dark body. Streams nearer the lens travel faster.
                for(int i=0;i<85;i++){
                    float radius=157+rng.Next(462);
                    double a=i*3.809+time*(.10+.80*Math.Pow(157/radius,1.5));
                    float dx=(float)Math.Cos(a)*radius;
                    float dy=(float)Math.Sin(a)*(15+radius*.022f)+34/(1+dx*dx*.000033f);
                    if(Math.Abs(dx)<126&&Math.Sin(a)<0)continue;
                    pen.Color=Tone(i%5==2?0xd0f7ff:0xffefbd,(int)(33+64*Math.Abs(Math.Sin(a))));
                    float tail=(float)(6.8*Math.Sin(a));
                    g.DrawLine(pen,dx,dy,dx+tail,dy+tail*.037f);
                }
                for(int i=0;i<20;i++){
                    float radius=117.6f+(i%11)*2.58f;
                    float start=i*73+(time*(15+i%4*3));
                    pen.Color=Tone(i%3==1?0xffb465:0xfff8e3,i%2==0?53:28);
                    g.DrawArc(pen,-radius,-radius,radius*2,radius*2,start,8+i%5*4);
                }
            }
            g.Restore(state);
        }
        static void Poster160(Graphics g,Image poster,float time){
            float scale=Math.Min(312f/poster.Width,370f/poster.Height);
            int w=Math.Max(1,(int)(poster.Width*scale)),h=Math.Max(1,(int)(poster.Height*scale));
            var rect=new Rectangle(1330-w/2,298-h/2+(int)(Math.Sin(.7*time)*4),w,h);
            for(int i=8;i>0;i--){
                var shadow=rect;shadow.Inflate(i*5,i*4);shadow.Offset(0,7);
                Box(g,shadow,0x000513,20,0,16+i*4);
            }
            var pad=rect;pad.Inflate(6,6);Box(g,pad,0x0b1725,185,0x57616b,22);
            var save=g.Save();
            using(var path=Shape(rect,17))g.SetClip(path,CombineMode.Intersect);
            g.DrawImage(poster,rect);g.Restore(save);
            using(var path=Shape(rect,17))
            using(var brush=new LinearGradientBrush(rect,Tone(0xfff0c0,185),Tone(0x7baec9,77),55f))
            using(var pen=new Pen(brush,1.6f))g.DrawPath(pen,path);
        }
        bool DrawScene160(Graphics g,Rectangle rect,Title160 item,bool still){
            if(rect.Width<2||rect.Height<2)return false;
            if(universe160==null){
                if(preview)universe160=NativeSky160.Plate();
                else PrepareSky160();
            }
            var saved=g.Save();
            float time=still?0:watch.ElapsedMilliseconds*.001f;
            try{
                g.TranslateTransform(rect.X,rect.Y);
                g.ScaleTransform(rect.Width/1600f,rect.Height/655f);
                var poster=item==null?null:Art(item.cover,true)??Art(item.cover);
                float cx=(poster!=null?971:1130)+(float)Math.Sin(time*.17)*10;
                float cy=283+(float)Math.Sin(time*.29)*5;
                if(universe160!=null){
                    float scale=1.064f+.022f*(float)Math.Sin(time*.21);
                    g.DrawImage(universe160,cx-960*scale,cy-278*scale,universe160.Width*scale,universe160.Height*scale);
                }else{
                    using(var b=new LinearGradientBrush(new Rectangle(0,0,1600,655),Tone(0x0f253e),Tone(night),77f))
                        g.FillRectangle(b,0,0,1600,655);
                    using(var brush=new SolidBrush(Tone(night)))g.FillEllipse(brush,cx-117,cy-117,234,234);
                }
                if(!still)Orbit160(g,cx,cy,time);
                if(poster!=null)Poster160(g,poster,time);
            }finally{g.Restore(saved);}
            return true;
        }
        static void Preview160(Graphics g,Bitmap frame,float opacity,bool online,long elapsed){
            float scale=Math.Min(780f/frame.Width,430f/frame.Height);
            int w=Math.Max(2,(int)(frame.Width*scale)),h=Math.Max(2,(int)(frame.Height*scale));
            int x=1162-w/2,y=305-h/2+(int)(18*(1-opacity));
            var rect=new Rectangle(x,y,w,h);
            var state=g.Save();
            using(var path=Shape(rect,24))g.SetClip(path,CombineMode.Intersect);
            Composite160(g,frame,rect,opacity);
            g.Restore(state);
            using(var shape=Shape(rect,24))
            using(var pen=new Pen(Tone(0xe5faff,(int)(opacity*90)),1.7f))g.DrawPath(pen,shape);
            if(opacity>.73f&&w>260){
                var tag=new Rectangle(rect.Right-233,rect.Y+14,216,35);
                Box(g,tag,night,215,0,16);
                TextAt(g,online?"STEAM    ·    SIN AUDIO":"LOCAL    ·    SIN AUDIO",tag,16,mint,true,true);
                using(var pen=new Pen(Tone(mint,175),2))
                    g.DrawLine(pen,x+28,y+1,x+28+(w-56)*Math.Min(1,elapsed/(online?15000f:20000f)),y+1);
            }
        }
        void DrawBackdrop160(Graphics g,Rectangle rect,Title160 item,Bitmap wall,bool gallery,bool still){
            long now=watch.ElapsedMilliseconds;
            bool frozen=still||quiet129||reduce160||!visible160||gallery;
            var poster=item==null||wall!=null?null:Art(item.cover,true)??Art(item.cover);
            // The foreground camera only translates. Render at the device's
            // pixel density, so idle frames can use a single unscaled blit.
            var points=new[]{new Point(rect.Left,rect.Top),new Point(rect.Right,rect.Bottom)};
            g.TransformPoints(CoordinateSpace.Device,CoordinateSpace.World,points);
            int w=points[1].X-points[0].X,h=points[1].Y-points[0].Y;
            if(w<1||h<1)return;
            bool bounded=w<=4096&&h<=2048;
            int pixels=bounded?w:1920,rows=bounded?h:786;
            string key=pixels+"x"+rows+"|"+(item==null?"":item.id)+"|"+(wall!=null?"wide":poster!=null?"box":"stars")+
                (universe160!=null&&wall==null?"+":"")+(gallery?"grid":"");
            if(key!=scene160){
                UnbindMix160();
                if(skyLast160!=null)skyLast160.Dispose();
                skyLast160=skyStage160;skyStage160=null;scene160=key;
                transition160=frozen||skyLast160==null?now-600:now;
            }
            float transition=frozen?1:Ease160((now-transition160)/490f);
            var stage=new Rectangle(0,0,1600,655);
            // Cache the final plate, including the high-resolution box art and
            // its shadow. Only the camera, stars and particles move per frame.
            if(skyStage160==null){
                skyStage160=new Bitmap(pixels+24,rows+16,PixelFormat.Format32bppPArgb);
                using(var paint=Graphics.FromImage(skyStage160)){
                    paint.Clear(Tone(night));paint.ScaleTransform((pixels+24)/1600f,(rows+16)/655f);
                    paint.SmoothingMode=SmoothingMode.AntiAlias;
                    paint.InterpolationMode=InterpolationMode.Bilinear;
                    if(wall!=null){
                        int high=Math.Max(495,Math.Min(667,(int)(1600.0*wall.Height/wall.Width)));
                        Cover(paint,wall,new Rectangle(0,0,1600,high));
                        Shade(paint,new Rectangle(0,high-126,1600,126),night,0,255,90);
                    }else DrawScene160(paint,stage,gallery?null:item,true);
                }
            }
            if(transition>=1&&skyLast160!=null){UnbindMix160();skyLast160.Dispose();skyLast160=null;}
            var state=g.Save();
            try{
                g.SetClip(rect,CombineMode.Intersect);
                g.InterpolationMode=InterpolationMode.Bilinear;
                float time=frozen?0:now*.001f;
                int pan=frozen?0:(int)Math.Round(9*Math.Sin(time*.28));
                int y=frozen?0:(int)Math.Round(4*Math.Sin(time*.33));
                int flow=(int)Math.Round(3*(1-transition));
                var target=new Rectangle(points[0].X-12+pan+flow,points[0].Y-8+y,pixels+24,rows+16);
                bool blended=bounded&&transition<1&&Dissolve160(g,points[0],w,h,pan+flow,y,transition);
                if(!blended){
                    var physical=g.Save();
                    if(bounded){
                        g.ResetTransform();
                        g.DrawImageUnscaled(skyStage160,target.X,target.Y);
                    }else Composite160(g,skyStage160,rect,1);
                    g.Restore(physical);
                }
                if(wall==null&&!gallery){
                    var orbit=g.Save();
                    if(poster!=null)g.SetClip(new Rectangle(0,0,1140,655),CombineMode.Intersect);
                    if(bounded)g.ResetTransform();
                    else target=rect;
                    g.TranslateTransform(target.X,target.Y);
                    g.ScaleTransform(target.Width/1600f,target.Height/655f);
                    Orbit160(g,poster!=null?971:1130,283,time);
                    g.Restore(orbit);
                }
                if(!frozen&&frame160!=null&&item!=null&&item.id==tracking160){
                    float opacity=Ease160((now-playing160)/410f)*(fade160>0?1-Ease160((now-fade160)/480f):1);
                    Preview160(g,frame160,opacity,streaming160,now-playing160);
                }
                if(transition<1&&!blended){
                    if(bounded){
                        g.ResetTransform();
                        Composite160(g,skyLast160,new Rectangle(points[0].X-12,points[0].Y-8,pixels+24,rows+16),1-transition);
                    }else Composite160(g,skyLast160,rect,1-transition);
                }
            }finally{g.Restore(state);}
        }
    }
}
