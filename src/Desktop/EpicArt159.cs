using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using EpicObject159=System.Collections.Generic.Dictionary<string,object>;

internal static partial class NativeLibrary159 {
    // EGL v2 uses two independent, local caches. A URL is only the key to
    // the landscape index. It is never opened, returned or passed to a shell.
    internal sealed class EpicArt159 {
        readonly EpicObject159 catalog,posters,landscapes;
        readonly string images;
        internal EpicArt159(string eglRoot){
            if(!LocalFolder(eglRoot))return;
            images=Path.Combine(eglRoot,"images");
            catalog=Index(Path.Combine(eglRoot,@"cache\prod\catalog-cache.json"),"items",24<<20);
            if(catalog==null)return;
            posters=Index(Path.Combine(images,"_index.json"),"entries",2<<20);
            landscapes=Index(Path.Combine(images,@"heroes\_index.json"),"entries",2<<20);
        }
        static EpicObject159 Object(EpicObject159 parent,string key){
            object value;
            return parent!=null&&parent.TryGetValue(key,out value)?value as EpicObject159:null;
        }
        static EpicObject159 Index(string file,string name,int limit){
            try{
                if(!LocalFile(file,limit))return null;
                var json=new JavaScriptSerializer{RecursionLimit=32,MaxJsonLength=limit};
                var map=Object(json.Deserialize<EpicObject159>(File.ReadAllText(file,new UTF8Encoding(false,true))),name);
                return map!=null&&map.Count<=100000?map:null;
            }catch{return null;}
        }
        static IEnumerable<EpicObject159> Children(EpicObject159 parent,string field){
            object raw;
            if(!parent.TryGetValue(field,out raw)||!(raw is IList))return Enumerable.Empty<EpicObject159>();
            return ((IList)raw).Cast<object>().Take(128).OfType<EpicObject159>();
        }
        // Filename compatibility with the launcher, not a trust decision.
        internal static string LandscapeKey(string url){
            if(String.IsNullOrEmpty(url)||url.Length>4096||!url.StartsWith("https://",StringComparison.OrdinalIgnoreCase))return "";
            using(var sha=SHA1.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(url))).Replace("-","").ToLowerInvariant();
        }
        string Picture(EpicObject159 record,bool tall){
            try{
                if(tall){
                    var key=Value(record,"md5").ToLowerInvariant();
                    if(posters!=null&&Regex.IsMatch(key,@"\A[a-f0-9]{32}\z")&&posters.ContainsKey(key))
                        return NativeArt(Path.Combine(images,key+".jpg"));
                }else if(landscapes!=null){
                    string key=LandscapeKey(Value(record,"url"));
                    if(key!=""&&landscapes.ContainsKey(key))return NativeArt(Path.Combine(images,"heroes",key+".jpg"));
                }
            }catch{}
            return "";
        }
        internal void Find(string ns,string itemId,string artifactId,out string title,out string cover,out string wall){
            title=cover=wall="";
            if(catalog==null||!SafeProduct(ns)||!SafeProduct(itemId)||!SafeProduct(artifactId))return;
            var game=Object(Object(catalog,itemId),"item");
            if(game==null||Value(game,"id")!=itemId||Value(game,"namespace")!=ns||
                !Children(game,"releaseInfo").Any(r=>Value(r,"appId")==artifactId))return;
            title=Clean(Value(game,"title"));
            var records=Children(game,"keyImages").ToArray();
            foreach(string type in new[]{"DieselGameBoxTall","OfferImageTall","Thumbnail","DieselGameBox","OfferImageWide"}){
                bool tall=type=="DieselGameBoxTall"||type=="OfferImageTall"||type=="Thumbnail";
                if(tall?cover!="":wall!="")continue;
                foreach(var image in records.Where(x=>Value(x,"type")==type)){
                    var path=Picture(image,tall);
                    if(path=="")continue;
                    if(tall)cover=path;else wall=path;
                    break;
                }
            }
        }
    }
}
