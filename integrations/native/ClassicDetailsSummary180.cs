using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Keys=System.Windows.Forms.Keys;

// Reuse the classic facts, score cells, activity and trophy meter. Native
// data is supplied explicitly; no converter, HTML renderer or client is run.
internal sealed partial class ClassicDetails {
    static void SummaryField180(Grid panel,string id,string text){
        var value=(TextBlock)panel.FindName(id);
        var row=(FrameworkElement)panel.FindName(id+"Row");
        if(String.IsNullOrWhiteSpace(text)){row.Visibility=Visibility.Collapsed;return;}
        value.Text=text;
    }
    void PopulateSummary180(Grid panel){
        var facts=(StackPanel)panel.FindName("facts");
        var stats=(StackPanel)panel.FindName("activity180");
        var synopsis=(StackPanel)panel.FindName("synopsis");
        if(ClassicHost.OfflineConsole189(game)){
            ((TextBlock)synopsis.Children[0]).Text="Juego sin conexión";
            ((TextBlock)panel.FindName("PART_HtmlDescription")).Text="Conecta la unidad o revisa el juego en Emuladores y pulsa Reintentar. Tu historial se conserva."+
                (meta!=null&&!String.IsNullOrWhiteSpace(meta.description)?"\n\n"+meta.description:"");
        }else if(meta!=null&&!String.IsNullOrWhiteSpace(meta.description))
            ((TextBlock)panel.FindName("PART_HtmlDescription")).Text=meta.description;
        else if(ClassicArchive.Info(game)){
            ((TextBlock)synopsis.Children[0]).Text="Información de la herramienta";
            ((TextBlock)panel.FindName("PART_HtmlDescription")).Visibility=Visibility.Collapsed;
            Fact(synopsis,0xe7bf,"Biblioteca",game.source);
        }else synopsis.Visibility=Visibility.Collapsed;
        SummaryField180(panel,"vendor",meta==null?null:meta.developer);
        SummaryField180(panel,"platform",ClassicHost.Platform(game));
        ((TextBlock)panel.FindName("platform")).ToolTip="Biblioteca · "+game.source;
        SummaryField180(panel,"release",meta==null?null:meta.year);
        SummaryField180(panel,"publisher",meta==null?null:meta.publisher);
        if(meta!=null)Fact(facts,0xeeda,"Espacio en disco",meta.size);

        Luz.History159 past=null;long played=0;string last="";DateTime date;
        if(order!=null){
            order.history.TryGetValue(game.id,out past);
            order.played160.TryGetValue(game.id,out played);
            order.last160.TryGetValue(game.id,out last);
        }
        bool currentCount=awards!=null&&awards.total>0;
        int total=currentCount?awards.total:past==null?0:past.total;
        int wins=currentCount?awards.unlocked:past==null?-1:past.wins;
        bool known=total>0&&wins>=0&&wins<=total;
        var medals=(TextBlock)panel.FindName("medals");
        if(total>0){
            medals.Text=(known?wins.ToString():"—")+" / "+total+(total==1?" logro":" logros")+
                (currentCount?"":"   ·   Al importar");
            if(currentCount&&!String.IsNullOrWhiteSpace(awards.summary))medals.ToolTip=awards.summary;
        }else medals.Text=awards==null&&!Preview?"Consultando logros…":"Logros   ·   Sin datos";
        if(known)((Border)panel.FindName("progress180")).Width=100d*wins/total;
        else ((Border)panel.FindName("track180")).Visibility=Visibility.Collapsed;
        var group=(StackPanel)panel.FindName("medalsRow");
        var opened=current;
        Tap(group,"Ver logros · "+medals.Text,()=>{if(Active&&current==opened&&current.page=="game")Input(Keys.Y);});
        if(awards!=null){
            var sample=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,8,0,10)};
            foreach(var medal in awards.items.Where(x=>!x.hidden&&x.action==""&&x.image!="").Take(6)){
                var badge=TileImage(medal,66,false);
                badge.Margin=new Thickness(0,0,13,0);badge.ToolTip=medal.title;
                Tap(badge,medal.title,()=>SelectBadge177(medal));sample.Children.Add(badge);
            }
            if(sample.Children.Count!=0)stats.Children.Insert(stats.Children.IndexOf(group)+1,sample);
        }
        SummaryField180(panel,"playtime",played>0?Duration(played):null);
        if(played>0)((TextBlock)panel.FindName("playtime")).ToolTip="Tiempo registrado en Luma";
        string stamp=DateTime.TryParseExact(last,"o",CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out date)?
            date.ToLocalTime().ToString("d MMM yyyy",CultureInfo.GetCultureInfo("es-ES")):
            played==0&&past==null?"Sin registro local":null;
        SummaryField180(panel,"last",stamp);
        if(past!=null&&past.seconds>0)Fact(stats,0xe823,"Antes de importar",Duration(past.seconds));

        // Absence is not zero. The local order tracks seconds, not number of
        // sessions. Galaxy supplies a critic score but no personal rating.
        SummaryField180(panel,"sessions",null);
        SummaryField180(panel,"CommunityScore",null);
        SummaryField180(panel,"UserScore",null);
        string score=null;
        if(meta!=null&&!String.IsNullOrEmpty(meta.rating)){
            var match=System.Text.RegularExpressions.Regex.Match(meta.rating,@"\A([1-9][0-9]?|100) / 100\z");
            if(match.Success){
                score=match.Groups[1].Value;
                ((StackPanel)panel.FindName("CriticScoreRow")).ToolTip="Crítica en Galaxy · "+meta.rating;
            }else Fact(facts,0xe735,"Crítica en Galaxy",meta.rating);
        }
        SummaryField180(panel,"CriticScore",score);
        if(notice!="")stats.Children.Add(Label(notice,21,Gold,false,true));
    }
}
