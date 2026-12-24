using System;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;

public sealed partial class LumaCollections {
    // The sky, celestial body and near field are independent, premultiplied
    // planes. Nothing in the baker retains pixels or WPF objects between scenes.
    internal static class DeepSpace155 {
        public static readonly string[] Names={
            "Umbral","Ópalo","Noche polar","Corona de fuego","Espiral de Amatista",
            "La línea del alba","Catedral de hielo","Polvo estelar","Mar de cobre","El faro"
        };
        public static readonly string[] Texts={
            "La luz de un disco de plasma se curva alrededor de la sombra central.",
            "Un gigante de anillos turquesa emerge sobre el océano.",
            "Cortinas de luz esmeralda sobre un fiordo helado.",
            "Una luna de roca cruza el borde de una estrella en erupción.",
            "Brazos de polvo violeta y cúmulos de estrellas jóvenes.",
            "Las últimas ciudades encendidas bajo un amanecer orbital.",
            "Un satélite de hielo entre agujas de cristal y niebla rosa.",
            "Una nube de gas iluminada desde dentro, más allá del cinturón de rocas.",
            "Un cielo de meteoros sobre las dunas de un mundo rojizo.",
            "Dos chorros de luz azul trazan el eje de un púlsar."
        };
        const int W=1632,H=616,N=512;
        const double Pi=Math.PI;
        static readonly int[] Hot={0xffb569,0x48f8e7,0x64ffc1,0xff7426,0xff97cd,0xffc985,0xffabbe,0xffac65,0xffa065,0x77faff};
        static readonly int[] Cold={0x39628a,0x3289c9,0x367eff,0x933349,0x7166ff,0x3896ff,0x698ce0,0x188bb8,0xbf4142,0x4351ff};
        static double Sat(double v){return v<0?0:v>1?1:v;}
        static double Rise(double lo,double hi,double x){
            double t=Sat((x-lo)/(hi-lo));return t*t*(3-2*t);
        }
        static double Halo(double x){return 1/(1+x*x);}
        static double Hyp(double x,double y){return Math.Sqrt(x*x+y*y);}
        static double Sq(double x){return x*x;}
        static double Fade(double x){return x*x*(3-2*x);}
        static uint Next(ref uint s){s^=s<<13;s^=s>>17;s^=s<<5;return s;}
        static double Random(ref uint s){return (Next(ref s)&0xffffff)/16777216.0;}

        // Periodic, as a surface has to meet its own longitude seam. Each
        // octave has its own lattice, with sub-texel sampling done later.
        static readonly float[] Field=Texture();
        static float[] Texture(){
            var tex=new float[(N+1)*(N+1)];
            uint seed=0x5feb0611;
            double weight=.96;
            for(int n=4;n<=N;n*=2){
                var src=new double[n*n];
                for(int j=0;j<src.Length;j++)src[j]=Random(ref seed)-.5;
                for(int y=0;y<N;y++){
                    double sy=y*n/(double)N;
                    int row=(int)sy*n,row2=(row+n)%(n*n);
                    double fy=Fade(sy-(int)sy);
                    for(int x=0;x<N;x++){
                        double sx=x*n/(double)N;
                        int i=(int)sx,k=(i+1)%n;
                        double fx=Fade(sx-i);
                        double a=src[row+i]*(1-fx)+src[row+k]*fx,b=src[row2+i]*(1-fx)+src[row2+k]*fx;
                        tex[y*(N+1)+x]+=(float)(weight*(a+(b-a)*fy));
                    }
                }
                weight*=.61;
            }
            for(int i=0;i<N;i++)tex[i*(N+1)+N]=tex[i*(N+1)];
            Array.Copy(tex,0,tex,N*(N+1),N+1);
            return tex;
        }
        static double F(double x,double y){
            int i=(int)(x+65536),j=(int)(y+65536);
            double a=x+65536-i,b=y+65536-j;
            int p=(i&511)+(j&511)*513;
            var z=Field;
            return (z[p]*(1-a)+z[p+1]*a)*(1-b)+(z[p+513]*(1-a)+z[p+514]*a)*b;
        }
        static int Byte(double n){return n<=0?0:n>=255?255:(int)n;}
        static int Tone(double n){return n<=0?0:n<143?(int)n:Byte(143+144*(n-143)/(n+1));}
        struct Light {
            public double r,g,b;
            public void Add(int c,double power){
                r+=(c>>16)*power;g+=((c>>8)&255)*power;b+=(c&255)*power;
            }
            public void Dim(double a){r*=a;g*=a;b*=a;}
            public void From(byte[] plane,int i,double amount){
                r+=plane[i+2]*amount;g+=plane[i+1]*amount;b+=plane[i]*amount;
            }
            public void Write(byte[] plane,int i,double coverage){
                int red=Tone(r),green=Tone(g),blue=Tone(b);
                int alpha=Byte(255*coverage);
                if(red>alpha)alpha=red;if(green>alpha)alpha=green;if(blue>alpha)alpha=blue;
                plane[i]=(byte)blue;plane[i+1]=(byte)green;plane[i+2]=(byte)red;plane[i+3]=(byte)alpha;
            }
        }

