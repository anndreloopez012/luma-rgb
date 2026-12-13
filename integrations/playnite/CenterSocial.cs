using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.IO;
using System.Windows.Input;
using System.Windows.Threading;
using Playnite.SDK;
using Playnite.SDK.Plugins;

public sealed partial class LumaCollections {
    // Only the Desktop API implements OpenPluginSettings. Hand the request to
    // Playnite itself, without handling the sign-in window or reading credentials.
    string SocialSettingsRequest{get{return Path.Combine(GetPluginUserDataPath(),"open-friends-once.txt");}}
    DateTime nextSocialSwitch;
    void SwitchSocialMode(bool desktop){
        if(!running||dispatcher.HasShutdownStarted||DateTime.UtcNow<nextSocialSwitch)return;
        var dir=AppDomain.CurrentDomain.BaseDirectory;
        string exe=Path.Combine(dir,desktop?"Playnite.DesktopApp.exe":"Playnite.FullscreenApp.exe");
        if(!File.Exists(exe))throw new FileNotFoundException();
        var request=SocialSettingsRequest;
        File.WriteAllText(request,desktop?"settings":"friends");
        try{
            var args=desktop?"--startdesktop --nolibupdate":"--startfullscreen --nolibupdate";
            using(Process.Start(new ProcessStartInfo(exe,args){WorkingDirectory=dir,UseShellExecute=false})){}
            nextSocialSwitch=DateTime.UtcNow.AddSeconds(6);
        }catch{File.Delete(request);throw;}
    }
    // Fullscreen can still be showing its splash screen at ApplicationIdle.
    // Never take focus from a dialog or an already open Luma page.
    void ReturnToFriends(){
        if(!artActive)return;
        var deadline=DateTime.UtcNow.AddSeconds(12);
        var wait=new DispatcherTimer(DispatcherPriority.Background,dispatcher){Interval=TimeSpan.FromMilliseconds(250)};
        wait.Tick+=delegate{
            if(!running||center!=null||DateTime.UtcNow>=deadline){wait.Stop();return;}
            try{
                var host=ConsoleRoot();
                var window=host==null?null:System.Windows.Window.GetWindow(host);
                if(window==null||!window.IsActive||!window.IsEnabled)return;
                wait.Stop();
                OpenCenter(null,1);
            }catch(Exception ex){wait.Stop();logger.Warn("Luma · regreso a Amigos "+ex.GetType().Name);}
        };
        wait.Start();
    }
    void CheckSocialSettingsRequest(){
        try{
            string request=SocialSettingsRequest;
            if(!File.Exists(request))return;
            var age=DateTime.UtcNow-File.GetLastWriteTimeUtc(request);
            var action=new FileInfo(request).Length<=16?File.ReadAllText(request):"";
            File.Delete(request);
            if(age<TimeSpan.Zero||age>TimeSpan.FromMinutes(2))return;
            if(api.ApplicationInfo.Mode==ApplicationMode.Fullscreen){
                if(action=="friends")ReturnToFriends();
                return;
            }
            if(action!="settings"||api.ApplicationInfo.Mode!=ApplicationMode.Desktop)return;
            var id=new Guid(GameCenter.FriendsId);
            var plugin=api.Addons.Plugins.FirstOrDefault(p=>p.Id==id);
            // Only a Save from this explicit request can return to fullscreen.
            // Cancel and unlinked sessions stay in Desktop for troubleshooting.
            if(plugin==null||!api.MainView.OpenPluginSettings(id))return;
            var settings=GameCenter.ThemeData(plugin,"Settings");
            if(true.Equals(GameCenter.ThemeData(settings,"HasWebLoginSession"))&&
               Convert.ToString(GameCenter.ThemeData(settings,"WebLoginState"))!="Error"){
                SwitchSocialMode(false);
            }
        }catch(Exception ex){logger.Warn("Luma · ajustes de amigos "+ex.GetType().Name);}
    }

