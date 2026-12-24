using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

// Local, interactive calls only. Neither the mobile API nor the profile
// scheduler can change radios. Windows owns pairing and all credentials.
internal static class Radios159 {
    internal sealed class Snapshot {
        internal bool present,on,canToggle,limited;
        internal string status="Sin detectar",detail="",message="";
        internal Network[] networks=new Network[0];
        internal string[] paired=new string[0];
        internal Snapshot Note(string text){message=text;return this;}
    }
    internal sealed class Network {
        internal readonly string name,profile;
        internal readonly Guid adapter;
        internal readonly int quality;
        internal readonly bool connected;
        internal Network(Guid device,string raw,int strength,bool active){
            adapter=device;profile=raw;name=Display(raw);quality=Math.Max(0,Math.Min(100,strength));connected=active;
        }
    }

    // Device names are untrusted local text. Keep the real case-sensitive
    // Windows profile separate from the human-readable label.
    internal static string Display(string raw){
        return new string((raw??"").Select(c=>Char.IsControl(c)||Char.GetUnicodeCategory(c)==UnicodeCategory.Format||
            c=='\u2028'||c=='\u2029'?' ':c).ToArray()).Trim();
    }
    internal static Snapshot State(string[] states){
        bool present=states.Length!=0,enabled=states.Contains("On"),switchable=enabled||states.Contains("Off");
        string title=!present?"Sin adaptador":!switchable?"No disponible":enabled?"Activado":"Desactivado";
        return new Snapshot{present=present,on=enabled,canToggle=switchable,status=title,
            detail=!present?"Windows no detecta esta radio.":!switchable?"Revisa el adaptador o el modo avión.":""};
    }

    // Resolve WinRT in the installed .NET Framework. No Windows SDK, native
    // DLL downloads or PowerShell process is required on the target PC.
    static Type Win(string name){
        return Type.GetType(name+", "+name.Substring(0,name.LastIndexOf('.'))+", ContentType=WindowsRuntime",true);
    }
    static async Task<object> Operation(MethodInfo method,object target,int timeout,params object[] args){
        var extensions=Type.GetType("System.WindowsRuntimeSystemExtensions, System.Runtime.WindowsRuntime, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089",true);
        var asTask=extensions.GetMethods().Single(m=>m.Name=="AsTask"&&m.IsGenericMethodDefinition&&
            m.GetParameters().Length==1&&m.GetParameters()[0].ParameterType.Name=="IAsyncOperation`1");
        var convert=asTask.MakeGenericMethod(method.ReturnType.GetGenericArguments()[0]);
        var task=(Task)convert.Invoke(null,new object[]{method.Invoke(target,args)});
        if(await Task.WhenAny(task,Task.Delay(timeout)).ConfigureAwait(false)!=task)throw new TimeoutException();
        await task.ConfigureAwait(false);
        return convert.ReturnType.GetProperty("Result").GetValue(task,null);
    }
    static Type Radio{get{return Win("Windows.Devices.Radios.Radio");}}
    static string Property(object item,string key){return Convert.ToString(item.GetType().GetProperty(key).GetValue(item,null));}
    static object[] List(bool wifi){
        var list=(IEnumerable)Operation(Radio.GetMethod("GetRadiosAsync"),null,4500).GetAwaiter().GetResult();
        return list.Cast<object>().Where(item=>Property(item,"Kind")== (wifi?"WiFi":"Bluetooth")).ToArray();
    }
    static string[] Paired(){
        var info=Win("Windows.Devices.Enumeration.DeviceInformation");
        var find=info.GetMethod("FindAllAsync",new[]{typeof(string)});
        var requests=new[]{"BluetoothDevice","BluetoothLEDevice"}.Select(kind=>{
            string selector=(string)Win("Windows.Devices.Bluetooth."+kind)
                .GetMethod("GetDeviceSelectorFromPairingState").Invoke(null,new object[]{true});
            return Operation(find,null,4500,selector);
        }).ToArray();
        var groups=Task.WhenAll(requests).GetAwaiter().GetResult();
        return groups.Cast<IEnumerable>().SelectMany(g=>g.Cast<object>()).Select(d=>Display(Property(d,"Name")))
            .Where(s=>s.Length>0).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(s=>s,StringComparer.CurrentCultureIgnoreCase).ToArray();
    }

