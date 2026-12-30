using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Entry=NativeLibrary159.Entry;

// The same rail.xml, cinema.cjs, categories.cjs and badge.xml used by Luma
// Deck are embedded by rail.cjs. Only checked-in templates are parsed. Titles,
// artwork and progress are regular CLR bindings, never interpolated into XAML.
internal static class ClassicRail {
    internal const int Limit=10;
    internal static Func<Entry,bool> Favorite {get;set;}
    [ThreadStatic] static ResourceDictionary templates;

    internal static ControlTemplate Template(string key){
        if(templates==null){
            using(var stream=typeof(ClassicRail).Assembly.GetManifestResourceStream("ClassicRail.xaml")){
                if(stream==null)throw new InvalidOperationException("Missing embedded ClassicRail.xaml");
                templates=(ResourceDictionary)XamlReader.Load(stream);
            }
        }
        return (ControlTemplate)templates[key];
    }
    internal static Geometry Brand(string source){
        if(templates==null)Template("Category");
        return (templates["Brand."+(source??"").Trim()] as Geometry)??(Geometry)templates["Brand.Local"];
    }
    internal static void Palette(Panel panel){
        if(panel.TryFindResource("LumaCategoryMode")==null)panel.Resources["LumaCategoryMode"]="Iconos";
        if(panel.TryFindResource("LumaSecondary62")==null)panel.Resources["LumaSecondary62"]=new SolidColorBrush(Color.FromRgb(0x65,0xff,0xe0));
        if(panel.TryFindResource("LumaAccent62")==null)panel.Resources["LumaAccent62"]=new SolidColorBrush(Color.FromRgb(0x83,0xd1,0xff));
        if(panel.TryFindResource("LumaGround62")==null)panel.Resources["LumaGround62"]=new SolidColorBrush(Color.FromRgb(6,16,27));
        panel.Cursor=Cursors.Arrow;
    }

