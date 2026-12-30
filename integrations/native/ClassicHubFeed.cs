using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Game=NativeLibrary159.Entry;
using Catalog=ConsoleLibrary80.Catalog;
using Notice=ConsoleLibrary80.Notice;
using Entry=ConsoleLibrary80.Entry;
using Progress=NativeCommunity160.Result;

partial class Luz {
    // All mutations are on the shell's UI thread. Hub readers get an immutable
    // snapshot. Updating one result must not walk the entire artwork catalogue.
    internal sealed class HubFeed173 {
        readonly Action<Catalog> publish;
        sealed class Score {
            internal string store,token;
            internal int unlocked,total;
        }
        readonly Dictionary<int,Dictionary<string,Score>> members=new Dictionary<int,Dictionary<string,Score>>();
        Dictionary<string,Score> counters;
        int seat=-1,pid;
        long birth;
        internal Catalog Current{get;private set;}
        internal HubFeed173(Action<Catalog> send){publish=send;}
        static Notice[] Add(Notice[] prior,string kind,string title){
            var n=new Notice{kind=kind,id=Guid.NewGuid().ToString("N"),
                title=new string(title.Where(c=>!Char.IsControl(c)).Take(179).ToArray()).TrimEnd(),
                utc=DateTime.UtcNow.ToString("o",System.Globalization.CultureInfo.InvariantCulture)};
            if(n.title.Length>0&&Char.IsHighSurrogate(n.title.Last()))n.title=n.title.Substring(0,n.title.Length-1);
            return new[]{n}.Concat(prior).Take(48).ToArray();
        }
        void Send(Catalog next){
            Current=next;
            if(publish!=null)publish(next);
        }
        internal void Shelf(Game[] games,NativeOrder159 order,int player){
            var full=SharedShelf(games,order);
            bool same=seat==player&&Current!=null;
            if(!same){
                if(!members.TryGetValue(player,out counters))members[player]=counters=new Dictionary<string,Score>();
                seat=player;pid=0;birth=0;
            }else{full.events=Current.events;full.profile175=Current.profile175;full.command179=Current.command179;}
            int connected=0;string consoleName="";
            foreach(var pair in full.items){
                Score count;
                var item=pair.Value;
                if(counters.TryGetValue(pair.Key,out count)){
                    if(count.store==item.source&&count.token==item.storeId){
                        item.unlocked=count.unlocked;item.total=count.total;
                    }else counters.Remove(pair.Key);
                }
                Entry old;
                if(same&&Current.items.TryGetValue(pair.Key,out old)&&old.source==item.source&&old.storeId==item.storeId&&
                    !old.installed&&item.installed){
                    if(ClassicHost.OfflineConsole189(old.native160)){connected++;consoleName=item.name;}
                    else full.events=Add(full.events,"install","Instalado · "+item.name);
                }
            }
            if(connected>0)full.events=Add(full.events,"available",connected==1?
                "Disponible de nuevo · "+consoleName:connected+" juegos disponibles de nuevo");
            Send(full);
        }
        Entry Find(Game game,int player){
            Entry entry;
            return player==seat&&Current!=null&&game!=null&&
                Current.items.TryGetValue(ConsoleLibrary80.Key(game.guid),out entry)&&
                entry.native160==game?entry:null;
        }
        internal void Started(Game game,int process,long created,int player){
            var entry=Find(game,player);
            if(entry==null||!entry.installed||process<=4||created<=0||pid==process&&birth==created)return;
            pid=process;birth=created;
            // Activity polling is independent of the full library. A notice
            // alone does not require re-scanning or re-serializing every app.
            Send(new Catalog{profile175=Current.profile175,stamp=Current.stamp,items=Current.items,
                events=Add(Current.events,"play","En partida · "+entry.name)});
        }
        internal void Stopped179(int player){
            if(player!=seat||Current==null||pid==0)return;
            pid=0;birth=0;
            Send(new Catalog{profile175=Current.profile175,stamp=Current.stamp,items=Current.items,events=Current.events});
        }
        internal void Update(Game game,Progress stats,int player,bool afterPlay){
            var old=Find(game,player);
            if(old==null||stats==null||stats.total<1||stats.total>15000||stats.unlocked<0||stats.unlocked>stats.total)return;
            string key=ConsoleLibrary80.Key(old.id);
            var events=Current.events;
            Score prior;
            // Imported counts, unknown progress and newly discovered lists do
            // not imply an unlock. Never send objective names, images or URLs.
            if(afterPlay&&counters.TryGetValue(key,out prior)&&prior.total==stats.total&&prior.unlocked<stats.unlocked){
                int won=stats.unlocked-prior.unlocked;
                events=Add(events,"achievement",won+(won==1?" logro nuevo · ":" logros nuevos · ")+old.name);
            }
            counters[key]=new Score{store=old.source,token=old.storeId,unlocked=stats.unlocked,total=stats.total};
            if(events==Current.events&&old.total==stats.total&&old.unlocked==stats.unlocked)return;
            var updated=new Entry{id=old.id,name=old.name,source=old.source,platform=old.platform,last=old.last,
                storeId=old.storeId,cover=old.cover,native160=old.native160,installed=old.installed,favorite=old.favorite,
                downloading=old.downloading,seconds=old.seconds,size=old.size,drive=old.drive,plays=old.plays,
                unlocked=stats.unlocked,total=stats.total,percent127=old.percent127};
            var entries=new Dictionary<string,Entry>(Current.items);
            entries[key]=updated;
            Send(new Catalog{profile175=Current.profile175,command179=Current.command179,
                stamp=Interlocked.Increment(ref revision160),events=events,items=entries});
        }
    }
    static bool Coherent175(Shelf102 batch,Catalog source){
        return batch!=null&&source!=null&&batch.stamp==source.stamp&&!batch.invalid&&!source.invalid;
    }
    // Check on the UI thread, after the network queue. The pairing grants
    // access. The action generation binds a tap to the player and session.
    // Progress and favorite changes deliberately keep that id unchanged.
    internal static bool HubSelection177(Catalog source,string route,ref string key){
        if(route=="open"&&(NamedApp152(key)||key=="spotify"))return true;
        if(source==null||source.invalid||String.IsNullOrEmpty(source.command179)||key==null||
           !key.StartsWith(source.command179+".",StringComparison.Ordinal))return false;
        key=key.Substring(source.command179.Length+1);
        return key.Length>0&&key.Length<=48&&key.IndexOf('.')<0;
    }
    static string SharedPlaying173(Shelf102 batch,string key){
        Shortcut item;
        return batch!=null&&!String.IsNullOrEmpty(key)&&batch.byId.TryGetValue(key,out item)&&
            item.installed&&item.game!=null&&item.game.native160!=null&&item.session127==key?key:"";
    }
    static string ActivityPayload173(Shelf102 batch,string playing,Catalog source,object stream,string[] named){
        if(!Coherent175(batch,source)){batch=null;named=null;}
        string active=batch==null?null:SharedPlaying173(batch,playing);
        Shortcut selected=null;
        if(!String.IsNullOrEmpty(active))batch.byId.TryGetValue(active,out selected);
        var transfers=batch==null?null:batch.items.Where(x=>x.downloading).Take(48)
            .Select(x=>new{x.id,x.session127,x.percent127,x.name,x.source,x.review127}).ToArray();
        return Json4(new{events=source==null?new Notice[0]:source.events,stream,named152=named,
            profile175=source==null?null:source.profile175,revision175=source==null?0:source.stamp,
            command179=source==null?null:source.command179,
            game152=selected==null?null:new{selected.id,selected.name,selected.source,selected.session127},
            playing127=active,transfers});
    }
}
internal sealed partial class ClassicHost {
    internal Luz.HubFeed173 hubFeed;
}
