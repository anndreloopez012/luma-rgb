using System;
using System.Collections.Generic;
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
    private readonly NoticeQueue pendingNotices=new NoticeQueue();
    private DispatcherOperation nextBanner;
    private volatile int noticeGeneration;
    private DateTime nextFriendsRefresh;
    private Border banner;
    private Grid bannerHost;
    private DispatcherTimer dismiss;
    // Keep just a few short lines in memory. Never store identities, avatars
    // or messages on disk. Real notifications come exclusively from the provider.
    private sealed class Notice {
        public long Token;
        public string Text;
        public bool Preview;
    }
    private sealed class NoticeQueue {
        private readonly Queue<Notice> pending=new Queue<Notice>();
        private long seen;
        public void Reset(long baseline){pending.Clear();seen=baseline;}
        public void Clear(){pending.Clear();}
        public bool Push(long token,string text,bool preview){
            if(token==0&&!preview||token!=0&&token==seen||String.IsNullOrWhiteSpace(text))return false;
            if(token!=0)seen=token;
            text=text.Replace("\r"," ").Replace("\n"," ").Trim();
            if(text.Length>200)text=text.Substring(0,200)+"…";
            if(pending.Count>=4)pending.Dequeue();
            pending.Enqueue(new Notice{Token=token,Text=text,Preview=preview});
            return true;
        }
        public bool MarkPreview(long token){
            foreach(var item in pending){
                if(token==0||item.Token!=token)continue;
                item.Preview=true;
                item.Text=item.Text.Replace("FriendName","Alex");
                return true;
            }
            return false;
        }
        public Notice Pop(){return pending.Count==0?null:pending.Dequeue();}
    }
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
        HideBanner();
        steamPresentation=presentation;
        steamEvents=presentation as INotifyPropertyChanged;
        pendingNotices.Reset(Convert.ToInt64(GameCenter.ThemeData(presentation,"ToastToken")));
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
        if(after==0||after==before||!pendingNotices.MarkPreview(after))return "Steam Friends no emitió el aviso de prueba.";
        return "Prueba del complemento · Las conexiones reales dependen de la sesión.";
    }
    private void StopPresence(){
        if(steamEvents!=null)steamEvents.PropertyChanged-=PresenceChanged;
        steamEvents=null;steamPresentation=null;
        var app=Application.Current;
        if(dispatcher!=null&&!dispatcher.CheckAccess()){
            if(!dispatcher.HasShutdownStarted)dispatcher.BeginInvoke(new Action(StopPresence));
            return;
        }
        if(app!=null){app.Activated-=EnteredLuma;app.Deactivated-=LeftLuma;}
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
        try{
            // ToastMessage is overwritten on the next token. Capture this pair
            // immediately, then wait for the dispatcher before drawing it.
            if(e.PropertyName=="ToastToken"){
                if(!notices||away)return;
                int generation=noticeGeneration;
                long key=Convert.ToInt64(GameCenter.ThemeData(sender,"ToastToken"));
                string value=Convert.ToString(GameCenter.ThemeData(sender,"ToastMessage"));
                if(dispatcher.CheckAccess())ShowBanner(value,false,key);
                else dispatcher.BeginInvoke(new Action(delegate{
                    if(generation==noticeGeneration&&ReferenceEquals(sender,steamPresentation))ShowBanner(value,false,key);
                }),DispatcherPriority.Background);
                return;
            }
            dispatcher.BeginInvoke(new Action(delegate{
                if(!running||steamPresentation==null||!ReferenceEquals(sender,steamPresentation))return;
                try{
                    if(e.PropertyName=="HasWebLoginSession"&&false.Equals(GameCenter.ThemeData(sender,"HasWebLoginSession")))HideBanner();
                    RefreshBadge();
                }catch(Exception ex){logger.Warn("Luma · indicador de amigos "+ex.GetType().Name);}
            }),DispatcherPriority.Background);
        }catch(Exception ex){logger.Warn("Luma · aviso "+ex.GetType().Name);}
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
        noticeGeneration++;
        if(nextBanner!=null){nextBanner.Abort();nextBanner=null;}
        pendingNotices.Clear();
        RemoveBanner();
    }
    private void RemoveBanner(){
        if(dismiss!=null){dismiss.Stop();dismiss.Tick-=DismissBanner;dismiss=null;}
        if(bannerHost!=null&&banner!=null)bannerHost.Children.Remove(banner);
        banner=null;bannerHost=null;
    }
    private void ShowBanner(string text,bool preview,long token=0){
        if(!running||away||dispatcher.HasShutdownStarted||(!preview&&!notices)||(center!=null&&center.GuestScreen160))return;
        if(!pendingNotices.Push(token,text,preview)||banner!=null||nextBanner!=null)return;
        nextBanner=dispatcher.BeginInvoke(new Action(DisplayNextBanner),DispatcherPriority.Background);
    }
    private void DismissBanner(object sender,EventArgs args){
        if(!ReferenceEquals(sender,dismiss))return;
        RemoveBanner();
        DisplayNextBanner();
    }
    private void DisplayNextBanner(){
        nextBanner=null;
        try{
            var next=pendingNotices.Pop();
            if(next==null)return;
            if(!running||away||(!notices&&!next.Preview)||(center!=null&&center.GuestScreen160)){HideBanner();return;}
            var parent=ConsoleRoot();
            if(parent==null){HideBanner();return;}
            if(!next.Preview)Queue70(EventFor70(null,"friend","Steam · Actividad de amigos"));
            banner=GameCenter.BuildBanner(next.Text,next.Preview);
            bannerHost=parent;parent.Children.Add(banner);
            if(next.Preview&&next.Token!=0)logger.Info("Luma · aviso de prueba recibido desde Steam Friends");
            dismiss=new DispatcherTimer(DispatcherPriority.Background,dispatcher){Interval=TimeSpan.FromSeconds(5)};
            dismiss.Tick+=DismissBanner;dismiss.Start();
        }catch(Exception ex){HideBanner();logger.Warn("Luma · mostrar aviso "+ex.GetType().Name);}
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
