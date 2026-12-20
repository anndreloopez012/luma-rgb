using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;
using Playnite.SDK.Models;

public sealed partial class LumaCollections
{
    // SuccessStory 3.7.1. Reading cards and the selected game is entirely local.
    // Validated public artwork only loads when the achievement page is opened.
    private const string AchievementPluginId = "cebe6d32-8c46-4459-b993-5a5189d60788";
    private static volatile string achievementFolder;
    private AchievementSelection currentAchievements;

    public sealed class AchievementRow
    {
        public string Name = "", Description = "", Icon = "", UnlockDate = "";
        public bool Unlocked, Hidden;
        internal double GlobalPercent;
        internal DateTime SortDate;
    }

    [DataContract]
    private sealed class AchievementFile
    {
        [DataMember] public string Id { get; set; }
        [DataMember] public bool IsIgnored { get; set; }
        [DataMember] public bool IsDeleted { get; set; }
        [DataMember] public List<AchievementData> Items { get; set; }
    }

    [DataContract]
    private sealed class AchievementData
    {
        [DataMember] public string Name { get; set; }
        [DataMember] public string Description { get; set; }
        [DataMember] public bool IsHidden { get; set; }
        [DataMember] public string DateUnlocked { get; set; }
        [DataMember] public string UrlLocked { get; set; }
        [DataMember] public string UrlUnlocked { get; set; }
        [DataMember] public double? Percent { get; set; }
        [DataMember] public bool NoRarety { get; set; }
    }

    private static string AchievementText(string value, int max)
    {
        if (string.IsNullOrWhiteSpace(value)) return "";
        value = value.Trim().Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ');
        if (value.Length <= max) return value;
        if (char.IsHighSurrogate(value[max - 1])) max--;
        return value.Substring(0, max) + "…";
    }

    private static AchievementRow MapAchievement(AchievementData data)
    {
        // SuccessStory never serializes IsUnlock. Year 1982 means unlocked with no known date.
        DateTimeOffset instant;
        bool unlocked = DateTimeOffset.TryParseExact(data.DateUnlocked, new[] {
            "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK", "yyyy-MM-dd'T'HH:mm:ssK", "yyyy-MM-dd"
        }, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out instant) && instant.Year > 1;
        bool hidden = data.IsHidden && !unlocked;
        bool dated = unlocked && instant.Year != 1982;
        string icon=hidden?"":AwardArt.Canonical(unlocked?data.UrlUnlocked:data.UrlLocked);
        if(!hidden&&!unlocked&&icon=="")icon=AwardArt.Canonical(data.UrlUnlocked);
        // SuccessStory's default of 100 also means "not reported".
        double percent=data.Percent.GetValueOrDefault();
        return new AchievementRow {
            Hidden = hidden, Unlocked = unlocked,
            Icon=icon, GlobalPercent=!hidden&&!data.NoRarety&&percent>0&&percent<100?percent:0,
            Name = hidden ? "Logro secreto" : string.IsNullOrWhiteSpace(data.Name)
                ? "Logro" : AchievementText(data.Name, 180),
            Description = hidden ? "" : AchievementText(data.Description, 1200),
            SortDate = dated ? instant.UtcDateTime : DateTime.MinValue,
            UnlockDate = dated ? instant.LocalDateTime.ToString("d MMM yyyy", CultureInfo.GetCultureInfo("es-ES")) : ""
        };
    }

