using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.ServiceProcess;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

public sealed partial class LumaCollections {
    internal sealed class Stream70 {
        internal string host="",client="";
        internal int port;
        internal bool active,playniteEntry;
        internal static bool Catalog(string json){
            try{return json!=null&&json.Length<=1048576&&ShopArray(ShopJson(json),"apps").Any(x=>System.Text.RegularExpressions.Regex.IsMatch(ShopText(x,"name"),@"\bPlaynite\b",System.Text.RegularExpressions.RegexOptions.IgnoreCase));}
            catch{return false;}
        }
        internal static int WebPort(string line) {
            int value;
            var pair=line.Split('=');
            return pair.Length==2&&pair[0].Trim()=="port"&&Int32.TryParse(pair[1].Trim(),NumberStyles.None,CultureInfo.InvariantCulture,out value)&&value>=1024&&value<=65534?value+1:0;
        }
        internal static bool ApplicationFile(string path){
            try{return !String.IsNullOrEmpty(path)&&LocalArtFolder(Path.GetDirectoryName(path))&&File.Exists(path)&&(File.GetAttributes(path)&FileAttributes.ReparsePoint)==0;}
            catch{return false;}
        }
        internal static Stream70 Detect(){
            var result=new Stream70();
            try{
                var roots=new[]{Environment.GetEnvironmentVariable("ProgramW6432"),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)}.Where(p=>!String.IsNullOrEmpty(p)).Distinct().ToArray();
                foreach(var dir in roots)foreach(string sub in new[]{"Moonlight Game Streaming","Moonlight"}){
                    var file=Path.Combine(dir,sub,"Moonlight.exe");
                    if(ApplicationFile(file))result.client=file;
                }
                var hostRoot=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"WinhancedStreamingCompanion","Winpollo");
                foreach(string folder in new[]{hostRoot}.Concat(roots.SelectMany(dir=>new[]{Path.Combine(dir,"Sunshine"),Path.Combine(dir,"Winpollo")}))){
                    if(!ApplicationFile(Path.Combine(folder,"sunshine.exe")))continue;
                    bool win=folder.EndsWith("Winpollo",StringComparison.OrdinalIgnoreCase);
                    result.host=win?"Winpollo":"Sunshine";
                    using(var service=new ServiceController(win?"WinpolloService":"SunshineService")){
                        try{result.active=service.Status==ServiceControllerStatus.Running;}catch{}
                    }
                    var catalog=Path.Combine(folder,"config","apps.json");
                    if(ApplicationFile(catalog)&&new FileInfo(catalog).Length<=1048576)result.playniteEntry=Catalog(File.ReadAllText(catalog));
                    var cfg=Path.Combine(folder,"config","sunshine.conf");
                    if(result.active&&ApplicationFile(cfg)&&new FileInfo(cfg).Length<=65536){
                        foreach(var line in File.ReadLines(cfg)){
                            int port=WebPort(line);
                            if(port!=0){result.port=port;break;}
                        }
                    }
                    if(result.active)break;
                }
            }catch{}
            return result;
        }
    }
    internal sealed partial class GameCenter {
        Shelf70 displayed70;
        string emulatorFilter70,storeFilter70;
        static string Number70(int n,string one,string many){return n+" "+(n==1?one:many);}
        int consoleOffset70;
        Stream70 stream70;
        string stamp70="";
        internal static string PlayTime70(decimal seconds){
            var mins=Math.Floor(Math.Max(0,seconds)/60m);
            if(mins<60)return mins==0&&seconds>0?"< 1 min":mins+" min";
            return Math.Floor(mins/60m)+" h"+(mins%60m>0?" "+(mins%60m)+" min":"");
        }
        static string Platform70(Game70 g){return String.IsNullOrEmpty(g.platform)?"Otras consolas":g.platform;}
        static string Progress70(Game70 g){return g.total<=0?"Sin datos de logros":(g.unlocked<0?"—":g.unlocked.ToString())+" / "+g.total+" logros";}
        void RefreshConsole70(){
            if(tab==13&&Client110&&!closed&&(displayed70!=owner.shelf70||streamObserved160!=owner.streamRevision160)){
                int prior=cursor;
                ClientPage110(false);Select(prior);return;
            }
            if(tab==13||tab<10||closed)return;
            var epicJob=owner.epicJob;
            var winJob=owner.currentWindowsJob;
            var stamp=owner.revision90+"|"+(epicJob==null?"":epicJob.Percent+" "+epicJob.Done)+(winJob==null?"":winJob.State);
            if(owner.shelf70==displayed70&&stamp==stamp70)return;
            stamp70=stamp;
            if(tab==10&&panel120!=Panel120.None){
                if(owner.shelf70!=null){
                    displayed70=owner.shelf70;
                    if(Resume120)ResumePage120(cursor);
                    else if(panel120==Panel120.Smart)SmartPage145(cursor);
                }
                return;
            }
            int focus=cursor;
            Game70 selected;
            if(tab==14&&selected90==null&&owner.shelf70!=null&&libraryCards90.TryGetValue(focus,out selected)){
                displayed70=owner.shelf70;
                LibraryPage90(selected.id,focus);
                return;
            }
            ConsolePage70();Select(focus);
        }
        void ConsolePage70(){
            displayed70=owner.shelf70;
            if(tab==13){timer.Stop();StreamPage70();return;}
            timer.Start();
            if(displayed70==null){
                Info("MI CONSOLA","Sincronizando","Al terminar de leer la biblioteca verás el estado de tus juegos.");
                ClearList("Biblioteca local");
                Item("\uE72C","Actualizar biblioteca","Vuelve a consultar los juegos visibles de Playnite.","Y",()=>owner.Queue70(),Mint);
                Hint62="Solo se incluyen los juegos visibles.";Select(0);return;
            }
            if(tab==14){LibraryPage90();return;}
            if(tab==10)StatsPage70();
            else if(tab==11)InstallPage70();
            else if(tab==12)EmulatorPage70();
            Select(0);
        }
        void Open70(Game70 row,bool install){
            if(owner.api==null)return;
            Guid id;
            if(!Guid.TryParse(row.id,out id))return;
            var target=owner.api.Database.Games.Get(id);
            if(!Same90(row,target)){Hint62="El juego ya no está en la biblioteca visible.";owner.Queue70();return;}
            if(install&&CanOfferInstall(target)){
                Close();owner.OpenCenter(target,6);return;
            }
            if(!install){OpenShelf90(row);return;}
            if(target.IsInstalling||target.IsUninstalling||target.IsRunning||target.IsLaunching){
                Hint62="Hay una operación en curso. Comprueba el estado en la ficha del juego.";return;
            }
            owner.api.MainView.SelectGame(id);Close();
        }
        void StatsPage70(){
            var all=owner.Rows120(displayed70.games);
            decimal seconds=all.Sum(g=>(decimal)g.seconds);
            int count=all.Count(g=>g.installed);
            var known=all.Where(g=>g.total>0&&g.unlocked>=0).ToList();
            Info(PlayerName120,PlayTime70(seconds),Number70(count,"instalado","instalados")+"   ·   "+Number70(all.Count(g=>g.favorite),"favorito","favoritos"),Symbol120[Team120.Current.avatar]);
            if(known.Count>0){
                var achieved=known.Sum(g=>(long)g.unlocked);
                var total=known.Sum(g=>(long)g.total);
                InstallMeter((int)(100m*achieved/Math.Max(total,1)));
                Note(achieved+" de "+total+" logros de la cuenta en "+Number70(known.Count,"juego","juegos")+" con datos.");
            }else Note("Cuando Steam o SuccessStory registren tus logros, aparecerán aquí.");
            ClearList("Tu espacio",Number70(all.Count,"juego visible","juegos visibles"));
            PlayerLinks120(all);
            Item("\uE80F","Inicio Luma","Filas de portadas, multijugador local y modo de invitados.","Abrir",()=>{if(!Resume161())StartSalon160(false,false);},Mint);
            var current=game==null?null:all.FirstOrDefault(x=>x.id==game.Id.ToString("D"));
            if(current!=null)Item("\uE735",current.name,Progress70(current)+"   ·   "+PlayTime70(current.seconds),"Ver logros",()=>Load(0),Gold);
            Item("\uE8F1","Colección","Instalados, recientes, favoritos, logros y emulación.","Explorar",()=>{selected90=null;Load(14);},Blue);
            foreach(var row in all.Where(g=>g!=current&&(!String.IsNullOrEmpty(g.last)||g.plays>0)).OrderByDescending(g=>g.last,StringComparer.Ordinal).Take(8)){
                DateTime at;
                var when=DateTime.TryParse(row.last,CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out at)?at.ToLocalTime().ToString("dd/MM/yyyy"):"Fecha pendiente";
                Item("\uE823",row.name,row.source+"   ·   "+when+"   ·   "+Number70(row.plays,"partida","partidas"),PlayTime70(row.seconds),()=>Open70(row,false),Mint);
            }
            Item("\uE896","Instalaciones","Consulta descargas y destinos para tu colección.","Ver estado",()=>Load(11),Blue);
            Item("\uE7FC","Emuladores","Consolas y juegos vinculados a Playnite.","Explorar",()=>Load(12),"#C7ACFF");
            Item("\uEC15","Juego a distancia","Comprueba Moonlight y tu servidor local.","Transmitir",()=>Load(13),Gold);
            Hint62=SaveHint120("Y    Sincronizar     ·     Tiempo y partidas de "+PlayerName120+".");
        }
        void InstallPage70(){
            var all=displayed70.games;
            var observed=(owner.receipts90??new List<Receipt90>()).Where(r=>all.Any(g=>g.id==r.game.ToString("D")&&g.source==r.source&&g.storeId==r.key)).ToList();
            var active=all.Where(g=>g.downloading&&!observed.Any(r=>r.game.ToString("D")==g.id)).ToList();
            int transfers=active.Count+observed.Count(r=>r.download);
            var installed=all.Where(g=>g.installed).ToList();
            Info("DESCARGAS",transfers==0?(observed.Any(r=>r.stage==Stage90.Pending)?"En espera":"En reposo"):transfers+" en curso",Number70(installed.Count,"título instalado","títulos instalados")+" de "+all.Count+" en la colección.");
            var known=installed.Where(g=>g.size>0).ToList();
            if(known.Count>0)Note(InstallBackend.Size((long)Math.Min(Int64.MaxValue,known.Sum(g=>(decimal)g.size)))+" en "+Number70(known.Count,"juego","juegos")+" con tamaño conocido.");
            var first=observed.FirstOrDefault(r=>r.download||r.stage==Stage90.Pending);
            if(first!=null){
                Note(first.source+"   ·   "+(first.stage==Stage90.Download?"Descarga":first.caption));
                if(first.percent>=0)InstallMeter(first.percent);
                else Note("Consulta el estado en la lista. Puedes seguir navegando.");
            }else Note("Steam y GOG confirman el destino en su cliente. Windows elige el disco para Xbox.");
            if(storeFilter70!=null){
                var list=all.Where(g=>g.source==storeFilter70).OrderByDescending(g=>g.downloading).ThenBy(g=>g.installed).ThenBy(g=>g.name).ToList();
                if(consoleOffset70>=list.Count)consoleOffset70=0;
                ClearList(storeFilter70,list.Count==0?"":(consoleOffset70+1)+"–"+Math.Min(consoleOffset70+20,list.Count)+"   /   "+list.Count);
                if(consoleOffset70>0)Item("\uE74A","Página anterior","","Volver",()=>{consoleOffset70-=20;ConsolePage70();});
                foreach(var g in list.Skip(consoleOffset70).Take(20)){
                    bool ready=!g.installed&&!String.IsNullOrEmpty(g.storeId);
                    Item("\uE8F1",g.name,g.downloading?"En curso":g.installed?"Instalado":ready?"Por instalar":"Gestionado por el proveedor",
                        ready?"Ver opciones":"Seleccionar",()=>Open70(g,ready),g.installed?Mint:Blue);
                }
                if(list.Count>consoleOffset70+20)Item("\uE74B","Página siguiente","","Continuar",()=>{consoleOffset70+=20;ConsolePage70();});
                Item("\uE72B","Todas las tiendas","","Volver",GoBack,Soft);
                Hint62="B    Todas las tiendas     ·     Comprueba el destino antes de instalar.";
                return;
            }
            ClearList("Estado de instalación",transfers+" en curso");
            foreach(var r in observed)ShowReceipt90(r);
            foreach(var row in active.Take(30)){
                string state=row.source+"   ·   Sigue el progreso en el cliente.";
                if(row.source=="Epic"&&owner.epicJob!=null&&owner.epicJob.Id==row.storeId)
                    state="Epic   ·   "+(owner.epicJob.Percent>=0?owner.epicJob.Percent+" %":owner.epicJob.Message);
                if(row.source=="Xbox"&&owner.currentWindowsJob!=null&&owner.currentWindowsJob.Target.Addresses(row.storeId))
                    state="Xbox   ·   "+owner.currentWindowsJob.State;
                Item("\uE896",row.name,state,"Estado",()=>Open70(row,true),Mint);
            }
            if(CanOfferInstall(game)&&!observed.Any(r=>r.game==game.Id)&&!active.Any(x=>x.id==game.Id.ToString("D")))
                Item("\uE8B7",game.Name,"Comprueba la edición, el espacio y las opciones de esta tienda.","Ver opciones",()=>Load(6),Gold);
            foreach(var group in all.GroupBy(g=>g.source).OrderByDescending(g=>g.Count()).Take(12)){
                string source=group.Key;
                int ready=group.Count(g=>g.installed);
                Item("\uE8F1",group.Key,Number70(ready,"instalado","instalados")+" de "+group.Count()+" en la colección",
                    "Explorar",()=>{storeFilter70=source;consoleOffset70=0;ConsolePage70();},Blue);
            }
            Item("\uE72C","Actualizar estado","Se muestran operaciones que Playnite o Luma pueden confirmar.","Y",()=>{owner.Queue70();Hint62="Actualizando la biblioteca…";},Soft);
            Hint62=observed.Count==0?"Y    Actualizar     ·     Abrir una ficha no inicia la descarga.":"Y    Actualizar     ·     Los avisos de la tienda siguen en su cliente.";
        }
        void EmulatorPage70(){
            var all=owner.Rows120(displayed70.games).Where(g=>!String.IsNullOrEmpty(g.emulation)).ToList();
            var systems=all.GroupBy(Platform70).OrderBy(g=>g.Key).ToList();
            Info("EMULACIÓN",Number70(all.Count,"juego","juegos"),Number70(systems.Count,"plataforma","plataformas")+"   ·   "+all.Count(g=>g.emulatorReady)+" con emulador asociado.");
            if(Has110(Module110.Emu))Note("Añade una consola, elige tus carpetas y actualiza los juegos desde aquí.");
            else Note("Usa Playnite de escritorio para asociar emuladores, perfiles y tus propias ROM. Aquí se conserva la configuración de cada juego.");
            if(emulatorFilter70==null){
                ClearList("Plataformas",Number70(systems.Count,"grupo","grupos"));
                foreach(var group in systems){
                    var title=group.Key;
                    Item("\uE7FC",title,String.Join("   ·   ",group.Select(g=>g.emulation).Distinct().Take(3)),Number70(group.Count(),"juego","juegos"),()=>{
                        emulatorFilter70=title;consoleOffset70=0;ConsolePage70();
                    },"#C7ACFF");
                }
                if(Has110(Module110.Emu)){
                    Item("\uE713","Gestionar emuladores","Configura consolas, juegos y carpetas de partidas.","Configurar",()=>Configure110(Module110.Emu),Blue);
                    if(owner.modules110.emulators)Item("\uE72C","Actualizar juegos","Vuelve a explorar las carpetas seleccionadas.","Actualizar",()=>Sync110(Module110.Emu),Mint);
                }else if(systems.Count==0)Item("\uE713","Configurar la primera consola","En el menú de escritorio abre Biblioteca → Configurar emuladores. Importa después tus juegos.","Entendido",Close,Blue);
            }else{
                var games=all.Where(g=>Platform70(g)==emulatorFilter70).OrderBy(g=>g.name).ToList();
                if(consoleOffset70>=games.Count)consoleOffset70=0;
                ClearList(emulatorFilter70,Number70(games.Count,"juego","juegos"));
                if(consoleOffset70>0)Item("\uE74A","Página anterior","","Volver",()=>{consoleOffset70-=20;ConsolePage70();});
                foreach(var row in games.Skip(consoleOffset70).Take(20))
                    Item("\uE7FC",row.name,row.emulation+"   ·   "+PlayTime70(row.seconds),row.emulatorReady?"Seleccionar":"Revisar ficha",()=>Open70(row,false),row.emulatorReady?Mint:Gold);
                if(games.Count>consoleOffset70+20)Item("\uE74B","Página siguiente","","Continuar",()=>{consoleOffset70+=20;ConsolePage70();});
                Item("\uE72B","Todas las consolas","","Volver",GoBack,Soft);
            }
            Hint62="Y    Actualizar     ·     La asociación no verifica la ROM ni la BIOS.";
        }
        async void StreamPage70(){
            if(Client110){ClientPage110();return;}
            int ticket=version;
            Info("JUEGO A DISTANCIA","Comprobando…","Buscando el anfitrión local y Moonlight.");
            ClearList("Conexión");
            try{
                var status=owner.api==null?(stream70??new Stream70()):await Task.Run(()=>Stream70.Detect());
                if(closed||ticket!=version||tab!=13)return;
                stream70=status;
                Info("ANFITRIÓN",status.active?"Servicio activo":status.host==""?"Sin detectar":"Detenido",
                    status.host==""?"No se encontró Winpollo ni Sunshine en las ubicaciones habituales.":status.host+" en esta PC. El servicio activo no confirma una sesión.");
                Note("Abre Moonlight desde tu otra pantalla. Elige esta PC y vincula únicamente tus dispositivos.");
                ClearList("Transmitir desde esta PC",status.host);
                Item("\uE8F1",status.playniteEntry?"Playnite en el catálogo":"Biblioteca de Playnite",status.playniteEntry?
                    "Elige Playnite desde la otra pantalla. Prepara tu juego aquí.":"Revisa el catálogo en el servidor antes de conectarte desde Moonlight.",
                    "Colección",()=>{selected90=null;Load(14);},Blue);
                if(Has110(Module110.Stream))Item("\uEC15","Configurar transmisión","Elige los juegos que compartirás con Moonlight.","Servidor",()=>Configure110(Module110.Stream),Mint);
                if(status.active&&status.port!=0)
                    Item("\uE774","Administrar "+status.host,"Abre el panel HTTPS local en tu navegador. Comprueba el certificado antes de continuar.","Panel local",()=>{
                        Process.Start(new ProcessStartInfo("https://localhost:"+status.port+"/"){UseShellExecute=true});
                    },Gold);
                if(Stream70.ApplicationFile(status.client))
                    Item("\uE7F4","Abrir Moonlight","Conéctate a otro equipo desde esta PC.","Abrir cliente",()=>{
                        if(Stream70.ApplicationFile(status.client))Process.Start(new ProcessStartInfo(status.client){UseShellExecute=false});
                    },Blue);
                Item("\uE72C","Volver a comprobar","Actualiza el estado sin detener servicios ni cambiar la red.","Y",()=>Load(13),Mint);
                Item("\uE72B","Volver a la biblioteca","Deja Playnite listo para conectarte desde Moonlight.","Biblioteca",Close,Soft);
                Hint62="Y    Comprobar     ·     Los códigos de vinculación se quedan en tu equipo.";
                Select(0);
            }catch(Exception ex){if(!closed&&ticket==version)Error(ex);}
        }
    }
}
