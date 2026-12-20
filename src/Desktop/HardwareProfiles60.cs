using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

partial class Motor
{
    // DEVICE_TYPE_* in OpenRGB's RGBControllerInterface.h. Location is only
    // used to sort modules, never to identify a device or to address hardware.
    internal const int Memory60=1,Gpu60=2,Cooler60=3,Strip60=4,Keyboard60=5,Mouse60=6,Case60=15;
    internal readonly Accessory[] Slots60=new Accessory[7];
    internal static int Category60(Accessory d){
        if(d.Type60==Memory60)return 3;
        if(d.Type60==Gpu60)return 0;
        if(d.Type60==Cooler60)return 1;
        if(d.Type60==Case60)return 2;
        if(d.Type60==Strip60){
            if(Regex.IsMatch(d.Name,@"\b(Kraken|AIO|Liquid Cooler)\b",RegexOptions.IgnoreCase))return 1;
            if(Regex.IsMatch(d.Name,@"\b(Smart Device|Fan|Fans|Chassis|Case)\b",RegexOptions.IgnoreCase))return 2;
        }
        return -1;
    }
    internal void Configure60(bool ramOnly,bool separate,string[] links){
        // A linked accessory retains its individual LED map. A second
        // controller of the same class stays available in Peripherals.
        foreach(var d in Devices.Where(a=>a.Direct && a.Count>0 && a.Count<=512 &&
            a.Port== (ramOnly?16843:16842) && !links.Contains(a.Key))
            .OrderBy(a=>a.Location60,StringComparer.OrdinalIgnoreCase).ThenBy(a=>a.Id)){
            int slot=Category60(d);
            if(slot<0||ramOnly&&slot!=3||!ramOnly&&separate&&slot==3)continue;
            if(slot==3)while(slot<7&&Slots60[slot]!=null)slot++;
            if(slot>=7||Slots60[slot]!=null)continue;
            Slots60[slot]=d;
            ids[slot]=d.Id;
            leds[slot]=d.Count;
            d.Zoned60=true;
            d.Direct=false;
        }
    }
    internal static int Zone60(int device,int led,int count,bool special){
        if(device==0)return 0;
        if(device>=3)return device+5;
        if(special){
            if(device==1)return led<24?1+led/8:led<32?4:5;
            return led<10?6:7;
        }
        int segments=Math.Min(count,device==1?5:2);
        return (device==1?1:6)+led*segments/Math.Max(1,count);
    }
    internal bool Special60(int i){
        var d=Slots60[i];
        return d!=null&&((i==1&&d.Count==33&&d.Name.IndexOf("Kraken X3",StringComparison.OrdinalIgnoreCase)>=0)||
            (i==2&&d.Count==16&&d.Name.IndexOf("Smart Device V2",StringComparison.OrdinalIgnoreCase)>=0));
    }
}

partial class Luz
{
    volatile int[] memoryCounts60=new int[4];
    static string[] ZoneNames60(){
        return new[]{"Gráfica","Refrigeración · 1","Refrigeración · 2","Refrigeración · 3","Refrigeración · 4","Refrigeración · 5",
            "Gabinete · 1","Gabinete · 2","RAM · 1","RAM · 2","RAM · 3","RAM · 4"};
    }
    internal static string ShortModel60(string name,int length){
        string label=Regex.Replace(name??"", @"\s+", " ").Trim();
        return label.Length<=length?label:label.Substring(0,length-1).TrimEnd()+"…";
    }
    void Profiles60(Motor m,bool memory){
        var labels=(string[])zones.Clone();
        if(!memory){
            var defaults60=ZoneNames60();
            Array.Copy(defaults60,labels,8);
            for(int i=0;i<3;i++){
                var d=m.Slots60[i];model[i]=d==null?"":ShortModel60(d.Name,20);
                if(d==null)continue;
                if(i==0){labels[0]=ShortModel60(d.Name,31);continue;}
                bool special=m.Special60(i);
                for(int first=0;first<d.Count;){
                    int z=Motor.Zone60(i,first,d.Count,special),end=first+1;
                    while(end<d.Count&&Motor.Zone60(i,end,d.Count,special)==z)end++;
                    string part=special&&z==4?"Aro":special&&z==5?"Logotipo":"LED "+(first+1)+(end==first+1?"":"–"+end);
                    labels[z]=(i==1?(special?"Kraken":"Refrigeración"):"Gabinete")+" · "+part;
                    first=end;
                }
            }
        }
        if(memory||!SeparateRam51){
            var slots=m==null?new Motor.Accessory[4]:m.Slots60.Skip(3).ToArray();
            var counts60=slots.Select(x=>x==null?0:x.Count).ToArray();
            for(int i=0;i<4;i++)labels[i+8]="RAM "+(i+1)+(slots[i]==null?"":" · "+ShortModel60(slots[i].Name,21));
            int modules=counts60.Count(n=>n>0);
            model[3]=modules+(modules==1?" módulo":" módulos")+" · "+counts60.Sum()+" LED";
            memoryCounts60=counts60;
            ramLeds=counts60.Sum();
        }
        zones=labels;
    }
    // Use Windows' active layout for OEM punctuation, letters and international
    // keys. The registered virtual-key number is unchanged when a label changes.
    [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="MapVirtualKeyW")]
    static extern uint Legend60(uint key,uint mode);
    static string KeyLegend60(int code,string fallback){
        if(code<186||code>226)return fallback;
        try{
            uint ch=Legend60((uint)code,2)&0xffff;
            if(ch>32&&!char.IsControl((char)ch)&&!char.IsSurrogate((char)ch))return ((char)ch).ToString();
        }catch{}
        return fallback;
    }
    internal static bool IsG60460(Motor.Accessory[] devices){
        return devices.Any(d=>d.Type60==Motor.Mouse60&&Regex.IsMatch(d.Name??"",@"\bG604\b",RegexOptions.IgnoreCase));
    }
    bool G60460 {get{return SpecialReady53||IsG60460(found)||BoundG60466;}}
    static string MouseLabel60(int id,bool g604){
        if(!g604&&id==11)return "X1";
        if(!g604&&id==12)return "X2";
        return Map53[id].label;
    }
    static string MouseTitle60(int id,bool g604){
        return !g604&&id==11?"Ratón · X1 · Atrás":!g604&&id==12?"Ratón · X2 · Adelante":Map53[id].title;
    }
    string Keyboard60(){
        var boards=found.Where(d=>d.Type60==Motor.Keyboard60).Select(d=>d.Name).Distinct().ToArray();
        string layout;
        try{layout=InputLanguage.CurrentInputLanguage.Culture.Name.ToUpperInvariant();}catch{layout="Windows";}
        return (boards.Length==1?ShortModel60(boards[0],26):boards.Length>1?boards.Length+" teclados RGB":"Teclado de Windows")+" · "+layout;
    }
}