    // Call from a worker. This method never creates folders or updates the file.
    public static List<AchievementRow> ReadAchievements(Guid playniteGameId)
    {
        var none = new List<AchievementRow>();
        string folder = achievementFolder;
        if (playniteGameId == Guid.Empty || string.IsNullOrEmpty(folder)) return none;
        try
        {
            if (!LocalArtFolder(folder)) return none;
            var file = new FileInfo(Path.Combine(folder, playniteGameId.ToString("D") + ".json"));
            if (!file.Exists || (file.Attributes & FileAttributes.ReparsePoint) != 0 ||
                file.Length < 2 || file.Length > 16L * 1024 * 1024) return none;
            using (var stream = file.Open(FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                // FileSystem.WriteStringToFileSafe can emit a UTF-8 byte-order mark.
                if (stream.ReadByte() != 0xef || stream.ReadByte() != 0xbb || stream.ReadByte() != 0xbf)
                    stream.Position = 0;
                var json = new DataContractJsonSerializer(typeof(AchievementFile),
                    new DataContractJsonSerializerSettings { MaxItemsInObjectGraph = 150000, IgnoreExtensionDataObject = true });
                var cache = json.ReadObject(stream) as AchievementFile;
                Guid owner;
                if (cache == null || !Guid.TryParse(cache.Id, out owner) || owner != playniteGameId ||
                    cache.IsIgnored || cache.IsDeleted || cache.Items == null) return none;
                return cache.Items.Where(x => x != null).Select(MapAchievement)
                    .OrderByDescending(x => x.Unlocked).ThenByDescending(x => x.SortDate).ToList();
            }
        }
        catch (Exception) { return none; } // Missing, partial, corrupted or incompatible cache.
    }

    private sealed class AchievementSelection
    {
        internal Guid Id, PluginId;
        internal string GameId;
        internal int Revision;
        internal FileSystemWatcher Watcher;
        internal AchievementSelection(Game game)
        {
            if (game == null) return;
            Id = game.Id;
            PluginId = game.PluginId;
            GameId = game.GameId;
        }
    }

    private sealed class TrophyStats
    {
        internal int Total, Unlocked;
        internal bool Unknown;
        internal string Recent = "";
        internal string Caption { get { return Total > 0 ? (Unknown?"—":Unlocked.ToString()) + " / " + Total : "—"; } }
    }

    // Steam may have a complete count but only a partial list of names.
    // Preserve the provider's totals rather than counting those partial rows.
    // Use a single snapshot for cards, details and the achievement list. Never
    // combine two accounts' unlocks. Prefer the active user's full Steam VDF;
    // only a complete, matching SuccessStory list may replace a partial list.
    private static SteamProgress AwardSnapshot(AchievementSelection key)
    {
        var local=IsSteamApp(key.PluginId,key.GameId)?ReadLocalSteam(key.PluginId,key.GameId):null;
        if(local!=null&&!local.Unknown&&local.Rows.Count==local.Total)return local;
        var rows = ReadAchievements(key.Id);
        int done=rows.Count(x=>x.Unlocked);
        if(local!=null&&(local.Unknown?rows.Count==0:rows.Count!=local.Total||done!=local.Unlocked))return local;
        if(key.PluginId==SteamLibraryId)
            foreach(var row in rows)row.Icon=AwardArt.Canonical(row.Icon,key.GameId);
        return new SteamProgress{Rows=rows,Total=rows.Count,Unlocked=done,FromSuccessStory=true};
    }

    private static TrophyStats TrophyCounts(AchievementSelection key)
    {
        var snapshot=AwardSnapshot(key);
        var stats = new TrophyStats { Total = snapshot.Total, Unlocked = snapshot.Unlocked, Unknown=snapshot.Unknown };
        var latest = snapshot.Rows.FirstOrDefault(x => x.Unlocked && x.SortDate != DateTime.MinValue);
        if (latest != null) stats.Recent = latest.Name;
        return stats;
    }

    private void StartAchievements()
    {
        if (!running || api == null || api.Paths == null || string.IsNullOrWhiteSpace(api.Paths.ExtensionsDataPath)) return;
        achievementFolder = Path.Combine(api.Paths.ExtensionsDataPath, AchievementPluginId, "SuccessStory");
        ScheduleCards();
    }

    private void StopAchievements()
    {
        achievementFolder = null;
        if (dispatcher != null && dispatcher.CheckAccess()) DisconnectCards();
        SelectAchievements(null);
    }

    private void SelectAchievements(Game game)
    {
        var next = new AchievementSelection(game);
        var old = Interlocked.Exchange(ref currentAchievements, next);
        if (old != null) CloseAchievementWatcher(old);
        PublishAchievements(next, 0, null);
        if (next.Id != Guid.Empty && achievementFolder != null && running) QueueAchievements(next, true);
    }

    // SuccessStory can create the cache directory on the first successful sync.
    // Reattach the selected game only, even if its detail panel is behind a dialog.
    private void ResyncAchievements(Game game)
    {
        var selection = Volatile.Read(ref currentAchievements);
        if (!running || game == null || selection == null || game.Id != selection.Id) return;
        if (Volatile.Read(ref selection.Watcher) == null) SelectAchievements(game);
        else QueueAchievements(selection, false);
    }

    private static void CloseAchievementWatcher(AchievementSelection selection)
    {
        var watcher = Interlocked.Exchange(ref selection.Watcher, null);
        if (watcher != null) watcher.Dispose();
    }

    private bool IsCurrentAchievement(AchievementSelection selection, int revision)
    {
        return selection == Volatile.Read(ref currentAchievements) &&
            revision == Volatile.Read(ref selection.Revision);
    }

    private void WatchAchievementFile(AchievementSelection selection)
    {
        string folder = achievementFolder;
        try
        {
            if (folder == null || !LocalArtFolder(folder)) return;
            var watcher = new FileSystemWatcher(folder, selection.Id.ToString("D") + ".json");
            watcher.NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size;
            watcher.Changed += delegate { QueueAchievements(selection, false); };
            watcher.Created += delegate { QueueAchievements(selection, false); };
            watcher.Deleted += delegate { QueueAchievements(selection, false); };
            watcher.Renamed += delegate { QueueAchievements(selection, false); };
            selection.Watcher = watcher;
            if (selection != Volatile.Read(ref currentAchievements)) CloseAchievementWatcher(selection);
            else watcher.EnableRaisingEvents = true;
        }
        catch (Exception) { CloseAchievementWatcher(selection); } // A static read still works.
    }

    private async void QueueAchievements(AchievementSelection selection, bool initial)
    {
        if (!running || selection != Volatile.Read(ref currentAchievements)) return;
        int revision = Interlocked.Increment(ref selection.Revision);
        try
        {
            await Task.Delay(initial ? 120 : 250).ConfigureAwait(false);
            if (!running || !IsCurrentAchievement(selection, revision)) return;
            var rows = await Task.Run(delegate {
                if (initial) WatchAchievementFile(selection);
                return IsCurrentAchievement(selection, revision) ? TrophyCounts(selection) : null;
            }).ConfigureAwait(false);
            if (running && rows != null) PublishAchievements(selection, revision, rows);
        }
        catch (Exception) { /* A missing extension must not interrupt navigation. */ }
    }

    private void PublishAchievements(AchievementSelection selection, int revision, TrophyStats stats)
    {
        var ui = dispatcher;
        if (ui == null || ui.HasShutdownStarted) return;
        int total = stats == null ? 0 : stats.Total;
        int unlocked = stats == null ? 0 : stats.Unlocked;
        Action update = delegate {
            var app = Application.Current;
            if (app == null || !app.Dispatcher.CheckAccess() || selection != Volatile.Read(ref currentAchievements) ||
                (stats != null && (!running || !IsCurrentAchievement(selection, revision)))) return;
            var r = app.Resources;
            r["LumaAchievementSummary"] = total == 0 ? "" : stats.Caption + (total == 1 ? " logro" : " logros");
            r["LumaAchievementProgress"] = total == 0 ? 0d : 100d * unlocked / total;
            r["LumaAchievementRecent"] = stats == null ? "" : stats.Recent;
            r["LumaAchievementAvailable"] = total > 0;
            if (artActive && running)
            {
                if (stats != null) {
                    SaveCard(selection.Id,stats.Caption);
                    var current=shelf70;
                    if(current!=null){
                        string id=selection.Id.ToString("D");
                        var game=current.games.FirstOrDefault(x=>x.id==id);
                        if(game!=null&&(game.total!=(stats.Total>0?stats.Total:-1)||game.unlocked!=(stats.Total>0&&!stats.Unknown?stats.Unlocked:-1))){
                            Invalidate70(selection.Id);Queue70();
                        }
                    }
                }
                ScheduleCards();
            }
        };
        if (ui.CheckAccess()) update();
        else ui.BeginInvoke(DispatcherPriority.DataBind, update);
    }

    // The list virtualizes and reuses the same visual for different games.
    // Bind the Playnite ID on the number itself, then validate again after I/O.
    private ListBox cards;
    private DispatcherTimer cardTimer;
    private int cardGeneration;
    private readonly Dictionary<Guid, Tuple<DateTime, string>> badgeCache =
        new Dictionary<Guid, Tuple<DateTime, string>>();

    private static bool SetCard(TextBlock label, Guid id, string caption)
    {
        var game = label.Tag as Game;
        if (id == Guid.Empty || game == null || game.Id != id) return false;
        if (label.Text != caption) label.Text = caption;
        return true;
    }
    private void SaveCard(Guid id, string caption)
    {
        if (id == Guid.Empty || badgeCache == null) return;
        if (badgeCache.Count >= 64 && !badgeCache.ContainsKey(id))
            badgeCache.Remove(badgeCache.OrderBy(x => x.Value.Item1).First().Key);
        badgeCache[id] = Tuple.Create(DateTime.UtcNow.AddSeconds(caption == "—" ? 10 : 45), caption);
    }
    private void DisconnectCards()
    {
        Interlocked.Increment(ref cardGeneration);
        if (cardTimer != null) cardTimer.Stop();
        if (cards != null)
        {
            Binding.RemoveTargetUpdatedHandler(cards, CardChanged);
            cards.RemoveHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler(CardScroll));
            cards.SizeChanged -= CardResized;
            cards.Unloaded -= CardsUnloaded;
            cards = null;
        }
    }
    private void CardsUnloaded(object sender, RoutedEventArgs e) { DisconnectCards(); }
    private void CardScroll(object sender, ScrollChangedEventArgs e) { ScheduleCards(); }
    private void CardResized(object sender, SizeChangedEventArgs e) { ScheduleCards(); }
    private void CardChanged(object sender, DataTransferEventArgs e)
    {
        var label = e.TargetObject as TextBlock;
        if (label == null || label.Name != "LumaCardAwards" || e.Property != FrameworkElement.TagProperty) return;
        label.Text = "—";
        ScheduleCards();
    }
    private void ScheduleCards()
    {
        if (!running || !artActive || !dispatcher.CheckAccess()) return;
        Interlocked.Increment(ref cardGeneration);
        if (cardTimer == null)
        {
            cardTimer = new DispatcherTimer(DispatcherPriority.Background, dispatcher);
            cardTimer.Interval = TimeSpan.FromMilliseconds(145);
            cardTimer.Tick += UpdateCards;
        }
        cardTimer.Stop();
        cardTimer.Start();
    }

