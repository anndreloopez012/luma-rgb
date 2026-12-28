using System;
using System.IO;
using System.Linq;
using System.Globalization;
using Result184=NativeCommunity160.Result;

internal static partial class NativeCommunity160 {
    internal static string Owner184(string provider){
        try{
            if(provider=="Steam"){
                uint account=ActiveSteam();
                return account==0?"":account.ToString(CultureInfo.InvariantCulture);
            }
            if(provider=="GOG"){
                ulong number;
                string id=GalaxyUser();
                if(UInt64.TryParse(id,NumberStyles.None,CultureInfo.InvariantCulture,out number)&&number!=0&&
                    number.ToString(CultureInfo.InvariantCulture)==id)return id;
            }
        }catch{}
        return "";
    }
    internal static Result184 LocalAwards184(string provider,string token){
        if(!SteamId(token))return null;
        // Never contact a provider or launch a client from the converter.
        if(provider=="Steam")return SteamAwards(token);
        if(provider=="GOG")return GalaxyAwards(token);
        return null;
    }
}

internal static partial class ClassicCommunity {
    internal sealed class ClientImport184 {
        readonly string steam=NativeCommunity160.Owner184("Steam"),gog=NativeCommunity160.Owner184("GOG");
        internal Snapshot[] Lookup(string provider,string token,string key,int total,int unlocked){
            string owner=provider=="Steam"?steam:provider=="GOG"?gog:"";
            if(owner==""||key==""||NativeStores160.KeyOf(provider,token)!=key)return null;
            RequireCurrent(provider,owner);
            Result184 input;
            try{input=NativeCommunity160.LocalAwards184(provider,token);}
            catch(OutOfMemoryException){throw;}catch{return null;}
            RequireCurrent(provider,owner);
            return FromClient184(input,provider,token,owner,total,unlocked);
        }
        static void RequireCurrent(string provider,string expected){
            if(expected!=NativeCommunity160.Owner184(provider))throw new InvalidDataException("Store account changed during capture.");
        }
        internal void CheckCurrent(){
            if(steam!="")RequireCurrent("Steam",steam);
            if(gog!="")RequireCurrent("GOG",gog);
        }
    }
    static string Binding184(string key,string owner){
        return NativeLibrary159.NativeHash("Luma/Awards/184/"+key+"/"+owner);
    }
    // Older snapshots already passed the explicit export checks and have
    // no client binding. New records are usable only by their source owner.
    static bool Match184(Snapshot[] data,string key,string owner){
        if(data==null||data.Length==0||data.Any(x=>x==null))return false;
        if(data.All(x=>String.IsNullOrEmpty(x.client184)))return true;
        if(String.IsNullOrEmpty(owner))return false;
        var mark=Binding184(key,owner);
        return data.All(x=>x.client184==mark);
    }
    static Snapshot[] FromClient184(Result184 input,string provider,string token,string owner,int total,int unlocked){
        if(input==null||String.IsNullOrEmpty(owner)||input.items==null||input.total<1||input.total>5000||
            input.unlocked<0||input.unlocked>input.total||input.items.Length!=input.total||
            (total>0&&(input.total!=total||unlocked>=0&&input.unlocked!=unlocked))||
            input.items.Any(r=>r==null||r.action!=""||r.perform!=null||r.hidden&&r.unlocked||
                (!r.hidden&&String.IsNullOrWhiteSpace(r.title)))||
            input.items.Count(r=>r.unlocked)!=input.unlocked)return null;
        string key=NativeStores160.KeyOf(provider,token);
        if((provider!="Steam"&&provider!="GOG")||key=="")return null;
        string mark=Binding184(key,owner);
        return input.items.Select(r=>{
            if(r.hidden)return new Snapshot{client184=mark,title="Logro secreto",detail="",art="",hidden=true};
            // The local reader has already formatted the status and date.
            // Retain just the description, then let the renderer format it once.
            var detail=r.detail??"";
            int split=detail.IndexOf("  ·  ",StringComparison.Ordinal);
            return new Snapshot{title=Text(r.title,180),detail=split<0?"":Text(detail.Substring(split+5),1200),
                unlocked=r.unlocked,art=Icon(provider,token,r.icon),client184=mark,
                ticks=r.unlocked&&r.date>0&&r.date<4102444800L?
                    new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc).AddSeconds(r.date).Ticks:0};
        }).ToArray();
    }
    // A serializer may enumerate reflected fields in a different order in
    // a second process. Compare the ordered values, including null vs empty,
    // and independently compare the actual bytes of the retained snapshot.
    static string Canonical186(Snapshot[] medals){
        var rows=medals.Select(m=>new object[]{m.title,m.detail,m.art,m.client184,m.hidden,m.unlocked,m.ticks}).ToArray();
        return NativeLibrary159.NativeHash(Json().Serialize(rows));
    }
    static string FileEvidence186(string key){
        var data=NativeCommunity160.LocalData(FileName(key),MaxBytes);
        if(data==null)throw new InvalidDataException("Missing retained achievement data");
        using(var hash=System.Security.Cryptography.SHA256.Create())return Convert.ToBase64String(hash.ComputeHash(data));
    }
    // Read the retained encrypted files in a new process with an empty
    // provider result. Covers and summaries cannot count as a medal list.
    internal static string AuditClients184(NativeLibrary159.Entry[] games){
        int lists=0,rows=0,earned=0,hidden=0;
        var evidence=new System.Collections.Generic.List<string>();
        foreach(var g in games.Where(x=>x.source=="Steam"||x.source=="GOG")){
            string key=NativeStores160.KeyOf(g.source,g.token);
            if(key==""||!File.Exists(FileName(key)))continue;
            var saved=ReadKey179(key);
            if(saved==null)throw new InvalidDataException("Unreadable recovered list");
            if(saved.All(x=>String.IsNullOrEmpty(x.client184)))continue;
            var restored=Combine(g,new Result184(),Read(g),ClassicArchive.Progress(g));
            if(restored.total!=saved.Length||restored.items.Length!=saved.Length||
                restored.unlocked!=saved.Count(x=>x.unlocked)||
                !restored.items.Select(x=>x.title).SequenceEqual(saved.Select(x=>x.title))||
                restored.items.Any(x=>x.perform!=null||x.action!=""||x.hidden&&
                    (x.title!="Logro secreto"||x.date!=0||x.detail!=""||x.icon!="")))
                throw new InvalidDataException("Recovered list unavailable or belongs to a different account");
            lists++;rows+=saved.Length;earned+=restored.unlocked;hidden+=saved.Count(x=>x.hidden);
            evidence.Add(key+"="+Canonical186(saved)+"|"+FileEvidence186(key));
        }
        Console.WriteLine("Recovered without querying achievements: lists={0} rows={1} earned={2} hidden={3}",lists,rows,earned,hidden);
        return NativeLibrary159.NativeHash(String.Join("\n",evidence.OrderBy(x=>x,StringComparer.Ordinal)));
    }
    static void CheckClients184(){
        var first=NativeCommunity160.Medal("Primero","Descripción",true,false,1700000000,"123","");
        var hidden=new NativeCommunity160.Item{title="Oculto",hidden=true,detail="No revelar",icon="https://example.org/hidden"};
        var data=new Result184{items=new[]{first,hidden},total=2,unlocked=1};
        var rows=FromClient184(data,"Steam","123","11",2,1);
        if(rows==null||rows.Length!=2||rows[0].detail!="Descripción"||rows[0].ticks==0||
            rows[1].title!="Logro secreto"||rows[1].art!=""||rows[1].detail!=""||rows[1].ticks!=0||
            !Match184(rows,"steam_123","11")||Match184(rows,"steam_123","12")||Match184(rows,"steam_124","11")||
            Match184(rows,"steam_123","")||FromClient184(data,"Steam","123","11",3,1)!=null||
            FromClient184(data,"Steam","123","11",2,2)!=null)
            throw new InvalidDataException("Client award account, privacy or counter binding");
        var expected=Canonical186(rows);
        if(expected!=Canonical186(Json().Deserialize<Snapshot[]>(Json().Serialize(rows)))||
            expected==Canonical186(rows.Reverse().ToArray())||
            typeof(Snapshot).GetFields().Length!=7)throw new InvalidDataException("Achievement field coverage or order");
        foreach(var field in typeof(Snapshot).GetFields()){
            var copy=Json().Deserialize<Snapshot[]>(Json().Serialize(rows));
            if(field.FieldType==typeof(string))field.SetValue(copy[0],null);
            else if(field.FieldType==typeof(bool))field.SetValue(copy[0],!(bool)field.GetValue(copy[0]));
            else field.SetValue(copy[0],copy[0].ticks+1);
            if(expected==Canonical186(copy))throw new InvalidDataException("Lost achievement field "+field.Name);
        }
        rows[0].client184=null;
        if(Match184(rows,"steam_123","11"))throw new InvalidDataException("Mixed award sources");
        data.unlocked=-1;
        if(FromClient184(data,"GOG","123","22",0,-1)!=null)throw new InvalidDataException("Unknown is not zero");
        data.unlocked=1;data.items=new[]{first};
        if(FromClient184(data,"Steam","123","11",2,1)!=null)throw new InvalidDataException("Partial badge list");
        Console.WriteLine("PASS local store award capture: account, product, completeness, dates, hidden details and totals");
    }
}
