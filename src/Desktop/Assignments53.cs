using System;
using System.Linq;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using Microsoft.Win32;

partial class Luz
{
    internal class Trigger53
    {
        public string label,title,hint;
        public int row,vk;
        public bool direct;
    }
    static Trigger53[] Build53()
    {
        var a=new List<Trigger53>();
        Action<string,int,int> key53=(name,row,code)=>a.Add(new Trigger53{
            label=name,row=row,vk=code,title="Ctrl + Alt + "+name,
            hint="Atajo de Windows para todos los teclados. La tecla sola conserva su función."});
        for(int i=1;i<=11;i++)key53("F"+i,0,111+i);
        string[] labels={"G5","G6","Izq","Der","Clic","↑","↓","←","→","G7","G8","G9","DPI+","DPI−","G4"};
        string[] names={"Atrás","Adelante","Principal","Secundario","Clic de rueda","Subir","Bajar","Inclinar izquierda","Inclinar derecha","3","2","1","Aumentar DPI","Reducir DPI","Cambio de DPI"};
        for(int i=0;i<labels.Length;i++){
            bool guard=i>=2&&i<=8;
            string hint=i>=12?"Requiere que el perfil del ratón envíe F"+(i+1)+". El cambio interno de DPI no llega a Windows.":
                i>=9?"Pulsa Identificar en la PC. Solo para el receptor elegido si envía "+names[i]+". Se mantiene el número.":
                guard?"Mantén Ctrl y Alt al usar este control. El gesto original se conserva en Windows.":"Se mantiene la función original. Se aplica a los ratones que envían este botón.";
            a.Add(new Trigger53{row=-1,label=labels[i],title=(guard?"Ctrl + Alt + ":"Ratón · ")+labels[i]+" · "+names[i],hint=hint,direct=i>=12,vk=i>=12?112+i:0});
        }
        key53("Esc",0,27);key53("F12",0,123);
        Action<int,string,string> row53=(row,labels53,values)=>{
            var names53=labels53.Split(' ');var codes=values.Split(' ');
            for(int i=0;i<codes.Length;i++)key53(names53[i],row,int.Parse(codes[i]));
        };
        row53(1,"º 1 2 3 4 5 6 7 8 9 0 ' ¡ ⌫","220 49 50 51 52 53 54 55 56 57 48 219 221 8");
        row53(2,"Tab Q W E R T Y U I O P ` +","9 81 87 69 82 84 89 85 73 79 80 186 187");
        row53(3,"Bloq A S D F G H J K L Ñ ´ Ç Intro","20 65 83 68 70 71 72 74 75 76 192 222 191 13");
        row53(4,"< Z X C V B N M , . − ↑","226 90 88 67 86 66 78 77 188 190 189 38");
        row53(5,"Espacio Menú ← ↓ →","32 93 37 40 39");
        row53(6,"Imp BloqD Pausa Ins Inicio RePág Supr Fin AvPág","44 145 19 45 36 33 46 35 34");
        row53(7,"Num / * − + 7 8 9 4 5 6 1 2 3 0 .","144 111 106 109 107 103 104 105 100 101 102 97 98 99 96 110");
        foreach(var t in a.Where(x=>x.row==7))t.title="Ctrl + Alt + Num · "+t.label;
        row53(8,"Silencio Vol− Vol+ Anterior Pausa▶ Siguiente","173 174 175 177 179 176");
        foreach(var item in a.Where(v=>v.row>=1&&v.row<=4)){
            item.label=KeyLegend60(item.vk,item.label);
            item.title="Ctrl + Alt + "+item.label;
        }
        for(int i=1;i<=11;i++)a.Add(new Trigger53{row=9,label="F"+i,vk=111+i,direct=true,title="F"+i+" · directa",hint="Reemplaza la función normal mientras Luma esté abierta. Elimina la asignación para recuperarla."});
        return a.ToArray();
    }
    internal static readonly Trigger53[] Map53=Build53();
    static readonly string[] Triggers51=Map53.Select(t=>t.title).ToArray();
    internal static bool Mouse53(int i){return i>=11&&i<=22;}
    internal static int Signal53(ushort flags,short delta,bool guard){
        if((flags&64)!=0)return 11;
        if((flags&256)!=0)return 12;
        if(!guard)return -1;
        if((flags&1)!=0)return 13;
        if((flags&4)!=0)return 14;
        if((flags&16)!=0)return 15;
        if((flags&1024)!=0&&delta!=0)return delta>0?16:17;
        if((flags&2048)!=0&&delta!=0)return delta<0?18:19;
        return -1;
    }
    [DllImport("user32.dll",EntryPoint="GetRawInputDeviceInfoW")]
    static extern uint DeviceInfo53(IntPtr handle,uint command,byte[] data,ref uint length);
    static uint Product53(byte[] input){
        IntPtr device=IntPtr.Size==8?new IntPtr(BitConverter.ToInt64(input,8)):new IntPtr(BitConverter.ToInt32(input,8));
        uint len=512;
        byte[] buf=new byte[len*2];
        uint result=DeviceInfo53(device,0x20000007,buf,ref len);
        if(result==0||result>512)return 0;
        var match=System.Text.RegularExpressions.Regex.Match(System.Text.Encoding.Unicode.GetString(buf),@"VID_046D&PID_([0-9A-F]{4})",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        return match.Success?Convert.ToUInt32(match.Groups[1].Value,16):0;
    }
    uint receiver53;
    bool keys53;
    DateTime identify53;
    Action<int> detected53;
    bool Register53(ushort usage,bool on){
        return RegisterRawInputDevices(new[]{new MouseUsage51{page=1,usage=usage,flags=on?256u:1u,handle=on?Handle:IntPtr.Zero}},1,(uint)Marshal.SizeOf(typeof(MouseUsage51)));
    }
    void Listen53(IntPtr packet53){
        uint size=64,header=IntPtr.Size==8?24u:16u;
        var input=new byte[64];
        uint count=GetRawInputData(packet53,0x10000003,input,ref size,header);
        if(count>64||count<header+12)return;
        uint type=BitConverter.ToUInt32(input,0);
        if(type==1&&keys53){
            // Only the three factory side-button usages from the chosen mouse receiver.
            int vk=BitConverter.ToUInt16(input,(int)header+6);
            if(vk<49||vk>51||(BitConverter.ToUInt16(input,(int)header+2)&1)!=0)return;
            int id=71-vk;
            if(armed51.Contains(id)&&Product53(input)==receiver53)Run51(id);
            return;
        }
        if(type!=0)return;
        ushort flags=BitConverter.ToUInt16(input,(int)header+4);
        if(flags==0)return;
        if(detected53!=null&&DateTime.UtcNow<identify53){
            if((flags&16)!=0)detected53((int)Product53(input));
            return;
        }
        int code=Signal53(flags,BitConverter.ToInt16(input,(int)header+6),(GetAsyncKeyState(17)&GetAsyncKeyState(18)&0x8000)!=0);
        if(code>=0)Run51(code);
    }
}
