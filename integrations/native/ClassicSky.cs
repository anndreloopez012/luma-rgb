using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using Entry=NativeLibrary159.Entry;
using Space=LumaCollections.DeepSpace155;

// The generator embeds the actual 2041 x 770 compositor used by Luma.
// No external theme, runtime script interpreter or plugin host is required.
internal sealed partial class ClassicSky : IDisposable {
    static readonly string[] Tints={"#FFD19C","#71F9F0","#60F0CA","#FFA25D","#BD9AFF","#55BFFF","#72DCF8","#FF9CCC","#FFA975","#77C4FE"};
    static readonly int[] Orbit={1,4,6,3,5,7,8,9,2,0};
    readonly Grid host,sky,hero;
    readonly ScaleTransform lens=new ScaleTransform();
    readonly DispatcherTimer clock;
    readonly Stopwatch watch=Stopwatch.StartNew();
    readonly BitmapImage cosmos;
    BitmapSource[] ready;
    string bank;
    int selected=-1,current=-1,waiting=-1,epoch;
    bool disposed,active=true,interactive,reference,always,moving,busy;
    long previous,release;
    double age;
    ImageSource wallpaper;
    Entry item;

    internal ClassicSky(Grid host){
        this.host=host;
        var assembly=typeof(ClassicSky).Assembly;
        using(var data=assembly.GetManifestResourceStream("ClassicSky.xaml")){
            if(data==null)throw new InvalidOperationException("ClassicSky.xaml");
            sky=(Grid)XamlReader.Load(data);
        }
        using(var data=assembly.GetManifestResourceStream("Luma.Cosmos.png")){
            if(data==null)throw new InvalidOperationException("Luma.Cosmos.png");
            cosmos=new BitmapImage();
            cosmos.BeginInit();cosmos.CacheOption=BitmapCacheOption.OnLoad;
            cosmos.StreamSource=data;cosmos.EndInit();cosmos.Freeze();
        }
        sky.Resources["LumaCosmos"]=cosmos;
        sky.Resources["LumaScene120"]="still";
        sky.Resources["LumaMove155"]="off";
        host.Children.Add(sky);
        hero=new Grid{ClipToBounds=true,IsHitTestVisible=false,RenderTransform=lens,RenderTransformOrigin=new Point(.72,.31)};
        hero.RowDefinitions.Add(new RowDefinition{Height=new GridLength(60,GridUnitType.Star)});
        hero.RowDefinitions.Add(new RowDefinition{Height=new GridLength(40,GridUnitType.Star)});
        host.Children.Add(hero);
        clock=new DispatcherTimer(DispatcherPriority.Background,host.Dispatcher){Interval=TimeSpan.FromMilliseconds(230)};
        clock.Tick+=Tick;
    }

    internal ImageSource Cosmos{get{return cosmos;}}

    // Mode used by the isolated snapshot. It never consults user preferences,
    // starts a timer, reads the library or requests trailers.
    internal void Reference(){
        if(disposed||reference)return;
        reference=true;interactive=false;clock.Stop();StopVideo();
        epoch++;ready=null;Release("A");Release("B");bank=null;
        SetMotion(false);
        hero.Children.Clear();hero.Visibility=Visibility.Collapsed;
        sky.Visibility=Visibility.Visible;
        Show(1,Space.Render(1));
    }


