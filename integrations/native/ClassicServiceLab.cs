using System;
using System.Linq;
using System.Net;
using System.Threading;
using Guide=Luz.Community156;

// Opt-in only. Use public product identifiers, never local library or account
// data. Exercise the same adapters as ClassicDetails and ClassicStore, without
// creating windows, a browser, or downloading the guide's image resources.
internal sealed partial class ClassicHost {
    const string LabSteamApp="620"; // Portal 2
    const string LabXboxApp="9NKX70BBCDRN"; // Forza Horizon 5 storefront edition
    const string LabXboxBase="9NNX1VVR3KNQ"; // Base package, not the storefront bundle
    const string LabXboxFamily="Microsoft.624F8B84B80_8wekyb3d8bbwe";
    const string LabGogApp="1207658924"; // The Witcher, purchasable edition
    const string LabMarket="GT";

    static bool ServiceCase(string name,Func<CancellationToken,bool> test){
        using(var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(25))){
            try{
                bool ok=test(timeout.Token);
                Console.WriteLine("{0} {1}",ok?"PASS":"INCOMPLETE",name);
                return ok;
            }catch(WebException ex){
                using(var response=ex.Response as HttpWebResponse){
                    Console.WriteLine("INCOMPLETE {0} {1}",name,response==null?ex.Status.ToString():((int)response.StatusCode).ToString());
                }
            }catch(Exception ex){
                Console.WriteLine("FAIL {0} {1}",name,ex.GetType().Name);
            }
            return false;
        }
    }
    static bool ServiceProduct(string store,string token,CancellationToken ct){
        var game=new NativeLibrary159.Entry("lab."+store,"",store,"","",null){token=token};
        var input=ClassicStoreData.StoreFor(game,LabMarket);
        if(input==null||input.Key!=token||input.Store!=store||input.Region!=LabMarket)return false;
        var data=ClassicStoreData.FetchStoreAsync(input,ct,true).GetAwaiter().GetResult();
        if(data==null||data.Id!=input.Id||data.Store!=store||data.Key!=token||data.Region!=LabMarket)return false;
        Console.WriteLine("  {0} price={1} currency={2} release={3} reviews={4} players={5}",store,
            data.Price!="",data.Currency,data.Release!="",data.Reviews!="",data.Players!="");
        if(data.Checked==""||data.Release==""||data.Price==""||data.Currency==""||data.Reviews=="")return false;
        if(store=="GOG")return data.Url.StartsWith("https://www.gog.com/game/",StringComparison.Ordinal);
        return data.Url==input.Url&&(store!="Steam"||data.Players!="");
    }
    static bool ServiceXboxIdentity(CancellationToken ct){
        var installed=new NativeLibrary159.Entry("lab.xbox.local","","Xbox","","",()=>""){token=LabXboxFamily+"!Game"};
        if(ClassicStoreData.StoreFor(installed,LabMarket).Key!=LabXboxFamily)return false;
        var code=NativeStores160.XboxProduct(LabXboxBase,LabMarket);
        ct.ThrowIfCancellationRequested();
        var pfn=NativeStores160.XboxProduct(LabXboxFamily,LabMarket);
        ct.ThrowIfCancellationRequested();
        bool codeOk=code!=null&&code.id==LabXboxBase&&code.family==LabXboxFamily;
        bool pfnOk=pfn!=null&&pfn.id==LabXboxBase&&pfn.family==LabXboxFamily;
        Console.WriteLine("  product={0} family={1}",codeOk,pfnOk);
        return codeOk&&pfnOk;
    }
    static bool ServiceDeals(CancellationToken ct){
        var offers=ClassicStoreData.FetchDealsAsync(LabMarket,ct).GetAwaiter().GetResult();
        if(offers==null)return false;
        int steam=offers.Count(o=>o.Store=="Steam"),gog=offers.Count(o=>o.Store=="GOG");
        Console.WriteLine("  steam={0} gog={1}",steam,gog);
        return steam>0&&gog>0&&offers.All(o=>o.Region==LabMarket&&o.Currency!=""&&o.Discount!=""&&
            o.Price!=""&&o.Original!=""&&o.Expires>DateTime.UtcNow);
    }
    static bool ServiceGifts(CancellationToken ct){
        var gifts=ClassicStoreData.FetchEpicPromosAsync(LabMarket,ct).GetAwaiter().GetResult();
        if(gifts==null)return false;
        Console.WriteLine("  active={0}",gifts.Count);
        return gifts.All(o=>o.Store=="Epic"&&o.Region==LabMarket&&o.Expires>DateTime.UtcNow&&
            o.Url.StartsWith("https://store.epicgames.com/es-MX/p/",StringComparison.Ordinal));
    }
    static bool ServiceGuides(CancellationToken ct){
        var rows=Guide.List(LabSteamApp,Guide.Fetch(LabSteamApp,"",true,ct));
        Console.WriteLine("  spanish={0}",rows.Count);
        if(rows.Count==0||rows.Select(x=>x.id).Distinct().Count()!=rows.Count)return false;
        var guide=rows[0];
        var html=Guide.Fetch(LabSteamApp,guide.id,true,ct);
        var page=new ClassicReader.SteamGuide(LabSteamApp,guide.id,guide.title,html);
        Console.WriteLine("  characters={0} imageLinks={1}",page.Text.Length,page.Pictures);
        return page.Id==guide.id&&page.App==LabSteamApp&&guide.title!=""&&
            (!String.IsNullOrWhiteSpace(page.Text)||page.Pictures>0);
    }
    internal static int ServiceLab(){
        Console.WriteLine("Luma public services / market {0}",LabMarket);
        bool ok=ServiceCase("Steam",ct=>ServiceProduct("Steam",LabSteamApp,ct));
        ok&=ServiceCase("Xbox",ct=>ServiceProduct("Xbox",LabXboxApp,ct));
        ok&=ServiceCase("Xbox public package identity",ServiceXboxIdentity);
        ok&=ServiceCase("GOG",ct=>ServiceProduct("GOG",LabGogApp,ct));
        ok&=ServiceCase("Steam + GOG deals",ServiceDeals);
        ok&=ServiceCase("Epic promotions",ServiceGifts);
        ok&=ServiceCase("Steam Community",ServiceGuides);
        return ok?0:1;
    }
}
