using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

// Treat pasted product page addresses as text, never as navigable URLs.
// Only a canonical identifier can cross the local review boundary. Do not
// accept domains by suffix, query strings, credentials, redirects or commands.
internal static partial class NativeStores160 {
    static readonly Regex SteamLine179=new Regex(
        @"\Ahttps://(?:store\.steampowered\.com/app/([1-9][0-9]{0,9})(?:/[A-Za-z0-9_-]{1,160})?|steamcommunity\.com/app/([1-9][0-9]{0,9}))/?\z",
        RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(100));
    static readonly Regex XboxLine179=new Regex(
        @"\Ahttps://(?:apps\.microsoft\.com/detail/|www\.xbox\.com/(?:[a-z]{2}-[a-zA-Z]{2}/)?games/store/[A-Za-z0-9_-]{1,160}/)([a-zA-Z0-9]{12})/?\z",
        RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(100));
    internal sealed class InvalidLine179:ArgumentException {
        internal readonly int number;
        internal InvalidLine179(int number){this.number=number;}
    }
    static string ProductLine179(string store,string text){
        if(text.Length>256)throw new InvalidDataException();
        if(store=="Xbox"&&WindowsId(text))return text;
        if(text.StartsWith("https://",StringComparison.Ordinal)){
            var link=(store=="Steam"?SteamLine179:XboxLine179).Match(text);
            if(!link.Success)throw new InvalidDataException();
            text=link.Groups[1].Success?link.Groups[1].Value:link.Groups[2].Value;
        }
        if(store=="Xbox"&&Match(text,"[a-zA-Z0-9]{12}"))return text.ToUpperInvariant();
        if(store=="Steam"&&NativeCommunity160.SteamId(text))return text;
        throw new InvalidDataException();
    }
    static bool Existing179(string key,Dictionary<string,Title> existing,HashSet<string> installed){
        return existing.ContainsKey(key)||installed.Contains(key);
    }
    // Accept family names only when both independent catalog lookups agree.
    // A line with a family name must not silently switch to another edition
    // if a stale local mapping points to an unrelated product.
    static void ResolveXbox179(Review176 review,string[] input,Dictionary<string,string> forward,
        Dictionary<string,XboxCandidate172> candidates,Dictionary<string,string> reverse,
        Dictionary<string,Title> existing,HashSet<string> installed){
        var accepted=new List<Title>();
        var seen=new HashSet<string>(review.previous,StringComparer.Ordinal);
        foreach(string line in input){
            bool pfn=WindowsId(line);
            string code=pfn?CacheProduct172(forward,line):line;
            XboxCandidate172 row;
            if(code==""||!candidates.TryGetValue(code,out row)||pfn&&!Ignore.Equals(line,row.family)||
                CacheProduct172(reverse,row.family)!=code){
                // An exact installed or archived identity remains present even
                // when metadata to resolve its other spelling is unavailable.
                if(Existing179(KeyOf("Xbox",line),existing,installed))review.available++;
                continue;
            }
            if(!seen.Add(code)){review.duplicates++;continue;}
            if(Existing179(row.game.Key,existing,installed)||Existing179(KeyOf("Xbox",row.family),existing,installed)){
                review.available++;continue;
            }
            accepted.Add(row.game);
        }
        review.additions=accepted.ToArray();
    }
    static void ReviewInput179(Review176 review,string[] input,Dictionary<string,Title> existing,HashSet<string> installed){
        string store=review.Store;
        var unique=new HashSet<string>(review.previous,StringComparer.Ordinal);
        var pending=new List<string>();
        review.read=input.Length;
        foreach(var id in input){
            if(!unique.Add(id)){review.duplicates++;continue;}
            if(store=="Steam"&&Existing179(KeyOf(store,id),existing,installed)){review.available++;continue;}
            pending.Add(id);
        }
        var wanted=pending.ToArray();
        if(store=="Steam")review.additions=Verify176(store,wanted,existing,installed);
        else if(wanted.Length>0&&NativeLibrary159.LocalFile(XboxMetadata172,512L<<20)){
            using(var db=new XboxSnapshot172(XboxMetadata172,Stopwatch.StartNew())){
                var forward=db.Catalog("product_altid_pfn",wanted.Where(WindowsId));
                var codes=wanted.Select(x=>WindowsId(x)?CacheProduct172(forward,x):x).Where(code=>code!="");
                var verified=XboxClaims176(db.Catalog("product_summary",codes));
                var reverse=db.Catalog("product_altid_pfn",verified.Values.Select(row=>row.family));
                ResolveXbox179(review,wanted,forward,verified,reverse,existing,installed);
            }
        }
        else review.available+=wanted.Count(id=>Existing179(KeyOf(store,id),existing,installed));
        review.additions=review.additions.OrderBy(t=>t.name,StringComparer.CurrentCultureIgnoreCase).ToArray();
        review.proposed=review.previous.Concat(review.additions.Select(t=>t.token)).ToArray();
    }
}
