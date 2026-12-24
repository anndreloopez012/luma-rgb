using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

internal static partial class NativeLibrary159 {
    // v2 keeps one JSON object per installation. The imported v1 files can be stale.
    // Use their names only after exact identification. Never use launchCommand,
    // imported executable paths, URI strings or arguments supplied by metadata.
    static Dictionary<string,string> EpicNames159(string egl){
        var names=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        foreach(var path in Files(Path.Combine(egl,@"import-scan\v1-items"),"*.item",8192))try{
            var doc=Metadata(path);
            var id=Value(doc,"AppName");
            var ns=Value(doc,"CatalogNamespace");
            var item=Value(doc,"CatalogItemId");
            var title=Clean(Value(doc,"DisplayName"));
            var dir=Value(doc,"InstallLocation").Replace('/','\\').TrimEnd('\\');
            if(title!=""&&SafeProduct(id)&&SafeProduct(ns)&&SafeProduct(item)&&LocalFolder(dir))
                names[ns+"|"+item+"|"+id+"|"+dir]=title;
        }catch{}
        return names;
    }
    internal static Entry[] EpicV2159(string egl){
        var index=Path.Combine(egl,"installations.jsonl");
        var result=new List<Entry>();
        if(!LocalFile(index,16<<20))return result.ToArray();
        try{
            var reader=new JavaScriptSerializer{RecursionLimit=20,MaxJsonLength=65536};
            using(var file=File.OpenText(index)){
                var first=reader.Deserialize<Dictionary<string,object>>(file.ReadLine());
                object ver,count;
                if(first==null||!first.TryGetValue("version",out ver)||!1.Equals(ver)||
                    !first.TryGetValue("entries",out count)||!(count is int)||(int)count<0||(int)count>8192)return result.ToArray();
                var old=EpicNames159(egl);
                EpicArt159 art=null;
                try{art=new EpicArt159(egl);}catch{}
                for(int i=0;i<(int)count;i++){
                    string line=file.ReadLine();
                    if(line==null)return new Entry[0];
                    try{
                        var row=reader.Deserialize<Dictionary<string,object>>(line);
                        object done;
                        if(row==null||!row.TryGetValue("complete",out done)||!true.Equals(done)||
                            !String.Equals(Value(row,"platform"),"Windows",insensitive))continue;
                        var ns=Value(row,"namespace");
                        var item=Value(row,"itemId");
                        var id=Value(row,"artifactId");
                        var dir=Value(row,"dir").Replace('/','\\').TrimEnd('\\');
                        var exe=Value(row,"launchExecutable").Replace('/','\\');
                        if(!SafeProduct(ns)||!SafeProduct(item)||!SafeProduct(id)||dir.Length<=3||!LocalFolder(dir)||
                            exe==""||Path.IsPathRooted(exe))continue;
                        string title="",cover="",wall="";
                        try{if(art!=null)art.Find(ns,item,id,out title,out cover,out wall);}catch{title=cover=wall="";}
                        if(String.IsNullOrWhiteSpace(title))old.TryGetValue(ns+"|"+item+"|"+id+"|"+dir,out title);
                        if(String.IsNullOrWhiteSpace(title))title=Path.GetFileNameWithoutExtension(exe);
                        var entry=EpicInstall159(ns,item,id,dir,exe,title,cover??"",wall??"");
                        if(entry!=null)result.Add(entry);
                    }catch{}
                }
                if(!String.IsNullOrWhiteSpace(file.ReadToEnd()))return new Entry[0];
            }
        }catch{return new Entry[0];}
        return Merge(result);
    }
}
