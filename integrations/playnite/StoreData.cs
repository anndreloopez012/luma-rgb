using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Playnite.SDK.Models;

public sealed partial class LumaCollections
{
    // StoreFor is local only. Credentials, account IDs, library lists, titles and
    // arbitrary link URLs never enter an HTTP request from this component.
    public sealed class StoreInfo {
        public Guid Id;
        public string Title="", Store="", Url="", Region="", Price="", Original="", Discount="", Reviews="",
            Release="", Checked="", Status="", Players="", Currency="", Ends="";
        internal string Key="";
        internal DateTime Expires;
        internal StoreInfo Copy(){ return (StoreInfo)MemberwiseClone(); }
    }

    static bool ShopPattern(string s, string pattern) {
        return !String.IsNullOrEmpty(s) && s.Length<=512 &&
            Regex.IsMatch(s,@"\A(?:"+pattern+@")\z",RegexOptions.CultureInvariant);
    }
    static bool ShopId(string s){
        uint n;
        return ShopPattern(s,"[1-9][0-9]{0,9}") && uint.TryParse(s,out n);
    }
    static string ShopPath(string url,string domain,string pattern) {
        Uri uri;
        if(String.IsNullOrEmpty(url)||url.Length>1024||!Uri.TryCreate(url,UriKind.Absolute,out uri)
           ||uri.Scheme!="https"||!uri.IsDefaultPort||uri.UserInfo!=""||uri.Host!=domain)return "";
        var m=Regex.Match(uri.AbsolutePath,@"\A/"+pattern+@"/?\z",RegexOptions.CultureInvariant);
        return m.Success ? m.Groups[1].Value : "";
    }
    static string MarketCode(string code) {
        try {
            if(code==null)code=RegionInfo.CurrentRegion.TwoLetterISORegionName;
            if(!ShopPattern(code,"[a-zA-Z]{2}"))return "";
            code=code.ToUpperInvariant();
            return code!="IV" && new RegionInfo(code).TwoLetterISORegionName==code?code:"";
        } catch(ArgumentException){return "";}
    }
    const string XboxProduct="https://www.xbox.com/games/store/-/";
    const string GogGame="https://www.gog.com/game/";
    const string ShopSlug="[a-zA-Z0-9_-]{1,160}";
    const string XboxCode="[0-9A-Z]{12}";
    const string XboxPfn=@"[A-Za-z0-9.-]{3,50}_[a-z0-9]{13}";

    public static StoreInfo StoreFor(Game game,string market=null) {
        if(game==null)return null;
        string id=game.GameId??"", plugin=game.PluginId.ToString("D");
        // Search fallback is only opened by the user's explicit action in their browser.
        string title=game.Name??"";
        if(title.Length>160)title=title.Substring(0,char.IsHighSurrogate(title[159])?159:160);
        string query=Uri.EscapeDataString(Encoding.UTF8.GetString(Encoding.UTF8.GetBytes(title)));
        var r=new StoreInfo{Id=game.Id,Title=title,Region=MarketCode(market),Status="Ver en la tienda"};
        var links=game.Links==null ? new string[0] : game.Links.Where(p=>p!=null).Take(24).Select(p=>p.Url).ToArray();
        switch(plugin){
        case "cb91dfc9-b977-43bf-8e70-55f46e410fab":
            r.Store="Steam";
            if(ShopId(id))r.Key=id;
            r.Url=r.Key==""?"https://store.steampowered.com/search/?term="+query:"https://store.steampowered.com/app/"+id+"/";
            break;
        case "aebe8b7c-6dc3-4a66-af31-e7375c6b5e9e":
            r.Store="GOG";
            if(ShopId(id))r.Key=id;
            var gog=links.Select(u=>ShopPath(u,"www.gog.com","(?:[a-z]{2}/)?game/("+ShopSlug+")")).FirstOrDefault(s=>s!="");
            r.Url=gog==null ? "https://www.gog.com/games?query="+query : GogGame+gog;
            break;
        case "00000002-dbd1-46c6-b5d0-b1ba559d10e4":
            // Epic's Ecom offers require identity and sandbox authorization.
            r.Store="Epic";
            var epic=links.Select(u=>ShopPath(u,"store.epicgames.com","(?:[a-z]{2}(?:-[A-Za-z]{2})?/)?p/("+ShopSlug+")"))
                .Concat(links.Select(u=>ShopPath(u,"www.epicgames.com","store/(?:[a-z]{2}(?:-[A-Za-z]{2})?/)?product/("+ShopSlug+")(?:/home)?")))
                .FirstOrDefault(s=>s!="");
            r.Url=epic==null?"https://store.epicgames.com/browse?q="+query:"https://store.epicgames.com/p/"+epic;
            break;
        case "7e4fbb5e-2ae3-48d4-8ba0-6b30e7a4e287":
            r.Store="Xbox";
            // Playnite's Windows integration normally saves the package family name.
            if(ShopPattern(id,XboxPfn))r.Key=id;
            else if(ShopPattern(id.ToUpperInvariant(),XboxCode))r.Key=id.ToUpperInvariant();
            else {
                var ms=links.Select(u=>ShopPath(u,"www.xbox.com","(?:[a-z]{2}-[A-Za-z]{2}/)?games/store/(?:[a-zA-Z0-9_%.-]+/)?([A-Za-z0-9]{12})"))
                    .Concat(links.Select(u=>ShopPath(u,"apps.microsoft.com","(?:detail/|store/detail/[^/]+/)([A-Za-z0-9]{12})")))
                    .Concat(links.Select(u=>ShopPath(u,"www.microsoft.com","(?:[a-z]{2}-[A-Za-z]{2}/)?(?:store/(?:apps/|p/[^/]+/)?|p/[^/]+/)([A-Za-z0-9]{12})")))
                    .Where(s=>s!="").Select(s=>s.ToUpperInvariant()).Distinct().ToArray();
                if(ms.Length==1)r.Key=ms[0];
            }
            r.Url=ShopPattern(r.Key,XboxCode) ? XboxProduct+r.Key:"https://www.xbox.com/search?q="+query;
            break;
        default:return null;
        }
        return r;
    }