    internal sealed partial class GameCenter {
        internal const string FriendsId="d8d67c7e-a797-45d7-ae44-3d53ddecc8d1";
        string friendVersion;
        bool playingOnly;
        bool waitingForFirstList;
        void ToggleSocial(){
            if(tab!=1||closed)return;
            owner.ToggleNotices();FriendsPage(false);
            if(owner.notices)owner.ShowBanner("Avisos habilitados para las sesiones vinculadas de Steam Friends.",true);
        }
        // Keep the selected action stable as friends appear, leave or reorder.
        readonly List<string> socialKeys=new List<string>();
        void SocialItem(string key,string icon,string title,string sub,string meta,Action action,string color=null){
            socialKeys.Add(key);
            Item(icon,title,sub,meta,action,color);
        }
        Plugin PluginFor(string id){
            return owner.api==null?null:owner.api.Addons.Plugins.FirstOrDefault(p=>p.Id==new Guid(id));
        }
        internal static bool PublicLink(string url){
            Uri u;
            return !String.IsNullOrEmpty(url)&&url.Length<=1900&&Uri.TryCreate(url,UriKind.Absolute,out u)&&u.IsDefaultPort&&
                u.Scheme=="https"&&u.UserInfo==""&&new[]{"steamcommunity.com","store.steampowered.com","www.gog.com","www.xbox.com","store.epicgames.com"}.Contains(u.Host);
        }
        void Go(string url){
            if(!PublicLink(url)){hint.Text="Enlace no disponible";return;}
            Process.Start(new ProcessStartInfo(url){UseShellExecute=true});
        }
        void OpenNetwork(int n){
            if(n==0){Process.Start(new ProcessStartInfo("steam://open/friends"){UseShellExecute=true});return;}
            if(n==3){Process.Start(new ProcessStartInfo("ms-gamebar:"){UseShellExecute=true});return;}
            var library=PluginFor(StoreKeys[n]) as LibraryPlugin;
            if(library!=null&&library.Client!=null)library.Client.Open();
            else hint.Text="Comprueba el cliente y su complemento de biblioteca.";
        }

