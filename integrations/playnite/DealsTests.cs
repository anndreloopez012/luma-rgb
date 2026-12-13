using System;
using System.Linq;
using System.Threading;
using Newtonsoft.Json.Linq;

public sealed partial class LumaCollections
{
    static void DealCheck(bool ok,string label){
        if(!ok)throw new InvalidOperationException(label);
    }
    public static void Main(string[] args){
        var now=DateTimeOffset.FromUnixTimeSeconds(1800000000L);
        var a=ShopJson(@"{'specials':{'items':[{'type':0,'id':5,'name':'Ejemplo','discounted':true,'windows_available':true,
            'currency':'USD','discount_percent':50,'final_price':100,'original_price':200,'discount_expiration':1800000030}]}}");
        var b=ShopJson(@"{'products':[{'id':'83','slug':'gog_test','title':'Prueba','productType':'game','productState':'default',
            'operatingSystems':['windows'],'price':{'discount':'-25%','finalMoney':{'amount':'1.50','currency':'EUR'},
            'baseMoney':{'amount':'2.00','currency':'EUR'}}}]}");
        var both=MergeDeals(a,b,"GT",now);
        DealCheck(both.Count==2&&both[0].Store=="Steam"&&both[1].Store=="GOG","merge");
        DealCheck(both[0].Discount=="-50%"&&both[0].Price.EndsWith(" USD")&&both[0].Expires==now.UtcDateTime.AddSeconds(30),"Steam");
        DealCheck(both[1].Discount=="-25%"&&both[1].Price.EndsWith(" EUR")&&both[1].Expires==now.UtcDateTime.AddMinutes(2),"GOG");
        DealCheck(MergeDeals(a,null,"GT",now.AddSeconds(30)).Count==0,"expired");
        DealCheck(MergeDeals(null,null,"GT",now)==null&&MergeDeals(null,b,"GT",now).Count==1,"partial");
        var rows=(JArray)ShopToken(a,"specials.items");
        rows.Add(rows[0].DeepClone());
        DealCheck(MergeDeals(a,null,"GT",now).Count==1,"duplicates");
        for(int i=1;i<15;i++){
            var next=rows[0].DeepClone();
            next["id"]=i+5;
            rows.Add(next);
        }
        DealCheck(MergeDeals(a,null,"GT",now).Count==8,"limit");
        foreach(var row in rows)row["final_price"]=0;
        b["products"][0]["slug"]="../bad";
        DealCheck(MergeDeals(a,b,"GT",now).Count==0,"free or unsafe");
        b["products"][0]["slug"]="gog_test";
        b["products"][0]["price"]["baseMoney"]["currency"]="USD";
        DealCheck(MergeDeals(null,b,"GT",now).Count==0,"mixed currency");
        DealCheck(FetchDealsAsync("GT&cc=US",CancellationToken.None).GetAwaiter().GetResult()==null,"region");
        try{FetchDealsAsync("GT",new CancellationToken(true)).GetAwaiter().GetResult();DealCheck(false,"cancel");}
        catch(OperationCanceledException){}
        Console.WriteLine("PASS deals · validation, dates, currencies, partial availability, duplicates, cancellation");
        if(!args.Contains("--public"))return;
        var live=FetchDealsAsync("GT",CancellationToken.None).GetAwaiter().GetResult();
        DealCheck(live!=null&&live.Count>0&&live.All(i=>i.Region=="GT"&&i.Discount!=""&&i.Expires>DateTime.UtcNow),"live availability");
        foreach(var group in live.GroupBy(i=>i.Store))
            Console.WriteLine(group.Key+" "+group.Count()+" · "+group.First().Title+" "+group.First().Price+" "+group.First().Discount);
        live[0].Title="";
        DealCheck(FetchDealsAsync("GT",CancellationToken.None).GetAwaiter().GetResult()[0].Title!="","isolated cache");
    }
}