        static void Sky(byte[] bg,int scene,int row){
            int hot=Hot[scene],cold=Cold[scene];
            int salt=scene*65;
            double y=row-270;
            for(int px=0;px<W;px++){
                double x=px-1170;
                uint grain=(uint)(px+row*W+102379);
                double fine=(Random(ref grain)-.5)*.024;
                double a=F(.4*x+salt,.59*y+salt),b=F(.66*y+salt,.73*x-84);
                double billows=F((x+a*44)*.94,(y+b*47)*1.12+salt);
                double vapor=F(3*x+b*114,2.8*y+billows*72);
                double dust=.66*a+.48*b+.45*billows+.16*vapor+fine;
                double radius=Hyp(x,y);
                double band=Halo((y+x*(scene%2==0?.31:-.27)+a*150+b*65)/122);
                double cloud=Sat(.46+dust+.09*band);
                double weight=band*cloud*cloud;
                var light=new Light();
                light.Add(0x060b16,1+2*fine);
                light.Add(cold,.027+.10*cloud+.34*weight);
                light.Add(hot,.39*weight*Sat(.2+billows+b)+.10*cloud*Halo(radius/260));
                double line=0;
                switch(scene){
                    case 0:
                        light.Dim(.59);light.Add(hot,.14*Halo((radius-193)/77)*(.9+dust));break;
                    case 1:
                        line=Halo((row-414)/91.0)*(.65+.45*Halo(x/430))*(.95+.37*dust);
                        light.Add(0x16bfea,line*.72);light.Add(0xfff6d5,line*line*.54);break;
                    case 2:
                        light.Add(0x488ed7,.44*Halo((row-422)/102.0)*(.9+dust*.6));
                        for(int k=0;k<2;k++){
                            double u=px+row*(k==0?.18:-.31),ribbon=F(u*.92,158+k*135);
                            double floor=206+61*k+93*Math.Sin(.005*u-k*1.6)+ribbon*105;
                            double v=floor-row;
                            if(v< -65)continue;
                            double lines=Sat(.63+F(u*5,411+v*.02)+.27*F(u*25,62));
                            double curtain=Rise(-30,20,v)*Halo(v/(95+55*lines))*Halo((u-1140)/458);
                            light.Add(k==0?0x31f7ab:0x42bec8,curtain*(.47+lines*.61));
                            light.Add(0xb276fc,curtain*Rise(74,255,v)*(.67+.41*lines));
                            light.Add(0xafffdf,Halo((v-5)/18)*lines*.21);
                        }
                        break;
                    case 3:light.Dim(.55);light.Add(0xff511b,.2*Halo((radius-202)/154)*(.72+dust));break;
                    case 4:light.Dim(.84);light.Add(0x662692,.21*band);break;
                    case 5:light.Dim(.52);light.Add(0x296ad7,Halo((y-96+x*.21)/159)*.23);break;
                    case 6:
                        line=Halo((row-308+x*.19)/174);
                        light.Add(0xfa6b95,line*(.68+.43*dust));
                        light.Add(0xffc7ae,line*line*(.65+.56*billows));break;
                    case 7:
                        double u7=x+48*a+60*b,v7=y+115*billows;
                        double strand=F(u7*.74+220,v7*.97);
                        double ridge=F(1.45*x+110*strand,1.28*y+91*a);
                        double gas=dust+strand*.58+ridge*.55+vapor*.13;
                        double cavity=Hyp(x/310,y/210)-.9+gas*.73;
                        double influence=Halo((x-94)/459);
                        double wall=Halo(cavity*3.5)*influence;
                        light.Add(0x29dbff,Halo(radius/194)*(.65+gas));
                        light.Add(0x1a749e,wall*1.17);
                        light.Add(0xff8a49,wall*(.59+ridge+.73*billows));
                        light.Add(0xffdda2,Halo((cavity+.13)*15)*(.88+ridge)*influence);
                        light.Dim(.12+.88*Rise(-.65,-.19,gas));break;
                    case 8:
                        line=Halo((row-381+43*Math.Sin(x*.005))/138);
                        light.Add(0xff5916,line*(.82+.60*dust));
                        light.Add(0xffb05b,line*line*1.21);break;
                    default:light.Add(0x374bb5,.52*band*(.61+.43*dust));break;
                }
                light.Dim(.16+.84*Rise(166,1050,px));
                light.Write(bg,4*(px+row*W),1);
            }
        }

