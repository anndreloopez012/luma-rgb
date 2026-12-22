using System;
using System.Diagnostics;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Win32;

public sealed partial class LumaCollections {
    // Each horizon is rendered once. The compositor owns the animated light planes.
    internal static class Orbit120 {
        internal static readonly string[] Names={"Horizonte orbital","Aurora polar","Anillos de cobre"};
        internal static readonly string[] Texts={
            "Un disco de luz sobre hielo azul.",
            "Cortinas de luz sobre un fiordo de medianoche.",
            "Dos lunas sobre las dunas del planeta anillado."
        };
        static Color Color120(string hex){return (Color)ColorConverter.ConvertFromString("#"+hex);}
        static Brush Solid(string hex){return new SolidColorBrush(Color120(hex));}
        static LinearGradientBrush Ramp(string a,string b,double angle){
            return new LinearGradientBrush(Color120(a),Color120(b),angle);
        }
        static void Glow(DrawingContext dc,double x,double y,double w,double h,string hex){
            Color c=Color120(hex);
            dc.DrawEllipse(new RadialGradientBrush(c,Color.FromArgb(0,c.R,c.G,c.B)),null,new Point(x,y),w,h);
        }
        internal static ImageSource Draw(int scene){
            bool polar=scene==1;
            var random=new Random(240+scene);
            var image=new DrawingGroup{ClipGeometry=new RectangleGeometry(new Rect(0,0,2041,770))};
            using(var dc=image.Open()){
                dc.DrawRectangle(Ramp(polar?"01091A":"0B061A",polar?"156A72":"A13137",80),null,new Rect(0,0,2041,770));
                Glow(dc,1550,486,1050,385,polar?"682EDBB9":"AEFF8449");
                Glow(dc,1800,273,704,453,polar?"653844C9":"8775396B");
                for(int i=0;i<420;i++){
                    double r=.2+random.NextDouble()*.83;
                    dc.DrawEllipse(i%4==0?Brushes.LightBlue:Brushes.White,null,new Point(random.Next(2041),random.Next(558)),r,r);
                }
                if(polar){
                    // A folded, translucent auroral curtain traced by narrow flux lines.
                    for(int i=0;i<660;i++){
                        double x=760+i*2.1;
                        double y=234+72*Math.Sin(.006*x+.4)+42*Math.Cos(.016*x+1.7)+14*Math.Sin(.021*x);
                        double h=140+random.NextDouble()*140;
                        string c=i<360?"58FFD3":"98AEFF";
                        int opacity=(int)(Math.Min(1,i/100.0)*(i%7==0?80:40));
                        var pen=new Pen(Ramp("00"+c,opacity.ToString("X2")+c,87),3.4);
                        dc.DrawLine(pen,new Point(x-160,y-h),new Point(x,y+35));
                    }
                    Glow(dc,1532,342,192,192,"7524CCDC");
                    dc.DrawEllipse(Ramp("F4FFEF","5BA5AE",106),null,new Point(1532,342),86,86);
                    dc.PushClip(new EllipseGeometry(new Point(1532,342),86,86));
                    dc.DrawEllipse(Ramp("102443","175461",116),null,new Point(1554,329),77,77);
                    dc.Pop();
                    Glow(dc,1466,399,80,39,"65FFFFBB");
                }else{
                    // Shadowed gas giant and thin, inclined belts with a sharp day-night boundary.
                    Glow(dc,1530,310,398,320,"C6FFA875");
                    dc.PushTransform(new RotateTransform(-17,1503,316));
                    for(int i=0;i<45;i++)
                        dc.DrawEllipse(null,new Pen(Solid(i%4==0?"A6FFD4A3":"39D76B41"),.8+i%3),new Point(1503,316),293+i*4.7,48+i*.91);
                    var planet=new EllipseGeometry(new Point(1503,316),202,202);
                    dc.PushClip(planet);
                    var disk=Ramp("FFDDA7","1C102B",104);
                    disk.GradientStops.Add(new GradientStop(Color120("CC5342"),.42));
                    dc.DrawGeometry(disk,null,planet);
                    for(int i=0;i<235;i++){
                        double y=105+random.NextDouble()*418;
                        dc.DrawLine(new Pen(Solid(i%2==0?"1D482249":"13FFF1C7"),.5+random.NextDouble()*6),
                                      new Point(1280,y),new Point(1710,y+9));
                    }
                    dc.DrawEllipse(Ramp("470F1128","F90F091D",131),null,new Point(1540,359),208,208);
                    dc.Pop();
                    dc.PushClip(new RectangleGeometry(new Rect(960,316,1090,128)));
                    for(int i=0;i<45;i++)
                        dc.DrawEllipse(null,new Pen(Solid(i%4==0?"FFFFE1B1":"9DFFAB70"),1+i%3),new Point(1503,316),293+i*4.7,48+i*.91);
                    dc.Pop();dc.Pop();
                    dc.DrawEllipse(Ramp("FFE6C1","702A49",125),null,new Point(1815,274),36,36);
                    dc.DrawEllipse(Ramp("FFA16B","682442",143),null,new Point(1210,219),24,24);
                    Glow(dc,1204,535,620,104,"FFFFE394");
                }
                for(int layer=0;layer<5;layer++){
                    var shape=new StreamGeometry();
                    using(var path=shape.Open()){
                        path.BeginFigure(new Point(0,770),true,true);
                        double drift=0;
                        for(int x=0;x<=2052;x+=6){
                            drift=.91*drift+(random.NextDouble()-.5)*24;
                            double y=528+layer*47+Math.Sin(x*.008+layer)*28+
                                (polar?drift+Math.Sin(x*.023)*18-85*Math.Abs(Math.Sin((x-1470)*.0023)):
                                    Math.Sin(x*.004+layer*1.3)*19+Math.Sin(x*.015)*10);
                            path.LineTo(new Point(x,y),true,false);
                        }
                        path.LineTo(new Point(2052,770),true,false);
                    }
                    var color=polar?new[]{"367D8F","17556A","11364B","092038","060F23"}:new[]{"DA5D38","9B3637","61223D","38172C","120E21"};
                    var terrain=new LinearGradientBrush(Color120(color[layer]),Color120("050C18"),new Point(.5,0),new Point(.5,.92));
                    dc.DrawGeometry(terrain,new Pen(Solid(polar?"707DEAEF":"72FFC092"),1.35),shape);
                }
                dc.DrawRectangle(Ramp("FA040811","00040811",0),null,new Rect(0,0,1290,770));
                dc.DrawRectangle(Ramp("B7030712","00030912",90),null,new Rect(0,0,2041,118));
            }
            var drawing=new DrawingImage(image);
            // Freeze the generated landscape into a texture once, avoiding 1000+ paths per card.
            var visual=new DrawingVisual();
            using(var dc=visual.RenderOpen())dc.DrawImage(drawing,new Rect(0,0,2041,770));
            var result=new RenderTargetBitmap(2041,770,96,96,PixelFormats.Pbgra32);
            result.Render(visual);result.Freeze();
            return result;
        }
        internal static int Check(int bits){return bits<0||bits>15||(bits&3)>2?0:bits;}
        internal static int Read(){
            try{return Check((int)Registry.GetValue(@"HKEY_CURRENT_USER\Software\LumaPC","Panorama120",0));}
            catch{return 0;}
        }
        internal static bool Write(int bits){
            if(Check(bits)!=bits)return false;
            try{Registry.SetValue(@"HKEY_CURRENT_USER\Software\LumaPC","Panorama120",bits,RegistryValueKind.DWord);return true;}
            catch{return false;}
        }
    }

