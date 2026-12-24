using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Game=NativeLibrary159.Entry;
using Keys=System.Windows.Forms.Keys;

internal sealed partial class ClassicHost {
    string resumeFrom;
    int resumeSlot;
    Game[] resumeRows=new Game[0];
    void ToggleContinue(bool stars){
        int index=focus;
        bool[] flags=stars?prefs.favoritesFirst:prefs.localOnly;
        flags[player]=!flags[player];
        if(!SaveProfiles()){
            flags[player]=!flags[player];Announce("No se pudo guardar tu preferencia.");return;
        }
        Tools("players");MoveTool(index);
    }
    Game[] Candidates(){
        return all.Where(g=>g.start!=null&&!ClassicArchive.Info(g)&&(!prefs.localOnly[player]||!ClassicRemote.Streamed(g))&&
                order.last160.ContainsKey(g.id)&&!String.IsNullOrEmpty(order.last160[g.id]))
            .OrderByDescending(g=>prefs.favoritesFirst[player]&&order.favorites.Contains(g.id))
            .ThenByDescending(g=>order.last160[g.id],StringComparer.Ordinal)
            .ThenBy(g=>g.name,StringComparer.CurrentCultureIgnoreCase).Take(12).ToArray();
    }
    void ContinuePage(){
        resumeFrom=menu;resumeSlot=focus;resumeRows=Candidates();
        SmartPage("continue","Continuar jugando",resumeRows.Length==0?"Elegir":"Abrir juego");
        if(resumeRows.Length==0){
            Row("Explorar los instalados",()=>OpenGrid(Collection("Instalados"),0,"Instalados",false));
            Row("Cambiar de jugador",()=>Tools("players"));
        }
        foreach(var entry in resumeRows){
            var game=entry;
            Row(game.name,()=>{
                if(pending||!all.Contains(game)){Announce("Comprueba el juego activo y actualiza la lista.");return;}
                ClosePanel();Pick(game,"play");
            });
            var slot=tools.Last();slot.MinHeight=100;
            var text=(TextBlock)slot.Content;slot.Content=null;
            text.FontSize=26;text.TextWrapping=TextWrapping.NoWrap;text.TextTrimming=TextTrimming.CharacterEllipsis;
            var row=new StackPanel();
            row.Children.Add(text);
            DateTime time;
            var date=DateTime.TryParse(order.last160[game.id],CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out time)?
                time.ToLocalTime().ToString("dd MMM  ·  HH:mm",CultureInfo.GetCultureInfo("es")):"Fecha pendiente";
            row.Children.Add(new TextBlock{Text=(order.favorites.Contains(game.id)?"♥   ":"")+game.source+"    /    "+date,
                Opacity=.84,FontSize=20,Margin=new Thickness(0,3,0,0),TextTrimming=TextTrimming.CharacterEllipsis});
            slot.Content=row;
            if(!test)Warm(game);
        }
        MoveTool(0);
    }
    void ContinuePreview(){
        smartPreview.Children.Clear();
        if(resumeRows.Length==0){
            smartPreview.Children.Add(SmartText("Tu próxima partida",32,"#F2FCFF",true));
            smartPreview.Children.Add(SmartText("Los juegos disponibles que abras con este perfil aparecerán aquí.",24,"#C3DAE8"));
            return;
        }
        var g=resumeRows[focus];
        var cover=Cover(g)??sky.Cosmos;
        var panel=new Grid{Height=276,Margin=new Thickness(0,0,0,12)};
        panel.Children.Add(new Border{Background=new ImageBrush(cover){Stretch=Stretch.UniformToFill,Opacity=.22},
            CornerRadius=new CornerRadius(20)});
        panel.Children.Add(new Image{Source=cover,Stretch=Stretch.Uniform});
        smartPreview.Children.Add(panel);
        var title=SmartText(g.name,31,"#F2FCFF",true);
        title.MaxHeight=85;title.TextTrimming=TextTrimming.CharacterEllipsis;smartPreview.Children.Add(title);
        Luz.History159 past;long seconds;
        order.played160.TryGetValue(g.id,out seconds);
        if(order.history.TryGetValue(g.id,out past))seconds+=past.seconds;
        string duration=seconds<60?"Menos de un minuto":seconds<3600?seconds/60+" min":seconds/3600+" h "+seconds%3600/60+" min";
        var progress=Award(g);
        var info=SmartText(duration+(String.IsNullOrEmpty(progress)?"":"      ·      "+progress+" logros"),24,"#71EEE1",true);
        info.Margin=new Thickness(0,8,0,9);smartPreview.Children.Add(info);
        smartPreview.Children.Add(SmartText(ClassicRemote.Streamed(g)?"La partida se abrirá en tu equipo remoto.":"Elige la partida guardada dentro del juego.",22,"#BCD4E5"));
    }
    void VerifyContinue(FrameworkElement view){
        Part<TextBlock>("PART_ElemProgressIndicator").Visibility=Visibility.Collapsed;
        order=new Luz.NativeOrder159();
        var stream=ClassicRemote.ProbeStream();
        var local=Enumerable.Range(1,14).Select(i=>new Game("steam_"+i,"El viaje "+i,"Steam","","",()=>{throw new InvalidOperationException();})).ToArray();
        var remote=new Game("steam_1400","Sin instalar","Steam","","",null);
        Bind(local.Concat(new[]{stream,remote}).ToArray(),"Instalados");
        Tools("menu");MoveTool(1);Input(Keys.Enter);
        Require(resumeRows.Length==0&&menu=="continue","empty resume");
        Input(Keys.Escape);Require(menu=="menu"&&focus==1,"return to continue link");Input(Keys.Escape);
        int id=0;
        foreach(var g in all)order.last160[g.id]=new DateTime(2023,1,1,12,0,0,DateTimeKind.Utc).AddDays(id++).ToString("o");
        order.Star(local[0].id);
        var recent=Candidates();
        Require(recent.Length==12&&recent.First()==stream&&!recent.Contains(remote),"12 recent playable games");
        Tools("players");MoveTool(9);Input(Keys.Enter);
        Require(Candidates().First()==local[0],"favorites first");
        MoveTool(10);Input(Keys.Enter);
        Require(!Candidates().Contains(stream)&&Candidates().Length==12,"local only");
        MoveTool(11);Input(Keys.Enter);
        Require(menu=="continue"&&focus==0,"resume via profile");
        Capture(view,"continue",1280,720);
        Require(smartPreview.DesiredSize.Height<=align.ActualHeight+1,"resume text fits");
        Input(Keys.Escape);Require(menu=="players"&&focus==11,"return to player");
        MoveTool(11);Input(Keys.Enter);Input(Keys.Enter);
        Require(!toolOpen&&lastAction=="play"&&!pending,"A routes resume to native session");
    }
}
