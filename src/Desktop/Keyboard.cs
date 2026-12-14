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

    [DllImport("user32.dll")]
    static extern IntPtr WindowFromPoint(System.Drawing.Point point);
    static readonly int self100=System.Diagnostics.Process.GetCurrentProcess().Id;
    internal enum Action120 { Move, Click, Wheel, Keyboard }
    internal static bool SafeTarget120(Action120 action,int foreground,int target,int app)
    {
        // Moving cannot approve a dialog. No click, wheel or key may target our own permissions UI.
        if(action==Action120.Move)return true;
        if(action==Action120.Click)return target>0&&target!=app;
        if(foreground<=0||foreground==app)return false;
        return action==Action120.Keyboard || (target>0&&target!=app);
    }
    bool InputTarget120(string id,Action120 action)
    {
        if(hub==null||!hub.Granted(id,64))return false;
        if(action==Action120.Move)return true;
        int foreground,target=0;
        GetWindowThreadProcessId(GetForegroundWindow(),out foreground);
        if(action!=Action120.Keyboard)
            GetWindowThreadProcessId(WindowFromPoint(System.Windows.Forms.Cursor.Position),out target);
        return SafeTarget120(action,foreground,target,self100);
    }
    static string Block120(string code){return "{\"input120\":\""+code+"\"}";}
    internal static byte[] MousePacket120(string value,out Action120 action)
    {
        action=Action120.Move;
        int x=0,y=0,wheel=0,flags=1,count=1;
        if(value=="wheelUp"||value=="wheelDown"){
            wheel=value=="wheelUp"?120:-120;flags=2048;action=Action120.Wheel;
        }else if(value=="left"||value=="middle"||value=="right"){
            flags=value=="left"?2:value=="middle"?32:8;count=2;action=Action120.Click;
        }else{
            var parts=(value??"").Split(',');
            if(parts.Length!=2||!int.TryParse(parts[0],out x)||!int.TryParse(parts[1],out y)||
               x < -400||x > 400||y < -400||y > 400)return null;
        }
        int size=IntPtr.Size==8?40:28;
        byte[] bytes=new byte[size*count];
        for(int i=0;i<count;i++){
            int start=i*size+IntPtr.Size;
            Buffer.BlockCopy(BitConverter.GetBytes(x),0,bytes,start,4);
            Buffer.BlockCopy(BitConverter.GetBytes(y),0,bytes,start+4,4);
            Buffer.BlockCopy(BitConverter.GetBytes(wheel),0,bytes,start+8,4);
            Buffer.BlockCopy(BitConverter.GetBytes(flags<<i),0,bytes,start+12,4);
        }
        return bytes;
    }
    static bool Shortcut120(byte[] keys)
    {
        int size=IntPtr.Size==8?40:28;
        int count=keys.Length*2;
        byte[] events=new byte[size*count];
        for(int i=0;i<count;i++){
            bool down=i<keys.Length;
            int at=i*size;
            events[at]=1;
            byte k=keys[down?i:count-1-i];
            events[at+IntPtr.Size]=k;
            bool extended=(k>=33&&k<=40)||k==45||k==46||k==91||k==93||k==111||k==144||k==44;
            events[at+IntPtr.Size+4]=(byte)((down?0:2)|(extended?1:0));
        }
        return SendInput((uint)count,events,size)==count;
    }
    internal static byte[] Unicode100(string text)
    {
        if(String.IsNullOrEmpty(text)||text.Length>300)return null;
        int size=IntPtr.Size==8?40:28;
        var events=new byte[size*2*text.Length];
        for(int k=0;k<text.Length;k++){
            char ch=text[k];
            if(Char.IsControl(ch)||(Char.IsHighSurrogate(ch)&&!Char.IsSurrogatePair(text,k))||
               (Char.IsLowSurrogate(ch)&&(k==0||!Char.IsHighSurrogate(text[k-1]))))return null;
            for(int j=0;j<2;j++){
                int at=(2*k+j)*size,scan=at+IntPtr.Size+2;
                events[at]=1;events[scan]=(byte)ch;events[scan+1]=(byte)(ch>>8);
                events[scan+2]=(byte)(4+j*2);
            }
        }
        return events;
    }
    static bool Text100(string text)
    {
        var data=Unicode100(text);
        if(data==null)return false;
        uint count=(uint)text.Length*2;
        return SendInput(count,data,IntPtr.Size==8?40:28)==count;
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
        return Shortcut120(keys.ToArray());
    }
}
