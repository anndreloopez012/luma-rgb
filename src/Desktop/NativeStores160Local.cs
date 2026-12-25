using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Script.Serialization;
using Microsoft.Win32;
using Library160=NativeLibrary159;
using Object160=System.Collections.Generic.Dictionary<string,object>;

internal static partial class NativeStores160 {
    internal static string SteamRoot(){
        try{
            string dir=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath","") as string;
            if(!String.IsNullOrEmpty(dir)&&Library160.LocalFolder(dir.Replace('/','\\')))return dir.Replace('/','\\');
        }catch{}
        return "";
    }
    static string EpicDir(){
        try{
            var egl=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Epic Games\EpicGamesLauncher","AppDataPath","") as string;
            if(Library160.LocalFolder(egl))return egl;
        }catch{}
        return Path.Combine(local,"com.epicgames.eglv2");
    }
    static object Field(Object160 record,string field){
        object result;
        return record!=null&&record.TryGetValue(field,out result)?result:null;
    }
    static string Value(Object160 row,string key){return Field(row,key) as string??"";}
    static IEnumerable<Object160> Rows(Object160 row,string key){
        var array=Field(row,key)as IList;
        return array==null?Enumerable.Empty<Object160>():array.Cast<object>().Take(256).OfType<Object160>();
    }
    static bool Contains(Object160 row,string key,string value){
        var array=Field(row,key)as IList;
        return array!=null&&array.Cast<object>().Take(256).OfType<string>().Contains(value);
    }
    static Dictionary<string,Title> Epic(string egl){
        string file=Path.Combine(egl,@"cache\prod\catalog-cache.json");
        if(!Library160.LocalFile(file,24<<20))return new Dictionary<string,Title>();
        return EpicIndex(File.ReadAllText(file,Encoding.UTF8));
    }
    // Catalog metadata can survive sign-out. Treat it as a cache, never as
    // proof of ownership. Require the launcher to validate before installation.
    internal static Dictionary<string,Title> EpicIndex(string text){
        var json=new JavaScriptSerializer{RecursionLimit=32,MaxJsonLength=24<<20};
        var items=Field(json.Deserialize<Object160>(text),"items") as Object160;
#if LUMA_PARITY
        return EpicGames178(items);
    }
    static Dictionary<string,Title> EpicGames178(Object160 items){
#endif
        var tickets=new Dictionary<string,Title>();var ambiguous=new HashSet<string>();
        if(items==null)return tickets;
        foreach(var entry in items.Take(Limit)){
            var item=Field(entry.Value as Object160,"item")as Object160;
            string id=Value(item,"id"),ns=Value(item,"namespace"),name=Value(item,"title");
            if(entry.Key!=id||!Library160.SafeProduct(ns)||!Library160.SafeProduct(id)||String.IsNullOrWhiteSpace(name)||
                Value(item,"itemType")!="DURABLE"||Value(item,"status")!="ACTIVE"||Field(item,"mainGameItem")!=null)continue;
            var tags=Rows(item,"categories").Select(x=>Value(x,"path")).ToArray();
            if(!tags.Contains("games")||tags.Any(t=>t=="digitalextras"||t=="software"||t=="engines"||t.StartsWith("addons",StringComparison.Ordinal)))continue;
            var apps=Rows(item,"releaseInfo").Where(r=>Contains(r,"platform","Windows")||Contains(r,"platform","Win32"))
                .Select(r=>Value(r,"appId")).Where(Library160.SafeProduct).Distinct().ToArray();
            if(apps.Length!=1)continue;
            var row=new Title("Epic",apps[0],name){ns=ns,catalog=id};
            row.posters=Rows(item,"keyImages").Where(image=>new[]{"DieselGameBoxTall","OfferImageTall","Thumbnail"}.Contains(Value(image,"type")))
                .Select(image=>Value(image,"md5")).Where(key=>Match(key,"[a-fA-F0-9]{32}")).ToArray();
            if(tickets.ContainsKey(row.Key))ambiguous.Add(row.Key);
            else Add(tickets,row);
        }
        foreach(var k in ambiguous)tickets.Remove(k);
        return tickets;
    }

