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
    static readonly string[] Triggers51=Enumerable.Range(1,11).Select(n=>"Ctrl + Alt + F"+n).Concat(new[]{"Ratón · lateral 1","Ratón · lateral 2"}).ToArray();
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
        generation51++;
        foreach(int i in armed51.Where(i=>i<11))UnregisterHotKey(Handle,5100+i);
        if(mouseBound51)RegisterRawInputDevices(new[]{new MouseUsage51{page=1,usage=2,flags=1,handle=IntPtr.Zero}},1,(uint)Marshal.SizeOf(typeof(MouseUsage51)));
        mouseBound51=false;armed51.Clear();
    }
    void Bind51()
    {
        StopMacros51();
        if(bindings51.Keys.Any(i=>i>=11))mouseBound51=RegisterRawInputDevices(new[]{new MouseUsage51{page=1,usage=2,flags=256,handle=Handle}},1,(uint)Marshal.SizeOf(typeof(MouseUsage51)));
        foreach(int i in bindings51.Keys)
            if(i>=11?mouseBound51:RegisterHotKey(Handle,5100+i,0x4003,(uint)(112+i)))armed51.Add(i);
    }
    protected override void WndProc(ref Message m)
    {
        if(m.Msg==0x312)Run51(m.WParam.ToInt32()-5100);
        if(m.Msg==255 && mouseBound51){
            uint size=64,header=IntPtr.Size==8?24u:16u;
            var input=new byte[64];
            uint count=GetRawInputData(m.LParam,0x10000003,input,ref size,header);
            if(count<=64 && count>=header+8 && BitConverter.ToUInt32(input,0)==0){
                ushort flags=BitConverter.ToUInt16(input,(int)header+4);
                if((flags&64)!=0)Run51(11);
                if((flags&256)!=0)Run51(12);
            }
        }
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
    void MacroView51(Panel body)
    {
        var card51=Card51(body,0,463);
        Label51(card51,"Activador",20,18,110,34,15,true);
        Func<int,int,int,ComboBox> box=(x,y,w)=>{
            var c=new ComboBox{Bounds=new Rectangle(x,y,w,34),DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,
                BackColor=C(0x303551),ForeColor=Color.White,Font=new Font("Segoe UI",16,GraphicsUnit.Pixel)};
            c.DrawMode=DrawMode.OwnerDrawFixed;c.ItemHeight=26;
            c.DrawItem+=(o,e)=>{
                if(e.Index<0)return;
                using(var b=new SolidBrush((e.State&DrawItemState.Selected)!=0?C(0x514478):c.BackColor))e.Graphics.FillRectangle(b,e.Bounds);
                var rect=e.Bounds;rect.X+=8;
                TextRenderer.DrawText(e.Graphics,c.Items[e.Index].ToString(),c.Font,rect,c.ForeColor,TextFormatFlags.VerticalCenter|TextFormatFlags.Left);
            };
            card51.Controls.Add(c);return c;
        };
        var trigger=box(138,20,286);trigger.Items.AddRange(Triggers51);
        var msg=Label51(card51,"",438,16,168,36,13,false);
        var note=Label51(card51,"",20,57,570,44,13,false);
        var ids=Steps51.Keys.ToArray();
        var pickers=new List<ComboBox>();
        for(int i=0;i<6;i++){
            Label51(card51,(i+1).ToString("00"),22,111+i*44,60,28,14,true);
            var pick=box(76,111+i*44,514);pick.Items.AddRange(ids.Select(k=>Steps51[k]).ToArray());pickers.Add(pick);
        }
        Action show=()=>{
            int id=trigger.SelectedIndex;string[] steps;
            if(!bindings51.TryGetValue(id,out steps))steps=new string[0];
            for(int i=0;i<6;i++)pickers[i].SelectedIndex=i<steps.Length?Array.IndexOf(ids,steps[i]):0;
            msg.Text=armed51.Contains(id)?"●  Activa":steps.Length==0?"Disponible":"En conflicto";
            msg.ForeColor=armed51.Contains(id)?C(0x69e7ce):C(0xb8bfdc);
            note.Text=id<11?"Suelta las teclas para ejecutar la secuencia. Se aplica en cualquier aplicación.":"Se aplica a los ratones que envían este botón. También se mantiene su función original.";
        };
        trigger.SelectedIndexChanged+=(s,e)=>show();trigger.SelectedIndex=0;
        Action save51=()=>{
            Bind51();
            using(var k=Registry.CurrentUser.CreateSubKey(key))
                k.SetValue("Hotkeys51",bindings51.Select(p=>p.Key+"|"+string.Join("|",p.Value)).ToArray(),RegistryValueKind.MultiString);
            show();
        };
        Btn51(card51,"Eliminar",20,398,117,42,()=>{bindings51.Remove(trigger.SelectedIndex);save51();});
        Btn51(card51,"Detener",148,398,121,42,()=>{generation51++;});
        Btn51(card51,"Guardar macro",392,398,198,42,()=>{
            int id=trigger.SelectedIndex;
            var actions=pickers.Where(p=>p.SelectedIndex>0).Select(p=>ids[p.SelectedIndex]).ToArray();
            if(!ValidMacro51(id,actions)){msg.Text="Elige una acción";return;}
            bindings51[id]=actions;save51();
        }).BackColor=C(0x644dbc);
    }
}
