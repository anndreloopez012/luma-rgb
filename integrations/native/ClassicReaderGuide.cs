using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Controls;
using Microsoft.Web.WebView2.Core;

// A guide never adds steamcommunity.com to the shop allowlist. Reuse the
// response already fetched for the selected guide. WebView2 sees a document
// assembled from escaped text and canonical Steam image URLs only.
internal sealed partial class ClassicReader {
    internal sealed class SteamGuide {
        const string Origin="https://steamcommunity.com";
        static readonly string[] Images={"images.steamusercontent.com","steamuserimages-a.akamaihd.net"};
        static readonly Regex Tag=new Regex(@"<img\s[^>]{0,3500}>",RegexOptions.CultureInvariant|RegexOptions.IgnoreCase,TimeSpan.FromMilliseconds(160));
        static readonly Regex Source=new Regex(@"\s(?:src|data-src)\s*=\s*[""']([^""']{1,1800})[""']",RegexOptions.CultureInvariant|RegexOptions.IgnoreCase,TimeSpan.FromMilliseconds(120));
        readonly byte[] document;
        readonly string path;
        internal readonly string Id,App;
        internal readonly string Text;
        internal readonly int Pictures;
        internal string Url(bool fixture){return (fixture?OfflinePage.Origin:Origin)+path;}
        internal static bool Asset(string address){
            Uri url;
            return !String.IsNullOrWhiteSpace(address)&&address.Length<=1800&&!address.Contains("\\")&&
                Uri.TryCreate(address,UriKind.Absolute,out url)&&url.Scheme==Uri.UriSchemeHttps&&url.IsDefaultPort&&
                String.IsNullOrEmpty(url.UserInfo)&&url.Fragment==""&&Array.IndexOf(Images,url.IdnHost)>=0&&
                Regex.IsMatch(url.AbsolutePath,@"\A/ugc/[A-Za-z0-9/_-]+\z",RegexOptions.CultureInvariant);
        }
        internal SteamGuide(string app,string id,string title,string html){
            if(!Regex.IsMatch(app??"", @"\A[1-9][0-9]{0,9}\z")||!Regex.IsMatch(id??"", @"\A[1-9][0-9]{0,11}\z")||
               String.IsNullOrEmpty(html)||html.Length>2097152||!html.Contains("data-appid=\""+app+"\""))
                throw new InvalidDataException("La guía no corresponde al juego");
            App=app;Id=id;path="/sharedfiles/filedetails/?id="+id+"&l=spanish";
            Text=Luz.Community156.Read(app,html);
            // Replace only approved image tags with per-document text markers.
            // The existing guide parser strips all source HTML and non-guide
            // sections, including avatars and unrelated navigation controls.
            var marker="luma"+Guid.NewGuid().ToString("N")+"_";
            var photos=new List<string>();
            string expanded;
            try{
                expanded=Tag.Replace(html,tag=>{
                    if(photos.Count>=128)return "";
                    foreach(Match candidate in Source.Matches(tag.Value)){
                        string src=WebUtility.HtmlDecode(candidate.Groups[1].Value);
                        if(!Asset(src))continue;
                        photos.Add(WebUtility.HtmlEncode(src));
                        return marker+(photos.Count-1)+"_";
                    }
                    return "";
                });
                if(photos.Count==0)return;
                expanded=Luz.Community156.Read(app,expanded);
            }catch(RegexMatchTimeoutException){return;}
            var output=new StringBuilder("<!doctype html><html lang='es'><meta charset='utf-8'><title>Guía visual</title>"+
                "<style>body{background:#06101b;color:#d3dfec;font:25px/1.62 'Segoe UI',sans-serif;margin:42px auto 82px;"+
                "width:88%;max-width:1200px;overflow-wrap:anywhere}h1{color:#fff;font-size:1.5em}h2{color:#65ffe0;font-size:1.25em;"+
                "border-top:1px solid #244353;padding-top:1em}article{white-space:pre-wrap}"+
                "img{max-width:100%;display:block;margin:24px auto;border-radius:15px}</style><h1>");
            output.Append(WebUtility.HtmlEncode(title)).Append("</h1>");
            int total=0;
            foreach(var block in expanded.Split(new[]{"\r\n\r\n"},StringSplitOptions.RemoveEmptyEntries)){
                int split=block.IndexOf("\r\n",StringComparison.Ordinal);
                if(split>0)output.Append("<h2>").Append(WebUtility.HtmlEncode(block.Substring(0,split))).Append("</h2>");
                string encoded=WebUtility.HtmlEncode(split>0?block.Substring(split+2):block);
                output.Append("<article>").Append(Regex.Replace(encoded,marker+@"([0-9]+)_",m=>{
                    string photo=photos[Int32.Parse(m.Groups[1].Value)];
                    return "<img loading='lazy' referrerpolicy='no-referrer' alt='Ilustración "+(++total)+"' src=\""+photo+"\">";
                })).Append("</article>");
            }
            if(total==0)return;
            Pictures=total;document=Encoding.UTF8.GetBytes(output.Append("</html>").ToString());
        }
        internal CoreWebView2WebResourceResponse Reply(CoreWebView2Environment env){
            return env.CreateWebResourceResponse(new MemoryStream(document,false),200,"OK",
                "Content-Type: text/html; charset=utf-8\r\nCache-Control: no-store\r\nReferrer-Policy: no-referrer\r\n"+
                "Content-Security-Policy: default-src 'none'; base-uri 'none'; form-action 'none'; style-src 'unsafe-inline'; img-src https://"+
                String.Join(" https://",Images));
        }
    }
    internal static ClassicReader Illustrations(Grid layer,SteamGuide article,Action close,OfflinePage fixture){
        if(article==null||article.Pictures==0)throw new ArgumentException("Guía sin imágenes");
        return new ClassicReader(layer,article.Url(fixture!=null),close,fixture,article);
    }
    const string Section=@"(()=>{const headings=Array.from(document.querySelectorAll('h2,img')).filter(node=>{
if(node.tagName==='H2')return true;
const box=node.getBoundingClientRect();
return node.complete&&node.naturalWidth>0&&box.width>=32&&box.height>=32;
});
if(!forward)headings.reverse();
const next=headings.find(node=>forward?node.getBoundingClientRect().top>12:node.getBoundingClientRect().top < -12);
if(next)next.scrollIntoView({block:'start',behavior:'instant'});else window.scrollTo({top:forward?document.documentElement.scrollHeight:0,behavior:'instant'});})()";
}