    // Both Read overloads and Connect run on background threads. The simple
    // overview must not enumerate WLAN networks or trigger a location dialog.
    internal static Snapshot Read(bool wifi){return Read(wifi,true);}
    internal static Snapshot Read(bool wifi,bool details){
        Snapshot state;
        try{state=State(List(wifi).Select(item=>Property(item,"State")).ToArray());}
        catch{return new Snapshot{limited=true,status="Sin lectura",detail="Comprueba la radio en Windows."};}
        if(!details||!state.on)return state;
        try{
            if(wifi){
                using(var session=new Wlan())state.networks=session.Saved();
                var current=state.networks.FirstOrDefault(n=>n.connected);
                state.detail=current!=null?current.name+" · "+current.quality+" %":
                    state.networks.Length>0?"Elige una red guardada.":"Sin redes guardadas al alcance.";
            }else{
                state.paired=Paired();
                state.detail=state.paired.Length==0?"Sin dispositivos vinculados.":state.paired.Length==1?"1 dispositivo vinculado":state.paired.Length+" dispositivos vinculados";
            }
        }catch(UnauthorizedAccessException){
            state.limited=true;
            state.detail=wifi?"Windows requiere permiso de ubicación.":"Revisa los permisos de Bluetooth.";
        }catch{
            state.limited=true;
            state.detail=wifi?"Consulta las redes en Windows.":"Consulta los dispositivos en Windows.";
        }
        return state;
    }

    static readonly SemaphoreSlim changing=new SemaphoreSlim(1,1);
    // The first statement that may ask for permission runs on the caller's
    // interactive UI thread. It is only reached after the user's explicit tap.
    internal static async Task<Snapshot> Set(bool wifi,bool on){
        if(!changing.Wait(0))return await Task.Run(()=>Read(wifi,false).Note("Espera al cambio anterior."));
        try{
            string permission=Convert.ToString(await Operation(Radio.GetMethod("RequestAccessAsync"),null,60000).ConfigureAwait(false));
            if(permission!="Allowed")return await Task.Run(()=>Read(wifi,false).Note("Windows no permitió el cambio."));
            return await Task.Run(()=>Apply(wifi,on)).ConfigureAwait(false);
        }catch{return new Snapshot{limited=true,status="Sin lectura",message="Comprueba el estado en Windows."};}
        finally{changing.Release();}
    }
    static Snapshot Apply(bool wifi,bool on){
        var apply=Radio.GetMethod("SetStateAsync");
        string target=on?"On":"Off";
        object value=Enum.Parse(apply.GetParameters()[0].ParameterType,target);
        var radios=List(wifi);
        if(radios.Length==0)return Read(wifi,false).Note("No hay un adaptador disponible.");
        foreach(var radio in radios){
            if(Property(radio,"State")!=(on?"Off":"On"))continue;
            var result=Operation(apply,radio,5500,value).GetAwaiter().GetResult();
            if(Convert.ToString(result)!="Allowed")return Read(wifi,false).Note("Windows no permitió el cambio.");
        }
        // Allowed means accepted, not applied. Check every controllable radio.
        for(int n=0;n<20;n++){
            if(Matches(radios.Select(r=>Property(r,"State")).ToArray(),on))break;
            Thread.Sleep(150);
        }
        var now=List(wifi).Select(r=>Property(r,"State")).ToArray();
        var state=Read(wifi,true);
        return state.Note(Matches(now,on)&&state.present&&state.on==on?state.status:"Windows no confirmó el cambio.");
    }
    internal static bool Matches(string[] states,bool on){
        string target=on?"On":"Off";
        return states.Contains(target)&&states.All(s=>s==target||s=="Disabled");
    }

    internal static Network[] Visible(IEnumerable<Network> raw){
        return raw.Where(n=>n!=null&&n.name.Length>0&&n.adapter!=Guid.Empty)
            .OrderByDescending(n=>n.connected).ThenByDescending(n=>n.quality)
            .ThenBy(n=>n.name,StringComparer.CurrentCultureIgnoreCase)
            .GroupBy(n=>n.profile,StringComparer.Ordinal).Select(group=>group.First()).ToArray();
    }
    internal static Network Find(IEnumerable<Network> list,Network chosen){
        return chosen==null?null:list.FirstOrDefault(n=>n.adapter==chosen.adapter&&n.profile==chosen.profile);
    }
    internal static Snapshot Connect(Network chosen){
        if(!changing.Wait(0))return Read(true,false).Note("Espera al cambio anterior.");
        try{
            using(var session=new Wlan()){
                // Recheck after the picker. Never silently switch adapter,
                // substitute a similar SSID or construct a temporary profile.
                Network current=Find(session.Saved(),chosen);
                if(current==null)return Read(true).Note("Red no disponible.");
                if(!current.connected){
                    session.Join(current);
                    for(int n=0;n<16;n++){
                        Thread.Sleep(500);
                        var found=Find(session.Saved(),current);
                        if(found!=null&&found.connected)break;
                    }
                }
                var state=Read(true);
                var verified=Find(state.networks,current);
                return state.Note(verified!=null&&verified.connected?"Conectado a "+current.name:"Conexión sin confirmar.");
            }
        }catch(UnauthorizedAccessException){return Read(true,false).Note("Windows no autorizó el acceso.");}
        catch{return Read(true,false).Note("Revisa la red en Windows.");}
        finally{changing.Release();}
    }

