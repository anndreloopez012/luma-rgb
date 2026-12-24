using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Threading;
using System.Text;
using System.IO;
using System.Security.Cryptography;
using Playnite.SDK;
using Playnite.SDK.Models;
using Playnite.SDK.Events;
using Playnite.SDK.Plugins;

public sealed partial class LumaCollections : GenericPlugin
{
    public override Guid Id { get { return new Guid("cdb8dca7-f890-4950-bcaf-89f29bf52d39"); } }
    private readonly IPlayniteAPI api;
    private Dispatcher dispatcher;
    private DispatcherTimer timer;
    private readonly ILogger logger = LogManager.GetLogger("LumaCollections");
    private volatile bool running;
    public LumaCollections(IPlayniteAPI api) : base(api) {
        this.api=api;
        Properties = new GenericPluginProperties();
    }

    public override void OnApplicationStarted(OnApplicationStartedEventArgs args) {
        dispatcher=api.MainView.UIDispatcher;
        if (dispatcher==null) return;
        running=true;
        dispatcher.BeginInvoke(new Action(delegate {
            if(!running)return;
            timer=new DispatcherTimer(DispatcherPriority.Background,dispatcher);
            timer.Interval=TimeSpan.FromSeconds(1.7);
            timer.Tick+=delegate { timer.Stop(); Sync(); };
            api.Database.Games.ItemCollectionChanged+=Changes;
            api.Database.Platforms.ItemCollectionChanged+=Changes;
            Sync();
            try{StartLibrary70();}catch(Exception ex){logger.Warn("Luma · inicio de biblioteca "+ex.GetType().Name);}
            try{StartModules110();}catch(Exception ex){logger.Warn("Luma · módulos "+ex.GetType().Name);}
            StartLook62();
            StartArt();
            CheckSocialSettingsRequest();
            StartCenter();
            StartPanels154();
            StartTrailers120();
            StartPresence();
        }),DispatcherPriority.ApplicationIdle);
    }
    private void Changes(object sender,EventArgs e){ Schedule(); Queue70(); }
    private void Schedule() {
        if (!running||dispatcher.HasShutdownStarted) return;
        dispatcher.BeginInvoke(new Action(delegate {
            if(timer==null||!running)return;
            timer.Stop();
            timer.Start();
        }), DispatcherPriority.Background);
    }
    public override void OnLibraryUpdated(OnLibraryUpdatedEventArgs args){ Schedule(); Queue70(); }
    public override void OnApplicationStopped(OnApplicationStoppedEventArgs args) {
        session115.Dispose();
        running=false;
        StopPanels154();
        try{Stop145();}catch(Exception ex){logger.Warn("Luma · fin de sesión "+ex.GetType().Name);}
        if(scan110!=null)scan110.Stop();
        try{StopLibrary70();}catch{}
        StopInstallPointer();
        if(lookTimer62!=null)lookTimer62.Stop();
        StopManba();
        StopPresence();
        StopTrailers120();
        StopArt();
        api.Database.Games.ItemCollectionChanged-=Changes;
        api.Database.Platforms.ItemCollectionChanged-=Changes;
    }

