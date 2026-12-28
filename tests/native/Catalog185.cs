using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;

// Catalog184.ps1 -Portable [ -LocalSnapshot ]. The receiving application is
// compiled into a separate fresh root. No access to a real Luma profile
// except the explicit, read-only snapshot on the sending side.
internal sealed partial class ClassicInstall {
    internal static int Locations185(string store,out int known){
        var entries=Disks(store,0);
        known=entries.Count(d=>!String.IsNullOrEmpty(d.known));
        if(entries.Any(d=>String.IsNullOrEmpty(d.root)||d.total<d.free||d.free<0||
            (!String.IsNullOrEmpty(d.known)&&!d.known.StartsWith(d.root,StringComparison.OrdinalIgnoreCase))))
            throw new InvalidDataException("Invalid store destination");
        return entries.Length;
    }
}

internal static partial class NativeStores160 {
    static void Check185(bool ok,string what){if(!ok)throw new InvalidDataException(what);}
    static void TestBad185(Action run){
        try{run();}catch(InvalidDataException){return;}catch(IOException){return;}
        throw new InvalidOperationException("Unexpectedly accepted invalid test data");
    }
    static Title[] Fixture185(){
        return new[]{new Title("Steam","123","Faro"),new Title("GOG","123","Faro"),
            new Title("Xbox","Microsoft.Demo_abcdefghijkl3","Océano"),new Title("Epic","Demo185","Sol")};
    }
    // Follow the runtime lookup up to, but never including, client dispatch.
    // One independently re-resolved product per available store is enough to
    // exercise the real disk and protocol choices without opening storefronts.
    static void StoreRoutes185(){
        var installed=NativeLibrary159.StoreGames172();
        var remote=ReadCatalog160(installed,false,true,true,true);
        foreach(string store in new[]{"Steam","GOG","Xbox","Epic"}){
            var entries=remote.Where(g=>g.source==store&&g.start==null).ToArray();
            var candidates=entries.Where(CanInstall).ToArray();
            if(store=="Epic"){
                var unavailable=entries.Where(e=>!CanInstall(e)).ToArray();
                var extra=unavailable.Where(IsEpicExtra178).ToArray();
                Check185(extra.All(e=>!CurrentEpic161(e)),"Do not install an Epic supplement");
                var toReview=unavailable.Where(e=>!IsEpicExtra178(e)).ToArray();
                int eligible=toReview.Take(5).Count(CurrentEpic161);
                Check185(eligible==Math.Min(5,toReview.Length),"Portable Epic ID lost before review");
                Console.WriteLine("Epic without client destination: information only={0} other={1} eligible for Legendary review={2}. No client started.",extra.Length,toReview.Length,eligible);
            }
            int known,drives=ClassicInstall.Locations185(store,out known);
            if(candidates.Length==0){
                Console.WriteLine("SKIP {0}: {1} cards without a verified destination",store,entries.Length);
                continue;
            }
            var game=candidates.First();
            var product=Validate(game);
            Check185(product!=null&&product.Key==game.id&&product.token==game.token&&product.source==game.source,"Revalidate "+store);
            var destination=Target(product);
            string scheme=store=="Steam"?"steam://install/":store=="GOG"?"goggalaxy://openGameView/":
                store=="Xbox"?"ms-windows-store://pdp/?":"com.epicgames.launcher://apps/";
            Check185(destination.StartsWith(scheme,StringComparison.Ordinal)&&destination.Contains(product.token)&&
                !destination.Any(Char.IsControl)&&!String.IsNullOrWhiteSpace(Describe(game)), "Destination "+store);
            Console.WriteLine("PASS {0}: remote={1} with store IDs={2} missing ID={3}, drives={4}, known libraries={5}, rechecked 1 destination, no install.",
                store,entries.Length,candidates.Length,entries.Length-candidates.Length,drives,known);
        }
    }
    static void ExportTest185(string docs,bool local){
        Directory.CreateDirectory(docs);
        Title[] source;
        if(local){
            var previous=ReviewPrevious184();
            Check185(!previous.exists&&ConfirmPrevious184(previous),"Sender recovery failed");
            source=Products185();
        }else source=Fixture185();
        var plan=Prepare185(0,Move185.Export,docs,source);
        Check185(!File.Exists(plan.path),"Unexpected automatic export");
        Check185(Commit185(plan)&&!Commit185(plan),"Should save once without overwrite");
        TestBad185(()=>Prepare185(0,Move185.Export,docs,source));
        var data=ReadBytes185(plan.path);
        var decoded=Decode185(0,data);
        Check185(Encode185(0,source).SequenceEqual(data),"Unexpected metadata");
        TestBad185(()=>Decode185(1,data));
        data[data.Length-1]^=1;
        TestBad185(()=>Decode185(0,data));
        TestBad185(()=>Encode185(0,new[]{source[0],source[0]}));
        TestBad185(()=>Encode185(0,new[]{new Title("Steam","123","https://example.invalid")}));
        TestBad185(()=>Encode185(0,new[]{new Title("Xbox","../file","Archivo")}));
        Console.WriteLine("PASS portable export, canonical format, seat, checksum, invalid products, duplicates, no overwrite. Total={0}",decoded.Length);
    }
    static void Main(string[] args){
        bool sender=args[1]=="export",local=args[0]=="local";
        var folder=new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
        var root=sender?folder:folder.Parent;
        Check185(root.Parent.Name=="build"&&Regex.IsMatch(root.Name,"^catalog-lab-[a-f0-9]{32}$")&&
            (sender||folder.Name=="receiver")&&home==Path.Combine(folder.FullName,"Preview","Stores"),"Lab only");
        string docs=Path.Combine(root.FullName,"Documents");
        if(sender){ExportTest185(docs,local);return;}
        Check185(!File.Exists(archive)&&!File.Exists(rescued184),"Sender library leaked into receiver");
        string path=Path.Combine(docs,"Luma",File185(0));
        if(args[1]=="import"){
            var received=ReadBytes185(path);
            var expected=Decode185(0,received);
            if(local){
                var current=Products185();
                var supplement=Prepare185(0,Move185.Import,docs,current);
                Check185(supplement.known+supplement.cards.Length==expected.Length,"Review count mismatch");
                Console.WriteLine("PASS direct receiver review, current={0} retained={1} new={2}",current.Length,supplement.known,supplement.cards.Length);
            }
            var review=Prepare185(0,Move185.Import,docs,new Title[0]);
            Check185(!File.Exists(Local185(0))&&review.cards.Length==expected.Length,"Unexpected automatic import");
            var edited=Prepare185(0,Move185.Import,docs,new Title[0]);
            edited.next[0].name="Otro";
            Check185(!Commit185(edited),"Changed review accepted");
            File.WriteAllBytes(path,new byte[]{7});
            Check185(!Commit185(review),"Changed file accepted");
            File.WriteAllBytes(path,received);
            Check185(Commit185(review)&&!Commit185(review),"Expected one import");
            var duplicate=Prepare185(0,Move185.Import,docs,new Title[0]);
            Check185(duplicate.cards.Length==0&&duplicate.known==expected.Length&&!Commit185(duplicate),"Duplicate import");
            File.Move(path,path+".offline");
            Console.WriteLine("PASS receiver, no source archive, explicit confirmation, source change and replay refused. Total={0}",expected.Length);
            return;
        }
        Check185(!File.Exists(path)&&!File.Exists(Local185(1)),"Unexpected portable file or player");
        var cards=new Dictionary<string,Title>();
        AddPortable185(cards,new HashSet<string>(),null);
        var exported=Decode185(0,ReadBytes185(path+".offline"));
        Check185(cards.Count==exported.Length&&exported.All(c=>cards.ContainsKey(c.Key)&&cards[c.Key].name==c.name),"Incomplete portable index");
        var prefs=Path.Combine(Path.GetDirectoryName(home),"players.json");
        File.WriteAllText(prefs,Json().Serialize(new ClassicHost.Options{seat=1}));
        var other=new Dictionary<string,Title>();
        AddPortable185(other,new HashSet<string>(),null);
        Check185(other.Count==0,"Cross-profile disclosure");
        File.WriteAllText(prefs,Json().Serialize(new ClassicHost.Options{seat=0}));
        if(local){
            StoreRoutes185();
            var audit=InspectInventory183();
            Check185(audit!=null&&audit.Lost==0&&audit.rows.Length==exported.Length,"Portable comparison failed");
            Console.WriteLine("PASS portable audit, retained={0} absent={1}",audit.Retained,audit.Lost);
            var all=Products185();
            var keys=new HashSet<string>(all.Select(t=>t.Key));
            var aliases=Aliases184(all.Concat(exported));
            Check185(keys.Count==all.Length&&exported.All(t=>keys.Contains(t.Key)||aliases.ContainsKey(t.Key)&&keys.Contains(aliases[t.Key])),
                "Missing merged title or duplicate");
            Console.WriteLine("PASS live native client merge, unique={0}, matched portable={1}",keys.Count,exported.Length);
        }
        var remove=Prepare185(0,Move185.Remove,docs,new Title[0]);
        File.WriteAllText(prefs,Json().Serialize(new ClassicHost.Options{seat=1}));
        Check185(!Commit185(remove),"Removal after player change");
        File.WriteAllText(prefs,Json().Serialize(new ClassicHost.Options{seat=0}));
        Check185(Commit185(remove)&&!HasPortable185(0)&&File.Exists(path+".offline"),"Scoped remove");
        Console.WriteLine("PASS receiver restart without original store archive or transfer file, player isolation and removal");
    }
}
