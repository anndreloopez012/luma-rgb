using System;
using System.Linq;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Collections.ObjectModel;
using Game=Playnite.SDK.Models.Game;

// Playnite 10.67 routes a raw Key.None KeyDown through the focused WPF
// element and can also dispatch the corresponding virtual navigation key.
// Send both routes locally, without a driver, SendInput or a physical pad.
namespace Playnite.Input {
    internal sealed class GameControllerInputEventArgs : KeyEventArgs {
        public string Button {get;private set;}
        internal GameControllerInputEventArgs(UIElement target,string button)
            :base(Keyboard.PrimaryDevice,PresentationSource.FromVisual(target),Environment.TickCount,Key.None){
            Button=button;RoutedEvent=Keyboard.KeyDownEvent;
        }
    }
}

public sealed partial class LumaCollections {
    sealed class Entry131 {
        public string DisplayName{get;set;}
        public string Cover{get;set;}
        public Game Game{get;set;}
    }
    sealed class Toggle131 : ICommand {
        public Action Run;
        public bool CanExecute(object p){return true;}
        public event EventHandler CanExecuteChanged {add{}remove{}}
        public void Execute(object p){Run();}
    }
    static void Check131(bool ok,string label){if(!ok)throw new Exception(label);}
    static void Flush131(){Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(delegate{}));}
    // Enable with LUMA_NATIVE_GALLERY=1 on a Windows desktop. The installed
    // assemblies only provide the list and event types to this test process.
    // Nothing is sent to a running instance, controller or system input queue.
    static ConstructorInfo nativePad;
    static ListBox NativeList131(Grid g,ListBox placeholder,Application app){
        if(Environment.GetEnvironmentVariable("LUMA_NATIVE_GALLERY")!="1")return placeholder;
        string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Playnite");
        var engine=Assembly.LoadFrom(Path.Combine(path,"Playnite.dll"));
        var fullscreen=Assembly.LoadFrom(Path.Combine(path,"Playnite.FullscreenApp.exe"));
        nativePad=engine.GetType("Playnite.Input.GameControllerInputEventArgs",true).GetConstructors()
            .Single(c=>c.GetParameters().Length==3);
        var type=fullscreen.GetType("Playnite.FullscreenApp.Controls.ListBoxEx",true);
        var list=(ListBox)Activator.CreateInstance(type);
        list.Name=placeholder.Name;
        list.OverridesDefaultStyle=true;
        list.Style=new Style(type,(Style)app.FindResource(typeof(ListBox)));
        Grid.SetRow(list,Grid.GetRow(placeholder));
        int i=g.Children.IndexOf(placeholder);
        g.UnregisterName(placeholder.Name);g.Children.Remove(placeholder);
        g.RegisterName(list.Name,list);g.Children.Insert(i,list);
        Console.WriteLine("Native WPF | "+type.FullName+" + "+nativePad.DeclaringType.FullName);
        return list;
    }
    static bool Pad131(UIElement target,string button,bool release=false){
        KeyEventArgs pad;
        if(nativePad==null)pad=new Playnite.Input.GameControllerInputEventArgs(target,button);
        else{
            var ps=nativePad.GetParameters();
            pad=(KeyEventArgs)nativePad.Invoke(new object[]{System.Windows.Input.Key.None,
                Enum.Parse(ps[1].ParameterType,release?"Released":"Pressed"),Enum.Parse(ps[2].ParameterType,button)});
        }
        if(release)pad.RoutedEvent=Keyboard.KeyUpEvent;
        if(target.IsKeyboardFocusWithin)target=Keyboard.FocusedElement as UIElement??target;
        target.RaiseEvent(pad);return pad.Handled;
    }
    static bool Key131(UIElement target,Key key){
        var args=new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(target),Environment.TickCount,key){
            RoutedEvent=Keyboard.PreviewKeyDownEvent};
        target.RaiseEvent(args);return args.Handled;
    }
    static void Click131(UIElement target){
        var mouse=new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,MouseButton.Left){
            RoutedEvent=UIElement.PreviewMouseLeftButtonDownEvent};
        target.RaiseEvent(mouse);Check131(mouse.Handled,"mouse click");
    }
    static void Steam131(ListBox list,ObservableCollection<Entry131> games,Grid g,Grid grid,Gallery131 gallery){
        var shelf=(Grid)g.FindName("LumaShelf131");
        var hero=(Grid)g.FindName("LumaMoreHero131");
        games.Clear();
        for(int i=0;i<299;i++){
            string name=i==8?"Alien Rage":i==9?"Amnesia":"Steam "+(i+1);
            games.Add(new Entry131{DisplayName=name,Game=new Game(name){Id=Guid.NewGuid()}});
        }
        // Only a few placeholders may exist in the native surface. Prevent
        // WPF's standard navigation from advancing beyond its viewport.
        list.Width=196;list.Height=122;list.HorizontalAlignment=HorizontalAlignment.Left;
        VirtualizingPanel.SetCacheLength(list,new VirtualizationCacheLength(0));
        list.SetValue(ScrollViewer.CanContentScrollProperty,true);
        list.SetValue(VirtualizingPanel.IsVirtualizingProperty,true);
        list.SetValue(VirtualizingPanel.VirtualizationModeProperty,VirtualizationMode.Recycling);
        list.ItemsPanel=(ItemsPanelTemplate)XamlReader.Parse(
            "<ItemsPanelTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"><VirtualizingStackPanel Orientation=\"Horizontal\"/></ItemsPanelTemplate>");
        var native=new Style(typeof(ListBoxItem),list.ItemContainerStyle);
        native.Setters.Add(new Setter(FrameworkElement.WidthProperty,200.0));
        list.ItemContainerStyle=native;
        int nativeKeys=0;
        KeyEventHandler swallow=delegate(object s,KeyEventArgs e){
            if(e.Key==System.Windows.Input.Key.Right||e.Key==System.Windows.Input.Key.Left){nativeKeys++;e.Handled=true;}
        };
        list.PreviewKeyDown+=swallow;
        list.SelectedIndex=0;Flush131();g.UpdateLayout();list.Focus();
        var row=(StackPanel)((Viewbox)shelf.Children[0]).Child;
        var more=(ListBoxItem)row.Children[10];
        Check131(row.Children.Count==11&&list.Items.Count==299,"Steam 299");
        Check131(list.ItemContainerGenerator.ContainerFromIndex(9)==null,"native tenth virtualized");
        Check131(Gallery131.HoverAllowed(new Point(0,0),new Point(6,0),false)&&
            !Gallery131.HoverAllowed(new Point(0,0),new Point(6,0),true)&&
            Gallery131.HoverAllowed(new Point(0,0),new Point(48,0),true),"controller hover arbitration");
        Action<int> check=n=>{
            Flush131();
            Check131(((ListBoxItem)row.Children[n]).IsSelected,"rail selection "+n);
            Check131(row.Children.OfType<ListBoxItem>().Count(x=>x.IsSelected)==1,"one selected "+n);
            Check131(ReferenceEquals(list.SelectedItem,games[Math.Min(9,n)]),"native selection "+n);
            Check131(hero.IsVisible==(n==10),"hero selection "+n);
            if(nativePad!=null)Check131(n==10?more.IsKeyboardFocusWithin:list.IsKeyboardFocusWithin,"controller focus "+n);
        };
        for(int n=1;n<=8;n++){Check131(Pad131(list,"DPadRight"),"raw d-pad "+n);check(n);}
        Check131(list.ItemContainerGenerator.ContainerFromIndex(9)==null,"tenth still virtualized at Alien Rage");
        Check131(Pad131(list,"DPadUp")&&Key131(list,System.Windows.Input.Key.Up)&&games[8].Game.Favorite,"one tap on rail");
        Check131(Pad131(list,"DPadUp")&&games[8].Game.Favorite,"hold cannot toggle twice");
        Pad131(list,"DPadUp",true);
        Check131(Pad131(list,"DPadUp")&&!games[8].Game.Favorite,"second tap removes favorite");
        Pad131(list,"DPadUp",true);check(8);
        Check131(Pad131(list,"DPadRight")&&Key131(list,System.Windows.Input.Key.Right),"D-pad plus matching key");
        check(9);
        Check131(!Pad131(list,"A")&&!Pad131(list,"X"),"native game actions preserved");
        Check131(Pad131(list,"LeftStickRight")&&Key131(more,System.Windows.Input.Key.Right),"stick + key to more");check(10);
        list.Focus();check(10); // Simulate ListBoxEx restoring its native focus.
        Check131(Pad131(more,"DPadRight"),"end clamp");check(10);
        Check131(Pad131(more,"DPadUp")&&!games[9].Game.Favorite,"more cannot toggle the tenth game");
        Pad131(more,"DPadUp",true);
        Check131(Pad131(more,"LeftStickLeft")&&Key131(list,System.Windows.Input.Key.Left),"stick left to tenth");check(9);
        Check131(Key131(list,System.Windows.Input.Key.Left)&&Pad131(list,"DPadLeft"),"key first to ninth");check(8);
        Check131(Pad131(list,"LeftStickRight"),"raw stick to tenth");check(9);
        Check131(Pad131(list,"DPadRight"),"raw d-pad to more");check(10);
        Check131(Pad131(more,"A"),"open via controller");
        Check131(grid.IsVisible&&gallery.Index==0&&list.Items.Count==299,"grid all Steam games");
        list.Focus();Flush131();
        if(nativePad!=null)Check131(grid.IsKeyboardFocusWithin,"grid keeps controller focus");
        Check131(Pad131(grid,"LeftStickRight")&&Key131(grid,System.Windows.Input.Key.Right)&&gallery.Index==1,"grid coalescing");
        Check131(Pad131(grid,"B")&&!grid.IsVisible,"leave via controller");check(10);
        Check131(Pad131(more,"DPadLeft"),"left out of more");check(9);
        Click131(row.Children[8]);check(8);
        Click131(row.Children[9]);check(9);
        Click131(more);Check131(grid.IsVisible&&gallery.Index==0,"mouse opens grid");
        Check131(Pad131(grid,"B")&&!grid.IsVisible,"back to more from mouse");check(10);
        Check131(Pad131(more,"B"),"cancel to tenth");check(9);
        Check131(nativeKeys==0,"no competing native scroll");
        list.PreviewKeyDown-=swallow;
        Console.WriteLine("PASS Steam 299 | raw D-pad + stick, paired arrows, 9-10-11, mouse clicks and back");
    }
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
        string body=File.ReadAllText("body.xml");
        int startResources=body.IndexOf("<Grid.Resources>");
        string resources=body.Substring(startResources,body.IndexOf("</Grid.Resources>",startResources)+17-startResources);
        var g=(Grid)XamlReader.Parse("<Grid"+ns+" Background=\"#091623\"><Grid.RowDefinitions><RowDefinition/><RowDefinition Height=\"70\"/><RowDefinition Height=\"375\"/></Grid.RowDefinitions>"+resources+
            "<Grid x:Name=\"scene\"><Button x:Name=\"PART_ButtonDetails\"/><Button x:Name=\"LumaFavorite118\"/></Grid><TextBlock x:Name=\"LumaBrowse131\"/>"+
            "<Grid x:Name=\"LumaMoreHero131\" Visibility=\"Collapsed\"><TextBlock x:Name=\"LumaMoreCount131\"/></Grid>"+
            "<ListBox x:Name=\"PART_ListGameItems\" Grid.Row=\"2\"/><Grid x:Name=\"LumaShelf131\" Grid.Row=\"2\" Visibility=\"Collapsed\" Margin=\"24,0\"/>"+
            File.ReadAllText("gallery.xml")+"</Grid>");
        var list=NativeList131(g,(ListBox)g.FindName("PART_ListGameItems"),app);
        var btn=(Button)g.FindName("PART_ButtonDetails");
        var grid=(Grid)g.FindName("LumaGallery131");
        list.ItemTemplate=(DataTemplate)XamlReader.Parse("<DataTemplate"+ns+"><Grid Background=\"#1A3958\"><Image x:Name=\"PART_ImageCover\" Source=\"{Binding Cover}\"/><Border Height=\"25\" VerticalAlignment=\"Top\" Background=\"#BD1832\"><TextBlock Text=\"NINTENDO SWITCH\" Foreground=\"White\" FontWeight=\"Bold\" FontSize=\"16\" HorizontalAlignment=\"Center\"/></Border><TextBlock Text=\"{Binding DisplayName}\" Visibility=\"Collapsed\"/></Grid></DataTemplate>");
        list.ItemContainerStyle=(Style)app.Resources["ListGameItemStyle"];
        var games=new ObservableCollection<Entry131>();
        var covers=Environment.GetEnvironmentVariable("LUMA_TEST_ART");
        var art=String.IsNullOrEmpty(covers)?new string[0]:File.ReadAllLines(covers);
        for(int i=0;i<67;i++)games.Add(new Entry131{DisplayName=i==34?"Águila de la noche":("Colección · Juego "+(i+1)),Cover=art.Length==0?null:art[i%art.Length],
            Game=new Game("Título "+i){Id=Guid.NewGuid()}});
        list.ItemsSource=games;list.SelectedIndex=0;
        var host=new Window{Content=g,Width=1920,Height=1080,WindowStyle=WindowStyle.None,Left=-10000,Top=-10000,ShowActivated=false,ShowInTaskbar=false};
        host.Show();Flush131();
        Game soundtrack=null;bool overlay=false;int requests=0;
        var modifiers=ModifierKeys.None;
        int opened155=0;
        var gallery=new Gallery131(list,g,delegate{},Console.WriteLine,delegate{return "Nintendo Switch";},
            delegate(Game game,bool preview){soundtrack=game;overlay=preview;requests++;},
            game=>game.Favorite=!game.Favorite,null,()=>modifiers,quick=>{if(!quick)opened155++;return true;});
        Flush131();
        if(nativePad!=null){list.Focus();Flush131();}
        Check131(Pad131(list,"B")&&Key131(list,System.Windows.Input.Key.Escape)&&opened155==1,"classic root B opens left panel once");
        Flush131();
        var row=(StackPanel)((Viewbox)((Grid)g.FindName("LumaShelf131")).Children[0]).Child;
        Check131(row.Children.Count==11&&list.Items.Count==67&&((ListBoxItem)row.Children[9]).Content==games[9],"10 + Ver todos");
        Check131(System.Windows.Automation.AutomationProperties.GetName(row.Children[10])=="Ver todos","accessibility");
        Check131(!Gallery131.Moved(new Point(12,9),new Point(14,9))&&Gallery131.Moved(new Point(12,9),new Point(12,13)),"hover dead zone");
        gallery.Hero(true);
        Check131(overlay&&soundtrack==null,"no preview for Ver todos");
        gallery.Hero(false);
        Check131(!overlay&&soundtrack==games[0].Game,"restore native selection");
        Snapshot131(g,"shelf");
        int opened=0;
        btn.Command=new Toggle131{Run=delegate{opened++;list.Visibility=Visibility.Collapsed;}};
        Check131(gallery.Open()&&grid.IsVisible&&gallery.Index==0,"open");
        Check131(overlay&&soundtrack==games[0].Game,"first grid preview");
        Check131(((TextBlock)grid.FindName("LumaScope131")).Text=="Nintendo Switch","category");
        Snapshot131(g,"gallery");
        gallery.Input("Right",true);gallery.Input("Right",false);Check131(gallery.Index==1,"paired input");
        Check131(soundtrack==games[1].Game&&list.SelectedIndex==0,"preview does not move Playnite selection");
        gallery.Input("PageDown",true);gallery.Input("Down",true);Check131(gallery.Index==33,"navigation");
        Check131(soundtrack==games[33].Game,"preview on next page");
        var heart=(Button)grid.FindName("LumaGridFavorite118");
        Check131(Pad131(grid,"X")&&games[33].Game.Favorite&&!games[0].Game.Favorite,"X targets grid selection");
        Flush131();Check131(true.Equals(heart.Tag)&&heart.IsVisible,"heart reflects favorite");
        heart.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Flush131();Check131(false.Equals(heart.Tag)&&!games[33].Game.Favorite&&gallery.Index==33,"click removes without moving cursor");
        gallery.Input("Enter",true);
        Check131(opened==1&&list.SelectedItem==games[33]&&!grid.IsVisible,"native detail");
        Check131(!overlay&&soundtrack==games[33].Game,"native detail owns music");
        list.Visibility=Visibility.Visible;Flush131();
        Check131(grid.IsVisible&&gallery.Index==33,"return to page");
        Check131(overlay&&soundtrack==games[33].Game,"grid resumes music");
        gallery.Input("End",false);Check131(gallery.Index==66,"tail");
        int before=requests;
        gallery.Input("Down",false);Check131(gallery.Index==66,"tail bound");
        Check131(requests==before,"edge does not restart track");
        gallery.Input("Find",true);Snapshot131(g,"keys");
        gallery.Input("Down",false);gallery.Input("Enter",true);gallery.Input("Find",true);
        Check131(gallery.Index==34&&Gallery131.Match("Águila","agui"),"keyboard accent");
        Check131(overlay&&soundtrack==games[34].Game,"preview follows search");
        gallery.Input("Find",true);gallery.Input("Enter",true);
        Check131(gallery.Index==-1&&overlay&&soundtrack==null,"search with no results is silent");
        Check131(!heart.IsVisible&&Pad131(grid,"X")&&!games[34].Game.Favorite,"typing X deletes rather than changing favorites");
        gallery.Input("Find",true);
        Check131(gallery.Index==34&&soundtrack==games[34].Game,"music returns with results");
        gallery.Input("Exit",true);gallery.Input("Exit",true);
        Check131(!grid.IsVisible&&list.SelectedItem==games[0],"back");
        Check131(!overlay&&soundtrack==games[0].Game,"back restores rail music");
        while(games.Count>10)games.RemoveAt(10);Flush131();
        Check131(list.Opacity==1&&list.IsHitTestVisible&&gallery.VisibleCards==list,"small filter");
        Check131(!Pad131(list,"DPadRight"),"small filter keeps native controller input");
        foreach(var held in new[]{ModifierKeys.Alt,ModifierKeys.Control,ModifierKeys.Windows,ModifierKeys.Shift}){
            modifiers=held;
            Check131(!Pad131(list,"DPadUp")&&!games[0].Game.Favorite,"rail ignores modified inputs");
            Pad131(list,"DPadUp",true);
        }
        modifiers=ModifierKeys.None;
        Check131(Pad131(list,"DPadUp")&&games[0].Game.Favorite,"favorite on short lists");
        Pad131(list,"DPadUp",true);
        ((Button)g.FindName("LumaFavorite118")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check131(!games[0].Game.Favorite,"rail mouse click");
        games.Add(new Entry131{DisplayName="Último"});Flush131();
        Check131(gallery.Open(),"open eleven");
        gallery.Input("End",false);
        Check131(gallery.Index==10,"real eleventh");
        Check131(overlay&&soundtrack==null,"missing game cannot reuse previous preview");
        games.Clear();Flush131();
        Check131(!grid.IsVisible&&list.IsHitTestVisible,"empty");
        Check131(!overlay&&soundtrack==null,"empty list releases preview");
        Steam131(list,games,g,grid,gallery);
        gallery.Detach();host.Close();
        Console.WriteLine("PASS Gallery 131 | rail, detail, controller pairing, keyboard, boundaries, filter resets and soundtrack focus");
    }
}
