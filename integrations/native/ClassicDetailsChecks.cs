using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Keys=System.Windows.Forms.Keys;
using Game=NativeLibrary159.Entry;
using Award=NativeCommunity160.Item;

// In-memory fixtures for --check. No Window, preferences, account, network,
// store client or installation is required to exercise the controller flow.
internal sealed partial class ClassicDetails {
    internal void PreviewGame(){
        if(!Preview||game==null||art==null)throw new InvalidOperationException("Offline only");
        cover=art(game,"cover");wall=art(game,"background");logo=art(game,"logo");
        meta=ClassicMetadata.Read(game);
        Redraw();
    }

    internal static void Check(){
        var grid=new Grid{Width=1920,Height=1080};
        var order=new Luz.NativeOrder159();
        int calls=0,exits=0;
        string last="";
        var game=new Game("steam_321","Luma · Un viaje alrededor de la estrella azul","Steam","","",
            ()=>{throw new InvalidOperationException("Preview launched a game");}){token="321"};
        var remote=new Game(game.id,game.name,game.source,"","",null){token=game.token};
        var view=new ClassicDetails(grid,null,(entry,kind)=>{
            calls++;last=kind;
            if(kind=="favorite")order.Star(entry.id);
        },()=>exits++){Preview=true};
        Action<bool,string> verify=(ok,label)=>{if(!ok)throw new InvalidOperationException("Ficha WPF · "+label);};
        Action layout=()=>{
            grid.Measure(new Size(1920,1080));grid.Arrange(new Rect(0,0,1920,1080));grid.UpdateLayout();
        };
        view.Open(game,"game",order);
        view.meta=new ClassicMetadata{description=String.Join("\n\n",Enumerable.Repeat("Una descripción larga para comprobar la lectura con el mando.",12))};
        view.awards=new NativeCommunity160.Result{summary="Prueba local",total=6,unlocked=2,items=Enumerable.Range(0,6)
            .Select(i=>new Award{title="Explorador "+i,detail="Objetivo "+i,unlocked=i<2}).ToArray()};
        view.Draw(false);layout();view.Input(Keys.Down);layout();
        verify(view.scroll.VerticalOffset>0,"desplazamiento con la cruceta");
        var offset=view.scroll.VerticalOffset;
        view.Input(Keys.F9);layout();
        verify(view.scroll.VerticalOffset>offset,"palanca derecha hacia abajo");
        view.Input(Keys.F7);layout();
        verify(view.scroll.VerticalOffset==offset,"palanca derecha hacia arriba");
        view.Input(Keys.Right);layout();
        verify(view.current.at==1&&(string)view.dockButtons[1].Tag=="Current"&&view.scroll.VerticalOffset==offset,"foco sin perder la lectura");
        view.Input(Keys.Y);view.Input(Keys.X);
        verify(view.rows.Count==4,"solo pendientes");
        view.Input(Keys.Enter);
        verify(view.current.page=="medal","insignia ampliada");
        view.Input(Keys.Escape);
        verify(view.rows.Count==4,"mantener filtro al volver");
        view.Input(Keys.Escape);layout();
        verify(view.current.page=="game"&&view.scroll.VerticalOffset>0,"conservar la posición de lectura");
        view.Input(Keys.PageUp);verify(last=="previous","cambiar de juego");
        view.Input(Keys.X);verify(view.Starred,"marcar favorito");
        view.Input(Keys.Escape);verify(!view.Active&&exits==1,"volver a biblioteca");
        view.Open(remote,"install",order);view.Input(Keys.Enter);
        verify(view.current.page=="confirm","confirmación de instalación");
        view.Input(Keys.Enter);
        verify(view.current.page=="install"&&calls==2,"seleccionar Cancelar de entrada");
        view.Input(Keys.Enter);view.Input(Keys.Down);view.Input(Keys.Enter);
        verify(!view.Active&&last=="install-confirmed"&&calls==3,"una sola solicitud tras confirmar");
        view.Open(game,"guides",order);
        view.guides=new[]{new Luz.Community156{title="Ejemplo",id="1",author="Luma",summary="Prueba"}};
        view.Draw(false);view.Input(Keys.Enter);
        verify(view.current.page=="article","abrir guía");
        view.Input(Keys.Escape);view.Input(Keys.Escape);
        view.Open(null,"friends",order);
        view.social=new NativeCommunity160.Result{items=new[]{new Award{title="Discord",detail="Sin configurar"}}};
        view.Draw(false);layout();view.Input(Keys.Enter);
        verify(view.current.page=="friends"&&view.rows[0].run==null&&view.notice=="Sin configurar","Discord sin acción disponible");
        view.Input(Keys.Escape);
        verify(!view.Active,"abrir y cerrar Amigos sin juego");
        var tool=new Game("utility_431960","Herramienta","Steam","","",null){token="431960"};
        view.Open(tool,"install",order);view.Input(Keys.Enter);layout();
        verify(view.current.page=="options"&&calls==3,"herramienta sin instalación");
        view.Input(Keys.Escape);view.Input(Keys.Escape);
        view.Open(game,"game",order);view.Input(Keys.PageDown);
        verify(last=="next","RB");
        view.Open(remote,"game",order);layout();
        verify(view.current.at==0&&view.scroll.VerticalOffset==0&&view.trail.Count==0,"nueva ficha sin estado residual");
        view.Input(Keys.Escape);
        verify(ClassicMetadata.Plain("Texto<br/> &amp; <i>ejemplo</i>").Contains("& ejemplo"),"texto de tienda sin HTML");
    }
}
