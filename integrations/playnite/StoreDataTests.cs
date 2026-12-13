using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Collections.ObjectModel;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Playnite.SDK.Models;

public sealed partial class LumaCollections {
    static int n;
    static void Check(bool test,string name){
        ++n;
        if(!test)throw new Exception("FAILED: "+name);
    }
    static readonly string[] ShopPlugins={
        "cb91dfc9-b977-43bf-8e70-55f46e410fab","aebe8b7c-6dc3-4a66-af31-e7375c6b5e9e",
        "00000002-dbd1-46c6-b5d0-b1ba559d10e4","7e4fbb5e-2ae3-48d4-8ba0-6b30e7a4e287"};
    static StoreInfo Make(int plugin,string id,string url=null) {
        var game=new Game("Test #1: DLC & Cafe"){PluginId=Guid.Parse(ShopPlugins[plugin]), GameId=id};
        if(url!=null)game.Links=new ObservableCollection<Link>{new Link{Name="Store",Url=url}};
        return StoreFor(game,"GT");
    }
    static void Synthetic(){
        Check(StoreFor(null)==null,"null game");
        Check(StoreFor(new Game("None"))==null,"emulators excluded");
        Check(MarketCode("GUATEMALA")=="","invalid country");
        Check(MarketCode("GT")=="GT"&&MarketCode("es")=="ES","valid codes");
        var s=Make(0,"620");var g=Make(1,"1207658924");
        var ep=Make(2,"test","https://store.epicgames.com/es-MX/p/example-game?a=b#track");
        var xbox=Make(3,"Microsoft.MinecraftUWP_8wekyb3d8bbwe");
        Check(s.Url=="https://store.steampowered.com/app/620/","Steam link");
        Check(ep.Url=="https://store.epicgames.com/p/example-game","Epic exact slug");
        Check(Make(2,"x","https://store.epicgames.com.fake.tld/p/not-real").Url.Contains("/browse?q="),"host");
        Check(Make(2,"x","https://evil@store.epicgames.com/p/other").Url.Contains("/browse?q="),"userinfo");
        Check(Make(2,"x","https://store.epicgames.com:9999/p/other").Url.Contains("/browse?q="),"port");
        Check(Make(2,"x","https://store.epicgames.com/p/a%2Fb").Url.Contains("/browse?q="),"encoded slash");
        Check(Make(1,"x","https://www.gog.com/en/game/the_witcher").Url=="https://www.gog.com/game/the_witcher","GOG link");
        Check(Make(3,"x","https://www.xbox.com/es-GT/games/store/game/9NKX70BBCDRN").Key=="9NKX70BBCDRN","Xbox link");
        Check(Make(3,"unresolved","https://www.microsoft.com/en-us/p/test/9NKX70BBCDRN").Key=="9NKX70BBCDRN","MS store slug");
        Check(Make(2,"example","https://www.epicgames.com/store/en-US/product/example-game/home").Url.EndsWith("/p/example-game"),"legacy epic");
        Check(xbox.Key=="Microsoft.MinecraftUWP_8wekyb3d8bbwe","Xbox package");
        Check(Make(3,"X", "https://apps.microsoft.com/detail/9NKX70BBCDRN?gl=GT").Key=="9NKX70BBCDRN","Microsoft link");
        Check(Make(0,"620&cc=US").Key=="" && Make(0,"620\n").Key=="" && Make(0,"0").Key=="" && Make(1,"1234567891234").Key=="","numeric guard");
        Check(Make(3,"x&y=1").Key=="","xbox guard");
        Check(FetchStoreAsync(ep,CancellationToken.None).Result.Price=="","no fake price");
        bool cancelled=false;
        var c=new CancellationTokenSource();c.Cancel();
        try{FetchStoreAsync(s,c.Token).GetAwaiter().GetResult();}catch(OperationCanceledException){cancelled=true;}
        Check(cancelled,"cancelled");
        SteamData(s,JObject.Parse("{'620':{'success':true,'data':{'steam_appid':621,'is_free':true}}}"),null,null);
        Check(s.Price=="","mismatch steam");
        SteamData(s,JObject.Parse("{'620':{'success':true,'data':{'steam_appid':620,'price_overview':{'currency':'USD','initial':1000,'final':750,'discount_percent':25}}}}"),
            JObject.Parse("{'response':{'query_summary':{'total_reviews':200,'total_positive':150}}}"),JObject.Parse("{'response':{'result':1,'player_count':0}}"));
        Check(s.Currency=="USD"&&s.Price.StartsWith("7")&&s.Discount=="-25%"&&s.Original.StartsWith("10"),"Steam price");
        Check(s.Reviews.StartsWith("75%")&&s.Players=="0","Steam feedback");
        Check(GogAmount("739 USD","USD")==7.39m&&GogAmount("739 EUR","USD")==-1,"currency mismatch");
        GogData(g,JObject.Parse("{'id':1207658924,'slug':'the_witcher'}"),JObject.Parse("{'_links':{'product':{'href':'https://api.gog.com/products/other'}},'_embedded':{'prices':[{'currency':{'code':'USD'},'basePrice':'749 USD','finalPrice':'109 USD'}]}}"),null);
        Check(g.Price==""&&g.Url.EndsWith("the_witcher"),"GOG product mismatch");
        Check(ShopArray(null,"absent").Count()==0,"missing JSON");
        bool depth=false;
        try{ ShopJson("{\"a\":"+new string('[',60)+"0"+new string(']',60)+"}"); } catch(JsonReaderException){depth=true;}
        Check(depth,"depth limit");
        var offer=ShopJson("{'Markets':['GT'],'SkuId':'0010','Actions':['Purchase','Browse'],'Conditions':{'ClientConditions':{'AllowedPlatforms':[{'PlatformName':'Windows.Desktop'}]},'StartDate':'2025-01-01T00:00:00Z','EndDate':'2026-01-01T00:00:00Z'},'OrderManagementData':{'Price':{'ListPrice':120.5,'MSRP':241,'CurrencyCode':'GTQ'}}}");
        var product=JObject.Parse("{'ProductId':'9NKX70BBCDRN','PreferredSkuId':'0010','MarketProperties':[{'Markets':['GT']}],'DisplaySkuAvailabilities':[{'Sku':{'SkuType':'full','SkuId':'0010'},'Availabilities':[]}]}");
        ((JArray)product.SelectToken("DisplaySkuAvailabilities[0].Availabilities")).Add(offer);
        var response=new JObject{{"Products",new JArray(product)}};
        var t=new DateTimeOffset(2025,5,1,0,0,0,TimeSpan.Zero);
        var x=Make(3,"9NKX70BBCDRN");
        XboxData(x,response,t.AddYears(1));Check(x.Price=="","expired offer");
        XboxData(xbox,response,t);Check(xbox.Price=="","package mismatch");
        x.Region="ES";XboxData(x,response,t);Check(x.Price=="","region mismatch");
        x.Region="GT";XboxData(x,response,t);Check(x.Price.Contains("GTQ")&&x.Discount=="-50%"&&x.Ends!="","valid offer");
        var active=ShopJson("{'id':'00112233445566778899aabbccddeeff','title':'Example game','status':'ACTIVE','price':{'totalPrice':{'discountPrice':0}},'categories':[{'path':'games'}],'productSlug':'example-game','promotions':{'promotionalOffers':[{'promotionalOffers':[{'startDate':'2025-01-01T00:00:00Z','endDate':'2026-01-01T00:00:00Z','discountSetting':{'discountType':'PERCENTAGE','discountPercentage':0}}]}]}}");
        var feed=ShopJson("{'data':{'Catalog':{'searchStore':{'elements':[]}}}}");
        ((JArray)feed.SelectToken("data.Catalog.searchStore.elements")).Add(active);
        Check(EpicPromotions(feed,"GT",t).Single().Url.EndsWith("/p/example-game"),"epic active");
        Check(EpicPromotions(feed,"GT",t.AddYears(-1)).Count==0,"epic upcoming");
        Check(EpicPromotions(feed,"GT",t.AddYears(1)).Count==0,"epic expired");
        active.SelectToken("price.totalPrice.discountPrice").Replace(1);
        Check(EpicPromotions(feed,"GT",t).Count==0,"epic not free");
        active.SelectToken("price.totalPrice.discountPrice").Replace(0);
        active["title"]="Mystery Game";
        Check(EpicPromotions(feed,"GT",t).Count==0,"epic mystery");
        active["title"]="Example Game";
        active["productSlug"]="../no";
        Check(EpicPromotions(feed,"GT",t).Count==0,"epic invalid path");
        active["productSlug"]="example-game";
        active.SelectToken("categories[0].path").Replace("addons");
        Check(EpicPromotions(feed,"GT",t).Count==0,"epic not a game");
        Console.WriteLine("Synthetic: {0} OK",n);
    }
    static void Public(){
        var promos=FetchEpicPromosAsync("GT",CancellationToken.None).GetAwaiter().GetResult();
        if(promos!=null)foreach(var i in promos) Console.WriteLine("Promo: {0} {1} {2} {3}",i.Title,i.Url,i.Price,i.Ends);
        foreach(var q in new[]{Make(0,"620"),Make(1,"1207658924"),Make(3,"9NKX70BBCDRN"),Make(3,"Microsoft.624F8B84B80_8wekyb3d8bbwe")}){
            var watch=Stopwatch.StartNew();
            var i=FetchStoreAsync(q,CancellationToken.None).GetAwaiter().GetResult();
            Console.WriteLine("{0} {1} {2} {3} {4} {5} {6} {7} {8} {9} ({10} ms)",i.Store,i.Url,i.Region,i.Price,i.Discount,i.Ends,i.Reviews,i.Release,i.Players,i.Status,watch.ElapsedMilliseconds);
            watch.Restart();var hit=FetchStoreAsync(q,CancellationToken.None).GetAwaiter().GetResult();
            Check(hit!=i&&hit.Checked==i.Checked&&hit.Price==i.Price&&watch.ElapsedMilliseconds<100,"cache");
        }
    }
    public static int Main(string[] args){
        Synthetic();
        if(args.Contains("--public"))Public();
        return 0;
    }
}
