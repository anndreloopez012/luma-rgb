using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Runtime.Serialization;

partial class Luz {
    internal static void Check62(Action<bool,string> check,string folder){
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
        if(folder==null)return;
        var host=(Luz)FormatterServices.GetUninitializedObject(typeof(Luz));
        host.padFeed62=()=>frame;host.prefs62=prefs;host.allow63=true;
        Action<Form,string> render=(f,title)=>{
            f.FormBorderStyle=FormBorderStyle.None;f.ClientSize=new Size(884,542);f.Location=new Point(-12000,-12000);f.StartPosition=FormStartPosition.Manual;f.Show();Application.DoEvents();
            using(var bmp=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(bmp,f.ClientRectangle);bmp.Save(Path.Combine(folder,title+".png"));}
        };
        a.guid="0300bb977e0500000920000000026803";
        a.virtualOn=true;frame.output="ps";frame.activeOutput="ps";frame.outputStatus="shared";frame.vigemAvailable=true;
        using(var f=new OutputPage63(host,"Carreras")){render(f,"Salida");f.Close();}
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