        // Public theme properties from Steam Friends Fullscreen. Keep all account
        // authorization in that plugin's own settings. Never persist or log friends.
        internal static object ThemeData(object source,string name){
            if(source==null)return null;
            var prop=source.GetType().GetProperty(name);
            return prop==null?null:prop.GetValue(source,null);
        }
        void Tick(object sender,EventArgs args){
            if(closed||tab!=1)return;
            try{FriendsPage(false);}catch(Exception ex){timer.Stop();Error(ex);}
        }
        void FriendsPage(bool force=true){
            var plugin=PluginFor(FriendsId);
            var settings=ThemeData(plugin,"Settings");
            owner.BindPresence(settings);
            bool connected=true.Equals(ThemeData(settings,"HasWebLoginSession"));
            bool busy=true.Equals(ThemeData(settings,"IsWebLoginOperationRunning"));
            bool blocked=true.Equals(ThemeData(settings,"CompatibilityDisabledByAnikiHelper"));
            bool loginError=Convert.ToString(ThemeData(settings,"WebLoginState"))=="Error";
            var stamp=ThemeData(settings,"LastUpdateUtc");
            bool synced=stamp is DateTime&&(DateTime)stamp>DateTime.MinValue;
            bool failed=!String.IsNullOrWhiteSpace(Convert.ToString(ThemeData(settings,"LastError")));
            bool stale=failed||true.Equals(ThemeData(settings,"IsStale"));
            var online=Convert.ToInt32(ThemeData(settings,"OnlineCount"));
            var playing=Convert.ToInt32(ThemeData(settings,"InGameCount"));
            var available=(ThemeData(settings,"Friends") as IEnumerable??new object[0]).Cast<object>()
                .Where(f=>f!=null&&!String.IsNullOrEmpty(Convert.ToString(ThemeData(f,"state")))&&
                    Convert.ToString(ThemeData(f,"state"))!="offline").Take(15).ToArray();
            bool hasList=!blocked&&(synced||online>0||available.Length>0);
            if(!hasList)playingOnly=false;
            var friends=available.Where(f=>!playingOnly||Convert.ToString(ThemeData(f,"state"))=="ingame"||
                !String.IsNullOrWhiteSpace(Convert.ToString(ThemeData(f,"game")))).ToArray();
            string fingerprint=owner.notices+"|"+playingOnly+"|"+busy+"|"+blocked+"|"+loginError+"|"+(settings!=null)+"|"+(synced?((DateTime)stamp).Ticks:0)+"|"+
                failed+"|"+connected+"|"+stale+"|"+online+"|"+playing+"|"+
                String.Join("|",friends.Select(f=>ThemeData(f,"steamid")+" "+ThemeData(f,"name")+" "+ThemeData(f,"state")+" "+ThemeData(f,"game")));
            if(!force&&friendVersion==fingerprint)return;
            var selected=!force&&cursor>=0&&cursor<socialKeys.Count?socialKeys[cursor]:null;
            // During the initial fetch the top row is a temporary shortcut.
            // Keep the list at the top instead of scrolling past every friend.
            if(waitingForFirstList&&cursor==0)selected=null;
            waitingForFirstList=!hasList&&!blocked&&!failed&&!loginError&&(connected||busy);
            socialKeys.Clear();friendVersion=fingerprint;
            ClearList(playingOnly?"Jugando ahora":"Amigos y plataformas",!owner.notices?"Y    Avisos silenciados":
                hasList&&!stale?"Y    Avisos activos":"Y    Avisos en espera");
            timer.Start();
            if(settings==null){
                Info("COMUNIDAD","Tus amigos","Puedes abrir las listas oficiales desde aquí.");
                Note("Para ver los amigos dentro de Luma, instala o activa Steam Friends Fullscreen en Complementos de Playnite.");
            }else if(blocked){
                Info("STEAM","En pausa","Aniki Helper ha desactivado Steam Friends Fullscreen.");
                Note("Mientras revisas las extensiones, abre la lista en el cliente de Steam.");
            }else if(!hasList&&(connected||busy)){
                bool problem=!busy&&(failed||loginError);
                Info("STEAM",problem?"Revisa Steam":"Conectando…",problem?
                    "No se pudo consultar tu lista. Comprueba tu conexión o revisa la sesión de Steam Friends.":
                    "Esperando la primera actualización de tu lista de amigos.");
                if(!problem)Note("Mientras tanto puedes abrir la lista en el cliente de Steam.");
            }else if(hasList){
                Info(stale?"STEAM  ·  DATOS ANTERIORES":"STEAM",online+" en línea",playing+" jugando ahora");
                if(synced)Note("Última consulta  ·  "+((DateTime)stamp).ToLocalTime().ToString("HH:mm"));
                int total=playingOnly?playing:online;
                if(total>friends.Length)Note("Mostrando "+friends.Length+" de "+total+". Abre Amigos de Steam para ver el resto.");
                else if(friends.Length>0)Note("Elige un amigo para abrir su chat en Steam.");
                if(stale)Note("La lista puede haber cambiado desde la última actualización.");
                foreach(var friend in friends){
                    var id=Convert.ToString(ThemeData(friend,"steamid"));
                    string state=Convert.ToString(ThemeData(friend,"state"));
                    string gameName=Convert.ToString(ThemeData(friend,"game"));
                    var name=Convert.ToString(ThemeData(friend,"name"));
                    var status=state=="ingame"?"Jugando":state=="away"?"Ausente":state=="busy"?"Ocupado":"En línea";
                    SocialItem("friend:"+id,"\uE77B",name,String.IsNullOrWhiteSpace(gameName)?status:"Jugando a "+gameName,"Steam   ·   Chat",()=>{
                        var cmd=ThemeData(settings,"OpenFriendChatCommand") as ICommand;
                        if(ShopPattern(id,"[0-9]{17}")&&cmd!=null&&cmd.CanExecute(id))cmd.Execute(id);
                        else hint.Text="Abre la lista de amigos de Steam para chatear.";
                    },state=="ingame"?Mint:Blue);
                }
                if(friends.Length==0&&total==0&&!stale)Note(playingOnly?"No hay partidas visibles.":"Sin amigos visibles por ahora.");
            }else{
                Info("STEAM FRIENDS",loginError?"Revisa la sesión":"Falta vincular","La lista de amigos necesita su propia sesión, aparte de la biblioteca de Steam.");
                Note("Elige Configurar Steam Friends. Se abrirá Playnite de escritorio. Vincula con Steam Guard y guarda cuando veas tu cuenta.");
            }
            // A stored session can expire while the previous list is still visible.
            if(settings!=null&&!blocked&&!busy){
                SocialItem("settings","\uE713","Configurar Steam Friends",
                    "Abre Playnite de escritorio. Al guardar tu cuenta vinculada volverás a Amigos.",
                    stale||loginError?"Revisar sesión":connected?"Ajustes":"Vincular",()=>owner.SwitchSocialMode(true),Mint);
            }
            SocialItem("steam","\uE716","Amigos de Steam","Consulta la lista y las partidas en el cliente oficial.","Steam",()=>OpenNetwork(0),Blue);
            if(!blocked&&!busy&&(connected||synced)&&plugin!=null){
                var refresh=plugin.GetType().GetMethod("ForceRefresh",Type.EmptyTypes);
                if(refresh!=null)SocialItem("refresh","\uE72C","Actualizar estado","Solicita una nueva consulta a Steam Friends.","Steam",()=>{
                    if(DateTime.UtcNow<owner.nextFriendsRefresh){hint.Text="Espera unos segundos antes de volver a consultar.";return;}
                    owner.nextFriendsRefresh=DateTime.UtcNow.AddSeconds(15);
                    refresh.Invoke(plugin,null);
                    hint.Text="Actualización solicitada · La lista cambiará cuando haya novedades.";
                },Mint);
            }
            SocialItem("epic","\uE719","Epic Games","En el iniciador, pulsa el icono de amigos.","Abrir cliente",()=>OpenNetwork(1),White);
            SocialItem("gog","\uE81E","GOG GALAXY","En GALAXY, abre la barra de amigos y chat.","Abrir cliente",()=>OpenNetwork(2),"#D3A1FF");
            SocialItem("xbox","\uE7FC","Xbox Social","En Game Bar, elige Widgets → Xbox Social.","Game Bar",()=>OpenNetwork(3),"#9BED9F");
            if(System.IO.Directory.Exists(DiscordRoot))SocialItem("discord","\uE8F2","Discord","Abre el cliente para elegir un canal de voz.","Abrir Discord",()=>owner.Voice(OpenVoice),"#A9B6FF");
            SocialItem("toggle","\uE7ED",owner.notices?"Silenciar avisos":"Activar avisos","Conexiones y partidas de Steam.","Y",ToggleSocial,Gold);
            SocialItem("test","\uE91C","Probar un aviso","Muestra un ejemplo local sin enviar mensajes.","Vista previa",()=>hint.Text=owner.TestPresence(plugin));
            hint.Text=hasList?(playingOnly?"X    Mostrar todos":"X    Solo en partida")+"      ·      Steam se consulta cada minuto en la biblioteca":"La presencia de Epic, GOG y Xbox se consulta en sus clientes.";
            int previous=selected==null?0:socialKeys.IndexOf(selected);
            Select(previous>=0?previous:socialKeys.IndexOf("steam"));
        }
    }
}
