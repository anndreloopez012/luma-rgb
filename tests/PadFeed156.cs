using System;
using System.Drawing;
using System.Windows.Forms;

partial class Luz {
    internal static void CheckFeed156(Action<bool,string> check){
        var p1=new LivePad62{id="manba",player132=1,session81=111,menu152=1,accept152=6,outputNeutral=true};
        var p2=new LivePad62{id="manba",player132=2,session81=222,outputNeutral=true};
        var frame=new Pads62{pads=new[]{p1,p2}};
        object origin=new object();
        var feed=new PadFeed156();
        long now=DateTime.UtcNow.Ticks;
        int tab=129;
        bool navigation=true;
        Func<int> next=delegate{
            int state;
            return feed.Read(frame,origin,null,tab,navigation,now,out state)?state:-1;
        };
        check(next()==0&&next()==0,"El botón que abre el panel no confirma otra acción");
        p1.menu152=0;
        check(next()==0,"Soltar A arma el mando sin activar el panel");
        int[] controls={1,2,4,8,16,32,64,128,256,512,1024};
        int[] keys={4096,8192,16384,32768,1,2,4,8,256,512,32};
        for(int n=0;n<controls.Length;n++){
            p1.menu152=controls[n];
            check(next()==keys[n]&&next()==keys[n],"Control físico a máscara "+controls[n]);
            p1.menu152=0;
            check(next()==0,"Liberación "+controls[n]);
        }
        p2.accept152++;
        check(next()==4096&&next()==0,"Un toque de A entre muestras en el segundo receptor");
        p2.press152=2;p2.sequence152++;
        check(next()==8192&&next()==0,"Un toque de B entre muestras");
        p2.menu152=64;p2.sequence152++;p2.press152=64;
        check(next()==4,"Un jugador puede desplazarse sin que el primero tenga que intervenir");
        p1.menu152=1;p1.accept152++;
        check(next()==4,"Dos jugadores no se combinan en una misma acción");
        p2.menu152=0;
        check(next()==0&&next()==0,"Una pulsación simultánea no se reproduce después");
        p1.menu152=0;next();
        p1.tl=58;p1.tr=59;check(next()==2048,"RT cambia de página con la salida virtual en pausa");
        p1.tl=59;p1.tr=0;check(next()==1024,"LT navega hacia atrás");
        tab=155;check(next()==0,"El gesto no se traslada a otra página");
        p1.tl=0;next();p1.menu152=16;
        check(next()==1,"Flecha antes de desconectar");
        p1.session81=333;check(next()==0&&next()==0,"Una reconexión requiere soltar primero");
        p1.menu152=0;next();p1.menu152=2;
        check(next()==8192,"B de un mando reconectado");
        origin=new object();
        check(next()==0,"Al volver del lateral se olvida el botón anterior");
        p1.menu152=0;next();
        frame.sample68=now-2*TimeSpan.TicksPerSecond;
        p1.menu152=32;
        check(next()==0,"Una lectura vencida deja de repetir la dirección");
        frame.sample68=now;
        check(next()==0,"Después de una pausa se espera una muestra neutral");
        p1.menu152=0;next();navigation=false;p2.tl=100;p2.tr=100;p2.menu152=256;
        check(next()==256,"Los módulos con lector propio reciben los botones sin gatillos de navegación");
        frame.pads=new LivePad62[0];
        check(next()==-1,"Sin puente se conserva el lector nativo");
        using(var host=new Luz(new Size(920,625))){
            var pad=new PadGesture153();
            frame.pads=new[]{p1};
            host.padFeed62=()=>frame;
            int unused;
            check(!host.WideInput156(true,out unused),"Se conserva la navegación normal fuera del panel");
            host.wide154=new Destination154(IntPtr.Zero);
            check(pad.Step(PadInput60(true,host),0)==Keys.None,"Sin clic heredado al abrir el panel completo");
            p1.menu152=1;
            check(pad.Step(PadInput60(true,host),50)==Keys.Enter&&pad.Step(PadInput60(true,host),550)==Keys.None,
                "Se acepta una sola vez con la salida virtual silenciada");
            p1.menu152=0;pad.Step(PadInput60(true,host),600);
            p1.menu152=2;
            check(pad.Step(PadInput60(true,host),650)==Keys.Escape,"B devuelve al lateral");
            host.wide154=null;
            check(!host.WideInput156(true,out unused),"El lector vuelve a estar disponible para aplicaciones externas");
        }
    }
}
