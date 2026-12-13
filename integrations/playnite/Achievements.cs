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
using System.Windows.Threading;
using Playnite.SDK.Models;

public sealed partial class LumaCollections
{
    // SuccessStory 3.7.1. Only the selected game's cache is read. No account files,
    // external image URLs, extension assemblies, credentials or Playnite databases.
    private const string AchievementPluginId = "cebe6d32-8c46-4459-b993-5a5189d60788";
    private static volatile string achievementFolder;
    private AchievementSelection currentAchievements;

    public sealed class AchievementRow
    {
        public string Name = "", Description = "", Icon = "", UnlockDate = "";
        public bool Unlocked, Hidden;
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
        return new AchievementRow {
            Hidden = hidden, Unlocked = unlocked,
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
        internal Guid Id;
        internal int Revision;
        internal FileSystemWatcher Watcher;
    }

    private void StartAchievements()
    {
        if (!running || api == null || api.Paths == null || string.IsNullOrWhiteSpace(api.Paths.ExtensionsDataPath)) return;
        achievementFolder = Path.Combine(api.Paths.ExtensionsDataPath, AchievementPluginId, "SuccessStory");
    }

    private void StopAchievements()
    {
        achievementFolder = null;
        SelectAchievements(null);
    }

    private void SelectAchievements(Game game)
    {
        var next = new AchievementSelection { Id = game == null ? Guid.Empty : game.Id };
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
                return IsCurrentAchievement(selection, revision) ? ReadAchievements(selection.Id) : null;
            }).ConfigureAwait(false);
            if (running && rows != null) PublishAchievements(selection, revision, rows);
        }
        catch (Exception) { /* A missing extension must not interrupt navigation. */ }
    }

    private void PublishAchievements(AchievementSelection selection, int revision, List<AchievementRow> rows)
    {
        var ui = dispatcher;
        if (ui == null || ui.HasShutdownStarted) return;
        int total = rows == null ? 0 : rows.Count;
        int unlocked = total == 0 ? 0 : rows.Count(x => x.Unlocked);
        var latest = unlocked == 0 ? null : rows.FirstOrDefault(x => x.SortDate != DateTime.MinValue);
        Action update = delegate {
            var app = Application.Current;
            if (app == null || !app.Dispatcher.CheckAccess() || selection != Volatile.Read(ref currentAchievements) ||
                (rows != null && (!running || !IsCurrentAchievement(selection, revision)))) return;
            var r = app.Resources;
            r["LumaAchievementSummary"] = total == 0 ? "" : unlocked + " / " + total + (total == 1 ? " logro" : " logros");
            r["LumaAchievementProgress"] = total == 0 ? 0d : 100d * unlocked / total;
            r["LumaAchievementRecent"] = latest == null ? "" : latest.Name;
            r["LumaAchievementAvailable"] = total > 0;
        };
        if (ui.CheckAccess()) update();
        else ui.BeginInvoke(DispatcherPriority.DataBind, update);
    }
}
