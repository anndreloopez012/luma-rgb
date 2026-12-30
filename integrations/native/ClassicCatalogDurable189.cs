using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using Title189=NativeStores160.Title;
using Game189=NativeLibrary159.Entry;

internal static partial class NativeLibrary159 {
    internal static partial class Emu {
        internal static string Platform189(string id){
            return Token(id)?Systems[id.Split('_')[0]].platform:"";
        }
    }
}

internal static partial class NativeStores160 {
    internal static bool Recovered189 { get; private set; }

    static bool HasSaved189(){
        return File.Exists(archive)||CatalogTransfer181.HasProof189(Path.GetDirectoryName(home));
    }
    static Title[] Saved189(out bool recovered){
        recovered=false;
        string root=Path.GetDirectoryName(home);
        if(!CatalogTransfer181.HasProof189(root))return ReadArchive(archive);
        return CatalogTransfer181.Products189(root,out recovered);
    }
    // Verify a transition from an installed title to its remote card and back.
    // An edition is matched by store and product ID, never the displayed name.
    internal static bool TestCycle189(Title[] titles){
        var sample=titles[0];
        var installed=new Game189(sample.Key,"Local",sample.source,"","",delegate{throw new InvalidOperationException();}){token=sample.token};
        foreach(bool present in new[]{true,false,true}){
            var localGames=present?new[]{installed}:new Game189[0];
            var known=Installed(localGames);
            var cards=new Dictionary<string,Title>();
            foreach(var t in titles.Concat(titles.Reverse()))Add(cards,t);
            var result=localGames.Concat(cards.Where(p=>!known.Contains(p.Key)).Select(p=>Card(p.Value,"",""))).ToArray();
            if(result.Length!=titles.Length||result.Select(g=>g.id).Distinct(StringComparer.Ordinal).Count()!=titles.Length||
                result.Count(g=>g.start!=null)!=(present?1:0)||result.Single(g=>g.id==sample.Key).guid!=installed.guid||
                result.Where(g=>g.start==null).Any(g=>!IsRemote(g)))return false;
        }
        return true;
    }
}

