using System;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;

partial class Luz
{
    // This constructor exists only in the test assembly. No tray, worker or real devices.
    private Luz(Size viewport)
    {
        standalone57=true;
        ClientSize = viewport;
        counts = new[] { 12, 12, 12 };
        AddApp("Demo", "Steam", "demo-a", "one");
        AddApp("Demo", "Steam", "demo-b", "one");
        AddApp("Segundo", "Epic", "demo-c", "two");
        report = Json4(new {
            cpu = 30, gpu = 60, ram = 17.5, ramMax = 32, vram = 4, vramMax = 12,
            history = Enumerable.Repeat("Demo", 10).ToArray()
        });
    }

    internal static void CheckViews(Action<bool,string> check)
    {
        using (var f = new Luz(new Size(920,625)))
        using (var screen = new Bitmap(920,625))
        using (var canvas = Graphics.FromImage(screen))
        {
            Action draw = () => f.OnPaint(new PaintEventArgs(canvas,f.ClientRectangle));
            f.Update42();
            check(f.library.Count == 2, "Accesos sin duplicados");
            check(f.snapshot["history"] is System.Collections.IList, "Historial legible");
            check(f.Value42("fps") == "—", "Sin inventar FPS");
            foreach (int tab in new[]{0,1,3,4})
            {
                f.desktopTab = tab;
                draw();
                check(f.hits.Count > 7 && f.hits.All(h => f.ClientRectangle.Contains(h.Item1)), "Controles dentro de la vista " + tab);
            }
            f.desktopTab = 1;
            f.metricsPage = 2;
            draw();
            check(f.hits.Any(h => h.Item1.Y == 497), "Paginación del historial");
            f.desktopTab = 3;
            f.filterIndex = 1;
            f.favOrder.Add("two");
            draw();
            check(f.hits.Count(h => h.Item1.Height == 87)==1, "Filtro de favoritos");
            f.filterIndex = 0;
            f.StartSearch42();
            f.findGame.Text = "SEGUNDO";
            draw();
            check(f.hits.Count(h => h.Item1.Height == 87)==1, "Búsqueda parcial sin distinguir mayúsculas");
            f.EndSearch42();
            draw();
            check(f.hits.Count(h => h.Item1.Height == 87)==2, "Salir de búsqueda");
        }
    }
}
