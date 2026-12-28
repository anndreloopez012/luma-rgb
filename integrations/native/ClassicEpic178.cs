using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Map178=System.Collections.Generic.Dictionary<string,object>;
using Library178=NativeLibrary159;

// Cache metadata is not an entitlement. These are informational records only.
// Never add them to the base game index, the install allowlist or the archive.
internal static partial class NativeStores160 {
    internal sealed class Extra178 {
        internal Title title;
        internal string kind,parent,developer,ns,catalog;
        internal Library178.EpicArt159 art;
    }
    static volatile Dictionary<string,Extra178> extras178=new Dictionary<string,Extra178>();
    internal static bool IsEpicExtra178(Library178.Entry game){
        return IsRemote(game)&&game.source=="Epic"&&game.id!=null&&extras178.ContainsKey(game.id);
    }
    static Extra178 ArtworkExtra181(Title row,Library178.EpicArt159 art,Dictionary<string,Extra178> extras){
        Extra178 extra;
        if(art==null||row==null||row.source!="Epic"||row.ns!=""||row.catalog!=""||
            !extras.TryGetValue(row.Key,out extra)||extra.art!=art||extra.title.token!=row.token||
            !Library178.SafeProduct(extra.ns)||!Match(extra.catalog,"[a-fA-F0-9]{32}"))return null;
        return extra;
    }
    internal static Extra178[] EpicShelf178(){
        return extras178.Values.OrderBy(x=>x.parent!="").ThenBy(x=>x.title.name,StringComparer.CurrentCultureIgnoreCase).ToArray();
    }
    static Dictionary<string,Title> ReadEpic178(string root,bool publish){
        string path=Path.Combine(root,@"cache\prod\catalog-cache.json");
        if(!Library178.LocalFile(path,24<<20)){
            if(publish)extras178=new Dictionary<string,Extra178>();
            return new Dictionary<string,Title>();
        }
        var json=new JavaScriptSerializer{RecursionLimit=32,MaxJsonLength=24<<20};
        var items=Field(json.Deserialize<Map178>(File.ReadAllText(path,Encoding.UTF8)),"items") as Map178;
        var games=EpicGames178(items);
        var extras=Extras178(items,games);
        if(publish)extras178=extras;
        return games;
    }
    internal static void ExtraChecks178(Action<bool,string> check){
        string first=new string('a',32),child=new string('b',32),tool=new string('c',32),other=new string('d',32);
        Func<string,string,string,string,string,object> item=(id,app,ns,tags,parent)=>new{item=new{
            id=id,title="Demo "+app,@namespace=ns,entitlementName=id,itemType="DURABLE",status="ACTIVE",
            entitlementType=parent==""?"EXECUTABLE":"ENTITLEMENT",mainGameItem=parent==""?null:new{id=parent},
            dlcItemList=new[]{new{id=child}},categories=tags.Split(',').Select(x=>new{path=x}).ToArray(),
            releaseInfo=new[]{new{appId=app,platform=new[]{"Windows"}}},customAttributes=new{AdditionalCommandLine="ignored"}}};
        var entries=new Map178();
        entries[first]=item(first,"Base","studio","applications,games","");
        entries[tool]=item(tool,"Kit","studio","applications,engines","");
        entries[child]=item(child,"Extra","studio","addons/launchable,applications,addons",first);
        Func<Dictionary<string,Extra178>> scan=()=>{
            var rows=Json().Deserialize<Map178>(Json().Serialize(entries));
            var games=EpicGames178(rows);
            check(games.Count==1&&games.Values.Single().token=="Base","base games remain separate");
            return Extras178(rows,games);
        };
        var found=scan();
        check(found.Values.All(x=>Target(x.title)==""),"no extra installer URI");
        var media=new Library178.EpicArt159("");
        var kit=new Title("Epic","Kit","Demo Kit");
        var selected=found[kit.Key];selected.art=media;
        check(ArtworkExtra181(kit,media,found)==selected&&Target(kit)==""&&kit.ns==""&&kit.catalog=="","art only for imported utility");
        check(ArtworkExtra181(kit,new Library178.EpicArt159(""),found)==null&&
              ArtworkExtra181(new Title("Epic","Extra","Demo Kit"),media,found)==null&&
              ArtworkExtra181(new Title("Epic","Kit","Demo Kit"){ns="other"},media,found)==null,"foreign or stale artwork index");
        check(found.Count==2&&found[KeyOf("Epic","Extra")].parent=="Demo Base"&&found[KeyOf("Epic","Kit")].parent=="","verified Epic extras");
        entries[other]=item(other,"Different","studio","applications,addons,addons/launchable",first);
        check(scan().Count==2,"unconfirmed parent relationship");
        entries[other]=item(other,"kit","studio","applications,software","");
        check(scan().Count==1,"ambiguous Windows app");
        entries[other]=item(other,"Different","studio","applications,software,digitalextras","");
        entries[child]=item(child,"Extra","studio","applications,addons",first);
        check(scan().Count==1,"ordinary DLC and digital extras");
        entries[child]=item(child,"Extra","other","addons/launchable,applications,addons",first);
        entries[tool]=item(tool,"Kit","studio","engines,engines/ue5","");
        check(scan().Count==0,"foreign namespace and standalone engine");
    }
    static bool Bounded178(Map178 map,string key,int limit){
        var rows=Field(map,key) as IList;
        return rows!=null&&rows.Count>0&&rows.Count<=limit&&rows.Cast<object>().All(x=>x is Map178);
    }
    internal static Dictionary<string,Extra178> Extras178(Map178 items,Dictionary<string,Title> games){
        var result=new Dictionary<string,Extra178>();
        if(items==null||items.Count>Limit)return result;
        var identities=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var ambiguous=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var bases=games.Values.ToDictionary(t=>t.catalog,StringComparer.Ordinal);
        foreach(var entry in items){
            var item=Field(entry.Value as Map178,"item") as Map178;
            if(!Bounded178(item,"releaseInfo",128))continue;
            var ids=Rows(item,"releaseInfo").Where(r=>Contains(r,"platform","Windows")||Contains(r,"platform","Win32"))
                .Select(r=>Value(r,"appId")).Distinct(StringComparer.Ordinal).ToArray();
            foreach(var app in ids)if(!identities.Add(app))ambiguous.Add(app);
            if(ids.Length!=1||!Library178.SafeProduct(ids[0])||!Bounded178(item,"categories",16))continue;
            string id=Value(item,"id"),ns=Value(item,"namespace"),name=Value(item,"title");
            if(entry.Key!=id||!Match(id,"[a-fA-F0-9]{32}")||!Library178.SafeProduct(ns)||Value(item,"entitlementName")!=id||
                Clean(name)==""||name.Length>180||Value(item,"itemType")!="DURABLE"||Value(item,"status")!="ACTIVE")continue;
            var tags=new HashSet<string>(Rows(item,"categories").Select(c=>Value(c,"path")),StringComparer.Ordinal);
            tags.Remove("public");
            string kind="",parent="";
            if(tags.SetEquals(new[]{"applications","software"})||tags.SetEquals(new[]{"applications","engines"})){
                if(Field(item,"mainGameItem")!=null||Value(item,"entitlementType")!="EXECUTABLE")continue;
                kind=tags.Contains("engines")?"Herramienta de creación":"Aplicación";
            }else if(tags.SetEquals(new[]{"applications","addons","addons/launchable"})){
                string key=Value(Field(item,"mainGameItem") as Map178,"id");
                Title game;
                if(key==id||Value(item,"entitlementType")!="ENTITLEMENT"||!bases.TryGetValue(key,out game)||game.ns!=ns)continue;
                var main=Field(Field(items,key) as Map178,"item") as Map178;
                if(!Bounded178(main,"dlcItemList",256)||Rows(main,"dlcItemList").Count(e=>Value(e,"id")==id)!=1)continue;
                kind="Complemento";parent=game.name;
            }else continue;
            // Keep image identity outside Title so Target(title) can never
            // construct an installer URI, even if called by a future view.
            var title=new Title("Epic",ids[0],name);
            if(title.Key==""||games.ContainsKey(title.Key))continue;
            result[title.Key]=new Extra178{title=title,kind=kind,parent=parent,ns=ns,catalog=id,developer=Clean(Value(item,"developer"))};
        }
        foreach(var key in result.Where(x=>ambiguous.Contains(x.Value.title.token)).Select(x=>x.Key).ToArray())result.Remove(key);
        return result;
    }
}

