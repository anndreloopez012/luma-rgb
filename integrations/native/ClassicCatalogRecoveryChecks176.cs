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
        check(refused(2,"file://store")&&refused(2,family)&&refused(2,"123?45678910")&&
            refused(2,String.Join("\n",Enumerable.Repeat(sku,1025))),"strict product codes");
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
        existing.Add(KeyOf("Xbox",family),new Title("Xbox",family,"Game"));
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
            check(panel.page=="catalog"&&panel.rows.Count==6,"recover from downloads");layout();
            panel.Input(Keys.PageDown);layout();panel.Input(Keys.Enter);layout();
            check(panel.page=="catalog-epic"&&panel.rows.Count==1,"optional Epic catalog");
            panel.epic178=new[]{new NativeStores160.Extra178{title=new NativeStores160.Title("Epic","LocalAddon","Demo"),
                kind="Complemento",parent="Juego base de ejemplo",developer="Estudio"}};
            panel.Paint(false);panel.Input(Keys.Enter);layout();
            check(panel.page=="catalog-epic-detail"&&panel.rows.Count==1&&panel.receipts.Count==0&&
                panel.summary.Children.OfType<TextBlock>().Any(t=>t.Text.Contains("Juego base de ejemplo")),"read-only addon");
            panel.Input(Keys.Escape);panel.Input(Keys.Escape);
            check(panel.page=="catalog"&&panel.cursor==5&&panel.receipts.Count==0,"Epic keeps previous selections");
            panel.Input(Keys.PageUp);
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