    ImageSource[] skies120;
    int skyBits120;
    void ApplySky120(){
        if(skies120==null||Application.Current==null)return;
        int n=skyBits120&3;
        if(skies120[n]==null)skies120[n]=Orbit120.Draw(n);
        Application.Current.Resources["LumaScene120"]=LowPower160?"still":n.ToString();
        Application.Current.Resources["LumaCosmos"]=skies120[n];
    }
    internal sealed partial class GameCenter {
        bool orbitPage120;
        int previousOrbit120;
        void OrbitSettings120(){
            SocialItem("orbit","\uE790","Fondos y ambiente","Paisaje, sonido de inicio y luces de la biblioteca.",
                Orbit120.Names[owner.skyBits120&3],()=>{previousOrbit120=cursor;OrbitPage120(owner.skyBits120&3);},Mint);
        }
        bool BackOrbit120(){
            if(!orbitPage120)return false;
            orbitPage120=false;
            FriendsPage();Select(previousOrbit120);return true;
        }
        void ChooseOrbit120(int index){
            int bits=owner.skyBits120;
            int next=index<3?(bits&~3)|index:bits^(index==3?4:8);
            if(!Orbit120.Write(next)){Hint62="No se guardó el cambio.";return;}
            owner.skyBits120=next;
            owner.ApplySky120();
            owner.UpdateLamp120();
            OrbitPage120(index);
        }
        void OrbitPage120(int focus){
            orbitPage120=true;
            int bits=owner.skyBits120,n=bits&3;
            bool rgb=(bits&4)!=0, sound=(bits&8)==0;
            ClearList("Fondos y ambiente","3 paisajes");
            Info("VISTA PREVIA",Orbit120.Names[n],Orbit120.Texts[n],"\uE790");
            if(owner.skies120!=null&&owner.skies120[n]!=null){
                var pic=new Image{Width=425,Height=183,Stretch=Stretch.UniformToFill,Source=owner.skies120[n],
                    Margin=new Thickness(0,15,0,2),Clip=new RectangleGeometry(new Rect(0,0,425,183),18,18)};
                feature.Children.Add(pic);
            }
            Note("El arte del juego tiene prioridad. El paisaje se muestra cuando falta un fondo.");
            for(int i=0;i<3;i++){
                int at=i;
                Item(new[]{"\uE701","\uE9CA","\uE708"}[i],Orbit120.Names[i],Orbit120.Texts[i],
                    n==i?"Seleccionado":"Aplicar",()=>ChooseOrbit120(at),new[]{Gold,Mint,"#FFB18B"}[i]);
            }
            Item("\uE706","Luz ambiental","En la biblioteca con Color fijo o Solo en juegos.",
                rgb?"Activada":"Desactivada",()=>ChooseOrbit120(3),Mint);
            Item("\uE767","Sonido de inicio","Respeta el volumen y el silencio de Playnite.",
                sound?"Activado":"Desactivado",()=>ChooseOrbit120(4),Blue);
            Item("\uE72B","Volver","Preferencias de la consola","B",()=>BackOrbit120(),Soft);
            Hint62="A    Aplicar      ·      B    Volver";
            Select(focus);
        }
    }

