// Isolated x86 fixture. Does not load SuccessStory or use any Playnite profile.
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.Serialization;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Playnite.SDK.Models;

public sealed partial class LumaCollections
{
    private static void CheckAchievement(bool valid, string message)
    {
        if (!valid) throw new Exception(message);
    }

    internal sealed partial class GameCenter
    {
        internal static void TestAwardNavigation(LumaCollections owner)
        {
            // Build only the awards controls, without mounting the general center
            // or opening a Steam account. All artwork is offline in this fixture.
            var page = new GameCenter(owner, new Game("Test"));
            page.items = new StackPanel();
            page.feature = new StackPanel();
            page.headline = new TextBlock();
            page.count = new TextBlock();
            page.hint = new TextBlock();
            page.scroller = new ScrollViewer { Content = page.items };
            page.awards = new System.Collections.Generic.List<AchievementRow>();
            for(int i = 0; i < AwardsPerPage + 4; i++)
                page.awards.Add(new AchievementRow { Name = "Medalla " + i, Description = "Objetivo " + i });
            page.RenderAwards();
            page.ReadAward(page.awards[AwardsPerPage-1], AwardsPerPage-1);
            page.Invoke(1);
            CheckAchievement(page.readingAward == page.awards[AwardsPerPage], "next across pages");
            CheckAchievement(page.LeaveAwardDetail() && page.awardStart == AwardsPerPage &&
                page.awardRows[page.cursor] == page.awards[AwardsPerPage], "restore selected achievement");
            page.ReadAward(page.awards[AwardsPerPage], page.cursor);
            page.Invoke(2);
            CheckAchievement(page.readingAward == page.awards[AwardsPerPage-1], "previous across pages");
            page.Cycle();
            CheckAchievement(page.awardFilter == 1 && page.awardStart == 0 && page.readingAward == null, "filter from detail");
            page.awardUnknown = true;
            page.awardFilter = 0;
            page.RenderAwards();
            page.Cycle();
            CheckAchievement(page.awardFilter == 0 && page.AwardState(page.awards[0]) == "Sin sincronizar", "no false pending filter");
            var words = new string('a', 1150) + " 😀";
            CheckAchievement(AwardParagraphs(words).Count > 1, "long goals are readable");
            Console.WriteLine("PASS achievement detail, next/previous pages, return, filtering and unknown status");
        }
    }