// Secondary local source for the runtime. It belongs to the same Windows user
// and the same completed migration as the primary store catalogue. Verification
// of a backup, installation or upgrade still requires BOTH intact files.
public static partial class CatalogTransfer181 {
    internal static bool HasProof189(string dir){
        return File.Exists(Path.Combine(dir,Proof));
    }
    internal static bool SecondaryAvailable189(string dir){
        return HasProof189(dir)&&Open<Manifest>(Path.Combine(dir,Proof),"Luma.CatalogProof.181",8*MB).recovery189;
    }
    static Title189[] Secondary189(ClassicArchive.Record[] rows,int total){
        Need(rows!=null&&rows.Length>0&&rows.Length<=20000,"Invalid secondary index.");
        var seen=new HashSet<string>(StringComparer.Ordinal);
        var items=new List<Title189>();
        foreach(var row in rows){
            Need(row!=null&&!String.IsNullOrEmpty(row.id)&&seen.Add(row.id)&&!String.IsNullOrWhiteSpace(row.name)&&
                !HasPath(row.name),"Invalid secondary identity.");
            if(row.id.StartsWith("emu_",StringComparison.Ordinal)){
                Need(row.token189==null&&!String.IsNullOrEmpty(row.source189)&&
                    row.source189==NativeLibrary159.Emu.Platform189(row.id.Substring(4)),"Unexpected emulator label.");
                continue;
            }
            if(row.id.StartsWith("utility_",StringComparison.Ordinal)){
                Need(row.source189==null&&row.token189==null&&Tools.Contains(row.id.Substring(8)),"Unexpected utility.");
                continue;
            }
            var title=new Title189(row.source189,row.token189,row.name);
            Need(title.Key!=""&&title.Key==row.id&&title.name!="","Invalid secondary product.");
            items.Add(title);
        }
        Need(total==items.Count,"Incomplete secondary store index.");
        return items.ToArray();
    }
    static bool MatchProducts189(Title189[] actual,Title189[] expected){
        return actual!=null&&expected!=null&&actual.Length==expected.Length&&
            actual.Zip(expected,(x,y)=>x!=null&&y!=null&&x.source==y.source&&x.token==y.token&&x.name==y.name).All(ok=>ok);
    }
    static T Decode189<T>(byte[] data,string salt){
        return Json.Deserialize<T>(Text(ProtectedData.Unprotect(data,Encoding.UTF8.GetBytes(salt),DataProtectionScope.CurrentUser)));
    }
    internal static Title189[] Products189(string root,out bool recovered){
        recovered=false;
        var proof=Open<Manifest>(Path.Combine(root,Proof),"Luma.CatalogProof.181",8*MB);
        Need(proof!=null&&proof.version==1&&proof.hashes!=null&&proof.hashes.ContainsKey(Stores)&&
            proof.hashes.ContainsKey(Art)&&proof.rows>0&&proof.rows<=20000&&proof.stores>=0&&
            proof.stores<=proof.rows,"Invalid native inventory.");
        byte[] primary=null;
        try{primary=Read(Path.Combine(root,Stores),16*MB);}
        catch(IOException){if(!proof.recovery189)throw;}
        catch(UnauthorizedAccessException){if(!proof.recovery189)throw;}
        catch(InvalidDataException){if(!proof.recovery189)throw;}
        if(primary!=null&&Hash(primary)==proof.hashes[Stores]){
            var games=Decode189<Title189[]>(primary,"Luma.Stores.160");
            Need(games!=null&&games.Length==proof.stores&&games.All(t=>t!=null&&t.Key!=""&&!String.IsNullOrWhiteSpace(t.name))&&
                games.Select(t=>t.Key).Distinct(StringComparer.Ordinal).Count()==games.Length,"Invalid native store index.");
            return games;
        }
        Need(proof.recovery189,"Unreadable original native index.");
        var art=Read(Path.Combine(root,Art),8*MB);
        Need(Hash(art)==proof.hashes[Art],"Secondary index changed.");
        var rows=Decode189<ClassicArchive.Record[]>(art,"Luma.Classic.Art.1");
        Need(rows!=null&&rows.Length==proof.rows,"Incomplete secondary index.");
        var backup=Secondary189(rows,proof.stores);
        recovered=true;
        return backup;
    }
    internal static bool CheckDurable189(){
        var sample=new[]{
            new Title189("Steam","42","Polar"),new Title189("GOG","42","Polar"),
            new Title189("Epic","Nebula","Polar"),new Title189("Xbox","9ABCDEF12345","Polar")};
        var rows=sample.Select(t=>new ClassicArchive.Record{id=t.Key,name=t.name,source189=t.source,token189=t.token})
            .Concat(new[]{new ClassicArchive.Record{id="utility_431960",name="Fondo"},
                new ClassicArchive.Record{id="emu_switch_0123456789abcdef01234567",name="Cielo",source189="Nintendo Switch"}}).ToArray();
        var secondary=Secondary189(rows,4);
        if(!MatchProducts189(secondary,sample)||!NativeStores160.TestCycle189(secondary))return false;
        Action<Action> invalid=attempt=>{
            try{attempt();}catch(InvalidDataException){return;}
            throw new InvalidOperationException("Accepted mismatched store recovery identity.");
        };
        invalid(()=>Secondary189(rows,3));
        invalid(()=>Secondary189(rows.Concat(rows.Take(1)).ToArray(),5));
        rows[5].source189="Steam";
        invalid(()=>Secondary189(rows,4));
        rows[5].source189="Nintendo Switch";
        rows[0].token189="43";
        invalid(()=>Secondary189(rows,4));
        rows[0].token189="https://example.invalid";
        invalid(()=>Secondary189(rows,4));
        return true;
    }
}
