using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Keys=System.Windows.Forms.Keys;

internal sealed partial class ClassicInstall {
    sealed class Choice {
        internal string name,detail,tag;
        internal Action invoke;
    }
    const string Mint="#65FFE0",Ice="#83D1FF",White="#F4FAFF",Soft="#B3C9DD",Ink="#06101B";
    readonly Grid layer=new Grid{Visibility=Visibility.Collapsed,Background=ColorOf("#B0030911")};
    readonly StackPanel list=new StackPanel(),summary=new StackPanel();
    readonly TextBlock title=Text("",57,White,true),source=Text("",24,Mint,true),count=Text("",23,Ice,true);
    readonly List<Choice> rows=new List<Choice>();
    string lastStamp="";
    readonly TextBlock controls=Text("",24,Soft,true);
    readonly Image cover=new Image{Stretch=Stretch.UniformToFill,Opacity=.25,IsHitTestVisible=false};
    static SolidColorBrush ColorOf(string color){return new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));}
    static TextBlock Text(string label,int size,string color,bool bold=false){
        return new TextBlock{Text=label,FontSize=size,Foreground=ColorOf(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
            VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};
    }
    static LinearGradientBrush Blend(string a,string b,double angle){
        return new LinearGradientBrush(ColorOf(a).Color,ColorOf(b).Color,angle);
    }
    static void At(Panel parent,FrameworkElement child,double x,double y,double width,double height){
        child.HorizontalAlignment=HorizontalAlignment.Left;child.VerticalAlignment=VerticalAlignment.Top;
        child.Width=width;child.Height=height;child.Margin=new Thickness(x,y,0,0);parent.Children.Add(child);
    }
    // Keep the original rounded tile as the entire hit target, and expose
    // InvokePattern to accessibility clients instead of a mouse-only Border.
    static Button CommandTile(Border tile,string name,string help,Action command){
        var template=new FrameworkElementFactory(typeof(ContentPresenter));
        var button=new Button{Cursor=Cursors.Hand,Focusable=false,Content=tile,
            Margin=tile.Margin,Template=new ControlTemplate(typeof(Button)){VisualTree=template}};
        tile.Margin=new Thickness(0);
        AutomationProperties.SetName(button,name);
        AutomationProperties.SetHelpText(button,help);
        button.Click+=delegate{if(button.IsVisible)command();};
        return button;
    }
    void Build(Grid host){
        Panel.SetZIndex(layer,5000);
        host.Children.Add(layer);
        var panel=new Grid{Width=1616,Height=896};
        panel.Children.Add(new Border{CornerRadius=new CornerRadius(38),BorderThickness=new Thickness(1),BorderBrush=ColorOf("#395265"),
            Background=Blend("#142C3D","#060D17",42)});
        layer.Children.Add(panel);
        var wash=new Grid{Width=1616,Height=896,Clip=new RectangleGeometry(new Rect(0,0,1616,896),38,38),
            IsHitTestVisible=false};
        wash.Children.Add(cover);
        wash.Children.Add(new Border{Background=Blend("#C9060D17","#35061421",310)});
        panel.Children.Add(wash);
        At(panel,source,74,50,1136,42);At(panel,title,71,88,1190,88);At(panel,count,1249,116,110,42);
        var close=new Border{CornerRadius=new CornerRadius(36),Background=ColorOf("#25475D"),
            Child=new TextBlock{Text=Skin62.Button("B")+"   Volver",FontSize=25,FontWeight=FontWeights.SemiBold,
                Foreground=ColorOf(White),VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center}};
        At(panel,CommandTile(close,"Volver","Cerrar este panel",Back),1355,92,186,66);
        At(panel,new Border{Background=ColorOf("#345064")},74,196,1468,1);
        At(panel,summary,74,260,434,509);
        At(panel,list,560,222,982,538);
        At(panel,new Border{Background=ColorOf("#345064")},74,778,1468,1);
        At(panel,controls,78,813,1470,45);
        layer.PreviewMouseWheel+=(s,e)=>{Move(e.Delta<0?1:-1);e.Handled=true;};
    }
    void Summary(string kicker,string main,string description,int percent=-1){
        summary.Children.Clear();
        summary.Children.Add(Text(kicker,22,Mint,true));
        var headline=Text(main,43,White,true);headline.Margin=new Thickness(0,18,0,8);
        headline.TextWrapping=TextWrapping.Wrap;headline.MaxHeight=124;summary.Children.Add(headline);
        if(percent>=0){
            var track=new Grid{Height=9,Margin=new Thickness(0,24,0,18)};
            track.Children.Add(new Border{CornerRadius=new CornerRadius(5),Background=ColorOf("#345064")});
            track.Children.Add(new Border{CornerRadius=new CornerRadius(5),Background=Blend(Mint,Ice,0),
                Width=434*Math.Min(100,percent)/100d,HorizontalAlignment=HorizontalAlignment.Left});
            summary.Children.Add(track);
        }
        var line=Text(description,24,Soft);line.Margin=new Thickness(0,12,0,0);line.TextWrapping=TextWrapping.Wrap;
        line.MaxHeight=266;line.ToolTip=description;summary.Children.Add(line);
    }
    void Row(string a,string b,string c,Action run){rows.Add(new Choice{name=a,detail=b,tag=c,invoke=run});}
    void Paint(bool appear){
        if(!Active)return;
        layer.Visibility=Visibility.Visible;
        rows.Clear();
        source.Text="L U M A     /     "+(game==null?"BIBLIOTECA":game.source.ToUpperInvariant());
        title.Text=game==null?"Descargas":game.name;title.ToolTip=title.Text;
        if(page=="desk"){
            int active=receipts.Count(x=>x.busy);
            Summary("AHORA",active==0?"Sin solicitudes activas":active==1?"Una solicitud activa":active+" solicitudes activas",
                "El registro distingue una solicitud de una descarga confirmada. Gestiona la pausa o cancelación de clientes externos en su propia tienda.");
            foreach(var item in receipts){
                var r=item;
                bool stop=r.job!=null&&r.job.CanCancel;
                Row(r.game.name,r.game.source+"   ·   "+r.text,stop?"Ver   ·   "+r.Status:r.Status,()=>{
                    selected=r;Show("receipt",0);
                });
            }
            if(browse!=null)Row("Por instalar","Explorar los títulos de tu biblioteca","Ver",()=>{Close();browse();});
            Row("Comprobar instalaciones","Actualizar los juegos detectados en este equipo","Actualizar",()=>{Close();refresh();});
            Row("Recuperar biblioteca","Listas de Steam y Xbox y fichas de Epic","Abrir",()=>Lists176(0));
        }else if(page.StartsWith("catalog",StringComparison.Ordinal)){
            CatalogScreen176();
        }else if(page=="receipt"){
            title.Text=selected.game.name;title.ToolTip=title.Text;
            Summary(selected.game.source.ToUpperInvariant(),selected.Status,selected.text,selected.percent);
            Row("Volver a Descargas","Consultar todas las solicitudes","Volver",Downloads);
            if(selected.job!=null&&selected.job.CanCancel)Row("Cancelar descarga","Detener solo esta transferencia de Legendary","Revisar",()=>Show("cancel",0));
            if(selected.state==State.Unknown&&selected.job==null){
                var pending=selected;
                Row("Retomar seguimiento","Consultar el estado sin solicitar otra descarga","Comprobar",()=>TrackAgain(pending));
            }
            if(selected.requested183>0&&selected.job==null&&(selected.tracked||selected.state==State.Unknown)){
                var observed=selected;
                Row("Dejar de seguir","La descarga seguirá en la tienda","Retirar",()=>Forget183(observed));
            }
            if(!selected.busy)Row("Comprobar instalaciones","Volver a detectar los juegos locales","Actualizar",()=>{Close();refresh();});
        }else if(page=="read"){
            Summary("ALMACENAMIENTO","Comprobando…","Revisando unidades, bibliotecas locales y datos de instalación disponibles.");
            Row("Volver","Cancelar la consulta sin enviar solicitudes","Atrás",Back);
        }else if(page=="cancel"){
            Summary("DESCARGAS","¿Cancelar?",selected.game.name+"\nSe detendrá la transferencia de Luma. Se conservarán los archivos parciales.");
            Row("Seguir descargando","Volver al registro","Volver",Downloads);
            if(selected.job.CanCancel)Row("Cancelar descarga","Solo esta transferencia de Legendary","Detener",()=>{
                if(!selected.job.Cancel())notice("La transferencia ya no se puede detener desde Luma.");
                Downloads();
            });
        }else if(page=="direct"||page=="official"||page=="windows"){
            bool direct=page=="direct",windows=page=="windows";
            Summary("CONFIRMAR",direct?plan.installed?"Añadir juego":"Instalar juego base":windows?"Microsoft Store":game.source,
                direct?plan.title+"\n"+Path.Combine(plan.installed?plan.parent:folder,plan.app)+
                    (plan.installed?"":"\nDescarga de "+Size(plan.bytes)+" sin contenido adicional."):
                windows?"Windows comprobará la licencia y usará el destino de aplicaciones configurado.":"La tienda oficial comprobará tu cuenta. Confirma la ubicación en el cliente.");
            Row("Cancelar","Regresar sin iniciar la solicitud","Volver",Back);
            Row(direct?plan.installed?"Registrar en Luma":"Instalar con Legendary":windows?"Solicitar descarga":"Abrir "+game.source,
                game.name,"Confirmar",()=>{if(direct)Submit();else Confirmed(game,windows);});
        }else if(page=="folders"){
            var d=disks[drive];
            Summary("NUEVA UBICACIÓN",d.Letter+"   ·   "+Size(d.free),browsing);
            if(Allowed(browsing,d.root))Row("Elegir esta carpeta",Path.Combine(browsing,game.token),"Usar",()=>{folder=browsing;Show("location",1);});
            if(!CI.Equals(browsing,d.root))Row("Subir un nivel",browsing,"↑",Up);
            foreach(var path in dirs){var p=path;Row(Path.GetFileName(path),p,"Explorar",()=>Browse(p));}
            Row("Conservar ruta anterior",folder,"Volver",Back);
        }else{
            var disk=disks.Length==0?null:disks[drive];
            bool epic=game.source=="Epic";
            bool direct=plan!=null&&!EpicBusy();
            if(disk!=null){
                int available=disk.total<=0?0:(int)(disk.free*100d/disk.total);
                string note="Libres de "+Size(disk.total)+".";
                if(direct)note+=plan.installed?"\nCopia previa de Legendary.":"\nNecesitas "+Size(plan.size)+" y 1 GiB de reserva. Descarga de "+Size(plan.bytes)+"."+(Enough(disk.free,plan.size)?"":"\nSelecciona una unidad con más espacio.");
                else note+="\n"+(info!=""?info:NativeStores160.Describe(game));
                Summary("DISCO "+disk.Letter,Size(disk.free),note,available);
                if(!direct||!plan.installed)Row((direct?"Unidad ":"Consultar unidad ")+disk.Letter,disk.known??"Sin biblioteca registrada",disks.Length>1?"←  "+(drive+1)+" / "+disks.Length+"  →":"Local",
                    ()=>{SelectDisk(1);Paint(false);});
                if(direct&&!plan.installed){
                    Row("Carpeta del juego",Path.Combine(folder,plan.app),"Cambiar",()=>Browse(disk.root));
                    if(Enough(disk.free,plan.size))Row("Instalar juego base",plan.title,Size(plan.bytes),()=>Show("direct",0));
                }
            }else Summary("ALMACENAMIENTO","Sin discos fijos",info);
            if(direct&&plan.installed)Row("Añadir copia verificada",Path.Combine(plan.parent,plan.app),"Registrar",()=>Show("direct",0));
            if(NativeStores160.CanInstall(game)){
                Row("Continuar en "+game.source,"El cliente oficial confirma el destino final","Abrir",()=>Show("official",0));
                if(game.source=="Xbox")Row("Instalar desde Windows","Utiliza la unidad configurada para aplicaciones","Revisar",()=>Show("windows",0));
            }
            if(epic&&!direct)Row("Volver a comprobar","Verificar la edición y la sesión de Legendary","Revisar",()=>Open(game));
            if(rows.Count==0)Row("Volver","No hay una solicitud disponible","Atrás",Back);
        }
        Render();
        if(appear&&SystemParameters.ClientAreaAnimation&&!SystemParameters.HighContrast)
            layer.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.25,1,TimeSpan.FromMilliseconds(168)){DecelerationRatio=.74,FillBehavior=FillBehavior.Stop});
    }
    void Render(){
        cursor=Math.Max(0,Math.Min(rows.Count-1,cursor));first=cursor/5*5;
        count.Text=(cursor+1)+" / "+rows.Count;list.Children.Clear();
        bool choice=page=="location"&&disks.Length>1&&(plan==null||!plan.installed);
        controls.Text=savingList?"Guardando la lista local…":
            (rows.Count>1?"↑ ↓   Seleccionar          ":"")+(choice?"← →   Unidad          ":"")+
            Skin62.Button("A")+"   Elegir          "+Skin62.Button("B")+"   Volver"+
            (rows.Count>5?"          "+Skin62.Button("LB")+" / "+Skin62.Button("RB")+"   Página":"");
        if(page=="catalog-items"&&exchange185!=null&&cursor>0){
            var chosen=exchange185.cards[cursor-1];
            Summary(chosen.source.ToUpperInvariant(),"Ficha portátil",chosen.name+"\n\nLa tienda comprobará la licencia al instalar.");
        }else if(page=="catalog-items"&&previous184!=null&&cursor>0){
            var chosen=previous184.cards[cursor-1];
            Summary(chosen.source.ToUpperInvariant(),"Ficha de Luma",chosen.name+"\n\nLa tienda comprobará la licencia al instalar.");
        }else if(page=="catalog-items"&&listReview!=null&&cursor>0){
            var chosen=listReview.additions[cursor-1];
            Summary(listReview.Store.ToUpperInvariant()+"   ·   "+chosen.token,"Ficha verificada",chosen.name+"\n\nSe confirmó el título en el catálogo para Windows.");
        }else if(page=="catalog-items")Summary("LISTA LOCAL","Nuevas fichas","Recorre la lista para ver cada título. Vuelve al resumen para confirmar o cancelar.");
        for(int i=first;i<Math.Min(rows.Count,first+5);i++){
            int n=i;var row=rows[n];bool on=n==cursor;
            var grid=new Grid{Margin=new Thickness(24,0,24,0)};
            var outer=new Border{Height=96,CornerRadius=new CornerRadius(22),Child=grid,Margin=new Thickness(0,0,0,11),
                Background=on?(Brush)Blend(Mint,Ice,12):ColorOf("#183147")};
            grid.ColumnDefinitions.Add(new ColumnDefinition());grid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
            var stack=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,16,0)};
            stack.Children.Add(Text(row.name,28,on?Ink:White,true));stack.Children.Add(Text(row.detail,21,on?"#143A49":Soft));
            var label=Text(row.tag,23,on?Ink:Mint,true);Grid.SetColumn(label,1);
            grid.Children.Add(stack);grid.Children.Add(label);outer.ToolTip=row.detail;
            list.Children.Add(CommandTile(outer,row.name,row.detail+" · "+row.tag,()=>{cursor=n;row.invoke();}));
        }
    }
    void Back(){
        if(savingList)return;
        if(page=="catalog"){Downloads();return;}
        if(page=="catalog-xbox"){Lists176(2);return;}
        if(listChoice==2&&(page=="catalog-review"||page=="catalog-wait")){XboxSources188(xboxPicker188?0:1);return;}
        if(page=="catalog-epic-detail"){cover.Source=null;Show("catalog-epic",epicAt178);return;}
        if(page=="catalog-epic"){epic178=null;Lists176(5);return;}
        if(BackExport186())return;
        if(page=="catalog-review"&&BackReconcile183())return;
        if(page=="catalog-items"){Show("catalog-review",1);return;}
        if(page=="catalog-wait"||page=="catalog-review"){Lists176(listChoice);return;}
        if(page=="read"&&browsing!=null){++version;Show("location",1);return;}
        if(page=="direct"||page=="official"||page=="windows"||page=="folders"){Show("location",0);return;}
        if(page=="cancel"){Show("receipt",0);return;}
        if(page=="receipt"){Downloads();return;}
        Close();
    }
    void Move(int delta){
        if(!Active||rows.Count==0)return;
        cursor=Math.Max(0,Math.Min(rows.Count-1,cursor+delta));Render();
    }
    internal void Input(Keys key){
        if(!Active)return;
        if(key==Keys.Escape||key==Keys.Back){Back();return;}
        if(key==Keys.Down||key==Keys.Up){Move(key==Keys.Down?1:-1);return;}
        if(key==Keys.PageDown||key==Keys.PageUp){Move(key==Keys.PageDown?5:-5);return;}
        if(page=="location"&&disks.Length>0&&(plan==null||!plan.installed)&&(key==Keys.Left||key==Keys.Right)){
            SelectDisk(key==Keys.Right?1:-1);cursor=0;Paint(false);return;
        }
        if(key==Keys.Enter&&cursor>=0&&cursor<rows.Count)rows[cursor].invoke();
    }
}
