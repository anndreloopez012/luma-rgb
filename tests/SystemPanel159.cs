using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

partial class Luz {
    // Use the production painter and navigation with no shown window, hardware
    // requests, live network data, executable launches or equipment changes.
    internal static void CheckSystem159(Action<bool,string> check){
        using(var host=new Luz(new Size(920,625))){
            host.book115=new Smart115.Book();
            host.edition110=new Edition110("desktop","controllers,lighting,playnite");
            int n=0;
            foreach(string id in InitialApps155())host.catalog155.Add(new Shortcut{id=id,name=new[]{"Discord","Steam","Spotify","Xbox"}[n++],source="Aplicaciones",target=id});
            using(var view=new Sheet154(host,new Destination154(IntPtr.Zero){right=true},true))
                view.CheckQuick159(check);
        }
    }
    sealed partial class Sheet154 {
        void Reach159(string id,Action<bool,string> check){
            for(int i=0;i<entries.Count&&entries[selected].id!=id;i++)Navigate(Keys.Down);
            check(entries[selected].id==id&&!ending&&!appFocus&&!systemFocus159,"Navegar con la cruceta hasta "+id);
        }
        void ReturnTile159(int slot,Action<bool,string> check){
            Navigate(Keys.Escape);
            check(RightSide&&TrayApps&&systemFocus159&&!appFocus&&systemSlot159==slot&&!ending,"B recupera el acceso de "+tileLabels159[slot]);
        }
        internal void CheckQuick159(Action<bool,string> check){
            Navigate(Keys.Up);
            check(systemFocus159&&systemSlot159==0&&RightSide&&!appFocus,"Volumen lleva a conectividad");
            for(int i=0;i<4;i++)
                check(SystemHit159(new PointF(X+i*98+44,233))==i,"La zona táctil y el mando coinciden en "+tileLabels159[i]);
            check(SystemHit159(new PointF(X+44,198))<0&&SystemHit159(new PointF(X+44,272))<0,"No invadir los accesos ni el volumen");
            Navigate(Keys.Left);
            check(systemSlot159==3,"Izquierda desde Wi-Fi lleva a Energía");
            Navigate(Keys.Right);
            Inspect(check,"sistema159");
            Navigate(Keys.Enter);
            check(page=="wifi"&&SystemPage159&&!systemFocus159,"Abrir Wi-Fi desde el acceso rápido");
            radio159=new Radios159.Snapshot{present=true,on=true,canToggle=true,limited=true,status="Activado",detail="Conectado a Mirador · Estudio y dispositivos de la sala",
                networks=Enumerable.Range(0,6).Select(i=>new Radios159.Network(Guid.Empty,
                    new[]{"Mirador · Estudio y dispositivos de la sala","Casa 5 GHz","Red de invitados","Altillo","Biblioteca","Estudio 2"}[i],96-i*10,i==0)).ToArray()};
            Populate("");
            check(entries.Count(x=>x.id.StartsWith("wifi."))==4&&entries.Any(x=>x.id=="privacy")&&entries.Any(x=>x.active&&x.id.StartsWith("wifi.")),"Cuatro redes, conexión actual y permisos");
            Inspect(check,"wifi159");
            Navigate(Keys.Enter);
            check(prompt159!=""&&entries[selected].id=="cancel","Desactivar Wi-Fi requiere confirmar y comienza en Cancelar");
            Inspect(check,"wifi-confirmar159");
            Navigate(Keys.Escape);
            check(prompt159==""&&afterPrompt159==null&&page=="wifi"&&radio159.on,"B cancela sin tocar el adaptador");
            Navigate(Keys.Down);Navigate(Keys.Enter);
            check(prompt159==""&&page=="wifi","No solicitar una reconexión si la red está en uso");
            Navigate(Keys.Down);Navigate(Keys.Enter);
            check(prompt159!=""&&entries[selected].id=="cancel","Pedir confirmación antes de cambiar de red");
            Navigate(Keys.Enter);
            Reach159("next",check);Navigate(Keys.Enter);
            check(offset159==4&&entries.Count(x=>x.id.StartsWith("wifi."))==2,"Última página de redes sin relleno");
            Reach159("next",check);Navigate(Keys.Enter);
            check(offset159==0,"Tras la última página se regresa a la primera red");
            int action=0;
            AskSystem159("Confirmar acción simulada",()=>action++);
            Navigate(Keys.Down);Navigate(Keys.Enter);
            check(action==1&&afterPrompt159==null&&prompt159=="","Confirmar invoca una vez y descarta el delegado");
            int stale=operation159;ReturnTile159(0,check);
            check(!Finish159(stale),"Ignorar los resultados de una página cerrada");

            Navigate(Keys.Right);Navigate(Keys.Enter);
            check(page=="bluetooth","Acceso Bluetooth con el mando");
            radio159=new Radios159.Snapshot{present=true,on=true,canToggle=true,status="Activado",detail="5 dispositivos vinculados",
                paired=new[]{"Mando inalámbrico de la consola portátil · jugador uno","Auriculares Estudio","Mando 2","Teclado","Mouse"}};
            Populate("");
            Inspect(check,"bluetooth159");
            Navigate(Keys.Enter);
            check(prompt159!=""&&entries[selected].id=="cancel","Avisar antes de desconectar un mando Bluetooth");
            Navigate(Keys.Escape);
            Reach159("next",check);Navigate(Keys.Enter);
            check(entries.Count(x=>x.id.StartsWith("bt."))==1&&entries.Any(x=>x.title=="Mouse"),"Último periférico Bluetooth accesible");
            radio159=Radios159.State(new string[0]);Populate("");
            check(!entries.Any(x=>x.id=="radio"||x.id.StartsWith("bt."))&&entries.Any(x=>x.id=="settings"),"Adaptador ausente sin interruptor falso");
            Inspect(check,"bluetooth-ausente159");
            ReturnTile159(1,check);

            Navigate(Keys.Right);Navigate(Keys.Enter);
            check(page=="cast","Abrir Proyectar");
            display159=new Projection159.State{summary="Extender",connected=2,active=2,mode=2,available=new[]{true,true,true,true}};
            Populate("screen.2");
            check(entries.Count(x=>x.active)==1&&entries[selected].active,"Resaltar la topología actual");
            Inspect(check,"proyectar159");
            Navigate(Keys.Up);Navigate(Keys.Enter);
            check(display159.mode==2&&!projecting159&&!busy159,"La vista previa nunca modifica pantallas");
            display159.available=new[]{false,false,false,false};Populate("");
            check(!entries.Any(x=>x.id.StartsWith("screen."))&&entries.Any(x=>x.id=="wireless"),"Sin otra pantalla solo quedan rutas válidas");
            ReturnTile159(2,check);

            Navigate(Keys.Right);Navigate(Keys.Enter);
            check(page=="energy"&&!IsRule159,"Abrir ajustes del equipo antes de seleccionar un juego");
            board159=new Handheld159.State{model="PC"};
            winAC159=draft159.ac=1;Populate("win");
            check(!entries.Any(x=>x.id=="watts"||x.id=="supply"||x.id=="vendor"),"Escritorio sin opciones de batería ni TDP");
            Inspect(check,"energia-escritorio159");
            Navigate(Keys.Right);check(draft159.ac==2&&dirty159&&winAC159==1,"Editar rendimiento sin modificar el equipo");
            Navigate(Keys.Left);check(draft159.ac==1,"La flecha izquierda vuelve al modo equilibrado");
            Reach159("refresh",check);Navigate(Keys.Enter);
            check(prompt159!=""&&entries[selected].id=="cancel","Avisar antes de descartar un ajuste de energía");
            Navigate(Keys.Escape);check(dirty159&&page=="energy","Conservar el borrador al cancelar");
            Navigate(Keys.Escape);check(prompt159!=""&&entries[selected].id=="cancel","B protege el borrador antes de salir");
            Navigate(Keys.Escape);dirty159=false;ReturnTile159(3,check);

            Navigate(Keys.Enter);
            board159=new Handheld159.State{model="Legion Go 8APU1",handheld=true,supported=true,watts=15,min=5,max=30,mode=2,custom=22};
            hasBattery159=true;winAC159=draft159.ac=1;winDC159=draft159.dc=0;Populate("watts");
            Navigate(Keys.Right);
            check(Limit159==15&&entries.Any(x=>x.id=="clearW")&&dirty159,"El primer ajuste empieza en los vatios detectados");
            for(int i=0;i<18;i++)Navigate(Keys.Right);
            check(Limit159==30&&draft159.dcWatts==-1,"Acotar el cargador sin alterar batería");
            Reach159("clearW",check);Navigate(Keys.Enter);
            check(Limit159==-1&&!entries.Any(x=>x.id=="clearW"),"Quitar el límite manual");
            dirty159=false;Populate("supply");Navigate(Keys.Right);
            check(editDC159&&Current159==0&&entries.Any(x=>x.id=="vendor")&&!entries.Any(x=>x.id=="watts"),"No cambiar límites de una fuente desconectada");
            Navigate(Keys.Left);check(!editDC159&&Current159==1,"Recuperar el modo de corriente");
            board159.dc=battery159=editDC159=true;board159.max=25;Populate("watts");
            Inspect(check,"energia-portatil159");
            board159.supported=false;board159.model="ROG Ally";Populate("");
            check(entries.Any(x=>x.id=="win")&&entries.Any(x=>x.id=="vendor")&&!entries.Any(x=>x.id=="watts"),"Consola sin proveedor compatible mantiene el modo de Windows");
            Inspect(check,"energia-fabricante159");
            board159.supported=true;board159.model="Legion Go 8APU1";
            library159=Enumerable.Range(1,8).Select(i=>new ConsoleLibrary80.Entry{
                name=i==1?"Exploradores de la galaxia · Edición completa para dos jugadores":"Juego "+i,
                id="f1234567-1234-1234-1234-"+i.ToString("D12"),source=i%2==1?"Steam":"Nintendo Switch",installed=true}).ToArray();
            Populate("scope");Navigate(Keys.Enter);
            check(page=="powerGames"&&entries.Count(x=>x.id.StartsWith("game."))==5,"Biblioteca con cinco juegos por página");
            Inspect(check,"energia-juegos159");
            Reach159("turn",check);Navigate(Keys.Right);
            check(gameOffset159==5&&entries.Count(x=>x.id.StartsWith("game."))==3,"Avanzar hasta el último grupo de perfiles");
            Navigate(Keys.Left);check(gameOffset159==0,"Retroceder a la primera página con la cruceta");
            Navigate(Keys.Escape);check(page=="energy","B vuelve desde la biblioteca a energía");
            Reach159("scope",check);Navigate(Keys.Enter);Reach159("game."+library159[0].id,check);Navigate(Keys.Enter);
            check(page=="energy"&&IsRule159&&editDC159&&draft159.key==ConsoleLibrary80.Key(library159[0].id),"El perfil corresponde al juego elegido y la fuente actual");
            Reach159("watts",check);Navigate(Keys.Right);Navigate(Keys.Left);
            check(draft159.dcWatts==14&&draft159.acWatts==-1&&app.book115.rules.Length==0,"Modificar batería deja corriente y perfiles guardados intactos");
            Inspect(check,"energia-perfil159");
            for(int i=0;i<18;i++)Navigate(Keys.Right);
            check(draft159.dcWatts==25,"No superar la cota de batería");
            Reach159("scope",check);Navigate(Keys.Enter);
            check(prompt159!=""&&entries[selected].id=="cancel","Confirmar antes de cambiar de juego con ajustes pendientes");
            Navigate(Keys.Down);Navigate(Keys.Enter);
            check(page=="powerGames","Confirmación controlada para cambiar de juego");
            Reach159("base",check);Navigate(Keys.Enter);
            check(!IsRule159&&!dirty159,"Volver de un título a los ajustes globales");
            ReturnTile159(3,check);
            inGame=true;data156=new GameData156{title=library159[0].name,id=library159[0].id};
            Navigate(Keys.Enter);
            check(IsRule159&&draft159.key==ConsoleLibrary80.Key(library159[0].id),"Una partida ya identificada entra directamente en su perfil");
            board159=new Handheld159.State{model="PC"};winAC159=1;Populate("win");
            Inspect(check,"energia-en-partida159");
            ReturnTile159(3,check);
            check(!Visible&&!ending&&preview&&app.book115.rules.Length==0,"Las pruebas no muestran ventanas ni guardan perfiles");
        }
    }
}
