using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Game=NativeLibrary159.Entry;
using Library=NativeLibrary159;
using App181=System.Collections.Generic.Dictionary<string,object>;

internal static partial class ClassicRemote {
    // An unconfirmed draft from the controller menu is never a publication.
    // An empty confirmed catalog revokes previous grants, even after a restart.
    static string Confirmed181{get{return Path.Combine(Preview,"stream-confirmed-181.json");}}
    static readonly UTF8Encoding Encoding181=new UTF8Encoding(false,true);
    static string Digest181(byte[] bytes){
        using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
    }
    static byte[] Bytes181(string path){
        if(!Library.LocalFile(path,MaxCatalog))throw new InvalidDataException();
        var data=File.ReadAllBytes(path);
        if(data.Length>MaxCatalog)throw new InvalidDataException();
        return data;
    }

    // Preserve unknown server fields, formatting, numbers and escapes verbatim
    // outside the application list, and keep unowned slots in their original order.
    // The deserializer checks values. This pass records raw boundaries and
    // rejects duplicate object keys before any editing is allowed.
    sealed class Source181 {
        readonly string text;
        int at,limit=200000;
        internal readonly List<string> rows=new List<string>();
        internal HostList host;
        int first=-1,last;
        void Need(bool ok){if(!ok)throw new InvalidDataException();}
        char Peek(){
            while(at<text.Length&&" \t\r\n".IndexOf(text[at])>=0)at++;
            Need(at<text.Length);
            return text[at];
        }
        void Quoted(){
            Need(Peek()=='"');at++;
            while(at<text.Length){
                char c=text[at++];
                if(c=='"')return;
                if(c=='\\')at++;
            }
            throw new InvalidDataException();
        }
        void Skip(int depth,bool apps){
            Need(depth<=8&&--limit>0);
            char c=Peek();
            if(apps)Need(c=='['&&first<0);
            if(c=='"'){Quoted();return;}
            if(c=='['||c=='{'){
                var keys=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                char end=c=='['?']':'}';
                at++;
                if(apps)first=at;
                if(Peek()!=end)while(true){
                    string k=null;
                    if(c=='{'){
                        int key=at;
                        Quoted();
                        k=Json().Deserialize<string>(text.Substring(key,at-key));
                        Need(keys.Add(k)&&Peek()==':');at++;
                    }
                    Peek();int start=at;
                    Skip(depth+1,depth==0&&k=="apps");
                    if(apps){Need(rows.Count<2000);rows.Add(text.Substring(start,at-start));}
                    if(Peek()==end)break;
                    Need(text[at++]==',');Peek();
                }
                if(apps)last=at;
                at++;
                return;
            }
            int pos=at;
            while(at<text.Length&&",]} \t\r\n".IndexOf(text[at])<0)at++;
            Need(pos!=at);
        }
        internal Source181(byte[] bytes){
            text=Encoding181.GetString(bytes);
            if(text.StartsWith("\ufeff",StringComparison.Ordinal))at++;
            string doc=text.Substring(at);
            Need(Peek()=='{');Skip(0,false);
            Need(first>=0&&text.Substring(at).Trim()=="");
            var root=Json().Deserialize<App181>(doc);
            object playing;
            if(root.TryGetValue("current_app",out playing)&&!String.IsNullOrEmpty(Convert.ToString(playing))&&
                Convert.ToString(playing)!="0")throw new InvalidOperationException("Espera a que termine la transmisión actual.");
            host=Json().Deserialize<HostList>(doc);
            Need(host!=null&&host.apps!=null&&host.apps.Length==rows.Count&&host.apps.All(a=>a!=null&&a.ContainsKey("name")&&a["name"] is string));
        }
        internal byte[] Rewrite(List<string> next){
            if(next.Count>2000)throw new InvalidDataException();
            if(next.SequenceEqual(rows))return Encoding181.GetBytes(text);
            var bytes=Encoding181.GetBytes(text.Substring(0,first)+"\r\n    "+String.Join(",\r\n    ",next)+"\r\n  "+text.Substring(last));
            if(bytes.Length>MaxCatalog)throw new InvalidDataException();
            return bytes;
        }
    }

