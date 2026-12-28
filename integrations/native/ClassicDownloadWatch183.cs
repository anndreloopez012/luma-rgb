using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using Entry183=NativeLibrary159.Entry;
using Lib183=NativeLibrary159;
using Stores183=NativeStores160;

// Store clients own their queues. Keep only a short-lived observation of
// requests accepted by those clients, never arguments, paths, names or jobs.
// Steam already supplies live transfer evidence through its local manifests.
internal sealed partial class ClassicInstall {
    public sealed class Watch183 {
        public string key,family;
        public long ticks;
    }
    int watchSeat=-1;
    string watchPath="",watchVersion="";
    bool warned183;
    readonly List<Watch183> deferred183=new List<Watch183>();
    const int Limit183=32768;
    static string Key183(Entry183 item){
        if(item==null||!Stores183.IsRemote(item)||String.IsNullOrEmpty(item.id)||
           (item.source!="Epic"&&item.source!="Xbox"&&item.source!="GOG")||
           item.id!=Stores183.KeyOf(item.source,item.token))return "";
        return Lib183.NativeHash(item.source+"/"+item.id);
    }
    static byte[] Scope183(int seat){
        if(seat<0||seat>7)throw new InvalidDataException();
        return Encoding.ASCII.GetBytes("Luma.Watch.183/"+seat);
    }
    static string Encode183(Watch183[] data,int seat){
        var json=new JavaScriptSerializer().Serialize(data);
        var bytes=ProtectedData.Protect(Encoding.UTF8.GetBytes(json),Scope183(seat),DataProtectionScope.CurrentUser);
        return Convert.ToBase64String(bytes);
    }
    static Watch183[] Decode183(string text,int seat){
        if(String.IsNullOrEmpty(text)||text.Length>Limit183)throw new InvalidDataException();
        var clear=ProtectedData.Unprotect(Convert.FromBase64String(text),Scope183(seat),DataProtectionScope.CurrentUser);
        var list=new JavaScriptSerializer{MaxJsonLength=Limit183,RecursionLimit=5}.Deserialize<Watch183[]>(Encoding.UTF8.GetString(clear));
        var seen=new HashSet<string>();
        if(list==null||list.Length>12||list.Any(w=>w==null||w.key==null||
           !System.Text.RegularExpressions.Regex.IsMatch(w.key,@"\A[a-f0-9]{32}\z")||!seen.Add(w.key)||
           w.ticks<1||w.ticks>DateTime.MaxValue.Ticks||w.family==null||
           (w.family!=""&&Stores183.XboxFamily(w.family,null)!=w.family)))throw new InvalidDataException();
        return list;
    }
    string ReadWatch183(){
        if(!File.Exists(watchPath))return "";
        if(!Lib183.LocalFile(watchPath,Limit183))throw new InvalidDataException();
        return File.ReadAllText(watchPath);
    }
    void Warn183(){
        if(!warned183)notice("No se pudo guardar el seguimiento. Revisa Descargas en la tienda.");
        warned183=true;watchPath="";
    }
    void SaveWatch183(){
        if(watchPath=="")return;
        try{
            string folder=Path.GetDirectoryName(watchPath);
            if(!Lib183.LocalFolder(Path.GetDirectoryName(folder)))throw new InvalidDataException();
            Directory.CreateDirectory(folder);
            if(!Lib183.LocalFolder(folder)||watchVersion!=ReadWatch183())throw new IOException();
            var list=receipts.Where(r=>r.requested183>0&&r.job==null&&(r.tracked||r.state==State.Unknown)&&Key183(r.game)!="")
                .Select(r=>new Watch183{key=Key183(r.game),ticks=r.requested183,family=r.xboxFamily})
                .Concat(deferred183).GroupBy(w=>w.key).Select(group=>group.First()).Take(12).ToArray();
            var value=Encode183(list,watchSeat);
            Smart115.Atomic(watchPath,value);
            watchVersion=value;
        }catch{Warn183();}
    }
    bool AwaitPackage183(Receipt row,bool accepted,string result){
        if(!accepted||result==""||row.game.source!="Xbox"||row.xboxFamily=="")return false;
        row.state=State.Pending;row.seen=DateTime.UtcNow;
        row.text="Windows está registrando el juego. Comprobando la biblioteca…";
        Accepted183(row);next=DateTime.MinValue;
        if(page=="desk"||page=="receipt")Paint(false);
        return true;
    }
    void Accepted183(Receipt row){
        if(row==null||row.job!=null||Key183(row.game)==""||!row.tracked)return;
        deferred183.RemoveAll(w=>w.key==Key183(row.game));
        row.requested183=DateTime.UtcNow.Ticks;
        SaveWatch183();
    }
    void Forget183(Receipt row){
        if(disposed||selected!=row||row==null||row.requested183==0||row.job!=null||!receipts.Remove(row))return;
        SaveWatch183();Downloads();
        notice("Seguimiento retirado. La tienda conserva la descarga.");
    }
    // Slow down after the initial client handoff. A long external download
    // remains observable without keeping the 700 ms animation timer alive.
    static bool Passive183(Receipt row,DateTime now){
        return row.requested183>0&&row.state==State.Unknown&&row.job==null&&
            row.requested183>=now.AddHours(-6).Ticks;
    }
    void Timer183(){
        if(test||disposed)return;
        var busy=receipts.Any(r=>r.busy);
        if(!busy&&!receipts.Any(r=>Passive183(r,DateTime.UtcNow))){timer.Stop();return;}
        var period=busy?TimeSpan.FromMilliseconds(700):TimeSpan.FromMinutes(1);
        if(timer.Interval!=period)timer.Interval=period;
        timer.Start();
    }
    // Same-seat refresh is important when an account becomes ready later.
    // A missing or ambiguous ID is retained privately and never dispatched.
    void ResolveWatch183(Entry183[] games){
        bool updated=false,paint=false;
        var now=DateTime.UtcNow;
        foreach(var row in receipts){
            if(row.requested183==0||(!row.tracked&&row.state!=State.Unknown)||!games.Any(row.Matches))continue;
            row.state=State.Done;row.percent=100;row.text="Juego reconocido en la biblioteca.";
            updated=paint=true;
        }
        if(deferred183.Count>0){
            var available=games.Where(x=>Key183(x)!="").ToLookup(Key183);
            foreach(var w in deferred183.ToArray()){
                if(w.ticks>now.Ticks||w.ticks<now.AddDays(-7).Ticks){
                    deferred183.Remove(w);updated=true;continue;
                }
                var matches=available[w.key].Take(2).ToArray();
                if(matches.Length!=1||receipts.Count>=12||receipts.Any(r=>Key183(r.game)==w.key))continue;
                var item=matches[0];
                string family=item.source=="Xbox"?Stores183.XboxFamily(item.token,null):"";
                if(w.family!=""&&(item.source!="Xbox"||family!=""&&family!=w.family))continue;
                var receipt=new Receipt{game=item,requested183=w.ticks,seen=now,state=State.Pending,
                    xboxFamily=w.family,text="Comprobando la instalación local de "+item.source+"…"};
                deferred183.Remove(w);
                if(games.Any(receipt.Matches)){updated=true;continue;}
                if(page=="desk"&&cursor>=receipts.Count)cursor++;
                receipts.Add(receipt);paint=true;
            }
        }
        if(updated)SaveWatch183();
        if(paint){
            next=DateTime.MinValue;
            if(page=="desk"||page=="receipt")Paint(false);
        }
        Timer183();
    }
    internal void Observe183(int seat,string folder,Entry183[] games){
        if(disposed||seat<0||seat>7||games==null)return;
        if(watchSeat==seat){ResolveWatch183(games);return;}
        if(Running)return;
        timer.Stop();receipts.Clear();deferred183.Clear();selected=null;watchSeat=seat;watchPath="";watchVersion="";warned183=false;
        ++version;
        if(String.IsNullOrEmpty(folder))return;
        try{
            watchPath=Path.Combine(folder,"downloads-"+(seat+1)+".dat");
            watchVersion=ReadWatch183();
            if(watchVersion=="")return;
            deferred183.AddRange(Decode183(watchVersion,seat));
            ResolveWatch183(games);
        }catch{Warn183();}
    }
}