        static void Paint(byte[] field,int x,int y,int color,double power){
            if(x<0||y<0||x>=W||y>=H||power<.003)return;
            int p=(y*W+x)*4;
            int r=Byte(field[p+2]+(color>>16)*power);
            int g=Byte(field[p+1]+((color>>8)&255)*power);
            int b=Byte(field[p]+(color&255)*power);
            field[p+2]=(byte)r;field[p+1]=(byte)g;field[p]=(byte)b;
            field[p+3]=(byte)Math.Max(field[p+3],Math.Max(r,Math.Max(g,b)));
        }
        static void Star(byte[] field,int cx,int cy,int color,double luminosity,double radius,bool spike){
            int extent=(int)Math.Ceiling(radius*(spike?25:5));
            for(int v=-extent;v<=extent;v++)for(int u=-extent;u<=extent;u++){
                double d=(u*u+v*v)/(radius*radius);
                double intensity=luminosity*(Math.Exp(-d*.86)+.086/(1+d*.091));
                if(spike){
                    intensity+=luminosity*(.021/(1+d*.006)+.19*Halo(v*.9)*Halo(u/(6*radius))+.103*Halo(u)*Halo(v/(3*radius)));
                }
                if(spike)intensity*=Rise(625,259,d);
                Paint(field,cx+u,cy+v,color,intensity);
            }
        }
        static void Stars(byte[] field,int scene){
            uint rng=(uint)(138991+scene*307);
            int count=scene==7||scene==4?5550:2400;
            for(int i=0;i<count;i++){
                int cx=(int)(W*Random(ref rng)),cy=(int)(H*Random(ref rng));
                double rnd=Random(ref rng);
                double brightness=.057+Random(ref rng)*.32+Math.Pow(rnd,42)*1.4;
                int color=i%6==0?0xffd2a8:i%3==0?0x86bcff:0xe4f4ff;
                double gain=.22+.78*Rise(155,940,cx);
                if(scene==1||scene==2||scene==6||scene==8)gain*=1-Rise(174,400,cy);
                Star(field,cx,cy,color,brightness*gain,.34+Math.Pow(rnd,23)*1.11,rnd>.9987);
            }
        }

        // Differential rotation compresses the rear gas into two arcs. The gap
        // behind the nearer edge of the disk is the silhouette of the shadow.
        static void Singularity(ref Light p,ref double alpha,double x,double y){
            double u=.974*x-.226*y,v=.226*x+.974*y;
            double radius=Hyp(u,v);
            const double shadow=137;
            double horizon=radius-shadow;
            double ring=Hyp(u*.70,v)-181;
            if(v>0)ring=Hyp(u*.84,v*1.05)-156;
            double angle=Math.Atan2(v,u);
            double redshift=1+.62*Sat(-u/150);
            double bend=F(radius*7.6,angle*51+117);
            double gas=.7+.37*F(radius*2.8,angle*66)+.26*bend;
            if(horizon>0){
                double wing=Sat(Math.Abs(v)/46);
                double tail=ring<0?Halo(ring/7):Halo(ring/43);
                double swirls=Sat(.6+F(ring*17,angle*25-ring*2)+.57*F(ring*52,angle*74));
                double shroud=Halo(horizon/59)*(.53+.33*gas);
                p.Add(0xe7894d,(wing*tail*.58+.27*shroud)*redshift);
                p.Add(0xffbf72,wing*tail*redshift*swirls*1.21);
                p.Add(0xffedd2,(Halo(ring/3.9)*wing*gas*1.21+Halo(horizon/2)*2.0)*redshift);
                p.Add(0xf9a568,Halo((horizon-5)/7)*.77);
            }else{
                alpha=1;
                p.Add(0x08091a,.41);
                p.Add(0xf3ac60,Halo(horizon/2.4)*1.58);
            }
            double radial=Hyp(u,v/.095),width=11+.036*Math.Abs(u);
            double sample=radial+F(radial*3,angle*12)*9;
            double wisps=Sat(.55+F(sample*7,angle*31)+F(sample*21,angle*75)*.63);
            double mid=v-12*Halo(u/245);
            double depth=Halo(mid/width)*Halo((Math.Abs(u)-124)/316);
            double side=Rise(95,195,Math.Abs(u));
            double warm=1.33+.68*Sat(-u/190);
            double occlude=Math.Max(side,Rise(-23,12,v));
            double fold=.59+.44*F(mid*18+u*.1,u*.11)+.31*F(mid*49,u*.3);
            p.Add(0xeb5630,Halo(mid/(width*3))*occlude*.21*Halo(u/450));
            p.Add(0xff8834,depth*(.42+wisps)*occlude*warm);
            p.Add(0xffdb99,depth*(.56+fold)*occlude*warm);
            p.Add(0xfff7ed,Halo(mid/(width*.32))*(.88+fold)*Halo(u/352)*warm);
            p.Add(0xffd3aa,Halo((mid+5)/1.9)*2.15*Halo(u/560));
        }

