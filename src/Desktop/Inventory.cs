using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using NAudio.CoreAudioApi;

partial class Luz
{
    internal class Item511
    {
        public string group, name, detail;
        internal bool BoundMouse;
    }
    // A prior pairing identifies the intended profile. A generic LIGHTSPEED
    // receiver alone never enables model-specific bindings or lighting.
    internal bool BoundG60466{
        get{
            var cached=inventory66.Cached;
            return receiver53!=0&&cached!=null&&cached.Any(d=>d.BoundMouse);
        }
    }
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
    // Windows groups the interfaces of a composite receiver by ContainerId.
    // Local grouping keys and paths are discarded before publishing Item511.
    [StructLayout(LayoutKind.Sequential)]
    struct DevKey66{public Guid fmt;public int pid;}
    [DllImport("cfgmgr32.dll",EntryPoint="CM_Locate_DevNodeW",CharSet=CharSet.Unicode)]
    static extern int Locate66(out uint node,string id,int flags);
    [DllImport("cfgmgr32.dll",EntryPoint="CM_Get_DevNode_PropertyW")]
    static extern int Property66(uint node,ref DevKey66 key,out uint type,byte[] data,ref uint size,int flags);
    [DllImport("cfgmgr32.dll",EntryPoint="CM_Get_Parent")]
    static extern int Parent66(out uint parent,uint node,int flags);
    [DllImport("cfgmgr32.dll",EntryPoint="CM_Get_Device_IDW",CharSet=CharSet.Unicode)]
    static extern int NodeName66(uint node,StringBuilder name,int size,int flags);
    internal sealed class Interface66
    {
        internal string Container,Kind,Label,Product;
        internal bool Usb,Controller;
        internal uint LogitechMouse;
    }
    static bool Inspect66(Interface66 part,string id)
    {
        uint node;
        if(Locate66(out node,id,0)!=0)return false; // removed during the query
        var key=new DevKey66{fmt=new Guid("8c7ed206-3f8a-4827-b3ab-ae9e1faefc6c"),pid=2};
        var bytes=new byte[16];
        uint type,len=16;
        if(Property66(node,ref key,out type,bytes,ref len,0)==0&&type==13&&len==16){
            var container=new Guid(bytes);
            // The local computer's container can include unrelated devices.
            if(container!=Guid.Empty&&container!=new Guid("00000000-0000-0000-FFFF-FFFFFFFFFFFF"))
                part.Container=container.ToString("N");
        }
        key=new DevKey66{fmt=new Guid("540b947e-8b40-45bc-a8a2-6a0b894cbda2"),pid=4};
        bytes=new byte[1024];len=(uint)bytes.Length;
        if(Property66(node,ref key,out type,bytes,ref len,0)==0&&type==18&&len>=2&&len<=bytes.Length)
            part.Product=Encoding.Unicode.GetString(bytes,0,(int)len).TrimEnd('\0').Trim();
        // Ignore the emulated Xbox and DS4 targets of the controller bridge.
        var path=new StringBuilder(260);
        for(int i=0;i<6;i++){
            uint parent;
            if(Parent66(out parent,node,0)!=0||NodeName66(parent,path,path.Capacity,0)!=0)break;
            string ancestor=path.ToString().ToUpperInvariant();
            if(ancestor.Contains("VIGEMBUS")||ancestor.Contains("VIBESHINE")||ancestor.Contains("VIRTUALGAMEPAD"))return false;
            if(ancestor.StartsWith("PCI\\")||ancestor.StartsWith("ACPI\\")||ancestor.StartsWith("HTREE\\"))break;
            node=parent;
        }
        return true;
    }
    internal static uint LogitechMouse66(string id,string kind)
    {
        if(kind!="Mouse")return 0;
        var m=System.Text.RegularExpressions.Regex.Match(id,@"^HID\\VID_046D&PID_([0-9A-F]{4})(?:&|\\)",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        return m.Success?Convert.ToUInt32(m.Groups[1].Value,16):0;
    }
    internal static IEnumerable<Item511> GroupInterfaces66(IEnumerable<Interface66> parts,uint receiver=0)
    {
        var groups=parts.GroupBy(d=>d.Container,StringComparer.OrdinalIgnoreCase).ToArray();
        var matches=groups.Where(g=>receiver!=0&&g.Any(d=>d.LogitechMouse==receiver)).ToArray();
        foreach(var group in groups){
            var roles=new List<string>();
            if(group.Any(d=>d.Controller))roles.Add("Mando");
            if(group.Any(d=>d.Kind=="Keyboard"))roles.Add("Teclado");
            if(group.Any(d=>d.Kind=="Mouse"))roles.Add("Ratón");
            if(roles.Count==0&&!group.Any(d=>d.Usb&&d.Kind!="MEDIA"&&d.Kind!="AudioEndpoint"))continue;
            var first=group.OrderByDescending(d=>d.Usb).ToList();
            string name=first.Select(d=>d.Product).FirstOrDefault(n=>!string.IsNullOrWhiteSpace(n))
                ??first.Select(d=>d.Label).FirstOrDefault(n=>!string.IsNullOrWhiteSpace(n))??"Modelo sin identificar";
            bool paired=matches.Length==1&&matches[0]==group&&first.Any(d=>d.Usb&&
                ((d.Product??"").IndexOf("LIGHTSPEED",StringComparison.OrdinalIgnoreCase)>=0||
                (d.Product??"").IndexOf("G604",StringComparison.OrdinalIgnoreCase)>=0));
            if(paired&&name.IndexOf("Logitech",StringComparison.OrdinalIgnoreCase)<0)name="Logitech "+name;
            yield return new Item511{
                group=roles.Count==0?"Otros USB":"Entrada",name=name,BoundMouse=paired,
                detail=roles.Count==0?"Detectado por Windows":string.Join(" · ",roles)+
                    (paired?"   /   Perfil G604 vinculado":"   /   Configuración en Windows")
            };
        }
    }
    internal static bool GameHid66(string[] hardware,string[] compatible)
    {
        // Windows can put the HID usage tags in either property. Only the
        // classification leaves this function, not the underlying identifiers.
        return (hardware??new string[0]).Concat(compatible??new string[0]).Any(t=>
            string.Equals(t,"HID_DEVICE_SYSTEM_GAME",StringComparison.OrdinalIgnoreCase)||
            string.Equals(t,"HID_DEVICE_UP:0001_U:0004",StringComparison.OrdinalIgnoreCase)||
            string.Equals(t,"HID_DEVICE_UP:0001_U:0005",StringComparison.OrdinalIgnoreCase));
    }
    static IEnumerable<Item511> Usb66()
    {
        var interfaces=new List<Interface66>();
        var options=new EnumerationOptions{Timeout=TimeSpan.FromSeconds(3),ReturnImmediately=true};
        const string sql="SELECT Name,PNPClass,PNPDeviceID,HardwareID,CompatibleID FROM Win32_PnPEntity WHERE Present=True AND "+
            "(PNPDeviceID LIKE 'USB%' OR PNPClass='Keyboard' OR PNPClass='Mouse' OR PNPClass='HIDClass')";
        using(var query=new ManagementObjectSearcher(new ManagementScope(@"root\cimv2"),new ObjectQuery(sql),options))
        using(var list=query.Get())
        foreach(ManagementObject entry in list)
        using(entry){
            string id=Convert.ToString(entry["PNPDeviceID"]);
            if(id.Length==0||id.StartsWith(@"USB\ROOT_HUB",StringComparison.OrdinalIgnoreCase))continue;
            var part=new Interface66{Container=id,Label=Convert.ToString(entry["Name"]).Trim(),
                Usb=id.StartsWith(@"USB\",StringComparison.OrdinalIgnoreCase),
                Kind=Convert.ToString(entry["PNPClass"]),
                Controller=GameHid66(entry["HardwareID"] as string[],entry["CompatibleID"] as string[])};
            if(!part.Usb&&!part.Controller&&part.Kind=="HIDClass")continue;
            part.LogitechMouse=LogitechMouse66(id,part.Kind);
            if(Inspect66(part,id))interfaces.Add(part);
            if(interfaces.Count>=512)break;
        }
        uint receiver=0;
        try{
            using(var settings=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(key))
                if(settings!=null)receiver=(uint)(int)settings.GetValue("MouseReceiver53",0);
        }catch{/* A missing preference never hides the Windows input devices. */}
        return GroupInterfaces66(interfaces,receiver).OrderBy(d=>d.group).ThenBy(d=>d.name);
    }
    static Item511[] ScanInventory66()
    {
        var list=new List<Item511>();
        list.AddRange(Part511("Componentes","Win32_BaseBoard","Product","Placa base",""));
        list.AddRange(Part511("Componentes","Win32_Processor","Name","Procesador",""));
        list.AddRange(Part511("Componentes","Win32_VideoController","Name","Adaptador gráfico",""));
        list.AddRange(Part511("Componentes","Win32_PhysicalMemory","PartNumber","Módulo de memoria",""));
        list.AddRange(Part511("Componentes","Win32_DiskDrive","Model","Almacenamiento",""));
        list.AddRange(Part511("Componentes","Win32_NetworkAdapter","Name","Red"," WHERE PhysicalAdapter=True"));
        list.AddRange(Part511("Pantallas","Win32_DesktopMonitor","Name","Monitor",""));
        try{list.AddRange(Usb66());}
        catch{list.Add(new Item511{group="Otros USB",name="Consulta no disponible",detail="Actualiza el inventario para volver a consultar Windows."});}
        return list.ToArray();
    }
    internal Item511[] Inventory511(bool includeAudio)
    {
        Item511[] current=inventory66.Read();
        var result=new List<Item511>();
        foreach(var d in found){
            string capability=Motor.Capability66(d);
            string kind=capability=="direct"&&linked.Contains(d.Key)?"Sincronizado":Motor.Label66(d);
            result.Add(new Item511{group=capability=="config"?"Configuración":"Iluminación",name=d.Name,
                detail=capability=="config"?kind:d.Count+" LED · "+kind});
        }
        if(SeparateRam51&&ramLeds>0)result.Add(new Item511{group="Iluminación",name="Memoria RAM",detail=ramLeds+" LED · Zonas de Luma"});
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
        var poll=new Timer{Interval=420};
        int seen=-1;string rgb=null,rendered=null;bool busy=false;
        Action update=async ()=>{
            if(busy||hint.IsDisposed||body.IsDisposed)return;
            string signature=RgbSignature66();
            if(seen==InventoryVersion66&&rgb==signature)return;
            busy=true;
            try{
                seen=InventoryVersion66;rgb=signature;
                var items=await Task.Run(()=>Inventory511(true));
                if(hint.IsDisposed||body.IsDisposed)return;
                var key=string.Join("\n",items.Select(i=>i.group+"\t"+i.name+"\t"+i.detail));
                if(key==rendered)return;
                rendered=key;
                var scroll=body.AutoScrollPosition;
                body.SuspendLayout();
                try{
                    body.AutoScrollPosition=System.Drawing.Point.Empty;
                    foreach(var old in body.Controls.Cast<Control>().Where(c=>c!=hint).ToArray())old.Dispose();
                    hint.Text=items.Length+" referencias   ·   Actualización automática   ·   × indica entradas agrupadas";
                    int y=41;
                    foreach(var section in items.GroupBy(x=>x.group)){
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
                }finally{
                    body.ResumeLayout(true);
                    body.AutoScrollPosition=new System.Drawing.Point(-scroll.X,-scroll.Y);
                }
            }catch{if(!hint.IsDisposed)hint.Text="Inventario no disponible. Pulsa Actualizar.";}
            finally{busy=false;}
        };
        hint.Disposed+=delegate{poll.Dispose();};
        poll.Tick+=delegate{if(body.Visible)update();};
        poll.Start();update();
    }
}