    // wlanapi.h. Use the cached list rather than frequent active scans.
    // WlanGetAvailableNetworkList can require location consent on Windows 11.
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode,Pack=4)]
    internal struct Adapter {
        internal Guid id;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=256)]internal string description;
        internal int state;
    }
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode,Pack=4)]
    internal struct Available {
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=256)]internal string profile;
        internal uint ssidBytes;
        [MarshalAs(UnmanagedType.ByValArray,SizeConst=32)]internal byte[] ssid;
        internal int bssType,number,connectable,reason,phyCount;
        [MarshalAs(UnmanagedType.ByValArray,SizeConst=8)]internal int[] phys;
        internal int more,quality,secured,auth,cipher,flags,reserved;
        internal Network Entry(Guid id){
            bool active=(flags&1)!=0;
            return (flags&2)!=0&&bssType==1&&(connectable!=0||active)&&!String.IsNullOrWhiteSpace(profile)?
                new Network(id,profile,quality,active):null;
        }
    }
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    internal struct Connection {
        internal int mode;
        [MarshalAs(UnmanagedType.LPWStr)]internal string profile;
        internal IntPtr ssid,bssids;
        internal int bssType,flags;
    }
    sealed class Wlan:IDisposable {
        [DllImport("wlanapi.dll")]static extern uint WlanOpenHandle(uint version,IntPtr reserved,out uint negotiated,out IntPtr handle);
        [DllImport("wlanapi.dll")]static extern uint WlanCloseHandle(IntPtr handle,IntPtr reserved);
        [DllImport("wlanapi.dll")]static extern uint WlanEnumInterfaces(IntPtr handle,IntPtr reserved,out IntPtr result);
        [DllImport("wlanapi.dll")]static extern uint WlanGetAvailableNetworkList(IntPtr handle,ref Guid id,uint flags,IntPtr reserved,out IntPtr result);
        [DllImport("wlanapi.dll")]static extern uint WlanConnect(IntPtr handle,ref Guid id,ref Connection options,IntPtr reserved);
        [DllImport("wlanapi.dll")]static extern void WlanFreeMemory(IntPtr data);
        IntPtr handle;
        static void Check(uint status){
            if(status==5)throw new UnauthorizedAccessException();
            if(status!=0)throw new InvalidOperationException();
        }
        internal Wlan(){
            uint negotiated;
            Check(WlanOpenHandle(2,IntPtr.Zero,out negotiated,out handle));
        }
        static T[] Rows<T>(IntPtr list,int cap) where T:struct{
            if(list==IntPtr.Zero)return new T[0];
            try{
                int count=Marshal.ReadInt32(list);
                if(count<0||count>cap)throw new InvalidOperationException();
                var rows=new T[count];
                int size=Marshal.SizeOf(typeof(T));
                for(int i=0;i<count;i++)rows[i]=(T)Marshal.PtrToStructure(IntPtr.Add(list,8+i*size),typeof(T));
                return rows;
            }finally{WlanFreeMemory(list);}
        }
        internal Network[] Saved(){
            IntPtr result;
            Check(WlanEnumInterfaces(handle,IntPtr.Zero,out result));
            var networks=new List<Network>();
            foreach(var adapter in Rows<Adapter>(result,128)){
                Guid id=adapter.id;
                if(adapter.state==0||id==Guid.Empty)continue;
                uint status=WlanGetAvailableNetworkList(handle,ref id,0,IntPtr.Zero,out result);
                if(status==0x80342002)continue; // ERROR_NDIS_DOT11_POWER_STATE_INVALID
                Check(status);
                foreach(var candidate in Rows<Available>(result,4096))networks.Add(candidate.Entry(id));
            }
            return Visible(networks);
        }
        internal void Join(Network choice){
            Guid id=choice.adapter;
            var options=new Connection{mode=0,profile=choice.profile,bssType=1};
            Check(WlanConnect(handle,ref id,ref options,IntPtr.Zero));
        }
        public void Dispose(){
            if(handle!=IntPtr.Zero){WlanCloseHandle(handle,IntPtr.Zero);handle=IntPtr.Zero;}
        }
    }
}
