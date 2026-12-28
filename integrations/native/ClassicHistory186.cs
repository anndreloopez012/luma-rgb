using System;
using System.Collections.Generic;
using System.Linq;
using Item=NativeCommunity160.Item;
using Result=NativeCommunity160.Result;
using Friend=NativeCommunity160.Friend;

internal sealed partial class ClassicActivity {
    // Session-only history. Resolve the chat action and avatar against the
    // latest local membership, never a saved ID, URL or delegate.
    sealed class Event186 {internal string key,text;internal DateTime at;}
    readonly List<Event186> recent186=new List<Event186>();
    void Remember186(Friend contact){
        if(owner==0||!contact.online)return;
        recent186.Insert(0,new Event186{
            key=NativeCommunity160.SocialKey186(owner,contact.id),at=DateTime.Now,
            text=contact.ingame?contact.state:"Se conectó a Steam"
        });
        if(recent186.Count>24)recent186.RemoveAt(24);
    }
    internal IEnumerable<Item> History186(Result current){
        if(owner==0||current==null||current.socialOwner!=owner)yield break;
        foreach(var entry in recent186){
            var contact=current.items.FirstOrDefault(x=>x.id==entry.key&&x.action=="steam.chat"&&x.perform!=null);
            if(contact==null)continue;
            yield return new Item{
                title=contact.title,detail=entry.at.ToString("HH:mm")+"   ·   "+entry.text,
                action=contact.action,id=contact.id+"."+entry.at.Ticks,image=contact.image,perform=contact.perform,
                online=contact.online,ingame=contact.ingame
            };
        }
    }
    static void CheckHistory186(){
        var log=new ClassicActivity(_=>{},_=>{}){owner=1};
        var friend=new Friend{id="2",online=true,ingame=true,state="Jugando a Demo"};
        var state=new Dictionary<string,Friend>();
        var local=new Result{socialOwner=1,items=new[]{new Item{title="Actual",id=NativeCommunity160.SocialKey186(1,"2"),action="steam.chat",perform=()=>"local"}}};
        Compare(state,new[]{friend},log.Remember186);
        if(log.History186(local).Any())throw new InvalidOperationException("First sample must not create an alert");
        Compare(state,new[]{new Friend{id="2",state="Sin conexión"}},log.Remember186);
        Compare(state,new[]{friend},log.Remember186);
        Compare(state,new[]{friend},log.Remember186);
        var result=log.History186(local).Single();
        if(result.perform()!="local"||result.title!="Actual"||!result.detail.Contains("Jugando a Demo")||result.online||
            log.History186(new Result{socialOwner=1}).Any()||log.History186(new Result{socialOwner=2,items=local.items}).Any())
            throw new InvalidOperationException("Unscoped activity");
        for(int i=0;i<30;i++)log.Remember186(friend);
        if(log.History186(local).Count()!=24)throw new InvalidOperationException("History limit");
        log.Stop();log.owner=1;
        if(log.History186(local).Any())throw new InvalidOperationException("Old player history");
        Console.WriteLine("PASS recent activity, per-player reset, account isolation, removed contacts and live action resolution");
    }
}
