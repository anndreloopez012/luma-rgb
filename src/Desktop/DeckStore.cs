using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using System.Text.RegularExpressions;
using System.IO;

internal sealed partial class HubServer
{
    public class PadKey
    {
        public string id { get; set; }
        public string title { get; set; }
        public int tone { get; set; }
        public int wide { get; set; }
        public int tall { get; set; }
        public string metric { get; set; }
        public string badge { get; set; }
        public string hold { get; set; }
        public string alternate { get; set; }
        public string folder { get; set; }
        public string[] steps { get; set; }
        internal PadKey Copy59(){return (PadKey)MemberwiseClone();}
    }

    public class Pad
    {
        public string name { get; set; }
        public int cols { get; set; }
        public int rows { get; set; }
        public string[] pageNames { get; set; }
        public List<PadKey> keys { get; set; }
    }

    public class Layout
    {
        public int revision { get; set; }
        public List<string> favorites { get; set; }
        public List<Pad> panels { get; set; }
    }

    internal static readonly Dictionary<string, string> Commands = new Dictionary<string, string>
    {
        {
            "keyboard", "Teclado"
        },
        {
            "mic",
            "Micrófono"
        },
        {
            "mute",
            "Mute Discord"
        },
        {
            "deaf",
            "Ensordecer"
        },
        {
            "capture",
            "Captura"
        },
        {
            "clip",
            "Últimos segundos"
        },
        {
            "record",
            "Grabar / parar"
        },
        {
            "spotify",
            "Spotify"
        },
        {
            "next",
            "Siguiente"
        },
        {
            "play",
            "Play / pausa"
        },
        {
            "down",
            "Volumen −"
        },
        {
            "up",
            "Volumen +"
        },
        {
            "lights",
            "Iluminación"
        },
        {
            "discord",
            "Discord"
        },
        {
            "console",
            Luz.ConsoleName
        },
        {
            "xbox",
            "Xbox"
        },
        {
            "desktop",
            "Escritorio"
        },
        {
            "obs",
            "OBS"
        },
        {
            "code",
            "VS Code"
        },
        {
            "steam",
            "Steam"
        },
        {
            "find",
            "Buscar mando"
        },
        {
            "monitor",
            "Estadísticas"
        },
        {
            "obs1",
            "Escena 1"
        },
        {
            "obs2",
            "Escena 2"
        },
        {
            "obs3",
            "Escena 3"
        },
        {
            "obs4",
            "Escena 4"
        },
        {
            "modegaming",
            "Gaming"
        },
        {
            "modecompetitive",
            "Competitivo"
        },
        {
            "modecode",
            "Programación"
        },
        {
            "modecinema",
            "Cine"
        },
        {
            "modenight",
            "Nocturno"
        },
        {
            "modestream",
            "Streaming"
        },
        {
            "modeconsole",
            "Consola"
        },
        {
            "mix",
            "Mezclador"
        },
        {
            "games",
            "Biblioteca"
        },
        {
            "tools",
            "Utilidades"
        },
        {
            "previous",
            "Anterior"
        },
        {
            "silent",
            "Silencio"
        },
        {
            "toggle",
            "Encender luces"
        },
        {
            "screen",
            "Pantalla"
        },
        {
            "game",
            "Solo en juegos"
        },
        {
            "fixed",
            "Color fijo"
        }
    };
    public static Pad DefaultPad(string name)
    {
        string[] items =
        {
            "mic",
            "mute",
            "capture",
            Luz.DefaultCommand152("discord","mix"),
            Luz.DefaultCommand152("console","tools"),
            Luz.DefaultCommand152("xbox","clip"),
            "down",
            "play",
            "up",
            "lights",
            "games",
            "monitor"
        };
        return new Pad
        {
            name = name,
            cols = 3,
            rows = 4,
            keys = items.Select((k, i) => new PadKey { id = k, title = Commands[k], tone = i / 3 }).ToList()
        };
    }

    static bool AppId(string s)
    {
        return s != null && Regex.IsMatch(s, @"\A[a-zA-Z0-9_-]{1,48}\z");
    }

