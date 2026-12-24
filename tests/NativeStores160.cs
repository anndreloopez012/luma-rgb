using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Script.Serialization;
using Game160=NativeLibrary159.Entry;
using Stores160=NativeStores160;
using Offer160=NativeStores160.Title;
using Before160=ConsoleLibrary80.Entry;

internal static class NativeStoresChecks160 {
    // Contract tests exercise pure parsers only. No client, account, network,
    // registered URI, installation, SQLite database or user profile is opened.
    internal static void Run(Action<bool,string> check){
        var writer=new JavaScriptSerializer();
        Func<object,Dictionary<string,object>> document=obj=>writer.Deserialize<Dictionary<string,object>>(writer.Serialize(obj));
        check(Stores160.KeyOf("Steam","12")=="steam_12"&&Stores160.KeyOf("Steam","0012")==""&&Stores160.KeyOf("Steam","12 -launch")==""&&
              Stores160.KeyOf("Steam","4294967296")=="","Steam acepta el ID numérico de 32 bits sin parámetros");
        check(Stores160.KeyOf("GOG","123")=="gog_123"&&Stores160.KeyOf("GOG","2?cmd")==""&&Stores160.KeyOf("GOG","-1")=="",
            "GOG rechaza opciones ajenas al producto");
        check(Stores160.KeyOf("Epic","App-123_X").Length>8&&Stores160.KeyOf("Epic","app/bad")==""&&Stores160.KeyOf("Epic","app\npath")=="","Epic no acepta comandos");
        check(Stores160.KeyOf("Xbox","9ABCDEF12345").Length>8&&Stores160.KeyOf("Xbox","../../evil")==""&&
            Stores160.KeyOf("Xbox","Microsoft.Demo_abcdefghijkl3").Length>8,"Solo familias o productos Xbox");
        check(Stores160.KeyOf("Steam","431960")==""&&Stores160.KeyOf("Steam","1628350")==""&&Stores160.KeyOf("Steam","228980")=="","Omitir herramientas");
        var installed=new[]{
            new Game160("steam_11","Real","Steam","","",()=>""){token="11"},
            new Game160("xbox_package","Sistema","Xbox","","",()=>""){token="Microsoft.Demo_abcdefghijkl3!Game"}
        };
        var rows=new[]{
            new Before160{source="Steam",storeId="11",name="Instalado"},
            new Before160{source="Xbox",storeId="Microsoft.Demo_abcdefghijkl3",name="Instalado 2"},
            new Before160{source="Steam",storeId="12",name="Tit\u0000ulo",cover=@"\\example\cover.png"},
            new Before160{source="Steam",storeId="12",name="Duplicado"},
            new Before160{source="Steam",storeId="14",name="Anterior",installed=true},
            new Before160{source="Epic",storeId="Artifact",name="Rumbo"},
            new Before160{source="GOG",storeId="19",name="Rumbo"},
            new Before160{source="Epic",storeId="Artifact2",name="Incompleto",downloading=true},
            new Before160{source="Other",storeId="21",name="Externo"}
        };
        var imported=Stores160.ImportRows(rows,installed);
        check(imported.Length==3&&imported[0].name=="Tit ulo"&&imported[0].Key=="steam_12","Importar solo fichas distintas y ajenas al disco");
        check(imported.Count(t=>t.name=="Rumbo")==2,"No combinar ediciones por nombre");
        var json=writer.Serialize(imported);
        check(!json.Contains("example")&&!json.Contains("cover")&&writer.Deserialize<Offer160[]>(json)[0].Key=="steam_12","Persistencia sin rutas ni URLs heredadas");
        var card=Stores160.Card(imported[0],"","");
        check(card.start==null&&Stores160.CanInstall(card)&&!Stores160.CanInstall(installed[0]),"Separar solicitud de instalación de juego");
        card.token="77";
        check(!Stores160.CanInstall(card),"Detectar identificador de solicitud alterado");
        check(Stores160.Target(imported[0])=="steam://install/12"&&Stores160.Target(imported[2])=="goggalaxy://openGameView/19","Destinos por identificador");
        check(Stores160.Target(imported[1])=="","No solicitar la instalación sin metadatos de Epic");
        Func<string,string,object,string,object> app=(key,title,parent,tag)=>new {item=new{id=key,title=title,@namespace="space",itemType="DURABLE",status="ACTIVE",
            mainGameItem=parent,categories=new[]{new{path="games"},new{path=tag}},releaseInfo=new[]{new{platform=new[]{"Windows"},appId="Artifact"}}}};
        var docs=new Dictionary<string,object>{{"cat",app("cat","Rumbo",null,"applications")},{"extra",app("extra","Extra",null,"digitalextras")},
            {"bad",app("different","Otro",null,"games")},{"dlc",app("dlc","DLC",new{id="cat"},"addons")}};
        var verified=Stores160.EpicIndex(writer.Serialize(new{items=docs}));
        check(verified.Count==1&&Stores160.Target(verified.Values.Single())=="com.epicgames.launcher://apps/space%3Acat%3AArtifact?action=installer",
            "Diálogo oficial de Epic con los tres identificadores y sin lanzar");
        docs["duplicate"]=app("duplicate","Alternativa",null,"applications");
        check(Stores160.EpicIndex(writer.Serialize(new{items=docs})).Count==0,"Descartar destinos de Epic ambiguos");
        check(Stores160.GalaxyRow("gog_987","{\"title\":\"Luz\"}").name=="Luz"&&
            Stores160.GalaxyRow("untrusted_file","{\"title\":\"Luz\"}")==null,"Filtrar licencias de Galaxy por origen");
        var acf="\"AppState\"\r\n{\r\n\"appid\" \"12\"\r\n\"StateFlags\" \"512\"\r\n\"BytesDownloaded\" \"10\"\r\n\"BytesToDownload\" \"50\"\r\n}";
        check(Stores160.SteamProgress(acf,"12").Contains("20 %")&&Stores160.SteamProgress(acf,"13")=="","Progreso de la descarga correcta");
        check(Stores160.SteamProgress(acf.Replace("\"50\"","\"1\""),"12").IndexOf("%",StringComparison.Ordinal)<0,"No inventar porcentajes fuera de límites");
        const string code="9ABCDEF12345",family="Microsoft.Demo_abcdefghijkl3";
        var offer=new{ProductKind="Game",ProductId=code,Properties=new{PackageFamilyName=family},MarketProperties=new[]{new{Markets=new[]{"GT"}}}};
        var response=document(new{BigIds=new[]{code},Products=new[]{offer}});
        var product=Stores160.Identify(response,family,"GT");
        check(product!=null&&product.id==code&&Stores160.Identify(response,code,"GT")!=null&&Stores160.Identify(response,family,"US")==null,"Coincidencia estricta de oferta y mercado");
        check(Stores160.Identify(document(new{BigIds=new[]{code},Products=new[]{offer,offer}}),family,"GT")==null,"Rechazar ofertas duplicadas");
        var byCode=document(new{Products=new[]{offer}});
        var resolved=Stores160.Identify(byCode,code,"GT");
        check(resolved!=null&&resolved.family==family&&resolved.id==code&&Stores160.Identify(byCode,family,"GT")==null,
            "Producto por código sin BigIds, lista obligatoria para la familia");
        check(Stores160.Identify(byCode,"9ABCDEF12346","GT")==null&&Stores160.Identify(byCode,code,"US")==null&&
            Stores160.Identify(response,"Microsoft.Other_abcdefghijkl3","GT")==null,"Exigir identidad y mercado de la consulta");
        var wrongList=document(new{BigIds=new[]{"9ABCDEF12346"},Products=new[]{offer}});
        check(Stores160.Identify(wrongList,code,"GT")==null&&Stores160.Identify(wrongList,family,"GT")==null&&
            Stores160.Identify(document(new{BigIds=new[]{code,code},Products=new[]{offer}}),family,"GT")==null,
            "No admitir listas de productos contradictorias o ambiguas");
        check(Stores160.Identify(document(new{Products=new[]{offer,offer}}),code,"GT")==null&&
            Stores160.Identify(document(new{BigIds=new[]{code},HasMorePages=true,Products=new[]{offer}}),family,"GT")==null,
            "Rechazar varias coincidencias y resultados paginados");
        check(Stores160.Identify(document(new{Products=new[]{new{ProductKind="Game",ProductId=code,MarketProperties=offer.MarketProperties}}}),code,"GT")==null&&
            Stores160.Identify(document(new{Products=new[]{new{ProductKind="App",ProductId=code,Properties=offer.Properties,MarketProperties=offer.MarketProperties}}}),code,"GT")==null,
            "No instalar bundles sin familia ni aplicaciones que no sean juegos");
        var map=writer.Deserialize<Dictionary<string,string>>(writer.Serialize(new Dictionary<string,string>{{code,family}}));
        var present=new HashSet<string>{Stores160.KeyOf("Xbox","Microsoft.Other_abcdefghijkl3")};
        Stores160.MatchXboxCodes(present,map);
        check(!present.Contains(Stores160.KeyOf("Xbox",code)),"No confundir familias de juegos distintos");
        present.Add(Stores160.KeyOf("Xbox",Stores160.XboxInstalledFamily(installed[1])));
        Stores160.MatchXboxCodes(present,map);
        check(present.Contains(Stores160.KeyOf("Xbox",code)),"Asociar un código al paquete local confirmado al recargar");
        check(Stores160.XboxFamily(code,product)==family&&Stores160.XboxFamily("9ABCDEF12346",product)==""&&
            Stores160.XboxFamily(code,null)==""&&Stores160.XboxFamily(family,null)==family,"Solo la identidad exacta de la solicitud");
        Func<string,string,Dictionary<string,object>> manifest=(type,pfn)=>document(new{Data=new{PackageIdentifier=code,
            Versions=new[]{new{Installers=new[]{new{InstallerType=type,MSStoreProductIdentifier=code,PackageFamilyName=pfn}}}}}});
        check(Stores160.AllowedManifest(product,manifest("msstore",family))&&!Stores160.AllowedManifest(product,manifest("exe",family))&&
            !Stores160.AllowedManifest(product,manifest("msstore",family+"-other")),"Solo paquetes de tienda que correspondan al producto");
        string feed=writer.Serialize(new{Name="msstore",Identifier="StoreEdgeFD",Type="Microsoft.Rest",Arg="https://storeedgefd.dsx.mp.microsoft.com/v9.0"});
        check(Stores160.Official(feed)&&!Stores160.Official(feed.Replace(".com/",".com.invalid/")),"Origen oficial verificado");
        check(Stores160.ResolveImage("luma-store:cover:..\\other.exe")==""&&Stores160.ResolveImage("luma-store:test")==""&&
            Stores160.ResolveImage("local.jpg")=="local.jpg","Resolver solo claves de imágenes de tiendas registradas");
        byte[] png={137,80,78,71,13,10,26,10,0,0,0,13,73,72,68,82,0,0,2,88,0,0,3,132};
        check(Stores160.EmbeddedPng160(png)&&!Stores160.EmbeddedPng160(png.Take(23).ToArray()),"Detectar portada PNG guardada con extensión JPG");
        png[16]=127;
        check(!Stores160.EmbeddedPng160(png),"Rechazar dimensiones de PNG excesivas antes de decodificar");
        string args=Stores160.Command(code);
        check(args.Contains("--exact --id "+code)&&args.Contains("--disable-interactivity")&&!args.Contains("--accept"),"Sin aceptar licencias automáticamente");
        bool threw=false;try{Stores160.Command(code+" --force");}catch(ArgumentException){threw=true;}
        check(threw,"No permitir argumentos arbitrarios");
    }
}
