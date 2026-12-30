using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

internal static partial class NativeStores160 {
    // This optional list is NOT joined to the automatic acquisition path.
    // A subscription record can persist after a game leaves the catalogue.
    // Only public product IDs reach the picker. No account tables are read.
    const string XboxSubscription188=
        "SELECT DISTINCT substr(r.releaseKey,9),'subscription' FROM LibraryReleases r "+
        "JOIN LicensedReleases l ON l.libraryId=r.id "+
        "JOIN SubscriptionReleases s ON s.licenseId=l.libraryId "+
        "JOIN ReleaseProperties p ON p.releaseKey=r.releaseKey "+
        "WHERE l.isOwned=0 AND p.isDlc=0 AND p.isVisibleInLibrary=1 "+
        "AND substr(r.releaseKey,1,8)='xboxone_' AND length(r.releaseKey) BETWEEN 9 AND 18 LIMIT 1025";

    static Title[] XboxSubscriptions188(){
        string galaxy=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            @"GOG.com\Galaxy\storage\galaxy-2.0.db");
        if(!NativeLibrary159.LocalFile(XboxMetadata172,512L<<20)||!NativeLibrary159.LocalFile(galaxy,1L<<30))
            return new Title[0];
        var watch=Stopwatch.StartNew();
        string[] ids;
        using(var db=new XboxSnapshot172(galaxy,watch))
            ids=db.Read(XboxSubscription188,1024).Keys.Where(XboxTitleId172).ToArray();
        if(ids.Length==0)return new Title[0];
        using(var db=new XboxSnapshot172(XboxMetadata172,watch)){
            var titles=db.Catalog("product_altid_titleid",ids);
            var summaries=db.Catalog("product_summary",ids.Select(id=>CacheProduct172(titles,id)).Where(x=>x!=""));
            var candidates=new List<XboxCandidate172>();
            foreach(string id in ids){
                string code=CacheProduct172(titles,id),text;
                if(code==""||!summaries.TryGetValue(code,out text))continue;
                var candidate=XboxSummary172(id,code,text);
                if(candidate!=null)candidates.Add(candidate);
            }
            var families=db.Catalog("product_altid_pfn",candidates.Select(c=>c.family));
            var matches=new Dictionary<string,Title>();
            MergeXbox172(matches,new HashSet<string>(),candidates,families);
            return matches.Values.ToArray();
        }
    }
    internal static Review176 BrowseXbox188(){
        string owner=Owner176("Xbox");
        var old=Prior176("Xbox",owner);
        var ids=XboxSubscriptions188().Select(c=>c.token).ToArray();
        var installed=NativeLibrary159.StoreGames172();
        var existing=ReadCatalog160(installed,false,true,true,false)
            .Where(g=>g.source=="Xbox").ToDictionary(g=>g.id,g=>new Title("Xbox",g.token,g.name));
        var review=new Review176{option=2,owner=owner,previous=old};
        // Re-check against the installed/retained identities in both SKU and
        // package-family form. Never offer to re-add a user's existing cards.
        ReviewInput179(review,ids,existing,WithXboxCodes(installed));
        return new Review176{option=2,owner=owner,previous=old,proposed=old,
            additions=new Title[0],picker180=new SteamPicker180(review.additions,"Xbox")};
    }
}
