using System;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Linq;
using Microsoft.Win32;

partial class Luz
{
    [DllImport("user32.dll",SetLastError=true)]
    static extern bool RegisterHotKey(IntPtr h,int id,uint modifiers,uint keyCode);
    [DllImport("user32.dll")]
    static extern bool UnregisterHotKey(IntPtr h,int id);
    [DllImport("user32.dll")]
    static extern short GetAsyncKeyState(int keyCode);
    [StructLayout(LayoutKind.Sequential)]
    struct MouseUsage51 {public ushort page,usage; public uint flags; public IntPtr handle;}
    [DllImport("user32.dll")]
    static extern bool RegisterRawInputDevices(MouseUsage51[] devices,uint count,uint size);
    [DllImport("user32.dll")]
    static extern uint GetRawInputData(IntPtr handle,uint what,byte[] data,ref uint size,uint header);
    static readonly Dictionary<string,string> Steps51=new Dictionary<string,string>{
        {"","Sin acción"},{"mute","Silenciar / activar sonido"},{"mic","Silenciar / activar micrófono"},
        {"up","Subir volumen"},{"down","Bajar volumen"},{"play","Reproducir / pausa"},{"next","Siguiente pista"},{"prev","Pista anterior"},
        {"discord","Discord · micrófono"},{"deafen","Discord · ensordecer"},{"desk","Mostrar escritorio"},{"switch","Cambiar ventana"},
        {"copy","Copiar"},{"paste","Pegar"},{"undo","Deshacer"},{"save","Guardar"},{"search","Buscar"},{"shot","Recorte de pantalla"},
        {"fixed","Luces · color fijo"},{"screen","Luces · pantalla"},{"game","Luces · solo en juegos"},
        {"wait250","Pausa · 250 ms"},{"wait500","Pausa · 500 ms"},{"wait1000","Pausa · 1 segundo"},{"wait2000","Pausa · 2 segundos"}
    };
    static readonly Dictionary<string,byte[]> Chords51=new Dictionary<string,byte[]>{
        {"mute",new byte[]{173}},{"up",new byte[]{175}},{"down",new byte[]{174}},{"play",new byte[]{179}},{"next",new byte[]{176}},{"prev",new byte[]{177}},
        {"discord",new byte[]{17,16,77}},{"deafen",new byte[]{17,16,68}},{"desk",new byte[]{91,68}},{"switch",new byte[]{18,9}},
        {"copy",new byte[]{17,67}},{"paste",new byte[]{17,86}},{"undo",new byte[]{17,90}},{"save",new byte[]{17,83}},{"search",new byte[]{17,70}},{"shot",new byte[]{91,16,83}}
    };
    readonly Dictionary<int,string[]> bindings51=new Dictionary<int,string[]>();
    readonly HashSet<int> armed51=new HashSet<int>();
    bool mouseBound51,running51;
    int generation51;
    internal static bool ValidMacro51(int id,string[] steps)
    {
        return id>=0 && id<Triggers51.Length && steps!=null && steps.Length>0 && steps.Length<=6 &&
            steps.All(x=>!string.IsNullOrEmpty(x)&&Steps51.ContainsKey(x)) && steps.Any(x=>!x.StartsWith("wait"));
    }
    void StartMacros51()
    {
        StartMouseLive53();
        using(var r=Registry.CurrentUser.OpenSubKey(key))if(r!=null){
            receiver53=(uint)(int)r.GetValue("MouseReceiver53",0);
            SpecialEnabled53=Equals(1,r.GetValue("SpecialMouse53",0));
            LoadExtras53(r);
        }
        using(var k=Registry.CurrentUser.CreateSubKey(key))
        foreach(var row in k.GetValue("Hotkeys51") as string[] ?? new string[0]){
            var parts=row.Split('|');int id;
            var actions=parts.Skip(1).ToArray();
            if(int.TryParse(parts[0],out id)&&ValidMacro51(id,actions))bindings51[id]=actions;
        }
        Bind51();
    }
    void StopMacros51()
    {
        ClearExtraTimer53();
        StopSpecial53();
        CloseMouseLive53();
        Unbind51();
    }
    void Unbind51()
    {
        generation51++;
        foreach(int i in armed51.Where(i=>!Mouse53(i)))UnregisterHotKey(Handle,5100+i);
        if(mouseBound51)Register53(2,false);
        mouseBound51=false;armed51.Clear();
    }
    void Bind51()
    {
        Unbind51();
        BindSpecial53();
        extraBound53=bindings51.Keys.Any(i=>Extra53(i)&&SpecialAvailable53(i));
        if(detected53!=null||detectedExtra53!=null||extraBound53||bindings51.Keys.Any(i=>i>=(WantsSpecial53?13:11)&&i<20))
            mouseBound51=Register53(2,true);
        foreach(int i in bindings51.Keys){
            var spec=Map53[i];
            bool byDevice=i>=20&&i<=25||i>=11&&i<=12&&WantsSpecial53;
            bool ok=Mouse53(i)?(byDevice?SpecialReady53:mouseBound51&&SpecialAvailable53(i)):RegisterHotKey(Handle,5100+i,spec.direct?0x4000u:0x4003u,(uint)spec.vk);
            if(ok)armed51.Add(i);
        }
    }
    protected override void WndProc(ref Message m)
    {
        InventoryMessage66(ref m);
        if(m.Msg==0xFE)extraDevices53.Remove(m.LParam);
        if(m.Msg==0x312)Run51(m.WParam.ToInt32()-5100);
        if(m.Msg==255&&mouseBound51)Listen53(m.LParam);
        base.WndProc(ref m);
    }
    async void Run51(int id)
    {
        if(stop||running51||!armed51.Contains(id)||hubDialog!=null||inDialog)return;
        running51=true;
        int epoch=generation51;
        try{
            await System.Threading.Tasks.Task.Delay(45);
            if(stop||epoch!=generation51)return;
            foreach(var step in bindings51[id]){
                if(stop||epoch!=generation51||inDialog||hubDialog!=null)return;
                if(step.StartsWith("wait")){await System.Threading.Tasks.Task.Delay(int.Parse(step.Substring(4)));continue;}
                int retries=0;
                while(new[]{16,17,18,91,92}.Any(k=>(GetAsyncKeyState(k)&0x8000)!=0)){
                    if(++retries>70)return;
                    await System.Threading.Tasks.Task.Delay(25);
                }
                if(stop||epoch!=generation51||inDialog||hubDialog!=null)return;
                if(Chords51.ContainsKey(step))Keys4(Chords51[step]);
                else if(step=="mic")Mic(true);
                else if(step=="game"||step=="screen"||step=="fixed")SetMode(step=="fixed"?0:step=="screen"?1:2);
                await System.Threading.Tasks.Task.Delay(95);
            }
        }catch{if(!stop&&tray!=null)tray.ShowBalloonTip(2500,"Luma","Macro interrumpida. Revisa el dispositivo.",ToolTipIcon.Warning);}
        finally{running51=false;}
    }
}
