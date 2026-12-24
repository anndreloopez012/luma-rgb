using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using Microsoft.Win32;
using Playnite.SDK;
using Playnite.SDK.Events;
using Playnite.SDK.Models;

public sealed partial class LumaCollections
{
    private static readonly Guid SteamLibraryId = new Guid("cb91dfc9-b977-43bf-8e70-55f46e410fab");
    private volatile bool artActive;
    private int artGeneration;
    ImageSource plasma151;

    // One frozen texture shared by the library, cards, launch and detail views.
    private static BitmapImage ReadCosmos()
    {
        using(var stream=typeof(LumaCollections).Assembly.GetManifestResourceStream("Luma.Cosmos.png")){
            if(stream==null)return null;
            var bitmap=new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption=BitmapCacheOption.OnLoad;
            bitmap.StreamSource=stream;
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }
    }
    private async void LoadCosmos()
    {
        try{
            var ui=dispatcher;
            var bitmap=await Task.Run((Func<BitmapImage>)ReadCosmos).ConfigureAwait(false);
            if(bitmap==null || !artActive || ui==null || ui.HasShutdownStarted)return;
            await ui.InvokeAsync(delegate{
                if(!artActive || !running || Application.Current==null)return;
                skies120=new ImageSource[]{bitmap,null,null};
                ApplySky120();
                if(logger!=null)logger.Info("Luma · panorama orbital listo");
            },DispatcherPriority.Background);
            if(!artActive||ui.HasShutdownStarted)return;
            var plasma=await Task.Run((Func<BitmapSource>)Accretion151.Bake).ConfigureAwait(false);
            await ui.InvokeAsync(delegate{
                if(!artActive||!running||Application.Current==null)return;
                plasma151=plasma;
                Application.Current.Resources["LumaPlasma151"]=plasma;
            },DispatcherPriority.Background);
        }catch(Exception ex){if(logger!=null)logger.Warn("Luma · fondo vectorial "+ex.GetType().Name);}
    }

    private void StartArt()
    {
        if (!running || dispatcher == null || api.ApplicationInfo.Mode != ApplicationMode.Fullscreen) return;
        artActive = true;
        skyBits120=Orbit120.Read();
        ReadSky155();
        skyBits120=(skyBits120&~3)|(chosen155>=Legacy155?chosen155-Legacy155:0);
        UpdateLamp120();
        LoadCosmos();
        StartMusic();
        StartAchievements();
        var games = api.MainView.SelectedGames;
        SelectArt(games == null ? null : games.FirstOrDefault());
    }

    private void StopArt()
    {
        if (!artActive) return;
        EndLaunch();
        StopMusic();
        artActive = false;
        StopSky155();
        UpdateLamp120();
        skies120=null;orbitLight120=null;plasma151=null;
        if(Application.Current!=null && Application.Current.Dispatcher.CheckAccess()){
            Application.Current.Resources.Remove("LumaCosmos");
            Application.Current.Resources.Remove("LumaScene120");
            Application.Current.Resources.Remove("LumaPlasma151");
        }
        StopAchievements();
        PublishArt(Interlocked.Increment(ref artGeneration), null);
    }

    public override void OnGameSelected(OnGameSelectedEventArgs args)
    {
        if (!artActive || !running) return;
        SelectArt(args != null && args.NewValue != null && args.NewValue.Count == 1
            ? args.NewValue[0] : null);
    }

    private void SelectArt(Game game)
    {
        artSelection=game==null?Guid.Empty:game.Id;
        SelectMusic(game);
        SelectAchievements(game);
        int generation = Interlocked.Increment(ref artGeneration);
        // Clear immediately, including when navigating to a different store or an empty tab.
        PublishArt(generation, null);
        if (game == null || !IsSteamApp(game.PluginId, game.GameId)) return;
        LoadSelection(game.GameId, generation);
    }

    private bool CurrentArt(int generation)
    {
        return artActive && running && generation == Volatile.Read(ref artGeneration);
    }

    private async void LoadSelection(string appId, int generation)
    {
        try
        {
            await Task.Delay(105).ConfigureAwait(false);
            if (!CurrentArt(generation)) return;
            // Explicitly offload even if a delayed continuation ever executes synchronously.
            var art = await Task.Run(delegate {
                if (!CurrentArt(generation)) return null;
                return ReadSteamArt(SteamCachePath(), appId, () => CurrentArt(generation));
            }).ConfigureAwait(false);
            if (art != null && CurrentArt(generation)) PublishArt(generation, art);
        }
        catch (Exception) { /* Missing, disappearing or unreadable cache: keep the native background. */ }
    }

    private void PublishArt(int generation, SteamImages art)
    {
        Dispatcher ui = dispatcher;
        if (ui == null || ui.HasShutdownStarted) return;
        Action publish = delegate {
            var app = Application.Current;
            if (app == null || !app.Dispatcher.CheckAccess() || generation != Volatile.Read(ref artGeneration)) return;
            if (art != null && !CurrentArt(generation)) return;
            var resources = app.Resources;
            if (art != null && art.Hero != null) resources["LumaHero"] = art.Hero;
            else resources.Remove("LumaHero");
            if (art != null && art.Logo != null) {
                resources["LumaLogoShadow"] = art.Shadow;
                resources["LumaLogo"] = art.Logo;
            } else {
                resources.Remove("LumaLogo");
                resources.Remove("LumaLogoShadow");
            }
            if(launchGame!=Guid.Empty)CopyLaunchArt();
        };
        if (ui.CheckAccess()) publish();
        else ui.BeginInvoke(DispatcherPriority.DataBind, publish);
    }

