using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Web.Script.Serialization;
using System.Windows.Forms;

partial class Luz {
    internal static void CheckGamePad158(Action<bool,string> check,string folder){
        var app=(Luz)FormatterServices.GetUninitializedObject(typeof(Luz));
        var first=new LivePad62{id="0000ffffbbbb0000aaaaaaaa",family="switch",leftStick=true,rightStick=true,gyro=true,name="Manba"};
        var second=new LivePad62{id="0000ffffbbbb0000bbbbbbbb",family="switch"};
        var frame=new Pads62{id=first.id,pads=new[]{first,second}};
        var p=app.prefs62=new Devices62();
        app.padFeed62=()=>frame;app.padPrefs61=new System.Collections.Generic.Dictionary<string,string>();
        app.allow63=true;app.loadout62=app.smartPad115=app.padTemporary61="";
        var game=new GameData156{title="Viaje a Saturno · Episodio II",id="00000001-1111-2222-3333-444444444444"};
        var other=new GameData156{title=game.title,id="00000002-1111-2222-3333-444444444444"};
        const string engine=@"D:\Emulators\Eden\eden.exe";
        p.maps[Key62("","")]="xbox";
        p.maps[Key62("","eden")]="switch";
        p.tuning[Key62(first.id,"eden")]=new Tuning62{gyro=85,left=110};
        p.calibration[second.id]="BAYX";
        var a=app.PadContext158(game,engine,true);
        var b=app.PadContext158(other,engine,true);
        check(a.key!=b.key&&a.key==TitleKey158(game)&&TitleKey158(new GameData156{id="..\\confuso"})=="","Identidad de biblioteca, incluso para nombres idénticos en el mismo emulador");
        check(app.PadContext158(null,engine,true)==null&&app.PadContext158(null,@"C:\Windows\ejemplo.exe",false)==null,"Sin alcance global implícito para juegos desconocidos");
        app.editingPad158=a;
        check(app.Reference158(a.key)=="eden"&&app.PadLabel158(a.key)==game.title&&p.titles158.Count==0,"Abrir sin guardar mantiene intacto el perfil actual");
        app.ClaimPad158(a.key);
        check(app.Layout62(a.key)=="switch"&&app.GameName68(a.key)=="eden"&&app.GameLabel68(a.key)==game.title,"Heredar por juego y conservar el nombre real del proceso para el puente");
        p.maps[Key62("",a.key)]="ps";
        p.identities[Key62("",a.key)]="follow";
        p.calibration[Key62(first.id,a.key)]="XYAB";
        p.tuning[Key62(first.id,a.key)].left=131;
        check(p.tuning[Key62(first.id,"eden")].left==110,"La curva heredada no comparte datos mutables");
        app.editingPad158=b;app.ClaimPad158(b.key);
        app.editingPad158=null;
        app.prefs62=new JavaScriptSerializer().Deserialize<Devices62>(Json4(p));
        check(!Json4(p).Contains("Emulators")&&app.GameLabel68(a.key)==game.title&&app.GameName68(a.key)=="eden","Recarga la biblioteca de perfiles sin persistir rutas");
        var pa=app.ActivePadKey158("eden",game);
        var pb=app.ActivePadKey158("eden",other);
        app.smartPad115="xbox";
        check(pa==a.key&&pb==b.key&&app.ResolveMode158(pa)=="ps"&&app.ResolveMode158(pb)=="switch","Cada título aplica su distribución antes que una regla general");
        app.padTemporary61="switch";
        check(app.ResolveMode158(pa)=="switch"&&app.Layout62(pa)=="ps","Un cambio temporal no sobrescribe el perfil del título");
        app.padTemporary61="";
        var routes=app.Routes64(frame,app.ResolveMode158(pa),pa,app.Policy63(pa));
        check(routes.Length==2&&routes.All(r=>Json4(r).Contains("\"output\":\"ps\"")),"La misma salida lógica para dos mandos físicos");
        check(Json4(routes[0]).Contains("\"left\":131")&&Json4(routes[0]).Contains("\"map\":\"XYAB\"")&&
            Json4(routes[1]).Contains("\"map\":\"BAYX\"")&&app.Calibrated62(first,pb)=="ABXY","Calibración y curvas aisladas por título y mando");
        check(Resolve62(app.prefs62,first.id,pb,first).left==110&&app.ActivePadKey158("otro",null)=="otro","Otra partida restaura sus propios ajustes");
        var fallback=app.PadContext158(null,@"D:\Biblioteca\Uno\Juego.exe",true);
        app.editingPad158=fallback;app.ClaimPad158(fallback.key);
        check(fallback.key==app.ProfileKey68(@"D:\Biblioteca\Uno\Juego.exe")&&fallback.key!=app.ProfileKey68(@"G:\Otro\Juego.exe"),"Sin catálogo se usa la ruta exacta de una instalación verificada");
        app.editingPad158=a;
        string writeKey="",writeValue="";
        using(var host=new Panel{Size=new Size(884,542)})
        using(var page=new PadPage61(()=>app.PadGames61(),k=>app.Layout62(app.Reference158(k)),
            (k,v)=>{writeKey=k;writeValue=v;},s=>false,(k,v)=>{},()=>"Manba   ·   Conectado",()=>{})){
            page.Connect62(app);page.Setup63(app);page.Bind158(a);
            page.TopLevel=false;page.FormBorderStyle=FormBorderStyle.None;page.ClientSize=host.Size;
            host.Controls.Add(page);host.CreateControl();page.Show();
            check(page.Controls["profile"].AccessibleName.Contains(game.title),"La tarjeta muestra el título de la partida");
            ((Button)page.Controls["preset2"]).PerformClick();
            check(writeKey==a.key&&writeValue=="switch","El primer cambio se guarda en la partida sin elegir un archivo");
            if(folder!=null){
                using(var bmp=new Bitmap(page.Width,page.Height)){
                    page.DrawToBitmap(bmp,page.ClientRectangle);bmp.Save(Path.Combine(folder,"Perfil-en-partida.png"));
                }
            }
        }
        using(var host=new Panel{Size=new Size(884,542)})
        using(var page=new Tune62(app,pa)){
            page.TopLevel=false;page.FormBorderStyle=FormBorderStyle.None;page.ClientSize=host.Size;
            host.Controls.Add(page);host.CreateControl();page.Show();
            var axis=page.Controls["Sensibilidad"] as PadKey61;
            check(axis!=null&&axis.adjust158!=null,"Las curvas responden a izquierda y derecha con el mando");
            axis.adjust158(1);
            check(page.Controls["Guardar perfil"].Enabled&&Resolve62(app.prefs62,first.id,pa,first).left==131,"La edición de sensibilidad queda pendiente hasta guardar");
        }
    }
}