    // Read existing classic preferences once as defaults. A preview change
    // never writes into the registry or the installed application's folder.
    string preferences;
    bool plasmaPending;
    readonly ImageSource[] legacy=new ImageSource[3];
    ImageSource lastHero;
    internal string SceneName{get{return selected<0?"Rotación automática":selected<10?
        Space.Names[selected]:ClassicLegacy.Names[selected-10];}}
    internal string SceneDescription{get{return selected<0?"Diez paisajes. Cambia cada 35 s.":selected<10?
        Space.Texts[selected]:ClassicLegacy.Texts[selected-10];}}
    internal bool Always{get{return always;}}
    internal void UsePreferences(string isolatedFolder){
        if(disposed||reference||interactive)return;
        string root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Preview");
        if(String.Equals(root,isolatedFolder,StringComparison.OrdinalIgnoreCase))
            preferences=Path.Combine(root,"sky161.txt");
    }
    internal bool Cycle(int direction){
        if(direction==0)return false;
        int next=selected+Math.Sign(direction);
        return Choose(next>12?-1:next< -1?12:next,always);
    }
    internal bool ToggleAlways(){return Choose(selected,!always);}
    bool Choose(int scene,bool show){
        if(!interactive||disposed||reference||preferences==null||scene< -1||scene>12)return false;
        string directory=Path.GetDirectoryName(preferences);
        try{
            if(!NativeLibrary159.LocalFolder(Path.GetDirectoryName(directory)))return false;
            Directory.CreateDirectory(directory);
            if(!NativeLibrary159.LocalFolder(directory)||
                File.Exists(preferences)&&!NativeLibrary159.LocalFile(preferences,64))return false;
            string content=scene.ToString(CultureInfo.InvariantCulture)+(show?" sky":" cover");
            Smart115.Atomic(preferences,content);
        }catch{return false;}
        Apply(scene,show);
        return true;
    }
    void LoadPreferences(){
        int choice=-1;
        const string prefs=@"HKEY_CURRENT_USER\Software\LumaPC";
        try{
            if(preferences!=null&&NativeLibrary159.LocalFile(preferences,64)){
                string[] saved=File.ReadAllText(preferences).Trim().Split(' ');
                if(saved.Length==2&&Int32.TryParse(saved[0],NumberStyles.AllowLeadingSign,
                   CultureInfo.InvariantCulture,out choice)&&choice>=-1&&choice<=12&&
                   (saved[1]=="sky"||saved[1]=="cover")){
                    Apply(choice,saved[1]=="sky");
                    return;
                }
            }
        }catch{}
        choice=-1;
        try{choice=(int)Registry.GetValue(prefs,"Paisaje155",-1);}catch{}
        bool show=false;
        try{show=1.Equals(Registry.GetValue(prefs,"FondoSiempre155",0));}catch{}
        Apply(choice>=-1&&choice<=12?choice:-1,show);
    }
    void Apply(int choice,bool show){
        bool changed=selected!=choice;
        if(changed){
            epoch++;age=0;ready=null;
            selected=choice;
            if(choice>=10||current>=10){
                Release("A");Release("B");bank=null;release=0;
                current=choice>=10?choice:-1;
            }
            int index=Math.Max(0,choice-10);
            if(index!=0&&legacy[index]==null)legacy[index]=ClassicLegacy.Draw(index);
            sky.Resources["LumaCosmos"]=index==0?cosmos:legacy[index];
        }
        if((selected==10||selected==-1)&&!plasmaPending&&!sky.Resources.Contains("LumaPlasma151"))Plasma();
        always=show;
        DisplayWallpaper(always?null:lastHero);
        SetMotion(moving);
        if(changed&&selected>=0&&selected<10&&current!=selected&&!busy)Request(selected);
    }

    // Opt in only on the live, interactive surface. The trailer element is
    // separate from the sky so the theme's graded overlay cannot tint it.
    internal void Trailer(Grid panel){
        if(disposed||reference||interactive)return;
        trailer=panel;interactive=true;
        LoadPreferences();
        previous=watch.ElapsedMilliseconds;
        clock.Start();Tick(null,EventArgs.Empty);
    }
    async void Plasma(){
        plasmaPending=true;
        try{
            var p=await Task.Run((Func<BitmapSource>)LumaCollections.Accretion151.Bake).ConfigureAwait(false);
            await host.Dispatcher.InvokeAsync(delegate{
                plasmaPending=false;
                if(!disposed&&!reference)sky.Resources["LumaPlasma151"]=p;
            },DispatcherPriority.Background);
        }catch(Exception){}
    }

    internal void SetActive(bool value){
        if(disposed||reference||value==active)return;
        active=value;
        if(!value){SetMotion(false);StopVideo();}
        if(interactive)Tick(null,EventArgs.Empty);
    }

    internal void Select(Entry game,ImageSource image){
        if(disposed)return;
        if(game==null||item==null||game.id!=item.id){
            StopVideo();requested=false;
            settled=watch.ElapsedMilliseconds;
        }
        item=game;
        if(reference)return;
        lastHero=image;
        DisplayWallpaper(always?null:image);
    }
    void DisplayWallpaper(ImageSource image){
        if(Object.ReferenceEquals(image,wallpaper))return;
        wallpaper=image;
        if(image==null){
            sky.Visibility=Visibility.Visible;
            var old=hero.Children.Count==0?null:hero.Children[hero.Children.Count-1] as Image;
            if(old==null)return;
            while(hero.Children.Count>1)hero.Children.RemoveAt(0);
            Fade(old,old.Opacity,0,()=>{if(wallpaper==null)hero.Children.Remove(old);});
        }else{
            var card=new Image{Source=image,Stretch=Stretch.UniformToFill,IsHitTestVisible=false};
            RenderOptions.SetBitmapScalingMode(card,BitmapScalingMode.HighQuality);
            while(hero.Children.Count>1)hero.Children.RemoveAt(0);
            hero.Children.Add(card);
            Fade(card,0,1,()=>{
                if(wallpaper!=image||!hero.Children.Contains(card))return;
                while(hero.Children.Count>1)hero.Children.RemoveAt(0);
                sky.Visibility=Visibility.Collapsed;
            });
        }
        Camera();
    }

