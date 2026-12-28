using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

// Product lists only. Do not invoke a store, open private caches, import
// sessions, take commands from a file, or promote a card to an entitlement.
internal static partial class NativeStores160 {
    static void Require186(bool ok){if(!ok)throw new InvalidDataException();}
    static void Product186(Dictionary<string,Title> rows,string store,string id,string name){
        var card=new Title(store,id,name);
        Require186(Valid184(card)&&name==card.name);
        Title old;
        if(rows.TryGetValue(card.Key,out old)){
            Require186(old.token==id&&old.name==name);
            return;
        }
        rows.Add(card.Key,card);
    }
    // IPlayerService.GetOwnedGames, format=xml and include_appinfo=true.
    // The account is not in the response. The user must recognise the
    // titles before adding them to the active Steam profile.
    static Title[] SteamXml186(string text,out int skipped){
        var result=new Dictionary<string,Title>();
        var settings=new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,
            MaxCharactersInDocument=4<<20,IgnoreComments=true,IgnoreWhitespace=true};
        int total=0,count=-1;
        using(var reader=XmlReader.Create(new StringReader(text),settings)){
            reader.MoveToContent();
            Require186(!reader.HasAttributes);reader.ReadStartElement("response");
            Require186(reader.IsStartElement("game_count")&&!reader.HasAttributes);
            Require186(Int32.TryParse(reader.ReadElementContentAsString(),NumberStyles.None,
                CultureInfo.InvariantCulture,out count)&&count>0&&count<=Max176("Steam"));
            Require186(reader.IsStartElement("games")&&!reader.HasAttributes);
            reader.ReadStartElement("games");
            while(reader.IsStartElement()){
                Require186(++total<=count&&reader.Name=="message"&&!reader.HasAttributes&&!reader.IsEmptyElement);
                reader.ReadStartElement("message");
                string id=null,name=null;
                int fields=0;
                while(reader.IsStartElement()){
                    Require186(++fields<=64&&!reader.HasAttributes&&reader.NamespaceURI=="");
                    if(reader.Name=="appid"){Require186(id==null);id=reader.ReadElementContentAsString();}
                    else if(reader.Name=="name"){Require186(name==null);name=reader.ReadElementContentAsString();}
                    else reader.Skip();
                }
                reader.ReadEndElement();
                Require186(NativeCommunity160.SteamId(id)&&!String.IsNullOrWhiteSpace(name));
                if(KeyOf("Steam",id)!="")Product186(result,"Steam",id,name);
            }
            reader.ReadEndElement();reader.ReadEndElement();
            Require186(total==count&&reader.MoveToContent()==XmlNodeType.None);
        }
        skipped=total-result.Count;
        return result.Values.ToArray();
    }
    // Legendary list-games --csv, verified against 0.21.1. Delimiters and
    // doubled quotes are data inside quoted fields. Reject multiline fields
    // and records that do not represent a base game with a version.
    static string[] Fields186(string line){
        Require186(line.Length>0&&line.Length<=4096&&!line.Any(Char.IsControl));
        var fields=new string[4];
        int pos=0;
        for(int n=0;n<4;n++){
            var field=new StringBuilder();
            if(pos<line.Length&&line[pos]=='"'){
                pos++;
                bool closed=false;
                while(pos<line.Length){
                    char ch=line[pos++];
                    if(ch!='"'){field.Append(ch);continue;}
                    if(pos==line.Length||line[pos]!='"'){closed=true;break;}
                    field.Append('"');pos++;
                }
                Require186(closed);
            }else while(pos<line.Length&&line[pos]!=','){
                Require186(line[pos]!='"');field.Append(line[pos++]);
            }
            fields[n]=field.ToString();
            if(n<3)Require186(pos<line.Length&&line[pos++]==',');
        }
        Require186(pos==line.Length);
        return fields;
    }
    static Title[] EpicCsv186(string text,out int skipped){
        var result=new Dictionary<string,Title>();
        int count=0;
        using(var input=new StringReader(text)){
            Require186(input.ReadLine()=="App name,App title,Version,Is DLC");
            string line;
            while((line=input.ReadLine())!=null){
                Require186(++count<=Limit);
                var fields=Fields186(line);
                Require186(fields[3]=="True"||fields[3]=="False");
                if(fields[3]=="True"||String.IsNullOrWhiteSpace(fields[2]))continue;
                Product186(result,"Epic",fields[0],fields[1]);
            }
        }
        Require186(count>0);
        skipped=count-result.Count;
        return result.Values.ToArray();
    }

    internal sealed class External186 {
        internal string store,scope;
        internal int skipped,checkpoint;
    }
    static string Scope186(int seat,string store){
        Require186(store=="Steam"||store=="Epic");
        return Slot185(seat)+"-"+(store=="Steam"?Owner176(store):"Epic");
    }
    static string File186(string scope){return Path.Combine(home,"store-"+scope+".dat");}
    static byte[] Protect186(string scope,byte[] data){
        return ProtectedData.Protect(data,Encoder176.GetBytes("Luma.Store.186/"+scope),DataProtectionScope.CurrentUser);
    }
    // Only append. A checkpoint stores the prior index as a prefix of this
    // one atomic DPAPI snapshot. Recovery never overwrites unrelated lists.
    static byte[] Snapshot186(int seat,int checkpoint,Title[] titles){
        Require186(checkpoint>=-1&&checkpoint<titles.Length);
        return BitConverter.GetBytes(checkpoint).Concat(Encode185(seat,titles)).ToArray();
    }
    static Title[] Open186(string scope,int seat,string store,byte[] data,out int checkpoint){
        var raw=ProtectedData.Unprotect(data,Encoder176.GetBytes("Luma.Store.186/"+scope),DataProtectionScope.CurrentUser);
        Require186(raw.Length>4);
        checkpoint=BitConverter.ToInt32(raw,0);
        var titles=Decode185(seat,raw.Skip(4).ToArray());
        Require186(titles.All(t=>t.source==store)&&checkpoint>=-1&&checkpoint<titles.Length);
        return titles;
    }
    static string Text186(byte[] data){
        Require186(data.Length<=4<<20);
        int start=data.Length>=3&&data[0]==239&&data[1]==187&&data[2]==191?3:0;
        return Encoder176.GetString(data,start,data.Length-start);
    }
    internal static Exchange185 ReviewExport186(int seat,string store,bool undo){
        return Prepare186(seat,store,undo,Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            undo?new Title[0]:Products185());
    }
    static Exchange185 Prepare186(int seat,string store,bool undo,string folder,Title[] current){
        var ext=new External186{store=store,scope=Scope186(seat,store)};
        Require186(Seat185()==seat);
        var plan=new Exchange185{seat=seat,mode=undo?Move185.Remove:Move185.Import,external=ext};
        var path=File186(ext.scope);
        var prior=new Title[0];int checkpoint=-1;
        if(File.Exists(path)){
            var before=ReadBytes185(path);
            prior=Open186(ext.scope,seat,store,before,out checkpoint);
            plan.before=Digest185(before);
        }
        if(undo){
            plan.cards=checkpoint<0?new Title[0]:prior.Skip(checkpoint).ToArray();
            plan.next=prior.Take(Math.Max(checkpoint,0)).ToArray();
            ext.checkpoint=-1;
        }else{
            Require186(NativeLibrary159.LocalFolder(folder));
            plan.path=Path.Combine(folder,"Luma",store=="Steam"?"steam.xml":"epic.csv");
            var input=ReadBytes185(plan.path);
            var text=Text186(input);
            plan.accepted=Digest185(input);
            var source=store=="Steam"?SteamXml186(text,out ext.skipped):EpicCsv186(text,out ext.skipped);
            if(store=="Epic"){
                // A CSV "False" cannot turn a known extra or tool into a game.
                var extras=new HashSet<string>(EpicShelf178().Select(item=>item.title.Key),StringComparer.Ordinal);
                ext.skipped+=source.Count(t=>extras.Contains(t.Key));
                source=source.Where(t=>!extras.Contains(t.Key)).ToArray();
            }
            var all=new HashSet<string>(current.Concat(prior).Select(c=>c.Key),StringComparer.Ordinal);
            plan.cards=source.Where(c=>all.Add(c.Key)).OrderBy(c=>c.name,StringComparer.CurrentCultureIgnoreCase).ToArray();
            Require186(all.Count<=Limit);
            plan.known=source.Length-plan.cards.Length;
            plan.next=prior.Concat(plan.cards).ToArray();
            ext.checkpoint=prior.Length;
        }
        Require186(Seat185()==seat&&Scope186(seat,store)==ext.scope);
        if(plan.cards.Length>0&&plan.next.Length>0)plan.proof=Digest185(Snapshot186(seat,ext.checkpoint,plan.next));
        return plan;
    }
    static bool CommitExport186(Exchange185 plan){
        var ext=plan.external;
        int seat=plan.seat;
        bool undo=plan.mode==Move185.Remove;
        if(ext.scope!=Scope186(seat,ext.store)||seat!=Seat185())return false;
        string target=File186(ext.scope);
        if(!Same185(target,plan.before)||!undo&&!Same185(plan.path,plan.accepted))return false;
        if(undo&&plan.next.Length==0){
            if(plan.before==null||plan.proof!=null)return false;
            int checkpoint;
            var prior=Open186(ext.scope,seat,ext.store,ReadBytes185(target),out checkpoint);
            if(checkpoint!=0||prior.Length!=plan.cards.Length||!Same185(target,plan.before)||
               seat!=Seat185()||ext.scope!=Scope186(seat,ext.store))return false;
            File.Delete(target);return true;
        }
        byte[] body=Snapshot186(seat,ext.checkpoint,plan.next);
        if(plan.proof!=Digest185(body))return false;
        byte[] data=Protect186(ext.scope,body);
        if(data.Length>MaxBytes||!Ensure(Path.GetDirectoryName(home))||!Ensure(home))return false;
        var tmp=Path.Combine(home,Guid.NewGuid().ToString("N")+".tmp");
        bool owned=false;
        try{
            using(var stream=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                owned=true;stream.Write(data,0,data.Length);stream.Flush(true);
            }
            int checkpoint;
            var restored=Open186(ext.scope,seat,ext.store,ReadBytes185(tmp),out checkpoint);
            if(Digest185(Snapshot186(seat,checkpoint,restored))!=plan.proof||
               !Same185(target,plan.before)||!undo&&!Same185(plan.path,plan.accepted)||
               Scope186(seat,ext.store)!=ext.scope||Seat185()!=seat)return false;
            if(plan.before==null)File.Move(tmp,target);else File.Replace(tmp,target,null);
            owned=false;return true;
        }finally{if(owned&&File.Exists(tmp))File.Delete(tmp);}
    }
    static void AddExports186(Dictionary<string,Title> cards,HashSet<string> installed,string filter){
        foreach(var store in new[]{"Steam","Epic"}){
            if(filter!=null&&store!=filter)continue;
            try{
                int seat=Seat185(),checkpoint;
                var scope=Scope186(seat,store);
                var file=File186(scope);
                if(!File.Exists(file))continue;
                var saved=Open186(scope,seat,store,ReadBytes185(file),out checkpoint);
                if(seat!=Seat185()||scope!=Scope186(seat,store))continue;
                foreach(var entry in saved)if(!installed.Contains(entry.Key))Add(cards,entry);
            }catch{/* Missing account or damaged optional file: retain the existing catalogue. */}
        }
    }
    internal static bool HasExports186(int seat){
        try{
            return NativeLibrary159.LocalFolder(home)&&Directory.EnumerateFiles(home,"store-"+Slot185(seat)+"-*.dat").Any();
        }catch{return false;}
    }
}
