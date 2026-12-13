using System;
using System.Runtime.Serialization;

partial class Luz {
    internal static void CheckPad68(Action<bool,string> check){
        var host=(Luz)FormatterServices.GetUninitializedObject(typeof(Luz));
        host.prefs62=new Devices62();
        host.allow63=true;
        host.padFeed62=()=>new Pads62();
        host.padPrefs61=new System.Collections.Generic.Dictionary<string,string>();
        const string pad="0000aaaa0000bbbb0000cccc";
        var p=host.prefs62;
        p.tuning[Key62(pad,"Game")]=new Tuning62{deadL=9};
        p.maps[Key62("","Game")]="ps";
        p.identities[Key62("","Game")]="native";
        p.outputs[Key62(pad,"Game")]=true;
        string a=host.BindPath68(@"D:\Games\One\Game.exe",false);
        string b=host.BindPath68(@"D:\Games\Two\Game.exe",false);
        check(PathId68(@"d:\games\one\game.EXE")==a&&a!=""&&a!=b,"Dos rutas con el mismo ejecutable");
        check(PathId68("Game.exe")==""&&PathId68(@"D:\Game.exe.lnk")=="","Ruta absoluta y archivo ejecutable");
        check(host.Layout62(a)=="ps"&&host.Policy63(a)=="native"&&p.outputs[Key62(pad,a)],"Migración de configuración y salida");
        check(host.ProfileKey68(@"D:\Games\One\Game.exe")==a&&host.ProfileKey68(@"C:\Others\Game.exe")=="Game","Se conserva la regla anterior");
        check(!Json4(p).Contains("Games")&&host.GameLabel68(a)!=host.GameLabel68(b)&&host.GameName68(a)=="Game","Sin rutas locales en las etiquetas");
        p.tuning[Key62(pad,a)].deadL=11;
        p.maps[Key62("",a)]="switch";
        check(host.BindPath68(@"D:\Games\One\Game.exe",false)==a&&host.Layout62(a)=="switch"&&host.Layout62(b)=="ps","Reabrir no sobrescribe las preferencias");
        check(Resolve62(p,pad,a,null).deadL==11&&Resolve62(p,pad,b,null).deadL==9&&Resolve62(p,pad,"Game",null).deadL==9,"Calibraciones independientes");
        check(RestZone68(0,0)==2&&RestZone68(3,-4)==7&&RestZone68(18,16)<0&&RestZone68(0,100)<0,"Medición radial y rechazo de movimiento");
        check(Input65(new LivePad62{outputStatus="release"})=="Suelta el mando"&&Input65(new LivePad62{outputStatus="fallback"})=="Solo físico","Estados de protección");
    }
}
