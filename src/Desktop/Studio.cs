using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

partial class Luz
{
    static readonly string[] effectNames =
    {
        "Sin efecto",
        "Arcoíris",
        "Respiración",
        "Onda",
        "Fuego",
        "Audio"
    };
    volatile int effect, speed = 100;
    volatile bool gpu = true;
    volatile string backend = "En reposo";
    volatile string currentPath = "";
    volatile Scene active;
    volatile Dictionary<string, Scene> profiles = new Dictionary<string, Scene>(StringComparer.OrdinalIgnoreCase);
    readonly ScreenFeed feed = new ScreenFeed();
    readonly OutputLevel audio = new OutputLevel();
    volatile int runningEffect;
    volatile float power;
    readonly System.Diagnostics.Stopwatch rhythm = System.Diagnostics.Stopwatch.StartNew();
    // A profile is an immutable snapshot on the worker. No game overwrites desktop settings.
    internal sealed class Scene
    {
        internal int Hue, Level, Speed, Effect;
        internal bool Spatial;
        internal int[] Tint, Map, Gain, Group;
        internal static Scene Match(Dictionary<string, Scene> catalog, string path, bool gameMode)
        {
            Scene s;
            return gameMode && path != null && catalog.TryGetValue(path, out s) ? s : null;
        }

        public string Encode()
        {
            return string.Join(",", new[] { Hue, Level, Speed, Effect, Spatial ? 1 : 0 }.Concat(Tint).Concat(Map).Concat(Gain).Concat(Group));
        }

        public static Scene Decode(string row)
        {
            var a = row.Split(',').Select(int.Parse).ToArray();
            if (a.Length != 45 || a[0] < 0 || a[0] > 0xffffff || a[1] < 1 || a[1] > 100 || a[2] < 25 || a[2] > 300 || a[3] < -1 || a[3] > 5 || a.Skip(5).Take(12).Any(x => x < -1 || x > 0xffffff) || a.Skip(17).Take(12).Any(x => x < 0 || x > 7) || a.Skip(29).Take(12).Any(x => x < 0 || x > 100) || a.Skip(41).Any(x => x < -2 || x > 0xffffff))
                throw new FormatException();
            return new Scene
            {
                Hue = a[0],
                Level = a[1],
                Speed = a[2],
                Effect = a[3],
                Spatial = a[4] != 0,
                Tint = a.Skip(5).Take(12).ToArray(),
                Map = a.Skip(17).Take(12).ToArray(),
                Gain = a.Skip(29).Take(12).ToArray(),
                Group = a.Skip(41).ToArray()
            };
        }
    }

    void LoadStudio(RegistryKey k)
    {
        gpu = (int)k.GetValue("DXGI", 1) == 1;
        effect = Math.Max(0, Math.Min(5, (int)k.GetValue("Effect", 0)));
        speed = Math.Max(25, Math.Min(300, (int)k.GetValue("Speed", 100)));
        foreach (string row in k.GetValue("ProfilesV2") as string[] ?? new string[0])
        {
            int p = row.IndexOf('|');
            if (p < 1)
                continue;
            try
            {
                profiles[row.Substring(0, p)] = Scene.Decode(row.Substring(p + 1));
            }
            catch (FormatException)
            {
            }
            catch (OverflowException)
            {
            }
        }

        LoadAccessories51(k);
        linked = k.GetValue("LinkedRGB") as string[] ?? new string[0];
        external = (int)k.GetValue("ExternalSDK", Portable ? 0 : 1) == 1;
    }

    void SaveStudio(RegistryKey k)
    {
        k.SetValue("ProfilesV2", profiles.Select(x => x.Key + "|" + x.Value.Encode()).ToArray(), RegistryValueKind.MultiString);
        k.SetValue("DXGI", gpu ? 1 : 0);
        k.SetValue("Effect", effect);
        k.SetValue("Speed", speed);
        k.SetValue("LinkedRGB", linked, RegistryValueKind.MultiString);
        k.SetValue("Accessories51", accents51.Select(v=>v.Key+"|"+v.Value).ToArray(),RegistryValueKind.MultiString);
        k.SetValue("ExternalSDK", external ? 1 : 0);
    }

    internal static Color Motion(int fx, Color color, double t, double pos, double audioLevel)
    {
        double wave = Math.Sin(t * 2.2 - pos * 6.283185);
        switch (fx)
        {
            case 1:
                double h = (t * .8 + pos * 6) % 6;
                int part = (int)h, up = (int)((h - part) * 255), down = 255 - up;
                switch (part)
                {
                    case 0:
                        return Color.FromArgb(255, up, 0);
                    case 1:
                        return Color.FromArgb(down, 255, 0);
                    case 2:
                        return Color.FromArgb(0, 255, up);
                    case 3:
                        return Color.FromArgb(0, down, 255);
                    case 4:
                        return Color.FromArgb(up, 0, 255);
                    default:
                        return Color.FromArgb(255, 0, down);
                }

            case 2:
                return Scale(color, (int)(58 + 42 * Math.Sin(t * 1.8)));
            case 3:
                return Scale(color, (int)(56 + 44 * wave));
            case 4:
                double flicker = .5 + .22 * wave + .18 * Math.Sin(t * 7 + pos * 47) + .1 * Math.Sin(t * 13 + pos * 13);
                return Color.FromArgb(160 + (int)(94 * flicker), 18 + (int)(169 * flicker * flicker), 3);
            case 5:
                return Scale(color, Math.Min(100, 10 + (int)(120 * Math.Max(0, audioLevel))));
            default:
                return color;
        }
    }

