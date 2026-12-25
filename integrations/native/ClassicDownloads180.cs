using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Entry=NativeLibrary159.Entry;
using Sample180=NativeStores160.SteamSample;

internal static partial class NativeStores160 {
    // Only consider existing library entries. A manifest is not a new license
    // and the operation never requests an installation or restarts a client.
    internal static bool Trackable180(Entry item){
        return item!=null&&item.source=="Steam"&&item.start==null&&CanInstall(item);
    }
    internal static SteamSample[] OngoingSteam180(IEnumerable<Entry> cards,string root){
        try{
            if(!NativeLibrary159.LocalFolder(root))return new SteamSample[0];
            var ids=new HashSet<string>(cards.Where(Trackable180).GroupBy(c=>c.token)
                .Where(g=>g.Count()==1).Select(g=>g.Key),StringComparer.Ordinal);
            var paths=new Dictionary<string,string>();
            int budget=4096;
            foreach(string folder in NativeLibrary159.SteamFolders160(root)){
                string dir=Path.Combine(folder,"steamapps");
                if(!NativeLibrary159.LocalFolder(dir))continue;
                foreach(string path in Directory.EnumerateFiles(dir,"appmanifest_*.acf")){
                    if(--budget<0)return new SteamSample[0];
                    string name=Path.GetFileNameWithoutExtension(path);
                    if(!name.StartsWith("appmanifest_",StringComparison.Ordinal))continue;
                    string token=name.Substring("appmanifest_".Length);
                    if(!ids.Contains(token)||!NativeLibrary159.LocalFile(path,1<<20))continue;
                    // A copied manifest on another drive is ambiguous.
                    paths[token]=paths.ContainsKey(token)?null:path;
                }
            }
            var results=new List<SteamSample>();
            foreach(var pair in paths.OrderBy(p=>p.Key,StringComparer.Ordinal)){
                if(pair.Value==null)continue;
                try{
                    var sample=ReadSteamSample(File.ReadAllText(pair.Value),pair.Key);
                    if(sample!=null&&sample.transferring&&sample.Percent>=0)results.Add(sample);
                }catch(IOException){}catch(UnauthorizedAccessException){}
                if(results.Count==12)break;
            }
            return results.ToArray();
        }catch{return new SteamSample[0];}
    }
}

internal sealed partial class ClassicInstall {
    internal Func<Entry[]> library180;
    async void ResumeSteam180(int ticket){
        try{
            var snapshot=library180();
            if(snapshot==null||snapshot.Length==0||receipts.Count>=12)return;
            uint account=NativeCommunity160.ActiveSteam();
            if(account==0)return;
            var found=await Task.Run(()=>NativeStores160.OngoingSteam180(snapshot,NativeStores160.SteamRoot()));
            if(!disposed&&found.Length!=0&&account==NativeCommunity160.ActiveSteam())ApplySteam180(ticket,snapshot,found);
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    void ApplySteam180(int ticket,Entry[] snapshot,Sample180[] found){
        if(disposed||ticket!=version||page!="desk"||library180()==null||snapshot!=library180())return;
        int added=0;
        foreach(var sample in found.Reverse()){
            if(receipts.Count>=12)break;
            if(sample==null||!sample.transferring||sample.Percent<0)continue;
            var matches=snapshot.Where(x=>NativeStores160.Trackable180(x)&&x.token==sample.app).Take(2).ToArray();
            if(matches.Length!=1||receipts.Any(x=>x.game.id==matches[0].id))continue;
            var receipt=Create(matches[0],null);
            if(receipt==null)continue;
            receipt.state=State.Pending;
            receipt.Update(DateTime.UtcNow,false,sample);
            added++;
        }
        if(added==0)return;
        // Keep A on the command the player was actually reading.
        cursor+=added;
        next=DateTime.MinValue;
        Paint(false);
    }
}
