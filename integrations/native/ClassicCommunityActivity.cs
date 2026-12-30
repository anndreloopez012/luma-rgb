using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Threading;
using Friend=NativeCommunity160.Friend;
using Result=NativeCommunity160.Result;

// Monitoring is session-only, starts after explicit opt-in and is tied to the
// Steam account that opted in. No friend, status or ID is written to disk.
internal sealed partial class ClassicActivity {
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
        timer.Stop();generation++;owner=0;previous.Clear();recent186.Clear();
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
            string[] changes=Compare(previous,state,Remember186);
            update(social);
            if(changes.Length>0)alert(changes.Length==1?changes[0]:changes[0]+"   ·   +"+(changes.Length-1)+" cambios en Steam");
        }catch{if(current==generation)previous.Clear();}finally{busy=false;}
    }
    static string[] Compare(Dictionary<string,Friend> seen,Friend[] now,Action<Friend> remember=null){
        var list=new List<string>();
        var known=new HashSet<string>();
        foreach(var contact in now){
            if(String.IsNullOrWhiteSpace(contact.state))continue;
            Friend old;
            if(seen.TryGetValue(contact.id,out old)&&contact.online){
                int count=list.Count;
                if(contact.ingame&&(!old.ingame||contact.state!=old.state))
                    list.Add(contact.name+"   ·   "+contact.state+"   ·   Steam");
                else if(!old.online)list.Add(contact.name+" se conectó a Steam");
                if(remember!=null&&list.Count!=count)remember(contact);
            }
            seen[contact.id]=contact;known.Add(contact.id);
        }
        foreach(var id in seen.Keys.Where(k=>!known.Contains(k)).ToArray())seen.Remove(id);
        return list.ToArray();
    }
    // An opt-in second snapshot runs via the production DispatcherTimer. Never
    // opens the chat, publishes a presence or logs an identifier or a friend.
    internal static void Watch185(Action<bool,string> check){
        var owner=NativeCommunity160.ActiveSteam();
        if(owner==0)return;
        var frame=new DispatcherFrame();
        var until=new DispatcherTimer{Interval=TimeSpan.FromSeconds(98)};
        int samples=0,alerts=0,valid=0,contacts=0,connected=0;
        bool consistent=true;
        var monitor=new ClassicActivity(_=>alerts++,data=>{
            samples++;
            var rows=data.items.Where(x=>x.action=="steam.chat").ToArray();
            if(data.socialOwner==owner&&data.validUntil>DateTime.UtcNow&&rows.Length>0){
                valid++;contacts=rows.Length;connected=rows.Count(x=>x.online);
                consistent&=rows.Where(x=>x.ingame).All(x=>x.online);
            }
            if(samples>=2||data.socialOwner!=owner)frame.Continue=false;
        });
        until.Tick+=delegate{frame.Continue=false;};
        try{
            if(!monitor.Start())return;
            until.Start();Dispatcher.PushFrame(frame);
        }finally{until.Stop();monitor.Stop();}
        check(consistent,"playing implies online");
        check(!monitor.On,"timer stopped");
        Console.WriteLine("Steam activity: intervals={0}, fresh={1}, contacts={2}, online={3}, transitions reported={4}. No messages sent.",samples,valid,contacts,connected,alerts);
        if(valid<2||owner!=NativeCommunity160.ActiveSteam())Console.WriteLine("PENDING two valid presence snapshots for this account.");
    }
    internal static void Check(){
        var modern=System.Net.SecurityProtocolType.Tls12;
        if(NativeCommunity160.SocialProtocols180(0)!=0||
            NativeCommunity160.SocialProtocols180((System.Net.SecurityProtocolType)192)!=modern||
            NativeCommunity160.SocialProtocols180(modern)!=modern||
            (int)NativeCommunity160.SocialProtocols180((System.Net.SecurityProtocolType)12288)!=12288)
            throw new InvalidOperationException("Unexpected transport policy");
        var now=DateTime.UtcNow;
        var presence=new Result{socialOwner=1,validUntil=now.AddSeconds(30)};
        if(ClassicDetails.OldSocial180(presence,1,now)||!ClassicDetails.OldSocial180(presence,0,now)||
           !ClassicDetails.OldSocial180(presence,2,now)||!ClassicDetails.OldSocial180(presence,1,now.AddSeconds(30))||
           ClassicDetails.OldSocial180(new Result{socialOwner=1},1,now))
            throw new InvalidOperationException("Stale social card");
        var first=new Friend{id="76561197960265750",name="Uno"};
        var second=new Friend{id="76561197960265751",name="Dos"};
        var friends=new[]{first,second};
        string block="<div class=\"friend_block_v2 in-game\" data-steamid=\""+first.id+"\">";
        string offline="<div class=\"friend_block_v2 offline\" data-steamid=\""+second.id+"\"></div>";
        string nested=block+"<span class=\"friend_game_link\"><a href=\"#\">Juego &amp; demo</a></span></div>";
        if(!NativeCommunity160.ParseStates(friends,nested+offline)||first.state!="Jugando a Juego & demo"||
            !first.ingame||second.online||second.state!="Sin conexión")throw new InvalidOperationException("Social game text");
        if(!NativeCommunity160.ParseStates(friends,block+"</div>"+nested.Replace(first.id,second.id))||
            first.state!="En partida"||second.state!="Jugando a Juego & demo")throw new InvalidOperationException("Bounded social cards");
        if(!NativeCommunity160.ParseStates(friends,nested+offline.Replace(second.id,first.id)+offline)||
            first.online||first.ingame||first.state!=""||second.state!="Sin conexión")throw new InvalidOperationException("Conflicting social cards");
        if(NativeCommunity160.ParseStates(friends,offline.Replace("offline","online offline"))||second.state!="")
            throw new InvalidOperationException("Contradictory status");
        CheckHistory186();
        Console.WriteLine("PASS contact activity: duplicate, missing, contradictory and nested labels without mixing contacts");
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
            if(friendOwner!=user||states.Length==0||DateTime.UtcNow<stateTime||DateTime.UtcNow-stateTime>=TimeSpan.FromMinutes(2))return null;
            return states.ToArray();
        }
    }
}

