using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Newtonsoft.Json.Linq;
using Playnite.SDK.Models;

public sealed partial class LumaCollections {
    // The preview is a silent layer, never a music source. One attempt per
    // selection. Do not query the store while a stick is crossing the shelf.
    enum PreviewMode120 { Off, Local, Steam }
    PreviewMode120 previewMode120=PreviewMode120.Local;
    DispatcherTimer previewClock120;
    CancellationTokenSource previewPending120;
    Game previewGame120;
    bool previewGallery120;
    Grid previewHost120;
    MediaElement previewVideo120;
    string previewFile120;
    DateTime previewAfter120,previewUntil120;

    static PreviewMode120 PreviewModeFrom120(string value){
        return value=="steam-allowed"?PreviewMode120.Steam:value=="off"?PreviewMode120.Off:PreviewMode120.Local;
    }
    string PreviewChoice120{get{return Path.Combine(GetPluginUserDataPath(),"previews120.txt");}}
    void StartTrailers120(){
        if(!artActive||dispatcher==null||!running||api==null)return;
        try{
            var file=new FileInfo(PreviewChoice120);
            if(file.Exists&&file.Length<=32)previewMode120=PreviewModeFrom120(File.ReadAllText(file.FullName).Trim());
        }catch{previewMode120=PreviewMode120.Local;}
        previewClock120=new DispatcherTimer(DispatcherPriority.Background,dispatcher){Interval=TimeSpan.FromMilliseconds(220)};
        previewClock120.Tick+=PreviewTick120;
        SchedulePreview120();
    }
    bool SavePreviewMode120(PreviewMode120 mode){
        try{File.WriteAllText(PreviewChoice120,mode==PreviewMode120.Steam?"steam-allowed":mode==PreviewMode120.Off?"off":"local");}
        catch{return false;}
        previewMode120=mode;SchedulePreview120();return true;
    }
    void StopTrailers120(){
        var ui=dispatcher;
        if(ui==null||ui.HasShutdownStarted)return;
        if(!ui.CheckAccess()){ui.BeginInvoke(new Action(StopTrailers120));return;}
        CancelPreview120();
        if(previewClock120!=null)previewClock120.Tick-=PreviewTick120;
        previewClock120=null;previewGame120=null;previewHost120=null;previewGallery120=false;
    }
    void SelectTrailer120(Game game){UpdatePreview120(game,null);}
    void GalleryTrailer120(Game game,bool overlay){UpdatePreview120(game,overlay);}
    void UpdatePreview120(Game game,bool? overlay){
        var ui=dispatcher;
        if(ui==null||!running||!artActive||ui.HasShutdownStarted)return;
        if(!ui.CheckAccess()){ui.BeginInvoke(new Action(()=>UpdatePreview120(game,overlay)));return;}
        if(overlay.HasValue)previewGallery120=overlay.Value;
        if(!overlay.HasValue||(!overlay.Value&&game!=null))previewGame120=game;
        SchedulePreview120();
    }
    void CancelPreview120(){
        if(previewClock120!=null)previewClock120.Stop();
        var pending=previewPending120;previewPending120=null;
        if(pending!=null){pending.Cancel();pending.Dispose();}
        var video=previewVideo120;previewVideo120=null;
        if(video!=null)try{video.Close();}catch{}
        var file=previewFile120;previewFile120=null;
        if(file!=null)ReleasePreview120(file);
        if(previewHost120!=null){
            previewHost120.BeginAnimation(UIElement.OpacityProperty,null);
            previewHost120.Opacity=0;previewHost120.Children.Clear();
        }
    }
    void SchedulePreview120(){
        CancelPreview120();
        if(LowPower160||previewClock120==null||previewMode120==PreviewMode120.Off||previewGallery120||previewGame120==null)return;
        previewAfter120=DateTime.UtcNow.AddMilliseconds(1900);
        previewClock120.Start();
    }
    bool PreviewVisible120(){
        if(!running||!artActive||LowPower160||previewGallery120||previewGame120==null||previewGame120.Id!=artSelection||
           previewGame120.IsLaunching||previewGame120.IsRunning||launchGame!=Guid.Empty||center!=null||
           !SystemParameters.ClientAreaAnimation||SystemParameters.HighContrast||
           (currentDetail!=null&&currentDetail.IsVisible))return false;
        if(previewHost120==null||!previewHost120.IsLoaded)
            previewHost120=FindElement(ConsoleRoot(),"LumaTrailer120") as Grid;
        var w=previewHost120==null?null:Window.GetWindow(previewHost120);
        return w!=null&&w.IsActive&&w.IsEnabled&&previewHost120.IsVisible&&previewHost120.IsEnabled;
    }
    void PreviewTick120(object sender,EventArgs args){
        try{
            if(DateTime.UtcNow<previewAfter120)return;
            if(!PreviewVisible120()){
                // Startup splash, Game Bar, details or a Luma page may still be on top.
                if(previewPending120!=null){CancelPreview120();return;}
                if(DateTime.UtcNow>previewAfter120.AddSeconds(10))previewClock120.Stop();
                return;
            }
            if(previewPending120==null){
                previewPending120=new CancellationTokenSource();
                previewUntil120=DateTime.UtcNow.AddSeconds(15);
                OpenPreview120(previewGame120,previewPending120.Token);
            }else if(DateTime.UtcNow>=previewUntil120)CancelPreview120();
        }catch{CancelPreview120();}
    }
    static string LocalPreview120(Guid id,string config,string videos,CancellationToken token){
        if(id==Guid.Empty)return null;
        foreach(var root in new[]{config,videos}){
            token.ThrowIfCancellationRequested();
            if(String.IsNullOrWhiteSpace(root))continue;
            try{
                var path=root==config?Path.Combine(root,"ExtraMetadata","Games",id.ToString("D")):
                    Path.Combine(root,"Luma",id.ToString("D"));
                if(!LocalArtFolder(path))continue;
                foreach(var name in new[]{"VideoTrailer.mp4","Trailer.mp4","VideoMicroTrailer.mp4","VideoTrailer.wmv","Trailer.wmv"}){
                    token.ThrowIfCancellationRequested();
                    var file=new FileInfo(Path.Combine(path,name));
                    if(file.Exists&&(file.Attributes&FileAttributes.ReparsePoint)==0&&file.Length>0&&file.Length<=536870912)return file.FullName;
                }
            }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
        }
        return null;
    }
    static string SteamPreviewQuery120(PreviewMode120 mode,Guid plugin,string appId,string country){
        if(mode!=PreviewMode120.Steam||!IsSteamApp(plugin,appId)||String.IsNullOrEmpty(MarketCode(country))||
           !ShopPattern(country,"[A-Z]{2}"))return null;
        string input="{\"ids\":[{\"appid\":"+appId+"}],\"context\":{\"language\":\"spanish\",\"country_code\":\""+country+
            "\"},\"data_request\":{\"include_trailers\":true}}";
        return "https://api.steampowered.com/IStoreBrowseService/GetItems/v1/?input_json="+Uri.EscapeDataString(input);
    }
    // Steam publishes short autoplay assets separately from DASH/HLS movies.
    // Use only explicit all-ages MP4s, for this AppID and in this market.
    static string SteamPreview120(string appId,JObject data){
        if(!ShopId(appId))return null;
        var item=ShopArray(data,"response.store_items").FirstOrDefault();
        if(item==null||ShopText(item,"success")!="1"||ShopText(item,"item_type")!="0"||ShopText(item,"appid")!=appId||
            ShopText(item,"id")!=appId||!JToken.DeepEquals(ShopToken(item,"visible"),new JValue(true))||
            JToken.DeepEquals(ShopToken(item,"unavailable_for_country_restriction"),new JValue(true)))return null;
        foreach(var trailer in ShopArray(item,"trailers.highlights").Concat(ShopArray(item,"trailers.other_trailers")).Take(32)){
            if(!JToken.DeepEquals(ShopToken(trailer,"all_ages"),new JValue(true)))continue;
            foreach(var file in ShopArray(trailer,"microtrailer").Take(8)){
                var path=ShopText(file,"filename");
                if(ShopText(file,"type")=="video/mp4"&&ShopPattern(path,appId+@"/[0-9]{1,12}/[0-9a-f]{40}/[0-9]{1,12}/microtrailer\.mp4"))
                    return "https://video.akamai.steamstatic.com/store_trailers/"+path;
            }
        }
        return null;
    }
    // Legacy WPF media on Windows can fail to open an HTTPS source even
    // when the same video decodes correctly from a local file. Buffer only
    // the validated short, all-ages clip. Never take ownership of a user file.
    const int ClipLimit120=4*1024*1024;
    static string BufferPreview120(byte[] data,CancellationToken token){
        if(data==null||data.Length<16||data.Length>ClipLimit120||
           data[4]!='f'||data[5]!='t'||data[6]!='y'||data[7]!='p')return null;
        token.ThrowIfCancellationRequested();
        string file=Path.Combine(Path.GetTempPath(),"Luma-Steam-"+Guid.NewGuid().ToString("N")+".mp4");
        bool created=false;
        try{
            using(var output=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                created=true;output.Write(data,0,data.Length);
            }
            token.ThrowIfCancellationRequested();
            return file;
        }catch{if(created)ReleasePreview120(file);throw;}
    }
    static async void ReleasePreview120(string file){
        for(int i=0;i<6;i++){
            try{File.Delete(file);return;}
            catch(IOException){}catch(UnauthorizedAccessException){}catch{return;}
            await Task.Delay(70<<i).ConfigureAwait(false);
        }
    }
    static async Task<string> OfficialClip120(string url,CancellationToken token){
        if(String.IsNullOrEmpty(url)||!url.StartsWith("https://video.akamai.steamstatic.com/store_trailers/",StringComparison.Ordinal))return null;
        var data=await PublicBytes(url,ClipLimit120,"video/mp4",token).ConfigureAwait(false);
        return BufferPreview120(data,token);
    }
    async void OpenPreview120(Game game,CancellationToken token){
        try{
            string config=api.Paths.ConfigurationPath;
            var id=game.Id;var appId=game.GameId;
            var query=SteamPreviewQuery120(previewMode120,game.PluginId,appId,market);
            var path=await Task.Run(()=>LocalPreview120(id,config,Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),token),token);
            if(token.IsCancellationRequested)return;
            if(!PreviewVisible120()){CancelPreview120();return;}
            if(path==null&&query!=null){
                var response=await ShopGet(query,token);
                if(token.IsCancellationRequested)return;
                var url=SteamPreview120(appId,response);
                if(url!=null){
                    var clip=await Task.Run(()=>OfficialClip120(url,token));
                    if(token.IsCancellationRequested){
                        if(clip!=null)ReleasePreview120(clip);
                        return;
                    }
                    previewFile120=path=clip;
                }
            }
            if(path==null||!PreviewVisible120()){CancelPreview120();return;}
            PlayPreview120(new Uri(path,UriKind.Absolute),token);
        }catch{if(!token.IsCancellationRequested)CancelPreview120();}
    }
    static MediaElement SilentPlayer120(){
        return new MediaElement{LoadedBehavior=MediaState.Manual,UnloadedBehavior=MediaState.Close,
            Stretch=Stretch.Uniform,Focusable=false,IsHitTestVisible=false,IsMuted=true,Volume=0};
    }
    void PlayPreview120(Uri source,CancellationToken token){
        var video=SilentPlayer120();
        previewVideo120=video;
        var host=previewHost120;
        var dark=new SolidColorBrush(Color.FromArgb(224,4,15,25));
        var aqua=new SolidColorBrush(Color.FromRgb(114,246,229));
        host.Children.Add(new Border{Background=Brushes.Black,Child=video});
        host.Children.Add(new Border{BorderThickness=new Thickness(2),BorderBrush=new SolidColorBrush(Color.FromArgb(140,149,243,232)),CornerRadius=new CornerRadius(22)});
        host.Children.Add(new Border{Background=dark,Padding=new Thickness(13,6,13,6),CornerRadius=new CornerRadius(12),
            Margin=new Thickness(16),VerticalAlignment=VerticalAlignment.Bottom,HorizontalAlignment=HorizontalAlignment.Left,
            Child=new TextBlock{Text=(previewFile120==null?"TRÁILER":"STEAM")+"   ·   SIN SONIDO",FontSize=16,FontWeight=FontWeights.Bold,Foreground=aqua}});
        var progress=new ScaleTransform(0,1);
        host.Children.Add(new Border{Height=3,Background=aqua,Margin=new Thickness(20,0,20,0),
            VerticalAlignment=VerticalAlignment.Bottom,RenderTransform=progress});
        video.MediaFailed+=delegate{if(!token.IsCancellationRequested)CancelPreview120();};
        video.MediaEnded+=delegate{if(!token.IsCancellationRequested)CancelPreview120();};
        video.MediaOpened+=delegate{
            if(token.IsCancellationRequested)return;
            try{
                if(!PreviewVisible120()||video.NaturalVideoWidth==0||previewHost120!=host){CancelPreview120();return;}
                double length=video.NaturalDuration.HasTimeSpan?Math.Min(30,video.NaturalDuration.TimeSpan.TotalSeconds):30;
                if(length<=0){CancelPreview120();return;}
                previewUntil120=DateTime.UtcNow.AddSeconds(length);
                host.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(350)));
                progress.BeginAnimation(ScaleTransform.ScaleXProperty,new DoubleAnimation(0,1,TimeSpan.FromSeconds(length)));
            }catch{CancelPreview120();}
        };
        // Opening before WPF raises Loaded defers the decoder to an internal
        // handler outside our exception scope. Start only after that event.
        RoutedEventHandler begin=null;
        begin=delegate{
            video.Loaded-=begin;
            if(token.IsCancellationRequested||video!=previewVideo120)return;
            try{
                if(!source.IsFile||!PreviewVisible120()){CancelPreview120();return;}
                video.Source=source;video.Play();
            }catch{CancelPreview120();}
        };
        if(video.IsLoaded)begin(video,null);
        else video.Loaded+=begin;
    }
    internal sealed partial class GameCenter{
        void PreviewSettings120(){
            bool enabled=owner.previewMode120!=PreviewMode120.Off;
            var steam=owner.previewMode120==PreviewMode120.Steam;
            SocialItem("trailers","\uE714","Tráilers automáticos","Tras una pausa en la portada. Sin sonido, una vez por selección.",
                enabled?"Activados":"Desactivados",()=>SetPreview120(enabled?PreviewMode120.Off:PreviewMode120.Local,"trailers"),Mint);
            if(enabled)SocialItem("trailers-steam","\uE774",steam?"Usar solo vídeos locales":"Permitir avances de Steam",
                "Si falta el vídeo local, Steam recibirá tu IP, el país y el ID del juego para reproducir el avance.",
                steam?"Desconectar":"Autorizar",()=>SetPreview120(steam?PreviewMode120.Local:PreviewMode120.Steam,"trailers-steam"),Blue);
        }
        void SetPreview120(PreviewMode120 mode,string key){
            if(!owner.SavePreviewMode120(mode)){Hint62="No se pudo guardar la preferencia.";return;}
            friendVersion=null;FriendsPage(false);Select(Math.Max(0,socialKeys.IndexOf(key)));
            Hint62=mode==PreviewMode120.Off?"Tráilers desactivados.":!SystemParameters.ClientAreaAnimation||SystemParameters.HighContrast?
                "Se respetará la preferencia de accesibilidad de Windows.":mode==PreviewMode120.Local?"Solo vídeos locales.":"Primero vídeo local. Si falta, avance de Steam cuando esté disponible.";
        }
    }
}
