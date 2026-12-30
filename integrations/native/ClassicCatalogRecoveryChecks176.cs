using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Keys=System.Windows.Forms.Keys;

internal static partial class NativeStores160 {
    internal static void ListChecks176(Action<bool,string> check){
        ExtraChecks178(check);
        PackageChecks180(check);
        SteamReviewChecks188(check);
        var sample=Json().Serialize(new{response=new{game_count=4,games=new[]{
            new{appid=17,name="Ignore",url="file:///test"},new{appid=20,name="Another",url=""},
            new{appid=17,name="Duplicate",url=""},new{appid=228980,name="Utility",url=""}}}});
        var ids=Ids176(0,sample).Distinct().ToArray();
        check(ids.SequenceEqual(new[]{"17","20","228980"}),"numeric ids only");
        var games=WindowsGames176(ids,new Dictionary<uint,string>{{17,"Aventura"},{228980,"Utility"}});
        check(games.Length==1&&games[0].name=="Aventura"&&games[0].Key=="steam_17"&&Target(games[0])=="steam://install/17","title only from game metadata");
        check(Ids176(1," 17 \r\n  \n20").SequenceEqual(new[]{"17","20"}),"one app per row");
        const string sku="9ABCDEF12345",family="Microsoft.Demo_abcdefghijkl3";
        check(Ids176(2,"9abcdef12345").Single()==sku,"product id");
        Func<int,string,bool> refused=(i,s)=>{
            try{Ids176(i,s);return false;}
            catch(InvalidDataException){return true;}catch(InvalidOperationException){return true;}catch(ArgumentException){return true;}
        };
        foreach(string invalid in new[]{sample.Replace("\"game_count\":4","\"game_count\":2"),sample.Replace("\"appid\":17","\"appid\":\"17\""),
            sample.Replace("\"appid\":17","\"appid\":17.5"),"{","{}","null","[]",sample.Replace("\"response\":","\"other\":42,\"response\":")})
            check(refused(0,invalid),"reject incomplete list");
        foreach(string invalid in new[]{"0","017","-1","1e3","http://localhost/","17\n..\\test","steam://install/17","4294967296",new string('1',100)})
            check(refused(1,invalid),"reject non-ID");
        check(refused(2,"file://store")&&refused(2,family+"!Game")&&refused(2,"123?45678910")&&
            refused(2,String.Join("\n",Enumerable.Repeat(sku,1025))),"strict product codes");
        check(Ids176(1,"https://store.steampowered.com/app/17/Demo_2/\nhttps://steamcommunity.com/app/20").SequenceEqual(new[]{"17","20"}),"Steam links");
        check(Ids176(2,"https://apps.microsoft.com/detail/9abcdef12345\nhttps://www.xbox.com/es-GT/games/store/demo/"+sku+"/\n"+family)
            .SequenceEqual(new[]{sku,sku,family}),"Xbox product links and package family");
        foreach(var bad in new[]{"https://store.steampowered.com.evil/app/17/","https://store.steampowered.com@evil/app/17/",
            "https://store.steampowered.com/app/17/..?a=1","https://store.steampowered.com/app/17/?l=spanish",
            "https://steamcommunity.com/app/17#section","https://steamcommunity.com/app/17/..","https://steamcommunity.com/app/%31",
            "https://store.steampowered.com/sub/17/","https://s.team/a/17","http://steamcommunity.com/app/17/","https://steamcommunity.com/app/17/launch"})
            check(refused(1,bad),"reject untrusted Steam URL");
        foreach(var bad in new[]{"https://www.xbox.com/games/store/../"+sku,"https://apps.microsoft.com/detail/"+sku+"?a=1",
            "https://apps.microsoft.com:443/detail/"+sku,"https://apps.microsoft.com/detail/"+sku+"#test","https://aka.ms/"+sku,
            "https://example.test/detail/"+sku,"https://www.xbox.com/games/store/hello/%2e/"+sku})
            check(refused(2,bad),"reject untrusted Xbox URL");
        foreach(string input in new[]{family,"https://apps.microsoft.com/detail/"+sku}){
            bool blocked=false;try{Ids176(2,input,true);}catch(InvalidDataException){blocked=true;}
            check(blocked,"only canonical IDs in protected storage");
        }
        try{Ids176(1,"17\n\nhttps://example.org/");check(false,"invalid row accepted");}
        catch(InvalidLine179 bad){check(bad.number==3,"report source line only");}
        var product=Json().Serialize(new{data=new{StoreId=sku,title="Demo",productKind="GAME",isDownloadable=true,
            availablePlatforms=new[]{"PC"},alternateIds=new[]{new{idType="PACKAGEFAMILYNAME",id=family}}}});
        foreach(string invalid in new[]{product.Replace("GAME","DLC"),product.Replace("PC","TV"),
            product.Replace("true","false"),product.Replace(sku,"9ABCDEF54321"),product.Replace(family,"../files")})
            check(XboxClaims176(new Dictionary<string,string>{{sku,invalid}}).Count==0,"reject non-Windows release");
        var candidates=XboxClaims176(new Dictionary<string,string>{{sku,product}});
        var aliases=new Dictionary<string,string>();
        var existing=new Dictionary<string,Title>();
        var installed=new HashSet<string>();
        check(XboxCards176(candidates,aliases,existing,installed).Length==0,"missing reverse map");
        aliases.Add(family,Json().Serialize(new{data=sku}));
        check(XboxCards176(candidates,aliases,existing,installed).Single().Key==KeyOf("Xbox",sku),"verified PC package");
        var review=new Review176{option=2,read=2,previous=new string[0]};
        ResolveXbox179(review,new[]{family,sku},aliases,candidates,aliases,existing,installed);
        check(review.additions.Single().token==sku&&review.duplicates==1&&review.Unverified==0,"family and product collapse");
        var stale=new Dictionary<string,string>{{"Another.Family_abcdefghijkl3",Json().Serialize(new{data=sku})}};
        review=new Review176{option=2,read=1,previous=new string[0]};
        ResolveXbox179(review,stale.Keys.ToArray(),stale,candidates,aliases,existing,installed);
        check(review.additions.Length==0&&review.Unverified==1,"reject stale family alias");
        review=new Review176{option=2,read=2,previous=new string[0]};
        ResolveXbox179(review,new[]{family,sku},new Dictionary<string,string>(),candidates,new Dictionary<string,string>(),existing,installed);
        check(review.additions.Length==0&&review.Unverified==2&&review.available==0&&review.duplicates==0,"no mapping, no card");
        review=new Review176{option=2,read=1,previous=new string[0]};
        ResolveXbox179(review,new[]{family},aliases,new Dictionary<string,XboxCandidate172>(),aliases,existing,installed);
        check(review.additions.Length==0&&review.Unverified==1,"no product summary, no card");
        review=new Review176{option=2,read=1,previous=new[]{sku}};
        ResolveXbox179(review,new[]{family},aliases,candidates,aliases,existing,installed);
        check(review.additions.Length==0&&review.duplicates==1,"family already supplied by product");
        existing.Add(KeyOf("Xbox",family),new Title("Xbox",family,"Game"));
        review=new Review176{option=2,read=1,previous=new string[0]};
        ResolveXbox179(review,new[]{sku},aliases,candidates,aliases,existing,installed);
        check(review.additions.Length==0&&review.available==1&&review.Unverified==0,"existing migrated family");
        review=new Review176{option=2,read=2,previous=new string[0]};
        ResolveXbox179(review,new[]{sku,family},aliases,candidates,aliases,existing,installed);
        check(review.additions.Length==0&&review.available==1&&review.duplicates==1&&review.Unverified==0,"single existing release");
        check(XboxCards176(candidates,aliases,existing,installed).Length==0,"existing package");
        existing.Clear();installed.Add(KeyOf("Xbox",family));
        check(XboxCards176(candidates,aliases,existing,installed).Length==0,"installed package");
    }
}

