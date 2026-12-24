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
    static bool StoredAssignment131(int id,string[] steps){
        if(id<0||id>=Map53.Length||steps==null||steps.Length==0||steps.Length>6)return false;
        if(steps.Length==1&&ProgramId131(steps[0]))return true;
        var source=Map53[id];
        return steps.All(x=>!String.IsNullOrEmpty(x)&&(Steps51.ContainsKey(x)||KeyChoices131.ContainsKey(x)))&&
            steps.Any(x=>!x.StartsWith("wait",StringComparison.Ordinal))&&(!source.direct||!steps.Contains("k"+source.vk));
    }
    internal static bool ValidMacro51(int id,string[] steps){
        return StoredAssignment131(id,steps)&&(!ProgramId131(steps[0])||ProgramChoices131.ContainsKey(steps[0]));
    }
    // Loading keeps unavailable programs for removal or later recovery. A
    // missing program never reserves a hotkey or suppresses a native button.
    static Dictionary<int,string[]> ReadBindings131(string[] rows){
        var result=new Dictionary<int,string[]>();
        foreach(string row in rows){
            if(String.IsNullOrEmpty(row))continue;
            var parts=row.Split('|');int id;
            var steps=parts.Skip(1).ToArray();
            if(Int32.TryParse(parts[0],out id)&&StoredAssignment131(id,steps)&&!Conflict131(result,id,steps))
                result[id]=steps;
        }
        return result;
    }
    static string[] WriteBindings131(Dictionary<int,string[]> bindings){
        return bindings.Select(p=>p.Key+"|"+String.Join("|",p.Value)).ToArray();
    }
    bool SaveAssignment131(int id,string[] steps){
        if(id<0||id>=Map53.Length||stop)return false;
        if(steps!=null&&(!ValidMacro51(id,steps)||AssignmentConflict131(id,steps)||!SpecialAvailable53(id)))return false;
        if(steps!=null&&ProgramId131(steps[0])&&programs131.Command(steps[0])==null)return false;
        string[] old;
        bool had=bindings51.TryGetValue(id,out old);
        if(steps==null)bindings51.Remove(id);else bindings51[id]=(string[])steps.Clone();
        try{
            Bind51();
            if(steps!=null&&!armed51.Contains(id))throw new InvalidOperationException();
            using(var k=Registry.CurrentUser.CreateSubKey(key))
                k.SetValue("Hotkeys51",WriteBindings131(bindings51),RegistryValueKind.MultiString);
            return true;
        }catch{
            if(had)bindings51[id]=old;else bindings51.Remove(id);
            Bind51();return false;
        }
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
            foreach(var pair in ReadBindings131(k.GetValue("Hotkeys51") as string[]??new string[0]))
                bindings51[pair.Key]=pair.Value;
        Bind51();
        RefreshPrograms131();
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
        heldKeys131.Clear();
        foreach(int i in armed51.Where(i=>!Mouse53(i)))UnregisterHotKey(Handle,5100+i);
        if(mouseBound51)Register53(2,false);
        mouseBound51=false;armed51.Clear();
    }
    bool RequiresRaw51 {get{return detected53!=null||detectedExtra53!=null||extraBound53||
        bindings51.Keys.Any(i=>i>=(WantsSpecial53?13:11)&&i<20);}}
    void Bind51()
    {
        Unbind51();
        BindSpecial53();
        extraBound53=bindings51.Keys.Any(i=>Extra53(i)&&SpecialAvailable53(i));
        if(PulseListening131||RequiresRaw51)
            mouseBound51=Register53(2,true);
        foreach(int i in bindings51.Keys){
            if(!ValidMacro51(i,bindings51[i]))continue;
            var spec=Map53[i];
            bool byDevice=i>=20&&i<=25||i>=11&&i<=12&&WantsSpecial53;
            bool ok=Mouse53(i)?(byDevice?SpecialReady53:mouseBound51&&SpecialAvailable53(i)):RegisterHotKey(Handle,5100+i,spec.direct?0x4000u:0x4003u,(uint)spec.vk);
            if(ok)armed51.Add(i);
        }
    }
    protected override void WndProc(ref Message m)
    {
        Placement155(ref m);
        InventoryMessage66(ref m);
        if(m.Msg==0xFE){extraDevices53.Remove(m.LParam);ClearRawPulses131(m.LParam);}
        if(m.Msg==0x312){
            if(HotPanel154(m.WParam.ToInt32()))return;
            int id=m.WParam.ToInt32()-5100;
            if(armed51.Contains(id)&&!Mouse53(id)&&!PulseHotkey131(id))Run51(id);
        }
        if(m.Msg==255&&mouseBound51)Listen53(m.LParam);
        base.WndProc(ref m);
    }
    async void Run51(int id)
    {
        if(stop||PulseListening131||running51||!armed51.Contains(id)||hubDialog!=null||inDialog)return;
        // A single unmodified tap does not need the delay between macro steps.
        var steps=bindings51[id];
        byte single;
        if(steps.Length==1&&KeyCatalog131.codes.TryGetValue(steps[0],out single)&&!Modified131()&&!KeyDown131(single)){
            Tap131(single);
            return;
        }
        running51=true;
        int epoch=generation51;
        try{
            await System.Threading.Tasks.Task.Delay(45);
            if(stop||epoch!=generation51)return;
            foreach(var step in steps){
                if(stop||epoch!=generation51||PulseListening131||inDialog||hubDialog!=null)return;
                if(step.StartsWith("wait")){await System.Threading.Tasks.Task.Delay(int.Parse(step.Substring(4)));continue;}
                byte code;
                bool keyStep=KeyCatalog131.codes.TryGetValue(step,out code);
                byte[] chord;
                Chords51.TryGetValue(step,out chord);
                int retries=0;
                while(Modified131()||keyStep&&KeyDown131(code)||chord!=null&&chord.Any(heldKeys131.Contains)){
                    if(stop||epoch!=generation51||PulseListening131||++retries>70)return;
                    await System.Threading.Tasks.Task.Delay(25);
                }
                if(stop||epoch!=generation51||PulseListening131||inDialog||hubDialog!=null)return;
                if(keyStep){if(!Tap131(code))return;}
                else if(ProgramId131(step)){if(!StartProgram131(step))throw new InvalidOperationException();}
                else if(chord!=null)Keys4(chord);
                else if(step=="mic")Mic(true);
                else if(step=="game"||step=="screen"||step=="fixed")SetMode(step=="fixed"?0:step=="screen"?1:2);
                await System.Threading.Tasks.Task.Delay(95);
            }
        }catch{if(!stop&&tray!=null)tray.ShowBalloonTip(2500,"Luma","Macro interrumpida. Revisa el dispositivo.",ToolTipIcon.Warning);}
        finally{running51=false;}
    }
}
