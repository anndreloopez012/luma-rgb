using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Library160=NativeLibrary159;

internal static partial class NativeStores160 {
    const string Prefix="luma-store:",Poster=Prefix+"cover:",Scene=Prefix+"wall:";
    static volatile ImageIndex imageIndex;
    sealed class ImageIndex {
        internal readonly Dictionary<string,Title> entries=new Dictionary<string,Title>(StringComparer.Ordinal);
        readonly string steam,egl;
        readonly string[] galaxy;
        readonly Library160.EpicArt159 epic;
        readonly Dictionary<string,string> paths=new Dictionary<string,string>();
        readonly bool useArchive;
        internal ImageIndex(string steam,string[] galaxy,string egl,Library160.EpicArt159 epic,bool useArchive){
            this.steam=steam;this.galaxy=galaxy;this.egl=egl;this.epic=epic;this.useArchive=useArchive;
        }
        internal bool HasPoster(Title row){
            if(Library160.LocalFile(CoverPath(row),8388608))return true;
            // Never invoke 800 decoders on first paint. During explicit import,
            // check the matching Steam poster, not a same-name title or a banner.
            if(row.source=="Steam"&&steam!="")
                return Library160.HasSteamPoster160(steam,row.token);
            if(row.source=="GOG")
                return galaxy.Any(cache=>Library160.HasGogPoster160(cache,row.token));
            // An Epic image, if any, is selected from its exact release metadata.
            // Keep the imported JPEG for cards omitted from the poster cache.
            if(row.source=="Epic"&&row.ns!=""&&epic!=null)
                return row.posters.Any(p=>Library160.LocalFile(Path.Combine(egl,"images",p+".jpg"),8388608));
            return false;
        }
        internal string Get(string request){
            bool wall=request.StartsWith(Scene,StringComparison.Ordinal);
            if(!wall&&!request.StartsWith(Poster,StringComparison.Ordinal))return "";
            string key=request.Substring((wall?Scene:Poster).Length);
            Title row;
            if(!entries.TryGetValue(key,out row))return "";
            lock(paths){
                string hit;
                if(paths.TryGetValue(request,out hit)&&Library160.LocalFile(hit,8388608))return hit;
                string cover="",bg="";
                try{
                    switch(row.source){
                        case "Steam":
                            if(steam!="")Library160.SteamImages160(steam,row.token,out cover,out bg);
                            break;
                        case "GOG":
                            Library160.GalaxyImages160(galaxy,row.token,out cover,out bg);break;
                        case "Epic":
                            if(epic!=null&&row.ns!=""){
                                string title;epic.Find(row.ns,row.catalog,row.token,out title,out cover,out bg);
                            }
#if LUMA_PARITY
                            else if(epic!=null){
                                // A verified utility can supply art without ever
                                // adding an installer target to the library row.
                                var extra=ArtworkExtra181(row,epic,extras178);
                                if(extra!=null){
                                    string title;epic.Find(extra.ns,extra.catalog,row.token,out title,out cover,out bg);
                                }
                            }
#endif
                            break;
                    }
                }catch{}
                if(!Library160.LocalFile(cover,8388608))cover=useArchive?Library160.NativeArt(CoverPath(row)):"";
                if(!Library160.LocalFile(bg,8388608))bg="";
#if LUMA_PARITY
                try{Library160.GalleryFallback172(galaxy,row,ref cover,ref bg);}catch{}
#endif
                if(cover!="")paths[Poster+key]=cover;
                if(bg!="")paths[Scene+key]=bg;
                return wall?bg:cover;
            }
        }
    }
    internal static string ResolveImage(string request){
        if(String.IsNullOrEmpty(request))return "";
        if(!request.StartsWith(Prefix,StringComparison.Ordinal))return request;
        var index=imageIndex;
        if(index==null||request.Length>192)return "";
        try{return index.Get(request);}catch{return "";}
    }
}
internal static partial class NativeLibrary159 {
    internal static bool HasSteamPoster160(string root,string id){
        var cache=Path.Combine(root,@"appcache\librarycache");
        var dir=Path.Combine(cache,id);
        if(LocalFile(Path.Combine(cache,id+"_library_600x900.jpg"),8388608))return true;
        return Dirs(dir,48).Concat(new[]{dir}).Any(d=>
            Files(d,"library_600x900*.jpg",32).Concat(Files(d,"library_capsule*.jpg",32)).Any(p=>LocalFile(p,8388608)));
    }
    internal static bool HasGogPoster160(string cache,string id){
        return Files(Path.Combine(cache,"gog",id),"*_glx_vertical_cover.webp",12).Any(p=>LocalFile(p,8388608));
    }
}
