using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Game=NativeLibrary159.Entry;
using Keys=System.Windows.Forms.Keys;
using FilePath=System.IO.Path;

// This host is deliberately opt-in and uses a separate application directory.
// The installed hub, shortcuts and account settings are not changed.
internal sealed partial class ClassicHost:IDisposable {
    internal readonly Grid surface;
    readonly bool test;
    bool disposed,loading,pending;
    readonly ClassicSky sky;
    readonly ClassicGrid grid;
    readonly ClassicDetails details;
    readonly ClassicLaunch launch;
    readonly ClassicInstall installs;
    readonly Grid rail,categories;
    int group,at,revision,player;
    string[] groups=new string[0];
    readonly Dictionary<string,int> positions=new Dictionary<string,int>();
    Game[] all=new Game[0],visible=new Game[0];
    Luz.NativeOrder159 order=new Luz.NativeOrder159();
    readonly Dictionary<string,ImageSource> covers=new Dictionary<string,ImageSource>();
    // Cover art belongs to the title. Progress belongs to the player as well.
    sealed class SeatProgress177 {
        internal readonly Dictionary<string,string> awards=new Dictionary<string,string>();
        internal readonly Dictionary<string,int> percents=new Dictionary<string,int>();
    }
    readonly SeatProgress177[] players177=Enumerable.Range(0,8).Select(i=>new SeatProgress177()).ToArray();
    Dictionary<string,string> awards{get{return players177[player].awards;}}
    Dictionary<string,int> percents{get{return players177[player].percents;}}
    readonly HashSet<string> queried177=new HashSet<string>();
    readonly HashSet<string> requested=new HashSet<string>();
    readonly System.Threading.SemaphoreSlim workers=new System.Threading.SemaphoreSlim(3);
    readonly DispatcherTimer clock=new DispatcherTimer();
    readonly DispatcherTimer message=new DispatcherTimer();
    static readonly string Home=FilePath.Combine(AppDomain.CurrentDomain.BaseDirectory,"Preview");
    string PlayerFile{get{return FilePath.Combine(PlayerHome,"player-"+(player+1)+".json");}}
    Game chosen{get{return at<visible.Length&&at<10?visible[at]:null;}}
    bool more{get{return at==10&&visible.Length>10;}}
    T Part<T>(string id) where T:FrameworkElement{
        var value=surface.FindName(id) as T;
        if(value==null)throw new InvalidDataException("Falta el elemento "+id);
        return value;
    }
    void On(string id,Action action){Part<Button>(id).Click+=delegate{action();};}
    internal ClassicHost(bool check){
        test=check;
        using(var stream=typeof(ClassicHost).Assembly.GetManifestResourceStream("ClassicHome.xaml"))
            surface=(Grid)XamlReader.Load(stream);
        Skin62.Parse("72BFFF 5AF2ED 081521 xbox ocean -");
        if(!test)RefreshLook();
        Skin62.Apply(surface.Resources);
        surface.Resources["LumaFriendsLabel"]="Amigos";
        surface.Resources["LumaMusicLabel"]="";
        surface.Resources["LumaCategoryMode"]="Iconos";
        rail=Part<Grid>("LumaShelf131");categories=Part<Grid>("NativeCategories");
        sky=new ClassicSky(Part<Grid>("NativeSky"));
        surface.Resources["LumaCosmos"]=sky.Cosmos;
        if(!check){sky.UsePreferences(Home);sky.Trailer(Part<Grid>("LumaTrailer120"));}
        ClassicRail.Favorite=e=>order.favorites.Contains(e.id);
        grid=new ClassicGrid(Part<Grid>("Collection"),Cover,Award,Pick,Return);
        grid.PageChanged+=WarmGrid;
        grid.SelectionChanged+=Motion;
        details=new ClassicDetails(Part<Grid>("Details"),ClassicArt.Get,Pick,Return){Preview=test};
        details.Activity=Notice;
        On("PART_ButtonPlay",()=>Pick(chosen,"play"));
        On("PART_ButtonInstall",()=>Pick(chosen,"install"));
        On("PART_ButtonDetails",()=>Pick(chosen,"details"));
        On("PART_ButtonSearch",()=>Gallery(true));
        On("LumaFavorite118",()=>Favorite(chosen));
        On("LumaRailHome",()=>Side(false));
        On("LumaRailQuick",()=>Side(true));
        On("LumaAwards",()=>Pick(chosen,"awards"));
        On("LumaRailAwards",()=>Pick(chosen,"awards"));
        On("LumaFriends",()=>Pick(chosen,"friends"));
        On("LumaRailFriends",()=>Pick(chosen,"friends"));
        On("LumaRailSongs",()=>Tools("music"));
        On("LumaRailStore",()=>Tools("store"));
        On("Filters",()=>Tools("filter"));
        On("GameOptions",()=>Tools("game"));
        On("Menu",()=>Side(false));
        On("Downloads",()=>Tools("downloads"));
        On("Notifications",()=>Tools("alerts"));
        var library=Part<TextBlock>("LumaBrowse131");
        library.Cursor=System.Windows.Input.Cursors.Hand;
        library.MouseLeftButtonUp+=delegate{Gallery(false);};
        Part<Grid>("LumaMoreHero131").MouseLeftButtonUp+=delegate{Gallery(false);};
        clock.Interval=TimeSpan.FromSeconds(8);
        clock.Tick+=delegate{Time();if(details!=null)details.CheckSocial180();};
        message.Interval=TimeSpan.FromSeconds(4);
        message.Tick+=delegate{message.Stop();Part<TextBlock>("PART_ElemProgressIndicator").Visibility=Visibility.Collapsed;};
        Time();if(!test)clock.Start();
        InitPanels();
        launch=new ClassicLaunch(surface,Return);
        installs=new ClassicInstall(surface,Return,Refresh,Notice,test,()=>OpenGrid(Collection("Por instalar"),0,"Por instalar",false));
        installs.library180=()=>all;
    }
    string lastSkin="";
    void RefreshLook(){
        if(test)return;
        try{
            var palette=FilePath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LumaPC","look62.txt");
            if(!NativeLibrary159.LocalFile(palette,180))return;
            string value=File.ReadAllText(palette).Trim();
            if(value==lastSkin||!Skin62.Parse(value))return;
            lastSkin=value;Skin62.Apply(surface.Resources);
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    void Time(){Part<TextBlock>("Clock").Text=DateTime.Now.ToString("HH:mm");if(active)RefreshLook();UpdateBattery183();}
    void Announce(string text){
        var t=Part<TextBlock>("PART_ElemProgressIndicator");
        t.Text=text;t.Visibility=Visibility.Visible;
        message.Stop();if(!test)message.Start();
    }
    static bool Pc(Game game){return new[]{"Steam","Epic","GOG","Local","Xbox"}.Contains(game.source);}
    internal static string Platform(Game game){return ClassicRemote.Streamed(game)?ClassicRemote.Platform:Pc(game)?"PC (Windows)":game.source;}
    internal static bool OfflineConsole189(Game game){
        return ClassicRemote.Emulator(game)&&game.start==null;
    }
    // An archived console identity can display art and history. Only Emu.Append,
    // after validating the module, engine and file, may attach a launch action.
    internal static Game[] KeepConsoleCards189(IEnumerable<Game> scanned,IEnumerable<ClassicArchive.Record> archive){
        var unique=new HashSet<string>(StringComparer.Ordinal);
        var rows=scanned.Where(g=>unique.Add(g.id)).ToList();
        foreach(var record in archive){
            if(record==null||String.IsNullOrWhiteSpace(record.name)||String.IsNullOrEmpty(record.id)||
                !record.id.StartsWith("emu_",StringComparison.Ordinal)||!NativeLibrary159.Emu.Token(record.id.Substring(4))||
                !String.Equals(record.previous,NativeLibrary159.EmulatorGuid159(record.id).ToString("D"),StringComparison.OrdinalIgnoreCase)||
                !unique.Add(record.id))continue;
            string platform=NativeLibrary159.Emu.Platform189(record.id.Substring(4));
            var shell=new Game(record.id,record.name,platform,"","",null){guid=record.previous};
            var cover=ClassicArchive.Art(shell);
            if(!String.IsNullOrEmpty(cover)&&NativeLibrary159.LocalFile(cover,24<<20))
                shell=new Game(record.id,record.name,platform,cover,"",null){guid=record.previous};
            rows.Add(shell);
        }
        return rows.ToArray();
    }
    static Game[] Read(){
        return Scan189(NativeLibrary159.Read());
    }
    internal static Game[] Scan189(Game[] local){
        var remote=NativeStores160.Read(local,false);
        return KeepConsoleCards189(local.Concat(remote).Concat(ClassicRemote.Read()).Concat(ClassicArchive.Tools()),ClassicArchive.MissingConsoles189());
    }
    internal static Luz.NativeOrder159 TrayOrder(){
        int seat=0;
        var path=FilePath.Combine(PlayerHome,"players.json");
        if(File.Exists(path)){
            if(!NativeLibrary159.LocalFile(path,4096))throw new InvalidDataException();
            var profile=new JavaScriptSerializer().Deserialize<Options>(File.ReadAllText(path));
            if(profile==null||!profile.Valid())throw new InvalidDataException();
            seat=profile.seat;
        }
        var loaded=ReadOrder(seat);
        if(labProfileHome==null)OverlayPlayer177(seat);
        return loaded;
    }
    void LoadPlayer(){
        if(!MemoryProfiles)ReadProfileText(PlayerFile,1<<20);
        order=ReadOrder(player);
    }
    static Luz.NativeOrder159 ReadOrder(int player){
        var file=FilePath.Combine(PlayerHome,"player-"+(player+1)+".json");
        if(File.Exists(file)&&!NativeLibrary159.LocalFile(file,1<<20))throw new InvalidDataException();
        if(!File.Exists(file)&&player<4&&labProfileHome==null){
            string source=player==0?Luz.NativePrefs159:FilePath.Combine(FilePath.GetDirectoryName(Luz.NativePrefs159),"jugador-"+(player+1)+"-160.json");
            if(NativeLibrary159.LocalFile(source,1<<20))file=source;
        }
        return Luz.NativeOrder159.Read(file);
    }
    bool Save(){
        if(MemoryProfiles){Publish();return true;}
        if(readOnly)return false;
        try{
            var json=new JavaScriptSerializer().Serialize(order);
            if(System.Text.Encoding.UTF8.GetByteCount(json)>900000)throw new InvalidDataException();
            WriteProfileText(PlayerFile,json,1<<20);Publish();return true;
        }catch{Announce("No se pudo guardar el perfil.");return false;}
    }
    void CatalogStatus(string status){
        System.Windows.Automation.AutomationProperties.SetItemStatus(Part<Button>("Downloads"),status);
    }
    void Refresh(){RefreshLibrary189(null);}
    async void RefreshLibrary189(string rescan){
        if(test||loading)return;
        loading=true;CatalogStatus("Actualizando");Announce("Actualizando la biblioteca…");
        try{
            var games=await Task.Run(()=>Read());
            if(disposed)return;
            var resume=pending?null:await Task.Run(()=>FindSession181(games));
            if(disposed)return;
            string keep=groups.Length==0?"Instalados":groups[group];
            string keepId=chosen!=null?chosen.id:null;
            string gridId=grid.Current!=null?grid.Current.id:null;
            Bind(games,keep,resume);
            int n=Array.FindIndex(visible,v=>v.id==keepId);
            if(n>=0&&n<10)Select(n);
            if(grid.Active){
                gridSet=Collection(grid.Scope);
                grid.ReplaceEntries(gridSet,gridId);
            }
            CatalogStatus("Juegos disponibles: "+games.Length);
            if(rescan!=null){
                bool available=games.Any(g=>g.id==rescan&&g.start!=null);
                Announce(available?"Juego disponible. Pulsa X para jugar.":"Comprueba la unidad y la ruta en Emuladores.");
            }else if(NativeStores160.Recovered189)Announce("Catálogo recuperado de la copia de seguridad de Luma.");
            else if(resume==null||playing179!=resume)Announce(games.Length+" juegos en la biblioteca");
        }catch{if(!disposed)CatalogStatus("Error al leer el catálogo");Announce("No se pudo completar la lectura de las tiendas.");}
        finally{loading=false;}
    }
    void Bind(Game[] games,string tab,Playing179 resume=null){
        queried177.Clear();
        all=games;BindSmart(games);
        if(!test&&!readOnly)installs.Observe183(player,PlayerHome,games);
        var from=all.Select(g=>g.source).Distinct().ToArray();
        var stores=new[]{"Steam","Epic","GOG","Xbox"};
        groups=new[]{"Instalados","Recientes","Favoritos"}.Concat(stores.Where(from.Contains))
            .Concat(all.Any(Pc)?new[]{"PC (Windows)"}:new string[0])
            .Concat(from.Except(stores).Where(n=>n!="Local"&&n!="PC (Windows)").OrderBy(n=>n).Select(n=>n=="Moonlight"?ClassicRemote.Platform:n)).ToArray();
        Category(Math.Max(0,Array.IndexOf(groups,tab)));Ready(resume);
    }
    Game[] Sort(IEnumerable<Game> games){
        return games.OrderBy(x=>System.Text.RegularExpressions.Regex.Replace(x.name.TrimStart(' ','-'),@"^(?:the|a|an)\s+","",System.Text.RegularExpressions.RegexOptions.IgnoreCase),StringComparer.CurrentCultureIgnoreCase).ThenBy(x=>x.id,StringComparer.Ordinal).ToArray();
    }
    Game[] Collection(string tab){
        if(SmartScope(tab))return SmartCollection(tab);
        if(tab=="Todos")return Sort(all);
        if(tab=="Recientes"||tab=="Favoritos")return order.Filter(all,tab,"");
        if(tab=="PC (Windows)")return Sort(all.Where(Pc));
        if(tab==ClassicRemote.Platform)return Sort(all.Where(ClassicRemote.Streamed));
        if(tab=="Instalados")return Sort(all.Where(x=>x.start!=null&&!ClassicRemote.Streamed(x)));
        if(tab=="Por instalar")return Sort(all.Where(x=>x.start==null&&!ClassicArchive.Info(x)));
        return Sort(all.Where(x=>x.source==tab));
    }
    void Category(int index){
        if(groups.Length==0)return;
        group=(index+groups.Length)%groups.Length;
        visible=Collection(groups[group]);
        int n;positions.TryGetValue(groups[group],out n);
        ClassicRail.Categories(categories,groups,group,Category);
        Select(n);
    }
    ImageSource Cover(Game game){ImageSource v;return game!=null&&covers.TryGetValue(game.id,out v)?v:null;}
    string Award(Game game){
        string v;if(awards.TryGetValue(game.id,out v))return v;
        Luz.History159 h;
        return order.history.TryGetValue(game.id,out h)&&h.total>0?h.wins+" / "+h.total:
            player==0?ClassicArchive.Progress(game):"";
    }
    void Cards(){
        ClassicRail.Shelf(rail,visible,at,Cover,Award,i=>{
            if(i!=at)Select(i);else if(more)Gallery(false);else Pick(chosen,"details");
        });
    }
    void Select(int n,bool navigation=false){
        int next=Math.Max(0,Math.Min(n,Math.Min(10,visible.Length-1)));
        // Holding the D-pad at an edge must not blank the logo or invalidate
        // its in-flight load. Rebinding a category still refreshes the slot.
        if(navigation&&next==at)return;
        at=next;
        positions[groups[group]]=at;
        var game=chosen;
        ++revision;
        Cards();if(!anyPanel&&!grid.Active&&!details.Active)music.Select(game);
        Part<Grid>("scene").Visibility=game==null?Visibility.Hidden:Visibility.Visible;
        Part<Grid>("LumaMoreHero131").Visibility=more?Visibility.Visible:Visibility.Collapsed;
        Part<TextBlock>("LumaMoreCount131").Text=visible.Length+" juegos";
        Part<Button>("PART_ButtonPlay").Visibility=game!=null&&game.start!=null?Visibility.Visible:Visibility.Collapsed;
        ActiveButton179();
        Part<Button>("PART_ButtonInstall").Visibility=game!=null&&!ClassicArchive.Info(game)&&game.start==null?Visibility.Visible:Visibility.Collapsed;
        surface.Resources.Remove("LumaLogo");
        Part<Image>("wordmark").Effect=null;
        Part<TextBlock>("HeadlineCue").Tag=game==null?null:game.id;
        Header(game,"","");FavoriteStatus(game);
        if(!test){
            if(game==null)sky.Select(null,null);else LoadIdentity(game,revision);
            foreach(var g in visible.Take(10))Warm(g);
        }
    }
    string Last(Game g){
        string raw;DateTime when;
        if(!order.last160.TryGetValue(g.id,out raw)||!DateTime.TryParse(raw,out when))return null;
        var d=(DateTime.Today-when.ToLocalTime().Date).Days;
        return d==0?"Hoy":d==1?"Ayer":when.ToLocalTime().ToString("dd/MM/yyyy");
    }
    void Header(Game g,string genre,string year){
        long seconds=0;Luz.History159 old;
        if(g!=null){
            order.played160.TryGetValue(g.id,out seconds);
            if(order.history.TryGetValue(g.id,out old))seconds+=old.seconds;
        }
        string badge=g==null?"":Award(g);
        int percent=0;
        if(g!=null&&!percents.TryGetValue(g.id,out percent)&&order.history.TryGetValue(g.id,out old)&&old.total>0)percent=100*old.wins/old.total;
        surface.Resources["LumaAchievementSummary"]=badge.Length==0?"":badge+" logros";
        surface.Resources["LumaAchievementProgress"]=(double)Math.Max(0,Math.Min(100,percent));
        surface.DataContext=new {Count=visible.Length,SelectedGame=g==null?null:new {
            Library=g.source,DisplayName=g.name,Favorite=order.favorites.Contains(g.id),Platform=Platform(g)+(OfflineConsole189(g)?"   ·   Sin conexión":""),
            Genre=genre,Year=year,Playtime=seconds,Duration=seconds>=3600?seconds/3600+" h "+seconds/60%60+" min":Math.Max(1,seconds/60)+" min",LastActivity=Last(g)
        }};
    }
    void ShowIdentity(Game game,ImageSource logo,ImageSource wallpaper,string[] meta){
        if(logo!=null)surface.Resources["LumaLogo"]=logo;
        Part<Image>("wordmark").Effect=ClassicArt.LogoShadow(logo);
        Header(game,meta[0],meta[1]);sky.Select(game,wallpaper);
    }
    async void LoadIdentity(Game game,int stamp){
        try{
            await Task.Delay(105);if(disposed||stamp!=revision)return;
            var result=await Task.Run(()=>new{logo=ClassicArt.Get(game,"logo"),wall=ClassicArt.Get(game,"background"),meta=ClassicMetadata.Header(game)});
            if(disposed||stamp!=revision)return;
            ShowIdentity(game,result.logo,result.wall,result.meta);
        }catch{if(!disposed&&stamp==revision)sky.Select(game,null);}
    }
    void WarmGrid(){if(!test&&grid.Active)foreach(var game in grid.VisibleEntries)Warm(game);}
    async void Warm(Game game){
        bool cached=covers.ContainsKey(game.id);
        if(cached&&(player!=0||queried177.Contains(game.id))||!requested.Add(game.id))return;
        try{
            await workers.WaitAsync();
            try{
                if(disposed||!(grid.Active&&grid.VisibleEntries.Contains(game))&&!visible.Take(10).Contains(game))return;
                if(!cached){
                    var image=await Task.Run(()=>ClassicArt.Thumbnail(game));
                    if(disposed)return;
                    if(covers.Count>=80)foreach(string key in covers.Keys.Where(k=>!visible.Take(10).Any(x=>x.id==k)&&!grid.VisibleEntries.Any(x=>x.id==k)).Take(40).ToList())covers.Remove(key);
                    covers[game.id]=image;
                    if(toolOpen&&menu=="continue"&&focus<resumeRows.Length&&resumeRows[focus]==game)ContinuePreview();
                }
                // A guest may have populated the art cache before Player 1
                // ever opened this page. This fetch is independent of the art.
                if(player==0&&queried177.Add(game.id))await WarmProgress(game);
                if(disposed)return;
                if(grid.Active)grid.Refresh();if(visible.Take(10).Contains(game))Cards();
            }finally{workers.Release();}
        }catch{if(!disposed&&!covers.ContainsKey(game.id))covers[game.id]=null;}
        finally{requested.Remove(game.id);}
    }

    void FavoriteStatus(Game game){
        if(game==null)return;
        var button=Part<Button>("LumaFavorite118");
        bool marked=order.favorites.Contains(game.id);
        System.Windows.Automation.AutomationProperties.SetName(button,(marked?"Quitar de Favoritos · ":"Añadir a Favoritos · ")+game.name);
        System.Windows.Automation.AutomationProperties.SetItemStatus(button,marked?"Favorito":"Sin marcar");
    }
    void Favorite(Game game){
        if(game==null)return;
        int previous=order.favorites.IndexOf(game.id);
        order.Star(game.id);
        if(!Save()){
            if(previous<0)order.favorites.Remove(game.id);else order.favorites.Insert(previous,game.id);
            return;
        }
        // Keep the opened detail even after X removes it from its source.
        // LB/RB can still step across that gap, including a filtered grid.
        bool favoriteRail=groups.Length>0&&groups[group]=="Favoritos";
        bool inFavorites=details.Active&&game==target&&(grid.Active?grid.Scope=="Favoritos":favoriteRail);
        if(inFavorites)favoriteGap=previous<0?-1:Array.FindIndex(grid.Active?gridSet:visible,g=>g.id==game.id);
        if(favoriteRail){
            if(inFavorites&&!grid.Active&&previous<0)positions["Favoritos"]=0; // Star inserts first.
            Category(group);
        }
        else{Cards();if(chosen==game){FavoriteStatus(game);Part<Button>("LumaFavorite118").SetCurrentValue(FrameworkElement.TagProperty,order.favorites.Contains(game.id));}}
        if(grid.Active&&grid.Scope=="Favoritos"){
            gridSet=Collection("Favoritos");grid.ReplaceEntries(gridSet,inFavorites&&previous<0?game.id:null);
        }else if(grid.Active)grid.Refresh();
        if(inFavorites&&favoriteGap>=0&&(grid.Active?grid.Current==null:visible.Length==0)){
            details.Close();Return();
        }
    }
    void Gallery(bool search){
        OpenGrid(visible,more?0:at,groups[group],search);
    }
    void OpenGrid(Game[] rows,int start,string name,bool search){
        HideTools();grid.Scope=name;grid.Open(rows,start,search);gridSet=rows;WarmGrid();Motion();
    }
    Game[] gridSet=new Game[0];
    Game target;
    int favoriteGap=-1;
    string lastAction="";
    void Return(){
        if(SmartReturn())return;
        if(!details.Active){target=null;favoriteGap=-1;Cards();if(grid.Active)grid.Refresh();}
        if(grid.Active&&!details.Active&&!anyPanel)grid.Restore();
        Motion();
    }
    void Pick(Game game,string action){
        lastAction=action;
        if(game==null&&action!="friends")return;
        if(action=="favorite"){Favorite(game);return;}
        if(action=="rescan-console"&&OfflineConsole189(game)){
            details.Close();Return();RefreshLibrary189(game.id);return;
        }
        if(action=="previous"||action=="next"){
            var set=grid.Active?gridSet:visible;
            // A library refresh may replace the object while details are open.
            int i=Array.FindIndex(set,g=>g.id==game.id);
            int step=action=="previous"?-1:1;
            if(i>=0)game=grid.Active?grid.Adjacent(set[i],step):set[(i+set.Length+step)%set.Length];
            else{
                if(!details.Active||game!=target||favoriteGap<0||set.Length==0)return;
                if(grid.Active){
                    // ReplaceEntries anchors the next visible match or, when
                    // the last match vanished, the previous one. Never skip it.
                    int anchor=Array.IndexOf(set,grid.Current);
                    if(anchor<0)return;
                    bool anchoredAfter=anchor>=favoriteGap;
                    game=anchoredAfter==(step>0)?grid.Current:grid.Adjacent(grid.Current,step);
                }else game=set[(favoriteGap+set.Length+(step<0?-1:0))%set.Length];
            }
            if(game==null)return;
            if(!grid.Active&&Array.IndexOf(set,game)<10)Select(Array.IndexOf(set,game));
            action="game";
        }
        if(ClassicArchive.Info(game)&&(action=="play"||action.StartsWith("install")||action=="xbox-confirmed"))action="details";
        if(action=="install-options"){installs.Open(game);Motion();return;}
        if(action=="play"&&ResumeSession179(game))return;
        if(action=="play"&&game.start==null)action="install";
        if(action=="play"||action=="install-confirmed"||action=="xbox-confirmed"){
            if(!test)Dispatch(game,action);
            else if(labPlay!=null&&action=="play")labPlay(game);
            else Return();
            return;
        }
        if(action=="energy"||action=="music"||action=="store"){Tools(action);return;}
        favoriteGap=-1;target=game;details.Open(game,action=="details"?"game":action,order,player==0);Motion();
    }
    bool active=true;
    void Motion(){
        bool home=active&&!launch.Active&&!pending&&!details.Active&&!grid.Active&&!anyPanel;
        bool gallery=active&&grid.Active&&!launch.Active&&!pending&&!details.Active&&!anyPanel;
        sky.SetActive(home);
        if(home||gallery)music.Select(gallery?grid.Current:chosen);
        music.SetActive(home||gallery||active&&music.Active);
    }
    void Input(Keys key,long seat=0,bool clean=true){
        if(key==Keys.None||disposed||SkipIntro())return;
        if(launch.Active){launch.Input(key);return;}
        // The left stick opens the side menu only on the shelf. In any
        // panel, including an installation, it must navigate upwards.
        if(key==Keys.F2&&(anyPanel||details.Active||grid.Active))key=Keys.Up;
        if(installs.Active){installs.Input(key);return;}
        if(grid.Active&&!details.Active&&!anyPanel&&!grid.Typing){
            if(key==Keys.Home){Tools("game");return;}
            if(key==Keys.F7){Pick(grid.Current,"awards");return;}
            if(key==Keys.F9){Pick(grid.Current,"friends");return;}
            if(key==Keys.F10||key==Keys.F11){Tools(key==Keys.F10?"store":"music");return;}
        }
        if(toolOpen){ToolInput(key,seat,clean);return;}
        if(music.Active){music.Input(key);return;}
        if(store.Active){store.Input(key);return;}
        if(details.Active){details.Input(key);return;}
        if(grid.Active){grid.Input(key);WarmGrid();return;}
        if(key==Keys.Escape||key==Keys.Back||key==Keys.F2){
            Side(false);return;
        }
        if(key==Keys.F5){Refresh();return;}
        if(groups.Length==0)return;
        switch(key){
            case Keys.PageUp:Category(group-1);break;
            case Keys.PageDown:Category(group+1);break;
            case Keys.Right:Select(at+1,navigation:true);break;
            case Keys.Left:Select(at-1,navigation:true);break;
            case Keys.BrowserForward:Select(10,navigation:true);break;
            case Keys.BrowserBack:Select(0,navigation:true);break;
            case Keys.Enter:if(more)Gallery(false);else Pick(chosen,"details");break;
            case Keys.X:if(!more)Pick(chosen,"play");break;
            case Keys.Y:Gallery(true);break;
            case Keys.Up:case Keys.F8:Favorite(chosen);break;
            case Keys.Tab:case Keys.F3:Tools("collections");break;
            case Keys.Home:case Keys.F4:Tools("game");break;
            case Keys.F6:Tools("filter");break;
            case Keys.F7:Pick(chosen,"awards");break;
            case Keys.F9:Pick(chosen,"friends");break;
            case Keys.F10:Tools("store");break;
            case Keys.F11:Tools("music");break;
            case Keys.F12:Side(true);break;
        }
    }
    // A controller may also send a virtual keyboard Up. Only the direct
    // D-pad signal or F8 toggles a favorite on the shelf (Gallery131).
    bool KeyboardInput(Keys key,System.Windows.Input.ModifierKeys modifiers,bool repeat){
        if(modifiers!=System.Windows.Input.ModifierKeys.None)return false;
        if(grid.Typing&&!details.Active&&!anyPanel&&!launch.Active&&
            (key>=Keys.A&&key<=Keys.Z||key>=Keys.D0&&key<=Keys.D9||key==Keys.Space))return false;
        if(key==Keys.Up&&!grid.Active&&!details.Active&&!anyPanel&&!launch.Active)return true;
        if(repeat&&(key<Keys.Left||key>Keys.Down))return true;
        Input(key);return true;
    }
    internal Func<Luz.Pads62> bridge;
    internal void Mount(Window window){
        var pad=new ClassicController();
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(18)};
        window.Activated+=delegate{active=true;RefreshLook();pad.Reset();Motion();timer.Start();};
        window.Deactivated+=delegate{StopIntro();active=false;pad.Reset();DropPadChoice185();Motion();timer.Stop();};
        window.Closing+=(s,e)=>{
            if(!shuttingDown&&(installs.Running||pending)){
                e.Cancel=true;
                if(pending)window.WindowState=WindowState.Minimized;
                else Announce("Espera a que termine la instalación antes de salir.");
            }
        };
        window.Closed+=delegate{timer.Stop();Dispose();};
        timer.Tick+=delegate{
            if(test||!window.IsActive||disposed)return;
            // A passive panel may leave this window active in Windows.
            if(overlayOwns179!=null&&overlayOwns179()){pad.Reset();DropPadChoice185();return;}
            pad.Bridge=bridge;pad.RepeatUp=grid.Active||details.Active||anyPanel;
            var key=pad.Read();
            InputPad185(pad,key);
            if(toolOpen&&menu=="smartgame"&&seats175!=null)
                seats175.Draw(pad.shownFrame,pad.xOnline,pad.xMoving,DateTime.UtcNow.Ticks);
        };
        window.PreviewKeyDown+=delegate(object sender,System.Windows.Input.KeyEventArgs e){
            if(e.Key==System.Windows.Input.Key.System)return;
            var k=(Keys)System.Windows.Input.KeyInterop.VirtualKeyFromKey(e.Key);
            e.Handled=KeyboardInput(k,System.Windows.Input.Keyboard.Modifiers,e.IsRepeat);
        };
        window.PreviewTextInput+=delegate(object sender,System.Windows.Input.TextCompositionEventArgs e){
            if(grid.Typing&&!details.Active&&!anyPanel&&!launch.Active){grid.Append(e.Text);e.Handled=true;}
        };
        surface.PreviewMouseWheel+=delegate(object sender,System.Windows.Input.MouseWheelEventArgs e){
            if(!grid.Active&&!details.Active&&!anyPanel&&!launch.Active){Input(e.Delta<0?Keys.Right:Keys.Left);e.Handled=true;}
        };
        window.PreviewMouseDown+=(s,e)=>{if(SkipIntro())e.Handled=true;};
        window.PreviewTouchDown+=(s,e)=>{if(SkipIntro())e.Handled=true;};
        window.Loaded+=delegate{if(test)return;LoadProfileState();StartIntro();Refresh();};
    }
    public void Dispose(){
        if(disposed)return;
        StopIntro();if(lease!=null)lease.Dispose();
        disposed=true;clock.Stop();message.Stop();++revision;
        EndContext();launch.Close();installs.Dispose();grid.Close();details.DisposeActivity();details.Close();music.Dispose();store.Close();sky.Dispose();ClassicRail.Favorite=null;
    }
    [STAThread] static int Main(string[] args){
        try{
            if(!NativeLibrary159.LocalFolder(AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\'))||
                Directory.Exists(Home)&&!NativeLibrary159.LocalFolder(Home))throw new IOException("Invalid preview directory");
            if(args.Length==1&&args[0]=="--import-library")return NativeStores160.ImportLibrary();
            if(args.Length==1&&args[0]=="--import-players")return ImportPlayers();
            if(args.Length==1&&args[0]=="--import-awards")return ClassicCommunity.Import();
            if(args.Length==1&&args[0]=="--import-art")return ClassicArchive.Import();
            if(args.Length>0&&(args[0]=="--preview"||args[0]=="--compare"))ClassicArchive.Load();
            if(args.Length==1&&args[0]=="--check-local-remote")return ClassicRemote.CheckLocalRemote();
            if(args.Length==1&&args[0]=="--lab-inventory")return Inventory();
            if(args.Length==1&&args[0]=="--lab-library")return LibraryRecovery(false);
            if(args.Length==1&&args[0]=="--lab-restart")return LibraryRecovery(true);
            if(args.Length==1&&(args[0]=="--lab-lists"||args[0]=="--lab-lists-restart")){
                Require(LabDesktop(),"list recovery only on private desktop");
                return NativeStores160.ListLab178(args[0]=="--lab-lists-restart");
            }
            if(args.Length==1&&args[0]=="--lab-hub")return HubLab();
            if(args.Length==1&&args[0]=="--lab-community")return CommunityLab();
            if(args.Length==1&&args[0]=="--compare-local-catalog")return NativeStores160.CompareLocalCatalog173();
            if(args.Length==1&&args[0]=="--check-local-catalog")return NativeStores160.CheckLocalCatalog172();
            if(args.Length==1&&args[0]=="--lab-controllers")return PhysicalLab();
#if LUMA_OWNED_LAB
            if(args.Length==1&&args[0]=="--lab-moon-options")return ClassicRemote.Options183();
            if(args.Length==1&&args[0]=="--lab-owned")return OwnedLab();
            if(args.Length==1&&args[0]=="--lab-coop")return OwnedLab(true,false);
            if(args.Length==1&&args[0]=="--lab-canary")return OwnedLab(true,true);
#endif
            if(args.Length==1&&args[0]=="--lab-profiles")return ProfileLab();
            if(args.Length==1&&args[0]=="--lab-remote")return RemoteProcessLab();
            if(args.Length==1&&args[0]=="--lab-session")return GameLab();
            if(args.Length==1&&args[0]=="--lab-game")return GameLabChild();
            if(args.Length==1&&args[0]=="--lab-public")return ServiceLab();
            if(args.Length==1&&args[0]=="--check-window")return CheckWindow();
            if(args.Length==1&&args[0]=="--check-integrated")return IntegratedCheck();
            if(args.Length==1&&args[0]=="--check-reader")return ClassicReader.Smoke();
            if(args.Length==1&&args[0]=="--check")return Check(null);
            if(args.Length==2&&args[0]=="--compare")return Check(args[1]);
            if(args.Length!=1||args[0]!="--preview"){
                Console.WriteLine("Luma Native · --check | --check-window | --check-integrated | --check-reader | --import-library | --import-art | --import-awards | --import-players | --compare imagen.png | --preview");return 2;
            }
            var app=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};
            using(var host=new ClassicHost(false)){
                // Read the existing bridge, without starting a second tray or pad driver.
                var source=new PreviewPads188();
                host.bridge=source.Read;
                return app.Run(host.MakeWindow());
            }
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
    Viewbox Canvas(){
        surface.Width=1920;surface.Height=1080;
        return new Viewbox{Child=surface,Stretch=Stretch.Uniform,HorizontalAlignment=HorizontalAlignment.Stretch,
            VerticalAlignment=VerticalAlignment.Stretch};
    }
}