    // Only a command generated for this installation can be removed by
    // deselecting a game. The library shortcut and custom entries stay intact.
    static bool Owned181(App181 row,string exe,Guid id){
        if(id==Guid.Empty||row.Keys.Except(new[]{"name","uuid","cmd","detached","working-dir","image-path","allow-client-commands","elevated","id"}).Any())return false;
        try{return Authorized(id,exe,new HostList{apps=new[]{row}});}
        catch(InvalidDataException){return false;}
    }
    static string Stamp181(byte[] bytes,Game[] shelf,string draft){
        return Digest181(Encoding181.GetBytes(Digest181(bytes)+"|"+draft+"|"+
            Json().Serialize(shelf.Select(g=>new[]{g.id,g.guid,g.name,g.source}).ToArray())));
    }
    static void Commit181(string path,byte[] before,byte[] next,Action save){
        if(!Bytes181(path).SequenceEqual(before))throw new IOException();
        if(before.SequenceEqual(next)){save();return;}
        string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        string backup=path+".luma-"+Guid.NewGuid().ToString("N")+".bak";
        using(var stream=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
            stream.Write(next,0,next.Length);stream.Flush(true);
        }
        try{
            if(!Bytes181(path).SequenceEqual(before))throw new IOException();
            File.Replace(tmp,path,backup);
            try{
                if(!Bytes181(backup).SequenceEqual(before)||!Bytes181(path).SequenceEqual(next))throw new IOException();
                save();
            }catch{
                if(Bytes181(path).SequenceEqual(next))File.Replace(backup,path,tmp+".rejected");
                throw;
            }
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }

    // The embedded Windows PowerShell view sends opaque UUIDs only. Re-resolve
    // the service, installation and current shelf on both inspection and save.
    internal static string Panel181(Game[] games,string path,string stamp,string[] selected){
        if(!Desktop(Edition110.Read())||!String.Equals(path,Server(),StringComparison.OrdinalIgnoreCase)||
            !Library.LocalFile(Integrated,512L<<20))throw new InvalidOperationException("Revisa el servidor activo y la biblioteca de Luma.");
        return PublishPanel181(games,path,Integrated,stamp,selected);
    }
    static string PublishPanel181(Game[] games,string path,string exe,string stamp,string[] selected){
        var shelf=(games??new Game[0]).Where(Publishable).ToArray();
        var choices=shelf.ToDictionary(g=>Guid.Parse(g.guid));
        var bytes=Bytes181(path);
        var source=new Source181(bytes);
        var keys=new HashSet<Guid>();
        var tags=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var existing=new Dictionary<Guid,int>();
        for(int i=0;i<source.host.apps.Length;i++){
            var slot=source.host.apps[i];
            object value;
            Guid id;
            if(slot.TryGetValue("uuid",out value)&&Guid.TryParse(value as string,out id)){
                if(!keys.Add(id))throw new InvalidDataException();
                if(Owned181(slot,exe,id))existing.Add(id,i);
            }
            string label=(string)slot["name"];
            if(Label.IsMatch(label)&&!tags.Add(ParseLabel(label).id))throw new InvalidDataException();
        }
        var draft=Staged();
        var check=Stamp181(bytes,shelf,Json().Serialize(draft.OrderBy(k=>k).ToArray()));
        // Do not offer bulk removal when the shelf is still loading. If a
        // game was uninstalled, keep its former slot visible until confirmation.
        if(existing.Count>0&&choices.Count==0)throw new InvalidOperationException("Actualiza la biblioteca antes de editar las publicaciones.");
        if(String.IsNullOrEmpty(stamp)){
            if(selected!=null)throw new InvalidDataException();
            var cards=shelf.Select(g=>new{id=g.guid,name=g.name,source=g.source,picked=draft.Contains(g.guid),
                shared=existing.ContainsKey(Guid.Parse(g.guid)),missing=false}).ToList();
            foreach(var pair in existing.Where(p=>!choices.ContainsKey(p.Key))){
                string name=ParseLabel((string)source.host.apps[pair.Value]["name"]).name;
                cards.Add(new{id=pair.Key.ToString("D"),name=name,source="Sin instalar",picked=false,shared=true,missing=true});
            }
            return Json().Serialize(new{stamp=check,games=cards});
        }
        if(check!=stamp||selected==null||selected.Length>500)
            throw new InvalidOperationException("Cambió la biblioteca o el servidor. Vuelve a revisar la selección.");
        var keep=new HashSet<Guid>();
        var approved=new List<App181>();
        var add=new List<string>();
        foreach(string token in selected){
            Guid id;
            if(!Guid.TryParseExact(token,"D",out id)||!choices.ContainsKey(id)||!keep.Add(id))throw new InvalidDataException();
            if(existing.ContainsKey(id)){
                approved.Add(source.host.apps[existing[id]]);
                continue;
            }
            if(!keys.Add(id)||!tags.Add("s"+id.ToString("N").Substring(0,16)))
                throw new InvalidOperationException("Un acceso existente usa el mismo identificador. Se conservará el catálogo.");
            var entry=ProposedApp(choices[id],exe);
            approved.Add(entry);
            add.Add(Json().Serialize(entry));
        }
        var drop=new HashSet<int>(existing.Where(pair=>!keep.Contains(pair.Key)).Select(pair=>pair.Value));
        var next=source.Rewrite(source.rows.Where((s,i)=>!drop.Contains(i)).Concat(add).ToList());
        var verify=new Source181(next);
        foreach(var key in keep)if(!Authorized(key,exe,verify.host))throw new InvalidDataException();
        var grants=new HostList{apps=approved.ToArray()};
        // The receipt is separate from the controller's draft. If its write
        // fails, restore the previous host data unless edited by the server.
        Commit181(path,bytes,next,()=>WriteStaged(Confirmed181,grants));
        bool synchronized=true;
        try{WriteStaged(Selection,keep.Select(g=>g.ToString("D")).OrderBy(s=>s).ToArray());}
        catch{synchronized=false;}
        return Json().Serialize(new{count=keep.Count,draftSaved=synchronized});
    }
    static bool Published181(Guid id,string exe,string path){
        if(!File.Exists(Confirmed181))return Staged().Contains(id.ToString("D"))&&
            Authorized(id,exe,Load<HostList>(Proposed,MaxCatalog))&&Authorized(id,exe,Load<HostList>(path,MaxCatalog));
        if(!Authorized(id,exe,Load<HostList>(Confirmed181,MaxCatalog)))return false;
        var host=Load<HostList>(path,MaxCatalog);
        return Authorized(id,exe,host)&&host.apps.Any(slot=>Owned181(slot,exe,id));
    }
}