internal sealed partial class ClassicInstall {
    static void CatalogFlowChecks176(Action<bool,string> check){
        int exits=0;
        var grid=new Grid();
        using(var panel=new ClassicInstall(grid,()=>exits++,()=>{throw new InvalidOperationException();},s=>{},true)){
            Action layout=()=>{
                grid.Measure(new Size(1920,1080));grid.Arrange(new Rect(0,0,1920,1080));grid.UpdateLayout();
                check(panel.summary.Children.OfType<TextBlock>().All(t=>t.IsMeasureValid&&t.ActualHeight>0)&&
                    panel.summary.Children.OfType<TextBlock>().Sum(t=>t.ActualHeight+t.Margin.Top+t.Margin.Bottom)<panel.summary.Height,"list summary height");
                check(panel.list.Children.Count<=5&&panel.list.Children.Count>0,"visible command count");
            };
            panel.Downloads();panel.Input(Keys.Down);panel.Input(Keys.Enter);
            check(panel.page=="catalog"&&panel.rows.Count==10,"recover from downloads");layout();
            panel.Input(Keys.Down);panel.Input(Keys.Down);panel.Input(Keys.Enter);layout();
            check(panel.page=="catalog-xbox"&&panel.cursor==0&&panel.rows.Count==3,"Xbox source choice");
            panel.Input(Keys.Enter);
            check(panel.page=="catalog-wait"&&panel.listChoice==2&&panel.xboxPicker188,"Xbox scan on demand");
            var one=new NativeStores160.Title("Xbox","9ABCDEF12345","Aurora");
            var xbox=new NativeStores160.SteamPicker180(new[]{one},"Xbox");
            var selection=new NativeStores160.Review176{option=2,previous=new string[0],picker180=xbox,additions=new NativeStores160.Title[0]};
            panel.listReview=selection;panel.Show("catalog-review",0);layout();
            check(xbox.picks.Count==0&&!xbox.Stage(selection)&&panel.rows[1].detail.Contains("Xbox"),"empty Xbox selection");
            panel.Input(Keys.Down);panel.Input(Keys.Enter);panel.Input(Keys.Up);panel.Input(Keys.Enter);layout();
            check(xbox.Ready(selection)&&selection.proposed.SequenceEqual(new[]{one.token})&&panel.rows[0].name=="Cancelar","explicit Xbox review");
            selection.option=1;check(!xbox.Ready(selection),"reject foreign provider after review");selection.option=2;
            panel.Input(Keys.Escape);layout();
            check(panel.page=="catalog-xbox"&&panel.cursor==0&&panel.listReview==null,"cancel Xbox marks");
            panel.Input(Keys.Down);panel.Input(Keys.Enter);check(!panel.xboxPicker188&&panel.page=="catalog-wait","file remains accessible");
            panel.Input(Keys.Escape);layout();
            check(panel.page=="catalog-xbox"&&panel.cursor==1,"return to selected Xbox source");
            panel.Input(Keys.Escape);check(panel.page=="catalog"&&panel.cursor==2&&panel.receipts.Count==0,"return without downloading");
            panel.Input(Keys.Up);panel.Input(Keys.Up);
            PortableChecks185(panel,layout,check);
            PreviousChecks184(panel,layout,check);
            ReconcileFlow183(panel,layout,check);
            panel.Input(Keys.PageDown);layout();panel.Input(Keys.Enter);layout();
            check(panel.page=="catalog-epic"&&panel.rows.Count==1,"optional Epic catalog");
            panel.epic178=new[]{new NativeStores160.Extra178{title=new NativeStores160.Title("Epic","LocalAddon","Demo"),
                kind="Complemento",parent="Juego base de ejemplo",developer="Estudio"}};
            panel.Paint(false);panel.Input(Keys.Enter);layout();
            check(panel.page=="catalog-epic-detail"&&panel.rows.Count==1&&panel.receipts.Count==0&&
                panel.summary.Children.OfType<TextBlock>().Any(t=>t.Text.Contains("Juego base de ejemplo")),"read-only addon");
            panel.Input(Keys.Escape);panel.Input(Keys.Escape);
            check(panel.page=="catalog"&&panel.cursor==5&&panel.receipts.Count==0,"Epic keeps previous selections");
            panel.Input(Keys.Down);panel.Input(Keys.Enter);
            check(panel.page=="catalog-wait"&&panel.listChoice==6,"Steam package list opens only on demand");
            var options=Enumerable.Range(81,10).Select(n=>new NativeStores160.Title("Steam",n.ToString(),"Muestra "+n)).ToArray();
            var picker=new NativeStores160.SteamPicker180(options);
            panel.listReview=new NativeStores160.Review176{option=1,previous=new[]{"41"},picker180=picker,additions=new NativeStores160.Title[0]};
            panel.Show("catalog-review",0);layout();
            check(panel.rows.Count==13&&picker.picks.Count==0,"nothing in the machine cache is selected automatically");
            panel.Input(Keys.Down);panel.Input(Keys.Enter);panel.Input(Keys.PageDown);panel.Input(Keys.Enter);layout();
            check(picker.picks.Count==2&&!picker.staged&&panel.cursor==6&&panel.first==5&&
                  panel.rows[5].name=="Revisar selección","mark across pages without saving; review from every page");
            panel.Input(Keys.Enter);panel.Input(Keys.PageUp);panel.Input(Keys.Up);panel.Input(Keys.Enter);layout();
            check(picker.staged&&panel.cursor==0&&panel.rows.Count==4&&panel.listReview.proposed.SequenceEqual(new[]{"41","81"}),
                "review only marked new games; default is cancel");
            panel.Input(Keys.Down);panel.Input(Keys.Enter);panel.Input(Keys.Down);layout();
            check(panel.page=="catalog-items"&&panel.rows.Count==2,"inspect chosen names");
            panel.Input(Keys.Escape);panel.Input(Keys.Down);panel.Input(Keys.Enter);layout();
            check(!picker.staged&&picker.picks.Count==1&&panel.cursor==6,"editing preserves marks and cursor");
            panel.Input(Keys.Escape);
            check(panel.page=="catalog"&&panel.cursor==6&&panel.listReview==null&&panel.receipts.Count==0,
                "cancel discards all marks without a request");
            panel.Input(Keys.Up);panel.Input(Keys.PageUp);
            panel.Input(Keys.Down);panel.Input(Keys.Enter);
            check(panel.page=="catalog-wait","reading only on action");
            int token=panel.version;panel.Input(Keys.Escape);
            check(panel.page=="catalog"&&panel.cursor==1&&panel.version>token,"cancel ignores late results");
            var titles=Enumerable.Range(1,8).Select(n=>new NativeStores160.Title("Steam",n.ToString(),"Demo "+n)).ToArray();
            panel.listReview=new NativeStores160.Review176{option=1,read=9,duplicates=1,additions=titles};
            panel.Show("catalog-review",0);layout();
            check(panel.cursor==0&&panel.rows.Count==3,"cancel by default");
            panel.Input(Keys.Down);panel.Input(Keys.Enter);panel.Input(Keys.PageDown);layout();
            check(panel.page=="catalog-items"&&panel.cursor==5&&panel.first==5,"controller pagination");
            check(panel.controls.Text.Contains("Página")&&!panel.controls.Text.Contains("Unidad")&&
                panel.summary.Children.OfType<TextBlock>().Any(t=>t.Text.Contains("Demo 5")),"controller hints and highlighted title");
            panel.Input(Keys.Escape);
            check(panel.page=="catalog-review"&&panel.cursor==1,"review preserved");
            panel.Input(Keys.Escape);panel.Input(Keys.Down);panel.Input(Keys.Down);panel.Input(Keys.Enter);
            panel.listReview=new NativeStores160.Review176{option=3,previous=new[]{"17"}};
            panel.Show("catalog-review",0);layout();
            check(panel.rows.Count==2&&panel.cursor==0,"removal needs explicit second action");
            panel.Input(Keys.Enter);panel.Input(Keys.Escape);
            check(panel.page=="desk"&&panel.listReview==null&&panel.receipts.Count==0,"review leaves games untouched");
            panel.Input(Keys.Escape);check(exits==1&&!panel.Active,"list flow returns once");
        }
    }
}