        static void World(ref Light p,ref double opaque,double x,double y,double r,int kind){
            double d=Hyp(x,y)-r;
            bool earth=kind==5,ice=kind==6,magma=kind==3;
            if(d>0){
                if(d>r*1.2)return;
                double fade=Rise(r*1.18,r*.22,d);
                double n=F(x*2.4,y*2.4);
                double length=Sat(.48-x/r*.44-y/r*.53);
                if(magma){
                    double angle=Math.Atan2(y,x);
                    double whip=F(angle*2048/Pi,n*41+d*1.45);
                    double stream=Sat(.38+whip+.21*F(angle*4096/Pi,d*7));
                    p.Add(0xf33e11,Halo(d/66)*(.59+stream));
                    p.Add(0xff8718,Halo(d/(11+stream*21))*stream*1.3);
                    p.Add(0xffca58,Halo(d/5)*1.1);
                }else{
                    double h=earth?17:Math.Min(7,r*.056);
                    p.Add(earth?0x226fff:0x66beff,Halo(d/(h*2.6))*length*.4);
                    p.Add(earth?0x42bfff:0xb3ffff,Halo(d/h)*length*.78);
                    p.Add(0xffffff,Halo(d/(h*.26))*length*1.26);
                }
                p.Dim(fade);
                return;
            }
            opaque=1;
            double a=x/r,b=y/r,z=Math.Sqrt(Sat(1-a*a-b*b));
            double lat=b+.22*a+z*.28;
            double lon=128*Math.Atan2(a,z)/Pi;
            double n1=F(2.4*lon+121,141*b);
            double n2=F(6*lon+8*n1,451*b);
            double noise=F(18*lon+24*n1,918*b+12*n2);
            double texture=.62*n1+.44*n2+.35*noise+.22*F(x*7,y*7);
            double limb=1-z;
            double light=-a*.75-b*.63-z*(kind==2?.78:.17);
            double facing=Sat(.10+light+.15*texture);
            if(magma){
                double chasm=F(4*x+48*n2,4*y+33*n1);
                double hot=.11+.89*Sat(.5+.51*texture+.56*chasm+.45*F(x*11,y*11)+.52*F(x*3-212,y*4+117));
                p.Add(0xfc3708,.66+.38*z+.54*hot);
                p.Add(0xff9227,hot*(1.29-limb*.52));
                p.Add(0xffe342,hot*hot*(1.3+chasm));
                p.Add(0xfff5b1,Halo(d/6)*.74);
            }else if(earth){
                double shore=F(x*.83,y*3.8+54*texture)+.47*texture;
                double land=Rise(-.13,.10,shore);
                double day=Sat(-a*.90-b*.42-z+.18);
                double clouds=Rise(.2,.69,texture+.46*F(x*3.2,y*9))*day;
                p.Add(0x0a1830,.53);
                p.Add(0x11599a,day*(1-land*.6));
                p.Add(0x567983,land*day*Sat(.67+noise));
                p.Add(0xbedbff,clouds*.83);
                double city=Math.Max(0,F(x*28,y*35)+.48*n2+.41*noise);
                p.Add(0xffac4a,land*Sat(.8-day)*Math.Pow(city,4)*8);
                p.Add(0x338fee,Halo(d/38.0)*.66);
                p.Add(0x77ddff,Halo(d/11.0)*1.14);
            }else{
                p.Add(ice?0x172342:0x051329,.74+.12*texture);
                if(kind==1||kind==8){
                    double sweep=lat+(.026*n2+.038*n1+.004*noise);
                    double stripe=.42+.22*Math.Sin(47*sweep)+.71*F(27*a,1323*sweep)+.29*noise;
                    p.Add(kind==8?0xda502b:0x288b9c,(.64+.77*stripe)*facing);
                    p.Add(kind==8?0xffbf8c:0x9cfceb,(.5+.32*texture)*facing);
                    p.Add(0xffe0c4,Sat(stripe-.41)*facing*.88);
                }else{
                    double cuts=Math.Abs(F(1.6*x+24*n2,4*y+27*noise));
                    p.Add(ice?0xffbfb9:0x9cb8db,Sat(.72+texture)*facing);
                    p.Add(0xefffff,Halo(cuts/.034)*facing*.36);
                }
                p.Add(ice?0xffd3cb:0x64bfff,Math.Pow(limb,2.5)*Sat(.28+facing));
                p.Add(0xe1fcff,Halo(d/3)*Sat(.43+facing));
            }
        }
        static void RingWorld(ref Light p,ref double opaque,double x,double y,double r){
            double u=.929*x-.37*y,v=.37*x+.929*y;
            double radius=Hyp(u,v/.208);
            World(ref p,ref opaque,x,y,r,1);
            double rr=radius/r;
            if(rr<1.19||rr>2.45)return;
            if(v<0&&x*x+y*y<r*r)return;
            double noisy=F(radius*19,136);
            double bands=Sat(.48+.26*F(radius*4,73)+noisy*.32+.108*Math.Sin(radius*2.7));
            double gap=(1-Rise(1.61,1.63,rr)*Rise(1.72,1.70,rr))*(1-.76*Halo((rr-1.994)/.011));
            double shadow=1-Rise(22,89,u)*Rise(0,-17,v)*.95;
            double power=Rise(1.19,1.42,rr)*Rise(2.45,2.00,rr)*bands*gap*shadow;
            p.Dim(1-power*.58);p.Add(0xaefcea,power*(1.12+.51*noisy));
            p.Add(0x65d7ff,power*.24);
            p.Add(0xffdfc8,power*Halo((rr-1.77)/.16));
        }

