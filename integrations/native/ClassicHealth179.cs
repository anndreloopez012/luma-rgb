#if LUMA_PARITY
using System;
using System.Collections.Generic;
using System.Linq;
using Catalog179=ConsoleLibrary80.Catalog;
using Item179=ConsoleLibrary80.Entry;
using Game179=NativeLibrary159.Entry;

partial class Luz {
    // Both diagnostics and the rule editor use the same published player shelf.
    // A legacy JSON entry must never become a source of artwork or game identity.
    static bool ValidShelf179(Catalog179 shelf){
        Guid player;
        if(shelf==null||shelf.invalid||shelf.items==null||shelf.stamp<=0||
           !Guid.TryParseExact(shelf.profile175,"N",out player)||player==Guid.Empty)return false;
        foreach(var pair in shelf.items){
            var e=pair.Value;
            var game=e==null?null:e.native160;
            Guid id;
            if(game==null||String.IsNullOrEmpty(game.id)||game.source=="Local"||
               ClassicArchive.Info(game)||ClassicRemote.Streamed(game)||
               !Guid.TryParseExact(game.guid,"D",out id)||id==Guid.Empty||
               pair.Key!="pn"+id.ToString("N")||e.id!=game.guid||e.source!=game.source||
               e.storeId!=game.token||e.name!=game.name||e.installed!=(game.start!=null))return false;
        }
        return true;
    }

    static Check80 NativeHealth179(Catalog179 shelf,Action open){
        string note,state="idle";
        if(shelf==null)note="Leyendo tu biblioteca…";
        else if(!ValidShelf179(shelf)){note="Revisa la biblioteca de Luma";state="attention";}
        else if(shelf.items.Count==0)note="Aún no hay juegos";
        else{
            int count=shelf.items.Count,local=shelf.items.Values.Count(x=>x.installed);
            note=count+(count==1?" juego":" juegos")+" · "+local+(local==1?" instalado":" instalados");
            state="ok";
        }
        return new Check80("library","Biblioteca de Luma",note,state,0xe8f1,open);
    }

    sealed class NativeProfiles179 {
        readonly string player;
        readonly Smart115.Rule[] rules;
        Catalog179 snapshot;
        readonly Dictionary<string,Item179> byKey=new Dictionary<string,Item179>();
        readonly List<KeyValuePair<string,Item179>> games=new List<KeyValuePair<string,Item179>>();

        internal NativeProfiles179(Catalog179 shelf,Smart115.Rule[] saved,Func<Game179,string> previous){
            snapshot=shelf;rules=saved;
            player=shelf==null?null:shelf.profile175;
            if(!ValidShelf179(shelf))return;
            var assigned=new HashSet<string>(saved.Select(r=>r.key));
            var aliases=new Dictionary<string,string>();
            var used=new HashSet<string>();
            var ambiguous=new HashSet<string>();
            // Preserve an existing rule only on an exact, unambiguous previous
            // GUID. Titles, including two editions of the same game, never match.
            foreach(var pair in shelf.items){
                byKey.Add(pair.Key,pair.Value);
                Guid id;
                if(!Guid.TryParseExact(previous(pair.Value.native160),"D",out id)||id==Guid.Empty)continue;
                string key="pn"+id.ToString("N");
                if(!assigned.Contains(key)||shelf.items.ContainsKey(key))continue;
                if(!used.Add(key))ambiguous.Add(key);
                aliases[pair.Key]=key;
            }
            foreach(var pair in shelf.items.OrderByDescending(p=>p.Value.installed)
                .ThenBy(p=>p.Value.name).ThenBy(p=>p.Value.source).ThenBy(p=>p.Key,StringComparer.Ordinal)){
                string key=pair.Key,alias;
                if(aliases.TryGetValue(key,out alias)&&!ambiguous.Contains(alias)){
                    byKey.Add(alias,pair.Value);
                    if(!assigned.Contains(key))key=alias;
                }
                games.Add(new KeyValuePair<string,Item179>(key,pair.Value));
            }
        }
        internal bool Current(Catalog179 shelf,Smart115.Rule[] saved){
            if(saved!=rules||player!=(shelf==null?null:shelf.profile175))return false;
            if(shelf==snapshot)return true;
            // Achievement updates replace entries but do not change this picker.
            if(snapshot==null||!ValidShelf179(shelf)||byKey.Count==0||shelf.items.Count!=games.Count)return false;
            foreach(var pair in shelf.items){
                Item179 prior;
                if(!byKey.TryGetValue(pair.Key,out prior)||prior.native160!=pair.Value.native160||
                   prior.cover!=pair.Value.cover)return false;
            }
            snapshot=shelf;return true;
        }
        internal void AddChoices(Action<string,string,string> add){
            foreach(var pair in games){
                var item=pair.Value;
                add(pair.Key,item.name,item.name+"   ·   "+item.source+(item.installed?"":"   ·   Biblioteca"));
            }
        }
        internal bool Resolve(Catalog179 shelf,string key,out Item179 entry){
            entry=null;
            return shelf!=null&&shelf==snapshot&&shelf.profile175==player&&byKey.TryGetValue(key,out entry);
        }
    }
}
#endif