internal sealed partial class ClassicInstall {
    NativeStores160.Extra178[] epic178;
    int epicAt178;
    void OpenEpic178(){
        if(disposed||page!="catalog")return;
        epic178=test?new NativeStores160.Extra178[0]:NativeStores160.EpicShelf178();
        Show("catalog-epic",0);
    }
    void EpicPage178(){
        title.Text="Epic   ·   Utilidades y complementos";title.ToolTip=title.Text;
        if(page=="catalog-epic-detail"){
            var x=epic178[epicAt178];
            title.Text=x.title.name;title.ToolTip=title.Text;
            Summary("EPIC GAMES",x.kind,x.parent==""?"Se muestra por separado de los juegos de tu biblioteca.":"Requiere el juego base.\n\n"+x.parent);
            Row("Volver a las fichas",x.developer==""?x.kind:x.developer,"Volver",Back);
            return;
        }
        Summary("EPIC GAMES",epic178.Length==0?"Sin fichas":epic178.Length==1?"Una ficha":epic178.Length+" fichas",
            "Aplicaciones y complementos identificados en este equipo. Su presencia en el catálogo no confirma una licencia.");
        if(epic178.Length==0)Row("Volver a las listas","No hay elementos compatibles en el catálogo local","Volver",Back);
        for(int i=0;i<epic178.Length;i++){
            int n=i;
            var x=epic178[i];
            Row(x.title.name,x.parent==""?x.kind:x.kind+"   ·   "+x.parent,"Ficha",()=>ShowEpic178(n));
        }
    }
    async void ShowEpic178(int n){
        if(disposed||page!="catalog-epic"||n<0||n>=epic178.Length)return;
        epicAt178=n;Show("catalog-epic-detail",0);
        var x=epic178[n];
        if(test||x.art==null)return;
        try{
            var image=await Task.Run(()=>{
                string name,poster,wall;
                x.art.Find(x.ns,x.catalog,x.title.token,out name,out poster,out wall);
                return ClassicArt.Read(wall,"background")??ClassicArt.Read(poster,"cover");
            });
            if(!disposed&&page=="catalog-epic-detail"&&epicAt178==n&&epic178[n]==x)cover.Source=image;
        }catch(IOException){}catch(ArgumentException){}catch(NotSupportedException){}catch(UnauthorizedAccessException){}
        catch(FormatException){}catch(InvalidOperationException){}catch(System.Runtime.InteropServices.COMException){}
    }
}