    static Guid Key(string text) {
        using(var sha=SHA256.Create()) {
            var bytes=sha.ComputeHash(Encoding.UTF8.GetBytes("LumaCollections.60."+text));
            return new Guid(bytes.Take(16).ToArray());
        }
    }
    static FilterPreset Preset(string key,string name,FilterPresetSettings settings, bool recent=false) {
        return new FilterPreset { Id=Key(key),Name=name, ShowInFullscreeQuickSelection=true,
            Settings=settings, SortingOrder=recent?SortOrder.LastActivity:SortOrder.Name,
            SortingOrderDirection=recent?SortOrderDirection.Descending:SortOrderDirection.Ascending };
    }
    // Membership is evaluated by Playnite for every game, including future imports.
    public static List<FilterPreset> Plan(IEnumerable<Game> games,IEnumerable<Platform> platforms,
        IDictionary<Guid,string> stores,IEnumerable<FilterPreset> current) {
        var existing=current.ToList();
        var ids=new HashSet<Guid>(existing.Select(x=>x.Id));
        var names=new HashSet<string>(existing.Select(x=>x.Name),StringComparer.OrdinalIgnoreCase);
        var result=new List<FilterPreset>();
        Action<FilterPreset> add=delegate(FilterPreset f) {
            if(!ids.Add(f.Id))return;
            if(!names.Add(f.Name)) {
               f.Name+=(f.Settings.Platform==null?" · Tienda":" · Plataforma");
               if(!names.Add(f.Name))return;
            }
            result.Add(f);
        };
        // A clean install and a migration must result in one local A–Z preset.
        // Recent activity is independent of availability: never-played games
        // cannot displace a recent game just because they were installed.
        if(!existing.Any(IsReady155)){
            var ready=Preset("ready","Instalados",new FilterPresetSettings{IsInstalled=true});
            if(names.Contains(ready.Name))ready.Name="Instalados · Luma";
            add(ready);
        }
        if(!existing.Any(IsRecent))
            add(Preset("recent","Recientes",RecentSettings155(),true));
        var libs=new HashSet<Guid>();
        var used=new HashSet<Guid>();
        foreach(var g in games){
            if(g.Hidden)continue;
            if(g.PluginId!=Guid.Empty)libs.Add(g.PluginId);
            if(g.PlatformIds!=null)used.UnionWith(g.PlatformIds);
        }
        foreach(var store in stores.Where(p=>libs.Contains(p.Key)).OrderBy(p=>p.Value))
            add(Preset("lib."+store.Key,store.Value,new FilterPresetSettings{Library=new IdItemFilterItemProperties(store.Key)}));
        foreach(var p in platforms.Where(p=>used.Contains(p.Id)).OrderBy(p=>p.Name)) {
            var name=p.Name;
            if (string.IsNullOrWhiteSpace(name))continue;
            if(name=="PC (Windows)"||name=="Windows"||name=="PC (Microsoft Windows)")name="PC";
            var tab=Preset("sys."+p.Id,name,new FilterPresetSettings{Platform=new IdItemFilterItemProperties(p.Id)});
            if(IsXbox(p))tab.ShowInFullscreeQuickSelection=false;
            add(tab);
        }
        return result;
    }


