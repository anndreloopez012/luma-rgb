using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;

// Provider rows contain display data and local keys, never external commands.
// Refreshing is read-only. Only a focused A press invokes the matching handler.
internal static partial class NativeCommunity160 {
    internal sealed class Item {
        internal string title="",detail="",image="",action="";
        internal bool unlocked,hidden,online,ingame;
        internal string icon="",id="";
        internal long date;
        internal Func<string> perform;
    }
    internal sealed class Result {
        internal string summary="";
        internal Item[] items=new Item[0];
        internal int unlocked=-1,total=-1;
        internal uint socialOwner;
        internal DateTime validUntil;
    }
    internal static string Activate(Item item){
        if(item==null||item.perform==null||String.IsNullOrEmpty(item.action))return "";
        try{return item.perform()??"";}catch{return "No se pudo abrir el destino. Revisa el cliente de la plataforma.";}
    }
    static Item Choice(string title,string detail,string action,Func<string> perform){
        return new Item{title=title,detail=detail,action=action,perform=perform};
    }
    static string Plain(string value,int limit){
        var s=new string((value??"").Replace('\n',' ').Replace('\r',' ').Take(limit)
            .Where(c=>!Char.IsControl(c)&&Char.GetUnicodeCategory(c)!=System.Globalization.UnicodeCategory.Format).ToArray()).Trim();
        return s.Length>0&&Char.IsHighSurrogate(s[s.Length-1])?s.Substring(0,s.Length-1):s;
    }
    internal static bool SteamId(string id){
        uint n;
        return !String.IsNullOrEmpty(id)&&id.Length<=10&&uint.TryParse(id,out n)&&n>0&&id==n.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
    static string SteamFolder(out uint user){
        user=0;
        try{
            const string key=@"HKEY_CURRENT_USER\Software\Valve\Steam";
            string path=Convert.ToString(Registry.GetValue(key,"SteamPath","")).Replace('/','\\');
            if(!NativeLibrary159.LocalFolder(path))return "";
            user=unchecked((uint)(int)Registry.GetValue(key+@"\ActiveProcess","ActiveUser",0));
            return path;
        }catch{return "";}
    }
    static byte[] Bounded(string path,int max){
        if(!NativeLibrary159.LocalFile(path,max))return null;
        using(var s=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
        using(var r=new BinaryReader(s)){
            if(s.Length<=0||s.Length>max)return null;
            int n=(int)s.Length;
            byte[] bytes=r.ReadBytes(n);
            return bytes.Length==n&&s.Length==n?bytes:null;
        }
    }
#if LUMA_PARITY
    static string SocialData{get{return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Preview","Community");}}
#else
    static string SocialData{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"LumaPC\Native159\Community");}}
#endif
    static bool Prepare(string dir){
#if LUMA_PARITY
        // The separate WPF host only owns its Preview\Community subtree.
        // Walk from the existing executable directory so Preview can be
        // created on first use and every component is checked for redirects.
        var home=AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
        if(!String.Equals(dir,SocialData,StringComparison.OrdinalIgnoreCase)&&
            !String.Equals(dir,Path.Combine(SocialData,"Awards"),StringComparison.OrdinalIgnoreCase))return false;
#else
        var home=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
#endif
        if(!NativeLibrary159.LocalFolder(home)||!dir.StartsWith(home+@"\",StringComparison.OrdinalIgnoreCase))return false;
        foreach(var segment in dir.Substring(home.Length+1).Split('\\')){
            if(!Regex.IsMatch(segment,@"\A[A-Za-z0-9]+\z"))return false;
            home=Path.Combine(home,segment);
            if(!Directory.Exists(home))Directory.CreateDirectory(home);
            if(!NativeLibrary159.LocalFolder(home))return false;
        }
        return true;
    }
    internal static Uri SteamRedirect(string location){
        Uri dest;
        if(String.IsNullOrEmpty(location)||location.Length>300||!Uri.TryCreate(location,UriKind.Absolute,out dest)||
            dest.Scheme!="https"||dest.Host!="steamcommunity.com"||!dest.IsDefaultPort||dest.UserInfo!=""||
            dest.Fragment!=""||!Regex.IsMatch(dest.AbsolutePath,@"\A/id/[a-zA-Z0-9_-]{1,64}/friends/?\z"))return null;
        return new Uri("https://steamcommunity.com"+dest.AbsolutePath+"?l=english");
    }
    internal static SecurityProtocolType SocialProtocols180(SecurityProtocolType current){
        // Keep OS policy (0) and modern TLS choices. A fresh .NET Framework
        // process may start with only legacy protocols until a store is opened.
        return current==0||(current&SecurityProtocolType.Tls12)!=0||((int)current&0x3000)!=0?
            current:SecurityProtocolType.Tls12;
    }
    static byte[] PublicGet(Uri uri,bool image,int max,bool canonical=false){
        // Only the canonical Steam friend list may redirect, once. No
        // browser profile, cookies, account credentials, referrer or auth headers.
        if(uri.Scheme!="https"||!uri.IsDefaultPort||uri.UserInfo!="")return null;
        var current=ServicePointManager.SecurityProtocol;
        var selected=SocialProtocols180(current);
        if(current!=selected)ServicePointManager.SecurityProtocol=selected;
        var req=(HttpWebRequest)WebRequest.Create(uri);
        req.AllowAutoRedirect=false;req.Timeout=4600;req.ReadWriteTimeout=3500;req.UserAgent="Luma/16.0";
        req.AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate;
        req.UseDefaultCredentials=false;req.CookieContainer=null;
        using(var response=(HttpWebResponse)req.GetResponse()){
            if(!image&&!canonical&&uri.Host=="steamcommunity.com"&&
                (response.StatusCode==HttpStatusCode.MovedPermanently||response.StatusCode==HttpStatusCode.Found||
                 (int)response.StatusCode==307||(int)response.StatusCode==308)){
                var target=SteamRedirect(response.Headers["Location"]);
                response.Close();
                return target==null?null:PublicGet(target,false,max,true);
            }
            if(response.StatusCode!=HttpStatusCode.OK||response.ContentLength>max)return null;
            var kind=response.ContentType.Split(';')[0].Trim().ToLowerInvariant();
            if(image?kind!="image/jpeg"&&kind!="image/png":kind!="text/html")return null;
            using(var input=response.GetResponseStream())
            using(var result=new MemoryStream()){
                byte[] chunk=new byte[8192];int size;
                while((size=input.Read(chunk,0,chunk.Length))>0){
                    if(result.Length+size>max)return null;
                    result.Write(chunk,0,size);
                }
                return result.ToArray();
            }
        }
    }
    const string SteamCDN="https://shared.steamstatic.com/community_assets/images/apps/";
    internal static string SteamIcon(string game,string file){
        if(!SteamId(game)||String.IsNullOrEmpty(file)||file.Length>380||file.Contains(".."))return "";
        if(file.IndexOf('/')>=0){
            var m=Regex.Match(file,@"\Ahttps://(?:shared\.steamstatic\.com/community_assets|cdn\.(?:akamai|cloudflare)\.steamstatic\.com/steamcommunity/public|steamcdn-a\.akamaihd\.net/steamcommunity/public|steamcommunity-a\.akamaihd\.net/public|steamcdn\.akamaihd\.net/steamcommunity/public)/images/apps/([0-9]+)/([^/]+)\z",RegexOptions.IgnoreCase);
            if(!m.Success||m.Groups[1].Value!=game)return "";
            file=m.Groups[2].Value;
        }
        return Regex.IsMatch(file,@"\A[A-Za-z0-9_-][A-Za-z0-9_\-.]{0,145}\.(?:jpe?g|png)\z",RegexOptions.IgnoreCase)?SteamCDN+game+"/"+file:"";
    }
    internal static string GogIcon(string url){
        return url!=null&&url.Length<250&&Regex.IsMatch(url,@"\Ahttps://images\.gog\.com/[a-f0-9]{24,128}(?:_[A-Za-z0-9_-]{1,48})?\.(?:png|jpe?g)\z")?url:"";
    }
    static string CachedIcon(string url){
        if(String.IsNullOrEmpty(url))return "";
        var stem=Path.Combine(SocialData,"Awards",NativeLibrary159.NativeHash(url));
        foreach(string ext in new[]{".jpg",".png"}){
            string full=stem+ext;
            if(File.Exists(full)&&NativeLibrary159.LocalFile(full,524288))return NativeLibrary159.NativeArt(full);
        }
        return "";
    }
    static readonly SemaphoreSlim downloads=new SemaphoreSlim(3,3);
    internal static string Artwork(Item item){
        if(item==null||item.hidden)return "";
        if(!String.IsNullOrEmpty(item.image))return item.image;
        if(item.icon==""||item.icon!=SteamIcon(item.id,item.icon)&&GogIcon(item.icon)=="")return "";
        if(!downloads.Wait(1200))return "";
        string tmp=null;
        try{
            string url=item.icon;
            var existing=CachedIcon(url);
            if(existing!="")return existing;
            string dir=Path.Combine(SocialData,"Awards");
            if(!Prepare(dir)||Directory.EnumerateFiles(dir).Take(4096).Count()>=4096)return "";
            var bytes=PublicGet(new Uri(url),true,524288);
            if(bytes==null||bytes.Length<12)return "";
            string ext=bytes[0]==137&&bytes[1]==80?".png":bytes[0]==255&&bytes[1]==216?".jpg":"";
            if(ext=="")return "";
            var name=Path.Combine(dir,NativeLibrary159.NativeHash(url)+ext);
            tmp=Path.Combine(dir,Guid.NewGuid().ToString("N")+ext);
            using(var output=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))output.Write(bytes,0,bytes.Length);
            if(NativeLibrary159.NativeArt(tmp)=="")return "";
            if(!File.Exists(name))File.Move(tmp,name);
            return CachedIcon(url);
        }catch{return "";}
        finally{try{if(tmp!=null&&File.Exists(tmp))File.Delete(tmp);}catch{}downloads.Release();}
    }
    internal static Result Awards(NativeLibrary159.Entry game){
        var result=new Result();
        var more=new List<Item>();
        if(game==null){result.summary="Elige un juego para ver sus logros.";return result;}
        try{
            if(game.source=="Steam"&&SteamId(game.token)){
                string id=game.token;
                more.Add(Choice("Abrir logros en Steam","Consultar la ficha de tu cuenta en Steam.","steam.awards",
                    ()=>OpenSteam("steam://openurl/https://steamcommunity.com/my/stats/"+id+"/achievements/")));
                result=SteamAwards(id)??result;
            }else if(game.source=="GOG"&&SteamId(game.token)){
                result=GalaxyAwards(game.token)??result;
                more.Add(GalaxyChoice());
            }else if(game.source=="Epic")more.Add(EpicChoice());
            else if(game.source=="Xbox")more.Add(XboxChoice());
        }catch{}
        if(result.total<0)result.summary=more.Count>0?"Sin progreso local verificable · Consulta tu cuenta":"Este juego no proporciona logros locales";
        foreach(var row in result.items)if(!row.hidden&&row.icon!="")row.image=CachedIcon(row.icon);
        result.items=result.items.Concat(more).ToArray();return result;
    }
}
