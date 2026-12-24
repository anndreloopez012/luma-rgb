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
        ConfigureSky155();
    }
    // One worker and one pending request. Rapid navigation coalesces previews.
    // The UI holds at most two banks during a dissolve and one prefetched scene.
    sealed class SpaceFrame155 {
        internal int index;
        internal BitmapSource[] planes;
        internal SpaceFrame155(int scene,BitmapSource[] images){index=scene;planes=images;}
    }
    const int SceneCount155=10;
    const int Legacy155=10;
    const double ChangeAfter155=35;
    static readonly string[] spectrum155={"#FFD19C","#71F9F0","#60F0CA","#FFA25D","#BD9AFF","#55BFFF","#72DCF8","#FF9CCC","#FFA975","#77C4FE"};
    static readonly int[] order155={1,4,6,3,5,7,8,9,2,0};
    int chosen155=-1,activeScene155=-1,epoch155;
    bool always155,working155,motion155;
    string bank155;
    double age155;
    long tick155;
    DispatcherTimer skyClock155;
    SpaceFrame155 current155,next155;
    Action queued155;
    static int Valid155(int choice){return choice>=-1&&choice<Legacy155+3?choice:-1;}
    static int Following155(int scene){
        int slot=Array.IndexOf(order155,scene);
        return order155[(slot+1)%order155.Length];
    }
    static string Title155(int scene){
        return scene<0?"Rotación automática":scene<SceneCount155?DeepSpace155.Names[scene]:Orbit120.Names[scene-Legacy155];
    }
    static string Describe155(int scene){
        return scene<0?"Diez paisajes espaciales. Cambia cada 35 s en la biblioteca.":scene<SceneCount155?DeepSpace155.Texts[scene]:Orbit120.Texts[scene-Legacy155];
    }
    const string Settings155=@"HKEY_CURRENT_USER\Software\LumaPC";
    void ReadSky155(){
        try{
            chosen155=Valid155((int)Registry.GetValue(Settings155,"Paisaje155",-1));
            always155=1.Equals(Registry.GetValue(Settings155,"FondoSiempre155",0));
        }catch{chosen155=-1;always155=false;}
    }
    void StopSky155(){
        if(skyClock155!=null){
            skyClock155.Stop();skyClock155.Tick-=SkyTick155;skyClock155=null;
        }
        epoch155++;queued155=null;next155=current155=null;bank155=null;activeScene155=-1;
        if(Application.Current==null||!Application.Current.Dispatcher.CheckAccess())return;
        var r=Application.Current.Resources;
        foreach(string bank in new[]{"A","B"})Release155(bank);
        foreach(string key in new[]{"LumaFade155","LumaMove155","LumaAlways155"})r.Remove(key);
    }
    static void Release155(string slot){
        if(slot==null)return;
        var r=Application.Current.Resources;
        r.Remove("LumaLayer155"+slot);
        for(int i=0;i<3;i++)r.Remove("LumaDepth155"+slot+i);
        r.Remove("LumaTint155"+slot);
    }
    bool CanMove155 {
        get{return !LowPower160&&SystemParameters.ClientAreaAnimation&&!SystemParameters.HighContrast;}
    }
    void UpdateMotion155(bool enabled){
        motion155=enabled;
        var r=Application.Current.Resources;
        string key=enabled?"on":"off";
        if(!Object.Equals(r["LumaMove155"],key))r["LumaMove155"]=key;
        string original=enabled?(bank155==null?(skyBits120&3).ToString():"deep"):"still";
        if(!Object.Equals(r["LumaScene120"],original))r["LumaScene120"]=original;
    }
    void ConfigureSky155(){
        if(!artActive||!running||dispatcher==null||Application.Current==null||skies120==null)return;
        if(skyClock155==null){
            skyClock155=new DispatcherTimer(DispatcherPriority.Background,dispatcher){Interval=TimeSpan.FromMilliseconds(480)};
            skyClock155.Tick+=SkyTick155;skyClock155.Start();
        }
        int cycle=++epoch155;queued155=null;age155=0;tick155=Stopwatch.GetTimestamp();
        Application.Current.Resources["LumaAlways155"]=always155?"sky":"cover";
        UpdateMotion155(CanMove155);
        if(chosen155>=Legacy155){
            activeScene155=chosen155;
            bank155=null;current155=next155=null;
            Release155("A");Release155("B");
            UpdateMotion155(CanMove155);
        }else if(chosen155>=0){
            int fixedScene=chosen155;
            Request155(fixedScene,frame=>{
                if(cycle==epoch155&&chosen155==fixedScene&&frame!=null)Show155(frame);
            });
        }
    }
    long drop155;
    void SkyTick155(object sender,EventArgs e){
        if(!artActive||!running||Application.Current==null)return;
        long now=Stopwatch.GetTimestamp();
        double delta=Math.Min(1,Math.Max(0,(now-tick155)/(double)Stopwatch.Frequency));tick155=now;
        if(drop155>0&&now>=drop155){
            drop155=0;
            if(bank155!=null)Release155(bank155=="A"?"B":"A");
        }
        var window=Application.Current.MainWindow;
        bool live=window!=null&&window.IsActive&&window.IsVisible&&window.WindowState!=WindowState.Minimized&&
            running154.Count==0&&launchGame==Guid.Empty&&!Paused154&&center==null;
        bool animate=live&&CanMove155;
        if(animate!=motion155)UpdateMotion155(animate);
        if(!animate||chosen155!=-1||(working155&&age155>=ChangeAfter155))return;
        age155+=delta;
        if(age155<ChangeAfter155-9)return;
        int next=Following155(activeScene155);
        if(next155!=null&&next155.index==next){
            if(age155>=ChangeAfter155)Show155(next155);
            return;
        }
        if(working155)return;
        int cycle=epoch155;
        Request155(next,frame=>{
            if(cycle!=epoch155||chosen155!=-1)return;
            if(frame==null){age155=0;return;}
            next155=frame;
        });
    }
    void Request155(int scene,Action<SpaceFrame155> result){
        if(scene<0||scene>=SceneCount155||!artActive||!running)return;
        if(current155!=null&&current155.index==scene){result(current155);return;}
        if(next155!=null&&next155.index==scene){result(next155);return;}
        if(working155){queued155=()=>Request155(scene,result);return;}
        Render155(scene,result);
    }
    async void Render155(int scene,Action<SpaceFrame155> result){
        working155=true;
        var ui=dispatcher;
        SpaceFrame155 frame=null;
        try{
            var images=await System.Threading.Tasks.Task.Run(()=>DeepSpace155.Render(scene)).ConfigureAwait(false);
            if(images!=null&&images.Length==3&&Array.TrueForAll(images,p=>p!=null&&p.IsFrozen))
                frame=new SpaceFrame155(scene,images);
        }catch(Exception ex){if(logger!=null)logger.Warn("Luma · paisaje "+ex.GetType().Name);}
        if(ui==null||ui.HasShutdownStarted)return;
        try{await ui.InvokeAsync(delegate{
            working155=false;
            if(!artActive||!running||Application.Current==null)return;
            Action more=queued155;queued155=null;
            try{result(frame);}finally{if(more!=null)more();}
        },DispatcherPriority.Background);}catch(InvalidOperationException){}
    }
    void Show155(SpaceFrame155 frame){
        if(frame==null||Application.Current==null)return;
        age155=0;
        if(current155==frame)return;
        var r=Application.Current.Resources;
        string slot=bank155=="B"?"A":"B";
        for(int i=0;i<3;i++)r["LumaDepth155"+slot+i]=frame.planes[i];
        r["LumaTint155"+slot]=(Color)ColorConverter.ConvertFromString(spectrum155[frame.index]);
        r["LumaLayer155"+slot]="visible";
        bank155=slot;current155=frame;activeScene155=frame.index;
        if(next155==frame)next155=null;
        r["LumaFade155"]=slot=="B"?(motion155?"raise":"opaque"):(motion155?"lower":"clear");
        drop155=Stopwatch.GetTimestamp()+Stopwatch.Frequency*2;
        UpdateMotion155(motion155);
    }

    internal sealed partial class GameCenter {
        bool orbitPage120;
        int previousOrbit120,request155;
        void OrbitSettings120(){
            SocialItem("orbit","\uE790","Fondos y ambiente","Rotación, arte de los juegos y luz de la biblioteca.",
                Title155(owner.chosen155),()=>{previousOrbit120=cursor;OrbitPage120(owner.chosen155+1);},Mint);
        }
        bool BackOrbit120(){
            if(!orbitPage120)return false;
            orbitPage120=false;request155++;
            if(directOrbit155){directOrbit155=false;Close();return true;}
            FriendsPage();Select(previousOrbit120);return true;
        }
        void ChooseOrbit120(int index){
            try{
                if(index==14){
                    Registry.SetValue(Settings155,"FondoSiempre155",owner.always155?0:1,RegistryValueKind.DWord);
                    owner.always155=!owner.always155;
                }else if(index>=15){
                    int next=owner.skyBits120^(index==15?4:8);
                    if(!Orbit120.Write(next)){Hint62="No se guardó el cambio.";return;}
                    owner.skyBits120=next;
                }else{
                    int selection=Valid155(index-1);
                    Registry.SetValue(Settings155,"Paisaje155",selection,RegistryValueKind.DWord);
                    owner.chosen155=selection;
                    owner.skyBits120=(owner.skyBits120&~3)|(selection>=Legacy155?selection-Legacy155:0);
                }
                owner.ApplySky120();
                owner.UpdateLamp120();
                OrbitPage120(index);
            }catch{Hint62="No se pudo guardar el cambio.";}
        }
        async void PreviewOrbit155(int index){
            int token=++request155;
            int chosen=index>=0&&index<14?index-1:owner.chosen155;
            int n=chosen<0?(owner.current155==null?Legacy155:owner.current155.index):chosen;
            Info(chosen==owner.chosen155?"EN USO":"VISTA PREVIA",Title155(chosen),Describe155(chosen),"\uE790");
            var view=new Grid{Width=425,Height=177,ClipToBounds=true,Background=B("#07111E"),
                Margin=new Thickness(0,18,0,4),Clip=new RectangleGeometry(new Rect(0,0,425,177),18,18)};
            feature.Children.Add(view);
            Note(owner.always155?"Paisaje en toda la biblioteca.":"El arte del juego tiene prioridad.");
            if(owner.skies120==null)return;
            view.Children.Add(new Image{Source=owner.skies120[0],Stretch=Stretch.UniformToFill});
            if(n>=Legacy155){
                int old=n-Legacy155;
                if(owner.skies120[old]==null)owner.skies120[old]=Orbit120.Draw(old);
                ((Image)view.Children[0]).Source=owner.skies120[old];return;
            }
            await System.Threading.Tasks.Task.Delay(155);
            // A hover preview must not displace a user's just-confirmed
            // scene when the worker is finishing its previous panorama.
            while(owner.working155&&owner.artActive&&owner.running&&!closed&&orbitPage120&&token==request155)
                await System.Threading.Tasks.Task.Delay(90);
            if(closed||!orbitPage120||token!=request155||!owner.artActive||!owner.running)return;
            owner.Request155(n,frame=>{
                if(closed||!orbitPage120||token!=request155)return;
                if(frame==null){Hint62="Vista previa no disponible";return;}
                owner.next155=frame;
                var preview=new Grid();
                foreach(var plane in frame.planes)
                    preview.Children.Add(new Image{Source=plane,Stretch=Stretch.UniformToFill});
                view.Children.Add(preview);
                if(owner.CanMove155)preview.BeginAnimation(UIElement.OpacityProperty,
                    new System.Windows.Media.Animation.DoubleAnimation(0,1,new Duration(TimeSpan.FromMilliseconds(340))){DecelerationRatio=.74});
            });
        }
        void OrbitPage120(int focus){
            orbitPage120=true;
            int bits=owner.skyBits120,n=owner.chosen155;
            bool rgb=(bits&4)!=0,sound=(bits&8)==0;
            ClearList("Fondos y ambiente","10 viajes   ·   3 clásicos");
            for(int i=-1;i<Legacy155+3;i++){
                int at=i+1;
                string color=i<0?Mint:i<SceneCount155?spectrum155[i]:Soft;
                Item(i<0?"\uE895":i>=Legacy155?"\uE790":"\uE734",Title155(i),Describe155(i),
                    n==i?"En uso":"Elegir",()=>ChooseOrbit120(at),color);
            }
            Item("\uE91B","Fondo de la biblioteca","Conserva siempre las portadas y los avances.",
                owner.always155?"Siempre":"Si falta arte",()=>ChooseOrbit120(14),Mint);
            Item("\uE706","Luz ambiental","En la biblioteca con Color fijo o Solo en juegos.",
                rgb?"Activada":"Desactivada",()=>ChooseOrbit120(15),Mint);
            Item("\uE767","Sonido de inicio","Respeta el volumen y el silencio de Playnite.",
                sound?"Activado":"Desactivado",()=>ChooseOrbit120(16),Blue);
            Item("\uE72B","Volver","Cerrar preferencias","B",()=>BackOrbit120(),Soft);
            Hint62="↑ ↓    Vista previa      ·      A    Aplicar      ·      B    Volver";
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
                    string name=bank155==null?"OrbitLight120_"+(skyBits120&3):"OrbitLight155"+bank155;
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
