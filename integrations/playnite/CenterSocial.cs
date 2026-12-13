using System;
using System.Collections;
using System.Diagnostics;
using System.Linq;
using System.IO;
using System.Windows.Input;
using Playnite.SDK;
using Playnite.SDK.Plugins;

public sealed partial class LumaCollections {
    // Only the Desktop API implements OpenPluginSettings. Hand the request to
    // Playnite itself, without handling the sign-in window or reading credentials.
    string SocialSettingsRequest{get{return Path.Combine(GetPluginUserDataPath(),"open-friends-once.txt");}}
    void OpenSocialSettings(){
        var dir=AppDomain.CurrentDomain.BaseDirectory;
        string exe=Path.Combine(dir,"Playnite.DesktopApp.exe");
        if(!File.Exists(exe))throw new FileNotFoundException();
        var request=SocialSettingsRequest;
        File.WriteAllText(request,"settings");
        try{
            Process.Start(new ProcessStartInfo(exe,"--startdesktop --nolibupdate"){WorkingDirectory=dir,UseShellExecute=false});
        }catch{File.Delete(request);throw;}
    }
    void CheckSocialSettingsRequest(){
        if(api.ApplicationInfo.Mode!=ApplicationMode.Desktop)return;
        try{
            string request=SocialSettingsRequest;
            if(!File.Exists(request))return;
            var age=DateTime.UtcNow-File.GetLastWriteTimeUtc(request);
            File.Delete(request);
            if(age<TimeSpan.Zero||age>TimeSpan.FromMinutes(2))return;
            var id=new Guid(GameCenter.FriendsId);
            if(!api.Addons.Plugins.Any(p=>p.Id==id))return;
            api.MainView.OpenPluginSettings(id);
        }catch(Exception ex){logger.Warn("Luma · ajustes de amigos "+ex.GetType().Name);}
    }

