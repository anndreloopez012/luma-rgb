using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Entry=NativeLibrary159.Entry;
using Keys=System.Windows.Forms.Keys;

// In-memory parity checks for the native host. The parser uses a fixed clock,
// and the view receives only synthetic entries. No requests, browser, Shell
// activation, WebView runtime or game launch are needed for these checks.
internal static partial class ClassicStoreData {
    static void CheckPoster181(Action<bool,string> verify){
        const string family="Demo.Family_8wekyb3d8bbwe",image="apps.12345.99999.demo-123";
        const string url="//store-images.s-microsoft.com/image/"+image;
        string data=@"{'BigIds':['9TESTA123456'],'Products':[{'ProductKind':'Game','ProductId':'9TESTA123456',
            'Properties':{'PackageFamilyName':'Demo.Family_8wekyb3d8bbwe'},'MarketProperties':[{'Markets':['GT']}],
            'LocalizedProperties':[{'Images':[{'ImagePurpose':'Poster','Uri':'//store-images.s-microsoft.com/image/apps.12345.99999.demo-123'}]}]}]}".Replace('\'','"');
        string key=NativeStores160.KeyOf("Xbox",family);
        var game=new Entry(key,"Juego","Xbox","luma-store:cover:"+key,"",null){token=family};
        var offer=StoreFor(game,"GT");
        var doc=ShopJson(data);
        XboxData(offer,doc,DateTimeOffset.UtcNow);
        offer.XboxPoster181=PosterFromProduct181(offer,doc);offer.Expires=DateTime.UtcNow.AddMinutes(1);
        verify(offer.XboxPoster181==image&&PosterRequest181(game,offer)=="https:"+url+"?w=600&h=900","imagen exacta de Xbox");
        foreach(string malformed in new[]{data.Replace("Demo.Family","Wrong.Family"),data.Replace("9TESTA123456","9TESTA123457"),
            data.Replace("Poster","Screenshot"),data.Replace("GT","US"),data.Replace("Game","App")})
            verify(PosterFromProduct181(offer,ShopJson(malformed))=="","no usar otra edición, mercado o imagen");
        foreach(string bad in new[]{"http:"+url,url+"?q=1",url+"#test",url+"/../img",url.Replace(".com/",".com.example/"),
            url.Replace(".com/",".com:9443/"),url.Replace(".com/",".com@example.invalid/"),url.Replace(".com/",".com\\")})
            verify(PosterId181(bad)=="","host y recurso de Microsoft");
        game.token="9TESTA123457";
        verify(PosterRequest181(game,offer)=="","cambio de identidad");
        game.token=family;offer.Expires=DateTime.UtcNow.AddSeconds(-1);
        verify(PosterRequest181(game,offer)==""&&PosterType181("image/png")&&PosterType181("image/jpeg; binary")&&
            !PosterType181("image/svg+xml")&&!PosterType181("text/html"),"caducidad y formatos");
        var bitmap=System.Windows.Media.Imaging.BitmapSource.Create(200,300,96,96,System.Windows.Media.PixelFormats.Bgr24,null,new byte[180000],600);
        var png=new System.Windows.Media.Imaging.PngBitmapEncoder();
        png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
        using(var buffer=new System.IO.MemoryStream()){
            png.Save(buffer);
            var jpeg=PosterJpeg181(buffer.ToArray());
            verify(jpeg!=null&&jpeg[0]==255&&jpeg[1]==216&&PosterJpeg181(jpeg)!=null,"decodificar y guardar el retrato");
            verify(PosterJpeg181(new byte[256])==null&&PosterJpeg181(jpeg.Take(60).ToArray())==null,"rechazar datos truncados");
        }
    }
    internal static List<StoreInfo> CheckCatalog(Action<bool,string> verify){
        CheckPoster181(verify);
        var now=DateTimeOffset.FromUnixTimeSeconds(1800000000L);
        var steam=ShopJson(@"{
            'specials':{'items':[{'type':0,'id':5,'name':'Juego de prueba','discounted':true,
            'windows_available':true,'currency':'USD','discount_percent':50,'final_price':100,
            'original_price':200,'discount_expiration':1800000030}]}}".Replace('\'','"'));
        var gog=ShopJson(@"{
            'products':[{'id':'83','slug':'gog_test','title':'Otra prueba','productType':'game',
            'productState':'default','operatingSystems':['windows'],'price':{'discount':'-25%',
            'finalMoney':{'amount':'1.50','currency':'EUR'},
            'baseMoney':{'amount':'2.00','currency':'EUR'}}}]}".Replace('\'','"'));
        var rows=MergeDeals(steam,gog,"GT",now);
        verify(rows.Count==2&&rows.All(r=>r.Region=="GT"),"mezcla de dos tiendas para GT");
        verify(rows[0].Discount=="-50%"&&rows[0].Currency=="USD"&&rows[0].Expires==now.UtcDateTime.AddSeconds(30),"precio y vigencia de Steam");
        verify(rows[1].Discount=="-25%"&&rows[1].Currency=="EUR","moneda original de GOG");
        verify(MergeDeals(steam,null,"GT",now.AddSeconds(30)).Count==0,"caducidad");
        verify(MergeDeals(null,null,"GT",now)==null&&MergeDeals(null,gog,"GT",now).Count==1,"catálogo parcial");
        var data=rows[0].Copy();
        SteamData(data,ShopJson(@"{""5"":{""success"":true,""data"":{""steam_appid"":5,""release_date"":{""date"":""12 May 2020""}}}}"),
            ShopJson(@"{""response"":{""query_summary"":{""total_reviews"":10,""total_positive"":8}}}"),
            ShopJson(@"{""response"":{""result"":1,""player_count"":150}}"));
        verify(data.Release=="12 May 2020"&&data.Reviews.StartsWith("80%")&&data.Players=="150","reseñas y actividad");
        var epic=ShopJson(@"{
           'data':{'Catalog':{'searchStore':{'elements':[{
             'id':'00112233445566778899aabbccddeeff','title':'Regalo','status':'ACTIVE',
             'price':{'totalPrice':{'discountPrice':0}},'categories':[{'path':'games'}],
             'productSlug':'regalo','promotions':{'promotionalOffers':[{'promotionalOffers':[{
             'startDate':'2027-01-01T00:00:00Z','endDate':'2027-02-01T00:00:00Z',
             'discountSetting':{'discountType':'PERCENTAGE','discountPercentage':0}}]}]}}]}}}}".Replace('\'','"'));
        verify(EpicPromotions(epic,"GT",now).Single().Url.EndsWith("/p/regalo"),"regalo activo");
        verify(EpicPromotions(epic,"GT",now.AddMonths(-1)).Count==0&&
            EpicPromotions(epic,"GT",now.AddMonths(1)).Count==0,"regalos futuros y vencidos");
        var xbox=ShopJson(@"{
           'Products':[{'ProductId':'9TESTA123456','PreferredSkuId':'0010','MarketProperties':[{'Markets':['GT']}],
           'DisplaySkuAvailabilities':[{'Sku':{'SkuType':'full','SkuId':'0010'},'Availabilities':[{
            'Markets':['GT'],'SkuId':'0010','Actions':['Purchase','Browse'],
            'Conditions':{'ClientConditions':{'AllowedPlatforms':[{'PlatformName':'Windows.Desktop'}]},
             'StartDate':'2027-01-01T00:00:00Z','EndDate':'2027-02-01T00:00:00Z'},
            'OrderManagementData':{'Price':{'ListPrice':120.50,'MSRP':241,'CurrencyCode':'GTQ'}}
           }]}]}]}".Replace('\'','"'));
        var product=new StoreInfo{Key="9TESTA123456",Region="ES"};
        XboxData(product,xbox,now);
        verify(product.Price=="","Xbox en otro mercado");
        product.Region="GT";XboxData(product,xbox,now);
        verify(product.Currency=="GTQ"&&product.Discount=="-50%"&&product.Ends!="","Xbox en Guatemala");
        verify(Sites.Length>=11&&Sites.All(s=>BrowseAllowed(s.Url,null)),"destinos del catálogo");
        foreach(string url in new[]{"file:///local","http://www.gog.com","https://example.invalid",
            "https://www.gog.com/login","https://www.gog.com:8443","https://x@www.gog.com","https://www.gog.com/checkout"})
            verify(!BrowseAllowed(url,null),"rechazar destinos no permitidos");
        return rows;
    }
}

