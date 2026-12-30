using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using Map188=System.Collections.Generic.Dictionary<string,object>;

// Some free titles have no package record and no achievements. Use only
// identifiers in the active account's own content rollups or *paired* title
// statistics and empty achievement records. These are suggestions for review,
// never the automatic catalogue, proof of purchase or an install authority.
internal static partial class NativeStores160 {
    static bool Epoch188(Map188 row,string key,long now,bool allowZero){
        object input=Field(row,key);
        if(!(input is int)&&!(input is long))return false;
        long n=Convert.ToInt64(input);
        return allowZero&&n==0||n>=1063324800L&&n<=now+86400;
    }
    static string[] Rollups188(string json,long now){
        const string prefix="NewContentRollup_";
        var parse=new JavaScriptSerializer{MaxJsonLength=2<<20,RecursionLimit=12};
        var rows=parse.DeserializeObject(json) as object[];
        if(rows==null||rows.Length>20000)return new string[0];
        var found=new HashSet<string>(StringComparer.Ordinal);
        var conflicts=new HashSet<string>(StringComparer.Ordinal);
        foreach(var row in rows.OfType<object[]>()){
            string key=row.Length==2?row[0] as string:null;
            if(key==null||!key.StartsWith(prefix,StringComparison.Ordinal))continue;
            var outer=row[1] as Map188;
            string id=key.Substring(prefix.Length);
            if(KeyOf("Steam",id)==""||Value(outer,"key")!=key||!Epoch188(outer,"timestamp",now,false))continue;
            var value=Value(outer,"value");
            if(value.Length==0||value.Length>512)continue;
            var data=parse.DeserializeObject(value) as Map188;
            if(data==null||!Epoch188(data,"rtStart",now,true)||!Epoch188(data,"rtNew",now,true)||
                !Epoch188(data,"rtOld",now,true))continue;
            if(!found.Add(id))conflicts.Add(id);
        }
        found.ExceptWith(conflicts);
        return found.ToArray();
    }
    static bool EmptyStats188(string text){
        var rows=new JavaScriptSerializer{MaxJsonLength=4096,RecursionLimit=12}.DeserializeObject(text) as object[];
        if(rows==null||rows.Length!=1)return false;
        var row=rows[0] as object[];
        if(row==null||row.Length!=2||!"achievements".Equals(row[0]))return false;
        var data=Field(row[1] as Map188,"data") as Map188;
        if(!Object.Equals(Field(data,"nTotal"),0)||!Object.Equals(Field(data,"nAchieved"),0))return false;
        return new[]{"vecHighlight","vecUnachieved","vecAchievedHidden"}.All(k=>{
            var values=Field(data,k) as object[];return values!=null&&values.Length==0;
        });
    }
    static string[] ReviewSteamProducts188(){
        var root=SteamRoot();
        uint account=NativeCommunity160.ActiveSteam();
        var packages=SteamProducts180();
        if(root==""||account==0)return packages;
        var result=new HashSet<string>(packages,StringComparer.Ordinal);
        string user=account.ToString(CultureInfo.InvariantCulture);
        string config=Path.Combine(root,"userdata",user,"config");
        var rollups=Path.Combine(config,@"cloudstorage\cloud-storage-namespace-1.json");
        try{
            if(NativeLibrary159.LocalFile(rollups,2<<20)){
                var now=(DateTime.UtcNow.Ticks-621355968000000000L)/TimeSpan.TicksPerSecond;
                result.UnionWith(Rollups188(File.ReadAllText(rollups,Encoder176),now));
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}catch(InvalidOperationException){}
        string library=Path.Combine(config,"librarycache");
        try{
            if(NativeLibrary159.LocalFolder(library)){
                foreach(string path in Directory.EnumerateFiles(library,"*.json").Take(4096)){
                    var id=Path.GetFileNameWithoutExtension(path);
                    if(result.Contains(id)||KeyOf("Steam",id)==""||!NativeLibrary159.LocalFile(path,4096))continue;
                    string file=Path.Combine(root,@"appcache\stats","UserGameStats_"+user+"_"+id+".bin");
                    if(!NativeLibrary159.LocalFile(file,1<<20))continue;
                    try{if(EmptyStats188(File.ReadAllText(path,Encoder176)))result.Add(id);}
                    catch(ArgumentException){}catch(InvalidOperationException){}
                }
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
        if(NativeCommunity160.ActiveSteam()!=account||SteamRoot()!=root||result.Count>20000)return packages;
        return result.ToArray();
    }
    static void SteamReviewChecks188(Action<bool,string> check){
        const string k="NewContentRollup_123";
        var value=Json().Serialize(new{rtStart=0,rtNew=1600000000,rtOld=1500000000});
        var entry=new object[]{k,new{key=k,timestamp=1700000000,value=value}};
        string input=Json().Serialize(new[]{entry});
        check(Rollups188(input,1800000000).SequenceEqual(new[]{"123"}),"Steam local review ID");
        check(Rollups188(input,1500000000).Length==0&&Rollups188(input.Replace(k,k+"0/1"),1800000000).Length==0&&
              Rollups188(input.Replace("rtStart","changed"),1800000000).Length==0&&
              Rollups188(Json().Serialize(new[]{entry,entry}),1800000000).Length==0,"Steam review filters");
        string empty=Json().Serialize(new object[]{new object[]{"achievements",new{data=new{
            nTotal=0,nAchieved=0,vecHighlight=new int[0],vecUnachieved=new int[0],vecAchievedHidden=new int[0]}}}});
        check(EmptyStats188(empty)&&!EmptyStats188(empty.Replace("[]","[1]"))&&
            !EmptyStats188(empty.Replace("nTotal","other")),"empty achievement suggestion shape");
    }
}
