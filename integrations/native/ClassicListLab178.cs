using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Lib178=NativeLibrary159;

internal static partial class NativeStores160 {
    // This is set only inside a private list probe. XboxSnapshot172 opens the
    // original public product mapping as immutable read-only, never a profile.
    static string listLabRoot178;
    // A migration copy is used only as a source of IDs for this test. No
    // title, executable, login or link from it can ever become a native card.
    static string[] ProductIds178(Title[] rows){
        var pfns=rows.Where(t=>t.source=="Xbox"&&WindowsId(t.token)).Select(t=>t.token).ToArray();
        var ids=rows.Where(t=>t.source=="Xbox"&&Match(t.token,"[A-Za-z0-9]{12}")).Select(t=>t.token).ToList();
        if(pfns.Length>0&&Lib178.LocalFile(XboxMetadata172,512L<<20)){
            using(var db=new XboxSnapshot172(XboxMetadata172,Stopwatch.StartNew())){
                var forward=db.Catalog("product_altid_pfn",pfns);
                var wanted=pfns.Select(p=>CacheProduct172(forward,p)).Where(i=>i!="");
                foreach(var pair in XboxClaims176(db.Catalog("product_summary",wanted))){
                    if(pfns.Contains(pair.Value.family,Ignore)&&CacheProduct172(forward,pair.Value.family)==pair.Key)
                        ids.Add(pair.Key);
                }
            }
        }
        return ids.Distinct(Ignore).ToArray();
    }
    // Independent second pass with public product links and package families.
    // Use the in-memory review path only. No links are visited or saved.
    static void CompareListForms179(Review176 reference,Title[] seed,HashSet<string> baseline,Lib178.Entry[] installed){
        bool steam=reference.Store=="Steam";
        var lines=seed.Where(t=>t.source==reference.Store&&t.Key!="").Select(t=>
            steam?"https://store.steampowered.com/app/"+t.token+"/":
            WindowsId(t.token)?t.token:"https://apps.microsoft.com/detail/"+t.token).ToList();
        if(lines.Count==0)throw new InvalidDataException("No review input");
        lines.Add(lines[0]);
        var input=Ids176(reference.option,String.Join("\n",lines));
        var prior=baseline.ToDictionary(k=>k,k=>new Title());
        var result=new Review176{option=reference.option,previous=new string[0],additions=new Title[0]};
        ReviewInput179(result,input,prior,WithXboxCodes(installed));
        if(result.duplicates<1||result.read!=lines.Count||result.Unverified<0||
            result.proposed.Any(s=>s.Contains("/")||WindowsId(s))||result.proposed.Distinct().Count()!=result.proposed.Length||
            !result.proposed.OrderBy(s=>s,StringComparer.Ordinal).SequenceEqual(reference.proposed.OrderBy(s=>s,StringComparer.Ordinal)))
            throw new InvalidDataException("ID, link or package recovery mismatch");
        Console.WriteLine("{0} alternate list: read={1}, new={2}, present={3}, repeated={4}, unverified={5}.",
            result.Store,result.read,result.additions.Length,result.available,result.duplicates,result.Unverified);
    }
    internal static int ListLab178(bool restart){
        var root=new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
        var source=Path.Combine(root.FullName,"source.dat");
        var proof=Path.Combine(root.FullName,"lists.proof");
        var docs=Path.Combine(root.FullName,"Luma");
        Guid nonce;
        if(root.Parent==null||root.Parent.Name!="laboratorio"||root.Parent.Parent==null||root.Parent.Parent.Name!="build"||
           !root.Name.StartsWith("luma-test-",StringComparison.Ordinal)||!Guid.TryParseExact(root.Name.Substring(10),"N",out nonce)||
           File.Exists(archive)||File.Exists(proof)!=restart||Directory.Exists(home)!=restart||
           File.Exists(source)==restart||Directory.Exists(docs))throw new InvalidDataException("Disposable list lab required");
        listLabRoot178=Environment.GetEnvironmentVariable("LUMA_LAB_XBOX_CATALOG_ROOT");
        if(!Lib178.LocalFolder(listLabRoot178))throw new InvalidDataException("Local metadata folder");
        var installed=Lib178.StoreGames172();
        Func<bool,HashSet<string>> catalog=lists=>{
            if(File.Exists(archive))throw new InvalidDataException("Unexpected seed");
            var cards=ReadCatalog160(installed,false,true,lists);
            var set=new HashSet<string>(cards.Select(c=>c.id));
            if(set.Count!=cards.Length||cards.Any(c=>c.start!=null||!IsRemote(c)))throw new InvalidDataException("Invalid card");
            return set;
        };
        var baseline=catalog(false);
        if(!restart){
            if(!Lib178.LocalFile(source,MaxBytes))throw new InvalidDataException("Source not ready");
            var seed=ReadArchive(source);
            var steam=seed.Where(t=>t.source=="Steam"&&KeyOf("Steam",t.token)!="").Select(t=>t.token).ToArray();
            var xbox=ProductIds178(seed);
            Console.WriteLine("List inputs before rendering: Steam={0} Xbox={1}, reference Xbox rows={2}, public product metadata available={3}",steam.Length,xbox.Length,seed.Count(t=>t.source=="Xbox"),Lib178.LocalFile(XboxMetadata172,512L<<20));
            File.Delete(source);
            if(steam.Length==0||xbox.Length==0||!Ensure(docs))throw new InvalidDataException("Both test lists are required");
            foreach(int option in new[]{1,2}){
                var ids=option==1?steam:xbox;
                var path=Path.Combine(docs,ListNames176[option]);
                var input=ids.Concat(ids.Take(1)).ToArray();
                Review176 review;
                using(var f=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                using(var w=new StreamWriter(f,Encoder176))foreach(var id in input)w.WriteLine(id);
                try{review=ReviewAt178(option,root.FullName);}
                finally{File.Delete(path);}
                if(review.previous.Length!=0||review.duplicates<1||review.additions.Any(t=>!ids.Contains(t.token)||
                   baseline.Contains(t.Key))||File.Exists(File176(review.owner)))throw new InvalidDataException("Unexpected preview");
                Console.WriteLine("{0}: supplied IDs={1}, new verified cards={2}, duplicate lines ignored={3}.",
                    review.Store,ids.Length,review.additions.Length,review.duplicates);
                CompareListForms179(review,seed,baseline,installed);
                if(review.additions.Length==0||!ConfirmList176(review)||ConfirmList176(review))
                    throw new InvalidDataException("Commit or stale review");
            }
            Directory.Delete(docs,false);
        }
        var withLists=catalog(true);
        var added=withLists.Except(baseline).OrderBy(x=>x,StringComparer.Ordinal).ToArray();
        if(!baseline.IsSubsetOf(withLists)||added.Length==0)throw new InvalidDataException("Unexpected loss");
        string digest=Lib178.NativeHash(String.Join("\n",added));
        if(!restart)File.WriteAllText(proof,digest);
        else{
            if(!Lib178.LocalFile(proof,256)||File.ReadAllText(proof)!=digest)throw new InvalidDataException("List mismatch after restart");
            foreach(int option in new[]{3,4}){
                var remove=ReviewAt178(option,root.FullName);
                if(remove.previous.Length!=added.Count(k=>k.StartsWith(option==3?"steam_":"xbox_",StringComparison.Ordinal))||
                   !ConfirmList176(remove)||ConfirmList176(remove))throw new InvalidDataException("Undo or stale review");
            }
            if(!catalog(true).SetEquals(baseline))throw new InvalidDataException("Undo changed unrelated entries");
        }
        Console.WriteLine("PASS {0}: +{1} by reviewed ID lists. No account session, no license inference. Temporary input removed.",
            restart?"independent restart and undo":"local review and apply",added.Length);
        return 0;
    }
}
