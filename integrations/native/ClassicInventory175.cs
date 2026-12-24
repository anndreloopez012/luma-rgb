using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

// Steam activity is useful on a machine where achievements have never been
// downloaded. A catalog entry here is not a license or a permission to install.
// Read just the play counters under the active user's game branch. Never pass
// through a launch option, executable, command line or other configuration.
internal static partial class NativeCommunity160 {
    const long FirstSteamDay175=1063324800L;
    static readonly string[] GamePath175={"UserLocalConfigStore","Software","Valve","Steam","apps"};
    static readonly Regex GameCounter175=new Regex("^\"(Playtime|LastPlayed)\"[ \\t]+\"([1-9][0-9]{0,9})\"$",
        RegexOptions.CultureInvariant|RegexOptions.IgnoreCase,TimeSpan.FromMilliseconds(25));
    internal static HashSet<uint> PlayedIds175(TextReader reader,long now){
        var empty=new HashSet<uint>();
        var played=new HashSet<uint>();
        var seen=new HashSet<uint>();
        var conflict=new HashSet<uint>();
        int depth=0,matched=0,total=0;
        uint current=0;
        bool valid=false;
        int flags=0;
        string header=null;
        string line;
        while((line=reader.ReadLine())!=null){
            total+=line.Length+1;
            if(total>(4<<20)||line.Length>65536)return empty;
            string s=line.Trim();
            if(s=="{"){
                if(header==null||++depth>32)return empty;
                if(depth==matched+1&&matched<GamePath175.Length&&String.Equals(header,GamePath175[matched],StringComparison.OrdinalIgnoreCase))matched++;
                else if(matched==5&&depth==6){
                    if(!SteamId(header)||!UInt32.TryParse(header,NumberStyles.None,CultureInfo.InvariantCulture,out current))current=0;
                    if(current>0&&!seen.Add(current))conflict.Add(current);
                    if(seen.Count>20000)return empty;
                    valid=false;flags=0;
                }
                header=null;
                continue;
            }
            if(s=="}"){
                if(depth==0)return empty;
                if(matched==5){
                    if(depth==6&&current!=0&&valid)played.Add(current);
                    if(depth==5){
                        played.ExceptWith(conflict);
                        return played;
                    }
                }
                if(matched==depth)matched--;
                depth--;header=null;
                continue;
            }
            if(s==""||s.StartsWith("//",StringComparison.Ordinal))continue;
            header=s.Length>2&&s[0]=='"'&&s[s.Length-1]=='"'&&s.IndexOf('"',1)==s.Length-1?
                (s.Length<=32?s.Substring(1,s.Length-2):""):null;
            if(matched!=5||depth!=6||current==0||s.Length>64)continue;
            var m=GameCounter175.Match(s);
            uint n;
            if(!m.Success||!UInt32.TryParse(m.Groups[2].Value,NumberStyles.None,CultureInfo.InvariantCulture,out n))continue;
            // Reject ambiguous counters, impossible durations and future dates.
            bool date=String.Equals(m.Groups[1].Value,"LastPlayed",StringComparison.OrdinalIgnoreCase);
            int bit=date?1:2;
            if((flags&bit)!=0)conflict.Add(current);
            flags|=bit;
            valid|=date?n>=FirstSteamDay175&&n<=now+86400:n<=(now-FirstSteamDay175)/60;
        }
        return empty; // no complete user games block
    }
    static HashSet<uint> SteamPlayed175(string folder){
        try{
            string path=Path.Combine(folder,"localconfig.vdf");
            if(NativeLibrary159.LocalFile(path,4<<20)){
                var before=File.GetLastWriteTimeUtc(path);
                using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
                using(var input=new StreamReader(file,new UTF8Encoding(false,true))){
                    long length=file.Length;
                    if(length>0&&length<=(4<<20)){
                        var ids=PlayedIds175(input,(DateTime.UtcNow.Ticks-621355968000000000L)/TimeSpan.TicksPerSecond);
                        if(length==file.Length&&File.GetLastWriteTimeUtc(path)==before)return ids;
                    }
                }
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}catch(DecoderFallbackException){}catch(RegexMatchTimeoutException){}
        return new HashSet<uint>();
    }
    // Diagnostics only. Catalog metadata without account evidence never creates a game.
    internal static int WindowsMetadata175(IEnumerable<string> absent){
        try{
            var ids=new HashSet<uint>(absent.Where(SteamId).Select(x=>UInt32.Parse(x,CultureInfo.InvariantCulture)));
            if(ids.Count==0)return 0;
            string root=NativeStores160.SteamRoot();
            if(String.IsNullOrEmpty(root))return -1;
            string shards=Path.Combine(root,@"appcache\appinfo");
            if(!NativeLibrary159.LocalFolder(shards))return -1;
            var rows=new Dictionary<uint,string>();
            ReadSmartShards(shards,ids,rows);
            return rows.Count;
        }catch(IOException){return -1;}catch(UnauthorizedAccessException){return -1;}
    }
    internal static bool PlayedChecks175(){
        var open=String.Join("",GamePath175.Select(part=>"\""+part+"\"\n{\n"));
        Func<string,string,string> app=(id,rows)=>"\""+id+"\"\n{\n"+rows+"\n}\n";
        Func<string,HashSet<uint>> check=text=>PlayedIds175(new StringReader(text),1800000000L);
        string one=app("1","\"LastPlayed\" \"1740000000\""),two=app("2","\"playTIME\"\t\t\"12\"");
        string rest=app("3","\"Playtime\" \"0\"")+app("04","\"Playtime\" \"4\"")+app("5","\"LastPlayed\" \"4294967295\"")+
            app("6","\"LaunchOptions\" \"Playtime\"")+app("7",app("fake","\"Playtime\" \"1\""))+
            app("8","\"LastPlayed\" \"12\"")+app("9","\"Playtime\" \"9999999999\"")+
            app("10","\"Playtime\" \"42\"\n\"Playtime\" \"57\"");
        return check(open+one+two+rest+"}\n").SetEquals(new uint[]{1,2})&&
            check(open+one+two+one+"}\n").SetEquals(new uint[]{2})&&
            check(open+one).Count==0&&check(open.Replace("Software","Other")+one+"}\n").Count==0&&
            check(open+one+"}\n"+two).SetEquals(new uint[]{1});
    }
}
