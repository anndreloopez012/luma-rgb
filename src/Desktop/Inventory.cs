using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Threading.Tasks;
using System.Windows.Forms;
using NAudio.CoreAudioApi;

partial class Luz
{
    internal class Item511
    {
        public string group, name, detail;
    }
    readonly object scanLock511 = new object();
    DateTime next511;
    Item511[] recent511 = new Item511[0];

    // Only display fields. Never send WMI objects, paths, IDs or serial numbers.
    static IEnumerable<Item511> Part511(string group,string table,string field,string detail,string filter)
    {
        var items=new List<Item511>();
        try{
            var options=new EnumerationOptions{Timeout=TimeSpan.FromSeconds(3),ReturnImmediately=true};
            using(var query=new ManagementObjectSearcher(new ManagementScope(@"root\cimv2"),
                new ObjectQuery("SELECT "+field+" FROM "+table+filter),options))
            using(var list=query.Get())
            foreach(ManagementObject obj in list)
            using(obj){
                string name=Convert.ToString(obj[field]).Trim();
                if(name.Length==0)name="Modelo sin identificar";
                items.Add(new Item511{group=group,name=name,detail=detail});
                if(items.Count==64)break;
            }
        }catch{items.Add(new Item511{group=group,name="Consulta no disponible",detail="Revisa el controlador en Windows"});}
        return items;
    }
    internal Item511[] Inventory511(bool includeAudio)
    {
        Item511[] current;
        lock(scanLock511){
            if(DateTime.UtcNow>=next511){
                var list=new List<Item511>();
                list.AddRange(Part511("Componentes","Win32_BaseBoard","Product","Placa base",""));
                list.AddRange(Part511("Componentes","Win32_Processor","Name","Procesador",""));
                list.AddRange(Part511("Componentes","Win32_VideoController","Name","Adaptador gráfico",""));
                list.AddRange(Part511("Componentes","Win32_PhysicalMemory","PartNumber","Módulo de memoria",""));
                list.AddRange(Part511("Componentes","Win32_DiskDrive","Model","Almacenamiento",""));
                list.AddRange(Part511("Componentes","Win32_NetworkAdapter","Name","Red"," WHERE PhysicalAdapter=True"));
                list.AddRange(Part511("Pantallas","Win32_DesktopMonitor","Name","Monitor",""));
                try{
                    foreach(var label in Inputs51())list.Add(new Item511{group="Entrada",name=label,detail="Interfaz HID · ajustes de Windows"});
                }catch{}
                list.AddRange(Part511("Otros USB","Win32_PnPEntity","Name","Detectado por Windows"," WHERE Present=True AND PNPDeviceID LIKE 'USB%' AND PNPClass <> 'Keyboard' AND PNPClass <> 'Mouse' AND PNPClass <> 'AudioEndpoint' AND PNPClass <> 'MEDIA'"));
                recent511=list.ToArray();next511=DateTime.UtcNow.AddSeconds(15);
            }
            current=recent511;
        }
        var result=new List<Item511>();
        foreach(var d in found){
            bool zoned=Motor.names.Contains(d.Name)&&d.Port==16842;
            string kind=zoned?"Zonas de Luma":d.Direct?(linked.Contains(d.Key)?"Sincronizado":"Vinculable en PC"):d.Manual?"Color manual en PC":"Solo detección";
            result.Add(new Item511{group="Iluminación",name=d.Name,detail=d.Count+" LED · "+kind});
        }
        if(ramLeds>0)result.Add(new Item511{group="Iluminación",name="Memoria RAM",detail=ramLeds+" LED · Zonas de Luma"});
        result.AddRange(current);
        if(includeAudio)try{
            using(var audio=new MMDeviceEnumerator())
            foreach(var flow in new[]{DataFlow.Render,DataFlow.Capture})
            foreach(var dev in audio.EnumerateAudioEndPoints(flow,DeviceState.Active))
            using(dev){
                string detail=flow==DataFlow.Render?"Salida":"Entrada";
                try{
                    var v=dev.AudioEndpointVolume;
                    detail+=" · "+(v.Mute?"Silencio":Math.Round(v.MasterVolumeLevelScalar*100)+" %");
                }catch{}
                result.Add(new Item511{group="Audio",name=dev.FriendlyName,detail=detail});
            }
        }catch{}
        return Collapse54(result);
    }
    internal static Item511[] Collapse54(IEnumerable<Item511> rows){
        return rows.GroupBy(r=>new {r.group,model=Model54(r.name)}).Select(q=>{
            string detail=string.Join("  /  ",q.Select(r=>r.detail).Distinct());
            return new Item511{group=q.Key.group,name=q.First().name,detail=detail+(q.Count()>1?"   ·   ×"+q.Count():"")};
        }).ToArray();
    }

    void ShowInventory511(Panel body)
    {
        var hint=Label51(body,"Consultando Windows…",8,4,580,28,14,false);
        Task.Run(()=>Inventory511(true)).ContinueWith(t=>{
            if(hint.IsDisposed||body.IsDisposed)return;
            if(t.IsFaulted){hint.Text="Inventario no disponible";return;}
            hint.Text=t.Result.Length+" referencias   ·   × indica cuántas entradas informa Windows";
            int y=41;
            foreach(var section in t.Result.GroupBy(x=>x.group)){
                Label51(body,section.Key,9,y,580,30,17,true).ForeColor=C(0xbaaaff);y+=38;
                foreach(var item in section){
                    int titleHeight=Height54(item.name,533,15,true);
                    int h=titleHeight+Height54(item.detail,533,13,false)+22;
                    var card51=Tile54(body,y,h,C(0x8274db));y+=h+9;
                    Mark53(card51,section.Key=="Audio"?0xe7f6:section.Key=="Iluminación"?0xe793:0xe7f4,(h-34)/2);
                    Text54(card51,item.name,60,8,533,15,true,System.Drawing.Color.White);
                    Text54(card51,item.detail,60,11+titleHeight,533,13,false,C(0xc0c6e8));
                }
            }
        },TaskScheduler.FromCurrentSynchronizationContext());
    }
}
