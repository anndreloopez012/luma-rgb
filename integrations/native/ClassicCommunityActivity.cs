using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Threading;
using Friend=NativeCommunity160.Friend;
using Result=NativeCommunity160.Result;

// Monitoring is session-only, starts after explicit opt-in and is tied to the
// Steam account that opted in. No friend, status or ID is written to disk.
internal sealed class ClassicActivity {
    readonly DispatcherTimer timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(75)};
    readonly Dictionary<string,Friend> previous=new Dictionary<string,Friend>();
    readonly Action<string> alert;
    readonly Action<Result> update;
    bool busy;
    uint owner;
    int generation;
    internal bool On{get{return timer.IsEnabled;}}
    internal ClassicActivity(Action<string> alert,Action<Result> update){
        this.alert=alert;this.update=update;
        timer.Tick+=delegate{Poll();};
    }
    internal bool Start(){
        if(On)return true;
        owner=NativeCommunity160.ActiveSteam();
        if(owner==0)return false;
        previous.Clear();generation++;timer.Start();Poll();return true;
    }
    internal void Stop(){
        timer.Stop();generation++;owner=0;previous.Clear();
    }
    async void Poll(){
        if(!On||busy)return;
        busy=true;
        int current=generation;uint account=owner;
        try{
            var state=await Task.Run(()=>NativeCommunity160.PollSteam(account));
            if(generation!=current)return;
            if(account!=NativeCommunity160.ActiveSteam()){
                Stop();update(new Result());alert("Se cerró la sesión de Steam. Avisos desactivados.");return;
            }
            var social=await Task.Run(()=>NativeCommunity160.Social());
            if(current!=generation)return;
            if(account!=NativeCommunity160.ActiveSteam()){
                Stop();update(new Result());alert("Cambió la cuenta de Steam. Avisos desactivados.");return;
            }
            // Never keep a stale green indicator or synthesize a reconnection
            // after an unavailable, private or incomplete public snapshot.
            if(state==null||state.Length==0){
                previous.Clear();update(social);return;
            }
            string[] changes=Compare(previous,state);
            update(social);
            if(changes.Length>0)alert(changes.Length==1?changes[0]:changes[0]+"   ·   +"+(changes.Length-1)+" cambios en Steam");
        }catch{}finally{busy=false;}
    }
    static string[] Compare(Dictionary<string,Friend> seen,Friend[] now){
        var list=new List<string>();
        var known=new HashSet<string>();
        foreach(var contact in now){
            if(String.IsNullOrWhiteSpace(contact.state))continue;
            Friend old;
            if(seen.TryGetValue(contact.id,out old)&&contact.online){
                if(contact.ingame&&(!old.ingame||contact.state!=old.state))
                    list.Add(contact.name+"   ·   "+contact.state+"   ·   Steam");
                else if(!old.online)list.Add(contact.name+" se conectó a Steam");
            }
            seen[contact.id]=contact;known.Add(contact.id);
        }
        foreach(var id in seen.Keys.Where(k=>!known.Contains(k)).ToArray())seen.Remove(id);
        return list.ToArray();
    }
    internal static void Check(){
        var contact=new Friend{id="1",name="J1",online=true,state="En línea"};
        var playing=new Friend{id="1",name="J1",online=true,ingame=true,state="Jugando a Demo"};
        var state=new Dictionary<string,Friend>();
        if(Compare(state,new[]{new Friend{id="1",name="J1",state="Sin conexión"}}).Length!=0||
            Compare(state,new[]{contact}).Length!=1||Compare(state,new[]{playing}).Length!=1||
            Compare(state,new[]{playing}).Length!=0||Compare(state,new Friend[0]).Length!=0||Compare(state,new[]{playing}).Length!=0)
            throw new InvalidOperationException("Invalid presence transitions");
    }
}

internal static partial class NativeCommunity160 {
    internal static uint ActiveSteam(){uint id;SteamFolder(out id);return id;}
    internal static Friend[] PollSteam(uint user){
        if(user==0||user!=ActiveSteam())return null;
        Refresh(user);
        lock(friendsLock){
            if(friendOwner!=user||states.Length==0||DateTime.UtcNow-stateTime>TimeSpan.FromMinutes(2))return null;
            return states.ToArray();
        }
    }
}

internal sealed partial class ClassicDetails {
    internal Action<string> Activity{get;set;}
    ClassicActivity activity;
    internal void DisposeActivity(){if(activity!=null)activity.Stop();}
    void ReplaceFriends177(Result data){
        if(!Active||current.page!="friends"||data==null)return;
        var item=current.at>=0&&current.at<rows.Count?rows[current.at].item:null;
        social=data;listFor=null;
        // Retire old avatars, even on a transient change of account.
        icons.Clear();Commands();
        if(item!=null&&item.action=="steam.chat"&&!String.IsNullOrEmpty(item.id)){
            int pos=rows.FindIndex(r=>r.item!=null&&r.item.action=="steam.chat"&&r.item.id==item.id);
            current.at=pos>=0?pos:0;
            if(pos<0)notice="El contacto ya no aparece con este filtro.";
        }
        Redraw();
    }
    void ToggleActivity(){
        if(Preview)return;
        if(activity==null)activity=new ClassicActivity(s=>{if(Activity!=null)Activity(s);},data=>{
            if(!Active||current.page!="friends"||invoking)return;
            ReplaceFriends177(data);
        });
        if(activity.On){activity.Stop();notice="Avisos desactivados.";}
        else notice=activity.Start()?"Avisos activos para esta sesión.":"Abre Steam y vuelve a intentarlo.";
        listFor=null;Draw(false);
    }
}