    static class StoreWire {
        internal static readonly Dictionary<string,StoreInfo> Cache=new Dictionary<string,StoreInfo>();
        internal static readonly SemaphoreSlim Gate=new SemaphoreSlim(1,1);
    }
    static JObject ShopJson(string text) {
        using(var reader=new JsonTextReader(new StringReader(text)){MaxDepth=48,DateParseHandling=DateParseHandling.None,FloatParseHandling=FloatParseHandling.Decimal}){
            var result=JObject.Load(reader);
            if(reader.Read())throw new InvalidDataException();
            return result;
        }
    }
    static async Task<JObject> ShopGet(string url,CancellationToken cancel) {
        // Keep even DNS/proxy discovery off the dispatcher. A late response has
        // no side effects and cannot update the cache after a change of game.
        var request=Task.Run(()=>ReadStoreResponse(url,cancel));
        var deadline=Task.Delay(TimeSpan.FromSeconds(7),cancel);
        if(await Task.WhenAny(request,deadline).ConfigureAwait(false)!=request)return null;
        return await request.ConfigureAwait(false);
    }
    // Playnite 10.67 targets .NET 4.6.2. HttpClientHandler.SslProtocols
    // throws in that host. Retain OS defaults and add TLS 1.2 only if missing
    // from a legacy protocol list. Never change certificate validation.
    internal static async Task<byte[]> PublicBytes(string url,int limit,string mime,CancellationToken cancel){
        cancel.ThrowIfCancellationRequested();
        Uri address;
        if(limit<1||limit>4*1024*1024||!Uri.TryCreate(url,UriKind.Absolute,out address)||
            address.Scheme!=Uri.UriSchemeHttps||!address.IsDefaultPort||address.UserInfo!="")return null;
        var protocols=ServicePointManager.SecurityProtocol;
        if((int)protocols!=0&&(protocols&SecurityProtocolType.Tls12)==0&&((int)protocols&0x3000)==0)
            ServicePointManager.SecurityProtocol=protocols|SecurityProtocolType.Tls12;
        var req=(HttpWebRequest)WebRequest.Create(address);
        req.AllowAutoRedirect=false;req.UseDefaultCredentials=false;req.CookieContainer=null;
        req.Accept=mime;req.UserAgent="LumaDeck/1.14";req.Timeout=6000;req.ReadWriteTimeout=6000;
        req.AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate;
        using(var deadline=CancellationTokenSource.CreateLinkedTokenSource(cancel)){
            deadline.CancelAfter(6500);
            try{
                using(deadline.Token.Register(req.Abort))
                using(var res=(HttpWebResponse)await req.GetResponseAsync().ConfigureAwait(false)){
                    if(res.StatusCode!=HttpStatusCode.OK||res.ContentLength>limit)return null;
                    using(var stream=res.GetResponseStream())
                    using(var body=new MemoryStream()){
                        byte[] buf=new byte[8192];
                        while(true){
                            deadline.Token.ThrowIfCancellationRequested();
                            int n=await stream.ReadAsync(buf,0,buf.Length,deadline.Token).ConfigureAwait(false);
                            if(n==0)break;
                            if(body.Length+n>limit)return null;
                            body.Write(buf,0,n);
                        }
                        return body.ToArray();
                    }
                }
            }catch(WebException ex){if(ex.Response!=null)ex.Response.Close();cancel.ThrowIfCancellationRequested();return null;}
            catch(IOException){cancel.ThrowIfCancellationRequested();return null;}
            catch(OperationCanceledException){cancel.ThrowIfCancellationRequested();return null;}
        }
    }
    static async Task<JObject> ReadStoreResponse(string url,CancellationToken cancel) {
        try {
            var body=await PublicBytes(url,768*1024,"application/json",cancel).ConfigureAwait(false);
            return body==null?null:ShopJson(new UTF8Encoding(false,true).GetString(body));
        }catch(Exception){return null;} // Each optional feed can fail independently.
    }

