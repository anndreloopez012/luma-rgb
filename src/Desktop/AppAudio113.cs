using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;

// Read live WASAPI sessions, then ask Windows to persist the selected process's
// render preference. There is deliberately no system-wide reset/default API.
internal static class AppAudio113
{
    internal sealed class App
    {
        public string key, name, endpoint="", current="";
        // Indexed by Windows ERole: console=0, multimedia=1, communications=2.
        public string[] roles=new string[3];
        public bool active, supported;
        public int sessions;
    }
    internal sealed class Result
    {
        public bool ok, pending;
        public string message;
        internal Result(bool success, bool waiting, string text) { ok=success; pending=waiting; message=text; }
    }
    const string Token=@"\\?\SWD#MMDEVAPI#";
    const string Render="#{e6327cad-dcec-4949-ae8a-991e976a79d2}";
    const int FlowRender=0;

    [DllImport("combase.dll")] static extern int RoInitialize(int type);
    [DllImport("combase.dll")] static extern void RoUninitialize();
    [DllImport("combase.dll")] static extern int RoGetActivationFactory(IntPtr cls, ref Guid iid, out IntPtr factory);
    [DllImport("combase.dll",ExactSpelling=true,CharSet=CharSet.Unicode)]
    static extern int WindowsCreateString(string data,uint length,out IntPtr value);
    [DllImport("combase.dll")] static extern IntPtr WindowsGetStringRawBuffer(IntPtr value,out uint length);
    [DllImport("combase.dll")] static extern int WindowsDeleteString(IntPtr value);

    static IntPtr HString(string text)
    {
        if(String.IsNullOrEmpty(text))return IntPtr.Zero;
        IntPtr handle;
        Marshal.ThrowExceptionForHR(WindowsCreateString(text,(uint)text.Length,out handle));
        return handle;
    }

