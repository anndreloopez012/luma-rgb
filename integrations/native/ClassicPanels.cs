using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Game=NativeLibrary159.Entry;
using Keys=System.Windows.Forms.Keys;

internal sealed partial class ClassicHost {
    ClassicMusic music;
    ClassicStore store;
    Grid overlay;
    bool readOnly,toolOpen;
    bool anyPanel{get{return toolOpen||music.Active||store.Active||installs.Active;}}
    readonly List<Button> tools=new List<Button>();
    readonly List<Action> commands=new List<Action>();
    readonly List<string> log=new List<string>();
    int focus;
    string menu="";
    int sceneRow=-1;
    StackPanel choices;
    ScrollViewer align;
    void InitPanels(){
        overlay=Part<Grid>("Tools");
        music=new ClassicMusic(Part<Grid>("Music"),Return,s=>surface.Resources["LumaMusicLabel"]=s??"",Home,test);
        store=new ClassicStore(Part<Grid>("Store"),(entry,action)=>{store.Close();Pick(entry,action);},Return,test);
        store.PosterSaved181=(entry,image)=>{
            if(disposed)return;
            covers[entry.id]=image;
            if(grid.Active)grid.Refresh();
            if(visible.Take(10).Contains(entry))Cards();
        };
        overlay.PreviewMouseWheel+=delegate(object s,System.Windows.Input.MouseWheelEventArgs e){if(seats175==null||!seats175.testing)MoveTool(focus-Math.Sign(e.Delta));e.Handled=true;};
    }
    static SolidColorBrush Ink(string value){return (SolidColorBrush)new BrushConverter().ConvertFromString(value);}
    void Row(string title,Action run){
        int index=tools.Count;
        var btn=new Button{Content=new TextBlock{Text=title,TextWrapping=TextWrapping.Wrap,FontSize=26,FontWeight=FontWeights.SemiBold},
            HorizontalContentAlignment=HorizontalAlignment.Left,Padding=new Thickness(24,13,22,13),MinHeight=62,BorderThickness=new Thickness(0),
            Margin=new Thickness(0,2,0,2),Cursor=System.Windows.Input.Cursors.Hand,Focusable=false};
        System.Windows.Automation.AutomationProperties.SetName(btn,title);
        var border=new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.CornerRadiusProperty,new CornerRadius(13));
        border.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Button.BackgroundProperty));
        border.SetValue(Border.PaddingProperty,new TemplateBindingExtension(Button.PaddingProperty));
        var content=new FrameworkElementFactory(typeof(ContentPresenter));
        content.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);border.AppendChild(content);
        btn.Template=new ControlTemplate(typeof(Button)){VisualTree=border};
        btn.Click+=delegate{MoveTool(index);run();};
        btn.MouseMove+=delegate{if(index!=focus)MoveTool(index);};
        tools.Add(btn);commands.Add(run);choices.Children.Add(btn);
    }
    long confirmSeat181;
    void MoveTool(int n,long seat=0){
        if(!toolOpen||tools.Count==0)return;
        focus=(n+tools.Count)%tools.Count;
        confirmSeat181=menu=="finish"&&focus==1?seat:0;
        for(int i=0;i<tools.Count;i++){
            tools[i].Background=Ink(i==focus?"#5AF2ED":"#00172738");
            tools[i].Foreground=Ink(i==focus?"#071423":"#EDF5FC");
        }
        tools[focus].BringIntoView();
        if(menu=="continue")ContinuePreview();
    }
    void HideTools(){
        seats175=null;
        toolOpen=false;overlay.Visibility=Visibility.Collapsed;commands.Clear();tools.Clear();overlay.Children.Clear();
    }
    void ClosePanel(){HideTools();Return();}
    void Tools(string page){
        var game=details.Active?target:grid.Active?grid.Current:chosen;
        HideTools();
        if(page=="downloads"){installs.Downloads();Motion();return;}
        if(page=="music"&&game!=null){music.Open(game);Motion();return;}
        if(page=="store"){store.Open(game,all);Motion();return;}
        if(page=="game"&&game==null){if(!grid.Active)Gallery(false);return;}
        if(page=="music")page="menu";
        menu=page;sceneRow=-1;toolOpen=true;Motion();
        overlay.Visibility=Visibility.Visible;overlay.Background=Ink("#87020812");
        var area=new DockPanel{Margin=new Thickness(42,62,42,48)};
        var plate=new Border{Width=546,HorizontalAlignment=page=="quick"?HorizontalAlignment.Right:HorizontalAlignment.Left,Child=area,
            Background=new LinearGradientBrush(Color.FromArgb(253,15,34,48),Color.FromArgb(252,7,15,26),90)};
        overlay.Children.Add(plate);
        string title=page=="finish"&&asking179!=null?"¿Cerrar "+asking179.game.name+"?":page=="quick"?"Ajustes rápidos":page=="alerts"?"Notificaciones":
            page=="menu"?"L U M A":page=="avatars"?"Elige tu avatar":page=="modules"?"Consolas y streaming":page=="players"?"Jugadores":page=="energy"?"Energía":page=="game"?game.name:page=="filter"?"Filtrar biblioteca":"Colecciones";
        var heading=new TextBlock{Text=title,FontSize=36,FontWeight=FontWeights.Bold,TextWrapping=TextWrapping.Wrap,MaxHeight=142,
            TextTrimming=TextTrimming.CharacterEllipsis,Foreground=Ink("#F2FCFF"),Margin=new Thickness(20,0,0,28)};
        var legend=new TextBlock{Text=Skin62.Button("A")+"   Elegir          "+Skin62.Button("B")+"   Volver",
            FontWeight=FontWeights.SemiBold,FontSize=21,Foreground=Ink("#71EEE1"),Margin=new Thickness(20,18,0,0)};
        DockPanel.SetDock(heading,Dock.Top);DockPanel.SetDock(legend,Dock.Bottom);
        area.Children.Add(heading);area.Children.Add(legend);
        choices=new StackPanel();
        align=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Hidden,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Content=choices,Focusable=false};
        area.Children.Add(align);
        Rows179(page);
        if(page=="finish"){ /* Only the two explicit choices above. */ }
        else if(page=="menu"){
            Row("Inicio",()=>{ClosePanel();Category(0);});
            Row("Continuar jugando",ContinuePage);
            Row("Biblioteca",()=>OpenGrid(Collection("Todos"),0,"Todos",false));
            Row("Buscar",()=>OpenGrid(Collection("Todos"),0,"Todos",true));
            Row("Colecciones inteligentes",()=>OpenSmart());
            Row("Consolas y streaming",()=>Tools("modules"));
            Row("Tienda",()=>Tools("store"));
            Row("Amigos",()=>{ClosePanel();Pick(game,"friends");});
            Row("Descargas",()=>Tools("downloads"));
            Row("Jugadores",()=>Tools("players"));
            Row("Ajustes rápidos",()=>Tools("quick"));
            Row("Volver al escritorio",()=>{if(test){ClosePanel();return;}Window.GetWindow(surface).Close();});
        }else if(page=="modules"){
            ModuleRows();
        }else if(page=="players"||page=="avatars"){
            PlayerList(page=="avatars");
        }else if(page=="filter"||page=="collections"){
            foreach(var k in new[]{"Todos"}.Concat(groups).Concat(new[]{"Por instalar"})){
                string tab=k;var selection=Collection(k);int idx=Array.IndexOf(groups,tab);
                Row(tab+"   ·   "+selection.Length,()=>{
                    if(page=="collections"&&idx>=0){ClosePanel();Category(idx);}
                    else OpenGrid(selection,0,tab,false);
                });
            }
            if(page=="collections"){Row("Continuar jugando",ContinuePage);Row("Colecciones inteligentes",()=>OpenSmart());}
        }else if(page=="game"){
            if(!ClassicArchive.Info(game)&&!pending)Row(game.start!=null?"Jugar":"Instalar",()=>{ClosePanel();Pick(game,"play");});
            Row("Ver ficha",()=>{ClosePanel();Pick(game,"details");});
            Row("Ver logros",()=>{ClosePanel();Pick(game,"awards");});
            Row(order.favorites.Contains(game.id)?"Quitar de Favoritos":"Añadir a Favoritos",()=>{ClosePanel();Favorite(game);});
            if(!ClassicArchive.Info(game))Row("Estado y multijugador",()=>OpenSmartGame(game));
            if(ClassicRemote.Streamed(game))RemoteControllersRow(game);
            if(game.start!=null&&openSaves!=null&&(game.source=="Epic"||game.source=="GOG"))
                Row("Partidas portátiles",()=>{ClosePanel();openSaves(game);});
            if(game.source=="Steam")Row("Guías",()=>{ClosePanel();Pick(game,"guides");});
            Row("Música",()=>Tools("music"));Row("Tienda",()=>Tools("store"));
            if(game.start!=null)Row("Energía por juego",()=>Tools("energy"));
        }else if(page=="alerts"){
            Part<System.Windows.Controls.Button>("Notifications").Tag=false;
            foreach(var s in log.AsEnumerable().Reverse().Take(12))Row(s,ClosePanel);
            if(log.Count==0)Row("No hay avisos pendientes",ClosePanel);
        }else if(page=="energy"&&game!=null){
            var labels=new[]{"Conservar energía de Windows","Ahorro de energía","Equilibrado","Rendimiento"};
            int selected=PowerMode(game);
            for(int i=0;i<labels.Length;i++){int value=i-1;Row(labels[i]+(value==selected?"   ·   Activo":""),()=>{ClosePanel();PowerMode(game,value);});}
        }else{
            var names=Equals(surface.Resources["LumaCategoryMode"],"Nombres");
            Row("Categorías   ·   "+(names?"Nombres":"Iconos"),()=>{
                prefs.labels=!names;
                if(!SaveProfiles()){prefs.labels=names;ClosePanel();Announce("No se pudo guardar la vista.");return;}
                surface.Resources["LumaCategoryMode"]=names?"Iconos":"Nombres";
                categories.Children.Clear();Category(group);ClosePanel();
            });
            Row("Jugadores",()=>Tools("players"));
            if(game!=null)Row("Música",()=>Tools("music"));
            if(game!=null&&game.start!=null)Row("Energía por juego",()=>Tools("energy"));
            sceneRow=tools.Count;Row("Fondo   ·   "+sky.SceneName,()=>Scene(1));
            Row(sky.Always?"Paisaje siempre":"Priorizar el fondo del juego",()=>Scene(0));
            Row("Introducción   ·   "+new[]{"Cine","Aurora","Omitir"}[IntroChoice()],()=>ChangeIntro(false));
            if(openSide!=null)Row("Luz ambiental   ·   "+(sky.Lamp?"Activada":"Desactivada"),()=>ChangeIntro(true));
            Row("Luces, sonido y mando",OpenQuickHub);
            Row("Actualizar biblioteca",()=>{ClosePanel();Refresh();});
            Row("Añadir juego local",()=>{ClosePanel();AddLocal();});
        }
        overlay.MouseLeftButtonDown-=Outside;overlay.MouseLeftButtonDown+=Outside;
        MoveTool(0);
        if(!test&&SystemParameters.ClientAreaAnimation&&!SystemParameters.HighContrast){
            var shift=new TranslateTransform();plate.RenderTransform=shift;
            shift.BeginAnimation(TranslateTransform.XProperty,new DoubleAnimation(page=="quick"?98:-98,0,TimeSpan.FromMilliseconds(195)){
                EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop});
        }
    }
    void Outside(object sender,System.Windows.Input.MouseButtonEventArgs e){if(e.OriginalSource==overlay)ClosePanel();}
    void Scene(int step){
        int n=focus;
        if(test)return;
        bool ok=step==0?sky.ToggleAlways():sky.Cycle(step);
        if(!ok){ClosePanel();Announce("No se pudo guardar el paisaje.");return;}
        Tools("quick");MoveTool(n);
    }
    void OpenQuickHub(){
        if(test)return;
        ClosePanel();
        try{
            if(openSide!=null){openSide(true);return;}
            using(var panel=System.Threading.EventWaitHandle.OpenExisting(@"Local\Luma.Panels154.Quick",System.Security.AccessControl.EventWaitHandleRights.Modify)){
                if(panel.Set())return;
            }
        }catch(Exception){}
        Announce("Abre Luma Hub para acceder a los dispositivos.");
    }
    void ToolInput(Keys key,long seat,bool clean){
        if(menu=="finish"){
            if(key==Keys.Escape||key==Keys.Back||key==Keys.Left)Back179();
            else if(key==Keys.Up||key==Keys.Down)MoveTool(focus+1,seat);
            else if(key==Keys.Enter&&focus<commands.Count){
                if(focus==1&&(seat!=confirmSeat181||!clean)){
                    Announce("Suelta la cruceta y confirma con el mismo mando.");
                    return;
                }
                commands[focus]();
            }
            return;
        }
        if(key==Keys.X&&(menu=="menu"||menu=="quick")&&playing179!=null){Ask179(playing179);return;}
        if(menu=="continue"&&(key==Keys.Escape||key==Keys.Back)){
            Tools(resumeFrom);MoveTool(resumeSlot);return;
        }
        if(SmartInput(key))return;
        if(menu=="quick"&&(key==Keys.Left||key==Keys.Right)&&focus==sceneRow){Scene(key==Keys.Left?-1:1);return;}
        if(key==Keys.Escape||key==Keys.Back){if(menu=="avatars"){Tools("players");MoveTool(player);return;}ClosePanel();return;}
        if(key==Keys.Up||key==Keys.Down)MoveTool(focus+(key==Keys.Up?-1:1));
        else if(key==Keys.Enter&&focus<commands.Count)commands[focus]();
        else if(key==Keys.PageUp||key==Keys.PageDown)Tools(menu=="quick"?"menu":"quick");
    }
}