    static JToken ShopToken(JToken o,string path){return o==null?null:o.SelectToken(path);}
    static string ShopText(JToken o,string path) {
        var t=ShopToken(o,path);
        return t!=null&&(t.Type==JTokenType.String||t.Type==JTokenType.Integer||t.Type==JTokenType.Float)
            ?Convert.ToString(((JValue)t).Value,CultureInfo.InvariantCulture):"";
    }
    static IEnumerable<JToken> ShopArray(JToken o,string path){
        return ShopToken(o,path) as JArray ?? new JArray();
    }
    static decimal ShopNum(JToken o,string path){
        string v=ShopText(o,path);
        decimal n;
        return ShopPattern(v,@"[0-9]{1,12}(?:\.[0-9]{1,18})?") &&
            decimal.TryParse(v,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out n)?n:-1m;
    }
    static string ShopDate(string date){
        DateTimeOffset dt;
        return DateTimeOffset.TryParse(date,CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal,out dt)
            &&dt.Year>=1950&&dt.Year<2200?dt.ToString("dd/MM/yyyy"):"";
    }
    static void ShopRating(StoreInfo r,decimal stars,decimal count){
        if(stars>0&&stars<=5&&count>0)r.Reviews=stars.ToString("0.0")+"/5 · "+count.ToString("N0")+" votos";
    }
    static void ShopPrice(StoreInfo r,string code,decimal amount,decimal list,decimal percent=-1){
        if(!ShopPattern(code,"[A-Z]{3}")||amount<0||amount>100000000000m)return;
        r.Currency=code;
        r.Price=amount.ToString("N2")+" "+code;
        if(list<=amount)return;
        r.Original=list.ToString("N2")+" "+code;
        decimal d=percent>=0&&percent<=100?percent:Math.Round(100*(list-amount)/list,0,MidpointRounding.AwayFromZero);
        if(d>0 && (d<100||amount==0))r.Discount="-"+d.ToString("0")+"%";
    }

