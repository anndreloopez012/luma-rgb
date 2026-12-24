using System;
using System.Drawing;
using System.Windows.Forms;

partial class Luz{
    internal static void CheckExit158(Action<bool,string> check){
        var handoff=new ExitRoute158(101);
        check(handoff.Next(110,true,true,true,true,false,true,101)==ExitRoute158.Step.Wait,"No reanudar el juego que termina");
        check(handoff.Next(1100,true,false,true,true,true,true,101)==ExitRoute158.Step.Wait,"Playnite aún espera OnGameStopped");
        check(handoff.Next(1855,true,false,false,true,false,true,101)==ExitRoute158.Step.Restore,"Recuperar el lanzador tras finalizar");
        check(handoff.Next(2040,true,false,false,true,true,true,101)==ExitRoute158.Step.Wait,"Esperar al carril");
        check(handoff.Next(2260,true,false,false,true,true,true,101)==ExitRoute158.Step.Classic,"Abrir la biblioteca clásica sin reanudar");
        handoff.Sent();
        check(handoff.Next(2500,true,false,false,true,true,true,101)==ExitRoute158.Step.Wait,"No duplicar la ruta");
        check(handoff.Next(2590,true,false,false,true,false,true,101)==ExitRoute158.Step.Restore,"Cambio tardío de ventana de la tienda");
        check(handoff.Next(2700,true,false,false,true,false,true,203)==ExitRoute158.Step.Cancel,"Respetar el cambio de aplicación intencionado");
        check(handoff.Next(2800,true,false,true,true,true,true,101)==ExitRoute158.Step.Cancel,"Respetar una nueva partida");
        check(handoff.Next(2800,false,false,false,true,true,true,101)==ExitRoute158.Step.Cancel,"Cancelar cuando se abra otro menú");
        check(handoff.Next(2800,true,false,false,true,false,false,101)==ExitRoute158.Step.Cancel,"Respetar la ventana modal");
        check(handoff.Next(3000,true,false,false,true,true,true,101)==ExitRoute158.Step.Wait&&
              handoff.Next(4800,true,false,false,true,true,true,101)==ExitRoute158.Step.Complete,"Retorno estable sin nuevos comandos");
        check(new ExitRoute158(101).Next(300,true,false,false,false,false,false,101)==ExitRoute158.Step.Start,"Reabrir si el lanzador ya no existe");
        check(new ExitRoute158(101).Next(12000,true,true,true,true,true,true,101)==ExitRoute158.Step.Cancel,"Demora de salida limitada");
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