internal sealed partial class ClassicStore {
    internal static bool Check(){
        Action<bool,string> verify=(ok,why)=>{if(!ok)throw new InvalidOperationException("Tienda WPF · "+why);};
        var deals=ClassicStoreData.CheckCatalog(verify);
        var surface=new Grid{Width=1920,Height=1080};
        var game=new Entry("steam_5","Juego de prueba","Steam","","",
            ()=>{throw new InvalidOperationException("Vista de prueba · no iniciar juegos");}){token="5"};
        var pending=Enumerable.Range(1,13).Select(i=>new Entry("gog_"+i,"Juego "+i,"GOG","","",null){token=i.ToString()});
        var library=pending.Concat(new[]{game}).ToArray();
        int calls=0,exits=0;
        var store=new ClassicStore(surface,(entry,action)=>calls++,()=>exits++,true);
        Action layout=()=>{
            surface.Measure(new Size(1920,1080));surface.Arrange(new Rect(0,0,1920,1080));surface.UpdateLayout();
            verify(store.list.ActualHeight>=store.drawn.Count*109,"espacio de la lista");
        };
        store.Open(game,library);layout();
        verify(store.Active&&store.current.Key=="5"&&store.current.Region=="GT","selección inicial");
        store.Input(Keys.Enter);
        verify(store.tab==1&&store.offers==null,"ofertas sin red");
        // The view checks against wall time even with test data.
        foreach(var d in deals)d.Expires=DateTime.UtcNow.AddMinutes(2);
        store.offers=deals;store.ShowOffers(0);
        store.Input(Keys.X);store.Input(Keys.X);layout();
        verify(store.filter==2&&store.options[0].title==deals[1].Title,"filtrar GOG");
        store.Input(Keys.Enter);layout();
        verify(store.selectedDeal==deals[1],"ficha de oferta");
        store.Input(Keys.Escape);
        verify(store.Active&&store.filter==2&&store.selectedDeal==null,"regreso con filtro");
        store.Input(Keys.PageDown);
        verify(store.tab==2&&store.offers==null,"regalos sin red");
        store.Input(Keys.PageDown);store.Input(Keys.X);store.Input(Keys.X);layout();
        verify(store.options.Count>=3&&store.options.Any(o=>o.title=="Humble Bundle"),"catálogo de bundles");
        store.Input(Keys.X);
        verify(store.filter==3&&store.options.Any(o=>o.title=="Steam"),"catálogo gratuito");
        store.Input(Keys.PageDown);store.Input(Keys.End);layout();
        verify(store.options.Count==13&&store.first==10&&store.cursor==12,"página parcial de instalaciones");
        store.Input(Keys.Enter);store.Input(Keys.Escape);
        verify(!store.Active&&calls==0&&exits==1&&surface.Visibility==Visibility.Collapsed,"salida sin iniciar clientes");
        string family="Demo.Family_8wekyb3d8bbwe",key=NativeStores160.KeyOf("Xbox",family);
        store.Open(new Entry(key,"Juego","Xbox","luma-store:cover:"+key,"",null){token=family},library);
        verify(!store.options.Any(o=>o.title.Contains("portada")),"no solicitar arte al entrar");
        store.posterAvailable181=true;store.Overview();store.Input(Keys.End);layout();
        verify(store.options[store.cursor].title=="Guardar portada de Xbox","acción aparte con el mando");
        store.Input(Keys.Enter);
        verify(!store.posterBusy181&&!store.posterSaved181&&calls==0,"la prueba jamás usa la red");
        store.posterSaved181=true;store.Overview();store.Input(Keys.End);layout();
        verify(store.options[store.cursor].invoke==null,"la segunda pulsación no inicia una instalación");
        store.Close();
        return true;
    }
}