    private static bool IsSteamApp(Guid plugin, string id)
    {
        uint app;
        return plugin == SteamLibraryId && !string.IsNullOrEmpty(id) && id.Length <= 10 &&
            id[0] != '0' && uint.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out app) &&
            app > 0 && app < uint.MaxValue && id == app.ToString(CultureInfo.InvariantCulture);
    }

    private static string SteamCachePath()
    {
        string path = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;
        if (string.IsNullOrEmpty(path)) return null;
        return Path.Combine(path, "appcache", "librarycache");
    }

    private static bool LocalArtFolder(string path)
    {
        if (string.IsNullOrEmpty(path) || path.Length < 3 || path[1] != ':' ||
            (path[2] != '\\' && path[2] != '/') || path.IndexOf(':', 2) >= 0) return false;
        var drive = new DriveInfo(path.Substring(0, 1));
        if (drive.DriveType != DriveType.Fixed && drive.DriveType != DriveType.Removable) return false;
        // Check from the drive down, before traversing potential junctions to network paths.
        var directory = new DirectoryInfo(path);
        return (directory.Parent == null || LocalArtFolder(directory.Parent.FullName)) &&
            directory.Exists && (directory.Attributes & FileAttributes.ReparsePoint) == 0;
    }

    private sealed class SteamImages
    {
        internal BitmapImage Hero, Logo;
        internal DropShadowEffect Shadow;
    }

    private static SteamImages ReadSteamArt(string cache, string appId, Func<bool> current)
    {
        if (!IsSteamApp(SteamLibraryId, appId) || string.IsNullOrEmpty(cache)) return null;
        var directory = new DirectoryInfo(Path.Combine(cache, appId));
        if (!LocalArtFolder(directory.FullName) || !current()) return null;
        var result = new SteamImages();
        // Both cache layouts are used: <appid>/<file> and <appid>/<40-hex>/<file>.
        // Steam may store the two images under different hashes.
        var hashes = directory.EnumerateDirectories()
            .Where(d => d.Name.Length == 40 && d.Name.All(Uri.IsHexDigit) &&
                (d.Attributes & FileAttributes.ReparsePoint) == 0)
            .OrderByDescending(d => d.LastWriteTimeUtc);
        foreach (var d in new[] { directory }.Concat(hashes))
        {
            if (!current()) return null;
            if (result.Hero == null) result.Hero = ReadSteamImage(d, "library_hero.jpg", 1920);
            if (!current()) return null;
            if (result.Logo == null) result.Logo = ReadSteamImage(d, "logo.png", 900);
            if (result.Hero != null && result.Logo != null) break;
        }
        if (result.Logo != null) result.Shadow = LogoContrast(result.Logo);
        return result.Hero == null && result.Logo == null ? null : result;
    }

    // Estimate the luminosity of the printed part, ignoring transparent padding.
    // Read scan lines on the decoding worker. The original artwork stays untouched.
    internal static DropShadowEffect LogoContrast(BitmapSource image)
    {
        var source = new FormatConvertedBitmap(image, PixelFormats.Bgra32, null, 0);
        var line = new byte[source.PixelWidth * 4];
        long sum = 0, pixels = 0;
        for (int y=0; y<source.PixelHeight; y+=Math.Max(1, source.PixelHeight/56)) {
            source.CopyPixels(new Int32Rect(0,y,source.PixelWidth,1),line,line.Length,0);
            for(int x=0; x<line.Length; x+=12) {
                if (line[x+3] < 160) continue;
                sum += (line[x+2]*54 + line[x+1]*183 + line[x]*19) >> 8;
                pixels++;
            }
        }
        bool dark = pixels>0 && sum < 113*pixels;
        var shadow = new DropShadowEffect {
            ShadowDepth = dark ? 0 : 2, BlurRadius = dark ? 9 : 13,
            Color = dark ? Color.FromRgb(236,250,255) : Color.FromRgb(0,7,18),
            Opacity = dark ? .94 : .85, RenderingBias = RenderingBias.Performance
        };
        shadow.Freeze();
        return shadow;
    }

    private static BitmapImage ReadSteamImage(DirectoryInfo folder, string name, int maximumWidth)
    {
        try
        {
            var file = new FileInfo(Path.Combine(folder.FullName, name));
            if (!file.Exists || (file.Attributes & FileAttributes.ReparsePoint) != 0 ||
                file.Length == 0 || file.Length > 16 * 1024 * 1024) return null;
            using (var stream = file.Open(FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                var frame = BitmapFrame.Create(stream, BitmapCreateOptions.DelayCreation |
                    BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None);
                int width = frame.PixelWidth, height = frame.PixelHeight;
                if (width < 1 || height < 1 || width > 8192 || height > 4096 ||
                    (long)width * height > 18000000L) return null;
                stream.Position = 0;
                var image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                if (width > maximumWidth) image.DecodePixelWidth = maximumWidth;
                image.StreamSource = stream;
                image.EndInit();
                image.Freeze();
                return image;
            }
        }
        catch (Exception) { return null; }
    }
}