    internal static bool Command5(string id)
    {
        return !string.IsNullOrEmpty(id) && (Commands.ContainsKey(id) || (id.StartsWith("app") && AppId(id.Substring(3))));
    }

    internal static bool Step5(string id)
    {
        return Command5(id) || id == "wait250" || id == "wait500" || id == "wait1000" || id == "wait2000";
    }

    internal static bool Valid(Layout x)
    {
        if (x == null || x.favorites == null || x.favorites.Count > 250 || x.favorites.Any(id => !AppId(id)) || x.favorites.Distinct().Count() != x.favorites.Count || x.panels == null || x.panels.Count < 1 || x.panels.Count > 32)
            return false;
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in x.panels)
        {
            if (p == null || string.IsNullOrWhiteSpace(p.name) || p.name.Length > 96 || p.name.Any(char.IsControl) || !names.Add(p.name) || p.cols < 2 || p.cols > 5 || p.rows < 2 || p.rows > 6 || p.keys == null || p.keys.Count > 90)
                return false;
            if(p.pageNames!=null&&(p.pageNames.Length>1+89/(p.cols*p.rows)||p.pageNames.Any(t=>t!=null&&(t.Length>48||t.Any(char.IsControl)))))return false;
            if (!Fits58(p)) return false;
            foreach (var k in p.keys)
            {
                if (k == null)
                    continue;
                if ((!string.IsNullOrEmpty(k.hold) && !Command5(k.hold)) ||
                    (!string.IsNullOrEmpty(k.alternate) && !Command5(k.alternate)) ||
                    (k.badge != null && (k.badge.Length > 8 || k.badge.Any(char.IsControl))) ||
                    (k.steps != null && (k.steps.Length > 8 || !k.steps.All(Step5))) ||
                    (!string.IsNullOrEmpty(k.folder) && (k.folder == p.name || !x.panels.Any(v => v != null && v.name == k.folder))))
                    return false;
                if ((!string.IsNullOrEmpty(k.metric)&&!Indicators57.ContainsKey(k.metric)) || !Command5(k.id) || k.title == null || k.title.Length > 60 || k.title.Any(char.IsControl) || k.tone < 0 || k.tone > 6)
                    return false;
            }
        }

        return x.panels[0].name == "home";
    }

    public Layout ReadLayout(string id)
    {
        lock (gate)
        {
            var phone = devices.Find(p => p.Id == id && p.End > DateTime.UtcNow.Ticks);
            if (phone == null || closed)
                return null;
            if (phone.Grid == null)
                return new Layout
                {
                    favorites = new List<string>(),
                    panels = new List<Pad>
                    {
                        DefaultPad("home")
                    }
                };
            var js = new JavaScriptSerializer();
            var layout=js.Deserialize<Layout>(js.Serialize(phone.Grid));
            foreach(var panel in layout.panels)
                foreach(var k in panel.keys)
                    if(k!=null&&k.id=="console"&&String.IsNullOrEmpty(k.metric)&&(k.title=="Winhanced"||k.title=="Playnite"))
                        k.title=Luz.ConsoleName;
            return Luz.NormalizeLayout152(layout);
        }
    }

    public int WriteLayout(string id, Layout layout)
    {
        if (!Valid(layout))
            return 400;
        lock (gate)
        {
            var phone = devices.Find(p => p.Id == id && p.End > DateTime.UtcNow.Ticks);
            if (phone == null || closed)
                return 403;
            var old = phone.Grid;
            if ((old == null ? 0 : old.revision) != layout.revision)
                return 409;
            var js = new JavaScriptSerializer();
            string text = js.Serialize(layout);
            if (Encoding.UTF8.GetByteCount(text) > 65000)
                return 413;
            phone.Grid = js.Deserialize<Layout>(text);
            phone.Grid.revision++;
            try
            {
                Save();
            }
            catch
            {
                phone.Grid = old;
                throw;
            }

            layout.revision = phone.Grid.revision;
            return 200;
        }
    }
}
