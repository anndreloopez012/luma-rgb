using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Threading;
using System.Text;
using System.Security.Cryptography;
using System.Web.Script.Serialization;

// Routing lives in the desktop process. Game Bar sends a profile token only.
// No endpoint path, executable or policy command is ever accepted from the widget.
internal sealed class AudioProfiles113 : IDisposable {
    internal sealed class Rule {
        public string key="",name="",target=""; public string[] roles;
    }
    internal sealed class Scene {
        public string id="",name="",main="";
        public string[] targets=new string[0];
        public bool rememberLevels;
        public Dictionary<string,int> levels=new Dictionary<string,int>();
        public Rule[] rules=new Rule[0];
        public Dsp115.Settings dsp=new Dsp115.Settings();
        public Scene Copy(){
            return new Scene{id=id,name=name,main=main,targets=targets.ToArray(),dsp=dsp.Copy(),
                rememberLevels=rememberLevels,levels=new Dictionary<string,int>(levels),
                rules=rules.Select(a=>new Rule{key=a.key,name=a.name,target=a.target,roles=a.roles}).ToArray()};
        }
    }
    internal sealed class Store {
        public Scene[] saved=new Scene[0];
        public string active="system",restore="",restoreConsole="",lastManual=null;
        public Rule[] defaults=new Rule[0];
    }
    internal sealed class View {
        internal MirrorAudio113.Endpoint[] outputs=new MirrorAudio113.Endpoint[0];
        internal AppAudio113.App[] apps=new AppAudio113.App[0];
        internal Scene[] profiles=new Scene[0];
        internal string active="system",message="Buscando dispositivos…";
        internal int playing;
        internal Dsp115.Link[] links=new Dsp115.Link[0];
        internal bool warning;
    }
    readonly string file,folder;
    readonly MirrorAudio113 mirror=new MirrorAudio113();
    readonly Thread thread;
    readonly AutoResetEvent wake=new AutoResetEvent(false);
    readonly object gate=new object();
    volatile bool stop,busy,visible;
    volatile string manual="system";
    long revision;
    internal long ManualRevision {get{return Interlocked.Read(ref revision);}}
    internal string LastSelection {get{return manual;}}
    volatile View view=new View();
    Action next;
    readonly Dictionary<string,Fader183> faders=new Dictionary<string,Fader183>();
    Store store=new Store();
    MirrorAudio113.Endpoint[] outputs=new MirrorAudio113.Endpoint[0];
    AppAudio113.App[] apps=new AppAudio113.App[0];
    string lastConfig="",lastPayload="",message="",routeWarning="",levelWarning="";
    long lastRead=DateTime.UtcNow.Ticks,writeAt;
    bool pending,warning;
    string missingMain="";
    internal View Snapshot {get{return view;}}
    internal bool Busy {get{return busy;}}
    internal bool Visible {set{visible=value;if(value)wake.Set();}}
    static string Clean(string s,int n){
        if(String.IsNullOrWhiteSpace(s))return "";
        s=new string(s.Where(c=>!Char.IsControl(c)).ToArray()).Trim();
        if(s.Length<=n)return s;
        return s.Substring(0,Char.IsHighSurrogate(s[n-1])?n-1:n);
    }
    internal static bool Physical(string name){
        string n=(name??"").ToUpperInvariant();
        return !new[]{"STEAM STREAMING","VIRTUAL","VOICEMEETER","VOICE MEETER","SONAR","CABLE INPUT","CABLE OUTPUT","VB-AUDIO","REMOTE AUDIO","STREAMING MICROPHONE"}.Any(n.Contains);
    }
    internal static string ShortName(string name){
        string label=Clean(name,120);
        int at=label.IndexOf(" (",StringComparison.Ordinal);
        if(at>0){
            string first=label.Substring(0,at),type=first.ToLowerInvariant();
            if(new[]{"speakers","altavoces","auriculares","headphones","headset","audífonos","digital audio","audio digital"}.Contains(type)){
                string dev=label.Substring(at+2).TrimEnd(')').Replace("(R)","").Replace("(TM)","");
                if(dev.Length>1)label=dev;
            }else label=first;
        }
        return label.Length<=21?label:Clean(label,20)+"…";
    }
    static string Hash(string id){
        using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(id)),0,12).Replace("-","").ToLowerInvariant();
    }
    internal static string Default(MirrorAudio113.Endpoint[] list){
        var first=list.FirstOrDefault(d=>d.Default);
        return first!=null?first.Id:"";
    }
    internal static Scene[] Choices(Store data,MirrorAudio113.Endpoint[] list){
        var named=new List<Scene>();
        named.Add(new Scene{id="system",name="Normal",main=data.restore??""});
        var physical=list.Where(o=>Physical(o.Name)).OrderBy(o=>o.Name).ThenBy(o=>o.Id).ToArray();
        var primary=physical.FirstOrDefault(d=>d.Id==data.restore)??physical.FirstOrDefault(d=>d.Default)??physical.FirstOrDefault();
        if(physical.Length>1)named.Add(new Scene{id="all",name="Todas",main=primary.Id,targets=physical.Where(d=>d.Id!=primary.Id).Select(d=>d.Id).ToArray()});
        named.AddRange(data.saved);
        foreach(var d in physical){
            string name=ShortName(d.Name); int k=1;
            string pretty=name;
            while(named.Any(p=>String.Equals(p.name,pretty,StringComparison.OrdinalIgnoreCase)))pretty=name+" "+(++k);
            named.Add(new Scene{id="o"+Hash(d.Id),name=pretty,main=d.Id});
        }
        return named.ToArray();
    }
    internal static bool Custom(string id){Guid token;return Guid.TryParseExact(id,"N",out token);}
    static bool ValidRule(Rule r){
        return r!=null&&!String.IsNullOrEmpty(r.key)&&r.key.Length<=128&&r.name!=null&&r.name.Length<=128&&r.target!=null&&r.target.Length<512&&
            (r.roles==null||r.roles.Length==3&&r.roles.All(t=>t!=null&&t.Length<512));
    }
    internal static bool Valid(Scene s){
        return s!=null&&s.dsp!=null&&s.dsp.Valid()&&Custom(s.id)&&!String.IsNullOrWhiteSpace(s.name)&&s.name==Clean(s.name,24)&&
            s.main!=null&&s.main.Length<512&&s.targets!=null&&s.targets.Length<=64&&
            s.targets.All(t=>!String.IsNullOrEmpty(t)&&t!=s.main&&t.Length<512)&&s.targets.Distinct().Count()==s.targets.Length&&
            s.levels!=null&&(s.rememberLevels||s.levels.Count==0)&&s.levels.Count<=65&&
            s.levels.All(p=>p.Value>=0&&p.Value<=100&&p.Key!=""&&(p.Key==s.main||s.targets.Contains(p.Key)))&&
            s.rules!=null&&s.rules.Length<=128&&s.rules.All(ValidRule)&&s.rules.Select(r=>r.key).Distinct().Count()==s.rules.Length;
    }
    static void Atomic(string path,string text){
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            File.WriteAllText(tmp,text,new UTF8Encoding(false));
            if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    internal static Store Decode119(string text){
        var data=new JavaScriptSerializer{RecursionLimit=16}.Deserialize<Store>(text);
        if(data==null||data.active==null||data.restore==null||data.restoreConsole==null||data.saved==null||data.saved.Length>24||!data.saved.All(Valid)||data.defaults==null||!data.defaults.All(ValidRule))throw new InvalidDataException();
        return data;
    }
    void Read(){
        var info=new FileInfo(file);
        if(!info.Exists)return;
        if(info.Length>1048576||(info.Attributes&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException();
        var data=Decode119(File.ReadAllText(file));
        store=data;manual=String.IsNullOrEmpty(data.lastManual)?data.active:data.lastManual;
    }
    void Save(){Atomic(file,new JavaScriptSerializer().Serialize(store));}
    internal AudioProfiles113(string file,string folder){
        this.file=file;this.folder=folder;
        thread=new Thread(Run){IsBackground=true,Name="Luma · Audio"};
        thread.SetApartmentState(ApartmentState.MTA);thread.Start();
    }
    bool Queue(Action action){
        lock(gate){if(stop||busy)return false;busy=true;next=action;}
        wake.Set();return true;
    }
    internal void Refresh(){wake.Set();}
    // Compress a drag into one write per device and worker pass. A succession
    // of relative steps must still clamp at either boundary before reversing.
    sealed class Fader183 {
        int lo,hi=100,shift;
        bool? silent;
        bool flip,hasVolume;
        static int Limit(int n){return Math.Min(100,Math.Max(0,n));}
        internal void Set(int n){lo=hi=n;shift=0;hasVolume=true;}
        internal void Step(int n){
            lo=Limit(lo+n);hi=Limit(hi+n);shift=lo==hi?0:shift+n;hasVolume=true;
        }
        internal void Silence(bool value){silent=value;flip=false;}
        internal void Flip(){flip=!flip;}
        internal bool Apply(string id){
            Func<int,int> level=null;
            Func<bool,bool> mute=null;
            if(hasVolume)level=n=>Math.Max(lo,Math.Min(hi,n+shift));
            if(silent.HasValue||flip)mute=m=>(silent??m)^flip;
            return level==null&&mute==null||MirrorAudio113.ChangeLevel(id,level,mute);
        }
    }
    bool Fader(string id,Action<Fader183> edit){
        if(String.IsNullOrEmpty(id)||!view.outputs.Any(d=>d.Id==id&&d.Volume>=0))return false;
        lock(gate){
            if(stop)return false;
            Fader183 f;
            if(!faders.TryGetValue(id,out f))faders.Add(id,f=new Fader183());
            edit(f);wake.Set();return true;
        }
    }
    internal bool SetVolume(string id,int percent){return percent>=0&&percent<=100&&Fader(id,f=>f.Set(percent));}
    internal bool AdjustVolume(string id,int delta){return delta>=-100&&delta<=100&&Fader(id,f=>f.Step(delta));}
    internal bool SetMuted(string id,bool muted){return Fader(id,f=>f.Silence(muted));}
    internal bool ToggleMuted(string id){return Fader(id,f=>f.Flip());}
    internal void Select(string id){Queue(()=>Activate(id,null));}
    internal bool SelectAutomatic(string id){
        var state=view;
        if(!state.profiles.Any(s=>s.id==id&&(id=="system"||s.main==""||state.outputs.Any(o=>o.Id==s.main))))return false;
        return Queue(()=>Activate(id,null,true));
    }
    internal void Commit(Scene edited){
        Scene copy=edited.Copy();
        Queue(()=>Activate(copy.id,copy));
    }
    internal void Delete(string id){
        Queue(()=>{
            if(!Custom(id)||!store.saved.Any(s=>s.id==id))return;
            if(store.active==id){Notice("Activa otro perfil antes de quitar este.",true);return;}
            var old=store.saved;
            store.saved=old.Where(s=>s.id!=id).ToArray();
            var previous=store.lastManual;
            if(manual==id)store.lastManual="system";
            try{Save();}catch{store.saved=old;store.lastManual=previous;throw;}
            if(manual==id)manual="system";
            Notice("Perfil eliminado.",false);
        });
    }
    void Notice(string msg,bool error){message=msg;warning=error;missingMain="";levelWarning="";}
    bool Known(string endpoint){return endpoint==""||outputs.Any(e=>e.Id==endpoint);}
    void Scan(){
        outputs=MirrorAudio113.Enumerate()??new MirrorAudio113.Endpoint[0];
        if(visible||store.defaults.Length>0||busy||pending||Custom(store.active))apps=AppAudio113.List()??new AppAudio113.App[0];
    }
    Scene Find(string id){return Choices(store,outputs).FirstOrDefault(p=>p.id==id);}
    internal static Dictionary<string,string[]> Routes(IEnumerable<Rule> original,Scene selected){
        var values=new Dictionary<string,string[]>(StringComparer.OrdinalIgnoreCase);
        foreach(var binding in original)values[binding.key]=binding.roles??new[]{binding.target,binding.target,binding.target};
        if(selected!=null)foreach(var binding in selected.rules)
            if(values.ContainsKey(binding.key))values[binding.key]=new[]{binding.target,binding.target,binding.target};
        return values;
    }
    Rule[] Capture(IEnumerable<Rule> old,Scene target){
        var baseline=old.ToList();
        if(target!=null)foreach(var rule in target.rules){
            var app=apps.FirstOrDefault(a=>a.key==rule.key);
            if(app!=null&&app.supported&&!baseline.Any(b=>b.key==rule.key)){
                baseline.Add(new Rule{key=rule.key,name=rule.name,target=app.endpoint??"",roles=app.roles.ToArray()});
            }
        }
        return baseline.ToArray();
    }
    void ConfigureMirror(Scene profile){
        var list=profile==null?new string[0]:profile.targets.Where(Known).Where(s=>s!=profile.main).Distinct().ToArray();
        string signature=list.Length==0?"":profile.main+"|"+String.Join("|",list)+"|"+profile.dsp.Signature(list);
        if(signature==lastConfig)return;
        if(list.Length==0)mirror.Stop();else mirror.Apply(profile.main,list,profile.dsp);
        lastConfig=signature;
    }
    void ApplyRoutes(Scene selected,bool switching){
        store.defaults=Capture(store.defaults,selected);
        var rules=Routes(store.defaults,selected);
        routeWarning="";pending=false;
        if(selected!=null&&selected.rules.Any(r=>!rules.ContainsKey(r.key))){pending=true;routeWarning="Abre el programa para aplicar su salida.";}
        if(rules.Count==0)return;
        var todo=rules.Where(kv=>kv.Value.All(Known)).ToDictionary(kv=>kv.Key,kv=>kv.Value);
        if(todo.Count!=rules.Count){pending=true;routeWarning="Hay una salida de programa desconectada.";}
        foreach(var id in todo.Keys.ToArray()){
            var live=apps.FirstOrDefault(a=>a.key==id&&a.supported);
            if(live==null){todo.Remove(id);pending=true;routeWarning="Se aplicará cuando el programa vuelva a emitir sonido.";}
        }
        bool confirmed=true;
        if(todo.Count>0){
            var result=AppAudio113.RestoreProfile(todo);
            confirmed=result.ok&&!result.pending;pending|=!confirmed;
            if(!result.ok&&switching&&!result.pending)throw new InvalidOperationException(result.message);
            if(!result.ok||result.pending)routeWarning=Clean(result.message,128);
        }
        // An app which left this profile is restored once. Stop managing it
        // afterwards, so later changes in the Windows mixer are respected.
        string[] managed=selected==null?new string[0]:selected.rules.Select(r=>r.key).ToArray();
        if(confirmed)store.defaults=store.defaults.Where(r=>managed.Contains(r.key)||!todo.ContainsKey(r.key)).ToArray();
    }
    void Activate(string id,Scene edited,bool automatic=false){
        var target=edited??Find(id);
        if(target==null){Notice("Ese perfil ya no está disponible.",true);return;}
        if(edited!=null){
            // A deliberate save captures only the outputs in this mix.
            // Retain an unplugged target's existing value until deselected.
            var prior=store.saved.FirstOrDefault(p=>p.id==id);
            edited.levels.Clear();
            if(edited.rememberLevels&&edited.targets!=null){
                foreach(var channel in edited.targets.Concat(new[]{edited.main})){
                    if(String.IsNullOrEmpty(channel))continue;
                    var output=outputs.FirstOrDefault(d=>d.Id==channel);
                    int saved;
                    if(output!=null&&output.Volume>=0)edited.levels[channel]=output.Volume;
                    else if(prior!=null&&prior.levels.TryGetValue(channel,out saved))edited.levels[channel]=saved;
                }
            }
        }
        if(edited!=null&&(!Valid(edited)||store.saved.Length>=24&&!store.saved.Any(p=>p.id==id))){
            Notice("Usa un nombre de hasta 24 caracteres. El límite es de 24 perfiles.",true);return;
        }
        if(edited!=null&&Choices(store,outputs).Any(p=>p.id!=id&&String.Equals(p.name,edited.name,StringComparison.OrdinalIgnoreCase))){
            Notice("Ese nombre ya se usa en otro perfil.",true);return;
        }
        if(!Known(target.main)&&id!="system"){Notice("La salida principal no está conectada.",true);missingMain=target.main;return;}
        string original=Default(outputs);
        if(id=="system"&&!Known(target.main))target.main="";
        var old=store;var previous=Find(old.active);
        var baseline=Capture(old.defaults,target);
        var console=outputs.FirstOrDefault(d=>d.Console);
        string priorConsole=console==null?original:console.Id;
        var nextStore=new Store{saved=old.saved,active=id,lastManual=automatic?manual:id,restore=id=="system"?"":old.active=="system"?original:old.restore,restoreConsole=id=="system"?"":old.active=="system"?priorConsole:old.restoreConsole,defaults=baseline};
        if(edited!=null)nextStore.saved=old.saved.Where(p=>p.id!=id).Concat(new[]{edited}).ToArray();
        bool changed=false;
        var lowered=new Dictionary<string,int>();
        try{
            // Apply quieter levels before the first sample can be sent to
            // a newly selected speaker. Automation may only lower volume.
            if(edited==null&&target.rememberLevels)foreach(var pair in target.levels){
                if(!Known(pair.Key))continue;
                if(!MirrorAudio113.ChangeLevel(pair.Key,n=>{
                    if(pair.Value<n)lowered[pair.Key]=n;
                    return Math.Min(n,pair.Value);
                },null))throw new InvalidOperationException("No se pudo ajustar el volumen de una salida.");
            }
            string right=id=="system"&&old.restoreConsole!=""&&Known(old.restoreConsole)?old.restoreConsole:target.main;
            if(target.main!=""&&(target.main!=original||right!=priorConsole)){
                ConfigureMirror(null);
                if(!(right==target.main?MirrorAudio113.SetDefault(target.main):MirrorAudio113.RestoreDefault(target.main,right)))throw new InvalidOperationException("Windows no pudo cambiar la salida. Revisa el dispositivo.");
                changed=true;
            }
            store=nextStore;
            ApplyRoutes(target,true);
            ConfigureMirror(target);
            Save();
            if(!automatic){manual=id;Interlocked.Increment(ref revision);}
            Notice(target.name+" activo",false);
            // Only a direct selection of a saved profile can raise levels.
            // Reconciliation, startup and hotplug never replay saved gains.
            if(!automatic&&edited==null&&target.rememberLevels)foreach(var pair in target.levels){
                if(Known(pair.Key)&&!lowered.ContainsKey(pair.Key)&&
                   !MirrorAudio113.ChangeLevel(pair.Key,n=>pair.Value,null))
                    Notice("Perfil activo. No se pudo ajustar el volumen de una salida.",true);
            }
        }catch(Exception ex){
            store=old;
            try{
                ConfigureMirror(null);
                if(changed&&original!="")MirrorAudio113.RestoreDefault(original,priorConsole);
                if(baseline.Length>0)AppAudio113.RestoreProfile(Routes(baseline,previous));
                ConfigureMirror(previous);
                foreach(var pair in lowered)
                    MirrorAudio113.ChangeLevel(pair.Key,n=>n==target.levels[pair.Key]?pair.Value:n,null);
            }catch{}
            Notice(ex is InvalidOperationException?Clean(ex.Message,130):"No se pudo activar el perfil. Revisa la configuración de Windows.",true);
        }
    }

    internal static bool Command(string text,ref long last,long now,out string token){
        token="";
        if(text==null||text.Length>95)return false;
        var parts=text.Trim().Split(' ');
        long sent;
        if(parts.Length!=2||!Int64.TryParse(parts[0],out sent)||sent<=last||sent<now-12*TimeSpan.TicksPerSecond||
           sent>now+3*TimeSpan.TicksPerSecond||!System.Text.RegularExpressions.Regex.IsMatch(parts[1],@"\A(system|all|o[a-f0-9]{24}|[a-f0-9]{32})\z"))return false;
        last=sent;token=parts[1];return true;
    }
    internal static string Encode(View snapshot){
        var lines=new List<string>{"1\t"+snapshot.active+"\t"+(snapshot.warning?"!":"+")+"\t"+snapshot.playing};
        foreach(var p in snapshot.profiles){
            string label=p.id=="system"?"Seguir Windows":p.id=="all"?"Salidas físicas":
                p.targets.Length>0?(p.targets.Length+1)+" salidas":p.rules.Length>0?p.rules.Length+" apps":Custom(p.id)?"Perfil guardado":"Solo esta salida";
            lines.Add(p.id+"\t"+Clean(p.name,24)+"\t"+label+"\t"+(p.id=="system"||p.main==""||snapshot.outputs.Any(d=>d.Id==p.main)?"1":"0"));
        }
        return String.Join("\n",lines);
    }
    void Share(){
        if(String.IsNullOrEmpty(folder)||!Directory.Exists(folder))return;
        var now=DateTime.UtcNow.Ticks;
        try{
            string text=Encode(view);
            if(text!=lastPayload||now-writeAt>12*TimeSpan.TicksPerSecond){
                Atomic(Path.Combine(folder,"audio113.txt"),text);lastPayload=text;writeAt=now;
            }
            var command=new FileInfo(Path.Combine(folder,"audio-select113.txt"));
            string id;
            if(!busy&&command.Exists&&command.Length<=95&&(command.Attributes&FileAttributes.ReparsePoint)==0&&
               command.LastWriteTimeUtc.Ticks>=lastRead-TimeSpan.TicksPerSecond&&
               Command(File.ReadAllText(command.FullName),ref lastRead,now,out id)&&Find(id)!=null)Select(id);
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    void Reconcile(){
        if(missingMain!=""&&Known(missingMain))Notice("",false);
        var scene=Find(store.active);
        if(scene==null&&store.active=="all"){
            // Devices may be unplugged during playback. Keep the preference
            // and resume a fresh stream if a second physical device returns.
            ConfigureMirror(null);routeWarning="Conecta otra salida para escuchar en ambas.";return;
        }
        if(scene==null||!Known(scene.main)){
            ConfigureMirror(null);routeWarning="La salida del perfil está desconectada.";return;
        }
        if(scene.id!="system"&&scene.main!=""&&scene.main!=Default(outputs)){
            ConfigureMirror(null);routeWarning="Windows cambió de salida. Activa el perfil para recuperarlo.";return;
        }
        routeWarning="";
        ConfigureMirror(scene);
        if(store.defaults.Length>0||scene.rules.Length>0){
            var before=store.defaults;
            ApplyRoutes(scene,false);
            if(!before.SequenceEqual(store.defaults))Save();
        }
        if(scene.targets.Any(id=>!Known(id)))routeWarning="Una salida está desconectada. Se recuperará al volver.";
    }
    void SnapshotNow(){
        string text=warning?message:levelWarning!=""?levelWarning:routeWarning!=""?routeWarning:lastConfig!=""?mirror.Status:message;
        view=new View{outputs=outputs,apps=apps,profiles=Choices(store,outputs),active=store.active,
            message=text,warning=warning||levelWarning!=""||routeWarning!=""||lastConfig!=""&&!mirror.Running,playing=mirror.ActiveCount,links=mirror.Links};
    }
    void Run(){
        try{
            try{Read();}catch{Notice("No se pudo leer el archivo de perfiles.",true);}
            DateTime refresh=DateTime.MinValue;
            while(!stop){
                Action job;
                KeyValuePair<string,Fader183>[] edits=null;
                lock(gate){
                    job=next;next=null;
                    if(faders.Count>0){edits=faders.ToArray();faders.Clear();}
                }
                try{
                    bool failed=false;
                    if(edits!=null)foreach(var pair in edits)if(!pair.Value.Apply(pair.Key))failed=true;
                    bool scan=job!=null||DateTime.UtcNow>=refresh;
                    if(scan){
                        Scan();
                        if(job!=null){job();Scan();}
                        else Reconcile();
                        refresh=DateTime.UtcNow.AddSeconds(visible?2:store.active=="system"&&!pending?12:5);
                    }else if(edits!=null)outputs=MirrorAudio113.Enumerate()??new MirrorAudio113.Endpoint[0];
                    if(edits!=null)levelWarning=failed?"No se pudo ajustar el volumen. Revisa la conexión de la salida.":"";
                    if(scan||edits!=null||lastConfig!="")SnapshotNow();
                    Share();
                }catch(Exception){Notice("No se pudo consultar el audio de Windows.",true);SnapshotNow();refresh=DateTime.UtcNow.AddSeconds(5);}
                finally{if(job!=null)busy=false;}
                if(wake.WaitOne(430)){lock(gate){if(faders.Count==0)refresh=DateTime.MinValue;}}
            }
        }finally{try{mirror.Dispose();}catch{}}
    }
    public void Dispose(){lock(gate){if(stop)return;stop=true;wake.Set();}if(thread.Join(2400))wake.Dispose();}
}

partial class Luz {
    AudioProfiles113 audioHub113;
    void BeginAudio113(){
        if(audioHub113!=null)return;
        audioHub113=new AudioProfiles113(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "LumaPC","Audio","profiles113.json"),edition110.Has("widgets")?wd:null);
    }
}