        static void Galaxy(ref Light p,double x,double y){
            double u=.908*x-.419*y,v=(.419*x+.908*y)*2.04;
            double r=Hyp(u,v),ring=Math.Atan2(v,u);
            double roll=ring+2.5*Math.Log(1+r/67);
            double nx=r*Math.Cos(roll),ny=r*Math.Sin(roll);
            double a=F(nx*2.1,ny*1.86),b=F(nx*4.2,ny*6.2);
            double cloud=F(nx*.9+85*a,ny*2+b*48);
            double arms=Math.Cos(roll*3+a*.94+b*.83);
            double bridges=Math.Sin(roll*5-1.4+cloud*.55);
            double swath=Sat(.44+arms*.36+bridges*.2+a*.31+cloud*.23);
            double grain=F(nx*33,ny*32);
            double density=Halo(r/287)*Rise(663,374,r);
            double dark=Rise(-.42,.13,cloud+b+.24*grain);
            p.Add(0x8137d7,density*(.68+.72*swath));
            p.Add(0x66c5ff,swath*density*dark*(.96+grain*.53));
            p.Add(0xf082b6,density*Sat(a+b+.33)*(.35+swath));
            p.Add(0xffadd0,Halo(r/118)*1.1);
            p.Dim(.52+.48*dark);
            p.Add(0xffc797,Halo(r/67)*1.62);
            p.Add(0xfffcef,Halo(r/23)*3);
            p.Add(0xfff2e3,density*2.6*swath*swath*Rise(.17,.7,grain));
        }

        static void Pulsar(ref Light p,double x,double y){
            double u=x*.94+y*.34,v=-x*.34+y*.94;
            double r=Hyp(u,v),theta=Math.Atan2(v,u);
            double a=F(u*2,v*2);
            double coil=theta+r/35+.25*a;
            double lobe=Math.Abs(v)-64*Math.Sin(u*.018+1.2);
            double drift=u+9*Math.Sin(v*.02)+a*6;
            p.Add(0x2563ff,Halo(r/261)*.5);
            for(int j=0;j<4;j++){
                double arc=r-(87+37*j)*Sq(Math.Cos(theta+r*.0011))-(22+j*10);
                p.Add(0x51b4ff,Halo(arc/(2+j))*(.35+.6*F(arc*3,theta*46+12*j)));
                p.Add(0x243ce0,Halo(arc/12)*.56);
            }
            double disk=Hyp(u,v*3.3);
            double dust=F(7*disk,theta*27);
            p.Add(0x5b65ff,Halo(v/13)*Halo(u/296)*(.61+dust));
            p.Add(0x7a46f7,Halo(lobe/30)*Halo(u/225)*Math.Abs(Math.Cos(2*coil)));
            p.Add(0x88ffff,Halo((disk-102)/27)*(.74+dust));
            double strength=Halo(v/224)*(.94+F(v*1.1,u*4)*.61);
            p.Add(0x1187ef,Halo(drift/(19+Math.Abs(v)*.13))*strength);
            p.Add(0x58fcff,Halo(drift/(5+Math.Abs(v)*.029))*strength*1.68);
            p.Add(0xf2ffff,Halo(r/44)*1.81+Halo(drift/2)*strength*1.45);
        }
        static void Bodies(byte[] plane,int scene,int row){
            for(int px=50;px<W;px++){
                double x=px-1170,y=row-270;
                var p=new Light();double alpha=0;
                switch(scene){
                    case 0:Singularity(ref p,ref alpha,x,y);break;
                    case 1:
                        RingWorld(ref p,ref alpha,x-59,y+29,146);
                        if(x< -100&&y<0)World(ref p,ref alpha,x+187,y+129,31,2);
                        break;
                    case 2:
                        if(x>50&&y<17)World(ref p,ref alpha,x-189,y+101,61,2);
                        break;
                    case 3:
                        World(ref p,ref alpha,x-21,y,193,3);
                        double e=Hyp(x-78,y-39)-164;
                        if(e<0){p=new Light();p.Add(0x170e16,.46);alpha=1;}
                        p.Add(0xff7633,Halo(e/2.9)*.66);
                        break;
                    case 4:Galaxy(ref p,x-8,y+16);break;
                    case 5:
                        World(ref p,ref alpha,x-344,y-841,809,5);
                        double flare=Hyp(x+33,y-125);
                        p.Add(0xff610d,Halo(flare/107)*.76);
                        p.Add(0xffd291,Halo(flare/44)*1.88);
                        p.Add(0xffefba,Halo((y-125+(x+33)*.526)/1.75)*Halo((x+33)/199)*1.34);break;
                    case 6:
                        World(ref p,ref alpha,x+29,y+109,112,6);
                        if(x>88)World(ref p,ref alpha,x-190,y+120,25,2);
                        break;
                    case 7:
                        double a=F(x+121,y*2),m=F(2.7*x+53*a,y+91*a);
                        double n=F(7*x+15*m,y*5+32*a);
                        double pillar=42+82*m+15*n+47*a-32*Math.Sin(y*.012)-y*.18;
                        double cut=Math.Abs(x-y*.56+51)-pillar;
                        double z=Rise(-199,-24,y+a*98+m*68)*Halo(y/243);
                        alpha=Rise(4,-6,cut)*z;
                        p.Add(0x132538,(.82+.48*m)*alpha);
                        p.Add(0xff9445,Halo(cut/24)*z*(.66+n*.5));
                        p.Add(0xffedbb,Halo(cut/4)*z*(.94+m));
                        break;
                    case 8:
                        World(ref p,ref alpha,x-94,y+123,115,8);
                        if(x< -52)World(ref p,ref alpha,x+146,y+71,41,2);
                        break;
                    case 9:Pulsar(ref p,x+39,y-17);break;
                }
                p.Dim(Rise(138,888,px));
                p.Write(plane,(row*W+px)*4,alpha);
            }
        }

