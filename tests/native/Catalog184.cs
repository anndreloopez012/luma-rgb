using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

internal static partial class NativeStores160 {
    static void Assert184(bool condition,string message){
        if(!condition)throw new InvalidDataException(message);
    }
    static void Main(string[] args){
        var folder=new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
        Assert184(folder.Parent.Name=="build"&&Regex.IsMatch(folder.Name,"^catalog-lab-[a-f0-9]{32}$")&&
            home==Path.Combine(folder.FullName,"Preview","Stores"),"Lab only");
        Assert184(args.Length==2&&(args[0]=="local"||args[0]=="fixture")&&
            (args[1]=="fresh"||args[1]=="restart"),"Expected mode and phase");
        bool local=args[0]=="local",restart=args[1]=="restart";
        var a=new Title("Steam","900012","Observatorio");
        var b=new Title("GOG","500020","Observatorio");
        var plan=local||restart?ReviewPrevious184():Plan184(new[]{a},new[]{a,b},new HashSet<string>{a.Key},new Dictionary<string,string>());
        Assert184(!plan.full&&plan.exists==restart&&plan.cards.Length!=0,"Unexpected original state");
        if(!restart){
            Console.WriteLine("Review: {0} known, {1} from prior index, {2} from export",
                plan.localCount,plan.addedPrior,plan.addedExport);
            Assert184(ConfirmPrevious184(plan),"First save failed");
        }
        var original=File.ReadAllBytes(rescued184);
        Assert184(!ConfirmPrevious184(plan)&&original.SequenceEqual(File.ReadAllBytes(rescued184)),"Existing data replaced");
        var restored=ReadPrevious184(rescued184);
        Assert184(Json().Serialize(plan.cards)==Json().Serialize(restored),"Unexpected stored rows");
        if(local)CheckClientSnapshot184();
        else{
            Assert184(plan.cards.Length==2,"Incorrect fixture size");
            var seen=new HashSet<string>{a.Key};
            var cards=new Dictionary<string,Title>();
            AddPrevious184(cards,seen,null);
            Assert184(cards.Count==1&&cards[b.Key].name==b.name,"Installed product suppressed incorrectly");
            if(restart){
                var full=new Title("Steam","900022","Eclipse");
                Save(new[]{full});
                var existing=File.ReadAllBytes(archive);
                cards.Clear();
                AddPrevious184(cards,seen,null);
                Assert184(cards.Count==0&&ReviewPrevious184().full&&!ConfirmPrevious184(plan)&&
                    File.ReadAllBytes(archive).SequenceEqual(existing),"Full archive did not take priority");
                original[original.Length/2]^=1;
                File.WriteAllBytes(rescued184,original);
                bool rejected=false;
                try{ReadPrevious184(rescued184);}catch(CryptographicException){rejected=true;}
                Assert184(rejected,"Damaged rescue accepted");
            }
        }
        Console.WriteLine("PASS catalogue recovery {0} {1}, saved={2}",args[0],args[1],restored.Length);
    }
    static void CheckClientSnapshot184(){
        var report=InspectInventory183();
        Assert184(report!=null&&report.Lost==0,"Rescued products absent");
        var installed=NativeLibrary159.StoreGames172();
        var direct=installed.Concat(ReadCatalog160(installed,false,false,false,false)).ToArray();
        var merged=installed.Concat(ReadCatalog160(installed,false,true,true,false)).ToArray();
        var ids=new HashSet<string>(merged.Select(g=>g.id),StringComparer.Ordinal);
        Assert184(merged.Length==ids.Count&&direct.All(g=>ids.Contains(g.id)),"Duplicate or removed local product");
        var expected=ConsoleLibrary80.Read().items.Values.Where(r=>!r.downloading)
            .Select(r=>KeyOf(r.source,r.storeId)).Where(k=>k!="").Distinct().ToArray();
        var resolved=Families183(merged,WithXboxCodes(installed));resolved.UnionWith(ids);
        Assert184(expected.All(k=>resolved.Contains(k)),"Missing exported product");
        Console.WriteLine("Local={0} merged={1} matching export={2} Xbox aliases={3} retained={4}",
            direct.Length,merged.Length,expected.Length,report.Alias,report.Retained);
    }
}
