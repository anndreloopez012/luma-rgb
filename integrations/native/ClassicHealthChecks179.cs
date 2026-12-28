#if LUMA_PARITY
using System;
using System.Collections.Generic;
using System.Linq;
using Catalog179=ConsoleLibrary80.Catalog;
using Game179=NativeLibrary159.Entry;

partial class Luz {
    internal static void VerifyHealth179(Action<bool,string> check){
        var release=new Releases80.Release{version="16.0",branch="dist/luma-16.0-native-181",
            files=new[]{new Releases80.Part{name="Luma-Bundle-160.exe",sha256=new string('A',64),size=4}}};
        check(Releases80.Valid(release),"accept native update branch and version");
        foreach(string path in new[]{"dist/luma-16.0-playnite-1.2.3","dist/luma-17.0-native-181","dist/luma-16.0-native-181/next"}){
            release.branch=path;
            check(!Releases80.Valid(release),"reject foreign or malformed update "+path);
        }
        int opened=0;
        Action open=()=>opened++;
        var a=new Game179("steam_181","Luna","Steam","","",()=>{throw new InvalidOperationException();}){token="181"};
        var b=new Game179("gog_251","Luna","GOG","luma-store:cover:gog_251","",null){token="251"};
        var local=new Game179("local_luna","Luna","Local","","",null);
        var shelf=SharedShelf(new[]{b,local,a},new NativeOrder159());
        string first=ConsoleLibrary80.Key(a.guid),second=ConsoleLibrary80.Key(b.guid);
        string oldGuid=Guid.NewGuid().ToString("D"),old=ConsoleLibrary80.Key(oldGuid);
        var health=NativeHealth179(shelf,open);
        foreach(string role in new[]{"desktop","handheld"}){
            foreach(string prior in new[]{null,"","playnite","stream,playnite,controllers","mobile,library"}){
                var edition=new Edition110(role,prior);
                bool[] enabled=ids123.Select(edition.Has).ToArray();
                check(edition.Has(health.id)&&ids123[3]==health.id&&enabled[3]&&!edition.Has("playnite")&&
                      !Tasks123(enabled).Contains("playnite")&&!Tasks123(enabled).Contains("nativeconsole"),
                      "library is part of Luma independently of the optional modules");
            }
        }
        var hub=MergeCatalog152(new List<Shortcut>(),shelf);
        check(shelf.items[second].cover==b.cover&&hub.pictures.Values.Any(e=>e.native160==b)&&
              !hub.json.Contains(b.cover)&&!hub.pictures.Values.Any(e=>e.native160==a),
              "defer store artwork and hide the local request from the phone");
        check(health.id=="library"&&health.state=="ok"&&health.detail=="2 juegos · 1 instalado"&&opened==0,
            "native health counts current player games only");
        health.open();
        check(opened==1&&NativeHealth179(null,open).state=="idle"&&
              NativeHealth179(SharedShelf(new Game179[0],new NativeOrder159()),open).state=="idle",
              "native health only opens on request");
        var saved=new Smart115.Book().With(new Smart115.Rule{key=old,title="Luna",face="switch"},false);
        Func<Game179,string> previous=g=>g==a?oldGuid:g.guid;
        var index=new NativeProfiles179(shelf,saved.rules,previous);
        var choices=new Dictionary<string,string>();
        index.AddChoices((id,title,label)=>choices.Add(id,label));
        check(choices.Count==2&&choices[old].Contains("Steam")&&choices[second].Contains("GOG")&&
              choices[second].Contains("Biblioteca")&&!choices[old].Contains("Biblioteca"),
              "one selector entry per store, never merge on title");
        ConsoleLibrary80.Entry item;
        check(index.Resolve(shelf,old,out item)&&item.native160==a&&
              index.Resolve(shelf,first,out item)&&item.native160==a&&
              Smart115.Resolve(saved,new[]{first,old})==saved.rules[0]&&
              Smart115.Resolve(saved,new[]{second})==null,"preserve a previous rule without copying it");
        var next=saved.With(new Smart115.Rule{key=first,title="Luna",face="xbox"},false);
        var canonical=new NativeProfiles179(shelf,next.rules,previous);
        choices.Clear();canonical.AddChoices((id,title,label)=>choices.Add(id,label));
        check(!index.Current(shelf,next.rules)&&choices.Count==2&&choices.ContainsKey(first)&&
              !choices.ContainsKey(old)&&Smart115.Resolve(next,new[]{first,old}).face=="xbox",
              "prefer the canonical rule when both exist");
        var duplicate=new NativeProfiles179(shelf,saved.rules,g=>oldGuid);
        check(!duplicate.Resolve(shelf,old,out item)&&duplicate.Resolve(shelf,first,out item)&&item.native160==a,
              "ambiguous historical ID has no thumbnail");
        var colliding=new NativeProfiles179(shelf,next.rules,g=>a.guid);
        check(colliding.Resolve(shelf,first,out item)&&item.native160==a&&colliding.Resolve(shelf,second,out item)&&
              item.native160==b,"an alias can never replace an active game");
        var score=new Catalog179{stamp=shelf.stamp+1,profile175=shelf.profile175,items=shelf.items};
        check(index.Current(score,saved.rules)&&index.Resolve(score,old,out item),
              "progress-only refresh keeps the selector");
        var other=new Catalog179{stamp=score.stamp,items=score.items};
        check(!index.Current(other,saved.rules)&&!index.Resolve(other,old,out item)&&
              !index.Resolve(other,first,out item),"reject a different player even at the same revision");
        var empty=new NativeProfiles179(null,saved.rules,previous);
        check(!empty.Current(other,saved.rules)&&!empty.Resolve(null,old,out item),
              "asynchronous shelf arrival invalidates the initial empty selector");
        var changed=SharedShelf(new[]{b},new NativeOrder159());
        changed.profile175=score.profile175;
        check(!index.Current(changed,saved.rules)&&!index.Resolve(changed,old,out item),
              "a removed game cannot inherit the other store's art");
        var invalid=new Catalog179{stamp=5};
        invalid.items[first]=new ConsoleLibrary80.Entry{id=a.guid,name=a.name,source=a.source,installed=true};
        foreach(var bad in new[]{invalid,new Catalog179{stamp=1,invalid=true,items=score.items},
                                new Catalog179{stamp=1,profile175="",items=score.items}}){
            var picker=new NativeProfiles179(bad,saved.rules,previous);
            choices.Clear();picker.AddChoices((id,title,label)=>choices.Add(id,label));
            check(choices.Count==0&&!picker.Resolve(bad,first,out item)&&NativeHealth179(bad,open).state=="attention",
                  "legacy, invalid or unscoped snapshots cannot supply player data");
        }
    }
}
#endif
