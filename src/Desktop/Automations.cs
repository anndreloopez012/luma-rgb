using System;
using System.Drawing;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Web.Script.Serialization;
using Microsoft.Win32;
using NAudio.Wave;

partial class Luz
{
    sealed class Spectrum : IDisposable
    {
        WasapiLoopbackCapture capture;
        double bass, body;
        public volatile float Lo, Mid, Hi;
        public void Start()
        {
            Dispose();
            capture = new WasapiLoopbackCapture();
            capture.DataAvailable += (sender, e) =>
            {
                var fmt = ((WasapiLoopbackCapture)sender).WaveFormat;
                if (fmt.BitsPerSample != 32)
                    return;
                double a = 1 - Math.Exp(-2 * Math.PI * 200 / fmt.SampleRate), b = 1 - Math.Exp(-2 * Math.PI * 3000 / fmt.SampleRate);
                double l = 0, m = 0, h = 0;
                for (int i = 0; i + 3 < e.BytesRecorded; i += fmt.BlockAlign)
                {
                    float x = BitConverter.ToSingle(e.Buffer, i);
                    bass += a * (x - bass);
                    body += b * (x - body);
                    l = Math.Max(l, Math.Abs(bass));
                    m = Math.Max(m, Math.Abs(body - bass));
                    h = Math.Max(h, Math.Abs(x - body));
                }

                Lo = (float)Math.Max(l, Lo * .87);
                Mid = (float)Math.Max(m, Mid * .87);
                Hi = (float)Math.Max(h, Hi * .87);
            };
            capture.StartRecording();
        }

        public void Dispose()
        {
            if (capture != null)
            {
                var c = capture;
                capture = null;
                try
                {
                    c.StopRecording();
                    c.Dispose();
                }
                catch
                {
                }
            }

            Lo = Mid = Hi = 0;
        }
    }

    readonly Spectrum bands = new Spectrum();
    volatile string smart = "off", preset = "", gameEvent = "";
    volatile bool mutedMic;
    volatile int health = -1;
    static readonly string[] Presets =
    {
        "gaming",
        "competitive",
        "code",
        "cinema",
        "night",
        "stream",
        "console"
    };
    static readonly string[] Signals =
    {
        "off",
        "heat",
        "mic",
        "download",
        "battery",
        "events",
        "music"
    };
    static readonly string[] SensorKeys =
    {
        "cpuTemp",
        "gpuTemp",
        "watts",
        "cpuPower",
        "rpm",
        "pump",
        "low",
        "fps",
        "download",
        "health",
        "ping"
    };
    void Plugin(Dictionary<string, object> values, string game)
    {
        health = -1;
        gameEvent = "";
        string file = Path.Combine(DataDir, "telemetry.json");
        var info = new FileInfo(file);
        if (!info.Exists || info.Length > 16384 || Math.Abs((DateTime.UtcNow - info.LastWriteTimeUtc).TotalSeconds) > 6)
            return;
        try
        {
            var data = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(File.ReadAllText(file));
            bool match = game != "" && data.ContainsKey("game") && string.Equals(game, data["game"] as string, StringComparison.OrdinalIgnoreCase);
            foreach (string k in SensorKeys)
            {
                if (!data.ContainsKey(k) || (!match && (k == "health" || k == "low" || k == "fps" || k == "ping")))
                    continue;
                double n = Convert.ToDouble(data[k], System.Globalization.CultureInfo.InvariantCulture);
                if (n >= 0 && n <= 100000)
                    values[k] = Round(n);
            }

            if (values.ContainsKey("health"))
                health = Math.Min(100, Convert.ToInt32(values["health"]));
            if (match && data.ContainsKey("event"))
                gameEvent = data["event"] as string ?? "";
            if (values.ContainsKey("gpuTemp"))
                heat = Convert.ToInt32(values["gpuTemp"]);
            if (values.ContainsKey("download"))
                progress = Math.Min(100, Convert.ToInt32(values["download"]));
        }
        catch
        {
        }
    }