    private static readonly Guid XboxPlugin = new Guid("7e4fbb5e-2ae3-48d4-8ba0-6b30e7a4e287");
    private static readonly string[] StoreKeys = {
        "cb91dfc9-b977-43bf-8e70-55f46e410fab", "00000002-dbd1-46c6-b5d0-b1ba559d10e4",
        "aebe8b7c-6dc3-4a66-af31-e7375c6b5e9e", XboxPlugin.ToString()
    };
    private static bool IsXbox(Platform p) {
        return (p.Name??"").IndexOf("xbox",StringComparison.OrdinalIgnoreCase)>=0
            || (p.SpecificationId??"").IndexOf("xbox",StringComparison.OrdinalIgnoreCase)>=0;
    }
    private static bool Named(FilterPreset item,params string[] names) {
        return names.Contains(item.Name,StringComparer.OrdinalIgnoreCase);
    }
    private static bool IsRecent(FilterPreset item) {
        return Named(item,"Recently Played","Recientes","Jugados recientemente")||item.Id==Key("recent");
    }
    static FilterPresetSettings RecentSettings155(){
        return new FilterPresetSettings{LastActivity=new EnumFilterItemProperties(new List<int>{
            (int)PastTimeSegment.Today,(int)PastTimeSegment.Yesterday,(int)PastTimeSegment.PastWeek,(int)PastTimeSegment.PastMonth
        })};
    }
    static bool IsReady155(FilterPreset item){
        if(item.Id==Key("ready"))return true;
        if(!Named(item,"Installed","Instalados")||item.Settings==null||item.GroupingOrder!=null&&item.GroupingOrder!=GroupableField.None||
            item.SortingOrder!=SortOrder.Name||item.SortingOrderDirection!=SortOrderDirection.Ascending)return false;
        return SamePreset155(item.Settings,new FilterPresetSettings{IsInstalled=true});
    }
    static bool SamePreset155(FilterPresetSettings settings,FilterPresetSettings sample){
        return settings!=null&&typeof(FilterPresetSettings).GetProperties().All(p=>
            Object.Equals(p.GetValue(settings,null),p.GetValue(sample,null)));
    }
    private static bool CatalogOnly(FilterPreset item) {
        // The two stock Playnite presets have per-library IDs. Do not hide a
        // custom filter just because its user chose the same display name.
        bool all=Named(item,"All","Todos")&&item.SortingOrder==SortOrder.Name&&
            item.SortingOrderDirection==SortOrderDirection.Ascending;
        bool most=Named(item,"Most Played","Más jugados")&&item.SortingOrder==SortOrder.Playtime&&
            item.SortingOrderDirection==SortOrderDirection.Descending;
        if(!(all||most)||item.GroupingOrder!=GroupableField.None||item.Settings==null)return false;
        var empty=new FilterPresetSettings();
        return typeof(FilterPresetSettings).GetProperties().All(p=>
            Object.Equals(p.GetValue(item.Settings,null),p.GetValue(empty,null)));
    }
    private static int Bucket(FilterPreset item) {
        if(IsRecent(item))return 1;
        if(IsReady155(item))return 0;
        if(Named(item,"Favorites","Favourites","Favoritos"))return 2;
        for(var i=0;i<StoreKeys.Length;i++)if(item.Id==Key("lib."+StoreKeys[i]))return 3+i;
        if(item.Settings!=null&&item.Settings.Library!=null&&item.Settings.Library.Ids!=null&&
            item.Settings.Library.Ids.Any(id=>item.Id==Key("lib."+id)))return 7;
        if(item.Settings!=null&&item.Settings.Platform!=null&&item.Settings.Platform.Ids!=null&&
            item.Settings.Platform.Ids.Any(id=>item.Id==Key("sys."+id)))return Named(item,Module110.Remote)?8:Named(item,"PC")?9:10;
        if(Named(item,"All","Todos"))return 12;
        if(Named(item,"Most Played","Más jugados"))return 13;
        return 11;
    }
    // Use Playnite's collection order, shared by the quick selector and LB/RB navigation.
    // Keep the full catalog and all of its filter definitions intact.
    public static List<Guid> Arrange(List<FilterPreset> previous,IEnumerable<Platform> platforms,List<FilterPreset> changed) {
        var xbox=new HashSet<Guid>(platforms.Where(IsXbox).Select(p=>Key("sys."+p.Id)));
        var store=Key("lib."+XboxPlugin);
        var local=previous.FirstOrDefault(x=>x.Id==Key("ready"))??previous.FirstOrDefault(IsReady155);
        foreach(var item in previous) {
            if(item==local){
                bool owned=item.Id==Key("ready");
                bool repair=owned&&(!SamePreset155(item.Settings,new FilterPresetSettings{IsInstalled=true})||
                    item.SortingOrder!=SortOrder.Name||item.SortingOrderDirection!=SortOrderDirection.Ascending);
                if(repair){
                    item.Settings=new FilterPresetSettings{IsInstalled=true};
                    item.SortingOrder=SortOrder.Name;item.SortingOrderDirection=SortOrderDirection.Ascending;
                }
                if(repair||!item.ShowInFullscreeQuickSelection){
                    item.ShowInFullscreeQuickSelection=true;
                    changed.Add(item);
                }
            }else if(IsReady155(item)&&item.ShowInFullscreeQuickSelection){
                item.ShowInFullscreeQuickSelection=false;changed.Add(item);
            }
            if(IsRecent(item)&&item.SortingOrder==SortOrder.LastActivity&&
                item.SortingOrderDirection==SortOrderDirection.Descending&&
                SamePreset155(item.Settings,new FilterPresetSettings{IsInstalled=true})){
                item.Settings=RecentSettings155();changed.Add(item);
            }
            if(item.Id==store&&Named(item,"Xbox","Xbox · Tienda")&&!previous.Any(p=>p.Id!=store&&Named(p,"Xbox Game Pass"))){
                item.Name="Xbox Game Pass";
                changed.Add(item);
            }
            if(item.ShowInFullscreeQuickSelection&&(xbox.Contains(item.Id)||CatalogOnly(item))){
                item.ShowInFullscreeQuickSelection=false;
                changed.Add(item);
            }
        }
        return previous.OrderBy(Bucket).Select(p=>p.Id).ToList();
    }
    private bool firstRail=true;
    public static Guid RailReplacement(Guid active,List<FilterPreset> previous,List<FilterPreset> tabs,
        List<FilterPreset> edits,bool startup) {
        if(tabs.Count==0||tabs.Any(x=>x.Id==active))return Guid.Empty;
        var from=previous.FirstOrDefault(x=>x.Id==active);
        if(from==null)return Guid.Empty;
        bool changed=edits.Any(x=>x.Id==active&&!x.ShowInFullscreeQuickSelection);
        if(CatalogOnly(from)){
            // Also handle a migration performed in desktop mode. Later library
            // refreshes must respect choices from the full preset catalog.
            if(!startup&&!changed)return Guid.Empty;
            return (tabs.FirstOrDefault(IsRecent)??tabs[0]).Id;
        }
        if(!changed)return Guid.Empty;
        return (tabs.FirstOrDefault(x=>x.Id==Key("lib."+XboxPlugin))??tabs[0]).Id;
    }
    private void OrderTabs() {
        var db=api.Database;
        var target=db.FilterPresets;
        // SortingOrder is a public setting on Playnite 10's concrete FilterPresetsCollection,
        // outside the cross-version SDK interface. Avoid database file access or private members.
        var get=target.GetType().GetMethod("GetSettings",Type.EmptyTypes);
        if(get==null){logger.Info("Luma Deck | native order unavailable");return;}
        var settings=get.Invoke(target,null);
        var list=settings.GetType().GetProperty("SortingOrder");
        var set=target.GetType().GetMethod("SetSettings",new Type[]{settings.GetType()});
        if(set==null||list==null||!list.CanWrite||list.PropertyType!=typeof(List<Guid>))return;
        var previous=api.MainView.GetSortedFilterPresets();
        var active=api.MainView.GetActiveFilterPreset();
        var edits=new List<FilterPreset>();
        var order=Arrange(previous,db.Platforms,edits);
        var saved=list.GetValue(settings,null) as List<Guid>;
        if(edits.Count>0)target.Update(edits);
        if(saved==null||!saved.SequenceEqual(order)||edits.Count>0){
            list.SetValue(settings,order,null);
            set.Invoke(target,new object[]{settings});
        }
        if(api.ApplicationInfo.Mode!=ApplicationMode.Fullscreen)return;
        var tabs=api.MainView.GetSortedFilterFullscreenPresets();
        var next=RailReplacement(active,previous,tabs,edits,firstRail);
        if(next!=Guid.Empty)api.MainView.ApplyFilterPreset(next);
        firstRail=false;
        logger.Info("Luma Deck | native order="+String.Join(",",tabs.Select(Bucket))+
            " | updated="+edits.Count+" | pass="+tabs.Count(t=>Named(t,"Xbox Game Pass")));
    }

