using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Collections.Generic;

partial class Luz {
    // Publish complete snapshots. The Hub worker never edits a WinForms list.
    sealed class Shelf102 {
        internal readonly List<Shortcut> items;
        internal readonly Dictionary<string,Shortcut> byId;
        internal readonly Dictionary<string,ConsoleLibrary80.Entry> pictures;
        internal readonly DateTime created=DateTime.UtcNow;
        internal readonly long stamp;
        internal readonly bool invalid;
        internal readonly string json;
        internal Shelf102(List<Shortcut> apps,Dictionary<string,ConsoleLibrary80.Entry> art,long version,bool broken){
            items=apps;pictures=art;stamp=version;invalid=broken;
            byId=apps.GroupBy(x=>x.id).ToDictionary(g=>g.Key,g=>g.First());
            foreach(var app in apps){
                if(app.game!=null)AddAlias152(app.session127,app);
                if(app.legacy152!=null)AddAlias152(app.legacy152,app);
            }
            json=Json4(items);
        }
        internal void AddAlias152(string alias,Shortcut app){
            if(String.IsNullOrEmpty(alias)||byId.ContainsKey(alias))return;
            byId[alias]=app;
            if(app.cover&&app.game!=null)pictures[alias]=app.game;
        }
        internal Dictionary<string,string> Aliases152(){
            return byId.Where(x=>x.Key!=x.Value.id).ToDictionary(x=>x.Key,x=>x.Value.id);
        }
    }
    readonly object scan102=new object();
    volatile Shelf102 currentShelf102;
    Shelf102 Acquire102(bool force){
        var old=currentShelf102;
        if(!force&&old!=null&&old.stamp==ShelfStamp160&&DateTime.UtcNow-old.created<TimeSpan.FromSeconds(12))return old;
        // Readers may keep using a complete snapshot during a refresh.
        if(!Monitor.TryEnter(scan102,old==null?6000:0))return currentShelf102;
        try{
            if(currentShelf102!=old&&currentShelf102!=null)return currentShelf102;
            var next=Collect102();
            if(next.invalid&&old!=null)return old;
            if(!next.invalid)sharedShelf152=next;
            return currentShelf102=next;
        }catch(IOException){return old;}
        catch(UnauthorizedAccessException){return old;}
        finally{Monitor.Exit(scan102);}
    }
    void LoadLibrary(){
        var batch=Acquire102(true);
        if(batch==null)return;
        library.Clear();library.AddRange(batch.items);
        favRevision=-1;
        imported80=batch.stamp;covers80=batch.pictures;
    }
    string LibraryResponse102(){
        var batch=Acquire102(false);
        if(batch==null)return null;
#if LUMA_PARITY
        // An acquisition can still be building the new player's shelf. Never
        // send another player's favorites, history or active game in that gap.
        return LibraryPayload175(batch,nativeShelf160,nativeGame159,Windows4(""));
    }
    static string LibraryPayload175(Shelf102 batch,ConsoleLibrary80.Catalog source,string playing,string windows){
        if(!Coherent175(batch,source))return null;
#else
        string windows=Windows4("");
#endif
        var latest=batch.items.Where(x=>x.game!=null&&x.installed&&!x.downloading&&!String.IsNullOrEmpty(x.last)&&x.source!="Moonlight")
            .OrderByDescending(x=>x.last,StringComparer.Ordinal).FirstOrDefault();
        return "{\"apps\":"+batch.json+",\"aliases152\":"+Json4(batch.Aliases152())+",\"windows\":"+windows+
#if LUMA_PARITY
            ",\"profile175\":"+Json4(source.profile175)+",\"revision175\":"+Json4(source.stamp)+
            ",\"command179\":"+Json4(source.command179)+
            ",\"playing127\":"+Json4(SharedPlaying173(batch,playing))+
#else
            ",\"playing127\":"+Json4(nativeGame159!=""?nativeGame159:Smart115.ConsoleGames(stream115).FirstOrDefault()??"")+
#endif
            ",\"from127\":"+Json4(latest==null?"":latest.id)+",\"to127\":"+Json4(latest==null?"":StreamIdentity127(latest.session127))+"}";
    }
    string Activity127(bool games,bool testServer188=false){
        var batch=games?Acquire102(false):null;
#if LUMA_PARITY
        return ActivityPayload173(batch,nativeGame159,nativeShelf160,testServer188?ClassicRemote.Mobile188():Streaming100.Read(),
            batch==null?null:batch.items.Where(x=>NamedApp152(x.id)).Select(x=>x.id).ToArray());
#else
        var transfers=batch==null?null:batch.items.Where(x=>x.downloading).Take(48)
            .Select(x=>new{x.id,x.session127,x.percent127,x.name,x.source,x.review127}).ToArray();
        var active=games?(nativeGame159!=""?nativeGame159:Smart115.ConsoleGames(stream115).FirstOrDefault()??""):null;
        Shortcut selected=null;
        if(batch!=null&&active!="")batch.byId.TryGetValue(active,out selected);
        return Json4(new{events=ConsoleLibrary80.Read().events,stream=Streaming100.Read(),
            named152=batch==null?null:batch.items.Where(x=>NamedApp152(x.id)).Select(x=>x.id).ToArray(),
            game152=selected==null?null:new{selected.id,selected.name,selected.source,selected.session127},
            playing127=active,transfers});
#endif
    }
    static IEnumerable<string> Files102(string root,string mask,bool recursive){
        if(!Directory.Exists(root))yield break;
        var stack=new Stack<string>();stack.Push(root);
        int visited=0;
        while(stack.Count!=0&&visited++<4096){
            string dir=stack.Pop();string[] files;
            try{
                if((File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)continue;
                files=Directory.GetFiles(dir,mask);
                if(recursive)foreach(string child in Directory.GetDirectories(dir))stack.Push(child);
            }catch(IOException){continue;}catch(UnauthorizedAccessException){continue;}
            foreach(string file in files)yield return file;
        }
    }
    static IEnumerable<string> Manifests102(){
        var list=new List<string>();
        try{foreach(string path in SteamFiles())list.Add(path);}
        catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
        return list;
    }
    static string VdfId102(string target){
        const string route="steam://rungameid/";
        return target!=null&&target.StartsWith(route,StringComparison.Ordinal)?target.Substring(route.Length):"";
    }
    static bool SteamReady102(string file,string data,string id,out bool busy){
        long amount,done;
        busy=long.TryParse(Vdf(data,"BytesToDownload"),out amount)&&amount>0&&
            long.TryParse(Vdf(data,"BytesDownloaded"),out done)&&done<amount;
        var folder=Vdf(data,"installdir");
        return !String.IsNullOrWhiteSpace(id)&&Vdf(data,"appid")==id&&
            !String.IsNullOrWhiteSpace(folder)&&folder!="."&&folder!=".."&&folder.IndexOfAny(Path.GetInvalidFileNameChars())<0&&
            Directory.Exists(Path.Combine(Path.GetDirectoryName(file),"common",folder));
    }
}
