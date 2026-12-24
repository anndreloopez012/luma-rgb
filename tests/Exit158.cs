using System;
using System.Drawing;
using System.Windows.Forms;

partial class Luz{
    internal static void CheckExit158(Action<bool,string> check){
        var ui=new IntPtr(20);
        var game=new IntPtr(37);
        var other=new IntPtr(88);
        check(GameExit155.FocusAllowed(ui,game,ui,true,false),"Cierre directo con el lateral al frente");
        check(GameExit155.FocusAllowed(ui,game,game,true,true),"Mando y ventana original verificados");
        check(!GameExit155.FocusAllowed(ui,game,game,true,false),"Sin confirmación del mando se requiere foco");
        check(!GameExit155.FocusAllowed(ui,game,other,true,true),"Alt + Tab anula cierre incluso con A");
        check(!GameExit155.FocusAllowed(ui,game,game,false,true),"Se exige el lateral del proceso local");
        check(!GameExit155.FocusAllowed(ui,game,IntPtr.Zero,true,true)&&
            !GameExit155.FocusAllowed(ui,ui,ui,true,true),"Sin foco o juego distinto del lateral");
        var identity=new GameExit155.Stamp{window=game,thread=111,pid=333,born=525600,
            image=@"D:\SteamLibrary\steamapps\common\Guild Wars 2\Gw2-64.exe"};
        var next=identity;
        bool retained=GameExit155.FocusAllowed(ui,game,game,true,true);
        check(GameExit155.Authorize(identity,next,true,retained),"La sesión confirmada sigue siendo la del juego");
        next.born++;
        check(!GameExit155.Authorize(identity,next,true,retained),"Un PID reutilizado no se autoriza");
        next=identity;next.pid++;
        check(!GameExit155.Authorize(identity,next,true,retained),"No seguir otro proceso del mismo juego");
        check(!GameExit155.Authorize(identity,identity,false,retained),"No autorizar una ventana sin pruebas de juego");
        using(var app=new Luz(new Size(920,625)))
        using(var sheet=new Sheet154(app,new Destination154(IntPtr.Zero),true))sheet.CheckConfirm158(check);
    }
    sealed partial class Sheet154{
        internal void CheckConfirm158(Action<bool,string> check){
            // Use preview mode with a recording action only. No PID lookup,
            // foreground manipulation, OS-level key events or process control.
            var pad=new LivePad62{id="sample",player132=1,session81=45};
            var frame=new Pads62{pads=new[]{pad}};
            app.padFeed62=()=>frame;
            long now=0;
            int attempts=0;
            Action<int> step=bits=>{
                pad.menu152=bits;now+=450;
                long seat;
                var k=Sample(now,true,out seat);
                if(k!=Keys.None)NavigatePad158(k,seat);
            };
            inGame=true;Populate("quit");
            step(0);
            Sub("quit");
            check(entries[selected].id=="cancel","Siempre empezar en Cancelar");
            step(1);step(1);
            check(page=="quit"&&selected==0,"Mantener A al abrir no confirma ni cancela");
            step(0);step(32);step(32);step(32);
            check(selected==1&&choicePad158==45,"Mantener abajo elige Finalizar una sola vez");
            entries[1].run=()=>{if(confirmPad158==45)attempts++;};
            step(33);step(1);
            check(attempts==0,"Dirección y A no sirven como un único gesto destructivo");
            step(0);step(1);step(1);step(1);
            check(attempts==1&&confirmPad158==0,"Una pulsación nueva confirma una sola vez");
            entries[1].run=()=>{attempts++;};
            pad.session81=46;step(0);step(1);
            check(attempts==1,"Una reconexión o un segundo mando no heredan la selección");
            step(0);step(2);
            check(page==""&&attempts==1,"B vuelve sin finalizar el proceso");
            Sub("quit");step(0);step(16);
            check(selected==1&&choicePad158==46,"Se puede elegir Finalizar con una sola pulsación arriba");
        }
    }
}
