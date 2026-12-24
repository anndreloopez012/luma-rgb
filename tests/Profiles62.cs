using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Runtime.Serialization;

partial class Luz {
    internal static void Check62(Action<bool,string> check,string folder){
        CheckPad68(check);
        CheckGamePad158(check,folder);
        CheckPad81(check);
        CheckRoom152(check);
        var a=new LivePad62{id="0000aaaa0000bbbb0000cccc",name="Manba  ·  Switch",family="switch",leftStick=true,rightStick=true,
            lt=true,rt=true,gyro=true,face=true,rumble=true,lx=41,ly=-28,rx=17,ry=33,l=66,r=20,gx=28,gy=-36};
        var b=new LivePad62{id="ffffaaaa0000bbbb0000dddd",name="Wireless",family="ps"};
        var prefs=new Devices62();
        var frame=new Pads62{id=a.id,pads=new[]{a,b},virtualAvailable=true,virtualEnabled=true};
        check(Decode62(Encoding.UTF8.GetBytes(Json4(frame))).pads.Length==2,"Lectura de mandos");
        check(Decode62(Encoding.UTF8.GetBytes("{\"pads\":[{\"id\":\"../../error\"}]}"))==null,"Identificador de mando");
        foreach(var theme in Looks62)check(ParseLook62("palette:"+theme.id)==theme,"Paleta "+theme.id);
        check(ParseLook62("custom:123abc:fed456")!=null&&ParseLook62("custom:a:b")==null,"Paleta personalizada válida");
        check(ParseLook62("palette:folder/file")==null,"Lista cerrada");
        prefs.tuning[Key62(a.id,"")]=new Tuning62{left=140,deadL=9};
        prefs.tuning[Key62(a.id,"Example")]=new Tuning62{left=165,triggerL=16,maxL=84,gyro=72};
        var test=Resolve62(prefs,a.id,"example",a);
        check(test.left==165&&test.triggerL==16&&test.gyro==72,"Ajustes por juego");
        test.left=20;check(!test.Valid()&&Resolve62(prefs,a.id,"example",a).left==165,"Borrador aislado");
        check(Resolve62(prefs,a.id,"Other",a).left==140&&Resolve62(prefs,b.id,"Example",b).left==100,"Perfil por mando y herencia");
        check(!(new Tuning62{maxL=89,triggerL=88}).Valid(),"Curva inválida");
        check(GameCode62("Halo")==GameCode62("halo")&&GameCode62("Halo")!=GameCode62("Halo2"),"Perfiles remotos estables");
        check(OutputFor63("follow","ps","switch")=="ps","DualShock desde Nintendo");
        check(OutputFor63("follow","switch","switch")=="switch","Nintendo físico");
        check(OutputFor63("follow","xbox","switch")=="xbox","Xbox 360 desde Nintendo");
        check(OutputFor63("follow","ps","ps")=="switch","PlayStation nativo");
        check(OutputFor63("native","ps","switch")=="switch","Siempre original");
        check(OutputFor63("auto","ps","switch")=="auto","Compatibilidad anterior");
        check(!Route63("xinput.exe")&&Route63("follow"),"Solo políticas válidas");
        var host=(Luz)FormatterServices.GetUninitializedObject(typeof(Luz));
        host.padFeed62=()=>frame;host.prefs62=prefs;host.allow63=true;
        host.padPrefs61=new System.Collections.Generic.Dictionary<string,string>();
        host.prefs62.calibration[b.id]="BAYX";
        host.prefs62.selected="ffffffffffffffffffffffff";
        check(host.CurrentPad62==a,"Sigue activo el primero si el mando elegido está dormido");
        host.prefs62.selected="";
        host.prefs62.maps[Key62("","Example")]="ps";
        host.prefs62.identities[Key62("","Example")]="follow";
        check(host.Layout62("Example")=="ps"&&host.Policy63("Example")=="follow","Modo común por juego");
        var routes=host.Routes64(frame,"ps","Example","follow");
        check(routes.Length==2&&Json4(routes[0]).Contains("\"output\":\"ps\"")&&Json4(routes[1]).Contains("\"output\":\"switch\""),"Sony físico y Sony virtual sin clon de la misma familia");
        check(Json4(routes[0]).Contains("\"map\":\"ABXY\"")&&Json4(routes[1]).Contains("\"map\":\"BAYX\""),"Un modo, dos calibraciones");
        check(Json4(routes[0]).Contains("\"left\":165")&&Json4(routes[1]).Contains("\"left\":100"),"Sensibilidad por dispositivo");
        host.prefs62.selected=b.id;
        check(host.CurrentPad62==b&&host.Layout62("Example")=="ps"&&host.Policy63("Example")=="follow","Elegir otro mando no cambia la familia");
        frame.xboxForced=true;
        check(Json4(host.Routes64(frame,"switch","Example","follow")[0]).Contains("\"map\":\"ABXY\""),"Xbox temporal en todos los mandos");
        frame.xboxForced=false;
        check(Json4(host.Routes64(frame,"switch","Example","follow")[0]).Contains("\"map\":\"BAYX\""),"Nintendo al salir de Xbox");
        check(host.Routes64(new Pads62{pads=new[]{a,b,b}},"xbox","","follow").Length==2,"Un solo flujo por identidad");
        a.guid="0300bb977e0500000920000000026803";
        b.guid="030000004c050000cc09000000000000";
        check(host.Group64(frame,"ps").Split('\n').Length==2,"Dos modelos en Playnite");
        b.guid=a.guid;
        check(host.Group64(frame,"ps")=="","Sin colisiones entre calibraciones de un GUID compartido");
        prefs.calibration[b.id]="ABXY";
        check(host.Group64(frame,"ps")==a.guid+" ABXY","Modelos repetidos con la misma distribución");
        a.activeOutput="ps";a.outputStatus="shared";b.activeOutput="switch";b.outputStatus="ready";
        a.provider="vibeshine";a.compatibleHide=true;
        check(Input65(a)=="Compartida"&&Input65(b)=="Física","Entrada por dispositivo independiente");
        check(Hint65(a,"restart").Contains("Reinicia")&&Hint65(a,"conflict").Contains("reglas"),"Diagnóstico de HidHide");
        a.outputStatus="ready";
        check(Input65(a)=="Sin verificar","Nunca confirmar por el estado del bus");
        a.hidden=true;
        check(Input65(a)=="Única"&&Hint65(a,"ready").Contains("HidHide"),"Dispositivo oculto y virtual verificado");
        a.outputStatus="shared";
        check(Input65(a)=="Compartida","No confirmar si los datos se contradicen");
        a.hidden=false;
        if(folder==null)return;
        host.prefs62.selected="";
        Action<Form,string> render=(f,title)=>{
            f.FormBorderStyle=FormBorderStyle.None;f.ClientSize=new Size(884,542);f.Location=new Point(-12000,-12000);f.StartPosition=FormStartPosition.Manual;f.Show();Application.DoEvents();
            using(var bmp=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(bmp,f.ClientRectangle);bmp.Save(Path.Combine(folder,title+".png"));}
        };
        a.guid="0300bb977e0500000920000000026803";
        a.virtualOn=true;frame.output="ps";frame.activeOutput="ps";frame.outputStatus="shared";frame.vigemAvailable=true;frame.provider="vibeshine";
        using(var f=new OutputPage63(host,"Carreras")){render(f,"Salida");f.Close();}
        frame.hideStatus="ready";a.hidden=true;a.outputStatus=frame.outputStatus="ready";
        using(var f=new OutputPage63(host,"Carreras")){render(f,"Filtro");f.Close();}
        host.padWriting61=true;
        a.session81=3;a.route81=4;a.hasDown81=true;
        using(var f=new PadCheck81(host)){render(f,"Prueba81");f.Close();}
        var fallback=frame;
        frame=new Pads62{roomOnline152=true,pads=RoomFixtures152(2)};
        using(var f=new Lobby152(host)){render(f,"SalaDos");f.Close();}
        frame.pads=RoomFixtures152(8);
        using(var f=new Lobby152(host)){render(f,"SalaOcho");f.Close();}
        frame.pads=new LivePad62[0];
        using(var f=new Lobby152(host)){render(f,"SalaVacia");f.Close();}
        frame=fallback;
        host.padWriting61=false;
        var orig=frame.pads;
        frame.pads=new[]{a,b,new LivePad62{outputStatus="shared"},new LivePad62{outputStatus="waiting"}};
        using(var f=new OutputPage63(host,"Carreras")){render(f,"Equipo");f.Close();}
        frame.pads=new[]{a};
        using(var f=new OutputPage63(host,"Carreras")){render(f,"Individual");f.Close();}
        frame.pads=orig;
        using(var f=new PadPage61(()=>new[]{"Carreras"},id=>id==""?"ps":"",(id,v)=>{},id=>false,(id,v)=>{},()=>host.PadStatus61(),()=>{})){
            f.Connect62(host);f.Setup63(host);render(f,"Mando");f.Close();
        }
        using(var f=new Tune62(host,"Carreras")){
            foreach(var name in new[]{"Palancas","Gatillos","Movimiento","Vibración"}){
                if(!f.Visible)render(f,"initial");
                ((Button)f.Controls[name]).PerformClick();render(f,name);
            }
            f.Close();
        }
        using(var f=new LookPage62(host)){render(f,"Apariencia");f.Close();}
    }
}
class ProfilesReview62 {
    [STAThread] static void Main(string[] args){
        Application.EnableVisualStyles();Luz.Check62((ok,test)=>{if(!ok)throw new Exception(test);},args[0]);
        Console.WriteLine("PASS Profiles62");
    }
}
