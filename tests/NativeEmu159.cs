using System;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using Emu159=NativeLibrary159.Emu;

// Synthetic metadata only. No images, firmware, games, real profiles or
// process launches. The lock file is the checked-in list of engine formats.
internal static class NativeEmuChecks159 {
    internal static void Run(Action<bool,string> check){
        const string token="switch_4f132f067bb59cbd4ae9afd7";
        const string id="emu_"+token;
        const string title="Viaje de prueba";
        const string folder=@"D:\Ficticio\Console";
        string path=folder+@"\"+title+".xci";
        var card=new Emu159.Row{id=token,name=title,platform="Nintendo Switch"};
        var source=new Emu159.Row{id=token,console="switch",file=path};
        var prefs=new Emu159.Row{id="switch",enabled=true,folder=folder};
        var engine=new Emu159.Row{id="switch",core="",platform=card.platform};
        check(Emu159.Valid(card,source,prefs,engine),"Eden usa identificadores relativos y conserva espacios");
        check(NativeLibrary159.EmulatorGuid159(id)==new Guid("cb791d5f-2d32-8ccf-deee-5009b0d1c12b"),"Conservar el perfil original de la biblioteca");
        check(NativeLibrary159.EmulatorGuid159(token)==Guid.Empty&&NativeLibrary159.EmulatorGuid159(id+" ")==Guid.Empty,"Separar identidades ajenas");
        var command=Emu159.Command(token);
        check(!command.UseShellExecute&&command.CreateNoWindow&&command.WorkingDirectory==Emu159.Root&&
            command.Arguments.EndsWith(" -Action Launch -Id "+token,StringComparison.Ordinal)&&
            !command.Arguments.Contains(title)&&!command.Arguments.Contains(folder),"Entregar al motor solo el identificador autorizado");
        foreach(var bad in new[]{"",null,"unknown_"+token.Substring(7),token+" -Action Refresh",token+"\n","..\\"+token}){
            bool refused=false;
            try{Emu159.Command(bad);}catch(ArgumentException){refused=true;}
            check(refused,"No aceptar argumentos externos o tokens inválidos");
        }
        prefs.enabled=false;
        check(!Emu159.Valid(card,source,prefs,engine),"No mostrar consolas desactivadas");
        prefs.enabled=true;
        prefs.Updates=folder;
        check(!Emu159.Valid(card,source,prefs,engine),"No presentar actualizaciones como títulos");
        prefs.Updates=null;prefs.Firmware=folder;
        check(!Emu159.Valid(card,source,prefs,engine),"No presentar la carpeta del sistema como biblioteca");
        prefs.Firmware=null;
        foreach(string name in new[]{@"..\Viaje de prueba.xci","Otro.xci","Programa.exe",@"..\Console\Viaje de prueba.xci","Viaje de prueba.xci:archivo"}){
            source.file=folder+"\\"+name;
            check(!Emu159.Valid(card,source,prefs,engine),"Rechazar rutas o identidad incorrectas");
        }
        source.file=path;
        prefs.folder=folder.Substring(0,folder.Length-1);
        check(!Emu159.Valid(card,source,prefs,engine),"La carpeta vecina con prefijo común se mantiene fuera");
        prefs.folder=folder;
        card.cover=Path.Combine(Emu159.Covers,token+".catalog.jpg");
        check(Emu159.CoverPath(card)==card.cover,"Carátula de la consola y del juego exactos");
        card.cover=Path.Combine(Emu159.Covers,token+"a.png");
        check(Emu159.CoverPath(card)=="","Una imagen de otro juego no sirve de sustituto");
        card.cover=Path.Combine(folder,token+".png");
        check(Emu159.CoverPath(card)=="","No importar imágenes de rutas ajenas");
        check(Emu159.Unique(new[]{card,card},2)[token]==null,"Omitir entradas con identificador ambiguo");
        check(Emu159.Match("eden.exe",42,15)==null,"No asociar una sesión simplemente por el nombre del emulador");
        var json=new JavaScriptSerializer();
        var file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"..","installer","Emu110.lock.json");
        if(!File.Exists(file))file=Path.Combine(Environment.CurrentDirectory,"installer","Emu110.lock.json");
        var list=json.Deserialize<Emu159.Index>(File.ReadAllText(file)).catalog;
        check(list.Length==14,"Revisar nuevas consolas al actualizar el índice de emulación");
        foreach(var profile in list){
            var sample=profile.id=="ps3"?@"Juego\USRDIR\eboot.bin":profile.id=="ps4"?@"Juego\eboot.bin":"Juego."+profile.ext.First();
            string key=profile.id+"_"+Emu159.Hash(sample);
            var label=new Emu159.Row{id=key,platform=profile.platform,name=title};
            var entry=new Emu159.Row{id=key,console=profile.id,file=Path.Combine(folder,sample)};
            var enabled=new Emu159.Row{id=profile.id,enabled=true,folder=folder};
            check(Emu159.Valid(label,entry,enabled,profile),"Motor y formato reconocidos en "+profile.platform);
        }
    }
}