    void ChooseProfile()
    {
        using (var file = new System.Windows.Forms.OpenFileDialog
        {
            Title = "Elegir ejecutable para el perfil",
            Filter = "Juegos (*.exe)|*.exe"
        }

        )
            if (file.ShowDialog(this) == DialogResult.OK)
                ProfileMenu(file.FileName);
    }

    void ProfileMenu(string path)
    {
        var menu = DarkMenu();
        menu.Items.Add(Path.GetFileName(path)).Enabled = false;
        menu.Items.Add("Guardar colores y sincronizar pantalla", null, delegate
        {
            Snapshot(path, -1);
        });
        menu.Items.Add("Guardar colores fijos", null, delegate
        {
            Snapshot(path, 0);
        });
        for (int i = 1; i < effectNames.Length; i++)
        {
            int fx = i;
            menu.Items.Add("Guardar con " + effectNames[i], null, delegate
            {
                Snapshot(path, fx);
            });
        }

        if (profiles.ContainsKey(path))
        {
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Eliminar este perfil", null, delegate
            {
                var copy = new Dictionary<string, Scene>(profiles, StringComparer.OrdinalIgnoreCase);
                copy.Remove(path);
                profiles = copy;
                Save();
            });
        }

        Popup(menu, 263);
    }

    void Snapshot(string path, int fx)
    {
        var copy = new Dictionary<string, Scene>(profiles, StringComparer.OrdinalIgnoreCase);
        copy[path] = new Scene
        {
            Hue = normal,
            Level = brightness,
            Speed = speed,
            Effect = fx,
            Spatial = spatial,
            Tint = tint.ToArray(),
            Map = map.ToArray(),
            Gain = gain.ToArray(),
            Group = custom.ToArray()
        };
        profiles = copy;
        mode = 2;
        enabled = true;
        Save();
        tray.ShowBalloonTip(2000, "Perfil guardado", Path.GetFileName(path) + " · Solo en juegos", ToolTipIcon.Info);
    }

    void ProfilesMenu()
    {
        var menu = DarkMenu();
        menu.Items.Add("Nuevo perfil con mis ajustes…", null, delegate
        {
            ChooseProfile();
        });
        var candidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in System.Diagnostics.Process.GetProcesses())
            using (p)
            {
                try
                {
                    if (p.MainWindowHandle == IntPtr.Zero)
                        continue;
                    string path = p.MainModule.FileName;
                    if (profiles.ContainsKey(path) || !candidates.Add(path))
                        continue;
                    if (Game(p.ProcessName, path, true) || more.Contains(path, StringComparer.OrdinalIgnoreCase))
                        menu.Items.Add("En ejecución · " + Path.GetFileName(path), null, delegate
                        {
                            ProfileMenu(path);
                        });
                }
                catch (System.ComponentModel.Win32Exception)
                {
                }
                catch (InvalidOperationException)
                {
                }
                catch (NotSupportedException)
                {
                }
            }

        menu.Items.Add("Añadir o quitar juego sin perfil…", null, delegate
        {
            AddGame();
        });
        if (profiles.Count > 0)
            menu.Items.Add(new ToolStripSeparator());
        foreach (var item in profiles.OrderBy(x => Path.GetFileName(x.Key)))
        {
            string path = item.Key;
            var entry = menu.Items.Add(Path.GetFileName(path) + "   ·   " + (item.Value.Effect < 0 ? "Pantalla" : item.Value.Effect == 0 ? "Fijo" : effectNames[item.Value.Effect]), null, delegate
            {
                ProfileMenu(path);
            });
            entry.ToolTipText = path;
        }

        Popup(menu, 267);
    }

    void Popup(ContextMenuStrip menu, int x)
    {
        menu.Closed += delegate
        {
            if (IsHandleCreated)
                BeginInvoke((Action)(() => menu.Dispose()));
        };
        menu.Show(this, x, 53);
    }

    void EffectsMenu()
    {
        var menu = DarkMenu();
        for (int i = 0; i < effectNames.Length; i++)
        {
            int id = i;
            var item = (ToolStripMenuItem)menu.Items.Add((id == effect ? "●   " : "     ") + effectNames[id], null, delegate
            {
                effect = id;
                enabled = true;
                mode = 0;
                Save();
            });
            if (i == 5)
                item.ToolTipText = "Sigue el volumen de salida de Windows";
        }

        menu.Items.Add(new ToolStripSeparator());
        foreach (int pct in new[]
        {
            50,
            100,
            150,
            200
        }

        )
        {
            int number = pct;
            menu.Items.Add((number == speed ? "●   " : "     ") + "Velocidad " + number + " %", null, delegate
            {
                speed = number;
                Save();
            });
        }

        Popup(menu, 180);
    }

    void StudioBar()
    {
        Chip("Emuladores",198,574,139,()=>RunModule110("Emulators110"),false,0xe7fc,33);
        Chip("Monitor",343,574,95,()=>Navigate57(1),false,0xe9d9,33);
        Chip("Efectos",444,574,91,EffectsMenu,effect!=0,0,33);
        Chip("Perfiles",541,574,90,OpenSmart115,profiles.Count>0||currentRule115!="",0,33);
        Chip("Hardware",637,574,119,HardwareMenu,false,0,33);
        Chip("Panel rápido",762,574,131,OpenPanel,false,0,33);
    }
}
