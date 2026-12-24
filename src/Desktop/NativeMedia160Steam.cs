using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Xml;
using Map160=System.Collections.Generic.Dictionary<string,object>;

// Opt-in public Steam Store metadata. Only the separate H.264 video adaptation
// set is allowed. No muxed trailers, audio URLs, WebView, account or cookies.
internal static class NativeSteamClip160 {
    const string Video="https://video.akamai.steamstatic.com/store_trailers/";
    const string Store="https://api.steampowered.com/IStoreBrowseService/GetItems/v1/?input_json=";
    const int MaxBytes=6*1024*1024;
    static bool Exact(string value,string pattern){
        return value!=null&&value.Length<300&&Regex.IsMatch(value,@"\A"+pattern+@"\z",RegexOptions.CultureInvariant);
    }
    internal static string Query(string id,string country){
        uint n;
        if(!Exact(id,@"[1-9][0-9]{0,9}")||!UInt32.TryParse(id,out n)||!Exact(country,"[A-Z]{2}"))return null;
        return Store+Uri.EscapeDataString("{\"ids\":[{\"appid\":"+id+"}],\"context\":{\"language\":\"spanish\",\"country_code\":\""+
            country+"\"},\"data_request\":{\"include_trailers\":true}}");
    }
    static object Get(Map160 row,string key){object o;return row!=null&&row.TryGetValue(key,out o)?o:null;}
    static string Text(Map160 row,string k){return Convert.ToString(Get(row,k),CultureInfo.InvariantCulture);}
    static IEnumerable<Map160> List(Map160 row,string key){return ((Get(row,key) as IList)??new object[0]).Cast<object>().OfType<Map160>();}
    internal static string Manifest(string id,string json){
        if(!Exact(id,@"[1-9][0-9]{0,9}")||String.IsNullOrEmpty(json)||json.Length>1<<20)return null;
        try{
            var obj=new JavaScriptSerializer{MaxJsonLength=1<<20,RecursionLimit=25}.Deserialize<Map160>(json);
            var game=List(Get(obj,"response") as Map160,"store_items").FirstOrDefault();
            if(Text(game,"success")!="1"||Text(game,"item_type")!="0"||!Text(game,"id").Equals(id)||
                !Text(game,"appid").Equals(id)||!true.Equals(Get(game,"visible"))||true.Equals(Get(game,"unavailable_for_country_restriction")))return null;
            var clips=Get(game,"trailers") as Map160;
            foreach(var clip in List(clips,"highlights").Concat(List(clips,"other_trailers")).Take(32)){
                if(!true.Equals(Get(clip,"all_ages")))continue;
                foreach(var part in List(clip,"adaptive_trailers").Take(12)){
                    string path=Text(part,"cdn_path");
                    if(Text(part,"encoding")=="dash_h264"&&Exact(path,id+@"/[0-9]{1,12}/[0-9a-f]{40}/[0-9]{1,12}/dash_h264\.mpd"))return Video+path;
                }
            }
        }catch{}
        return null;
    }
    static int Number(XmlElement row,string name){
        int n;return Int32.TryParse(row.GetAttribute(name),NumberStyles.None,CultureInfo.InvariantCulture,out n)?n:0;
    }
    internal static string VideoTrack(string xml){
        if(String.IsNullOrWhiteSpace(xml)||xml.Length>131072)return null;
        try{
            var doc=new XmlDocument{XmlResolver=null};
            using(var reader=XmlReader.Create(new StringReader(xml),new XmlReaderSettings{
                DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=131072}))doc.Load(reader);
            var ns=new XmlNamespaceManager(doc.NameTable);ns.AddNamespace("m","urn:mpeg:dash:schema:mpd:2011");
            if(doc.SelectNodes("/m:MPD[@type='static']/m:Period",ns).Count!=1||
                doc.SelectSingleNode("//m:ContentProtection | //m:BaseURL",ns)!=null)return null;
            string chosen=null;int best=0;
            foreach(XmlElement r in doc.SelectNodes("/m:MPD/m:Period/m:AdaptationSet[@contentType='video']/m:Representation",ns)){
                string key=r.GetAttribute("id");
                int w=Number(r,"width"),h=Number(r,"height"),rate=Number(r,"bandwidth");
                if(!Exact(key,@"[0-9]{1,3}")||r.GetAttribute("mimeType")!="video/mp4"||!Exact(r.GetAttribute("codecs"),@"avc1\.[a-fA-F0-9]{6}")||
                    h<=best||h<270||h>540||w>960||w<h||rate<10000||rate>2000000)continue;
                if(doc.SelectNodes("//m:Representation[@id='"+key+"']",ns).Count!=1)continue;
                var f=r.SelectSingleNode("m:SegmentTemplate",ns) as XmlElement;
                if(f==null||Number(f,"startNumber")!=1||Number(f,"timescale")<=0||
                    Number(f,"duration")!=3L*Number(f,"timescale")||
                    f.GetAttribute("initialization")!="dash_h264/init-stream$RepresentationID$.m4s"||
                    f.GetAttribute("media")!="dash_h264/chunk-stream$RepresentationID$-$Number%05d$.m4s")continue;
                chosen=key;best=h;
            }
            return chosen;
        }catch{return null;}
    }
    // Inspect the initialization segment before requesting any samples.
    // Require one AVC video track with a self-contained data reference.
    static int ReadInt(byte[] b,int at){return b[at]<<24|b[at+1]<<16|b[at+2]<<8|b[at+3];}
    static bool CheckBoxes(byte[] b,int start,int end,string parent,int depth,HashSet<string> seen){
        if(depth>6)return false;
        for(int i=start;i<end;){
            if(end-i<8)return false;
            int size=ReadInt(b,i);
            if(size<8||size>end-i)return false;
            string tag=Encoding.ASCII.GetString(b,i+4,4);
            if(tag=="moov"||tag=="trak"||tag=="mdia"||tag=="minf"||tag=="stbl"||tag=="dinf"){
                if(!seen.Add(tag)||!CheckBoxes(b,i+8,i+size,tag,depth+1,seen))return false;
            }else if(tag=="hdlr"&&parent=="mdia"){
                if(size<20||!seen.Add("video")||Encoding.ASCII.GetString(b,i+16,4)!="vide")return false;
            }else if(tag=="stsd"&&parent=="stbl"){
                if(size<24||!seen.Add("avc")||ReadInt(b,i+12)!=1||Encoding.ASCII.GetString(b,i+20,4)!="avc1")return false;
            }else if(tag=="dref"&&parent=="dinf"){
                if(size!=28||ReadInt(b,i+12)!=1||ReadInt(b,i+16)!=12||Encoding.ASCII.GetString(b,i+20,4)!="url "||ReadInt(b,i+24)!=1)return false;
                if(!seen.Add("self"))return false;
            }else if(tag=="mdat"||tag=="moof"||tag=="pssh"||tag=="sinf")return false;
            i+=size;
        }
        return true;
    }
    internal static bool VideoOnly(byte[] bytes){
        var found=new HashSet<string>(StringComparer.Ordinal);
        return bytes!=null&&bytes.Length<=65536&&CheckBoxes(bytes,0,bytes.Length,"",0,found)&&
            new[]{"moov","trak","mdia","minf","stbl","dinf","video","avc","self"}.All(found.Contains);
    }
    static byte[] Download(string url,int limit,CancellationToken token){
        token.ThrowIfCancellationRequested();
        if((int)ServicePointManager.SecurityProtocol!=0&&(ServicePointManager.SecurityProtocol&SecurityProtocolType.Tls12)==0)
            ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
        var req=(HttpWebRequest)WebRequest.Create(url);
        req.Timeout=3600;req.ReadWriteTimeout=3600;req.AllowAutoRedirect=false;
        req.Credentials=null;req.UseDefaultCredentials=false;req.CookieContainer=null;
        req.UserAgent="Luma/16.0 (Windows; silent game preview)";
        using(token.Register(req.Abort))
        using(var res=(HttpWebResponse)req.GetResponse()){
            if(res.StatusCode!=HttpStatusCode.OK||res.ContentLength>limit)throw new InvalidDataException();
            using(var input=res.GetResponseStream())
            using(var buffer=new MemoryStream()){
                var block=new byte[16384];int got;
                while((got=input.Read(block,0,block.Length))>0){
                    token.ThrowIfCancellationRequested();
                    if(buffer.Length+got>limit)throw new InvalidDataException();
                    buffer.Write(block,0,got);
                }
                return buffer.ToArray();
            }
        }
    }
    internal static byte[] Fetch(string id,string country,CancellationToken token){
        string query=Query(id,country);
        if(query==null)return null;
        string manifest=Manifest(id,Encoding.UTF8.GetString(Download(query,1<<20,token)));
        if(manifest==null)return null;
        string track=VideoTrack(Encoding.UTF8.GetString(Download(manifest,131072,token)));
        if(track==null)return null;
        string root=manifest.Substring(0,manifest.Length-"dash_h264.mpd".Length)+"dash_h264/";
        var first=Download(root+"init-stream"+track+".m4s",65536,token);
        if(!VideoOnly(first))return null;
        using(var output=new MemoryStream()){
            output.Write(first,0,first.Length);
            for(int i=1;i<=5;i++){
                token.ThrowIfCancellationRequested();
                try{
                    string url=root+"chunk-stream"+track+"-"+i.ToString("D5",CultureInfo.InvariantCulture)+".m4s";
                    var segment=Download(url,Math.Min(2<<20,MaxBytes-(int)output.Length),token);
                    if(segment.Length<16)break;
                    output.Write(segment,0,segment.Length);
                }catch(WebException){if(i==1)throw;break;}
            }
            token.ThrowIfCancellationRequested();
            return output.Length>first.Length?output.ToArray():null;
        }
    }
}
