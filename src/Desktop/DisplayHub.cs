using System;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Linq;

partial class Luz
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool EnumDisplaySettings(string name, int index, IntPtr mode);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int ChangeDisplaySettings(IntPtr mode, int flags);
    [DllImport("user32.dll")]
    static extern IntPtr MonitorFromWindow(IntPtr h, uint flags);
    [DllImport("dxva2.dll")]
    static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr mon, out uint count);
    [DllImport("dxva2.dll")]
    static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr mon, uint count, IntPtr data);
    [DllImport("dxva2.dll")]
    static extern bool DestroyPhysicalMonitors(uint count, IntPtr data);
    [DllImport("dxva2.dll")]
    static extern bool GetMonitorBrightness(IntPtr mon, out uint min, out uint value, out uint max);
    [DllImport("dxva2.dll")]
    static extern bool SetMonitorBrightness(IntPtr mon, uint value);
    static int MonitorLevel(int request)
    {
        var screen = MonitorFromWindow(IntPtr.Zero, 1);
        uint count;
        if (!GetNumberOfPhysicalMonitorsFromHMONITOR(screen, out count) || count == 0 || count > 16)
            return -1;
        IntPtr data = Marshal.AllocHGlobal((int)count * (IntPtr.Size + 256));
        bool ok = false;
        try
        {
            ok = GetPhysicalMonitorsFromHMONITOR(screen, count, data);
            if (!ok)
                return -1;
            var handle = Marshal.ReadIntPtr(data);
            uint min, max, value;
            if (!GetMonitorBrightness(handle, out min, out value, out max) || max <= min)
                return -1;
            if (request >= 0 && request <= 100)
                return SetMonitorBrightness(handle, min + (uint)((max - min) * request / 100)) ? request : -1;
            return (int)((value - min) * 100 / (max - min));
        }
        finally
        {
            if (ok)
                DestroyPhysicalMonitors(count, data);
            Marshal.FreeHGlobal(data);
        }
    }

    static string DisplayOptions(string select)
    {
        if (select.StartsWith("b:"))
        {
            int percent;
            if (!int.TryParse(select.Substring(2), out percent) || percent < 5 || percent > 100 || MonitorLevel(percent) < 0)
                return null;
            return "{}";
        }

        // DEVMODEW for the primary display. Use only driver-enumerated modes.
        IntPtr data = Marshal.AllocHGlobal(220);
        try
        {
            var modes = new List<string>();
            string current = "";
            for (int i = -1; i < 4096; i++)
            {
                Marshal.Copy(new byte[220], 0, data, 220);
                Marshal.WriteInt16(data, 68, 220);
                if (!EnumDisplaySettings(null, i, data))
                    break;
                int w = Marshal.ReadInt32(data, 172), h = Marshal.ReadInt32(data, 176), hz = Marshal.ReadInt32(data, 184);
                if (Marshal.ReadInt32(data, 168) != 32 || w < 1024 || h < 720 || hz < 50)
                    continue;
                string label = w + " × " + h + " · " + hz + " Hz";
                if (i == -1)
                    current = label;
                if (!modes.Contains(label))
                    modes.Add(label);
                if (select == label)
                {
                    if (ChangeDisplaySettings(data, 2) != 0 || ChangeDisplaySettings(data, 0) != 0)
                        return null;
                    try
                    {
                        using (var f = new Form
                        {
                            Text = "¿Conservar " + label + "?",
                            Width = 390,
                            Height = 145,
                            StartPosition = FormStartPosition.CenterScreen,
                            TopMost = true
                        }

                        )
                        using (var clock = new Timer
                        {
                            Interval = 15000
                        }

                        )
                        {
                            f.Controls.Add(new Button { Text = "Conservar durante esta sesión", Dock = DockStyle.Top, Height = 46, DialogResult = DialogResult.OK });
                            f.Controls.Add(new Button { Text = "Restaurar en 15 segundos", Dock = DockStyle.Bottom, Height = 46, DialogResult = DialogResult.Cancel });
                            clock.Tick += delegate
                            {
                                f.Close();
                            };
                            clock.Start();
                            if (f.ShowDialog() == DialogResult.OK)
                                return "{}";
                        }
                    }
                    catch
                    {
                        ChangeDisplaySettings(IntPtr.Zero, 0);
                        throw;
                    }

                    ChangeDisplaySettings(IntPtr.Zero, 0);
                    return null;
                }
            }

            return select == "" ? Json4(new { modes = modes, current = current, brightness = MonitorLevel(-1) }) : null;
        }
        finally
        {
            Marshal.FreeHGlobal(data);
        }
    }
}
