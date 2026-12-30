using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Game160=NativeLibrary159.Entry;

// Both the paired Hub and the PC resolve an opaque id against this snapshot.
// A caller cannot provide an executable, artwork filename or installation URI.
partial class Luz {
    static volatile ConsoleLibrary80.Catalog nativeShelf160;
    static long revision160=0;
    static long ShelfStamp160{
        get{var s=nativeShelf160;return s==null?0:s.stamp;}
    }
    static ConsoleLibrary80.Catalog Shelf160(IEnumerable<Game160> games,NativeOrder159 order){
        var c=new ConsoleLibrary80.Catalog{stamp=Interlocked.Increment(ref revision160)};
        var stars=new HashSet<string>(order.favorites);

        foreach(var row in games){
            if(row==null||String.IsNullOrEmpty(row.id)||row.source=="Local")continue;
            Guid key;if(!Guid.TryParseExact(row.guid,"D",out key))continue;
            var e=AsLocal159(row);
            e.installed=row.start!=null;e.storeId=row.token;e.favorite=stars.Contains(row.id);
            e.native160=row;
            string last;
            if(order.last160.TryGetValue(row.id,out last))e.last=last;
            long time;
            if(order.played160.TryGetValue(row.id,out time))e.seconds=time;
            History159 old;
            if(order.history.TryGetValue(row.id,out old)){
                e.unlocked=old.wins;e.total=old.total;e.seconds+=old.seconds;
            }
#if LUMA_PARITY
            e.platform=ClassicHost.Platform(row);
            // The Hub sends only a Boolean. Preserve the opaque artwork request
            // until a visible card calls ConsoleLibrary80.Cover, which resolves
            // the exact native game and still prefers the retained local image.
            e.cover=row.cover;
            if(String.IsNullOrWhiteSpace(e.cover)){
                string retained=ClassicArchive.Art(row);
                if(NativeLibrary159.LocalFile(retained,8<<20))e.cover=retained;
            }
#else
            e.cover=row.cover;
#endif
            if(String.IsNullOrWhiteSpace(e.cover))e.cover="";
            c.items[ConsoleLibrary80.Key(e.id)]=e;
        }
        return c;
    }
    sealed partial class NativeView159 {
        void AnnounceShelf160(){if(!preview)nativeShelf160=Shelf160(all,order);}
        internal void ReviewFromHub160(string id){
            if(busy||working160||migration159!=null||fetching160)return;
            var item=all.FirstOrDefault(x=>x.id==id);
            if(item==null||!Remote160(item))return;
            Go160("Store");int index=Array.IndexOf(visible,item);
            if(index<0)return;
            PointAt(index);OpenPage160("install");
        }
    }
    // Both async scans may finish after the launcher has been opened and
    // closed. Never replace a newer desktop snapshot with that older scan.
    int trayScan160;
    void TrayShelf160(Game160[] games,int ticket){
        if(ticket!=trayScan160||stopSheet154||IsDisposed||HasNative159)return;
        NativeOrder159 profile;
#if LUMA_PARITY
        try{profile=ClassicHost.TrayOrder();}
        catch{profile=new NativeOrder159();}
        nativeShelf160=SharedShelf(games,profile);
#else
        try{profile=NativeView159.ActiveOrder160();}
        catch{profile=new NativeOrder159();} // read-only fallback, never overwrite an invalid file
        nativeShelf160=Shelf160(games,profile);
#endif
    }
    async void LoadShelf160(){
        int ticket=++trayScan160;
#if LUMA_PARITY
        // A tray-only session has not constructed WpfLibrary161 yet. Use the
        // same Luma-owned index for profile GUIDs and imported cover files.
        if(!HasNative159)try{ClassicArchive.Load();}
        catch{Hint154("Archivo de portadas ilegible. Se conserva la copia original.");}
#endif
        try{
            var games=await Task.Run(()=>NativeLibrary159.Read());
            if(ticket!=trayScan160||stopSheet154||IsDisposed||HasNative159)return;
            nativeList159=games;
#if LUMA_PARITY
            // Send one complete shelf. The transient installed-only list used to
            // drop the player's archived cards and invalidate mobile taps.
            var all=await Task.Run(()=>ClassicHost.Scan189(games));
#else
            TrayShelf160(games,ticket);
            var all=await Task.Run(()=>games.Concat(NativeStores160.Read(games,false)).ToArray());
#endif
            TrayShelf160(all,ticket);
        }catch{}
    }
    bool ViaNative160(Game160 entry,bool install){
        if(entry==null||entry.source=="Local"||(entry.start==null)!=install||stopSheet154||IsDisposed)return false;
        var catalog=nativeShelf160;
        ConsoleLibrary80.Entry known;
        if(catalog==null||!catalog.items.TryGetValue(ConsoleLibrary80.Key(entry.guid),out known)||known.native160!=entry)return false;
        if(nativePid159>0||nativeRequest159!=""&&DateTime.UtcNow<nativeDeadline159)return false;
#if LUMA_PARITY
        // RemoteSuite already runs this validated request on the UI thread.
        if(InvokeRequired||wide154!=null||sheet154!=null)return false;
        OpenNative159();
        return HasNative159&&native159.Queue161(entry.id,install);
#else
        if(install){
            BeginInvoke((Action)delegate{
                OpenNative159();
                if(HasNative159)native159.QueueReview160(entry.id);
            });
            return true;
        }
        string error=NativeLibrary159.Launch(entry);
        if(!String.IsNullOrEmpty(error))return false;
        BeginInvoke((Action)delegate{
            nativeDeadline159=DateTime.UtcNow.AddMinutes(3);nativeRequest159=entry.id;scan115=next115=0;
        });
        return true;
#endif
    }
    sealed partial class NativeView159 {
        string reviewKey160="";
        internal void QueueReview160(string key){
            if(busy||expanding160||deferred160!=null){reviewKey160=key;return;}
            ReviewFromHub160(key);
        }
    }
}
