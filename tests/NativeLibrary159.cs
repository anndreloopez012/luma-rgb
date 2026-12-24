using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using Catalog159=NativeLibrary159;
using Card159=NativeLibrary159.Entry;

internal static class NativeLibraryChecks159 {
    // Synthetic envelopes only. Never read a personal catalog, start a process,
    // connect to a store or write the user's local selections in these checks.
    internal static void Run(Action<bool,string> check){
        string root=Path.Combine(Path.GetTempPath(),"Catalog159-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try{
            string apps=Directory.CreateDirectory(Path.Combine(root,"steamapps")).FullName;
            string dir=Directory.CreateDirectory(Path.Combine(apps,@"common\Luna")).FullName;
            string exe=Path.Combine(dir,"Orbit.exe");
            // Only the PE header required by the parser. No executable body.
            byte[] header=new byte[128];header[0]=77;header[1]=90;header[60]=64;
            header[64]=80;header[65]=69;header[86]=2;
            File.WriteAllBytes(exe,header);
            check(Catalog159.LocalAllowed(exe),"Juego local de ruta absoluta e imagen ejecutable");
            check(!Catalog159.LocalAllowed(exe+" --silent")&&!Catalog159.LocalAllowed("Orbit.exe")&&
                !Catalog159.LocalAllowed(@"\\host\share\Orbit.exe")&&!Catalog159.LocalAllowed(exe+":data.exe"),"Solo .exe locales, sin comandos, red o flujos alternativos");
            check(!Catalog159.LocalFile(Path.Combine(dir,@"..\Luna\Orbit.exe"),10000),"Rechazar segmentos ascendentes");
            string bad=Path.Combine(dir,"invalid.exe");File.WriteAllText(bad,"echo");
            check(!Catalog159.LocalAllowed(bad),"Un script con extensión exe no es un juego");
            string badImage=Path.Combine(dir,"cover.jpg");File.WriteAllBytes(badImage,header);
            check(Catalog159.NativeArt(badImage)=="","Rechazar binario presentado como portada");
            string cache=Directory.CreateDirectory(Path.Combine(root,@"appcache\librarycache\152\0123456789abcdef0123456789abcdef")).FullName;
            string cover=Path.Combine(cache,"library_600x900_spanish.jpg");
            string background=Path.Combine(cache,"library_hero_latam.jpg");
            using(var image=new Bitmap(16,20)){
                image.Save(cover,ImageFormat.Jpeg);image.Save(background,ImageFormat.Jpeg);
                image.Save(Path.Combine(dir,"cover.png"),ImageFormat.Png);
            }
            var acf=Path.Combine(apps,"appmanifest_152.acf");
            const string ready="\"appid\" \"152\"\n\"installdir\" \"Luna\"\n\"name\" \"Órbita\"\n\"StateFlags\" \"4\"";
            File.WriteAllText(acf,ready);
            var steam=Catalog159.SteamGame(acf,root);
            check(steam!=null&&steam.id=="steam_152"&&steam.name=="Órbita"&&steam.cover==cover&&steam.background==background,"Steam detecta portada y fondo regionales");
            var fallback=Path.Combine(root,"steam.exe");
            File.WriteAllBytes(fallback,header);
            check(Catalog159.StoreFile159("steam","",root)==fallback&&Catalog159.StoreFile159("steam",Path.Combine(root,"missing.exe"),root)==fallback,
                "Sin protocolo, validar el candidato Steam de la instalación");
            check(Catalog159.StoreFile159("com.epicgames.launcher","",root)==""&&Catalog159.StoreFile159("steam","",dir)=="",
                "No buscar un cliente en PATH ni sustituir una tienda por otra");
            File.WriteAllText(acf,ready.Replace("152","161"));
            check(Catalog159.SteamGame(acf,root)==null,"El nombre del manifiesto debe corresponder al ID instalado");
            File.WriteAllText(acf,ready+"\n\"BytesToDownload\" \"400\"\n\"BytesDownloaded\" \"200\"");
            check(Catalog159.SteamGame(acf,root)==null,"No ofrecer una descarga incompleta");
            File.WriteAllText(acf,ready.Replace("Luna",".."));
            check(Catalog159.SteamGame(acf,root)==null,"La carpeta del juego no puede salir de la raíz");
            string item=Path.Combine(root,"test.item");
            var writer=new JavaScriptSerializer();
            string json=writer.Serialize(new{CatalogNamespace="games",CatalogItemId="catalog",AppName="product",MainGameAppName="product",
                InstallLocation=dir,DisplayName="Órbita",LaunchExecutable="Orbit.exe",LaunchCommand="no se usa",bIsIncompleteInstall=false});
            File.WriteAllText(item,json);
            var epic=Catalog159.EpicGame(item);
            check(epic!=null&&epic.source=="Epic"&&epic.cover.EndsWith("cover.png"),"Epic local y portada en carpeta válida");
            File.WriteAllText(item,json.Replace("product","product?args"));
            check(Catalog159.EpicGame(item)==null,"No interpretar argumentos de metadatos Epic");
            File.WriteAllText(item,json.Replace("Orbit.exe","../Orbit.exe"));
            check(Catalog159.EpicGame(item)==null,"Rechazar destinos Epic externos a la instalación");
            // Current launcher indexes v2 records. The old backup may include old installs.
            var index=Path.Combine(root,"installations.jsonl");
            var imported=Directory.CreateDirectory(Path.Combine(root,@"import-scan\v1-items")).FullName;
            File.WriteAllText(Path.Combine(imported,"old.item"),json.Replace("Orbit.exe","Other.exe"));
            var row=writer.Serialize(new{complete=true,platform="Windows",@namespace="games",itemId="catalog",
                artifactId="product",dir=dir,launchExecutable="Orbit.exe",launchCommand="never",sidecar="ignored"});
            Action<string[]> writeEpic=rows=>File.WriteAllLines(index,new[]{writer.Serialize(new{version=1,entries=rows.Length})}.Concat(rows));
            writeEpic(new[]{row,row,row.Replace("true","false")});
            var v2=Catalog159.EpicV2159(root);
            check(v2.Length==1&&v2[0].name=="Órbita"&&v2[0].file==exe&&v2[0].guid==epic.guid&&v2[0].cover==epic.cover,
                "Epic v2 conserva la identidad, toma el nombre heredado y omite duplicados");
            writeEpic(new[]{row.Replace("true","false"),row.Replace("true","1"),row.Replace("Windows","Mac"),row.Replace("Orbit.exe","../Orbit.exe"),
                row.Replace("product","bad?args"),row.Replace("Orbit.exe","Orbit.exe x"),"null","{}"});
            check(Catalog159.EpicV2159(root).Length==0,"Los respaldos antiguos de Epic no habilitan instalaciones incompletas o ajenas");
            writeEpic(new[]{"partial",row.Replace("catalog","other")});
            var single=Catalog159.EpicV2159(root).Single();
            check(single.name=="Orbit"&&single.file==exe,"Un título de otro producto no se reutiliza. Una fila ilegible se aísla");
            File.WriteAllText(index,"{\"version\":1,\"entries\":2}\n"+row);
            check(Catalog159.EpicV2159(root).Length==0,"No aceptar un índice de Epic truncado");
            File.WriteAllText(index,"{\"version\":2,\"entries\":1}\n"+row);
            check(Catalog159.EpicV2159(root).Length==0,"Ignorar una versión desconocida del índice");
            string info=Path.Combine(dir,"goggame-123.info");
            File.WriteAllText(info,writer.Serialize(new{gameId="123",rootGameId="123",playTasks=new[]{new{path="ignored.exe"}}}));
            var gog=Catalog159.GogGame("123","Órbita",dir,exe,new string[0]);
            check(gog!=null&&gog.file==exe&&gog.guid!=steam.guid,"GOG toma el ejecutable registrado y mantiene su identidad");
            var safe=Directory.CreateDirectory(Path.Combine(dir,"bin")).FullName;
            check(Catalog159.GogWorking159(dir,exe,safe)==safe&&Catalog159.GogWorking159(dir,exe,dir+"\\")==dir,
                "Respeta la carpeta de trabajo de GOG dentro de su instalación");
            check(Catalog159.GogWorking159(dir,exe,root)==dir&&Catalog159.GogWorking159(dir,exe,Path.Combine(safe,".."))==dir,
                "GOG ignora una carpeta externa o no canónica");
            File.WriteAllText(info,writer.Serialize(new{gameId="123",rootGameId="4242"}));
            check(Catalog159.GogGame("123","Órbita",dir,exe,new string[0])==null,"No confundir un DLC con un juego");
            var customer=new Card159("local_x","Órbita","Local","","",()=>""){file=exe};
            var items=Catalog159.Merge(new[]{gog,steam,steam,customer});
            check(items.Length==2&&items.Any(x=>x==gog)&&items.Any(x=>x==steam),"Unificar duplicados verificables sin perder ediciones distintas");
            var spoof=new Card159(steam.id,"Alterado","Steam","","",()=>"never");
            check(Catalog159.Resolve(items,spoof)==steam,"El botón solicita el destino del índice y nunca ejecuta datos de una tarjeta");
            spoof.guid=gog.guid;
            check(Catalog159.Resolve(items,spoof)==null,"Una identidad distinta invalida la solicitud");
            const string family="Studio.Orbit_abcdefghijkl3";
            string config=Path.Combine(dir,"MicrosoftGame.config");
            File.WriteAllText(config,"<Game><ExecutableList><Executable Name='Orbit.exe' Id='Game'/></ExecutableList></Game>");
            string manifest=Path.Combine(dir,"AppxManifest.xml");
            File.WriteAllText(manifest,"<Package><Applications><Application Id='Other'/></Applications></Package>");
            check(Catalog159.PackageGame(dir,family,"Órbita")==null,"Xbox exige el mismo destino en la declaración y en el manifiesto");
            File.WriteAllText(manifest,"<Package><Applications><Application Id='Game'/></Applications></Package>");
            var xbox=Catalog159.PackageGame(dir,family,"Órbita");
            check(xbox!=null&&xbox.token==family+"!Game"&&xbox.source=="Xbox","Xbox usa el identificador de aplicación del paquete");
            check(Catalog159.PackageGame(dir,family+"?cmd","Órbita")==null,"Solo familias de paquetes sin parámetros");
            const string automatic="<Game><ExecutableList><Executable Name='Orbit.exe' TargetDeviceFamily='PC'/></ExecutableList></Game>";
            File.WriteAllText(config,automatic);
            check(Catalog159.PackageGame(dir,family,"Órbita")==null,"No adivinar un Id si no se declara un ejecutable correspondiente");
            File.WriteAllText(manifest,"<Package><Applications><Application Id='Game0' Executable='Orbit.exe'/></Applications></Package>");
            var generated=Catalog159.PackageGame(dir,family,"Órbita");
            check(generated!=null&&generated.token==family+"!Game0","Id de Xbox generado por el empaquetador y ejecutable único");
            File.WriteAllText(config,automatic.Replace("PC","Scarlett"));
            check(Catalog159.PackageGame(dir,family,"Órbita")==null,"Excluir ejecutables para consolas");
            File.WriteAllText(config,automatic.Replace("TargetDeviceFamily","IsDevOnly='true' TargetDeviceFamily"));
            check(Catalog159.PackageGame(dir,family,"Órbita")==null,"Excluir ejecutables exclusivos de desarrollo");
            File.WriteAllText(config,automatic);
            File.WriteAllText(manifest,"<Package><Applications><Application Id='Game0' Executable='Orbit.exe'/><Application Id='Game1' Executable='Orbit.exe'/></Applications></Package>");
            check(Catalog159.PackageGame(dir,family,"Órbita")==null,"Varias aplicaciones para el mismo ejecutable no autorizan un destino");
            check(Catalog159.Active(exe,-1,0)==null,"No hay perfil activo con un proceso inexistente");
        }finally{Directory.Delete(root,true);}
    }
}
