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
            var args=desktop?"--startdesktop --nolibupdate":"--startfullscreen --nolibupdate --hidesplashscreen";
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
            if(tab!=7||closed)return;
            owner.ToggleNotices();FriendsPage(false);
            Hint62=owner.notices?"Avisos habilitados cuando Steam Friends esté disponible.":"Avisos de Steam Friends silenciados.";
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
            if(!PublicLink(url)){Hint62="Enlace no disponible";return;}
            Process.Start(new ProcessStartInfo(url){UseShellExecute=true});
        }
        void OpenNetwork(int n){
            if(n==0){Process.Start(new ProcessStartInfo("steam://open/friends"){UseShellExecute=true});return;}
            if(n==3){Process.Start(new ProcessStartInfo("ms-gamebar:"){UseShellExecute=true});return;}
            var library=PluginFor(StoreKeys[n]) as LibraryPlugin;
            if(library!=null&&library.Client!=null)library.Client.Open();
            else Hint62="Comprueba el cliente y su complemento de biblioteca.";
        }

        // Public theme properties from Steam Friends Fullscreen. Keep all account
        // authorization in that plugin's own settings. Never persist or log friends.
        internal static object ThemeData(object source,string name){
            if(source==null)return null;
            var prop=source.GetType().GetProperty(name);
            return prop==null?null:prop.GetValue(source,null);
        }
        void Tick(object sender,EventArgs args){
            if(closed)return;
            try{
                if(tab>=10)RefreshConsole70();
                else if(tab==8)ReadDiscord();
                else if(tab==1||tab==7)FriendsPage(false);
            }catch(Exception ex){timer.Stop();Error(ex);}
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
                    Convert.ToString(ThemeData(f,"state"))!="offline").Take(500).ToArray();
            bool hasList=!blocked&&(synced||online>0||available.Length>0);
            if(!hasList)playingOnly=false;
            var friends=available.Where(f=>!playingOnly||Convert.ToString(ThemeData(f,"state"))=="ingame"||
                !String.IsNullOrWhiteSpace(Convert.ToString(ThemeData(f,"game")))).Take(80).ToArray();
            string fingerprint=tab+"|"+owner.notices+"|"+playingOnly+"|"+busy+"|"+blocked+"|"+loginError+"|"+(settings!=null)+"|"+(synced?((DateTime)stamp).Ticks:0)+"|"+
                failed+"|"+connected+"|"+stale+"|"+online+"|"+playing+"|"+
                String.Join("|",friends.Select(f=>ThemeData(f,"steamid")+" "+ThemeData(f,"name")+" "+ThemeData(f,"state")+" "+ThemeData(f,"game")));
            if(!force&&friendVersion==fingerprint)return;
            var selected=!force&&cursor>=0&&cursor<socialKeys.Count?socialKeys[cursor]:null;
            // During the initial fetch the top row is a temporary shortcut.
            // Keep the list at the top instead of scrolling past every friend.
            if(tab==1&&waitingForFirstList&&cursor==0)selected=null;
            waitingForFirstList=tab==1&&!hasList&&!blocked&&!failed&&!loginError&&(connected||busy);
            socialKeys.Clear();friendVersion=fingerprint;
            timer.Start();
            if(tab==7){
                SocialSettings(plugin,settings,blocked,busy,connected,stale||loginError,hasList);
                Select(Math.Max(0,socialKeys.IndexOf(selected)));
                return;
            }
            ClearList(playingOnly?"Jugando ahora":"Amigos de Steam",!hasList?"":playingOnly?"X    Mostrar todos":"X    Solo en partida");
            if(settings==null){
                Info("COMUNIDAD","Tus amigos","Activa Steam Friends Fullscreen en Complementos de Playnite para ver la lista aquí.");
            }else if(blocked){
                Info("STEAM","En pausa","Aniki Helper ha desactivado Steam Friends Fullscreen.");
            }else if(!hasList&&(connected||busy)){
                bool problem=!busy&&(failed||loginError);
                Info("STEAM",problem?"Revisa Steam":"Conectando…",problem?
                    "Revisa tu red o la sesión de Steam Friends en Configuración.":
                    "La lista aparecerá tras la primera consulta de Steam Friends.");
            }else if(hasList){
                Info(stale?"STEAM  ·  DATOS ANTERIORES":"STEAM",online+" en línea",playing+" jugando ahora");
                if(synced)Note("Última consulta  ·  "+((DateTime)stamp).ToLocalTime().ToString(stale?"dd/MM HH:mm":"HH:mm"));
                int total=playingOnly?playing:online;
                if(total>friends.Length)Note("Mostrando "+friends.Length+" de "+total+". Lista completa en Configuración → Steam.");
                else if(friends.Length>0)Note("Elige un amigo para abrir su chat en Steam.");
                foreach(var friend in friends){
                    var id=Convert.ToString(ThemeData(friend,"steamid"));
                    string state=Convert.ToString(ThemeData(friend,"state"));
                    string gameName=Convert.ToString(ThemeData(friend,"game"));
                    var name=Convert.ToString(ThemeData(friend,"name"));
                    var status=state=="ingame"?"Jugando":state=="away"?"Ausente":state=="busy"?"Ocupado":state=="snooze"?"Inactivo":"En línea";
                    SocialItem("friend:"+id,"\uE77B",name,String.IsNullOrWhiteSpace(gameName)?status:"Jugando a "+gameName,"Steam   ·   Chat",()=>{
                        var cmd=ThemeData(settings,"OpenFriendChatCommand") as ICommand;
                        if(ShopPattern(id,"[0-9]{17}")&&cmd!=null&&cmd.CanExecute(id))cmd.Execute(id);
                        else Hint62="Abre la lista de amigos de Steam para chatear.";
                    },stale?Soft:state=="ingame"?Mint:Blue);
                }
                if(friends.Length==0&&total==0&&!stale)Note(playingOnly?"No hay partidas visibles.":"Sin amigos visibles por ahora.");
            }else{
                Info("STEAM FRIENDS",loginError?"Revisa la sesión":"Falta vincular","La lista de amigos necesita su propia sesión, aparte de la biblioteca de Steam.");
            }
            if(playingOnly&&friends.Length==0)SocialItem("all","\uE716","Mostrar todos","Incluye a los amigos que no están jugando.","X",Cycle);
            if(!hasList||stale)SocialItem("settings","\uE713","Ir a Configuración","Cuenta de Steam Friends, avisos y accesos a otras plataformas.","RB",()=>Load(7),Gold);
            if(!blocked&&!busy&&(connected||synced)&&plugin!=null){
                var refresh=plugin.GetType().GetMethod("ForceRefresh",Type.EmptyTypes);
                if(refresh!=null)SocialItem("refresh","\uE72C","Actualizar estado","Solicita una nueva consulta a Steam Friends.","Steam",()=>{
                    if(DateTime.UtcNow<owner.nextFriendsRefresh){Hint62="Espera unos segundos antes de volver a consultar.";return;}
                    owner.nextFriendsRefresh=DateTime.UtcNow.AddSeconds(15);
                    refresh.Invoke(plugin,null);
                    Hint62="Consulta solicitada. La lista se actualizará aquí.";
                },Mint);
            }
            SocialItem("discord","\uE720","Discord","Audio, micrófono y acceso al cliente de Windows.","Abrir panel",()=>Load(8),"#B5B8FF");
            Hint62=hasList?"X    Filtrar partidas      ·      LT / RT    Pasar página":"RB    Configuración      ·      LB    Discord";
            int restored=socialKeys.IndexOf(selected);
            if(selected!=null&&restored<0)restored=socialKeys.IndexOf("refresh");
            Select(Math.Max(0,restored));
        }
        void SocialSettings(Plugin plugin,object settings,bool blocked,bool busy,bool connected,bool error,bool hasList){
            bool ready=settings!=null&&!blocked&&!error&&hasList;
            ClearList("Preferencias",!owner.notices?"Y    Avisos silenciados":ready?"Y    Avisos activos":"Y    Avisos en espera");
            string state=settings==null?"Sin extensión":blocked?"En pausa":busy?"Conectando…":error?"Revisar sesión":
                hasList?"Sincronizado":connected?"Vinculado":"Sin vincular";
            Info("STEAM FRIENDS",state,settings==null?"Instala Steam Friends Fullscreen en Complementos de Playnite.":
                blocked?"Aniki Helper ha desactivado este complemento.":
                error?"Comprueba la conexión a Steam o vuelve a vincular tu cuenta.":
                hasList?"Tu lista está en Conectados. Abre el cliente de Steam para verla completa.":
                connected||busy?"Esperando la primera actualización de la lista.":"Vincula con Steam Guard en Playnite de escritorio y guarda al ver tu cuenta.");
            Note(!owner.notices?"Los avisos están silenciados. Pulsa Y para habilitarlos.":
                ready?"Los avisos pasan a Windows al salir de Playnite.":"Los avisos estarán disponibles al sincronizar la lista.");
            if(settings!=null&&!blocked&&!busy){
                SocialItem("settings","\uE713","Configurar Steam Friends",
                    "Al guardar tu cuenta vinculada volverás a Conectados.",
                    error?"Revisar sesión":connected?"Escritorio":"Vincular",()=>owner.SwitchSocialMode(true),Mint);
            }
            SocialItem("console","\uE9D2","Mi consola","Actividad, instalaciones, emuladores y transmisión.","Explorar",()=>Load(10),Mint);
            SocialItem("categories","\uE80A","Categorías de la biblioteca",
                "Alterna entre nombres e iconos con el mando.",owner.categoryMode,delegate{
                    if(!owner.ToggleCategory()){Hint62="No se pudo guardar el ajuste.";return;}
                    friendVersion=null;
                    FriendsPage(false);
                    Hint62="Categorías   ·   "+owner.categoryMode+"    ·    Pulsa B para volver";
                },Mint);
            ManbaRow();
            SocialItem("toggle","\uE7ED",owner.notices?"Silenciar avisos":"Activar avisos","Conexiones y partidas de Steam.","Y",ToggleSocial,Gold);
            SocialItem("test","\uE91C","Probar un aviso","Muestra un ejemplo local sin enviar mensajes.","Vista previa",()=>Hint62=owner.TestPresence(plugin));
            SocialItem("steam","\uE716","Amigos de Steam","Consulta la lista completa en el cliente oficial.","Abrir cliente",()=>OpenNetwork(0),Blue);
            SocialItem("epic","\uE719","Epic Games","En el iniciador, pulsa el icono de amigos.","Abrir cliente",()=>OpenNetwork(1),White);
            SocialItem("gog","\uE81E","GOG GALAXY","En GALAXY, abre la barra de amigos y chat.","Abrir cliente",()=>OpenNetwork(2),"#D3A1FF");
            SocialItem("xbox","\uE7FC","Xbox Social","En Game Bar, elige Widgets → Xbox Social.","Game Bar",()=>OpenNetwork(3),"#9BED9F");
            Hint62="LB    Conectados      ·      RB    Discord";
        }
    }
}
