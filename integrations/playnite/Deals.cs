using System;
using System.Linq;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

public sealed partial class LumaCollections
{
    static class DealsCache {
        internal static readonly SemaphoreSlim Gate=new SemaphoreSlim(1,1);
        internal static DateTime Refresh;
        internal static string Market;
        internal static List<StoreInfo> Items;
    }

    static bool DealFlag(JToken item,string path){
        var value=ShopToken(item,path);
        return value!=null&&value.Type==JTokenType.Boolean&&(bool)value;
    }
    static List<StoreInfo> DealsFor(JArray items,bool steam,string region,DateTimeOffset now) {
        var result=new List<StoreInfo>();
        foreach(var item in items.OfType<JObject>().Take(64)){
            string id=ShopText(item,"id"),title=ShopText(item,steam?"name":"title").Trim();
            if(!ShopId(id)||!ShopPattern(title,@"[^\p{C}\p{Zl}\p{Zp}]{1,150}")||result.Any(r=>r.Key==id))continue;
            var deal=new StoreInfo{Key=id,Title=title,Store=steam?"Steam":"GOG",Region=region,Status="Oferta",
                Checked=now.LocalDateTime.ToString("dd/MM/yyyy HH:mm"),Expires=now.UtcDateTime.AddMinutes(2)};
            decimal final,list,percent;
            string currency;
            if(steam){
                if(ShopText(item,"type")!="0"||!DealFlag(item,"discounted")||!DealFlag(item,"windows_available"))continue;
                currency=ShopText(item,"currency");
                percent=ShopNum(item,"discount_percent");
                list=ShopNum(item,"original_price")/100;
                final=ShopNum(item,"final_price")/100;
                var expiration=ShopText(item,"discount_expiration");
                if(!ShopPattern(expiration,"[1-9][0-9]{9}"))continue;
                var end=DateTimeOffset.FromUnixTimeSeconds(long.Parse(expiration,CultureInfo.InvariantCulture));
                if(end<=now)continue;
                if(end.UtcDateTime<deal.Expires)deal.Expires=end.UtcDateTime;
                deal.Ends=end.LocalDateTime.ToString("dd/MM/yyyy HH:mm");
                deal.Url="https://store.steampowered.com/app/"+id+"/";
            }else{
                string slug=ShopText(item,"slug"),label=ShopText(item,"price.discount");
                if(ShopText(item,"productType")!="game"||ShopText(item,"productState")!="default"||
                    !ShopContains(item,"operatingSystems","windows")||!ShopPattern(slug,ShopSlug)||
                    !ShopPattern(label,"-[1-9][0-9]?%"))continue;
                currency=ShopText(item,"price.finalMoney.currency");
                if(currency!=ShopText(item,"price.baseMoney.currency"))continue;
                list=ShopNum(item,"price.baseMoney.amount");
                final=ShopNum(item,"price.finalMoney.amount");
                percent=decimal.Parse(label.Trim('-','%'),CultureInfo.InvariantCulture);
                deal.Url=GogGame+slug;
            }
            // Retain the store's own percentage, allowing for cent rounding.
            if(final<=0||final>=list||Math.Round(final,2)!=final||Math.Round(list,2)!=list||
                percent<=0||percent>=100||Math.Truncate(percent)!=percent||
                Math.Abs(100*(list-final)/list-percent)>1||result.Any(r=>r.Url==deal.Url))continue;
            ShopPrice(deal,currency,final,list,percent);
            if(deal.Discount=="")continue;
            result.Add(deal);
            if(result.Count==8)break;
        }
        return result;
    }

    static List<StoreInfo> MergeDeals(JObject steam,JObject gog,string region,DateTimeOffset now){
        var a=ShopToken(steam,"specials.items") as JArray;
        var b=ShopToken(gog,"products") as JArray;
        if(a==null&&b==null)return null;
        var left=DealsFor(a??new JArray(),true,region,now);
        var right=DealsFor(b??new JArray(),false,region,now);
        var result=new List<StoreInfo>();
        for(int i=0;i<Math.Max(left.Count,right.Count);i++){
            if(i<left.Count)result.Add(left[i]);
            if(i<right.Count)result.Add(right[i]);
        }
        return result;
    }

    // The catalog default currency may differ from the Windows currency.
    // Always render the currency actually returned by the selected market.
    static string GogCurrency(string region){
        if(region=="GT"||region=="US")return "&currencyCode=USD";
        string local=new RegionInfo(region).ISOCurrencySymbol;
        return new[]{"EUR","GBP","CAD","AUD","BRL","PLN","CHF","NOK","SEK","DKK","CNY"}.Contains(local)
            ?"&currencyCode="+local:"";
    }
    public static async Task<List<StoreInfo>> FetchDealsAsync(string market,CancellationToken token){
        token.ThrowIfCancellationRequested();
        string region=MarketCode(market);
        if(region=="")return null;
        await DealsCache.Gate.WaitAsync(token).ConfigureAwait(false);
        try{
            if(region!=DealsCache.Market||DateTime.UtcNow>=DealsCache.Refresh){
                using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(token)){
                    timeout.CancelAfter(TimeSpan.FromSeconds(7));
                    var responses=await Task.WhenAll(
                        ShopGet("https://store.steampowered.com/api/featuredcategories/?cc="+region+"&l=spanish",timeout.Token),
                        ShopGet("https://catalog.gog.com/v1/catalog?limit=8&order=desc:trending&discounted=true&countryCode="+
                            region+"&locale=es-ES"+GogCurrency(region)+"&productType=in:game",timeout.Token)
                    ).ConfigureAwait(false);
                    token.ThrowIfCancellationRequested();
                    var now=DateTimeOffset.UtcNow;
                    var deals=MergeDeals(responses[0],responses[1],region,now);
                    token.ThrowIfCancellationRequested();
                    DealsCache.Items=deals;
                    DealsCache.Market=region;
                    DealsCache.Refresh=deals==null||deals.Count==0?now.UtcDateTime.AddSeconds(15):deals.Min(i=>i.Expires);
                }
            }
            return DealsCache.Items==null?null:DealsCache.Items.Where(i=>i.Expires>DateTime.UtcNow).Select(i=>i.Copy()).ToList();
        }finally{DealsCache.Gate.Release();}
    }
}