    // Same dimensions as the controller prompts in Look62.Skin62.
    static FrameworkElement Prompt(Panel panel,string label,Action previousOrNext){
        var host=new Border{Background=Brushes.Transparent,Cursor=Cursors.Hand,
            Margin=label=="LB"?new Thickness(0,0,20,0):new Thickness(20,0,0,0)};
        AutomationProperties.SetName(host,label);
        host.PreviewMouseLeftButtonDown+=delegate(object s,MouseButtonEventArgs e){e.Handled=true;previousOrNext();};
        if(panel.TryFindResource("ButtonPrompt"+label) is DataTemplate){
            var control=new ContentControl{Focusable=false,VerticalAlignment=VerticalAlignment.Center,Height=31,Margin=new Thickness(0,4,0,4)};
            control.SetResourceReference(ContentControl.ContentTemplateProperty,"ButtonPrompt"+label);
            host.Child=control;
        }else{
            var text=new TextBlock{Text=label,FontFamily=new FontFamily("Segoe UI Symbol, Segoe UI"),FontSize=18,
                FontWeight=FontWeights.Bold,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
            var button=new Border{Child=text,CornerRadius=new CornerRadius(8),BorderThickness=new Thickness(1.6),
                Height=34,MinWidth=47,Padding=new Thickness(3,0,3,1)};
            text.SetResourceReference(TextBlock.ForegroundProperty,"LumaAccent62");
            button.SetResourceReference(Border.BackgroundProperty,"LumaGround62");
            button.SetResourceReference(Border.BorderBrushProperty,"LumaAccent62");
            host.Child=new Viewbox{Child=button,Height=31,Stretch=Stretch.Uniform,VerticalAlignment=VerticalAlignment.Center};
        }
        return host;
    }

    sealed class Tabs:Grid {
        internal readonly CheckBox[] items;
        readonly ScrollViewer scroll;
        bool followPending;
        internal Action<int> choose;
        internal int active;
        internal Tabs(Panel panel,string[] names){
            Margin=new Thickness(72,0,72,0);
            ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(84)});
            ColumnDefinitions.Add(new ColumnDefinition());
            ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(84)});
            items=new CheckBox[names.Length];
            Children.Add(Prompt(panel,"LB",()=>Step(-1)));
            var next=Prompt(panel,"RB",()=>Step(1));Grid.SetColumn(next,2);Children.Add(next);
            var strip=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};
            scroll=new ScrollViewer{Focusable=false,CanContentScroll=false,HorizontalScrollBarVisibility=ScrollBarVisibility.Hidden,
                VerticalScrollBarVisibility=ScrollBarVisibility.Disabled,HorizontalContentAlignment=HorizontalAlignment.Center,Content=strip};
            Grid.SetColumn(scroll,1);Children.Add(scroll);
            scroll.ScrollChanged+=delegate(object sender,ScrollChangedEventArgs e){
                if(e.ExtentWidthChange!=0||e.ViewportWidthChange!=0)ShowActive();
            };
            IsVisibleChanged+=delegate{if(IsVisible)ShowActive();};
            // A local Foreground value would mask the checked and hover triggers.
            var baseStyle=new Style(typeof(CheckBox));
            baseStyle.Setters.Add(new Setter(CheckBox.ForegroundProperty,new SolidColorBrush(Color.FromRgb(242,249,255))));
            baseStyle.Seal();
            for(int i=0;i<names.Length;i++){
                int index=i;
                var item=new CheckBox{DataContext=new{Name=names[i]},Tag=names[i],Template=Template("Category"),
                    Background=Brushes.Transparent,Style=baseStyle,
                    VerticalAlignment=VerticalAlignment.Center,SnapsToDevicePixels=true,Focusable=false,Cursor=Cursors.Hand};
                AutomationProperties.SetName(item,names[i]??"");
                item.Click+=delegate{item.IsChecked=true;if(choose!=null)choose(index);};
                strip.Children.Add(item);items[i]=item;
            }
            var line=new Border{Height=1,Background=new SolidColorBrush(Color.FromArgb(0x25,0xd4,0xf6,0xff)),
                VerticalAlignment=VerticalAlignment.Bottom,IsHitTestVisible=false};
            Grid.SetColumnSpan(line,3);Children.Add(line);
            Loaded+=delegate{ShowActive();};
        }
        void Step(int delta){
            if(choose!=null&&items.Length>0)choose((active+items.Length+delta)%items.Length);
        }
        // A label change can push the selected tab offscreen even without
        // navigation. Wait for WPF to measure the new widths and follow only
        // the final selection if several bumper presses came in together.
        internal void ShowActive(){
            if(followPending||active<0||active>=items.Length)return;
            followPending=true;
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded,(Action)delegate{
                followPending=false;
                if(!IsLoaded||!IsVisible||active<0||active>=items.Length||scroll.ScrollableWidth<=0)return;
                var item=items[active];
                double width=scroll.ViewportWidth;
                if(width<=0||item.ActualWidth<=0)return;
                double left=VisualTreeHelper.GetOffset(item).X;
                double right=left+item.ActualWidth;
                double offset=scroll.HorizontalOffset;
                // Keep enough space for the focus ring without moving an
                // already visible tab under the pointer.
                double margin=Math.Min(14,Math.Max(0,(width-item.ActualWidth)/2));
                double next=left<offset+margin?left-margin:
                    right>offset+width-margin?right+margin-width:offset;
                next=Math.Max(0,Math.Min(scroll.ScrollableWidth,next));
                if(Math.Abs(next-offset)>.25)scroll.ScrollToHorizontalOffset(next);
            });
        }
        internal bool Matches(string[] names){
            if(items.Length!=names.Length)return false;
            for(int i=0;i<names.Length;i++)if((string)items[i].Tag!=names[i])return false;
            return true;
        }
    }

    internal static void Categories(Panel panel,string[] names,int selected,Action<int> choose){
        Palette(panel);
        names=names??new string[0];
        var row=panel.Children.Count==1?panel.Children[0] as Tabs:null;
        if(row==null||!row.Matches(names)){
            panel.Children.Clear();row=new Tabs(panel,names);panel.Children.Add(row);
        }
        row.active=selected;row.choose=choose;
        for(int i=0;i<row.items.Length;i++)row.items[i].IsChecked=i==selected;
        if(row.IsLoaded)row.ShowActive();
    }

    internal sealed class Card:INotifyPropertyChanged {
        internal readonly Entry item;
        internal Card(Entry value){item=value;}
        public string Library{get{return item.source;}}
        public string DisplayName{get{return item.name;}}
        public bool IsInstalled{get{return item.start!=null;}}
        public bool InformationOnly{get{return ClassicArchive.Info(item);}}
        public bool Favorite{get;private set;}
        public ImageSource CoverImage{get;private set;}
        public string Awards{get;private set;}
        public event PropertyChangedEventHandler PropertyChanged;
        void Notify(string name){
            var changed=PropertyChanged;
            if(changed!=null)changed(this,new PropertyChangedEventArgs(name));
        }
        internal void Refresh(Func<Entry,ImageSource> cover,Func<Entry,string> awards){
            ImageSource image=cover==null?null:cover(item);
            if(image!=CoverImage){CoverImage=image;Notify("CoverImage");}
            string text=awards==null?null:awards(item);
            if(String.IsNullOrWhiteSpace(text))text="—";
            if(text!=Awards){Awards=text;Notify("Awards");}
            var test=ClassicRail.Favorite;
            bool marked=test!=null&&test(item);
            if(marked!=Favorite){Favorite=marked;Notify("Favorite");}
        }
    }

    // Gallery131.MoreContent, deliberately not a game and never passed to the cover resolver.
    static FrameworkElement MoreContent(){
        var content=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        var mark=new UniformGrid{Columns=2,Rows=2,Width=98,Height=98,Margin=new Thickness(0,0,0,20)};
        for(int i=0;i<4;i++){
            var dot=new Border{CornerRadius=new CornerRadius(10),Margin=new Thickness(4)};
            dot.SetResourceReference(Border.BackgroundProperty,i==3?"LumaAccent62":"LumaSecondary62");
            if(i==1){dot.RenderTransformOrigin=new Point(.5,.5);dot.RenderTransform=new RotateTransform(12,6,-12);}
            mark.Children.Add(dot);
        }
        content.Children.Add(mark);
        content.Children.Add(new TextBlock{Text="Ver todos",FontSize=32,FontWeight=FontWeights.Bold,Foreground=Brushes.White,HorizontalAlignment=HorizontalAlignment.Center});
        return new Border{Child=content,CornerRadius=new CornerRadius(12),
            Background=new LinearGradientBrush(Color.FromRgb(18,72,84),Color.FromRgb(27,30,67),55)};
    }

    sealed class Row:Grid {
        internal int active;
        internal Action<int> choose;
        internal readonly ListBoxItem[] tiles;
        internal readonly Card[] cards;
        Point pointer;
        bool mouseSelection,navigated;
        int lastNavigation;
        void PointAt(int index){
            if(choose==null)return;
            mouseSelection=true;
            try{choose(index);}finally{mouseSelection=false;}
        }
        internal void Select(int index){
            if(active!=index&&!mouseSelection&&IsLoaded){
                navigated=true;lastNavigation=Environment.TickCount;
                pointer=Mouse.GetPosition(Window.GetWindow(this));
            }
            active=index;
        }
        internal Row(Entry[] list){
            bool more=list.Length>Limit;
            Margin=new Thickness(more?24:0,0,more?24:0,0);
            Background=Brushes.Transparent;
            var strip=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
            cards=new Card[Math.Min(Limit,list.Length)];
            tiles=new ListBoxItem[cards.Length+(more?1:0)];
            for(int i=0;i<tiles.Length;i++){
                int n=i;
                var item=new ClassicTile{Width=234,Height=317,Template=Template("Frame"),IsTabStop=false,
                    Focusable=false,SnapsToDevicePixels=true,VerticalAlignment=VerticalAlignment.Center,
                    HorizontalContentAlignment=HorizontalAlignment.Stretch,VerticalContentAlignment=VerticalAlignment.Stretch,
                    Cursor=Cursors.Hand,Background=Brushes.Transparent};
                if(i<cards.Length){
                    var card=new Card(list[i]);cards[i]=card;
                    item.Content=new ContentControl{DataContext=card,Focusable=false,Template=Template("Paper")};
                    AutomationProperties.SetName(item,card.DisplayName);
                }else{
                    item.Content=MoreContent();
                    AutomationProperties.SetName(item,"Ver todos");
                }
                AutomationProperties.SetAutomationId(item,i<cards.Length?"ShelfTile"+i:"ShelfAll");
                item.Open=delegate{
                    if(n!=active)PointAt(n);
                    if(n==active)PointAt(n);
                };
                item.PreviewMouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){
                    e.Handled=true;if(e.ClickCount==1)PointAt(n);
                };
                item.PreviewMouseMove+=delegate(object sender,MouseEventArgs e){
                    // Gallery131 measures in window space so a moving tile cannot
                    // steal controller focus from the last game or Ver todos.
                    var window=Window.GetWindow(this);
                    if(window==null||!window.IsActive||e.LeftButton!=MouseButtonState.Released||e.RightButton!=MouseButtonState.Released)return;
                    var p=e.GetPosition(window);
                    bool recent=navigated&&unchecked((uint)(Environment.TickCount-lastNavigation))<240;
                    if((p-pointer).LengthSquared<(recent?32*32:16))return;
                    pointer=p;
                    if(n!=active)PointAt(n);
                };
                strip.Children.Add(item);tiles[i]=item;
            }
            if(more)Children.Add(new Viewbox{Child=strip,Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly});
            else Children.Add(new ScrollViewer{Content=strip,HorizontalScrollBarVisibility=ScrollBarVisibility.Hidden,
                VerticalScrollBarVisibility=ScrollBarVisibility.Disabled,Focusable=false});
            Loaded+=delegate{pointer=Mouse.GetPosition(Window.GetWindow(this));ShowActive();};
        }
        internal void ShowActive(){
            if(tiles.Length<=Limit&&active>=0&&active<tiles.Length)tiles[active].BringIntoView();
        }
        internal bool Matches(Entry[] list){
            if(tiles.Length!=Math.Min(Limit+1,list.Length))return false;
            for(int i=0;i<cards.Length;i++)if(!ReferenceEquals(cards[i].item,list[i]))return false;
            return true;
        }
        internal void Reveal(){
            if(!SystemParameters.ClientAreaAnimation||SystemParameters.HighContrast||Equals(TryFindResource("LumaScene120"),"still"))return;
            var move=new TranslateTransform();RenderTransform=move;
            var time=TimeSpan.FromMilliseconds(210);
            var ease=new CubicEase{EasingMode=EasingMode.EaseOut};
            move.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(13,0,time){EasingFunction=ease,FillBehavior=FillBehavior.Stop});
            BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.06,1,time){EasingFunction=ease,FillBehavior=FillBehavior.Stop});
        }
    }

    internal static void Shelf(Panel panel,Entry[] list,int selected,Func<Entry,ImageSource> cover,Func<Entry,string> awards,Action<int> choose){
        Palette(panel);
        list=list??new Entry[0];
        var host=panel.Parent as Grid;
        if(host!=null&&Grid.GetRow(panel)==2&&host.RowDefinitions.Count==3)
            host.RowDefinitions[2].Height=new GridLength(list.Length>Limit?280:375);
        var row=panel.Children.Count==1?panel.Children[0] as Row:null;
        bool replace=row==null||!row.Matches(list);
        if(replace){
            panel.Children.Clear();row=new Row(list);panel.Children.Add(row);
        }
        row.Select(selected);row.choose=choose;
        for(int i=0;i<row.cards.Length;i++)row.cards[i].Refresh(cover,awards);
        for(int i=0;i<row.tiles.Length;i++)row.tiles[i].IsSelected=i==selected;
        if(row.IsLoaded)row.ShowActive();
        if(replace&&list.Length>Limit)row.Reveal();
    }
}
