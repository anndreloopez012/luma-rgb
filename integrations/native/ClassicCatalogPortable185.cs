using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using Library185=NativeLibrary159;

// Human-readable product metadata for a user-directed move to another PC.
// The checksum detects accidental edits, not ownership or publisher identity.
// Only the local, confirmed copy can supply cards. Never follow paths or
// execute commands supplied by an exchange file.
internal static partial class NativeStores160 {
    internal enum Move185 { Export, Import, Remove }
    internal sealed class Exchange185 {
        internal int seat,known;
        internal External186 external;
        internal Move185 mode;
        internal Title[] cards,next;
        internal string path,before,accepted,proof;
    }
    internal static int Seat185(){
        string path=Path.Combine(Path.GetDirectoryName(home),"players.json");
        if(!File.Exists(path))return 0;
        if(!Library185.LocalFile(path,4096))throw new InvalidDataException();
        var prefs=Json().Deserialize<ClassicHost.Options>(File.ReadAllText(path));
        if(prefs==null||!prefs.Valid())throw new InvalidDataException();
        return prefs.seat;
    }
    static string Slot185(int seat){
        if(seat<0||seat>=8)throw new InvalidDataException();
        return "J"+(seat+1);
    }
    internal static string File185(int seat){return "biblioteca-"+Slot185(seat)+".luma";}
    static string Local185(int seat){return Path.Combine(home,"portable-"+Slot185(seat)+".dat");}
    static byte[] Purpose185(int seat){return Encoder176.GetBytes("Luma.Portable.185/"+Slot185(seat));}
    static string Digest185(byte[] bytes){
        using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
    }
    static byte[] Encode185(int seat,Title[] cards){
        if(cards==null||cards.Length==0)throw new InvalidDataException();
        // Use an exact array schema. No URI, token for an account, profile
        // preferences, artwork, path, arguments, or user-specific play time.
        var tuples=Clean184(cards).Select(c=>new[]{c.source,c.token,c.name}).ToArray();
        var body=Json().Serialize(tuples);
        var prefix="LUMA-CATALOG-1/"+Slot185(seat)+"\n";
        var hash=Digest185(Encoder176.GetBytes(prefix+body));
        var result=Encoder176.GetBytes(prefix+hash+"\n"+body);
        if(result.Length>MaxBytes)throw new InvalidDataException();
        return result;
    }
    static Title[] Decode185(int seat,byte[] bytes){
        if(bytes==null||bytes.Length==0||bytes.Length>MaxBytes)throw new InvalidDataException();
        var text=Encoder176.GetString(bytes);
        var header="LUMA-CATALOG-1/"+Slot185(seat)+"\n";
        int cut=header.Length+65;
        if(!text.StartsWith(header,StringComparison.Ordinal)||text.Length<=cut||text[cut-1]!='\n')throw new InvalidDataException();
        var body=text.Substring(cut);
        if(Digest185(Encoder176.GetBytes(header+body))!=text.Substring(header.Length,64))throw new InvalidDataException();
        var values=Json().Deserialize<string[][]>(body);
        if(values==null||values.Length>Limit||values.Any(t=>t==null||t.Length!=3))throw new InvalidDataException();
        var cards=values.Select(t=>new Title(t[0],t[1],t[2])).ToArray();
        if(!Encode185(seat,cards).SequenceEqual(bytes))throw new InvalidDataException();
        return cards;
    }
    static byte[] ReadBytes185(string path){
        if(!Library185.LocalFile(path,MaxBytes))throw new InvalidDataException();
        using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
            if(stream.Length==0||stream.Length>MaxBytes)throw new InvalidDataException();
            var buffer=new byte[(int)stream.Length];
            for(int at=0;at<buffer.Length;){
                int n=stream.Read(buffer,at,buffer.Length-at);
                if(n==0)throw new EndOfStreamException();
                at+=n;
            }
            return buffer;
        }
    }
    static Title[] Open185(int seat,byte[] bytes){
        return Decode185(seat,ProtectedData.Unprotect(bytes,Purpose185(seat),DataProtectionScope.CurrentUser));
    }
    static Title[] Products185(){
        var installed=Library185.StoreGames172();
        var cards=installed.Concat(ReadCatalog160(installed,false,true,true,false))
            .Select(g=>new Title(g.source,g.source=="Xbox"&&g.start!=null?XboxInstalledFamily(g):g.token,g.name))
            .Where(c=>c.Key!="").ToArray();
        var aliases=Aliases184(cards);
        var known=new HashSet<string>(StringComparer.Ordinal);
        return Clean184(cards.Where(t=>Include184(known,aliases,t.Key))
            .OrderBy(t=>t.source,StringComparer.Ordinal).ThenBy(t=>t.name,StringComparer.CurrentCultureIgnoreCase).ToArray());
    }
    internal static Exchange185 ReviewMove185(int seat,Move185 mode){
        return Prepare185(seat,mode,Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            mode==Move185.Remove?new Title[0]:Products185());
    }
    static Exchange185 Prepare185(int seat,Move185 mode,string folder,Title[] current){
        if(Seat185()!=seat||!Enum.IsDefined(typeof(Move185),mode))throw new InvalidOperationException();
        var plan=new Exchange185{seat=seat,mode=mode};
        if(mode!=Move185.Remove){
            if(!Library185.LocalFolder(folder))throw new IOException();
            plan.path=Path.Combine(folder,"Luma",File185(seat));
        }
        if(mode==Move185.Export){
            if(File.Exists(plan.path))throw new IOException();
            plan.cards=Clean184(current);
            plan.accepted=Digest185(Encode185(seat,plan.cards));
            return plan;
        }
        if(File.Exists(Local185(seat))){
            var stored=ReadBytes185(Local185(seat));
            plan.before=Digest185(stored);
            plan.next=Open185(seat,stored);
        }else plan.next=new Title[0];
        if(mode==Move185.Remove){plan.cards=plan.next;return plan;}
        var data=ReadBytes185(plan.path);
        var received=Decode185(seat,data);
        plan.accepted=Digest185(data);
        var aliases=Aliases184(current.Concat(plan.next).Concat(received));
        var keys=new HashSet<string>(current.Concat(plan.next).Select(t=>t.Key),StringComparer.Ordinal);
        plan.cards=received.Where(t=>Include184(keys,aliases,t.Key)).ToArray();
        if(keys.Count>Limit)throw new InvalidDataException();
        plan.known=received.Length-plan.cards.Length;
        plan.next=Clean184(plan.next.Concat(plan.cards).ToArray());
        plan.proof=Digest185(Encode185(seat,plan.next));
        return plan;
    }
    static bool Same185(string path,string hash){
        return hash==null?!File.Exists(path):File.Exists(path)&&Digest185(ReadBytes185(path))==hash;
    }
    internal static bool Commit185(Exchange185 plan){
        lock(gate){
            if(plan==null||plan.cards.Length==0||plan.seat!=Seat185())return false;
            if(plan.external!=null)return CommitExport186(plan);
            int seat=plan.seat;
            bool exporting=plan.mode==Move185.Export;
            string target=exporting?plan.path:Local185(seat);
            if(!Same185(target,plan.before))return false;
            if(plan.mode==Move185.Remove){
                if(plan.before==null)return false;
                File.Delete(target);
                return true;
            }
            if(!exporting&&!Same185(plan.path,plan.accepted))return false;
            var bytes=Encode185(seat,exporting?plan.cards:plan.next);
            if(Digest185(bytes)!=(exporting?plan.accepted:plan.proof))return false;
            if(!exporting)bytes=ProtectedData.Protect(bytes,Purpose185(seat),DataProtectionScope.CurrentUser);
            var dir=Path.GetDirectoryName(target);
            if(!exporting&&!Ensure(Path.GetDirectoryName(home)))return false;
            if(bytes.Length>MaxBytes||!Ensure(dir))return false;
            var tmp=Path.Combine(dir,Guid.NewGuid().ToString("N")+".tmp");
            bool created=false;
            try{
                using(var stream=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                    created=true;stream.Write(bytes,0,bytes.Length);stream.Flush(true);
                }
                var saved=ReadBytes185(tmp);
                if(!saved.SequenceEqual(bytes)||Seat185()!=seat||!Same185(target,plan.before))return false;
                if(exporting)Decode185(seat,saved);
                else if(!Same185(plan.path,plan.accepted))return false;
                else Open185(seat,saved);
                if(plan.before==null)File.Move(tmp,target);else File.Replace(tmp,target,null);
                created=false;
                return true;
            }finally{if(created&&File.Exists(tmp))File.Delete(tmp);}
        }
    }
    static void AddPortable185(Dictionary<string,Title> cards,HashSet<string> installed,string store){
        try{
            var seat=Seat185();
            if(!File.Exists(Local185(seat)))return;
            var rows=Open185(seat,ReadBytes185(Local185(seat))).Where(c=>store==null||store==c.source).ToArray();
            var seen=new HashSet<string>(installed,StringComparer.Ordinal);seen.UnionWith(cards.Keys);
            var aliases=Aliases184(rows.Concat(cards.Values));
            if(seat!=Seat185())return;
            foreach(var row in rows)if(Include184(seen,aliases,row.Key))Add(cards,row);
        }catch{/* Invalid or unavailable supplemental cards do not replace the native catalogue. */}
    }
    internal static bool HasPortable185(int seat){return File.Exists(Local185(seat));}
}