    private void Sync(){
        if(!running||!api.Database.IsOpen)return;
        try{
            var stores=new Dictionary<Guid,string> {
                {new Guid("00000002-dbd1-46c6-b5d0-b1ba559d10e4"),"Epic"},
                {new Guid("aebe8b7c-6dc3-4a66-af31-e7375c6b5e9e"),"GOG"},
                {new Guid("cb91dfc9-b977-43bf-8e70-55f46e410fab"),"Steam"},
                {new Guid("7e4fbb5e-2ae3-48d4-8ba0-6b30e7a4e287"),"Xbox Game Pass"}
            };
            foreach(var p in api.Addons.Plugins.OfType<LibraryPlugin>()) if(!stores.ContainsKey(p.Id)&&!string.IsNullOrWhiteSpace(p.Name))stores[p.Id]=p.Name;
            var db=api.Database;
            var changes=Plan(db.Games,db.Platforms,stores,db.FilterPresets);
            if(changes.Count>0)db.FilterPresets.Add(changes);
            UpdateModuleTabs110();
            OrderTabs();
            var marker=Path.Combine(GetPluginUserDataPath(),"started");
            if(api.ApplicationInfo.Mode==ApplicationMode.Fullscreen&&!File.Exists(marker)){
                if(api.MainView.GetActiveFilterPreset()==Guid.Empty&&db.Games.Any(g=>g.IsInstalled&&!g.Hidden)) {
                    var installed=db.FilterPresets.FirstOrDefault(x=>IsReady155(x)&&x.ShowInFullscreeQuickSelection);
                    if(installed!=null)api.MainView.ApplyFilterPreset(installed.Id);
                }
                File.WriteAllText(marker,"1");
            }
            var ours=db.FilterPresets.Where(x=>x.ShowInFullscreeQuickSelection).Select(x=>x.Name).ToList();
            logger.Info("Luma Deck 1.26.1 | added="+changes.Count+" | tabs="+ours.Count+" | stores="+String.Join(",",stores.Values.Where(k=>ours.Contains(k)))+" | installed="+db.FilterPresets.Any(p=>p.ShowInFullscreeQuickSelection&&IsReady155(p)));
        }catch(Exception ex){logger.Error(ex,"Luma Deck collection sync failed");}
    }
}
