using System;
using System.Runtime.InteropServices;

partial class Luz
{
    [DllImport("user32.dll")]
    static extern uint SendInput(uint count, byte[] input, int size);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern short VkKeyScanW(char ch);

    internal static bool ParseKey(string value, out int mods, out int code, out bool vk)
    {
        mods = code = 0;
        var p = value.Split('-');
        vk = p.Length == 3 && p[2].StartsWith("v");
        if (p.Length != 3 || p[0] != "key" || !int.TryParse(p[1], out mods) || mods < 0 || mods > 15 ||
            p[2].Length < 2 || !int.TryParse(p[2].Substring(1), out code)) return false;
        if (!vk) return p[2][0] == 'u' && ((code >= 32 && code <= 126) || (code >= 161 && code <= 255) || code == 8364);
        return code == 8 || code == 9 || code == 13 || code == 19 || code == 27 || (code >= 32 && code <= 40)
            || (code >= 44 && code <= 46) || code == 91 || code == 93 || (code >= 96 && code <= 123) || code == 144 || code == 145;
    }

    static bool Key5(string value)
    {
        int mods, code;
        bool vk;
        if (!ParseKey(value, out mods, out code, out vk)) return false;
        if (!vk && mods < 2)
        {
            int size = IntPtr.Size == 8 ? 40 : 28;
            byte[] pair = new byte[size * 2];
            for (int i = 0; i < 2; i++)
            {
                int offset = i * size + IntPtr.Size;
                pair[i * size] = 1;
                pair[offset + 2] = (byte)code;
                pair[offset + 3] = (byte)(code >> 8);
                pair[offset + 4] = (byte)(4 + 2 * i);
            }
            return SendInput(2, pair, size) == 2;
        }
        if (!vk)
        {
            short key = VkKeyScanW(char.ToLowerInvariant((char)code));
            if (key == -1) return false;
            code = key & 255;
            mods |= (key >> 8) & 7;
        }
        var keys = new System.Collections.Generic.List<byte>();
        for (int i = 0; i < 4; i++)
            if ((mods & (1 << i)) != 0) keys.Add(new byte[] {16,17,18,91}[i]);
        if (!keys.Contains((byte)code)) keys.Add((byte)code);
        Keys4(keys.ToArray());
        return true;
    }
}