    private static IEnumerable<ListBoxItem> RenderedCards(DependencyObject parent)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i) as Visual;
            if (child == null) continue;
            var tile = child as ListBoxItem;
            if (tile != null) yield return tile;
            else foreach (var next in RenderedCards(child)) yield return next;
        }
    }
    private async void UpdateCards(object sender, EventArgs args)
    {
        cardTimer.Stop();
        if (!running || !artActive) return;
        try
        {
            if (cards == null)
            {
                cards = FindElement(ConsoleRoot(), "PART_ListGameItems") as ListBox;
                if (cards == null) return;
                Binding.AddTargetUpdatedHandler(cards, CardChanged);
                cards.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler(CardScroll), true);
                cards.SizeChanged += CardResized;
                cards.Unloaded += CardsUnloaded;
            }
            var surface = gallery131 == null ? cards : gallery131.VisibleCards;
            var view = new Rect(surface.RenderSize);
            int batch = cardGeneration;
            var pending = new Dictionary<Guid, TextBlock>();
            var keys = new List<AchievementSelection>();
            foreach (var tile in RenderedCards(surface))
            {
                if (!tile.IsVisible || !view.IntersectsWith(tile.TransformToAncestor(surface).TransformBounds(new Rect(tile.RenderSize)))) continue;
                var label = FindElement(tile, "LumaCardAwards") as TextBlock;
                var game = label == null ? null : label.Tag as Game;
                if (game == null) continue;
                var id = game.Id;
                Tuple<DateTime, string> saved;
                if (badgeCache.TryGetValue(id, out saved) && saved.Item1 > DateTime.UtcNow)
                    SetCard(label, id, saved.Item2);
                else if (id != Guid.Empty && !pending.ContainsKey(id))
                {
                    pending[id] = label;
                    keys.Add(new AchievementSelection(game));
                }
                if (pending.Count >= 32) break;
            }
            if (pending.Count == 0) return;
            // Read sequentially after scrolling settles. Never queue a worker per title.
            var result = await Task.Run(delegate {
                var map = new Dictionary<Guid, string>();
                foreach (var key in keys)
                {
                    if (!running || Volatile.Read(ref cardGeneration) != batch) break;
                    map[key.Id] = TrophyCounts(key).Caption;
                }
                return map;
            });
            if (batch != cardGeneration || !running || !artActive || !dispatcher.CheckAccess()) return;
            foreach (var pair in result)
            {
                if (SetCard(pending[pair.Key], pair.Key, pair.Value)) SaveCard(pair.Key, pair.Value);
            }
        }
        catch (Exception) { /* Never block the carousel when a template is being reloaded. */ }
    }
}
