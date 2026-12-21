// Compile this file only into the isolated test executable, never into the plugin.
using System;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Playnite.SDK.Models;

public sealed partial class LumaCollections
{
    private static void AssertArt(bool pass, string message)
    {
        if (!pass) throw new Exception(message);
    }

    [STAThread]
    public static int Main()
    {
        var panorama=Task.Run((Func<BitmapImage>)ReadCosmos).Result;
        AssertArt(panorama!=null && panorama.IsFrozen && panorama.PixelWidth==2041 && panorama.PixelHeight==770,"offline orbital backdrop");
        AssertArt(IsSteamApp(SteamLibraryId, "1"), "valid id");
        AssertArt(!IsSteamApp(Guid.Empty, "1"), "foreign provider");
        foreach (var id in new[] { null, "", "0", "001", " 1", "+1", "-1", "1/2", "1\\2",
            "1:2", "..", "4294967295", "4294967296", "1\0", "1\n", "１２" })
            AssertArt(!IsSteamApp(SteamLibraryId, id), "bad id");
        AssertArt(!LocalArtFolder(@"relative\path") && !LocalArtFolder(@"C:bad"), "relative paths");
        AssertArt(!LocalArtFolder(@"\\server\share"), "network path");
        Console.WriteLine("Validation: OK");

        var source = BitmapSource.Create(4,1,96,96,PixelFormats.Bgra32,null,
            new byte[]{5,5,5,255,0,0,0,0,0,0,0,0,0,0,0,255},16);
        var light = BitmapSource.Create(4,1,96,96,PixelFormats.Bgra32,null,
            Enumerable.Repeat((byte)255,16).ToArray(),16);
        AssertArt(LogoContrast(source).Color.R>200 && LogoContrast(light).Color.R<20,"adaptive contrast");
        var simple = new DirectoryInfo(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"cache","1234"));
        var nested = new DirectoryInfo(Path.Combine(simple.Parent.FullName,"5678"));
        var cache = simple.Parent.FullName;
        var hash = Directory.CreateDirectory(Path.Combine(nested.FullName,new String('a',40)));
        simple.Create();
        foreach (var dir in new[]{simple,hash}){
            foreach (var name in new[]{"logo.png","library_hero.jpg"}){
                BitmapEncoder encoder = name.EndsWith(".png")?(BitmapEncoder)new PngBitmapEncoder():new JpegBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(source));
                using(var file=File.Create(Path.Combine(dir.FullName,name)))encoder.Save(file);
            }
        }
        AssertArt(ReadSteamArt(cache, simple.Name, () => false) == null, "cancelled read");
        AssertArt(ReadSteamArt(cache, "../x", () => true) == null, "traversal");
        AssertArt(ReadSteamArt(null, simple.Name, () => true) == null, "no cache");
        SteamImages sample = null;
        foreach (var dir in new[] { simple, nested })
        {
            sample = Task.Run(() => ReadSteamArt(cache, dir.Name, () => true)).Result;
            AssertArt(sample != null && sample.Hero != null && sample.Logo != null, "missing pair");
            AssertArt(sample.Hero.IsFrozen && sample.Logo.IsFrozen && sample.Shadow.IsFrozen, "unfrozen images");
            AssertArt(sample.Hero.PixelWidth <= 1920 && sample.Logo.PixelWidth <= 900, "decode bounds");
            sample.Hero.CopyPixels(new Int32Rect(0, 0, 1, 1), new byte[16], 16, 0);
            sample.Logo.CopyPixels(new Int32Rect(0, 0, 1, 1), new byte[16], 16, 0);
            Console.WriteLine("Frozen pair: {0}x{1}, {2}x{3}", sample.Hero.PixelWidth,
                sample.Hero.PixelHeight, sample.Logo.PixelWidth, sample.Logo.PixelHeight);
        }
        // Local WPF resource dictionary only. No Playnite instance, API, files, windows or message loop.
        var app = new Application();
        var plugin = (LumaCollections)FormatterServices.GetUninitializedObject(typeof(LumaCollections));
        plugin.dispatcher = Dispatcher.CurrentDispatcher;
        plugin.artActive = plugin.running = true;
        plugin.artGeneration = 2;
        plugin.PublishArt(1, sample);
        AssertArt(!app.Resources.Contains("LumaHero"), "stale image");
        plugin.PublishArt(2, sample);
        AssertArt(app.Resources["LumaHero"] == sample.Hero && app.Resources["LumaLogo"] == sample.Logo, "publish");
        plugin.artSelection=Guid.NewGuid();
        plugin.launchGame=Guid.NewGuid();
        plugin.CopyLaunchArt();
        AssertArt(!app.Resources.Contains("LumaLaunchHero"),"do not reuse a different game's background");
        plugin.launchGame=plugin.artSelection;
        plugin.CopyLaunchArt();
        AssertArt(app.Resources["LumaLaunchHero"]==sample.Hero&&app.Resources["LumaLaunchLogo"]==sample.Logo,"launch scene");
        plugin.EndLaunch();
        AssertArt(!app.Resources.Contains("LumaLaunchHero")&&!app.Resources.Contains("LumaLaunchLogo"),"launch cleanup");
        plugin.SelectArt(new Game("fixture") { PluginId = Guid.Empty, GameId = simple.Name });
        AssertArt(!app.Resources.Contains("LumaHero") && !app.Resources.Contains("LumaLogo"), "clear on selection");
        plugin.PublishArt(2, sample);
        AssertArt(!app.Resources.Contains("LumaHero"), "stale selection");
        plugin.PublishArt(3, sample);
        plugin.StopArt();
        AssertArt(!app.Resources.Contains("LumaHero") && !app.Resources.Contains("LumaLogo"), "cleanup");
        Console.WriteLine("Selection, resources and shutdown: OK");
        return 0;
    }
}
