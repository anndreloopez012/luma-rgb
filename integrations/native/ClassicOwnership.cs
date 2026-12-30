using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game160=NativeLibrary159.Entry;

internal static partial class NativeStores160 {
    // Run as a separate process. Exclude imported cards, legacy artwork, and
    // external clients. Report aggregate evidence only, never names, paths,
    // account IDs, or an ownership claim inferred from cached game metadata.
    internal static int CheckLocalCatalog172(){
        ClassicHost.CheckSmartShards();
        if(!OwnershipCheck())throw new InvalidDataException("Store contracts");
        var installed=NativeLibrary159.StoreGames172();
        var cards=ReadCatalog160(installed,false,false);
        var present=WithXboxCodes(installed);
        var seen=new HashSet<string>(StringComparer.Ordinal);
        foreach(var item in cards){
            Title source;
            if(!seen.Add(item.id)||present.Contains(item.id)||!IsRemote(item)||
               !imageIndex.entries.TryGetValue(item.id,out source)||source.Key!=item.id||
               source.token!=item.token||source.source!=item.source||CanInstall(item)&&Target(source)=="")
                throw new InvalidDataException("Invalid local catalog identity");
        }
        Console.WriteLine("LOCAL CATALOG | imported cards=off | store clients not launched | licenses not checked");
        Console.WriteLine("Steam | observable transfers on disk="+OngoingSteam180(cards,SteamRoot()).Length);
        foreach(string store in new[]{"Steam","Epic","Xbox","GOG"}){
            var selection=cards.Where(c=>c.source==store).ToArray();
            var sample=selection.Take(3).ToArray();
            int covers=sample.Count(c=>ResolveImage(c.cover)!="");
            int walls=sample.Count(c=>ResolveImage(c.background)!="");
            Console.WriteLine("{0}: installed={1} catalog={2} requestable={3} sampled={4} covers={5} backgrounds={6}",
                store,installed.Count(g=>g.source==store),selection.Length,selection.Count(CanInstall),sample.Length,covers,walls);
        }
        var library=installed.Concat(cards).ToArray();
        var tags=NativeCommunity160.SmartTags(library);
        if(tags.Any(t=>!library.Any(c=>c.id==t.Key&&c.source=="Steam")))throw new InvalidDataException("Unrelated Steam metadata");
        Console.WriteLine("Steam game modes: local coop={0} other multiplayer={1} | duplicate game IDs=0",
            tags.Count(t=>t.Value==3),tags.Count(t=>t.Value==2));
        if(library.Length>0)return 0;
        Console.WriteLine("No local store records available. Test inconclusive.");
        return 2;
    }
    // Explicit, local import. Never copy a command, DLL, token from an account,
    // executable path or URL from an old catalog. Only allow validated store IDs.
    internal static int ImportLibrary(){
        lock(gate){
            if(!NativeLibrary159.LocalFolder(AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\')))throw new IOException();
            if(HasSaved189())throw new IOException("Ya existe una biblioteca de prueba. No se sustituyó.");
            var legacy=Path.Combine(local,@"LumaPC\Native159\Stores\library.dat");
            var previous=ReadArchive(legacy);
            var library=ConsoleLibrary80.Read();
            if((library.invalid||library.items.Count==0)&&previous.Length==0)
                throw new InvalidDataException("No se encontró una copia local compatible de la biblioteca.");
            var titles=Collect(previous,library.invalid?new ConsoleLibrary80.Entry[0]:library.items.Values.ToArray(),NativeLibrary159.Read());
            if(titles.Length==0)throw new InvalidDataException("No hay juegos de tienda identificados.");
            if(!Ensure(Path.GetDirectoryName(home))||!Ensure(home))throw new IOException();
            var bytes=System.Security.Cryptography.ProtectedData.Protect(
                System.Text.Encoding.UTF8.GetBytes(Json().Serialize(titles)),scope,
                System.Security.Cryptography.DataProtectionScope.CurrentUser);
            if(bytes.Length>MaxBytes)throw new InvalidDataException();
            using(var output=new FileStream(archive,FileMode.CreateNew,FileAccess.Write,FileShare.None))output.Write(bytes,0,bytes.Length);
            var check=Saved();
            if(!check.Select(t=>t.Key).SequenceEqual(titles.Select(t=>t.Key)))throw new InvalidDataException("Error al verificar la biblioteca.");
            Console.WriteLine("Isolated store index: {0} verified records. Installed titles are enumerated separately.",titles.Length);
            return 0;
        }
    }
    static Title[] Collect(Title[] previous,ConsoleLibrary80.Entry[] exported,Game160[] installed){
        var owned=new Dictionary<string,Title>();
        foreach(var row in previous)Add(owned,row);
        foreach(var row in ImportRows(exported,installed))Add(owned,row);
        return owned.Values.OrderBy(t=>t.Key,StringComparer.Ordinal).ToArray();
    }
    internal static bool OwnershipCheck(){
        if(!CatalogTransfer181.CheckDurable189())throw new InvalidDataException("Store recovery checks failed.");
        if(!CatalogDataChecks173())throw new InvalidDataException("Inconsistent Steam activity metadata");
        if(!CheckXboxCache172())throw new InvalidDataException("Inconsistent local Xbox catalog");
        var entries=new[]{
            new ConsoleLibrary80.Entry{source="Steam",storeId="101",name="Juego A",cover=@"Z:\a.png"},
            new ConsoleLibrary80.Entry{source="Steam",storeId="101",name="Duplicado"},
            new ConsoleLibrary80.Entry{source="GOG",storeId="981",name="Juego B"},
            new ConsoleLibrary80.Entry{source="GOG",storeId="982",name="Transfiriendo",downloading=true},
            new ConsoleLibrary80.Entry{source="Steam",storeId="01://a",name="Destino no válido"},
            new ConsoleLibrary80.Entry{source="Local",name="Programa",storeId="9999"}
        };
        var games=new[]{new Game160("gog_981","Juego B","GOG","","",()=>{throw new InvalidOperationException();})};
        var items=Collect(new[]{new Title("Steam","101","Anterior")},entries,games);
        return items.Length==1&&items[0].name=="Anterior"&&items[0].Key=="steam_101"&&
            !Json().Serialize(items).Contains("png")&&Path.GetFullPath(home).StartsWith(
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Preview")+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase);
    }
    // No access to a live database or store client. A public catalog record
    // alone may never mint a card without the matching local package evidence.
    internal static bool CheckXboxCache172(){
        const string family="Microsoft.Demo_abcdefghijkl3",sku="9ABCDEF12345",number="123";
        var serializer=Json();
        var windows=serializer.Serialize(new{supported=new[]{new{slug="windows",name="Windows"}}});
        if(!WindowsRelease172(number,windows)||WindowsRelease172("0123",windows)||
           WindowsRelease172(number,windows.Replace("windows","xboxone"))||WindowsRelease172(number,"?"))return false;
        var payload=serializer.Serialize(new{
            data=new{StoreId=sku,title="Nebula",productKind="GAME",isDownloadable=true,isXPA=true,
                availablePlatforms=new[]{"PC","XboxOne"},alternateIds=new[]{
                    new{idType="XBOXTITLEID",id=number},new{idType="PACKAGEFAMILYNAME",id=family}}}});
        var item=XboxSummary172(number,sku,payload);
        if(item==null||item.game.name!="Nebula"||item.game.token!=sku||item.family!=family)return false;
        var pc=payload.Replace("\"isXPA\":true","\"isXPA\":false");
        if(pc==payload||XboxSummary172(number,sku,pc)==null)return false;
        foreach(var invalid in new[]{payload.Replace("true","false"),payload.Replace("PC","XCloud"),
            pc.Replace("PC","XCloud"),pc.Replace("\"isXPA\":false","\"isXPA\":1"),pc.Replace("true","false"),
            payload.Replace("GAME","DLC"),payload.Replace(number,"456"),payload.Replace(family,"../outside"),
            payload.Replace("XBOXTITLEID","PACKAGEFAMILYNAME"),payload.Replace(sku,"9ABCDEF54321"),"{","null"}){
            if(XboxSummary172(number,sku,invalid)!=null)return false;
        }
        var cards=new Dictionary<string,Title>();
        var installed=new HashSet<string>();
        var lookup=new Dictionary<string,string>{{family,serializer.Serialize(new{data="9ABCDEF54321"})}};
        MergeXbox172(cards,installed,new[]{item},lookup);
        if(cards.Count!=0)return false;
        lookup[family]=serializer.Serialize(new{data=sku});
        MergeXbox172(cards,installed,new[]{item,item},lookup);
        if(cards.Count!=0)return false;
        MergeXbox172(cards,installed,new[]{item},lookup);
        if(cards.Count!=1||cards.Values.Single().Key!=KeyOf("Xbox",sku))return false;
        string key=KeyOf("Xbox",family);
        cards[key]=new Title("Xbox",family,"Existing");
        MergeXbox172(cards,installed,new[]{item},lookup);
        if(cards.Count!=1||cards.Values.Single().name!="Existing"||cards.Values.Single().catalog!=number)return false;
        cards.Clear();installed.Add(key);
        MergeXbox172(cards,installed,new[]{item},lookup);
        string codeKey=KeyOf("Xbox",sku);
        if(!installed.Contains(codeKey)||cards.Count!=0)return false;
        installed.Clear();
        var products=new Dictionary<string,string>{{sku,payload}};
        MapInstalled172(installed,lookup,products);
        if(installed.Count!=0)return false;
        installed.Add(key);
        products[sku]=payload.Replace(family,"Microsoft.Other_abcdefghijkl3");
        MapInstalled172(installed,lookup,products);
        if(installed.Contains(codeKey))return false;
        products[sku]=payload;
        MapInstalled172(installed,lookup,products);
        return installed.Count==2&&installed.Contains(codeKey);
    }
}

internal static partial class NativeLibrary159 {
    internal static Entry[] StoreGames172(){
        var items=new List<Entry>();
        Steam(items);
        Epic(items);
        Gog(items);
        Xbox(items);
        return Merge(items);
    }
}
