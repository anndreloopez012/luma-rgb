using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using System.Linq;
using Community=NativeCommunity160;

// All inputs are synthetic. No real IDs, contacts, IPC, downloads or settings.
internal static class NativeCommunityChecks160 {
    static byte[] KV(Action<BinaryWriter> write){
        using(var stream=new MemoryStream())using(var w=new BinaryWriter(stream)){
            write(w);return stream.ToArray();
        }
    }
    static void Tag(BinaryWriter w,int type,string name){w.Write((byte)type);w.Write(Encoding.UTF8.GetBytes(name+"\0"));}
    static void Text(BinaryWriter w,string key,string text){Tag(w,1,key);w.Write(Encoding.UTF8.GetBytes(text+"\0"));}
    static void Int(BinaryWriter w,string key,uint n){Tag(w,2,key);w.Write(n);}
    static void End(BinaryWriter w,int n){for(int i=0;i<n;i++)w.Write((byte)8);}
    internal static void Run(Action<bool,string> check){
        check(Community.SteamId("123")&&!Community.SteamId("123?a")&&!Community.SteamId("123 ")&&!Community.SteamId("0"),"Identidad de Steam acotada");
        var file="medal.png";
        var url=Community.SteamIcon("123",file);
        check(url!=""&&Community.SteamIcon("123",url)==url&&Community.SteamIcon("456",url)=="","El icono de otro juego no se importa");
        check(Community.SteamIcon("123","../../img.png")==""&&Community.SteamIcon("123","https://other.example/file.png")==""&&
            Community.SteamIcon("123","other.png?user=42")=="","No se aceptan rutas, hosts ni consultas externas");
        check(Community.GogIcon("https://images.gog.com/"+new string('f',64)+"_gac_60.jpg")!=""&&Community.GogIcon("https://images.gog.com/../img.jpg")=="","Arte de GOG acotado");
        var secret=Community.Medal("Alba","Spoiler",false,true,100,"123",url);
        check(secret.hidden&&!secret.detail.Contains("Spoiler")&&!secret.title.Contains("Alba")&&Community.Artwork(secret)=="","Ocultar detalles e imágenes de logros secretos");
        check(Community.Activate(new Community.Item{action="steam://run/123"})=="","El texto visible no ejecuta acciones");
        check(Community.SteamRedirect("https://steamcommunity.com/id/Example_01/friends/?l=spanish").Query=="?l=english"&&
            Community.SteamRedirect("https://steamcommunity.com.invalid/id/example/friends/")==null&&
            Community.SteamRedirect("https://steamcommunity.com/id/example/friends/../other/")==null&&
            Community.SteamRedirect("https://other@steamcommunity.com/id/example/friends")==null&&
            Community.SteamRedirect("http://steamcommunity.com/id/example/friends/")==null,
            "Redirección de amigos limitada al perfil público de Steam en HTTPS");
        var bytes=KV(w=>{
            Tag(w,0,"123");Tag(w,0,"stats");Tag(w,0,"12");Tag(w,0,"bits");
            foreach(string bit in new[]{"0","31"}){
                Tag(w,0,bit);Tag(w,0,"display");Tag(w,0,"name");
                Text(w,"english","Orbit");Text(w,"spanish","Órbita");End(w,1);
                Text(w,"icon","medal.jpg");Text(w,"icon_gray","locked.jpg");End(w,2);
            }
            End(w,4);
        });
        var state=KV(w=>{Tag(w,0,"cache");Tag(w,0,"12");Int(w,"data",0x80000000);Tag(w,0,"AchievementTimes");Int(w,"31",1234567890);End(w,3);});
        var r=Community.StatSteam("123",bytes,state,null);
        check(r!=null&&r.unlocked==1&&r.total==2&&r.items[0].title=="Órbita"&&r.items[0].unlocked&&r.items[0].date==1234567890,"Steam lee el bit 31 y prioriza español");
        check(r.items[1].icon.EndsWith("locked.jpg")&&r.items[0].icon.EndsWith("medal.jpg"),"Iconos por estado");
        check(Community.StatSteam("123",bytes,null,null).unlocked<0,"Sin cuenta comprobada no se inventa progreso");
        check(Community.StatSteam("456",bytes,state,null)==null&&Community.StatSteam("123",new byte[]{0,1},state,null)==null,"No mezclar esquemas ni aceptar binarios truncados");
        var cache=Encoding.UTF8.GetBytes("[[\"achievements\",{\"data\":{\"nTotal\":2,\"nAchieved\":1,\"vecHighlight\":[{\"strID\":\"b\",\"strName\":\"Beta\",\"bAchieved\":true}]}}]]");
        var summary=Community.SummarySteam("123",cache);
        check(summary!=null&&summary.total==2&&summary.unlocked==1&&summary.items.Length==1,"Resumen parcial de Steam");
        check(Community.StatSteam("123",bytes,null,summary)==summary,"El resumen prevalece sin registro de usuario");
        check(Community.SummarySteam("123",new byte[]{33})==null,"Descartar resumen no válido");
        string account=Community.FriendId("22",1);
        check(account!=""&&Community.FriendId(account,1)==account&&Community.FriendId("1",1)==""&&Community.FriendId("103582791429521412",1)=="","Excluir grupos y propio usuario");
        var friends=Community.ReadFriends(new[]{"\"other\"","\"friends\"","{","\"22\"","{","\"name\"   \"Contacto\"","\"NameHistory\"","{","\"name\"   \"Viejo\"","}","}","}","\"22\"","{","\"name\" \"No\"","}"},1);
        check(friends.Length==1&&friends[0].name=="Contacto"&&!friends[0].online,"Leer solo nombres actuales, sin suponer estado");
        string block="<div class=\"friend_block_v2 in-game\" data-steamid=\""+account+"\"><span class=\"friend_game_link\">Órbita</span></div>";
        check(!Community.ParseStates(friends,block.Replace(account,Community.FriendId("21",1)))&&Community.ParseStates(friends,block)&&
            friends[0].online&&friends[0].ingame&&friends[0].state.Contains("Órbita"),"Vincular actividad pública exclusivamente por identificador");
        var msg=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(Community.Activity("A\"★\nB",100,"n"));
        var args=(Dictionary<string,object>)msg["args"];
        check((string)msg["cmd"]=="SET_ACTIVITY"&&(int)args["pid"]==100&&
            (string)((Dictionary<string,object>)args["activity"])["details"]=="A\"★ B","Carga de presencia limitada al juego");
        check(Community.Activity("",100,"n").Contains("\"activity\":null"),"Limpiar presencia al salir del juego");
    }
}
