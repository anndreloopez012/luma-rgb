using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

internal static partial class NativeCommunity160 {
    // Only currently selected Galaxy account, GOG-owned product and its achievement
    // cache. No tokens, command URLs, non-GOG services, authentication or writes.
    static class GalaxyData {
        const string sql=@"SELECT a.apikey,
          (SELECT l.name FROM LocalizedAchievements l JOIN Languages g ON l.languageId=g.id
              WHERE l.gameReleaseKey=a.gameReleaseKey AND l.apikey=a.apikey AND g.code IN ('es-ES','es-MX','en-US')
              ORDER BY CASE g.code WHEN 'es-ES' THEN 0 WHEN 'es-MX' THEN 1 ELSE 2 END LIMIT 1),
          (SELECT l.description FROM LocalizedAchievements l JOIN Languages g ON l.languageId=g.id
              WHERE l.gameReleaseKey=a.gameReleaseKey AND l.apikey=a.apikey AND g.code IN ('es-ES','es-MX','en-US')
              ORDER BY CASE g.code WHEN 'es-ES' THEN 0 WHEN 'es-MX' THEN 1 ELSE 2 END LIMIT 1),
          a.isVisible,u.isUnlocked, u.unlockTime, a.imageUnlockedUrl, a.imageLockedUrl
          FROM Achievements a JOIN UserAchievements u ON u.gameReleaseKey=a.gameReleaseKey AND u.apikey=a.apikey
          WHERE a.gameReleaseKey=?1 AND u.userId=?2 LIMIT 4001";
        [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_open_v2(byte[] path,out IntPtr handle,int flags,IntPtr vfs);
        [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_close(IntPtr db);
        [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_prepare_v2(IntPtr db,byte[] sql,int count,out IntPtr statement,IntPtr tail);
        [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_bind_text(IntPtr statement,int index,byte[] value,int length,IntPtr destructor);
        [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_step(IntPtr statement);
        [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_finalize(IntPtr statement);
        [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]static extern IntPtr sqlite3_column_text16(IntPtr statement,int index);
        [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_column_bytes16(IntPtr statement,int index);
        [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]static extern void sqlite3_progress_handler(IntPtr db,int ops,Check check,IntPtr state);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]delegate int Check(IntPtr state);
        static byte[] Z(string s){return Encoding.UTF8.GetBytes(s+"\0");}
        static string Column(IntPtr stmt,int col){
            var ptr=sqlite3_column_text16(stmt,col);
            if(ptr==IntPtr.Zero)return "";
            int size=sqlite3_column_bytes16(stmt,col);
            return size<=0||size>16384?"":Marshal.PtrToStringUni(ptr,size/2);
        }
        // List and grid need only counts, never the text, image paths or account data
        // for thousands of achievements. One query covers the active GOG profile.
        const string totalsSql=@"SELECT a.gameReleaseKey,COUNT(*),SUM(u.isUnlocked)
          FROM Achievements a JOIN UserAchievements u ON u.gameReleaseKey=a.gameReleaseKey AND u.apikey=a.apikey
          WHERE a.gameReleaseKey GLOB 'gog_[0-9]*' AND u.userId=?1
          GROUP BY a.gameReleaseKey HAVING count(*) BETWEEN 1 AND 4000 AND count(DISTINCT a.apikey)=count(*)
          AND sum(CASE WHEN u.isUnlocked IN (0,1) THEN 0 ELSE 1 END)=0 LIMIT 8193";
        static bool Query(string file,string user,string product,Func<IntPtr,bool> visit){
            if(!Regex.IsMatch(user??"",@"\A[0-9]{17,20}\z")||(product!=null&&!SteamId(product))||!NativeLibrary159.LocalFile(file,1L<<30))return false;
            IntPtr db=IntPtr.Zero,stmt=IntPtr.Zero;
            var clock=System.Diagnostics.Stopwatch.StartNew();
            Check timeout=ignored=>clock.ElapsedMilliseconds>1600?1:0;
            try{
                // SQLITE_OPEN_READONLY, no extensions or externally supplied SQL.
                if(sqlite3_open_v2(Z(file),out db,1,IntPtr.Zero)!=0)return false;
                sqlite3_progress_handler(db,2000,timeout,IntPtr.Zero);
                if(sqlite3_prepare_v2(db,Z("PRAGMA trusted_schema=OFF"),-1,out stmt,IntPtr.Zero)!=0||sqlite3_step(stmt)!=101)return false;
                sqlite3_finalize(stmt);stmt=IntPtr.Zero;
                if(sqlite3_prepare_v2(db,Z(product==null?totalsSql:sql),-1,out stmt,IntPtr.Zero)!=0)return false;
                if(product!=null&&sqlite3_bind_text(stmt,1,Z("gog_"+product),-1,new IntPtr(-1))!=0)return false;
                if(sqlite3_bind_text(stmt,product==null?1:2,Z(user),-1,new IntPtr(-1))!=0)return false;
                int flag;
                while((flag=sqlite3_step(stmt))==100)if(!visit(stmt))return false;
                return flag==101;
            }catch{return false;}
            finally{
                if(stmt!=IntPtr.Zero)sqlite3_finalize(stmt);
                if(db!=IntPtr.Zero)sqlite3_close(db);GC.KeepAlive(timeout);
            }
        }
        internal static Dictionary<string,Result> Totals(string file,string user){
            var values=new Dictionary<string,Result>();
            bool ok=Query(file,user,null,stmt=>{
                string key=Column(stmt,0);
                if(!key.StartsWith("gog_",StringComparison.Ordinal)||!SteamId(key.Substring(4)))return true;
                int total,won;
                if(values.Count>=8192||!int.TryParse(Column(stmt,1),out total)||!int.TryParse(Column(stmt,2),out won)||
                   total<1||total>4000||won<0||won>total)return false;
                values.Add(key.Substring(4),new Result{total=total,unlocked=won});
                return true;
            });
            return ok?values:null;
        }
        internal static Result Local(string file,string user,string product){
            if(!SteamId(product))return null;
            var rows=new List<Item>();
            var seen=new HashSet<string>();
            bool ok=Query(file,user,product,stmt=>{
                string id=Column(stmt,0),name=Column(stmt,1),description=Column(stmt,2);
                var earned=Column(stmt,4);
                bool won=earned=="1",hidden=Column(stmt,3)!="1";
                if(rows.Count>=4000||id==""||!seen.Add(id)||earned!="0"&&!won)return false;
                if(name=="")name="Logro "+(rows.Count+1);
                DateTime date;
                long seconds=DateTime.TryParseExact(Column(stmt,5),"yyyy-MM-dd HH:mm:ss",CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal|DateTimeStyles.AdjustToUniversal,out date)?(long)(date-Epoch).TotalSeconds:0;
                rows.Add(Medal(name,description,won,hidden,seconds,product,GogIcon(Column(stmt,won?6:7))));
                return true;
            });
            return ok?Set("GOG · Galaxy",rows,rows.Count,rows.Count(x=>x.unlocked)):null;
        }
    }
    static string GalaxyUser(){
        const string key=@"HKEY_CURRENT_USER\Software\GOG.com\Galaxy\settings";
        return Convert.ToString(Registry.GetValue(key,"userId",""));
    }
    static string GalaxyFile(){
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),@"GOG.com\Galaxy\storage\galaxy-2.0.db");
    }
    static Result GalaxyAwards(string product){
        string user=GalaxyUser();
        var data=GalaxyData.Local(GalaxyFile(),user,product);
        return user==GalaxyUser()?data:null;
    }
}
