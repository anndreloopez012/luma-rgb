using System;
using System.IO;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using State159=Handheld159.State;

// A single queue owns the per-game TDP slot. Only state transitions enter the
// queue, never the paint loop or a continuous polling/write loop.
internal sealed class WattLease159 {
    internal sealed class Journal {
        // 'prior' is present only while handing the lease directly to a new
        // target. A power failure can happen on either side of the WMI call.
        public State159 original,applied,prior;
    }
    internal delegate bool Change(State159 before,int target,out State159 after);
    internal delegate bool Restore(State159 before,State159 original,out State159 after);
    readonly string file;
    readonly Func<State159> read;
    readonly Change write;
    readonly Restore restore;
    Journal owned;
    bool invalid;
    string desired=null;
    int revision;
    Task pending=Task.FromResult(0);
    internal volatile string status="";
    internal bool Busy{get{return !pending.IsCompleted;}}
    internal WattLease159(string folder,Func<State159> sample,Change set,Restore reset){
        file=Path.Combine(folder,"tdp-local159.json");read=sample;write=set;restore=reset;
        if(!File.Exists(file))return;
        try{
            if(new FileInfo(file).Length>4096||(File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException();
            owned=new JavaScriptSerializer().Deserialize<Journal>(File.ReadAllText(file));
            if(owned==null||!Handheld159.Valid(owned.original)||!SavedTarget(owned.applied)||
                owned.prior!=null&&!SavedTarget(owned.prior))throw new InvalidDataException();
        }catch{owned=null;invalid=true;status="Revisa el respaldo de energía.";}
    }
    static bool SavedTarget(State159 s){
        return Handheld159.Valid(s)&&s.mode==255&&s.watts<=s.max;
    }
    static bool Same(State159 now,State159 last){
        return last!=null&&now.model==last.model&&now.mode==last.mode&&now.watts==last.watts&&now.custom==last.custom;
    }
    State159 OwnedSetting(State159 now){
        if(owned==null)return null;
        return Same(now,owned.applied)?owned.applied:Same(now,owned.prior)?owned.prior:null;
    }
    void Forget(){
        File.Delete(file);owned=null;
    }
    bool Release(){
        if(owned==null)return true;
        var now=read();if(!now.supported){status="Restauración de TDP pendiente.";return false;}
        var last=OwnedSetting(now);
        if(last!=null){
            State159 result;
            if(!restore(last,owned.original,out result)){status="Revisa el TDP en Legion Space.";return false;}
        }else{
            status="Se conserva el cambio externo.";
        }
        Forget();return true;
    }
    internal void Transition(int watts,bool dc){
        if(invalid)return;
        try{
            status="";
            if(watts<0){Release();return;}
            var now=read();
            if(!Handheld159.Valid(now)||now.dc!=dc){
                status="TDP no disponible para esta fuente.";return;
            }
            var prior=OwnedSetting(now);
            if(owned!=null&&prior==null){
                Forget();status="Se conserva el cambio externo.";return;
            }
            if(watts<now.min||watts>now.max||prior==null&&now.custom>now.max){
                if(Release())status="TDP no disponible para esta fuente.";
                return;
            }
            if(now.mode==255&&now.watts==watts)return;
            // Never reapply a 30 W AC preset between two compatible targets
            // after unplugging. Keep the original solely for final restoration.
            var intent=new Journal{original=owned==null?now:owned.original,prior=prior,applied=new State159{model=now.model,dc=dc,handheld=true,
                supported=true,mode=255,watts=watts,custom=watts,min=now.min,max=now.max}};
            Smart115.Atomic(file,new JavaScriptSerializer().Serialize(intent));
            owned=intent;
            State159 after;
            if(!write(now,watts,out after)||!SavedTarget(after)||!Same(after,intent.applied)||after.dc!=dc){
                if(Release())status="El firmware no confirmó el TDP.";
                return;
            }
            owned.applied=after;owned.prior=null;
            if(prior!=null)Smart115.Atomic(file,new JavaScriptSerializer().Serialize(owned));
        }catch{status="Revisa la energía de la consola.";}
    }
    internal void Schedule(string key,int watts,bool battery){
        string next=watts<0?"off"+battery:key+"|"+watts+"|"+battery;
        if(desired==next)return;
        desired=next;
        int ticket=System.Threading.Interlocked.Increment(ref revision);
        if(!Busy&&owned==null&&watts<0&&!invalid){status="";return;}
        pending=pending.ContinueWith(t=>{
            if(ticket==System.Threading.Volatile.Read(ref revision))Transition(watts,battery);
        },TaskScheduler.Default);
    }
    internal void Stop(){
        if(!Busy&&owned!=null)desired=null; // one last retry after a failed release
        Schedule("",-1,false);
        try{pending.Wait(3500);}catch{}
    }
}

partial class Luz {
    WattLease159 wattLease159;
    static Smart115.Rule EnergyRule159(Smart115.Book book,string key,string title){
        if(book==null||!Smart115.ValidKey(key)||key.StartsWith("out-"))return null;
        var rule=Array.Find(book.rules,r=>r.key==key);
        if(rule!=null)return rule.Copy();
        var general=Smart115.Resolve(book,new[]{"all-games"});
        var draft=general!=null?general.Copy():new Smart115.Rule();
        draft.title=Name115(title);draft.key=key;return draft;
    }
    // Merge just these fields, preserving light, audio, controller and enabled flags.
    internal static Smart115.Book EnergyEdit159(Smart115.Book book,Smart115.Rule draft){
        if(draft==null||!draft.Valid()||draft.Device||book==null)return null;
        var target=EnergyRule159(book,draft.key,draft.title);
        if(target==null)return null;
        target.ac=draft.ac;target.dc=draft.dc;target.acWatts=draft.acWatts;target.dcWatts=draft.dcWatts;
        return book.With(target,false);
    }
}