    // A short-lived, per-process envelope. Readers verify the foreground process,
    // freshness and consent. No screen capture or changes to profiles are needed.
    MemoryMappedFile orbitMap120;
    MemoryMappedViewAccessor orbitWriter120;
    DispatcherTimer orbitTimer120;
    FrameworkElement bootGlow120,orbitLight120;
    void UpdateLamp120(){
        bool light=artActive&&running&&!LowPower160&&(skyBits120&4)!=0;
        if(light&&orbitTimer120==null){
            orbitTimer120=new DispatcherTimer(DispatcherPriority.Background,dispatcher){Interval=TimeSpan.FromMilliseconds(120)};
            orbitTimer120.Tick+=PublishLamp120;orbitTimer120.Start();
        }
        if(!light&&orbitTimer120!=null){
            orbitTimer120.Stop();orbitTimer120.Tick-=PublishLamp120;orbitTimer120=null;
            CloseLamp120();
        }
    }
    void CloseLamp120(){
        if(orbitWriter120!=null){orbitWriter120.Write(0,0L);orbitWriter120.Dispose();orbitWriter120=null;}
        if(orbitMap120!=null){orbitMap120.Dispose();orbitMap120=null;}
    }
    void PublishLamp120(object sender,EventArgs args){
        try{
            FrameworkElement pulse=null;
            if(artActive&&running&&center==null&&launchGame==Guid.Empty&&Application.Current!=null&&
                Application.Current.MainWindow!=null&&Application.Current.MainWindow.IsActive){
                if(bootGlow120!=null && bootGlow120.IsVisible)pulse=bootGlow120;
                else{
                    string name="OrbitLight120_"+(skyBits120&3);
                    if(orbitLight120==null||!orbitLight120.IsLoaded||orbitLight120.Name!=name)
                        orbitLight120=FindElement(ConsoleRoot(),name);
                    if(orbitLight120!=null && orbitLight120.IsVisible)pulse=orbitLight120;
                }
            }
            if(pulse==null){CloseLamp120();return;}
            if(orbitMap120==null){
                using(var p=Process.GetCurrentProcess())
                    orbitMap120=MemoryMappedFile.CreateNew(@"Local\Luma.Orbit120."+p.Id,16,MemoryMappedFileAccess.ReadWrite);
                orbitWriter120=orbitMap120.CreateViewAccessor(0,16);
            }
            double glow=SystemParameters.ClientAreaAnimation&&!SystemParameters.HighContrast?pulse.Opacity:.28;
            orbitWriter120.Write(0,0L);
            orbitWriter120.Write(8,skyBits120);
            orbitWriter120.Write(12,(int)Math.Round(100*glow));
            System.Threading.Thread.MemoryBarrier();
            orbitWriter120.Write(0,DateTime.UtcNow.Ticks);
        }catch(Exception){CloseLamp120();}
    }

