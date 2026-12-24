using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;

internal static class NativeMediaChecks160 {
    // No account, external media, network or playback in CI.
    static byte[] Box(string kind,params byte[][] parts){
        var length=8+parts.Sum(x=>x.Length);
        return new byte[]{(byte)(length>>24),(byte)(length>>16),(byte)(length>>8),(byte)length}.Concat(
            Encoding.ASCII.GetBytes(kind)).Concat(parts.SelectMany(x=>x)).ToArray();
    }
    static byte[] Track(string kind){
        var one=new byte[]{0,0,0,1};
        var header=Box("hdlr",new byte[8],Encoding.ASCII.GetBytes(kind));
        var reference=Box("dinf",Box("dref",new byte[4],one,Box("url ",one)));
        var samples=Box("stbl",Box("stsd",new byte[4],one,Box("avc1")));
        return Box("trak",Box("mdia",header,Box("minf",reference,samples)));
    }
    internal static void Run(Action<bool,string> check){
        check(NativeSteamClip160.Query("146","GT").StartsWith("https://api.steampowered.com/"),"Consulta de datos al catálogo público");
        check(NativeSteamClip160.Query("146?next=user","GT")==null&&NativeSteamClip160.Query("146","xx")==null,"Sin AppID o país arbitrario");
        string path="146/813/"+new string('e',40)+"/993/dash_h264.mpd";
        var json="{\"response\":{\"store_items\":[{\"appid\":146,\"id\":146,\"item_type\":0,\"success\":1,\"visible\":true,\"trailers\":{\"highlights\":[{\"all_ages\":true,"+
            "\"adaptive_trailers\":[{\"encoding\":\"dash_h264\",\"cdn_path\":\""+path+"\"}]}]}}]}}";
        check(NativeSteamClip160.Manifest("146",json)=="https://video.akamai.steamstatic.com/store_trailers/"+path,"Host y trayecto de vídeo independientes del JSON");
        check(NativeSteamClip160.Manifest("146",json.Replace(path,"../secret"))==null&&NativeSteamClip160.Manifest("146",json.Replace("true","false"))==null,"Descartar rutas ajenas y contenido no público");
        check(NativeSteamClip160.Manifest("146",json.Replace("dash_h264.mpd","microtrailer.mp4"))==null&&NativeSteamClip160.Manifest("246",json)==null,"Sin archivos mezclados ni juegos ajenos");
        const string mpd="<MPD xmlns='urn:mpeg:dash:schema:mpd:2011' type='static'><Period><AdaptationSet contentType='video'>"+
            "<Representation id='2' mimeType='video/mp4' codecs='avc1.640029' width='854' height='480' bandwidth='1400000'>"+
            "<SegmentTemplate initialization='dash_h264/init-stream$RepresentationID$.m4s' media='dash_h264/chunk-stream$RepresentationID$-$Number%05d$.m4s' "+
            "timescale='1000000' duration='3000000' startNumber='1'/></Representation></AdaptationSet></Period></MPD>";
        check(NativeSteamClip160.VideoTrack(mpd)=="2","Seleccionar representación separada de vídeo para la vista previa");
        foreach(var change in new[]{"audio","text","other"})check(NativeSteamClip160.VideoTrack(mpd.Replace("'video'","'"+change+"'"))==null,"Denegar pista "+change);
        check(NativeSteamClip160.VideoTrack(mpd.Replace("avc1.640029","avc1.640029,mp4a.40.2"))==null,"Excluir códecs combinados");
        check(NativeSteamClip160.VideoTrack(mpd.Replace("dash_h264","external"))==null&&NativeSteamClip160.VideoTrack(mpd.Replace("<Period>","<Period><BaseURL>wrong</BaseURL>"))==null,"No se abren rutas arbitrarias de un manifiesto");
        check(NativeSteamClip160.VideoTrack("<!DOCTYPE MPD>"+mpd)==null,"Excluir DTD de manifiestos");
        var video=Track("vide");var init=Box("moov",video);
        check(NativeSteamClip160.VideoOnly(init),"Inicialización con una sola pista identificada");
        check(!NativeSteamClip160.VideoOnly(Box("moov",video,Track("soun")))&&!NativeSteamClip160.VideoOnly(Box("moov",Track("soun"))),"Bloquear pista de audio antes de leer las muestras");
        check(!NativeSteamClip160.VideoOnly(init.Take(init.Length-1).ToArray())&&!NativeSteamClip160.VideoOnly(Box("mdat",video)),"Rechazar datos truncados y muestras sin inicialización");
        check(NativeVideo160.Dimensions(854,480)&&!NativeVideo160.Dimensions(0,120)&&!NativeVideo160.Dimensions(65535,65535),"Límites de decodificación de vídeo");
        Luz.CheckMedia160(check);
    }
}
partial class Luz {
    internal static void CheckMedia160(Action<bool,string> check){
        check(NativeView159.EligibleMedia160(true,false,1,false,2100),"Abrir vídeo tras una pausa");
        check(!NativeView159.EligibleMedia160(true,false,2,false,2099)&&!NativeView159.EligibleMedia160(true,false,1,true,9000),"Evitar consultas al recorrer portadas y repeticiones");
        check(!NativeView159.EligibleMedia160(false,false,2,false,3000)&&!NativeView159.EligibleMedia160(true,true,2,false,3000)&&!NativeView159.EligibleMedia160(true,false,0,false,4000),"Sin actividad en segundo plano o con reducción de movimiento");
        using(var sky=NativeSky160.Plate()){
            var limb=sky.GetPixel(960,164);var black=sky.GetPixel(960,238);
            check(limb.R>black.R+75&&sky.GetPixel(0,0).A==255,"Fondo orbital opaco con contraste de horizonte");
        }
    }
}
