using System;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Collections.ObjectModel;

public sealed partial class LumaCollections {
    sealed class Entry131 {public string DisplayName{get;set;} public string Cover{get;set;}}
    sealed class Toggle131 : ICommand {
        public Action Run;
        public bool CanExecute(object p){return true;}
        public event EventHandler CanExecuteChanged {add{}remove{}}
        public void Execute(object p){Run();}
    }
    static void Check131(bool ok,string label){if(!ok)throw new Exception(label);}
    static void Flush131(){Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(delegate{}));}
    static void Snapshot131(Grid g,string file){
        string output=Environment.GetEnvironmentVariable("LUMA_REVIEW_GALLERY");
        if(String.IsNullOrEmpty(output))return;
        System.Threading.Thread.Sleep(340);Flush131();g.UpdateLayout();
        var frame=new RenderTargetBitmap(1440,810,1440*96/g.ActualWidth,810*96/g.ActualHeight,PixelFormats.Pbgra32);
        frame.Render(g);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(frame));
        using(var stream=File.Create(Path.Combine(output,file+".png")))png.Save(stream);
    }
    [STAThread]public static void Main(){
        var app=new Application();
        Skin62.Apply(app.Resources);
        string ns=" xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\"";
        var style=Directory.GetFiles("bundle","ListGameItemStyle.xaml",SearchOption.AllDirectories).Single();
        app.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Parse(File.ReadAllText(style)));
        var g=(Grid)XamlReader.Parse("<Grid"+ns+" Background=\"#091623\"><Grid.RowDefinitions><RowDefinition/><RowDefinition Height=\"70\"/><RowDefinition Height=\"375\"/></Grid.RowDefinitions>"+
            "<Grid x:Name=\"scene\"><Button x:Name=\"PART_ButtonDetails\"/></Grid><TextBlock x:Name=\"LumaBrowse131\"/>"+
            "<Grid x:Name=\"LumaMoreHero131\" Visibility=\"Collapsed\"><TextBlock x:Name=\"LumaMoreCount131\"/></Grid>"+
            "<ListBox x:Name=\"PART_ListGameItems\" Grid.Row=\"2\"/><Grid x:Name=\"LumaShelf131\" Grid.Row=\"2\" Visibility=\"Collapsed\" Margin=\"24,0\"/>"+
            File.ReadAllText("gallery.xml")+"</Grid>");
        var list=(ListBox)g.FindName("PART_ListGameItems");
        var btn=(Button)g.FindName("PART_ButtonDetails");
        var grid=(Grid)g.FindName("LumaGallery131");
        list.ItemTemplate=(DataTemplate)XamlReader.Parse("<DataTemplate"+ns+"><Grid Background=\"#1A3958\"><Image x:Name=\"PART_ImageCover\" Source=\"{Binding Cover}\"/><Border Height=\"25\" VerticalAlignment=\"Top\" Background=\"#BD1832\"><TextBlock Text=\"NINTENDO SWITCH\" Foreground=\"White\" FontWeight=\"Bold\" FontSize=\"16\" HorizontalAlignment=\"Center\"/></Border><TextBlock Text=\"{Binding DisplayName}\" Visibility=\"Collapsed\"/></Grid></DataTemplate>");
        list.ItemContainerStyle=(Style)app.Resources["ListGameItemStyle"];
        var games=new ObservableCollection<Entry131>();
        var covers=Environment.GetEnvironmentVariable("LUMA_TEST_ART");
        var art=String.IsNullOrEmpty(covers)?new string[0]:File.ReadAllLines(covers);
        for(int i=0;i<67;i++)games.Add(new Entry131{DisplayName=i==34?"Águila de la noche":("Colección · Juego "+(i+1)),Cover=art.Length==0?null:art[i%art.Length]});
        list.ItemsSource=games;list.SelectedIndex=0;
        var host=new Window{Content=g,Width=1920,Height=1080,WindowStyle=WindowStyle.None,Left=-10000,Top=-10000,ShowActivated=false,ShowInTaskbar=false};
        host.Show();Flush131();
        var gallery=new Gallery131(list,g,delegate{},Console.WriteLine,delegate{return "Nintendo Switch";});
        Flush131();
        var row=(StackPanel)((Viewbox)((Grid)g.FindName("LumaShelf131")).Children[0]).Child;
        Check131(row.Children.Count==11&&list.Items.Count==67&&((ListBoxItem)row.Children[9]).Content==games[9],"10 + Ver todos");
        Check131(System.Windows.Automation.AutomationProperties.GetName(row.Children[10])=="Ver todos","accessibility");
        Snapshot131(g,"shelf");
        int opened=0;
        btn.Command=new Toggle131{Run=delegate{opened++;list.Visibility=Visibility.Collapsed;}};
        Check131(gallery.Open()&&grid.IsVisible&&gallery.Index==0,"open");
        Check131(((TextBlock)grid.FindName("LumaScope131")).Text=="Nintendo Switch","category");
        Snapshot131(g,"gallery");
        gallery.Input("Right",true);gallery.Input("Right",false);Check131(gallery.Index==1,"paired input");
        gallery.Input("PageDown",true);gallery.Input("Down",true);Check131(gallery.Index==33,"navigation");
        gallery.Input("Enter",true);
        Check131(opened==1&&list.SelectedItem==games[33]&&!grid.IsVisible,"native detail");
        list.Visibility=Visibility.Visible;Flush131();
        Check131(grid.IsVisible&&gallery.Index==33,"return to page");
        gallery.Input("End",false);Check131(gallery.Index==66,"tail");
        gallery.Input("Down",false);Check131(gallery.Index==66,"tail bound");
        gallery.Input("Find",true);Snapshot131(g,"keys");
        gallery.Input("Down",false);gallery.Input("Enter",true);gallery.Input("Find",true);
        Check131(gallery.Index==34&&Gallery131.Match("Águila","agui"),"keyboard accent");
        gallery.Input("Exit",true);gallery.Input("Exit",true);
        Check131(!grid.IsVisible&&list.SelectedItem==games[0],"back");
        while(games.Count>10)games.RemoveAt(10);Flush131();
        Check131(list.Opacity==1&&list.IsHitTestVisible&&gallery.VisibleCards==list,"small filter");
        games.Add(new Entry131{DisplayName="Último"});Flush131();
        Check131(gallery.Open(),"open eleven");
        gallery.Input("End",false);
        Check131(gallery.Index==10,"real eleventh");
        games.Clear();Flush131();
        Check131(!grid.IsVisible&&list.IsHitTestVisible,"empty");
        gallery.Detach();host.Close();
        Console.WriteLine("PASS Gallery 131 | rail, detail, controller pairing, keyboard, boundaries and filter resets");
    }
}
