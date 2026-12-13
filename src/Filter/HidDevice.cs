using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

// Deliberately identify the gamepad collection, never a whole composite
// receiver. Device instance paths and NT image names stay inside this process.
internal static class FilterDevice
{
    [StructLayout(LayoutKind.Sequential)]
    struct Key
    {
        public Guid fmtid;
        public uint pid;
        public Key(string guid, uint number) { fmtid = new Guid(guid); pid = number; }
    }

    const string Cm = "cfgmgr32.dll", Kernel = "kernel32.dll";
    const StringComparison NoCase = StringComparison.OrdinalIgnoreCase;

    [DllImport(Cm, CharSet=CharSet.Unicode)] static extern uint CM_Locate_DevNodeW(out uint node, string instance, uint flags);
    [DllImport(Cm)] static extern uint CM_Get_Parent(out uint parent, uint node, uint flags);
    [DllImport(Cm, CharSet=CharSet.Unicode)] static extern uint CM_Get_Device_IDW(uint node, StringBuilder id, uint length, uint flags);
    [DllImport(Cm, CharSet=CharSet.Unicode)] static extern uint CM_Get_DevNode_PropertyW(uint node, ref Key key, out uint type, [Out] byte[] data, ref uint length, uint flags);
    [DllImport(Cm, CharSet=CharSet.Unicode)] static extern uint CM_Get_Device_Interface_List_SizeW(out uint chars, ref Guid type, string id, uint flags);
    [DllImport(Cm, CharSet=CharSet.Unicode)] static extern uint CM_Get_Device_Interface_ListW(ref Guid type, string id, [Out] char[] paths, uint chars, uint flags);
    [DllImport(Kernel, CharSet=CharSet.Unicode, SetLastError=true)] static extern SafeFileHandle CreateFileW(string path, uint access, uint share, IntPtr security, uint mode, uint flags, IntPtr template);
    [DllImport(Kernel, CharSet=CharSet.Unicode, SetLastError=true)] static extern uint GetFinalPathNameByHandleW(SafeFileHandle file, StringBuilder result, uint length, uint flags);

    static string Id(uint node)
    {
        var sb = new StringBuilder(256);
        return CM_Get_Device_IDW(node, sb, (uint)sb.Capacity, 0) == 0 ? sb.ToString() : "";
    }