internal sealed partial class ClassicDetails {
    internal Action<string> Activity{get;set;}
    ClassicActivity activity;
    internal void DisposeActivity(){if(activity!=null)activity.Stop();activity=null;}
    internal static bool OldSocial180(Result data,uint owner,DateTime now){
        return data!=null&&(data.socialOwner!=owner||data.validUntil!=DateTime.MinValue&&
            (now>=data.validUntil||now<data.validUntil.AddMinutes(-2)));
    }
    bool checkingSocial180;
    // The clock already runs on the library dispatcher. No new polling
    // thread or external request when public monitoring is disabled.
    internal async void CheckSocial180(){
        if(Preview||!storeProgress177||checkingSocial180||invoking||!Active||current.page!="friends"||social==null)return;
        int ticket=epoch;
        var old=social;
        checkingSocial180=true;
        try{
            var owner=await Task.Run(()=>NativeCommunity160.ActiveSteam());
            if(ticket!=epoch||!Active||social!=old||invoking||!OldSocial180(old,owner,DateTime.UtcNow))return;
            if(owner!=old.socialOwner){
                old=new Result{summary="Actualizando contactos…",socialOwner=owner};
                ReplaceFriends177(old);
            }
            var local=await Task.Run(()=>NativeCommunity160.Social());
            if(ticket==epoch&&Active&&!invoking&&social==old)ReplaceFriends177(local);
        }catch{
            if(ticket==epoch&&Active&&!invoking&&social==old)
                ReplaceFriends177(new Result{summary="Vuelve a consultar tus contactos."});
        }finally{checkingSocial180=false;}
    }
    void ReplaceFriends177(Result data){
        if(!Active||!storeProgress177||current.page!="friends"||data==null)return;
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
        if(Preview||!storeProgress177)return;
        if(activity==null)activity=new ClassicActivity(s=>{if(Activity!=null)Activity(s);},data=>{
            if(!Active||current.page!="friends"||invoking)return;
            ReplaceFriends177(data);
        });
        if(activity.On){activity.Stop();notice="Avisos desactivados.";}
        else notice=activity.Start()?"Avisos activos para esta sesión.":"Abre Steam y vuelve a intentarlo.";
        listFor=null;Draw(false);
    }
}