    // Original three-note cue. Computed as 16-bit mono PCM, played directly
    // from memory and never routed into Playnite's music or interface mixers.
    internal static byte[] Chime120(double gain){
        const int sample=22050,count=sample*3/2;
        using(var stream=new MemoryStream())
        using(var w=new BinaryWriter(stream)){
            w.Write(0x46464952);w.Write(36+count*2);w.Write(0x45564157);
            w.Write(0x20746D66);w.Write(16);w.Write((short)1);w.Write((short)1);
            w.Write(sample);w.Write(sample*2);w.Write((short)2);w.Write((short)16);
            w.Write(0x61746164);w.Write(count*2);
            double[] notes={146.83,220,369.99};
            for(int i=0;i<count;i++){
                double t=(double)i/sample,x=0;
                for(int j=0;j<3;j++){
                    double a=t-j*.165;if(a<0)break;
                    double p=2*Math.PI*a*notes[j];
                    x+=(Math.Sin(p)+.19*Math.Sin(2.004*p)+.07*Math.Sin(3.01*p))*
                        (1-Math.Exp(-22*a))*Math.Exp(-2.8*a);
                }
                double end=Math.Min(1,(1.5-t)*4);
                w.Write((short)(x*gain*8700*end*end));
            }
            return stream.ToArray();
        }
    }
    internal static double ChimeLevel120(object settings,bool muted,int bits){
        if(settings==null||muted||(bits&8)!=0||true.Equals(MusicDeck.Property(settings,"IsMusicMuted"))||
           true.Equals(MusicDeck.Property(settings,"IsSoundMuted")))return 0;
        double level=Convert.ToDouble(MusicDeck.Property(settings,"InterfaceVolume"));
        double music=Convert.ToDouble(MusicDeck.Property(settings,"BackgroundVolume"));
        return music>0&&level>0&&level<=1?level:0;
    }
}
