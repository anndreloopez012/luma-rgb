using System;
using System.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Threading;
[assembly:DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory|DllImportSearchPath.System32)]
// A process outside the bridge's HidHide allowlist. Open and close the
// controllers using the same SDL generation as the destination emulator.
internal static class PadProbe112 {
    [StructLayout(LayoutKind.Sequential)]
    struct Id { public ulong low,high; public override string ToString(){
        return BitConverter.ToString(BitConverter.GetBytes(low)).Replace("-","").ToLowerInvariant()+
            BitConverter.ToString(BitConverter.GetBytes(high)).Replace("-","").ToLowerInvariant();
    }}
    const string D2="SDL2.dll",D3="SDL3.dll";
    [DllImport(D2)]static extern int SDL_Init(uint flags);
    [DllImport(D2)]static extern void SDL_Quit();
    [DllImport(D2)]static extern int SDL_SetHint(string key,string val);
    [DllImport(D2)]static extern void SDL_PumpEvents();
    [DllImport(D2)]static extern int SDL_NumJoysticks();
    [DllImport(D2)]static extern int SDL_IsGameController(int index);
    [DllImport(D2)]static extern Id SDL_JoystickGetDeviceGUID(int index);
    [DllImport(D2)]static extern IntPtr SDL_GameControllerOpen(int index);
    [DllImport(D2)]static extern IntPtr SDL_GameControllerName(IntPtr device);
    [DllImport(D2)]static extern IntPtr SDL_GameControllerMapping(IntPtr device);
    [DllImport(D2)]static extern IntPtr SDL_JoystickPathForIndex(int index);
    [DllImport(D2)]static extern int SDL_GameControllerGetPlayerIndex(IntPtr device);
    [DllImport(D2)]static extern int SDL_GameControllerHasSensor(IntPtr device,int sensor);
    [DllImport(D2)]static extern int SDL_GameControllerHasRumble(IntPtr device);
    [DllImport(D2)]static extern void SDL_GameControllerClose(IntPtr device);
    [DllImport(D2)]static extern void SDL_free(IntPtr p);
    [DllImport(D3,EntryPoint="SDL_Init")]static extern byte Init3(uint flags);
    [DllImport(D3,EntryPoint="SDL_Quit")]static extern void Quit3();
    [DllImport(D3,EntryPoint="SDL_PumpEvents")]static extern void Pump3();
    [DllImport(D3)]static extern IntPtr SDL_GetGamepads(out int count);
    [DllImport(D3)]static extern IntPtr SDL_OpenGamepad(uint id);
    [DllImport(D3)]static extern IntPtr SDL_GetGamepadName(IntPtr device);
    [DllImport(D3)]static extern int SDL_GetGamepadPlayerIndex(IntPtr device);
    [DllImport(D3)]static extern IntPtr SDL_GetGamepadMapping(IntPtr device);
    [DllImport(D3)]static extern byte SDL_GamepadHasSensor(IntPtr device,int sensor);
    [DllImport(D3)]static extern Id SDL_GetGamepadGUIDForID(uint id);
    [DllImport(D3)]static extern void SDL_CloseGamepad(IntPtr device);
    [DllImport(D3,EntryPoint="SDL_free")]static extern void Free3(IntPtr p);
    [DllImport("xinput1_4.dll")]static extern uint XInputGetState(uint index,[Out]byte[] data);
    static readonly List<object> rows=new List<object>();
    static readonly Dictionary<string,int> ports=new Dictionary<string,int>();
    static string Text(IntPtr p){
        if(p==IntPtr.Zero)return "";
        int size=0;while(size<8192&&Marshal.ReadByte(p,size)!=0)size++;
        byte[] bytes=new byte[size];Marshal.Copy(p,bytes,0,size);
        return Encoding.UTF8.GetString(bytes);
    }
    static void Record(Id id,int index,int player,string name,string mapping,bool motion,bool rumble,string path){
        string guid=id.ToString(),key=guid.Remove(4,4).Insert(4,"0000");
        int port;ports.TryGetValue(key,out port);ports[key]=port+1;
        int xinput=-1;
        if(player>=0&&player<4&&(path.StartsWith("XInput",StringComparison.OrdinalIgnoreCase)||
             path.IndexOf("IG_",StringComparison.OrdinalIgnoreCase)>=0||name.IndexOf("Xbox",StringComparison.OrdinalIgnoreCase)>=0)
             &&XInputGetState((uint)player,new byte[16])==0)xinput=player;
        rows.Add(new{guid,index,port,player,name,mapping,motion,rumble,xinput});
    }
    static void Two(bool eden){
        SDL_SetHint("SDL_GAMECONTROLLER_USE_BUTTON_LABELS","0");
        if(eden){
            SDL_SetHint("SDL_JOYSTICK_RAWINPUT","0");SDL_SetHint("SDL_JOYSTICK_HIDAPI_XBOX","0");
            SDL_SetHint("SDL_JOYSTICK_HIDAPI_SWITCH","1");SDL_SetHint("SDL_JOYSTICK_HIDAPI_JOY_CONS","0");
            SDL_SetHint("SDL_JOYSTICK_HIDAPI_PS4_RUMBLE","1");SDL_SetHint("SDL_JOYSTICK_HIDAPI_PS5_RUMBLE","1");
        }
        if(SDL_Init(0x2000)!=0)throw new IOException();
        try{
            SDL_PumpEvents();Thread.Sleep(140);SDL_PumpEvents();
            int count=Math.Min(32,SDL_NumJoysticks());
            for(int i=0;i<count;i++){
                if(SDL_IsGameController(i)==0)continue;
                var pad=SDL_GameControllerOpen(i);if(pad==IntPtr.Zero)continue;
                try{
                    var mapping=SDL_GameControllerMapping(pad);
                    try{
                        Record(SDL_JoystickGetDeviceGUID(i),i,SDL_GameControllerGetPlayerIndex(pad),
                            Text(SDL_GameControllerName(pad)),Text(mapping),SDL_GameControllerHasSensor(pad,2)!=0,
                            SDL_GameControllerHasRumble(pad)!=0,Text(SDL_JoystickPathForIndex(i)));
                    }finally{SDL_free(mapping);}
                }finally{SDL_GameControllerClose(pad);}
            }
        }finally{SDL_Quit();}
    }
    static void Three(){
        if(Init3(0x2000)==0)throw new IOException();
        try{
            Pump3();Thread.Sleep(140);Pump3();
            int count;var ids=SDL_GetGamepads(out count);
            try{
                for(int i=0;i<Math.Min(count,32);i++){
                    uint id=(uint)Marshal.ReadInt32(ids,i*4);
                    var pad=SDL_OpenGamepad(id);if(pad==IntPtr.Zero)continue;
                    try{
                        var m=SDL_GetGamepadMapping(pad);
                        try{
                            Record(SDL_GetGamepadGUIDForID(id),i,SDL_GetGamepadPlayerIndex(pad),
                                Text(SDL_GetGamepadName(pad)),Text(m),SDL_GamepadHasSensor(pad,2)!=0,false,"");
                        }finally{Free3(m);}
                    }finally{SDL_CloseGamepad(pad);}
                }
            }finally{Free3(ids);}
        }finally{Quit3();}
    }
    public static int Main(string[] args){
        if(args.Length!=1)return 1;
        try{
            if(args[0]=="sony")Three();
            else if(args[0]=="eden"||args[0]=="retro")Two(args[0]=="eden");
            else return 1;
            string data=new JavaScriptSerializer().Serialize(rows);
            Console.WriteLine(Convert.ToBase64String(Encoding.UTF8.GetBytes(data)));
            return 0;
        }catch(Exception){return 2;}
    }
}
