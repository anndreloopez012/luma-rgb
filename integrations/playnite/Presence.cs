using System;
using System.ComponentModel;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

public sealed partial class LumaCollections {
    // Observe only the plugin's public presentation model, in the GUI thread.
    // Its own presence service handles authentication, cooldown and the initial baseline.
    private object steamPresentation;
    private INotifyPropertyChanged steamEvents;
    private bool notices=true;
    private bool away;
    private long seenToast;
    private long previewToken;
    private DateTime nextFriendsRefresh;
    private Border banner;
    private Grid bannerHost;
    private DispatcherTimer dismiss;
    private void StartPresence(){
        if(!artActive||!running||Application.Current==null)return;
        try{
            var app=Application.Current;
            var r=app.Resources;
            r["LumaFriendsLabel"]="Amigos";
            r["LumaFriendsBadge"]="";
            r["LOCSteamFriendsToast_Online"]="{0} se conectó";
            r["LOCSteamFriendsToast_GameStart"]="{0} está jugando a {1}";
            r["LOCSteamFriendsToast_OnlineShort"]="Se conectó · {0}";
            r["LOCSteamFriendsToast_GameStartShort"]="Está jugando a {0}";
            r["LOCSteamOnline"]="En línea";
            r["LOCSteamInGame"]="En partida";
            r["LOCSteamAway"]="Ausente";
            r["LOCSteamBusy"]="Ocupado";
            r["LOCSteamSnooze"]="Inactivo";
            r["LOCSteamOffline"]="Sin conexión";
            var path=Path.Combine(GetPluginUserDataPath(),"avisos.txt");
            notices=!(File.Exists(path)&&new FileInfo(path).Length<12&&File.ReadAllText(path).Trim()=="off");
            away=!app.Windows.OfType<Window>().Any(x=>x.IsActive);
            app.Activated+=EnteredLuma;
            app.Deactivated+=LeftLuma;
            var plugin=api.Addons.Plugins.FirstOrDefault(p=>p.Id==new Guid(GameCenter.FriendsId));
            BindPresence(GameCenter.ThemeData(plugin,"Settings"));
            if(steamPresentation==null){logger.Info("Luma · proveedor social no disponible");return;}
            logger.Info("Luma · avisos de Steam "+(notices?"activos":"silenciados"));
        }catch(Exception e){logger.Warn("Luma · avisos "+e.GetType().Name);}
    }
    // The add-on can replace its presentation object when closing its settings.
    private void BindPresence(object presentation){
        if(ReferenceEquals(steamPresentation,presentation))return;
        if(steamEvents!=null)steamEvents.PropertyChanged-=PresenceChanged;
        steamPresentation=presentation;
        steamEvents=presentation as INotifyPropertyChanged;
        previewToken=0;
        seenToast=Convert.ToInt64(GameCenter.ThemeData(presentation,"ToastToken"));
        if(steamEvents!=null)steamEvents.PropertyChanged+=PresenceChanged;
        ConfigureNotices();
        RefreshBadge();
    }
    private string TestPresence(object plugin){
        var test=plugin==null?null:plugin.GetType().GetMethod("DebugTriggerTestNotification",Type.EmptyTypes);
        if(test==null||steamEvents==null||!notices){
            ShowBanner("Alex está jugando a Portal 2",true);
            return "Ejemplo local de Luma · Sin comprobar el servicio de Steam.";
        }
        if(away||Convert.ToString(GameCenter.ThemeData(steamPresentation,"NotificationOutputMode"))!="PlayniteOnly")
            return "Vuelve a Playnite y prueba el aviso de nuevo.";
        // Version 2 publishes its sample on this dispatcher before returning.
        // Mark only the exact event token, never the next real notification.
        long before=Convert.ToInt64(GameCenter.ThemeData(steamPresentation,"ToastToken"));
        test.Invoke(plugin,null);
        long after=Convert.ToInt64(GameCenter.ThemeData(steamPresentation,"ToastToken"));
        if(after==0||after==before)return "Steam Friends no emitió el aviso de prueba.";
        previewToken=after;
        return "Prueba del complemento · Las conexiones reales dependen de la sesión.";
    }
    private void StopPresence(){
        if(steamEvents!=null)steamEvents.PropertyChanged-=PresenceChanged;
        steamEvents=null;steamPresentation=null;
        var app=Application.Current;
        if(app==null||!app.Dispatcher.CheckAccess())return;
        app.Activated-=EnteredLuma;app.Deactivated-=LeftLuma;
        HideBanner();
    }
    private void EnteredLuma(object s,EventArgs e){away=false;ConfigureNotices();}
    private void LeftLuma(object s,EventArgs e){away=true;HideBanner();ConfigureNotices();}
    internal static void SetNoticeMode(object presentation,bool enabled,bool background){
        if(presentation==null)return;
        var t=presentation.GetType();
        var mode=t.GetProperty("NotificationOutputMode");
        var connect=t.GetProperty("NotifyOnConnect");
        var play=t.GetProperty("NotifyOnGameStart");
        if(mode==null||!mode.CanWrite||!mode.PropertyType.IsEnum||connect==null||play==null||!connect.CanWrite||!play.CanWrite)return;
        var value=Enum.Parse(mode.PropertyType,!enabled?"Off":background?"WindowsOnly":"PlayniteOnly");
        connect.SetValue(presentation,enabled,null);
        play.SetValue(presentation,enabled,null);
        mode.SetValue(presentation,value,null);
    }
    private void ConfigureNotices(){
        if(!running)return;
        try{SetNoticeMode(steamPresentation,notices,away);}catch(Exception e){logger.Warn("Luma · salida de avisos "+e.GetType().Name);}
    }
    private void ToggleNotices(){
        File.WriteAllText(Path.Combine(GetPluginUserDataPath(),"avisos.txt"),notices?"off":"on");
        notices=!notices;ConfigureNotices();HideBanner();
    }
    private void PresenceChanged(object sender,PropertyChangedEventArgs e){
        if(!running||dispatcher.HasShutdownStarted||!ReferenceEquals(sender,steamPresentation))return;
        if(e.PropertyName!="ToastToken"&&e.PropertyName!="OnlineCount"&&e.PropertyName!="LastUpdateUtc"&&
            e.PropertyName!="IsStale"&&e.PropertyName!="LastError"&&e.PropertyName!="HasWebLoginSession")return;
        dispatcher.BeginInvoke(new Action(delegate{
            if(!running||steamPresentation==null||!ReferenceEquals(sender,steamPresentation))return;
            try{
                RefreshBadge();
                var key=Convert.ToInt64(GameCenter.ThemeData(steamPresentation,"ToastToken"));
                if(key==0||seenToast==key)return;
                seenToast=key;
                if(notices&&!away){
                    string value=Convert.ToString(GameCenter.ThemeData(steamPresentation,"ToastMessage"));
                    bool sample=key==previewToken;
                    if(sample)value=value.Replace("FriendName","Alex");
                    ShowBanner(value,sample);
                    if(sample&&banner!=null)logger.Info("Luma · aviso de prueba recibido desde Steam Friends");
                }
            }catch(Exception ex){logger.Warn("Luma · aviso "+ex.GetType().Name);}
        }),DispatcherPriority.Background);
    }
    private void RefreshBadge(){
        var data=steamPresentation;
        if(Application.Current==null)return;
        var stamp=GameCenter.ThemeData(data,"LastUpdateUtc");
        bool live=stamp is DateTime&&(DateTime)stamp>DateTime.MinValue&&!true.Equals(GameCenter.ThemeData(data,"IsStale"))&&
            String.IsNullOrWhiteSpace(Convert.ToString(GameCenter.ThemeData(data,"LastError")));
        int n=Math.Max(0,Convert.ToInt32(GameCenter.ThemeData(data,"OnlineCount")));
        var r=Application.Current.Resources;
        r["LumaFriendsLabel"]=live?"Amigos · "+n:"Amigos";
        r["LumaFriendsBadge"]=live?n+" en línea":"";
    }
    private void HideBanner(){
        if(dismiss!=null){dismiss.Stop();dismiss=null;}
        if(bannerHost!=null&&banner!=null)bannerHost.Children.Remove(banner);
        banner=null;bannerHost=null;
    }
    private void ShowBanner(string text,bool preview){
        if(String.IsNullOrWhiteSpace(text))return;
        var parent=ConsoleRoot();
        if(parent==null)return;
        HideBanner();
        banner=GameCenter.BuildBanner(text,preview);
        bannerHost=parent;parent.Children.Add(banner);
        dismiss=new DispatcherTimer(DispatcherPriority.Background,dispatcher){Interval=TimeSpan.FromSeconds(5)};
        dismiss.Tick+=delegate{HideBanner();};dismiss.Start();
    }
    internal sealed partial class GameCenter{
        internal static Border BuildBanner(string text,bool preview){
            var line=Columns(86,0);
            var emblem=Box(Icon("\uE716",39,Ink),Blend(Mint,Blue),31,13,13);
            emblem.VerticalAlignment=VerticalAlignment.Center;emblem.HorizontalAlignment=HorizontalAlignment.Left;
            Put(line,emblem,0);
            var body=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            body.Children.Add(T(preview?"STEAM    /    AVISO DE PRUEBA":"STEAM    /    AMIGOS",20,Mint,true));
            text=text.Replace("\r"," ").Replace("\n"," ").Trim();
            var label=T(text.Length>200?text.Substring(0,200)+"…":text,29,White,true);
            label.TextWrapping=TextWrapping.Wrap;label.MaxHeight=123;label.Margin=new Thickness(0,5,0,0);
            body.Children.Add(label);Put(line,body,1);
            var panel=Box(line,Blend("#FF153744","#FF0D1728"),22,26,21);
            panel.Width=610;panel.BorderBrush=B("#9365FFE0");panel.BorderThickness=new Thickness(2);
            var view=new Viewbox{Width=610,Child=panel,Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly};
            var toast=Box(view,Brushes.Transparent,0,0,0);
            toast.IsHitTestVisible=false;toast.Focusable=false;
            toast.HorizontalAlignment=HorizontalAlignment.Right;toast.VerticalAlignment=VerticalAlignment.Bottom;
            toast.Margin=new Thickness(0,0,46,104);
            Panel.SetZIndex(toast,3900);Grid.SetRowSpan(toast,128);Grid.SetColumnSpan(toast,128);
            if(SystemParameters.ClientAreaAnimation){
                var shift=new TranslateTransform();toast.RenderTransform=shift;
                shift.BeginAnimation(TranslateTransform.XProperty,new DoubleAnimation(80,0,TimeSpan.FromMilliseconds(270)){
                    EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
                toast.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(190)));
            }
            return toast;
        }
    }
}