    void ClearSmart()
    {
        if (smart == "music")
            bands.Dispose();
        smart = "off";
        preset = "";
    }

    Color SmartShade(int zone, Color original)
    {
        switch (smart)
        {
            case "heat":
                if (heat >= 0)
                    return heat < 55 ? Color.Turquoise : heat < 75 ? Color.Orange : Color.OrangeRed;
                break;
            case "mic":
                if (mutedMic)
                    return Color.Crimson;
                break;
            case "download":
                if (progress >= 0)
                    return zone * 100 < progress * 12 ? Color.SpringGreen : Color.MidnightBlue;
                break;
            case "battery":
                if (padLow)
                    return Color.OrangeRed;
                break;
            case "events":
                if (gameEvent == "victory")
                    return Color.Gold;
                if (gameEvent == "damage")
                    return Color.Red;
                if (health >= 0)
                    return Color.FromArgb(255 - health * 2, health * 2, 32);
                break;
            case "music":
                int i = zone % 3;
                float level = i == 0 ? bands.Lo : i == 1 ? bands.Mid : bands.Hi;
                return Scale(i == 0 ? Color.DeepPink : i == 1 ? Color.Aqua : Color.MediumPurple, Math.Min(100, 5 + (int)(level * 350)));
        }

        return original;
    }

    bool Signal(string name)
    {
        if (!Signals.Contains(name))
            return false;
        ClearSmart();
        if (name == "music")
            bands.Start();
        smart = name;
        if (name != "off")
        {
            mode = 0;
            effect = 0;
            enabled = true;
        }

        Save();
        return true;
    }

    void Profile4(string name, bool interactive)
    {
        if (!Presets.Contains(name))
            return;
        ClearSmart();
        preset = name;
        enabled = true;
        effect = 0;
        brightness = 75;
        mode = 0;
        switch (name)
        {
            case "gaming":
                mode = 2;
                break;
            case "competitive":
                normal = 0x385399;
                brightness = 18;
                break;
            case "code":
                normal = 0xffdbb1;
                break;
            case "cinema":
                mode = 1;
                brightness = 55;
                break;
            case "night":
                normal = 0xff8840;
                brightness = 12;
                break;
            case "stream":
                normal = 0x7951ff;
                smart = "mic";
                break;
            case "console":
                mode = 2;
                break;
        }

        Save();
        if (interactive && name == "console")
            OpenApp("console");
        if (interactive && name == "night")
            Mixer("master:15");
    }

    string lastRuleGame = "";
    Dictionary<string, string> rules;
    int[] prior;
    void SaveRule(string value)
    {
        if (gameTitle == "" || (!Presets.Contains(value) && value != "off"))
            throw new ArgumentException();
        if (value == "off")
            rules.Remove(gameTitle);
        else
            rules[gameTitle] = value;
        using (var k = Registry.CurrentUser.CreateSubKey(key))
            k.SetValue("HubRules", Json4(rules));
        lastRuleGame = "";
    }

    void RunRules()
    {
        if (rules == null)
        {
            rules = new Dictionary<string, string>();
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(key))
                    rules = new JavaScriptSerializer().Deserialize<Dictionary<string, string>>(k.GetValue("HubRules", "{}").ToString()) ?? rules;
            }
            catch
            {
            }
        }

        string game = gameTitle;
        if (game == lastRuleGame)
            return;
        lastRuleGame = game;
        if (prior != null)
        {
            mode = prior[0];
            effect = prior[1];
            normal = prior[2];
            brightness = prior[3];
            enabled = prior[4] != 0;
            prior = null;
            ClearSmart();
            Save();
        }

        string selected;
        if (game != "" && rules.TryGetValue(game, out selected) && Presets.Contains(selected))
        {
            prior = new[]
            {
                mode,
                effect,
                normal,
                brightness,
                enabled ? 1 : 0
            };
            Profile4(selected, false);
        }
    }
}