    // Galaxy's licensed library can include Steam when the user already
    // synchronized it. Epic requires its own artifact mapping. Read only release
    // identifiers and title JSON, never account, authorization or token tables.
    static Title[] Galaxy(){
        string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            @"GOG.com\Galaxy\storage\galaxy-2.0.db");
        return Library160.LocalFile(path,1L<<30)?ReadGalaxy(path):new Title[0];
    }
    const string Query=
        "SELECT r.releaseKey,g.value FROM LibraryReleases r "+
        "JOIN LicensedReleases l ON l.libraryId=r.id "+
        "JOIN ReleaseProperties p ON p.releaseKey=r.releaseKey "+
        "JOIN GamePieces g ON g.releaseKey=r.releaseKey "+
        "JOIN GamePieceTypes t ON t.id=g.gamePieceTypeId "+
        "WHERE l.isOwned=1 AND p.isDlc=0 AND p.isVisibleInLibrary=1 AND t.type='title' "+
        "AND length(r.releaseKey)<150 AND length(g.value)<2048 "+
        "AND (r.releaseKey GLOB 'gog_*' OR r.releaseKey GLOB 'steam_*') LIMIT 20000";
    const string Engine="winsqlite3.dll";
    [DllImport(Engine,CallingConvention=CallingConvention.Cdecl),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern int sqlite3_open_v2(byte[] file,out IntPtr db,int flags,IntPtr vfs);
    [DllImport(Engine,CallingConvention=CallingConvention.Cdecl),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern int sqlite3_close(IntPtr db);
    [DllImport(Engine,CallingConvention=CallingConvention.Cdecl),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern int sqlite3_prepare_v2(IntPtr db,byte[] sql,int size,out IntPtr query,IntPtr tail);
    [DllImport(Engine,CallingConvention=CallingConvention.Cdecl),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern int sqlite3_step(IntPtr statement);
    [DllImport(Engine,CallingConvention=CallingConvention.Cdecl),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern IntPtr sqlite3_column_text16(IntPtr statement,int col);
    [DllImport(Engine,CallingConvention=CallingConvention.Cdecl),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern int sqlite3_finalize(IntPtr statement);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]delegate int Progress(IntPtr p);
    [DllImport(Engine,CallingConvention=CallingConvention.Cdecl),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern void sqlite3_progress_handler(IntPtr db,int interval,Progress check,IntPtr context);
    internal static Title GalaxyRow(string key,string content){
        if(String.IsNullOrEmpty(key)||String.IsNullOrEmpty(content)||content.Length>2048)return null;
        int pos=key.IndexOf('_');if(pos<1)return null;
        string provider=key.Substring(0,pos),id=key.Substring(pos+1);
        string store=provider=="gog"?"GOG":provider=="steam"?"Steam":"";
        if(KeyOf(store,id)=="")return null;
        string name=Value(Json().Deserialize<Object160>(content),"title");
        return String.IsNullOrWhiteSpace(name)?null:new Title(store,id,name);
    }
    static Title[] ReadGalaxy(string path){
        // Read the last checkpoint only. READONLY + URI + PRIVATECACHE and
        // immutable=1 avoid creating sidecars or holding the live database lock.
        string uri=new Uri(path).AbsoluteUri+"?mode=ro&immutable=1";
        IntPtr db=IntPtr.Zero,statement=IntPtr.Zero;
        var clock=Stopwatch.StartNew();
        Progress stop=p=>clock.ElapsedMilliseconds>1700?1:0;
        var list=new List<Title>();
        try{
            if(sqlite3_open_v2(Encoding.UTF8.GetBytes(uri+"\0"),out db,1|64|0x40000,IntPtr.Zero)!=0)return list.ToArray();
            sqlite3_progress_handler(db,5000,stop,IntPtr.Zero);
            if(sqlite3_prepare_v2(db,Encoding.UTF8.GetBytes(Query+"\0"),-1,out statement,IntPtr.Zero)!=0)return list.ToArray();
            int code;
            while((code=sqlite3_step(statement))==100){
                try{
                    var entry=GalaxyRow(Marshal.PtrToStringUni(sqlite3_column_text16(statement,0)),
                        Marshal.PtrToStringUni(sqlite3_column_text16(statement,1)));
                    if(entry!=null)list.Add(entry);
                }catch{}
            }
            return code==101?list.ToArray():new Title[0];
        }finally{
            if(statement!=IntPtr.Zero)sqlite3_finalize(statement);
            if(db!=IntPtr.Zero)sqlite3_close(db);
            GC.KeepAlive(stop);
        }
    }
}
