using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game160=NativeLibrary159.Entry;

internal static partial class NativeStores160 {
    // Explicit, local import. Never copy a command, DLL, token from an account,
    // executable path or URL from an old catalog. Only allow validated store IDs.
    internal static int ImportLibrary(){
        lock(gate){
            if(!NativeLibrary159.LocalFolder(AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\')))throw new IOException();
            if(File.Exists(archive))throw new IOException("Ya existe una biblioteca de prueba. No se sustituyó.");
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
}
