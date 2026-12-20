using System;
using System.Linq;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Keys=System.Windows.Input.Key;

public sealed partial class LumaCollections {
    Gallery131 gallery131;
    void ConnectGallery131(ListBox list){
        if(gallery131!=null && gallery131.Library==list)return;
        var root=ConsoleRoot();
        if(root==null || FindElement(root,"LumaGallery131")==null)return;
        try{
            if(gallery131!=null)gallery131.Detach();
            gallery131=new Gallery131(list,root,ScheduleCards,delegate(string line){logger.Info("Luma · galería "+line);},delegate{
                var presetId=api.MainView.GetActiveFilterPreset();
                var preset=api.MainView.GetSortedFilterFullscreenPresets().FirstOrDefault(p=>p.Id==presetId);
                return preset==null?"":preset.Name;
            });
        }catch(Exception ex){logger.Warn("Luma · galería "+ex.GetType().Name);}
    }

    // Keep Playnite's filtered/sorted view, real entries and selection intact. The
    // 11th tile is a separate focus target, never a game or a database record.
    internal sealed class Gallery131 {
        internal const int Limit=10, Columns=8, Capacity=Columns*3;
        internal readonly ListBox Library;
        readonly Grid shelf,layer,scene,moreScene;
        readonly UniformGrid tiles,keys;
        readonly Border keyboard,progress;
        readonly FrameworkElement browse;
        readonly TextBlock total,page,title,position,scope,queryText,typed;
        readonly ButtonBase details;
        readonly Func<string> category;
        readonly TextBlock empty;
        readonly Action badges;
        readonly Action<string> log;
        readonly GameCenter.InputPair pair=new GameCenter.InputPair();
        readonly List<ListBoxItem> row=new List<ListBoxItem>();
        readonly List<int> matches=new List<int>();
        readonly List<string> names=new List<string>();
        readonly ListBoxItem more;
        readonly string confirm,cancel;
        readonly RowDefinition shelfLine;
        readonly GridLength oldHeight;
        int cursor,first=-1,keyIndex;
        bool detached,pending,active,atEnd,insideDetail,changing;
        string query="";
        object anchor,prior;
        const string Letters="1234567890QWERTYUIOPASDFGHJKLÑZXCVBNM ⌫✓";
        internal FrameworkElement VisibleCards {
            get {return active ? (FrameworkElement)tiles : row.Count>0 ? (FrameworkElement)shelf : Library;}
        }
        internal static string NameOf(object entry,string property){
            if(entry==null)return "";
            var p=TypeDescriptor.GetProperties(entry)[property];
            return p==null?"":Convert.ToString(p.GetValue(entry));
        }
        static bool Animations {get{return SystemParameters.ClientAreaAnimation&&!SystemParameters.HighContrast;}}
        static void Reveal(FrameworkElement target,double x,double y,int duration){
            if(!Animations)return;
            var move=new TranslateTransform();
            target.RenderTransform=move;
            var time=TimeSpan.FromMilliseconds(duration);
            var ease=new CubicEase{EasingMode=EasingMode.EaseOut};
            move.BeginAnimation(TranslateTransform.XProperty,new DoubleAnimation(x,0,time){EasingFunction=ease,FillBehavior=FillBehavior.Stop});
            move.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(y,0,time){EasingFunction=ease,FillBehavior=FillBehavior.Stop});
            target.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.06,1,time){EasingFunction=ease,FillBehavior=FillBehavior.Stop});
        }
        static void Click(FrameworkElement element,Action action){
            element.Cursor=Cursors.Hand;
            element.PreviewMouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){e.Handled=true;action();};
        }
        static T Part<T>(Grid root,string name) where T:FrameworkElement {
            var part=FindElement(root,name) as T;
            if(part==null)throw new InvalidOperationException("Falta "+name);
            return part;
        }
        internal Gallery131(ListBox list,Grid root,Action refresh,Action<string> diagnostic,Func<string> activeCategory){
            Library=list;badges=refresh;log=diagnostic;
            shelf=Part<Grid>(root,"LumaShelf131");
            layer=Part<Grid>(root,"LumaGallery131");
            scene=Part<Grid>(root,"scene");
            moreScene=Part<Grid>(root,"LumaMoreHero131");
            browse=Part<TextBlock>(root,"LumaBrowse131");
            shelfLine=((Grid)VisualTreeHelper.GetParent(shelf)).RowDefinitions[2];oldHeight=shelfLine.Height;
            category=activeCategory;
            empty=Part<TextBlock>(layer,"LumaEmpty131");
            details=Part<ButtonBase>(root,"PART_ButtonDetails");
            tiles=Part<UniformGrid>(layer,"LumaTiles131");
            keys=Part<UniformGrid>(layer,"LumaKeys131");
            keyboard=Part<Border>(layer,"LumaKeyboard131");
            total=Part<TextBlock>(layer,"LumaTotal131");
            page=Part<TextBlock>(layer,"LumaPage131");
            position=Part<TextBlock>(layer,"LumaPosition131");
            progress=Part<Border>(layer,"LumaProgress131");
            title=Part<TextBlock>(layer,"LumaTitle131");
            scope=Part<TextBlock>(layer,"LumaScope131");
            queryText=Part<TextBlock>(layer,"LumaQuery131");
            typed=Part<TextBlock>(layer,"LumaTyped131");
            var gesture=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("Playnite.Input.GameControllerGesture")).FirstOrDefault(t=>t!=null);
            var prop=gesture==null?null:gesture.GetProperty("ConfirmationBinding");
            confirm=prop!=null&&Convert.ToString(prop.GetValue(null,null))=="B"?"B":"A";
            cancel=confirm=="A"?"B":"A";
            Part<ContentControl>(layer,"LumaBack131").SetResourceReference(ContentControl.ContentTemplateProperty,"ButtonPrompt"+cancel);
            Part<ContentControl>(layer,"LumaAccept131").SetResourceReference(ContentControl.ContentTemplateProperty,"ButtonPrompt"+confirm);
            Part<TextBlock>(layer,"LumaTypingHint131").Text=Skin62.Prompt(confirm+"   Escribir     X   Borrar     Y   Ver resultados     "+cancel+"   Volver");
            more=Tile(null);
            more.Content=MoreContent();
            more.ContentTemplate=null;
            more.Focusable=true;
            System.Windows.Automation.AutomationProperties.SetName(more,"Ver todos");
            more.PreviewMouseLeftButtonDown+=OpenFromMore;
            more.PreviewKeyDown+=MoreKey;
            more.KeyDown+=MorePad;
            Click(Part<Border>(layer,"LumaExit131"),Back);
            Click(Part<Border>(layer,"LumaPrevious131"),delegate{MovePage(-1);});
            Click(Part<Border>(layer,"LumaNext131"),delegate{MovePage(1);});
            Click(Part<Border>(layer,"LumaSearch131"),ToggleKeys);
            BuildKeyboard();
            layer.PreviewKeyDown+=KeyDown;
            layer.KeyDown+=PadDown;
            layer.PreviewTextInput+=Type;
            layer.PreviewMouseWheel+=Wheel;
            layer.PreviewMouseRightButtonDown+=delegate(object s,MouseButtonEventArgs e){e.Handled=true;Back();};
            shelf.PreviewMouseWheel+=Wheel;
            browse.Cursor=Cursors.Hand;browse.ToolTip="Ver todos los juegos de esta colección";
            browse.PreviewMouseLeftButtonDown+=Browse;
            Library.PreviewKeyDown+=Edge;
            Library.SelectionChanged+=Selected;
            Library.IsVisibleChanged+=Visible;
            Library.Unloaded+=Unload;
            ((INotifyCollectionChanged)Library.Items).CollectionChanged+=Changed;
            Refresh();
        }
        ListBoxItem Tile(object entry){
            var item=new ListBoxItem{Content=entry,DataContext=entry,Focusable=false,
                IsTabStop=false,HorizontalContentAlignment=HorizontalAlignment.Stretch,
                VerticalContentAlignment=VerticalAlignment.Stretch,
                Style=Library.ItemContainerStyle,ContentTemplate=Library.ItemTemplate};
            if(entry!=null)System.Windows.Automation.AutomationProperties.SetName(item,NameOf(entry,"DisplayName"));
            return item;
        }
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
        void Unload(object s,RoutedEventArgs e){Detach();}
        internal void Detach(){
            if(detached)return;
            detached=true;active=false;atEnd=false;
            ((INotifyCollectionChanged)Library.Items).CollectionChanged-=Changed;
            Library.Unloaded-=Unload;
            Library.IsVisibleChanged-=Visible;
            Library.SelectionChanged-=Selected;
            Library.PreviewKeyDown-=Edge;
            browse.PreviewMouseLeftButtonDown-=Browse;
            shelf.PreviewMouseWheel-=Wheel;
            layer.PreviewKeyDown-=KeyDown;
            layer.KeyDown-=PadDown;
            layer.PreviewTextInput-=Type;
            layer.PreviewMouseWheel-=Wheel;
            layer.Visibility=Visibility.Collapsed;
            RestoreRow();
        }
        void RestoreRow(){
            shelf.Visibility=Visibility.Collapsed;
            shelf.Children.Clear();row.Clear();
            shelfLine.Height=oldHeight;
            Library.ClearValue(UIElement.OpacityProperty);
            Library.ClearValue(UIElement.IsHitTestVisibleProperty);
            Hero(false);
        }
        void Changed(object s,NotifyCollectionChangedEventArgs e){
            if(pending||detached)return;
            pending=true;
            Library.Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(delegate{
                pending=false;
                if(detached)return;
                try{Refresh();}catch(Exception ex){log("vista nativa "+ex.GetType().Name);Detach();}
            }));
        }
        void Refresh(){
            int count=Library.Items.Count;
            if(!active&&atEnd){Hero(false);RestoreFocus();}
            if(count<=Limit||Library.ItemTemplate==null){
                RestoreRow();
            }else{
                bool same=row.Count==Limit;
                for(int i=0;same&&i<Limit;i++)same=ReferenceEquals(row[i].Content,Library.Items[i]);
                if(!same){
                    var strip=new StackPanel{Orientation=Orientation.Horizontal};
                    shelf.Children.Clear();row.Clear();
                    var parent=more.Parent as Panel;
                    if(parent!=null)parent.Children.Remove(more);
                    for(int i=0;i<Limit;i++){
                        int n=i;
                        var tile=Tile(Library.Items[i]);
                        tile.Width=234;tile.Height=317;
                        tile.PreviewMouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){
                            e.Handled=true;
                            if(!Select(n,tile.Content))return;
                            if(e.ClickCount==2)Details(tile.Content);
                        };
                        tile.PreviewMouseRightButtonDown+=delegate{Select(n,tile.Content);};
                        strip.Children.Add(tile);row.Add(tile);
                    }
                    more.Width=234;more.Height=317;
                    strip.Children.Add(more);
                    shelf.Children.Add(new Viewbox{Child=strip,Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly});
                }
                shelfLine.Height=new GridLength(280);
                shelf.Visibility=Visibility.Visible;
                Library.Opacity=0;Library.IsHitTestVisible=false;
                Part<TextBlock>(moreScene,"LumaMoreCount131").Text=count+" juegos   ·   Explora la colección completa";
                PaintRow();
            }
            if(active){
                if(count==0)Close();
                else Filter(true);
            }
            if(!active&&!insideDetail&&Library.SelectedIndex>=Limit&&row.Count>0)Select(0,row[0].Content);
            badges();
            log("colección="+count+" fila="+(row.Count>0?"10+1":"nativa"));
        }
        void PaintRow(){
            for(int i=0;i<row.Count;i++)row[i].IsSelected=!atEnd&&Library.SelectedIndex==i;
            more.IsSelected=atEnd;
        }
        void Hero(bool show){
            atEnd=show;
            moreScene.Visibility=show?Visibility.Visible:Visibility.Collapsed;
            scene.Opacity=show?0:1;
            scene.IsHitTestVisible=!show;
            PaintRow();
            if(show)Reveal(moreScene,25,0,210);
        }
        void RestoreFocus(){
            if(!Library.IsVisible||!Library.IsEnabled)return;
            var item=Library.ItemContainerGenerator.ContainerFromIndex(Library.SelectedIndex) as UIElement;
            if(item==null||!item.Focus())Library.Focus();
        }
        bool Select(int n,object entry){
            if(pending||n<0||n>=Library.Items.Count||!ReferenceEquals(entry,Library.Items[n]))return false;
            Hero(false);
            changing=true;
            try{
                Library.SetCurrentValue(Selector.SelectedItemProperty,entry);
                if(!active){Library.ScrollIntoView(entry);RestoreFocus();}
            }finally{changing=false;}
            PaintRow();
            return ReferenceEquals(Library.SelectedItem,entry);
        }
        void Selected(object s,SelectionChangedEventArgs e){
            if(e.OriginalSource!=Library||active||pending||changing||detached||row.Count==0)return;
            if(atEnd)Hero(false);
            PaintRow();
            if(Library.SelectedIndex>=Limit&&Library.IsVisible){
                Library.Dispatcher.BeginInvoke(DispatcherPriority.Input,new Action(delegate{
                    if(!active&&!pending&&!detached&&Library.SelectedIndex>=Limit)End();
                }));
            }
        }
        void End(){
            if(row.Count==0||pending||!Library.IsVisible||active)return;
            if(Library.SelectedIndex!=Limit-1&&!Select(Limit-1,row[Limit-1].Content))return;
            Hero(true);
            if(!more.Focus())Hero(false);
        }
        void Edge(object s,KeyEventArgs e){
            if(active||e.Handled||row.Count==0||pending||Keyboard.Modifiers!=ModifierKeys.None)return;
            if(e.Key==Keys.End||e.Key==Keys.PageDown||e.Key==Keys.Right&&Library.SelectedIndex==Limit-1){
                e.Handled=true;End();
            }else if(e.Key==Keys.Left&&Library.SelectedIndex==0)e.Handled=true;
        }
        void MoreKey(object s,KeyEventArgs e){
            if(!atEnd||active)return;
            switch(e.Key){
                case Keys.Enter:case Keys.Space:e.Handled=true;if(!e.IsRepeat)Open();break;
                case Keys.Home:case Keys.PageUp:e.Handled=true;Select(0,row[0].Content);break;
                case Keys.Left:case Keys.Back:case Keys.Escape:e.Handled=true;Select(Limit-1,row[Limit-1].Content);break;
                case Keys.Right:case Keys.End:case Keys.PageDown:e.Handled=true;break;
            }
        }
        void MorePad(object s,KeyEventArgs e){
            if(!atEnd||active||e.Handled)return;
            string pad=Pad(e);
            if(pad==confirm){e.Handled=true;Open();}
            else if(pad==cancel||pad=="Back"){e.Handled=true;Select(Limit-1,row[Limit-1].Content);}
            else if(pad=="X"||pad=="DPadRight"||pad=="LeftStickRight")e.Handled=true;
        }
        void Wheel(object s,MouseWheelEventArgs e){
            e.Handled=true;
            if(e.Delta==0||pending||detached)return;
            int dir=e.Delta<0?1:-1;
            if(active){if(!Typing)MovePage(dir);return;}
            int n=Math.Max(0,(atEnd?Limit:Library.SelectedIndex)+dir);
            if(n>=Limit)End();
            else if(n<row.Count)Select(n,row[n].Content);
        }
        void Browse(object s,MouseButtonEventArgs e){e.Handled=true;Open();}
        void OpenFromMore(object s,MouseButtonEventArgs e){e.Handled=true;End();Open();}

        internal bool Open(){
            if(active||detached||pending||!Library.IsVisible||Library.Items.Count==0)return false;
            fromEnd=atEnd;prior=Library.SelectedItem;
            anchor=atEnd?null:prior;
            query="";cursor=0;first=-1;active=true;insideDetail=false;
            layer.Visibility=Visibility.Visible;
            keyboard.Visibility=Visibility.Collapsed;
            Filter(true);
            layer.Focus();Keyboard.Focus(layer);
            Reveal(layer,0,26,265);
            log("abierta juegos="+matches.Count);
            return true;
        }
        void Close(){
            if(!active)return;
            active=false;insideDetail=false;
            layer.Visibility=Visibility.Collapsed;
            tiles.Children.Clear();matches.Clear();names.Clear();
            keyboard.Visibility=Visibility.Collapsed;
            int index=prior==null?-1:Library.Items.IndexOf(prior);
            if(index>=0&&index<Limit)Select(index,prior);
            else if(row.Count>0)Select(0,row[0].Content);
            else RestoreFocus();
            if(fromEnd&&row.Count>0)End();
            fromEnd=false;
            anchor=null;prior=null;
            Reveal(shelf,0,-11,175);
            badges();log("cerrada");
        }
        bool fromEnd;
        void Visible(object s,DependencyPropertyChangedEventArgs e){
            if(!active||!Library.IsVisible||detached)return;
            Library.Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle,new Action(delegate{
                if(active&&Library.IsVisible&&!detached){
                    insideDetail=false;
                    layer.Visibility=Visibility.Visible;
                    layer.Focus();Keyboard.Focus(layer);Reveal(layer,0,-16,200);badges();
                }
            }));
        }
        void Details(object entry){
            if(pending||entry==null||!ReferenceEquals(entry,Library.SelectedItem)||!Library.IsVisible)return;
            var action=details.Command;
            if(action==null||!action.CanExecute(details.CommandParameter))return;
            if(active){insideDetail=true;layer.Visibility=Visibility.Collapsed;}
            action.Execute(details.CommandParameter);
            if(active&&insideDetail&&Library.IsVisible)Visible(null,new DependencyPropertyChangedEventArgs());
        }
        internal static bool Match(string title,string query){
            return CultureInfo.InvariantCulture.CompareInfo.IndexOf(title,query,CompareOptions.IgnoreCase|CompareOptions.IgnoreNonSpace)>=0;
        }
        void Filter(bool rebuild){
            var keep=anchor;
            int count=Library.Items.Count;
            if(rebuild){
                string label="";
                try{label=category();}catch{ /* Collection rebuild in progress. */ }
                switch(label){
                    case "All":label="Todos los juegos";break;
                    case "Installed":label="Instalados";break;
                    case "Favorites":label="Favoritos";break;
                    case "Recently Played":label="Recientes";break;
                }
                scope.Text=String.IsNullOrWhiteSpace(label)?"Colección actual":label;
                names.Clear();
                for(int i=0;i<count;i++){
                    var name=NameOf(Library.Items[i],"DisplayName");
                    names.Add(name.Length==0?NameOf(Library.Items[i],"Name"):name);
                }
            }
            matches.Clear();cursor=0;
            var term=query.Trim();
            for(int i=0;i<names.Count;i++){
                if(term.Length!=0&&!Match(names[i],term))continue;
                if(keep!=null&&ReferenceEquals(keep,Library.Items[i]))cursor=matches.Count;
                matches.Add(i);
            }
            first=-1;
            queryText.Text=query.Length==0?"Buscar por título":query;
            typed.Text=(query.Length==0?"Buscar por título":query)+"    ·    "+matches.Count;
            total.Text=term.Length==0?count.ToString():matches.Count+" / "+count;
            Render();
        }
        internal int Index {get{return matches.Count==0?-1:matches[cursor];}}
        internal static int Step(int index,int count,int delta){
            if(count<=0)return 0;
            if(delta==Columns&&index/Columns==(count-1)/Columns)return index;
            if(delta==-Columns&&index<Columns)return index;
            return Math.Max(0,Math.Min(count-1,index+delta));
        }
        void MovePage(int dir){
            if(Typing||!active||pending)return;
            int target=cursor/Capacity+dir;
            if(target<0||target*Capacity>=matches.Count)return;
            Move(dir*Capacity);
        }
        void Move(int delta){
            int next=Step(cursor,matches.Count,delta);
            if(next==cursor)return;
            cursor=next;Render();
        }
        void Render(){
            int start=cursor/Capacity*Capacity;
            int count=matches.Count;
            if(first!=start){
                var old=first;
                first=start;
                tiles.Children.Clear();
                for(int i=start;i<Math.Min(start+Capacity,count);i++){
                    int n=i;
                    var tile=Tile(Library.Items[matches[n]]);
                    tile.MaxWidth=210;
                    tile.PreviewMouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){
                        e.Handled=true;
                        if(!pending&&active&&n<matches.Count){cursor=n;Render();Activate();}
                    };
                    tile.Loaded+=delegate{
                        var image=FindElement(tile,"PART_ImageCover") as Image;
                        if(image!=null)image.Stretch=Stretch.Uniform;
                    };
                    tiles.Children.Add(tile);
                }
                if(old>=0)Reveal(tiles,old<first?42:-42,0,190);
                else Reveal(tiles,0,18,230);
                badges();
            }
            int j=0;
            foreach(ListBoxItem tile in tiles.Children)tile.IsSelected=first+j++==cursor;
            anchor=Index<0?null:Library.Items[Index];
            title.Text=Index<0?"":names[Index];
            position.Text=count==0?"SIN RESULTADOS":(cursor+1)+"  /  "+count;
            page.Text=count==0?"0 / 0":(first/Capacity+1)+"  /  "+((count+Capacity-1)/Capacity);
            progress.Width=count==0?0:1768.0*(cursor+1)/count;
            empty.Visibility=count==0?Visibility.Visible:Visibility.Collapsed;
            Reveal(title,0,5,130);
        }
        void Activate(){
            if(Index<0||pending||insideDetail)return;
            if(Select(Index,anchor))Details(anchor);
        }
        bool Typing {get{return keyboard.Visibility==Visibility.Visible;}}
        void ToggleKeys(){
            keyboard.Visibility=Typing?Visibility.Collapsed:Visibility.Visible;
            if(Typing){keyIndex=10;PaintKeys();Reveal(keys,0,10,150);}
            layer.Focus();
        }
        void BuildKeyboard(){
            for(int i=0;i<Letters.Length;i++){
                int n=i;
                var cell=new Border{CornerRadius=new CornerRadius(18),Margin=new Thickness(6)};
                cell.Child=new TextBlock{Text=Letters[n]==' '?"Espacio":Letters[n].ToString(),FontSize=Letters[n]==' '?19:32,
                    FontFamily=new FontFamily("Segoe UI Symbol, Segoe UI"),FontWeight=FontWeights.Bold,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
                Click(cell,delegate{keyIndex=n;PaintKeys();Letter();});
                keys.Children.Add(cell);
            }
        }
        void PaintKeys(){
            for(int i=0;i<keys.Children.Count;i++){
                var box=(Border)keys.Children[i];
                box.Background=i==keyIndex?Brushes.Aquamarine:new SolidColorBrush(Color.FromRgb(32,56,80));
                ((TextBlock)box.Child).Foreground=i==keyIndex?Brushes.MidnightBlue:Brushes.White;
            }
        }
        void Letter(){
            var c=Letters[keyIndex];
            if(c=='✓')ToggleKeys();
            else if(c=='⌫')Delete();
            else Append(c.ToString());
        }
        void Delete(){
            if(query.Length==0)return;
            query=query.Substring(0,query.Length-1);Filter(false);
        }
        void Append(string text){
            if(pending||String.IsNullOrEmpty(text)||query.Length+text.Length>64||text.Any(c=>Char.IsControl(c)||Char.IsSurrogate(c)))return;
            query+=text;Filter(false);
        }
        void Type(object s,TextCompositionEventArgs e){
            if(!active||insideDetail||pending)return;
            if(Keyboard.Modifiers==ModifierKeys.None||Keyboard.Modifiers==ModifierKeys.Shift){
                e.Handled=true;Append(e.Text);
            }
        }
        void Back(){
            if(Typing)ToggleKeys();
            else if(query.Length>0){query="";Filter(false);}
            else Close();
        }
        void KeyDown(object s,KeyEventArgs e){
            if(!active||pending||insideDetail||e.Key==Keys.None)return;
            if(Keyboard.Modifiers!=ModifierKeys.None)return;
            string cmd;
            switch(e.Key){
                case Keys.Enter:cmd="Enter";break;
                case Keys.Escape:cmd="Exit";break;
                case Keys.Back:cmd="Delete";break;
                case Keys.Tab:cmd="Find";break;
                case Keys.PageDown:cmd="PageDown";break;
                case Keys.PageUp:cmd="PageUp";break;
                case Keys.Home:case Keys.End:case Keys.Left:case Keys.Right:case Keys.Up:case Keys.Down:cmd=e.Key.ToString();break;
                default:return;
            }
            e.Handled=true;
            if(e.IsRepeat&&(cmd=="Enter"||cmd=="Exit"||cmd=="Find"))return;
            Input(cmd,false);
        }
        void PadDown(object s,KeyEventArgs e){
            string pad=Pad(e);
            if(pad==""||!active||pending||insideDetail)return;
            e.Handled=true;
            if(pad==confirm){Input("Enter",true);return;}
            if(pad==cancel||pad=="Back"){Input("Exit",true);return;}
            switch(pad){
                case "Y":Input("Find",true);break;
                case "X":Input("Delete",true);break;
                case "LeftShoulder":case "TriggerLeft":Input("PageUp",true);break;
                case "RightShoulder":case "TriggerRight":Input("PageDown",true);break;
                case "DPadLeft":case "LeftStickLeft":Input("Left",true);break;
                case "DPadRight":case "LeftStickRight":Input("Right",true);break;
                case "DPadUp":case "LeftStickUp":Input("Up",true);break;
                case "DPadDown":case "LeftStickDown":Input("Down",true);break;
            }
        }
        internal void Input(string cmd,bool pad){
            if(!active||insideDetail||pending||!pair.Accept(cmd,pad,Environment.TickCount))return;
            switch(cmd){
                case "Exit":Back();return;
                case "Enter":if(Typing)Letter();else Activate();return;
                case "Find":ToggleKeys();return;
                case "Delete":Delete();return;
                case "PageUp":MovePage(-1);return;
                case "PageDown":MovePage(1);return;
            }
            if(Typing){
                int delta=cmd=="Left"?-1:cmd=="Right"?1:cmd=="Down"?10:cmd=="Up"?-10:0;
                keyIndex=(keyIndex+delta+Letters.Length)%Letters.Length;PaintKeys();return;
            }
            Move(cmd=="Left"?-1:cmd=="Right"?1:cmd=="Up"?-Columns:cmd=="Down"?Columns:cmd=="Home"?-cursor:cmd=="End"?matches.Count:0);
        }
    }
}