    static bool Find(string id, out uint node)
    {
        node = 0;
        if (String.IsNullOrEmpty(id) || id.Length >= 200 || !id.StartsWith(@"HID\", NoCase)
            || id.IndexOfAny(new[]{'\0','!','*','?','/','\r','\n'}) >= 0 || id.Split('\\').Length != 3)
            return false;
        return CM_Locate_DevNodeW(out node, id, 0) == 0 && String.Equals(Id(node), id, NoCase);
    }

    static string[] Strings(uint node, Key key)
    {
        uint bytes = 0, type;
        // CR_BUFFER_SMALL is the documented result for a length query.
        uint code = CM_Get_DevNode_PropertyW(node, ref key, out type, null, ref bytes, 0);
        if ((code != 0x1a && code != 0) || bytes < 4 || bytes > 65536) return new string[0];
        byte[] buffer = new byte[bytes];
        if (CM_Get_DevNode_PropertyW(node, ref key, out type, buffer, ref bytes, 0) != 0 ||
            type != 0x2012 || bytes > buffer.Length || (bytes & 1) != 0) return new string[0];
        return Encoding.Unicode.GetString(buffer, 0, (int)bytes).Split(new[]{'\0'}, StringSplitOptions.RemoveEmptyEntries);
    }

    public static bool IsGamepad(string id)
    {
        uint node;
        if (!Find(id, out node)) return false;
        bool game = false;
        foreach (string hw in Strings(node, new Key("A45C254E-DF1C-4EFD-8020-67D146A850E0", 3)))
        {
            if (hw.Equals("HID_DEVICE_SYSTEM_GAME", NoCase) || hw.Equals("HID_DEVICE_UP:0001_U:0004", NoCase)
                || hw.Equals("HID_DEVICE_UP:0001_U:0005", NoCase)) game = true;
            if (hw.StartsWith("HID_DEVICE_SYSTEM_", NoCase) && !hw.Equals("HID_DEVICE_SYSTEM_GAME", NoCase)) return false;
            if (hw.StartsWith("HID_DEVICE_UP:0001_U:", NoCase) && !hw.EndsWith(":0004", NoCase)
                && !hw.EndsWith(":0005", NoCase)) return false;
        }
        if (!game) return false;
        bool physical = false;
        for (int depth = 0; depth < 24; depth++)
        {
            uint parent;
            if (CM_Get_Parent(out parent, node, 0) != 0) return false;
            string name = Id(parent);
            if (name == "" || name.StartsWith(@"ROOT\", NoCase) || name.StartsWith(@"SWD\", NoCase)
                || name.IndexOf("VIGEM", NoCase) >= 0 || name.IndexOf("VIBESHINE", NoCase) >= 0
                || name.IndexOf("VIRTUALGAMEPAD", NoCase) >= 0) return false;
            if (name.StartsWith(@"USB\VID_", NoCase) || name.StartsWith(@"BTHENUM\", NoCase)
                || name.StartsWith(@"BTHLEDEVICE\", NoCase) || name.StartsWith(@"BTHLE\", NoCase)) physical = true;
            if (name.StartsWith(@"HTREE\", NoCase) || name.StartsWith(@"PCI\", NoCase) ||
                name.StartsWith(@"ACPI\", NoCase)) return physical;
            node = parent;
        }
        return false;
    }

    public static bool Attached(string id)
    {
        uint node;
        if (!Find(id, out node)) return false;
        foreach (string item in Strings(node, new Key("540B947E-8B40-45BC-A8A2-6A0B894CBDA2", 14)))
            if (item.Equals(@"\Driver\HidHide", NoCase)) return true;
        return false;
    }

    // Return 5 only when *every* present HID interface rejects this process.
    // An absent device, a sharing violation or a PnP query error is inconclusive.
    public static int Probe(string id)
    {
        uint node, chars;
        if (!Find(id, out node)) return 1167;
        Guid hid = new Guid("4D1E55B2-F16F-11CF-88CB-001111000030");
        if (CM_Get_Device_Interface_List_SizeW(out chars, ref hid, id, 0) != 0 || chars < 2 || chars > 65536) return 1167;
        var list = new char[chars];
        if (CM_Get_Device_Interface_ListW(ref hid, id, list, chars, 0) != 0) return 1167;
        int result = 1167;
        foreach (string path in new string(list).Split(new[]{'\0'}, StringSplitOptions.RemoveEmptyEntries))
        {
            if (!path.StartsWith(@"\\?\HID#", NoCase)) return 123;
            using (var handle = CreateFileW(path, 0, 7, IntPtr.Zero, 3, 0x80, IntPtr.Zero))
            {
                if (!handle.IsInvalid) return 0;
                result = Marshal.GetLastWin32Error();
                if (result != 5) return result == 0 ? 31 : result;
            }
        }
        return result;
    }

    public static string NTPath(string path)
    {
        if (String.IsNullOrWhiteSpace(path) || path.Length < 4 || path[1] != ':' || path[2] != '\\'
            || path.IndexOf('\0') >= 0 || !Path.IsPathRooted(path)) return "";
        using (var handle = CreateFileW(path, 0, 7, IntPtr.Zero, 3, 0x80, IntPtr.Zero))
        {
            if (handle.IsInvalid) return "";
            var buffer = new StringBuilder(32768);
            uint count = GetFinalPathNameByHandleW(handle, buffer, (uint)buffer.Capacity, 2);
            if (count == 0 || count >= buffer.Capacity) return "";
            string nt = buffer.ToString();
            return nt.StartsWith(@"\Device\", NoCase) ? nt : "";
        }
    }
}
