using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Game=NativeLibrary159.Entry;
using Keys=System.Windows.Forms.Keys;

internal sealed partial class ClassicHost {
    static readonly string[] SmartTints={"#5AF2ED","#82C8FF","#C8A4FF","#FFD36F"};
    static readonly string[] SmartIcons={"\uE716","\uE774","\uE823","\uE735"};
    static readonly string[] SmartNotes={
        "Jueguen juntos en la misma pantalla.",
        "Partidas con otros jugadores, en línea o en el mismo equipo.",
        "Juegos por estrenar y títulos que marcaste para después.",
        "Tu lista de juegos completados. Los logros se cuentan aparte."
    };
    static readonly string[] SmartModes={"Sin clasificar","Un jugador","Multijugador","Cooperativo local"};
    Game smartGame;
    string smartOrigin;
    int smartAnchor,smartSlot,smartGameAnchor;
    bool smartGrid;
    StackPanel smartPreview;
    TextBlock smartFooter;
    string smartHint;
    static TextBlock SmartText(string text,double size,string tone,bool bold=false){
        return new TextBlock{Text=text,FontSize=size,TextWrapping=TextWrapping.Wrap,Foreground=Ink(tone),
            FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal};
    }
    void SmartPage(string key,string title,string hint){
        HideTools();menu=key;toolOpen=true;Motion();
        overlay.Visibility=Visibility.Visible;overlay.Background=Ink("#CD030914");
        var frame=new DockPanel{Margin=new Thickness(68,55,68,49)};
        var plate=new Border{Width=1412,Height=810,CornerRadius=new CornerRadius(32),Child=frame,
            BorderThickness=new Thickness(1),BorderBrush=Ink("#385C70"),
            Background=new LinearGradientBrush(Color.FromRgb(15,34,48),Color.FromRgb(7,15,26),64)};
        overlay.Children.Add(plate);
        var top=new StackPanel{Margin=new Thickness(0,0,0,38)};
        int avatar=prefs.avatars[player];
        top.Children.Add(SmartText("J"+(player+1)+"    /    "+Worlds[avatar],22,Tints[avatar],true));
        top.Children.Add(SmartText(title,45,"#F2FCFF",true));
        var footer=SmartText(Skin62.Button("A")+"   "+hint+"          "+Skin62.Button("B")+"   Volver",22,"#71EEE1",true);
        smartFooter=footer;smartHint=footer.Text;
        footer.Margin=new Thickness(0,24,0,0);
        DockPanel.SetDock(top,Dock.Top);DockPanel.SetDock(footer,Dock.Bottom);
        frame.Children.Add(top);frame.Children.Add(footer);
        choices=new StackPanel();
        align=new ScrollViewer{Width=636,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,
            Content=choices,Focusable=false};
        DockPanel.SetDock(align,Dock.Left);frame.Children.Add(align);
        smartPreview=new StackPanel();
        frame.Children.Add(new Border{BorderThickness=new Thickness(1,0,0,0),BorderBrush=Ink("#395466"),
            Margin=new Thickness(51,0,0,0),Padding=new Thickness(59,0,0,0),Child=smartPreview});
        overlay.MouseLeftButtonDown-=Outside;overlay.MouseLeftButtonDown+=Outside;
        if(!test&&SystemParameters.ClientAreaAnimation&&!SystemParameters.HighContrast){
            plate.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.4,1,TimeSpan.FromMilliseconds(140)){FillBehavior=FillBehavior.Stop});
        }
    }
    void OpenSmart(){
        smartOrigin=menu;smartAnchor=focus;
        DrawSmart(0);
    }
    int[] smartTotals=new int[4],smartReady=new int[4];
    void DrawSmart(int slot){
        SmartPage("smart","Colecciones inteligentes","Ver juegos");
        for(int i=0;i<4;i++){
            int index=i;
            var matches=all.Where(g=>SmartMatch(g,index)).ToArray();
            smartTotals[i]=matches.Length;
            smartReady[i]=matches.Count(g=>g.start!=null);
            Row(SmartTitles[i],()=>{
                smartSlot=index;smartGrid=true;
                string label=SmartTitles[index];
                OpenGrid(SmartCollection(label),0,label,false);
            });
            var row=tools.Last();
            row.MinHeight=102;
            var title=(TextBlock)row.Content;row.Content=null;
            var body=new DockPanel();
            var icon=new TextBlock{Text=SmartIcons[index],FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=30,
                VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,20,0)};
            var count=new TextBlock{Text=matches.Length+" "+(matches.Length==1?"juego":"juegos"),FontSize=21,Opacity=.82,
                VerticalAlignment=VerticalAlignment.Center};
            DockPanel.SetDock(icon,Dock.Left);DockPanel.SetDock(count,Dock.Right);
            body.Children.Add(icon);body.Children.Add(count);body.Children.Add(title);row.Content=body;
            row.MouseMove+=delegate{if(toolOpen&&menu=="smart"&&focus==index)SmartSpotlight();};
        }
        smartSlot=-1;MoveTool(slot);SmartSpotlight();
    }
    void SmartSpotlight(){
        if(focus==smartSlot)return;
        int i=smartSlot=focus,ready=smartReady[i],total=smartTotals[i];
        string tint=SmartTints[i];
        smartPreview.Children.Clear();
        smartPreview.Children.Add(SmartText("COLECCIÓN    /    0"+(i+1),22,tint,true));
        var halo=new Grid{Width=173,Height=151,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,10,0,7)};
        halo.Children.Add(new System.Windows.Shapes.Ellipse{Fill=new RadialGradientBrush(Ink("#46"+tint.Substring(1)).Color,Colors.Transparent)});
        for(int j=0;j<2;j++)halo.Children.Add(new System.Windows.Shapes.Ellipse{Width=159,Height=81+31*j,Stroke=Ink(tint),StrokeThickness=1.6,
            Opacity=.46,RenderTransformOrigin=new Point(.5,.5),RenderTransform=new RotateTransform(-27+j*57)});
        halo.Children.Add(new TextBlock{Text=SmartIcons[i],FontSize=56,FontFamily=new FontFamily("Segoe MDL2 Assets"),
            HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Foreground=Ink(tint)});
        smartPreview.Children.Add(halo);
        smartPreview.Children.Add(SmartText(SmartTitles[i],41,"#F2FCFF",true));
        smartPreview.Children.Add(SmartText(ready+(ready==1?" disponible":" disponibles")+" de "+total,26,tint,true));
        var meter=new Grid{Height=7,Background=Ink("#294050"),Margin=new Thickness(0,18,0,19)};
        meter.Children.Add(new Border{Background=Ink(tint),RenderTransform=new ScaleTransform(total==0?0:ready/(double)total,1)});
        smartPreview.Children.Add(meter);
        smartPreview.Children.Add(SmartText(SmartNotes[i],24,"#EDF5FC"));
        var note=SmartText(SmartPlayer()==null?"No se pudo leer tu perfil. Tus marcas están protegidas.":
            (total==0?"Añade juegos desde":"Editar desde")+" Opciones del juego → Estado y multijugador.",21,"#A8C0D5");
        note.Margin=new Thickness(0,15,0,0);smartPreview.Children.Add(note);
        if(!test&&SystemParameters.ClientAreaAnimation&&!SystemParameters.HighContrast)
            smartPreview.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.5,1,TimeSpan.FromMilliseconds(150)){FillBehavior=FillBehavior.Stop});
    }
    void OpenSmartGame(Game game){
        smartGameAnchor=focus;smartGame=game;DrawSmartGame(game,0);
    }
    void DrawSmartGame(Game game,int slot){
        SmartPage("smartgame","Estado y multijugador","Guardar en mi perfil");
        var p=SmartPlayer();
        var status=ProgressFor(game);var mode=ModeFor(game);
        var identity=new DockPanel();
        var art=Cover(game);
        if(art!=null){
            var box=new Border{Width=101,Height=132,CornerRadius=new CornerRadius(7),Margin=new Thickness(0,0,19,0),
                Background=new ImageBrush(art){Stretch=Stretch.UniformToFill}};
            DockPanel.SetDock(box,Dock.Left);identity.Children.Add(box);
        }
        var name=SmartText(game.name,32,"#F2FCFF",true);name.VerticalAlignment=VerticalAlignment.Center;
        name.MaxHeight=136;name.TextTrimming=TextTrimming.CharacterEllipsis;
        identity.Children.Add(name);smartPreview.Children.Add(identity);
        string source=p!=null&&p.modes.ContainsKey(game.id)?"Tu selección":smartTags.ContainsKey(game.id)?game.source:"Sin datos de la tienda";
        var summary=SmartText((status==SmartProgress.Pending?"Pendiente":status==SmartProgress.Finished?"Terminado":"En curso")+"\n"+
            SmartModes[(int)mode],28,"#72F3E1",true);
        var description=new StackPanel();
        summary.Margin=new Thickness(0,16,0,8);description.Children.Add(summary);
        description.Children.Add(SmartText(source,21,"#A8C0D5"));
        smartPreview.Children.Add(description);
        ShowSeats175(description);
        if(p==null||readOnly){
            Row("Perfil de solo lectura   ·   Volver",ClosePanel);
            MoveTool(0);return;
        }
        for(int j=0;j<7;j++){
            int index=j;bool tag=j>=3;
            int value=tag?j-3:j;
            var map=tag?p.modes:p.progress;
            int current;map.TryGetValue(game.id,out current);
            if(j==3)choices.Children.Add(new Border{Height=1,Margin=new Thickness(0,12,0,12),Background=Ink("#395466")});
            string label=tag?(value==0?"Modo de la tienda":SmartModes[value]):
                value==0?"Estado automático":value==1?"Dejar pendiente":"Marcar como terminado";
            Row(label+(value==current?"   ✓":""),()=>{
                if(!MarkSmart(game,tag,value)){ClosePanel();Announce("No se pudo guardar la marca. Se conserva tu lista.");return;}
                DrawSmartGame(game,index);
            });
        }
        MoveTool(slot);
    }
    bool SmartInput(Keys key){
        if(menu!="smart"&&menu!="smartgame")return false;
        bool gamePage=menu=="smartgame";
        if(gamePage&&seats175!=null){
            if(key==Keys.Y||seats175.testing&&(key==Keys.Escape||key==Keys.Back)){ToggleSeats175();return true;}
            if(seats175.testing)return true;
        }
        if(key==Keys.Back||key==Keys.Escape){
            if(gamePage){
                if((details.Active?target:grid.Active?grid.Current:chosen)!=smartGame){ClosePanel();return true;}
                Tools("game");MoveTool(smartGameAnchor);
            }else if(smartOrigin=="menu"||smartOrigin=="collections"){
                Tools(smartOrigin);MoveTool(smartAnchor);
            }else ClosePanel();
            return true;
        }
        if(key==Keys.Up||key==Keys.Down||key==Keys.PageUp||key==Keys.PageDown){
            MoveTool(focus+(key==Keys.Up||key==Keys.PageUp?-1:1));
            if(!gamePage)SmartSpotlight();
            return true;
        }
        return false;
    }
    bool SmartReturn(){
        if(!smartGrid||grid.Active||details.Active||anyPanel)return false;
        smartGrid=false;
        if(!SmartScope(grid.Scope))return false;
        target=null;DrawSmart(smartSlot);return true;
    }
}