    void Fade(Image view,double start,double end,Action after){
        view.BeginAnimation(UIElement.OpacityProperty,null);
        view.Opacity=end;
        if(!moving){after();return;}
        var transition=new DoubleAnimation(start,end,TimeSpan.FromMilliseconds(375)){
            FillBehavior=FillBehavior.Stop,AccelerationRatio=.32,DecelerationRatio=.46};
        Timeline.SetDesiredFrameRate(transition,24);
        transition.Completed+=delegate{if(!disposed)after();};
        view.BeginAnimation(UIElement.OpacityProperty,transition);
    }

    void Camera(){
        DoubleAnimation loop=null;
        if(moving&&!always&&wallpaper!=null){
            loop=new DoubleAnimation(1,1.027,TimeSpan.FromSeconds(13)){
                AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever,AccelerationRatio=.42,DecelerationRatio=.42};
            Timeline.SetDesiredFrameRate(loop,24);
        }
        lens.BeginAnimation(ScaleTransform.ScaleXProperty,loop);
        lens.BeginAnimation(ScaleTransform.ScaleYProperty,loop);
    }

    void SetMotion(bool value){
        moving=value;sky.Resources["LumaMove155"]=moving?"on":"off";
        sky.Resources["LumaScene120"]=!moving?"still":bank!=null?"deep":Math.Max(0,selected-10).ToString(CultureInfo.InvariantCulture);
        Camera();
    }

    bool Visible(){
        if(disposed||!interactive||!active||!host.IsVisible||!host.IsEnabled)return false;
        Window window=Window.GetWindow(host);
        return window!=null&&window.IsActive&&window.IsEnabled&&window.WindowState!=WindowState.Minimized;
    }

    void Tick(object sender,EventArgs args){
        if(disposed||!interactive)return;
        long now=watch.ElapsedMilliseconds;
        double step=Math.Max(0,Math.Min(1000,now-previous))*.001;
        previous=now;
        if(release!=0&&now>=release){release=0;Release(bank=="A"?"B":"A");}
        bool live=Visible();
        PublishLight(live);
        bool animate=live&&SystemParameters.ClientAreaAnimation&&!SystemParameters.HighContrast;
        if(animate!=moving)SetMotion(animate);
        if(!animate){if(clip!=null)StopVideo();}
        else if(item!=null&&trailer!=null&&trailer.IsVisible&&trailer.IsEnabled&&!requested&&now-settled>=2100){
            requested=true;Play(item);
        }
        if(!live||selected>=10)return;
        if(selected>=0){
            if(current!=selected&&!busy){
                if(ready!=null)Show(waiting,ready);
                else Request(selected);
            }
            return;
        }
        if(!moving)return;
        age+=step;
        if(age<26)return;
        if(ready!=null){
            if(age>=35)Show(waiting,ready);
        }else if(!busy)Request(Orbit[(Array.IndexOf(Orbit,current)+1)%Orbit.Length]);
    }

    // Render the next independent sky/body/foreground on a worker. At most
    // one such request per window. The other bank is removed after its fade.
    async void Request(int scene){
        int generation=epoch;busy=true;
        BitmapSource[] layers=null;
        try{layers=await Task.Run(()=>Space.Render(scene)).ConfigureAwait(false);}catch(Exception){}
        try{
            await host.Dispatcher.InvokeAsync(delegate{
                busy=false;
                if(disposed||generation!=epoch)return;
                if(layers==null){
                    age=0;if(selected>=0)selected=-1;
                    return;
                }
                waiting=scene;ready=layers;
            },DispatcherPriority.Background);
        }catch(OperationCanceledException){}catch(InvalidOperationException){}
    }

    void Release(string key){
        var r=sky.Resources;
        r.Remove("LumaLayer155"+key);r.Remove("LumaTint155"+key);
        for(int p=0;p<3;p++)r.Remove("LumaDepth155"+key+p);
    }

    void Show(int scene,BitmapSource[] layers){
        bank=bank=="B"?"A":"B";
        var r=sky.Resources;
        for(int p=0;p<3;p++)r["LumaDepth155"+bank+p]=layers[p];
        r["LumaTint155"+bank]=(Color)ColorConverter.ConvertFromString(Tints[scene]);
        r["LumaLayer155"+bank]="visible";
        r["LumaFade155"]=bank=="B"?(moving?"raise":"opaque"):(moving?"lower":"clear");
        r["LumaScene120"]=moving?"deep":"still";
        ready=null;current=scene;age=0;release=watch.ElapsedMilliseconds+2000;
    }