    static void SteamData(StoreInfo r,JObject details,JObject reviews,JObject players) {
        var result=details==null?null:details[r.Key];
        var data=ShopToken(result,"data");
        if(ShopToken(result,"success")!=null&&ShopToken(result,"success").Type==JTokenType.Boolean&&
           (bool)ShopToken(result,"success")&&ShopText(data,"steam_appid")==r.Key) {
            string date=ShopText(data,"release_date.date");
            if(ShopPattern(date,@"[\p{L}0-9 /.,-]{1,32}"))r.Release=date;
            var p=ShopToken(data,"price_overview");
            if(p!=null)ShopPrice(r,ShopText(p,"currency"),ShopNum(p,"final")/100,ShopNum(p,"initial")/100,ShopNum(p,"discount_percent"));
            else if(ShopToken(data,"is_free")!=null&&ShopToken(data,"is_free").Type==JTokenType.Boolean&&(bool)ShopToken(data,"is_free"))
                r.Price="Gratis";
        }
        var score=ShopToken(reviews,"response.query_summary");
        decimal total=ShopNum(score,"total_reviews"),yes=ShopNum(score,"total_positive");
        if(total>0&&yes>=0&&yes<=total)r.Reviews=(100*yes/total).ToString("0")+"% positivas · "+total.ToString("N0");
        decimal now=ShopNum(players,"response.player_count");
        if(ShopNum(players,"response.result")==1&&now>=0)r.Players=now.ToString("N0");
    }
    static decimal GogAmount(string value,string currency) {
        if(!ShopPattern(value,"[0-9]{1,12} [A-Z]{3}")||!value.EndsWith(" "+currency,StringComparison.Ordinal))return -1;
        return decimal.Parse(value.Split(' ')[0],CultureInfo.InvariantCulture)/100;
    }
    static void GogData(StoreInfo r,JObject game,JObject prices,JObject score) {
        if(ShopText(game,"id")!=r.Key)return;
        string slug=ShopText(game,"slug");
        if(ShopPattern(slug,ShopSlug))r.Url=GogGame+slug;
        r.Release=ShopDate(ShopText(game,"release_date"));
        ShopRating(r,ShopNum(score,"value"),ShopNum(score,"count"));
        if(ShopText(prices,"_links.product.href")!="https://api.gog.com/products/"+r.Key||
           ShopText(prices,"_links.self.href")!="/api/products/"+r.Key+"/prices?countryCode="+r.Region)return;
        var p=ShopArray(prices,"_embedded.prices").FirstOrDefault();
        string currency=ShopText(p,"currency.code");
        ShopPrice(r,currency,GogAmount(ShopText(p,"finalPrice"),currency),GogAmount(ShopText(p,"basePrice"),currency));
    }
    static bool ShopContains(JToken o,string path,string expected) {
        return ShopArray(o,path).Any(t=>t.Type==JTokenType.String && (string)t==expected);
    }
    static bool OnSaleNow(JToken offer,string region,DateTimeOffset now,out DateTimeOffset until) {
        DateTimeOffset start;
        until=default(DateTimeOffset);
        // Ignore trials, member-only discounts, gifts and zero-valued license SKUs.
        return ShopContains(offer,"Markets",region) && ShopContains(offer,"Actions","Browse") &&
            ShopContains(offer,"Actions","Purchase") &&
            ShopArray(offer,"Conditions.ClientConditions.AllowedPlatforms").Any(p=>ShopText(p,"PlatformName")=="Windows.Desktop") &&
            DateTimeOffset.TryParse(ShopText(offer,"Conditions.StartDate"),CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal,out start) &&
            DateTimeOffset.TryParse(ShopText(offer,"Conditions.EndDate"),CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal,out until) &&
            start<=now && until>now;
    }
    static void XboxData(StoreInfo r,JObject response,DateTimeOffset now) {
        bool package=ShopPattern(r.Key,XboxPfn);
        var matches=ShopArray(response,"Products").Where(o=>package
              ?String.Equals(ShopText(o,"Properties.PackageFamilyName"),r.Key,StringComparison.OrdinalIgnoreCase)
              :ShopText(o,"ProductId")==r.Key).Take(2).ToList();
        if(matches.Count!=1)return;
        var game=matches[0];
        string id=ShopText(game,"ProductId");
        if(!ShopPattern(id,XboxCode)||(package&&!ShopContains(response,"BigIds",id)))return;
        r.Url=XboxProduct+id;
        var local=ShopArray(game,"MarketProperties").FirstOrDefault(x=>ShopContains(x,"Markets",r.Region));
        if(local==null)return;
        r.Release=ShopDate(ShopText(local,"OriginalReleaseDate"));
        var rating=ShopArray(local,"UsageData").FirstOrDefault(p=>ShopText(p,"AggregateTimeSpan")=="AllTime");
        ShopRating(r,ShopNum(rating,"AverageRating"),ShopNum(rating,"RatingCount"));
        string sku=ShopText(game,"PreferredSkuId");
        var plan=ShopArray(game,"DisplaySkuAvailabilities").FirstOrDefault(p=>sku!=""&&ShopText(p,"Sku.SkuId")==sku&&ShopText(p,"Sku.SkuType")=="full");
        JToken chosen=null;
        DateTimeOffset end=default(DateTimeOffset);
        foreach(var availability in ShopArray(plan,"Availabilities")){
            DateTimeOffset until;
            if(ShopText(availability,"SkuId")!=sku||!OnSaleNow(availability,r.Region,now,out until))continue;
            var p=ShopToken(availability,"OrderManagementData.Price");
            if(ShopNum(p,"ListPrice")<=0)continue;
            if(chosen!=null)return; // Multiple plans: let Xbox explain the options.
            chosen=p;end=until;
        }
        if(chosen==null)return;
        ShopPrice(r,ShopText(chosen,"CurrencyCode"),ShopNum(chosen,"ListPrice"),ShopNum(chosen,"MSRP"));
        if(end.Year<2200){
            if(r.Discount!="")r.Ends=end.LocalDateTime.ToString("dd/MM/yyyy HH:mm");
            if(end.UtcDateTime<r.Expires)r.Expires=end.UtcDateTime;
        }
    }