    internal sealed partial class GameCenter {
        internal const string FriendsId="d8d67c7e-a797-45d7-ae44-3d53ddecc8d1";
        string friendVersion;
        bool playingOnly;
        void ToggleSocial(){
            if(tab!=1||closed)return;
            owner.ToggleNotices();FriendsPage();
            if(owner.notices)owner.ShowBanner("Avisos habilitados para las sesiones vinculadas de Steam Friends.",true);
        }
        string[] visibleFriends=new string[0];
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
            string fingerprint=busy+"|"+blocked+"|"+loginError+"|"+(settings!=null)+"|"+(synced?((DateTime)stamp).Ticks:0)+"|"+
                failed+"|"+connected+"|"+stale+"|"+online+"|"+playing+"|"+
                String.Join("|",friends.Select(f=>ThemeData(f,"steamid")+" "+ThemeData(f,"name")+" "+ThemeData(f,"state")+" "+ThemeData(f,"game")));
            if(!force&&friendVersion==fingerprint)return;
            var ids=friends.Select(f=>Convert.ToString(ThemeData(f,"steamid"))).ToArray();
            int previous=0;
            if(!force){
                if(cursor>=visibleFriends.Length)previous=ids.Length+cursor-visibleFriends.Length;
                else {
                    previous=Array.IndexOf(ids,visibleFriends[cursor]);
                    if(previous<0)previous=ids.Length;
                }
            }
            visibleFriends=ids;friendVersion=fingerprint;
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
                Info("STEAM",failed?"Revisa Steam":"Conectando…",failed?
                    "No se pudo consultar tu lista. Comprueba tu conexión y la sesión de Steam Friends Fullscreen.":
                    "Estamos esperando la primera actualización de tu lista de amigos.");
                Note("Mientras tanto puedes abrir la lista en el cliente de Steam.");
            }else if(hasList){
                Info(stale?"STEAM  ·  DATOS ANTERIORES":"STEAM",online+" en línea",playing+" jugando ahora");
                if(synced)Note("Última consulta  ·  "+((DateTime)stamp).ToLocalTime().ToString("HH:mm"));
                if(friends.Length>0)Note("Elige un amigo para abrir su chat en Steam.");
                if(stale)Note("La lista puede haber cambiado desde la última actualización.");
                foreach(var friend in friends){
                    var id=Convert.ToString(ThemeData(friend,"steamid"));
                    string state=Convert.ToString(ThemeData(friend,"state"));
                    string gameName=Convert.ToString(ThemeData(friend,"game"));
                    var name=Convert.ToString(ThemeData(friend,"name"));
                    var status=state=="ingame"?"Jugando":state=="away"?"Ausente":state=="busy"?"Ocupado":"En línea";
                    Item("\uE77B",name,String.IsNullOrWhiteSpace(gameName)?status:"Jugando a "+gameName,"Steam   ·   Chat",()=>{
                        var cmd=ThemeData(settings,"OpenFriendChatCommand") as ICommand;
                        if(ShopPattern(id,"[0-9]{17}")&&cmd!=null&&cmd.CanExecute(id))cmd.Execute(id);
                        else hint.Text="Abre la lista de amigos de Steam para chatear.";
                    },state=="ingame"?Mint:Blue);
                }
                if(friends.Length==0&&!stale)Note(playingOnly?"No hay partidas visibles.":"Sin amigos visibles por ahora.");
            }else{
                Info("STEAM FRIENDS",loginError?"Revisa la sesión":"Falta vincular","La lista de amigos necesita su propia sesión, aparte de la biblioteca de Steam.");
                Note("Elige Configurar Steam Friends. Se abrirá Playnite de escritorio. Vincula con Steam Guard y guarda cuando veas tu cuenta.");
                Item("\uE713","Configurar Steam Friends","Abre los ajustes del complemento en Playnite de escritorio.","Vincular",()=>owner.OpenSocialSettings(),Mint);
            }
            Item("\uE716","Amigos de Steam","Consulta la lista y las partidas en el cliente oficial.","Steam",()=>OpenNetwork(0),Blue);
            if(!blocked&&!busy&&(connected||synced)&&plugin!=null){
                var refresh=plugin.GetType().GetMethod("ForceRefresh",Type.EmptyTypes);
                if(refresh!=null)Item("\uE72C","Actualizar estado","Solicita una nueva consulta a Steam Friends.","Steam",()=>{
                    if(DateTime.UtcNow<owner.nextFriendsRefresh){hint.Text="Espera unos segundos antes de volver a consultar.";return;}
                    owner.nextFriendsRefresh=DateTime.UtcNow.AddSeconds(15);
                    refresh.Invoke(plugin,null);
                    hint.Text="Actualización solicitada · La lista cambiará cuando haya novedades.";
                },Mint);
            }
            Item("\uE719","Epic Games","En el iniciador, pulsa el icono de amigos.","Abrir cliente",()=>OpenNetwork(1),White);
            Item("\uE81E","GOG GALAXY","En GALAXY, abre la barra de amigos y chat.","Abrir cliente",()=>OpenNetwork(2),"#D3A1FF");
            Item("\uE7FC","Xbox Social","En Game Bar, elige Widgets → Xbox Social.","Game Bar",()=>OpenNetwork(3),"#9BED9F");
            if(System.IO.Directory.Exists(DiscordRoot))Item("\uE8F2","Discord","Abre el cliente para elegir un canal de voz.","Abrir Discord",()=>owner.Voice(OpenVoice),"#A9B6FF");
            Item("\uE7ED",owner.notices?"Silenciar avisos":"Activar avisos","Conexiones y partidas de Steam.","Y",ToggleSocial,Gold);
            Item("\uE91C","Probar un aviso","Muestra un ejemplo local sin enviar mensajes.","Vista previa",()=>hint.Text=owner.TestPresence(plugin));
            hint.Text=hasList?(playingOnly?"X    Mostrar todos":"X    Solo en partida")+"      ·      Steam se consulta cada minuto en la biblioteca":"La presencia de Epic, GOG y Xbox se consulta en sus clientes.";
            Select(previous);
        }
    }
}
