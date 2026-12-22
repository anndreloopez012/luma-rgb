using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

partial class Luz {
    internal static void CheckPadNavigation153(Action<bool,string> check){
        var pad=new PadGesture153();
        check(pad.Step(4096,0)==Keys.None&&pad.Step(4096,500)==Keys.None,"No aceptar A mantenido al volver");
        pad.Step(0,510);
        check(pad.Step(4096,520)==Keys.Enter&&pad.Step(4096,1400)==Keys.None&&pad.Step(4104,1440)==Keys.None,
            "Una sola activación por pulsación de A");
        pad.Reset();
        check(pad.Step(8192,1500)==Keys.None&&pad.Step(0,1550)==Keys.None&&pad.Step(8192,1600)==Keys.Escape,
            "Rearmar B solo después de soltar al cambiar el foco");
        pad.Step(0,1640);
        check(pad.Step(2,1700)==Keys.Down&&pad.Step(2,1910)==Keys.None&&pad.Step(2,2100)==Keys.Down&&
            pad.Step(2,2150)==Keys.None&&pad.Step(2,2270)==Keys.Down,"Solo repetir direcciones y respetar la pausa inicial");
        check(pad.Step(-1,2300)==Keys.None&&pad.Step(4096,2330)==Keys.None,"No activar al reconectar");
        check(PadMask153(0,12000,-17000,90,90)==0&&PadMask153(0,23000,-31999,0,0)==2&&
            PadMask153(4,0,31111,0,0)==4&&PadMask153(0,-32768,0,0,0)==4,"Zona neutra y prioridad de cruceta sobre palanca");
        pad.Step(0,2400);
        int[] input={32,32768,256,512,1024,2048,16384};
        Keys[] expected={Keys.Home,Keys.Y,Keys.PageUp,Keys.PageDown,Keys.BrowserBack,Keys.BrowserForward,Keys.X};
        for(int i=0;i<input.Length;i++){
            check(pad.Step(PadMask153(i!=4&&i!=5?input[i]:0,0,0,i==4?255:0,i==5?255:0),2500+i*100)==expected[i],"Atajo "+expected[i]);
            pad.Step(0,2560+i*100);
        }
        var grid=new[]{new Rectangle(5,5,400,120),new Rectangle(5,135,190,70),new Rectangle(215,135,190,70),
            new Rectangle(5,215,190,70),new Rectangle(215,215,190,70)};
        check(NextPad153(grid[2],grid,Keys.Down)==4&&NextPad153(grid[2],grid,Keys.Up)==0&&
            NextPad153(grid[2],grid,Keys.Left)==1&&NextPad153(grid[0],grid,Keys.Up)==-1,"Navegación espacial en filas de anchuras distintas");

        // Real off-screen controls with the inert test shell, no controller or tray.
        var links=Enumerable.Range(0,11).Select(i=>new Link115{group=0,name="Acceso "+i,detail="Descripción",words="buscar",open=()=>{}}).ToList();
        for(int i=1;i<shelves115.Length;i++)links.Add(new Link115{group=i,name="Grupo "+i,detail="Otro",words="",open=()=>{}});
        using(var host=new Luz(new Size(920,625)){ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,Location=new Point(-12000,-12000)})
        using(var page=new ExplorePage115(links.ToArray(),0))
        using(var board=new Form{ClientSize=new Size(884,540)}){
            host.standalone57=false;host.desktopTab=3;host.Show();Application.DoEvents();host.Refresh();
            Action<Keys> press=k=>{
                host.DispatchPad153(host.Front57==null?null:host.Front57.View,k);
                Application.DoEvents();host.Refresh();
            };
            press(Keys.PageDown);
            check(host.keys&&host.focus==0,"RB selecciona el inicio de la cabecera. Foco="+host.focus+", teclas="+host.keys+", botones="+host.hits.Count+", cabecera="+host.headerCount153+", activo="+host.ContainsFocus+", visible="+host.Visible+", modo="+host.WindowState+", tamaño="+host.ClientSize);
            Point cursor=host.PointToClient(host.lastPointer153);
            host.OnMouseMove(new MouseEventArgs(MouseButtons.None,0,cursor.X,cursor.Y,0));
            check(host.keys&&host.focus==0,"El ratón quieto conserva el foco del mando");
            host.OnMouseMove(new MouseEventArgs(MouseButtons.None,0,cursor.X+8,cursor.Y,0));
            check(!host.keys,"Mover el ratón devuelve el control al puntero");
            host.FocusHit153(0);
            press(Keys.Down);
            check(host.focus>=0&&host.hits[host.focus].Item1.Top>60,"Bajar desde la cabecera a la biblioteca");
            int count=0;
            var chamber=new Panel{Bounds=new Rectangle(25,35,365,200)};board.Controls.Add(chamber);
            var first=new StudioButton117(chamber,"Primero",2,5,120,45,()=>count++);
            new StudioButton117(chamber,"Inactivo",129,5,64,45,()=>count++){Enabled=false};
            var last=new StudioButton117(chamber,"Último",202,5,120,45,()=>count++);
            host.Page57(board,115);Application.DoEvents();host.Refresh();
            first.Focus();press(Keys.Right);
            check(last.Focused,"Mover el foco saltando botones deshabilitados");
            press(Keys.Enter);press(Keys.PageDown);
            check(host.ContainsFocus&&!board.ContainsFocus&&host.focus==0,"Un solo foco al pasar a la cabecera");
            press(Keys.Right);
            check(host.focus==1,"Mover el foco en la cabecera por encima de una página integrada");
            press(Keys.Down);
            check(board.ContainsFocus&&count==1,"Volver al contenido sin activaciones adicionales");
            host.Page57(page,MenuTab115);Application.DoEvents();host.Refresh();
            Func<string> current=()=>page.ActiveControl==null?"":page.ActiveControl.AccessibleName;
            check(current()=="Acceso 0","Menú listo sin teclado");
            press(Keys.Right);press(Keys.Down);press(Keys.Down);press(Keys.Down);
            check(current()=="Acceso 7","Moverse en la segunda columna");
            press(Keys.Down);
            check(page.page153==1&&current()=="Acceso 9","Cruzar una página conservando la columna");
            press(Keys.Down);
            check(current()=="Acceso 10","Última fila con una sola tarjeta");
            press(Keys.Up);press(Keys.Up);
            check(page.page153==0&&current()=="Acceso 6","Volver por el límite superior");
            press(Keys.BrowserForward);press(Keys.BrowserBack);
            check(page.page153==0&&current()=="Acceso 0","Gatillos cambian de página");
            press(Keys.PageUp);
            check(page.shelf==shelves115.Length-1&&current()=="Grupo "+page.shelf,"LB envuelve categorías");
            press(Keys.PageDown);press(Keys.Left);press(Keys.Down);press(Keys.Right);
            check(page.shelf==1&&current()=="Grupo 1","Entrar en categoría desde el carril lateral");
            page.FocusSearch();
            var search=(TextBox)page.ActiveControl;
            search.Text="buscar";press(Keys.Down);press(Keys.Right);
            check(current()=="Acceso 1","Recorrer resultados con mando");
            press(Keys.Escape);
            check(!page.IsDisposed&&search.TextLength==0&&current()=="Grupo 1","B limpia primero la búsqueda");
            press(Keys.Enter);
            check(page.action==links[11].open&&page.IsDisposed,"A abre la tarjeta enfocada");
            press(Keys.Escape);
            check(host.Front57==null,"B vuelve una sola página");
            host.DispatchPad153(board,Keys.Enter);
            check(count==1,"Ignorar entrada si la vista ya se cerró");
            press(Keys.Y);
            check(host.Front57!=null&&host.Front57.View is ExplorePage115,"Y abre Menú desde la biblioteca");
            press(Keys.X);
            check(host.Front57.View.ActiveControl.Text=="Q","X activa el teclado sin seleccionar una categoría");
            press(Keys.Y);
            check(host.Front57!=null,"Y descarta solo el teclado");
            press(Keys.Y);
            check(host.Front57==null,"Y cierra Menú");
            using(var module=new Form{ClientSize=new Size(884,540)})
            using(var bridge=new System.Windows.Forms.Integration.ElementHost{Dock=DockStyle.Fill}){
                var stack=new System.Windows.Controls.StackPanel();
                var a=new System.Windows.Controls.Button{Content="Primero",Height=40};
                var b=new System.Windows.Controls.Button{Content="Segundo",Height=40};
                int selected=0;
                a.Click+=(o,e)=>selected=1;b.Click+=(o,e)=>selected=2;
                stack.Children.Add(a);stack.Children.Add(b);bridge.Child=stack;module.Controls.Add(bridge);
                host.Page57(module,120);Application.DoEvents();host.Refresh();
                a.Focus();press(Keys.Down);press(Keys.Enter);
                check(b.IsKeyboardFocused&&selected==2,"Foco y acción dentro del módulo WPF incrustado");
                press(Keys.Escape);
                check(host.Front57==null,"B abandona el módulo integrado");
            }
        }
    }
}
