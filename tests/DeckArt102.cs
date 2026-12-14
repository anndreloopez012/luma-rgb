using System;
using System.Collections.Generic;
using System.IO;
using System.Drawing;

partial class Luz {
    internal static void TestIcons102(Action<bool,string> check){
        check(HubServer.Permission("icon")==2,"Iconos con permiso de biblioteca");
        foreach(string id in new[]{null,"","../Steam","C:\\game.exe","\\\\host\\img","app.exe","%2e%2e","app?x","/library",new string('0',49)})
            check(!KnownId102(id),"ID de icono fuera del catálogo");
        foreach(string path in new[]{"file://host/a.ico","C:\\windows\\explorer.exe:alternate","relative.ico","\\\\host\\dir\\app.exe","\\\\?\\C:\\game.ico"})
            check(!IconPath102(path),"Sin URL, ubicación remota ni archivo alternativo");
        using(var form=new Luz(new Size(900,600))){
            var mock=new Shortcut{id="spotify",name="Música",source="Aplicaciones",target="https://open.spotify.com/"};
            form.currentShelf102=new Shelf102(new List<Shortcut>{mock},new Dictionary<string,ConsoleLibrary80.Entry>(),1,false);
            check(!form.currentShelf102.json.Contains("https:")&&!form.currentShelf102.json.Contains("target"),"Metadatos sin ruta");
            check(form.IconResponse102("ghost")=="{\"image\":\"\"}"&&form.IconResponse102("../secret")==null,"Solo iconos del catálogo");
            using(var icon=WebPlayer102()){
                check(icon.Width==80&&icon.Height==80&&icon.GetPixel(0,0).A==0&&icon.GetPixel(20,52).A>0,"Icono musical transparente");
            }
            form.iconFiles102[CacheKey102(mock,1)]=new byte[]{1,2,3};
            check(form.IconResponse102("spotify")=="{\"image\":\"data:image/png;base64,AQID\"}","Datos en memoria y sin ruta");
        }
        var baseDir=Path.Combine(Path.GetTempPath(),"LumaCase"+Guid.NewGuid().ToString("N"));
        var path102=Path.Combine(baseDir,"appmanifest_42.acf");
        var dir=Path.Combine(baseDir,"common","Demo");
        string data="\"appid\" \"42\"\n\"installdir\" \"Demo\"";
        bool busy;
        check(!SteamReady102(path102,data,"42",out busy),"No iniciar juegos sin directorio instalado");
        Directory.CreateDirectory(dir);
        try{
            check(SteamReady102(path102,data,"42",out busy)&&!busy,"Instalación disponible");
            check(!SteamReady102(path102,data,"43",out busy),"Manifiesto de otro juego");
            check(!SteamReady102(path102,data.Replace("Demo",".."),"42",out busy),"Ruta de juego inválida");
            check(SteamReady102(path102,data+"\n\"BytesToDownload\" \"80\"\n\"BytesDownloaded\" \"20\"","42",out busy)&&busy,"Descarga incompleta");
        }finally{
            Directory.Delete(dir);Directory.Delete(Path.GetDirectoryName(dir));Directory.Delete(baseDir);
        }
    }
}
