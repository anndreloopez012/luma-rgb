using System;
using System.Drawing;
using System.Reflection;
using System.Linq;

static class Checks
{
    static int count;
    static void Check(bool valid, string scenario)
    {
        if (!valid) throw new Exception(scenario);
        count++;
    }

    public static void Main()
    {
        Check(Luz.Game("game", @"D:\SteamLibrary\steamapps\common\demo\game.exe", false), "Steam");
        Check(!Luz.Game("launcher", @"D:\Epic\demo\launcher.exe", true), "Launcher");
        Check(!Luz.Game("Discord", "", true), "Discord");
        Check(Luz.Game("XboxPcApp", "", true), "Xbox pantalla completa");
        Check(!Luz.Game("XboxPcApp", "", false), "Xbox en ventana");
        Check(Luz.Game("Demo-Win64-Shipping", "", false), "Juego sin ruta");
        using (var b = new Bitmap(48, 27))
        using (var g = Graphics.FromImage(b))
        {
            g.Clear(Color.Black);
            Check(Luz.Extract(b, new Rectangle(0, 0, 48, 27)).ToArgb() == Color.Black.ToArgb(), "Oscuridad");
            g.FillRectangle(Brushes.Red, 0, 0, 16, 27);
            g.FillRectangle(Brushes.Lime, 16, 0, 16, 27);
            g.FillRectangle(Brushes.Blue, 32, 0, 16, 27);
            for (int i = 0; i < 3; i++)
            {
                Color expected = new[] { Color.Red, Color.Lime, Color.Blue }[i];
                Check(Luz.Extract(b, new Rectangle(i * 16, 0, 16, 27)).ToArgb() == expected.ToArgb(), "Región " + i);
            }
        }

        var zone = typeof(Luz).GetMethod("Zone", BindingFlags.NonPublic | BindingFlags.Static);
        int[] lengths = { 1, 33, 16, 10, 10, 8, 8 };
        int[] actual = new int[12];
        for (int i = 0; i < lengths.Length; i++)
            for (int j = 0; j < lengths[i]; j++)
                actual[(int)zone.Invoke(null, new object[] { i, j })]++;
        Check(actual.SequenceEqual(new[] { 1, 8, 8, 8, 8, 1, 10, 6, 10, 10, 8, 8 }), "Mapa de 86 LED");
        Console.WriteLine("{0} pruebas correctas", count);
    }
}