    public void Dispose(){
        if(disposed)return;
        WithdrawLight();disposed=true;epoch++;clock.Stop();clock.Tick-=Tick;
        StopVideo();SetMotion(false);
        Release("A");Release("B");sky.Resources.Clear();hero.Children.Clear();
        host.Children.Remove(hero);host.Children.Remove(sky);
        wallpaper=lastHero=null;item=null;ready=null;trailer=null;
        Array.Clear(legacy,0,legacy.Length);
    }

    Grid trailer;
    Image picture;
    long settled;
    bool requested;
    CancellationTokenSource clip;

    // Same per-user, per-title links and explicit network authorization as
    // NativeMedia160. Never open a web player, a soundtrack or a muxed URL.
    static string Link(string root,string id){
        string path=Path.Combine(root,NativeLibrary159.NativeHash("video/"+id)+".dat");
        if(!NativeLibrary159.LocalFile(path,8192))return null;
        string text=File.ReadAllText(path).Trim();
        if(text=="-")return null;
        byte[] salt=Encoding.UTF8.GetBytes("Luma.Trailer.160/"+id);
        string file=Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(text),salt,DataProtectionScope.CurrentUser));
        if(!NativeVideo160.UserFile(file))throw new InvalidDataException();
        return file;
    }
    void StopVideo(){
        var prior=clip;clip=null;
        if(prior!=null)prior.Cancel();
        if(trailer!=null&&picture!=null){
            trailer.BeginAnimation(UIElement.OpacityProperty,null);
            trailer.Opacity=0;trailer.Children.Remove(picture);picture=null;
        }
    }
    void Display(CancellationTokenSource owner,BitmapSource frame){
        if(disposed||clip!=owner||trailer==null||!trailer.IsVisible||!trailer.IsEnabled||!Visible())return;
        if(picture==null){
            picture=new Image{Stretch=Stretch.Uniform,IsHitTestVisible=false};
            trailer.Children.Add(picture);
            trailer.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(360)){DecelerationRatio=.7});
        }
        picture.Source=frame;
    }
    internal static BitmapSource Pixels(System.Drawing.Bitmap image){
        var rect=new System.Drawing.Rectangle(0,0,image.Width,image.Height);
        var pixels=image.LockBits(rect,System.Drawing.Imaging.ImageLockMode.ReadOnly,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        try{
            if(pixels.Stride<image.Width*4)throw new InvalidDataException();
            var source=BitmapSource.Create(image.Width,image.Height,96,96,PixelFormats.Pbgra32,null,
                pixels.Scan0,checked(pixels.Stride*image.Height),pixels.Stride);
            source.Freeze();return source;
        }finally{image.UnlockBits(pixels);}
    }
    async void Play(Entry game){
        var owner=clip=new CancellationTokenSource();
        owner.CancelAfter(35500);
        var token=owner.Token;
        var dispatcher=host.Dispatcher;
        try{
            await Task.Run(()=>{
                token.ThrowIfCancellationRequested();
                string root=Path.Combine(HubIdentity.Folder,"Local","trailers160"),modeFile=Path.Combine(root,"mode.txt");
                string mode=NativeLibrary159.LocalFile(modeFile,48)?File.ReadAllText(modeFile).Trim():"local";
                if(mode!="local"&&mode!="steam-video-allowed")return;
                string file=Link(root,game.id);
                byte[] data=null;
                if(file==null&&mode=="steam-video-allowed"&&game.source=="Steam"){
                    string country=RegionInfo.CurrentRegion.TwoLetterISORegionName;
                    data=NativeSteamClip160.Fetch(game.token,country,token);
                }
                if(file==null&&data==null)return;
                int pending=0;
                NativeVideo160.Show(file,data,token,frame=>{
                    using(frame){
                        if(token.IsCancellationRequested||Interlocked.Exchange(ref pending,1)!=0)return;
                        var source=Pixels(frame);
                        dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>{
                            Interlocked.Exchange(ref pending,0);
                            if(!token.IsCancellationRequested)Display(owner,source);
                        }));
                    }
                });
            }).ConfigureAwait(false);
        }catch(Exception){}
        try{
            await dispatcher.InvokeAsync(delegate{
                if(clip==owner)StopVideo();
            },DispatcherPriority.Background);
        }catch(OperationCanceledException){}catch(InvalidOperationException){}
        finally{owner.Dispose();}
    }
}