    // Internal WinRT interface; see docs/AUDIO-APPS-113.md. Use only the
    // two known IIDs. Each owns the same setters after IInspectable and 19
    // policy methods. Do not infer an ABI from the Windows version string.
    sealed class Policy : IDisposable
    {
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        delegate int SetRoute(IntPtr self, uint pid, int flow, int role, IntPtr device);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        delegate int GetRoute(IntPtr self, uint pid, int flow, int role, out IntPtr device);
        static readonly Guid[] Contracts={
            new Guid("ab3d4648-e242-459f-b02f-541c70306324"),
            new Guid("2a59116d-6c4f-45e0-a74f-707e3fef9258")
        };
        SetRoute put;
        GetRoute read;
        IntPtr instance;
        bool uninit;
        internal bool Supported { get {return instance!=IntPtr.Zero && put!=null && read!=null;} }
        internal Policy()
        {
            IntPtr cls=IntPtr.Zero;
            try{
                int hr=RoInitialize(1);
                if(hr<0 && hr!=unchecked((int)0x80010106))return; // Existing STA.
                uninit=hr>=0;
                cls=HString("Windows.Media.Internal.AudioPolicyConfig");
                foreach(var id in Contracts){
                    Guid iid=id;
                    if(RoGetActivationFactory(cls,ref iid,out instance)<0 || instance==IntPtr.Zero)continue;
                    IntPtr table=Marshal.ReadIntPtr(instance);
                    put=(SetRoute)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(table,25*IntPtr.Size),typeof(SetRoute));
                    read=(GetRoute)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(table,26*IntPtr.Size),typeof(GetRoute));
                    break;
                }
            }catch{Dispose();}
            finally{if(cls!=IntPtr.Zero)WindowsDeleteString(cls);}
        }
        internal bool TryRead(uint pid,int role,out string endpoint)
        {
            endpoint="";
            if(!Supported)return false;
            IntPtr value=IntPtr.Zero;
            try{
                int hr=read(instance,pid,FlowRender,role,out value);
                if(hr<0)return false;
                if(value==IntPtr.Zero)return true;
                uint len;
                IntPtr buffer=WindowsGetStringRawBuffer(value,out len);
                if(len==0)return true;
                if(len>32768 || buffer==IntPtr.Zero)return false;
                string text=Marshal.PtrToStringUni(buffer,(int)len);
                if(!text.StartsWith(Token,StringComparison.OrdinalIgnoreCase) || !text.EndsWith(Render,StringComparison.OrdinalIgnoreCase))return false;
                endpoint=text.Substring(Token.Length,text.Length-Token.Length-Render.Length);
                return true;
            }finally{if(value!=IntPtr.Zero)WindowsDeleteString(value);}
        }
        internal bool TrySet(uint pid,int role,string id)
        {
            if(!Supported)return false;
            IntPtr value=HString(id==""?"":Token+id+Render);
            try{return put(instance,pid,FlowRender,role,value)>=0;}
            finally{if(value!=IntPtr.Zero)WindowsDeleteString(value);}
        }
        public void Dispose()
        {
            if(instance!=IntPtr.Zero){Marshal.Release(instance);instance=IntPtr.Zero;}
            if(uninit){RoUninitialize();uninit=false;}
        }
    }
    [DllImport("kernel32.dll",SetLastError=true)] static extern Microsoft.Win32.SafeHandles.SafeProcessHandle
        OpenProcess(uint access,bool inherit,uint pid);
    [DllImport("kernel32.dll")] static extern bool ProcessIdToSessionId(uint pid,out uint id);
    [DllImport("kernel32.dll")] static extern bool GetExitCodeProcess(Microsoft.Win32.SafeHandles.SafeProcessHandle h,out uint code);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,EntryPoint="QueryFullProcessImageNameW",ExactSpelling=true)]
    static extern bool QueryImage(Microsoft.Win32.SafeHandles.SafeProcessHandle h,uint flags,StringBuilder path,ref uint count);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern int GetApplicationUserModelId(Microsoft.Win32.SafeHandles.SafeProcessHandle h,ref uint count,StringBuilder id);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern int GetPackageFamilyName(Microsoft.Win32.SafeHandles.SafeProcessHandle h,ref uint count,StringBuilder name);

    static readonly IEqualityComparer<string> Same=StringComparer.OrdinalIgnoreCase;
    static readonly object gate=new object();
    static readonly uint ownPid, ownSession;
    static readonly int[] Roles={1,0,2}; // Multimedia, console and communications (render only).
    const string Unavailable="Windows no admite el cambio de salida por programa en esta sesión.";
    static AppAudio113(){
        using(var p=Process.GetCurrentProcess()){ownPid=(uint)p.Id;ownSession=(uint)p.SessionId;}
    }

    internal static string KeyFor(string identity)
    {
        using(var hash=SHA256.Create()){
            byte[] bytes=hash.ComputeHash(Encoding.UTF8.GetBytes(identity.ToUpperInvariant()));
            return BitConverter.ToString(bytes).Replace("-","").ToLowerInvariant();
        }
    }
    static bool ValidKey(string value){
        return value!=null && value.Length==64 && value.All(c=>(c>='0'&&c<='9')||(c>='a'&&c<='f')||(c>='A'&&c<='F'));
    }
    // Retain the least-privileged handle only for this scan. A PID must
    // never be serialized, used as a profile key or reused across scans.
    sealed class Owner : IDisposable
    {
        internal uint pid;
        internal string key, name;
        Microsoft.Win32.SafeHandles.SafeProcessHandle handle;
        internal bool Live {
            get{
                uint exit;
                return handle!=null&&!handle.IsInvalid&&!handle.IsClosed&&GetExitCodeProcess(handle,out exit)&&exit==259;
            }
        }
        internal static Owner Find(uint pid){
            uint session;
            if(pid==0||pid==ownPid||!ProcessIdToSessionId(pid,out session)||session!=ownSession)return null;
            var owner=new Owner{pid=pid};
            try{
                owner.handle=OpenProcess(0x1000,false,pid); // PROCESS_QUERY_LIMITED_INFORMATION
                if(!owner.Live)return null;
                uint n=32768;
                var buf=new StringBuilder((int)n);
                if(!QueryImage(owner.handle,0,buf,ref n))return null;
                string image=buf.ToString(), stem=Path.GetFileNameWithoutExtension(image);
                if(String.IsNullOrWhiteSpace(stem))return null;
                string identity="win32:"+image;
                uint length=512;
                var package=new StringBuilder((int)length);
                if(GetPackageFamilyName(owner.handle,ref length,package)==0&&package.Length!=0){
                    uint capacity=512;
                    var id=new StringBuilder((int)capacity);
                    identity=GetApplicationUserModelId(owner.handle,ref capacity,id)==0 && id.Length>0
                        ? "app:"+id.ToString() : "package:"+package.ToString()+"!"+stem;
                }
                owner.name=stem;
                owner.key=KeyFor(identity);
                return owner;
            }finally{if(owner.key==null)owner.Dispose();}
        }
        public void Dispose(){if(handle!=null)handle.Dispose();}
    }
    sealed class Group
    {
        internal readonly App item=new App();
        internal readonly List<Owner> owners=new List<Owner>();
        internal void Add(Owner app,string endpoint,bool active)
        {
            if(!owners.Contains(app))owners.Add(app);
            item.key=app.key;
            item.name=app.name;
            if(item.sessions==0||(active&&!item.active))item.current=endpoint;
            item.active|=active;
            item.sessions++;
        }
    }
    sealed class Scan : IDisposable
    {
        internal readonly Dictionary<string,Group> groups=new Dictionary<string,Group>(Same);
        internal readonly Dictionary<string,string> outputs=new Dictionary<string,string>(Same);
        readonly Dictionary<uint,Owner> owners=new Dictionary<uint,Owner>();
        internal void Capture()
        {
            using(var devices=new MMDeviceEnumerator()){
                foreach(var dev in devices.EnumerateAudioEndPoints(DataFlow.Render,DeviceState.Active)){
                    using(dev){
                        try{
                            string endpoint=dev.ID;
                            outputs[endpoint]=endpoint;
                            var sessions=dev.AudioSessionManager.Sessions;
                            for(int i=0;i<sessions.Count;i++){
                                try{
                                    using(var control=sessions[i]){
                                        var state=control.State;
                                        if(state==AudioSessionState.AudioSessionStateExpired||control.IsSystemSoundsSession)continue;
                                        uint pid=control.GetProcessID;
                                        Owner app;
                                        if(!owners.TryGetValue(pid,out app))owners[pid]=app=Owner.Find(pid);
                                        if(app==null||!app.Live)continue;
                                        Group group;
                                        if(!groups.TryGetValue(app.key,out group))groups[app.key]=group=new Group();
                                        group.Add(app,endpoint,state==AudioSessionState.AudioSessionStateActive);
                                    }
                                }catch(COMException){}catch(ArgumentException){}catch(InvalidOperationException){}
                            }
                        }catch(COMException){}catch(InvalidOperationException){}
                    }
                }
            }
        }
        public void Dispose(){foreach(var app in owners.Values)if(app!=null)app.Dispose();}
    }
    // A verified preference can differ from the live session: a player that
    // opens an explicit device may keep it until playback is restarted.
    internal static App[] List()
    {
        lock(gate){
            try{
                using(var scan=new Scan())
                using(var policy=new Policy()){
                    scan.Capture();
                    var result=new List<App>();
                    foreach(var group in scan.groups.Values){
                        var app=group.item;
                        if(policy.Supported)foreach(var owner in group.owners){
                            if(!owner.Live)continue;
                            if(!Roles.All(r=>policy.TryRead(owner.pid,r,out app.roles[r])))continue;
                            app.endpoint=app.roles[1];app.supported=true;break;
                        }
                        result.Add(app);
                    }
                    foreach(var duplicate in result.GroupBy(a=>a.name,Same).Where(g=>g.Count()>1))
                        foreach(var app in duplicate)app.name+=" · "+app.key.Substring(0,5);
                    return result.OrderByDescending(a=>a.active).ThenBy(a=>a.name,StringComparer.CurrentCultureIgnoreCase).ToArray();
                }
            }catch{return new App[0];}
        }
    }
    sealed class Change
    {
        internal Owner owner;
        internal string before, after;
        internal int role;
    }
    static bool Restore(Policy policy,List<Change> applied)
    {
        bool restored=true;
        for(int i=applied.Count-1;i>=0;i--){
            var c=applied[i];
            try{
                string now;
                if(!c.owner.Live||!policy.TryRead(c.owner.pid,c.role,out now)){restored=false;continue;}
                if(Same.Equals(now,c.before))continue;
                // Never overwrite an unrelated edit from the Windows mixer.
                if(!Same.Equals(now,c.after)||!policy.TrySet(c.owner.pid,c.role,c.before)||
                   !policy.TryRead(c.owner.pid,c.role,out now)||!Same.Equals(now,c.before))restored=false;
            }catch{restored=false;}
        }
        return restored;
    }
    static Result ApplyVerified(Policy policy, Scan scan, Dictionary<string,string[]> routes)
    {
        var plan=new List<Change>();
        bool absent=false, disconnected=false;
        foreach(var pair in routes){
            Group group;
            if(!scan.groups.TryGetValue(pair.Key,out group)){absent=true;continue;}
            if(pair.Value.Any(v=>v.Length!=0&&!scan.outputs.ContainsKey(v))){disconnected=true;continue;}
            foreach(var owner in group.owners){
                if(!owner.Live){absent=true;continue;}
                foreach(int role in Roles){
                    string original,endpoint=pair.Value[role];
                    if(endpoint.Length!=0)endpoint=scan.outputs[endpoint];
                    if(!policy.TryRead(owner.pid,role,out original))
                        return new Result(false,false,"Windows no permite consultar la salida de "+owner.name+".");
                    if(!Same.Equals(original,endpoint))
                        plan.Add(new Change{owner=owner,role=role,before=original,after=endpoint});
                }
            }
        }
        var applied=new List<Change>();
        try{
            foreach(var c in plan){
                string current;
                if(!c.owner.Live||!policy.TryRead(c.owner.pid,c.role,out current))throw new InvalidOperationException();
                // Another PID of this application can share its OS policy.
                if(Same.Equals(current,c.after))continue;
                if(!Same.Equals(current,c.before))throw new InvalidOperationException();
                applied.Add(c);
                if(!policy.TrySet(c.owner.pid,c.role,c.after))throw new InvalidOperationException();
            }
            foreach(var c in plan){
                string found;
                if(!c.owner.Live||!policy.TryRead(c.owner.pid,c.role,out found)||!Same.Equals(found,c.after))
                    throw new InvalidOperationException();
            }
        }catch{
            bool reset=Restore(policy,applied);
            return new Result(false,false,reset?"No se pudo confirmar el cambio. Se conservaron las preferencias anteriores.":
                "Windows no confirmó todas las salidas. Revisa el mezclador de volumen.");
        }
        if(absent||disconnected)return new Result(true,true,disconnected?
            "Se aplicará al reconectar la salida de audio.":"Se aplicará cuando el programa vuelva a emitir sonido.");
        return new Result(true,false,"Preferencias de audio verificadas.");
    }

    internal static Result Apply(string key,string endpoint)
    {
        if(!ValidKey(key))return new Result(false,false,"Selecciona una aplicación disponible.");
        return ApplyProfile(new Dictionary<string,string>{{key,endpoint}});
    }
    internal static Result ApplyProfile(IDictionary<string,string> routes)
    {
        if(routes==null||routes.Count>256)return new Result(false,false,"El perfil de aplicaciones no es válido.");
        var allRoles=new Dictionary<string,string[]>(StringComparer.Ordinal);
        foreach(var r in routes){
            if(!ValidKey(r.Key)||allRoles.ContainsKey(r.Key))return new Result(false,false,"El perfil de aplicaciones no es válido.");
            allRoles.Add(r.Key,new[]{r.Value,r.Value,r.Value});
        }
        return RestoreProfile(allRoles);
    }
    internal static Result RestoreProfile(IDictionary<string,string[]> routes)
    {
        if(routes==null||routes.Count>256)return new Result(false,false,"El perfil de aplicaciones no es válido.");
        if(routes.Count==0)return new Result(true,false,"Sin preferencias de aplicaciones.");
        lock(gate){
            try{
                var copy=new Dictionary<string,string[]>(Same);
                foreach(var r in routes){
                    if(!ValidKey(r.Key)||r.Value==null||r.Value.Length!=3||copy.ContainsKey(r.Key)||
                        r.Value.Any(v=>v==null||v.Length>1024||v.Any(Char.IsControl)))
                        return new Result(false,false,"Revisa las aplicaciones y las salidas del perfil.");
                    copy.Add(r.Key,(string[])r.Value.Clone());
                }
                using(var policy=new Policy())
                using(var scan=new Scan()){
                    if(!policy.Supported)return new Result(false,false,Unavailable);
                    scan.Capture();
                    return ApplyVerified(policy,scan,copy);
                }
            }catch{return new Result(false,false,Unavailable);}
        }
    }
}