        // Multiple ridgelines, a directional rock fabric, fractured snow cover
        // and aerial perspective. Work by column, keeping the skyline coherent.
        static void Ridge(byte[] fg,int scene,int x){
            bool ice=scene==6;
            bool fire=scene==3;
            double u=x-1170;
            double prominence=Math.Min(1,Math.Abs(u/377));
            double gap=scene==6?1.11:scene==0?.26:.56;
            double rise=gap*(.18+.82*prominence);
            double px=scene*129+x;

            for(int n=0;n<4;n++){
                double t=px+313*n;
                double ridge=Math.Abs(F(t*.46,83+scene*18));
                double coarse=F(t*1.12,61+n*11);
                double broken=F(t*4,41+n*66);
                double detail=F(t*19,171+n*52);
                double h=442+n*44-rise*(160+291*ridge+93*coarse+38*broken+14*detail);
                if(scene==6)h-=42*prominence+150*Sq(ridge);
                if(scene==0)h+=25+36*Math.Sin(px*.008+n*2);
                int floor=(int)Math.Max(0,h);
                for(int y=floor;y<H;y++){
                    double dy=y-h;
                    double crack=F(6*t+dy*1.8,y*2.1+131*n);
                    double stratum=F(2.45*t+dy*.67+crack*19,y*.7);
                    double face=F(t*.98+stratum*29,y*.48+n*136);
                    double fleck=F(x*33,y*27);
                    double texture=Sat(.32+.74*face+.52*stratum+.42*crack+.31*fleck);
                    double frost=Rise(.13,.68,texture+.18*crack+(.25-dy/122));
                    double slope=Sat(.5+1.82*(F(t*1.12+5,61+n*11)-coarse));
                    double lit=(.14+.86*slope)*(.53+.47*texture);
                    double distance=1-n*.285;
                    double haze=Rise(5,154,dy);
                    var light=new Light();
                    light.Add(ice?0x224980:fire?0x471717:0x112739,.33+.38*texture);
                    light.Add(Cold[scene],distance*(.19+lit*.27+haze*.36));
                    light.Add(fire?0xff753a:ice?0x98d8ff:0x5b9fc9,(.14+lit)*texture*distance*.59);
                    light.Add(ice?0xfffffa:Hot[scene],(ice?.68:.24)*frost*(.36+lit)*distance);
                    light.Add(Hot[scene],(.47+.23*Halo(u/264))*distance*(.25+.67*Halo(dy/19)));
                    light.Dim((1-.39*Rise(425,617,y))*(.20+.80*Rise(194,1030,x)));
                    light.Write(fg,4*(y*W+x),1);
                }
            }
        }

        static void Ocean(byte[] fg,byte[] body,byte[] sky,int scene,int row){
            int horizon=scene==1?407:444;
            if(row<horizon)return;
            double distance=(row-horizon)/(double)(H-horizon);
            double v=Math.Log(1+10*distance)*432;
            for(int px=0;px<W;px++){
                double a=F(px*.51,v*5),b=F(px*.3,v*11);
                double chop=F(px*1.9+33*a,v*27+15*b);
                double ripple=.64*a+.53*b+.46*chop;
                int sourceY=(int)(horizon-3-(row-horizon)*1.04+ripple*(32+distance*264));
                sourceY=Math.Max(0,Math.Min(horizon-1,sourceY));
                int sourceX=Math.Min(W-1,Math.Max(0,(int)(px+chop*36*distance)));
                int at=4*(sourceY*W+sourceX);
                double energy=Sat(.72+ripple*.65)*(.77-.43*distance);
                var light=new Light();
                light.From(sky,at,energy*(1-body[at+3]/255.0));
                light.From(body,at,energy);
                light.Add(0x133a5c,.54+.64*ripple);
                light.Add(Hot[scene],Sat(chop+.5*b+.22*a-.27)*.48*Halo((px-1140)/315.0));
                light.Dim(.15+.85*Rise(130,990,px));
                light.Write(fg,(row*W+px)*4,1);
            }
        }