    private static void WaitAchievement(Func<bool> done)
    {
        var timer = Stopwatch.StartNew();
        while (!done() && timer.ElapsedMilliseconds < 4000)
        {
            var frame = new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background,
                new Action(delegate { frame.Continue = false; }));
            Dispatcher.PushFrame(frame);
            Thread.Sleep(25);
        }
        CheckAchievement(done(), "timed out");
    }

    [STAThread]
    public static int Main(string[] args)
    {
        string basis = args.Length == 0 ? Path.GetTempPath() : args[0];
        string folder = Path.Combine(basis, "Luma-AchievementTest-" + Guid.NewGuid().ToString("N"));
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        string file = Path.Combine(folder, first + ".json");
        string sample = "{\"Id\":\"" + first + "\",\"Items\":[" +
            "{\"Name\":\"No revelar\",\"Description\":\"Spoiler\",\"IsHidden\":true,\"DateUnlocked\":null,\"UrlLocked\":\"https://example.invalid/secret\"}," +
            "{\"Name\":\"Antiguo\",\"DateUnlocked\":\"1982-03-10T12:34:00Z\"}," +
            "{\"Name\":\"Reciente\",\"Description\":\"secreto revelado\",\"IsHidden\":true,\"DateUnlocked\":\"2026-04-27T09:15:54.1234567-06:00\"}," +
            "{\"Name\":\"Pendiente\",\"DateUnlocked\":\"0001-01-01T00:00:00\",\"IsUnlock\":true}," +
            "{\"Name\":\"Anterior\",\"DateUnlocked\":\"2024-01-01T12:30:00Z\",\"UrlUnlocked\":\"https://example.invalid/icon\"}," +
            "{\"Name\":\"Sin fecha\",\"DateUnlocked\":\"invalid\"},null],\"ItemsStats\":[{\"Name\":\"ignored\"}]}";
        CheckAchievement(ReadAchievements(first).Count == 0, "not started");
        Directory.CreateDirectory(folder);
        achievementFolder = folder;
        try
        {
            CheckAchievement(ReadAchievements(first).Count == 0, "missing");
            File.WriteAllText(file, "{\"Items\":[", Encoding.UTF8);
            CheckAchievement(ReadAchievements(first).Count == 0, "truncated");
            File.WriteAllText(file, sample.Replace(first.ToString(), second.ToString()));
            CheckAchievement(ReadAchievements(first).Count == 0, "owner mismatch");
            File.WriteAllText(file, sample.Replace("\"Items\":", "\"IsIgnored\":true,\"Items\":"));
            CheckAchievement(ReadAchievements(first).Count == 0, "ignored game");
            File.WriteAllText(file, sample.Replace("\"Items\":", "\"IsDeleted\":true,\"Items\":"));
            CheckAchievement(ReadAchievements(first).Count == 0, "deleted game");
            File.WriteAllText(file, sample, new UTF8Encoding(true));
            CheckAchievement(ReadAchievements(second).Count == 0, "other game");
            CheckAchievement(ReadAchievements(Guid.Empty).Count == 0, "empty GUID");
            var rows = ReadAchievements(first);
            CheckAchievement(rows.Count == 6, "expected six rows");
            CheckAchievement(rows[0].Name == "Reciente" && rows[0].Unlocked && !rows[0].Hidden &&
                rows[0].UnlockDate.Contains("2026"), "latest unlocked");
            CheckAchievement(rows[1].Name == "Anterior" && rows[1].Icon == "", "no image url");
            CheckAchievement(rows[2].Unlocked && rows[2].UnlockDate == "", "sentinel");
            CheckAchievement(!rows[3].Unlocked && rows[3].Hidden && rows[3].Name == "Logro secreto" &&
                rows[3].Description == "" && rows[3].Icon == "", "no spoilers");
            CheckAchievement(!rows[4].Unlocked && !rows[5].Unlocked, "invalid unlock dates");
            const string providerIcon="https://image-ssl.xboxlive.com/global/t.123456ab/ach/0/f1";
            File.WriteAllText(file,sample.Replace("https://example.invalid/secret",providerIcon)
                .Replace("https://example.invalid/icon",providerIcon)
                .Replace("\"Pendiente\"","\"Pendiente\",\"Percent\":7.8,\"UrlLocked\":\"https://cdn1.epicgames.com/demo/achievements/locked.png\""));
            var branded=ReadAchievements(first);
            CheckAchievement(branded[1].Icon==providerIcon&&branded[3].Icon==""&&branded[3].Description=="","secret provider icon withheld");
            CheckAchievement(branded[4].Icon.EndsWith("/locked.png")&&branded[4].GlobalPercent==7.8,"provider lock and rarity");
            CheckAchievement(AwardArt.Canonical("https://images.gog.com/abcdef1234567890abcdef1234567890.jpg")!="","GOG provider");
            File.WriteAllText(file,sample);
            Console.WriteLine("JSON, owner, dates, ordering, malformed files and spoiler masking: OK");

            var app = new Application();
            var award = new TextBlock { Tag = new Game("Test") { Id = first } };
            var counts = TrophyCounts(new AchievementSelection((Game)award.Tag));
            CheckAchievement(counts.Caption == "3 / 6", "card progress");
            CheckAchievement(TrophyCounts(new AchievementSelection(new Game("Other") { Id = second })).Caption == "—", "unavailable");
            CheckAchievement(new TrophyStats { Total = 3 }.Caption == "0 / 3", "none unlocked");
            CheckAchievement(new TrophyStats { Total = 3, Unlocked = 3 }.Caption == "3 / 3", "complete");
            CheckAchievement(SetCard(award, first, counts.Caption) && award.Text == "3 / 6", "correct card");
            award.Tag = new Game("Other") { Id = second };
            award.Text = "—";
            CheckAchievement(!SetCard(award, first, "3 / 6") && award.Text == "—", "late result discarded after reuse");
            Console.WriteLine("Card counts, unavailable, zero, completed and recycled visual: OK");
            var test = (LumaCollections)FormatterServices.GetUninitializedObject(typeof(LumaCollections));
            test.running = true;
            test.dispatcher = Dispatcher.CurrentDispatcher;
            test.SelectAchievements(new Game("Test") { Id = first });
            test.SelectAchievements(new Game("Other") { Id = second });
            test.SelectAchievements(new Game("Test") { Id = first });
            WaitAchievement(() => object.Equals(app.Resources["LumaAchievementAvailable"], true));
            CheckAchievement((string)app.Resources["LumaAchievementSummary"] == "3 / 6 logros" &&
                (double)app.Resources["LumaAchievementProgress"] == 50d &&
                (string)app.Resources["LumaAchievementRecent"] == "Reciente", "resources");
            File.WriteAllText(file, sample.Replace("Reciente", "Cambio"));
            WaitAchievement(() => object.Equals(app.Resources["LumaAchievementRecent"], "Cambio"));
            CloseAchievementWatcher(test.currentAchievements);
            test.ResyncAchievements(new Game("Other") { Id = second });
            CheckAchievement(test.currentAchievements.Watcher == null, "do not rebind a different game");
            test.ResyncAchievements(new Game("Test") { Id = first });
            WaitAchievement(() => object.Equals(app.Resources["LumaAchievementRecent"], "Cambio"));
            CheckAchievement(test.currentAchievements.Watcher != null, "initial sync watcher");
            File.WriteAllText(file, sample);
            WaitAchievement(() => object.Equals(app.Resources["LumaAchievementRecent"], "Reciente"));
            test.SelectAchievements(null);
            CheckAchievement(!(bool)app.Resources["LumaAchievementAvailable"], "stale results");
            test.StopAchievements();
            CheckAchievement(ReadAchievements(first).Count == 0, "after stop");
            GameCenter.TestAwardNavigation(test);
            Console.WriteLine("Selection, refresh, resource publication and shutdown: OK");
            return 0;
        }
        finally
        {
            achievementFolder = null;
            if (File.Exists(file)) File.Delete(file);
            Directory.Delete(folder, false);
        }
    }
}