    public static async Task<StoreInfo> FetchStoreAsync(StoreInfo input,CancellationToken cancel,bool force=false) {
        cancel.ThrowIfCancellationRequested();
        if(input==null)return null;
        var r=new StoreInfo{Id=input.Id,Title=input.Title,Store=input.Store,Region=MarketCode(input.Region),Key=input.Key,
            Url=input.Url,Status="Ver en la tienda"};
        string id=r.Key, region=r.Region;
        bool xbox=r.Store=="Xbox"&&(ShopPattern(id,XboxPfn)||ShopPattern(id,XboxCode));
        if(!xbox&&(!(r.Store=="GOG"||r.Store=="Steam")||!ShopId(id)))return r;
        if(!ShopPattern(region,"[A-Z]{2}")){r.Status="Selecciona una región";return r;}
        string key=r.Id.ToString("N")+"|"+r.Store+"|"+id+"|"+region;
        await StoreWire.Gate.WaitAsync(cancel).ConfigureAwait(false);
        try{
            StoreInfo cached;
            if(!force&&StoreWire.Cache.TryGetValue(key,out cached)&&DateTime.UtcNow<cached.Expires)return cached.Copy();
            r.Expires=DateTime.UtcNow.AddMinutes(2);
            using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(cancel)){
                timeout.CancelAfter(TimeSpan.FromSeconds(7));
                CancellationToken ct=timeout.Token;
                if(r.Store=="Steam"){
                    var tasks=await Task.WhenAll(
                        ShopGet("https://store.steampowered.com/api/appdetails?appids="+id+"&cc="+region+"&l=spanish&filters=basic,price_overview,release_date",ct),
                        ShopGet("https://api.steampowered.com/IUserReviewsService/GetAppReviews/v1/?appid="+id+"&num_per_page=1&language=all",ct),
                        ShopGet("https://api.steampowered.com/ISteamUserStats/GetNumberOfCurrentPlayers/v1/?appid="+id,ct)
                    ).ConfigureAwait(false);
                    SteamData(r,tasks[0],tasks[1],tasks[2]);
                }else if(r.Store=="GOG"){
                    string product="https://api.gog.com/products/"+id;
                    var tasks=await Task.WhenAll(ShopGet(product,ct),ShopGet(product+"/prices?countryCode="+region,ct),
                        ShopGet("https://reviews.gog.com/v1/products/"+id+"/averageRating",ct)).ConfigureAwait(false);
                    GogData(r,tasks[0],tasks[1],tasks[2]);
                }else{
                    string query=ShopPattern(id,XboxPfn)?"/lookup?alternateId=PackageFamilyName&value="+id+"&fieldsTemplate=Details":"?bigIds="+id;
                    var product=await ShopGet("https://displaycatalog.mp.microsoft.com/v7.0/products"+query+
                        "&market="+region+"&languages=es-MX,en-US",ct).ConfigureAwait(false);
                    XboxData(r,product,DateTimeOffset.UtcNow);
                }
            }
            cancel.ThrowIfCancellationRequested();
            bool any=r.Price!=""||r.Reviews!=""||r.Release!=""||r.Players!="";
            r.Status=r.Price!=""?"Precio público":(any?"Precio en tienda":"Sin datos · Ver en tienda");
            if(any)r.Checked=DateTime.Now.ToString("dd/MM/yyyy HH:mm");
            else r.Expires=DateTime.UtcNow.AddSeconds(15);
            if(StoreWire.Cache.Count>=48)StoreWire.Cache.Clear();
            StoreWire.Cache[key]=r.Copy();
            return r;
        }finally{StoreWire.Gate.Release();}
    }

    // Editorial feed: the promotion dates belong to the promotion, not the
    // underlying catalog placeholder. Only use active named games marked free.
    static bool PromoTime(string s,out DateTimeOffset result) {
        result=default(DateTimeOffset);
        return ShopPattern(s,@"[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}(?:\.[0-9]{1,7})?Z") &&
               DateTimeOffset.TryParse(s,CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal,out result);
    }
    static List<StoreInfo> EpicPromotions(JObject feed,string region,DateTimeOffset now) {
        var result=new List<StoreInfo>();
        var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(var item in ShopArray(feed,"data.Catalog.searchStore.elements").Take(64)){
            string id=ShopText(item,"id"), title=ShopText(item,"title").Trim();
            if(!ShopPattern(id,"[a-fA-F0-9]{32}")||!ShopPattern(title,@"[^\p{C}]{1,150}")||
                title.IndexOf("Mystery Game",StringComparison.OrdinalIgnoreCase)>=0||
                ShopText(item,"status")!="ACTIVE"||ShopNum(item,"price.totalPrice.discountPrice")!=0||
                !ShopArray(item,"categories").Any(cat=>ShopText(cat,"path")=="games"))continue;
            string slug=ShopText(item,"productSlug");
            if(!ShopPattern(slug,ShopSlug)){
                slug=ShopArray(item,"offerMappings").Concat(ShopArray(item,"catalogNs.mappings"))
                    .Where(p=>ShopText(p,"pageType")=="productHome").Select(p=>ShopText(p,"pageSlug"))
                    .FirstOrDefault(path=>ShopPattern(path,ShopSlug));
            }
            if(!ShopPattern(slug,ShopSlug)||slug.IndexOf("mystery-game",StringComparison.OrdinalIgnoreCase)>=0)continue;
            var offers=ShopArray(item,"promotions.promotionalOffers").SelectMany(set=>ShopArray(set,"promotionalOffers"));
            foreach(var offer in offers){
                DateTimeOffset start,end;
                if(!PromoTime(ShopText(offer,"startDate"),out start)||!PromoTime(ShopText(offer,"endDate"),out end)
                    ||now<start||now>=end||ShopText(offer,"discountSetting.discountType")!="PERCENTAGE"
                    ||ShopNum(offer,"discountSetting.discountPercentage")!=0||!seen.Add(slug))continue;
                result.Add(new StoreInfo {
                    Store="Epic",Title=title,Region=region,Url="https://store.epicgames.com/es-MX/p/"+slug,
                    Price="Gratis",Status="Promoción de Epic",Expires=end.UtcDateTime,
                    Ends=end.LocalDateTime.ToString("dd/MM/yyyy HH:mm"),Checked=now.LocalDateTime.ToString("dd/MM/yyyy HH:mm")
                });
                break;
            }
        }
        return result.OrderBy(x=>x.Expires).ToList();
    }
    static class PromoCache {
        internal static readonly SemaphoreSlim Gate=new SemaphoreSlim(1,1);
        internal static DateTime Refresh;
        internal static string Market;
        internal static List<StoreInfo> Items;
    }
    // Empty = no verified active promotions. Null = the feed was unavailable.
    public static async Task<List<StoreInfo>> FetchEpicPromosAsync(string market,CancellationToken token) {
        token.ThrowIfCancellationRequested();
        string region=MarketCode(market);
        if(!ShopPattern(region,"[A-Z]{2}"))return null;
        await PromoCache.Gate.WaitAsync(token).ConfigureAwait(false);
        try{
            if(PromoCache.Market!=region||DateTime.UtcNow>=PromoCache.Refresh){
                using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(token)){
                    timeout.CancelAfter(TimeSpan.FromSeconds(7));
                    var feed=await ShopGet("https://store-site-backend-static.ak.epicgames.com/freeGamesPromotions?locale=es-MX&country="+region+"&allowCountries="+region,timeout.Token).ConfigureAwait(false);
                    token.ThrowIfCancellationRequested();
                    var now=DateTimeOffset.UtcNow;
                    var items=ShopToken(feed,"data.Catalog.searchStore.elements") is JArray?EpicPromotions(feed,region,now):null;
                    PromoCache.Market=region;
                    PromoCache.Items=items;
                    PromoCache.Refresh=now.UtcDateTime.AddSeconds(items==null?15:120);
                    if(items!=null&&items.Count>0&&items[0].Expires<PromoCache.Refresh)PromoCache.Refresh=items[0].Expires;
                }
            }
            if(PromoCache.Items==null)return null;
            return PromoCache.Items.Where(i=>DateTime.UtcNow<i.Expires).Select(i=>i.Copy()).ToList();
        }finally{PromoCache.Gate.Release();}
    }
}