        static void Dunes(byte[] fg,int x){
            double near=Rise(168,1087,x);
            for(int n=0;n<5;n++){
                double z=x+n*78;
                double arc=48*Math.Sin(z*.006+n*.66)+16*Math.Cos(z*.015-n*.42);
                double h=397+n*51+arc+F(x*.65,67*n)*10;
                for(int row=(int)h;row<H;row++){
                    double v=row-h;
                    double wave=.72*(z-82*n)+.33*row+F(.14*x,.7*row)*14+F(.76*x,row*.93)*2.8;
                    double striations=.5+.5*Math.Sin(wave);
                    double cliff=672+201*Math.Sin(row*.009+n*.87)+483*Math.Cos(n*1.84);
                    double edge=Rise(.097,-.04,Math.Cos((x+.47*v-cliff)*.0071+.21*n));
                    double texture=.74+.09*striations+.21*F(x*23,row*31)+.11*F(x*1.1,row*3.17);
                    double light=(.3*Halo(v/38)+.71*edge*Halo(v/144)+.49*Halo(v/3))*texture;
                    var dust=new Light();
                    dust.Add(0x4c1422,.72+.22*texture);
                    dust.Add(0xff5b1c,(light+.48)*(1-n*.165));
                    dust.Add(0xffb659,light*light*(1-n*.21));
                    dust.Add(0xffcd83,Halo(v/1.3)*.69*(1-.19*n));
                    dust.Dim((.24+.76*near)*(1-Rise(470,H,row)*.47));
                    dust.Write(fg,4*(row*W+x),1);
                }
            }
        }
        static void Shore(byte[] fg,int x){
            double edge=Sat(Math.Abs(x-1150)/422.0);
            double peak=.98*edge*(.55+.85*Math.Abs(F(.59*x,219)));
            double amp=120*peak;
            double h=455-amp*(.8+.67*F(x*1.33,53)+.29*F(x*6,101)+.087*F(x*22,32));
            for(int y=(int)h;y<=451;y++){
                double v=y-h;
                double face=F(x*4+v*1.28,y*4)+.4*F(x*23,y*17);
                double snow=Rise(-.15,.45,face-.013*v)*Halo(v/31);
                var c=new Light();
                c.Add(0x0c1e34,.72+.41*face);
                c.Add(0x6ea9cd,snow*.51);
                c.Add(0x9dfdf5,Halo(v/4.3)*.18);
                c.Dim(.16+.84*Rise(153,814,x));
                c.Write(fg,4*(y*W+x),1);
                int reflection=(902-y)+(int)(F(1.8*x,24*y)*13);
                if(reflection>451&&reflection<H){
                    c.Dim(.66);
                    c.Write(fg,4*(reflection*W+x),1);
                }
            }
        }
        static void ForeStars(byte[] layer){
            uint seed=3118779;
            for(int i=0;i<800;i++){
                int x=(int)(Random(ref seed)*W),y=(int)(Random(ref seed)*H);
                Star(layer,x,y,i%3==0?0xffaae2:0xccf6ff,(.03+Sq(Random(ref seed))*.77)*Rise(213,918,x),.44+Random(ref seed),false);
            }
            Star(layer,946,155,0xffc1e0,1.93,2.27,true);
            Star(layer,1384,419,0xf4e7ff,2.94,3.81,true);
            Star(layer,826,311,0xa7dbff,2.68,2.94,true);
        }
        static void TidalMoon(byte[] fg,int y){
            if(y<140)return;
            for(int x=1114;x<W;x++){
                double u=x-1670,v=y-714;
                double d=Hyp(u,v)-377;
                if(d>195)continue;
                var light=new Light();
                if(d<0){
                    double ground=F(x*.87,4*y)+.68*F(x*5,9*y)+.46*F(x*33,29*y);
                    light.Add(0x090c1d,.63+.33*ground);
                    light.Add(0x404dbe,Halo(d/19)*(.38+ground*.56));
                }
                light.Add(0x2756ff,Halo(d/29)*.56);
                light.Add(0x5fd7ff,Halo(d/6)*.81);
                light.Add(0xf0ffff,Halo(d/2)*1.19);
                light.Write(fg,4*(y*W+x),d<=0?1:0);
            }
        }
        static void Rocks(byte[] fg,int scene){
            uint state=(uint)(scene*1979+194);
            for(int k=0;k<350;k++){
                double t=Random(ref state);
                double cx=100+Random(ref state)*1600;
                double z=Random(ref state);
                double cy=435+(cx-1250)*(scene==9?-.21:.14)+Math.Sin(cx/317)*64+(z-.43)*246;
                double size=1+Math.Pow(t,10)*29;
                size*=.34+.75*Random(ref state);
                if(k==349){cx=1502;cy=566;size=62;}
                if(k==348){cx=865;cy=479;size=27;}
                if(k==347){cx=1548;cy=187;size=17;}
                for(int py=Math.Max(0,(int)(cy-size*1.4));py<Math.Min(H,cy+size*1.4);py++)
                    for(int px=Math.Max(0,(int)(cx-size*1.4));px<Math.Min(W,cx+size*1.4);px++){
                        double a=(px-cx)/size,b=(py-cy)/size;
                        double rock=F(116*a+3*k,91*b);
                        double r=Hyp(a,b*1.25)+rock*.37;
                        if(r>=1)continue;
                        double grit=F(a*414,b*421);
                        double bright=Sat(-b*.61-a*.57+grit*.65+rock*.47)*(.61+.48*grit);
                        var tone=new Light();
                        tone.Add(0x12192c,.68+.44*rock);
                        tone.Add(Cold[scene],bright*(.39+.19*rock));
                        tone.Add(Hot[scene],bright*(.11+.86*Sq(r)));
                        tone.Dim(.26+.74*Rise(234,857,px));
                        tone.Write(fg,4*(py*W+px),1);
                    }
            }
        }
        static void Streaks(byte[] fg,int scene){
            uint state=(uint)(scene*7803+1947);
            for(int k=0;k<(scene==8?21:3);k++){
                int x=678+(int)(943*Random(ref state)),y=20+(int)(231*Random(ref state));
                double slope=.39+.30*Random(ref state),power=Random(ref state)*.53;
                if(scene==8)power*=2.7;
                int len=(int)(165*power)+17;
                for(int i=0;i<len;i++){
                    double pos=y-i*slope;
                    int j=(int)pos;
                    double visibility=Sq(1-i/(double)len)*power;
                    Paint(fg,x+i,j,0xb7f2ff,visibility*(1-pos+j));
                    Paint(fg,x+i,j+1,0xb7f2ff,visibility*(pos-j));
                }
                Star(fg,x,y,0xe2f7ff,power*2.34,.89,false);
            }
        }
        public static BitmapSource[] Render(int scene){
            if(scene<0||scene>=Names.Length)scene=0;
            var pixels=new[]{new byte[W*H*4],new byte[W*H*4],new byte[W*H*4]};
            var sky=pixels[0];var body=pixels[1];var near=pixels[2];
            var options=new ParallelOptions{MaxDegreeOfParallelism=2};
            Parallel.For(0,H,options,row=>{Sky(sky,scene,row);Bodies(body,scene,row);});
            Stars(sky,scene);
            switch(scene){
                case 2:Star(sky,1004,138,0xfff9ff,2.73,2.3,true);break;
                case 3:Star(body,1094,369,0xffb479,3.8,3.45,true);break;
                case 4:Star(body,1178,254,0xffcbeb,2.72,3.5,true);break;
                case 5:Star(body,1137,395,0xfffbe4,4.56,5.8,true);break;
                case 6:Star(body,1236,215,0xffe4ea,3.67,4.6,true);break;
                case 7:
                    Star(body,1295,180,0xffeccc,2.42,3.93,true);
                    Star(body,1007,286,0xb8efff,3.31,3.2,true);
                    Star(body,941,326,0xfff4fc,1.58,1.8,true);break;
                case 8:Star(body,1285,255,0xffc77d,3.25,4.61,true);break;
                case 9:Star(body,1131,287,0xc2fcff,3.45,5.1,true);break;
            }
            if(scene==1||scene==2){
                Parallel.For(0,H,options,y=>Ocean(near,body,sky,scene,y));
                if(scene==2)Parallel.For(0,W,options,x=>Shore(near,x));
            }
            else if(scene==4)ForeStars(near);
            else if(scene==9)Parallel.For(0,H,options,y=>TidalMoon(near,y));
            else if(scene==8)Parallel.For(0,W,options,x=>Dunes(near,x));
            else if(scene==7)Rocks(near,scene);
            else if(scene!=5)Parallel.For(0,W,options,x=>Ridge(near,scene,x));
            if(scene==5||scene==8||scene==2||scene==6||scene==1)Streaks(near,scene);
            var result=new BitmapSource[3];
            for(int i=0;i<3;i++){
                result[i]=BitmapSource.Create(W,H,96,96,PixelFormats.Pbgra32,null,pixels[i],W*4);
                result[i].Freeze();
            }
            return result;
        }
    }
}
