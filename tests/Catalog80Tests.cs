using System;
using System.IO;
using System.Linq;
using System.Text;

internal static class Catalog80Tests
{
    const string Valid="{\"schema\":\"LumaCatalog1\",\"brand\":\"Estudio\",\"model\":\"Aurora 1\",\"kind\":\"Luces\",\"note\":\"Revisa las zonas disponibles en Mi equipo.\"}";
    internal static void Review(Action<bool,string> check){
        var built=CatalogCard80.Defaults();
        check(built.Length==built.Select(b=>b.Key).Distinct().Count(),"Identidad de las guías");
        check(built.All(c=>!c.Community&&CatalogCard80.Kinds.Contains(c.Kind)),"Categorías nativas");
        check(built.Any(c=>c.Matches("G604 LOGI")&&!c.Matches("G604 G915")),"Búsqueda de marca y modelo");
        var first=CatalogCard80.Parse(Valid);
        check(first.Community&&first.Kind=="Luces"&&first.Model=="Aurora 1","Ficha local válida");
        int i=0;
        foreach(var bad in new[]{Valid.Replace("Luces","Otros"),Valid.Replace("Estudio","a\\u0000"),
            Valid.Replace("Estudio",""),Valid.Replace("Estudio","../otro"),Valid.Replace("Estudio","ejemplo.test"),
            Valid.Replace("1\"","2\""),Valid.Replace("kind","brand"),Valid.Replace("model","target"),
            Valid.Replace("Luces","<script>"),Valid.Replace("Aurora 1","C:\\ejemplo"),Valid.Replace("Aurora 1","equipo\n2"),
            Valid.Replace("Estudio",new string('A',25)),Valid.Replace("Aurora 1",new string('A',41)),
            Valid.Replace("Estudio","\u202eEstudio"),Valid.Replace("Estudio","https://example.com"),
            Valid.Replace("}",",\"action\":\"open\"}"),Valid+"1",Valid+Valid,Valid+new string(' ',4100)}){
            bool rejected=false;
            try{CatalogCard80.Parse(bad);}catch(InvalidDataException){rejected=true;}
            check(rejected,"Rechazo de ficha "+(++i));
        }
        var folder=Path.Combine(Path.GetTempPath(),"luma-test-"+Guid.NewGuid().ToString("N"));
        try{
            first.Save(folder);
            var read=CatalogCard80.CommunityCards(folder);
            check(read.Length==1&&read.Single().Title==first.Title,"Guardado y recuperación de ficha");
            bool rejected=false;
            try{first.Save(folder);}catch(InvalidDataException){rejected=true;}
            check(rejected,"Ficha duplicada");
            var path=Path.Combine(folder,first.Key+".json");
            File.WriteAllText(path,Valid.Replace("Aurora 1","Otro"),Encoding.UTF8);
            check(!CatalogCard80.CommunityCards(folder).Any(),"Ficha alterada");
            File.WriteAllText(path,Valid,Encoding.UTF8);first.Remove(folder);
            check(!CatalogCard80.CommunityCards(folder).Any(),"Quitar solo la ficha local");
        }finally{
            var file=Path.Combine(folder,first.Key+".json");
            if(File.Exists(file))File.Delete(file);
            if(Directory.Exists(folder))Directory.Delete(folder);
        }
    }
}
