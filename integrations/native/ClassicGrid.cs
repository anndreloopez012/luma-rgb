using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Entry=NativeLibrary159.Entry;
using Keys=System.Windows.Forms.Keys;

// Adapted from Luma Deck's Gallery131. The gallery and the rail share the
// actual WPF templates. Neither the catalog nor user input can provide XAML.
internal sealed class ClassicGrid {
    const int Columns=8,Capacity=Columns*3;
    const string Letters="1234567890QWERTYUIOPASDFGHJKLÑZXCVBNM ⌫✓";
    readonly Grid host;
    readonly ContentControl scene;
    readonly Func<Entry,ImageSource> cover;
    readonly Func<Entry,string> awards;
    readonly Action<Entry,string> pick;
    readonly Action back;
    readonly UniformGrid tiles,keys;
    readonly TextBlock total,scope,queryText,typed,title,empty,position,page;
    readonly Border keyboard,progress;
    readonly Button favorite;
    readonly StackPanel details;
    readonly List<int> matches=new List<int>();
    readonly List<ClassicRail.Card> visible=new List<ClassicRail.Card>();
    Entry[] games=new Entry[0];
    string query="";
    int cursor,first,keyIndex,lastNavigation;
    Point pointer;
    bool navigated;

    internal bool Active{get;private set;}
    internal bool Typing{get{return Active&&keyboard.Visibility==Visibility.Visible;}}
    internal string Scope{get{return scope.Text;}set{scope.Text=String.IsNullOrWhiteSpace(value)?"Colección actual":value;}}
    internal IEnumerable<Entry> VisibleEntries{
        get{
            var entries=new Entry[visible.Count];
            for(int i=0;i<entries.Length;i++)entries[i]=visible[i].item;
            return entries;
        }
    }
    // This also fires for pointer-driven changes, which never enter Input().
    internal event Action PageChanged;
    internal event Action SelectionChanged;

    internal ClassicGrid(Grid host,Func<Entry,ImageSource> cover,Func<Entry,string> awards,Action<Entry,string> pick,Action back){
        this.host=host;this.cover=cover;this.awards=awards;this.pick=pick;this.back=back;
        host.Visibility=Visibility.Collapsed;
        ClassicRail.Palette(host);
        if(host.TryFindResource("LumaGlow62")==null)host.Resources["LumaGlow62"]=Color.FromRgb(0x65,0xff,0xe0);
        if(host.TryFindResource("LumaShine62")==null)host.Resources["LumaShine62"]=Color.FromRgb(0x83,0xd1,0xff);
        foreach(var name in new[]{"A","B","X","Y","LB","RB"}){
            if(host.TryFindResource("ButtonPrompt"+name)==null)host.Resources["ButtonPrompt"+name]=Prompt(name);
        }
        scene=new ContentControl{Template=ClassicRail.Template("Gallery"),Focusable=false};
        host.Children.Add(scene);scene.ApplyTemplate();
        tiles=Part<UniformGrid>("LumaTiles131");keys=Part<UniformGrid>("LumaKeys131");
        keyboard=Part<Border>("LumaKeyboard131");progress=Part<Border>("LumaProgress131");
        total=Part<TextBlock>("LumaTotal131");scope=Part<TextBlock>("LumaScope131");
        queryText=Part<TextBlock>("LumaQuery131");typed=Part<TextBlock>("LumaTyped131");
        title=Part<TextBlock>("LumaTitle131");empty=Part<TextBlock>("LumaEmpty131");
        position=Part<TextBlock>("LumaPosition131");page=Part<TextBlock>("LumaPage131");
        details=Part<StackPanel>("NativeDetails");favorite=Part<Button>("LumaGridFavorite118");
        AutomationProperties.SetAutomationId(favorite,"GridFavorite");
        Scope="Colección actual";
        Part<ContentControl>("LumaBack131").SetResourceReference(ContentControl.ContentTemplateProperty,"ButtonPromptB");
        Part<ContentControl>("LumaAccept131").SetResourceReference(ContentControl.ContentTemplateProperty,"ButtonPromptA");
        UpdateHints();
        Navigation("LumaSearch131","Buscar",ToggleKeys);
        Navigation("LumaExit131","Volver",Back);
        Navigation("LumaPrevious131","Página anterior",()=>MovePage(-1));
        Navigation("LumaNext131","Página siguiente",()=>MovePage(1));
        Click(details,()=>Choose("details"));
        favorite.Click+=delegate{Choose("favorite");};
        host.PreviewMouseWheel+=delegate(object sender,MouseWheelEventArgs e){
            if(!Active)return;
            e.Handled=true;if(!Typing&&e.Delta!=0)MovePage(e.Delta<0?1:-1);
        };
        BuildKeyboard();
    }

    void Navigation(string part,string name,Action action){
        var frame=Part<Border>(part);
        var content=frame.Child;frame.Child=null;
        var button=new Button{Content=content,Focusable=false,Cursor=Cursors.Hand,
            Template=new ControlTemplate(typeof(Button)){VisualTree=new FrameworkElementFactory(typeof(ContentPresenter))}};
        AutomationProperties.SetName(button,name);
        AutomationProperties.SetAutomationId(button,part+"Action");
        button.Click+=delegate{if(button.IsVisible&&Active)action();};
        frame.Child=button;
        Click(frame,action);
    }
    T Part<T>(string name) where T:FrameworkElement {
        var item=scene.Template.FindName(name,scene) as T;
        if(item==null)throw new InvalidOperationException("ClassicRail.xaml: "+name);
        return item;
    }
    // Standalone hosts can omit the gamepad resources supplied by the main shell.
    static DataTemplate Prompt(string label){
        bool letter=label.Length==1;
        var tint=label=="A"?Color.FromRgb(138,242,166):label=="B"?Color.FromRgb(255,143,149):
            label=="X"?Color.FromRgb(133,198,255):label=="Y"?Color.FromRgb(255,226,144):Color.FromRgb(131,209,255);
        var line=new SolidColorBrush(tint);line.Freeze();
        var view=new FrameworkElementFactory(typeof(Viewbox));
        var frame=new FrameworkElementFactory(typeof(Border));
        frame.SetValue(Border.CornerRadiusProperty,new CornerRadius(letter?17:8));
        frame.SetValue(Border.BorderThicknessProperty,new Thickness(1.6));
        frame.SetValue(Border.BorderBrushProperty,line);
        frame.SetResourceReference(Border.BackgroundProperty,"LumaGround62");
        frame.SetValue(FrameworkElement.HeightProperty,34d);
        frame.SetValue(FrameworkElement.MinWidthProperty,letter?34d:47d);
        frame.SetValue(Border.PaddingProperty,new Thickness(3,0,3,1));
        var text=new FrameworkElementFactory(typeof(TextBlock));
        text.SetValue(TextBlock.TextProperty,label);text.SetValue(TextBlock.ForegroundProperty,line);
        text.SetValue(TextBlock.FontSizeProperty,18d);text.SetValue(TextBlock.FontWeightProperty,FontWeights.Bold);
        text.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);
        text.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
        frame.AppendChild(text);view.AppendChild(frame);
        return new DataTemplate{VisualTree=view};
    }
    static void Click(FrameworkElement element,Action action){
        element.Cursor=Cursors.Hand;
        element.PreviewMouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){
            e.Handled=true;if(e.ClickCount==1)action();
        };
    }
    static void Reveal(FrameworkElement element,double x,double y,int ms){
        if(!SystemParameters.ClientAreaAnimation||SystemParameters.HighContrast||Equals(element.TryFindResource("LumaScene120"),"still"))return;
        var move=new TranslateTransform();element.RenderTransform=move;
        var time=TimeSpan.FromMilliseconds(ms);
        var ease=new CubicEase{EasingMode=EasingMode.EaseOut};
        move.BeginAnimation(TranslateTransform.XProperty,new DoubleAnimation(x,0,time){EasingFunction=ease,FillBehavior=FillBehavior.Stop});
        move.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(y,0,time){EasingFunction=ease,FillBehavior=FillBehavior.Stop});
        element.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.06,1,time){EasingFunction=ease,FillBehavior=FillBehavior.Stop});
    }

    internal void Open(Entry[] entries,int selected,bool search){
        games=entries??new Entry[0];query="";Active=true;
        host.Visibility=Visibility.Visible;keyboard.Visibility=Visibility.Collapsed;
        Filter(selected);Reveal(scene,0,26,265);
        if(search)ToggleKeys();
    }
    internal void Restore(){
        if(!Active)return;
        pointer=Mouse.GetPosition(Window.GetWindow(host));
        Reveal(scene,0,-16,200);
    }
    internal void Close(){
        if(!Active)return;
        Active=false;host.Visibility=Visibility.Collapsed;keyboard.Visibility=Visibility.Collapsed;
        visible.Clear();matches.Clear();tiles.Children.Clear();favorite.DataContext=null;
        games=new Entry[0];query="";first=-1;cursor=0;
    }
    void Back(){
        if(Typing){ToggleKeys();return;}
        if(query.Length>0){query="";Filter(Index);return;}
        Close();if(back!=null)back();
    }
    int Index{get{return matches.Count==0?-1:matches[cursor];}}
    internal Entry Current{get{return Active&&Index>=0?games[Index]:null;}}
    internal Entry Adjacent(Entry current,int delta){
        if(!Active||matches.Count==0)return null;
        int n=matches.FindIndex(i=>games[i]==current);
        if(n<0)return null;
        cursor=(n+matches.Count+delta)%matches.Count;
        Render();
        return Current;
    }
    internal void ReplaceEntries(Entry[] entries,string id=null){
        if(!Active)return;
        var keep=id==null?Current:Array.Find(entries,x=>x.id==id);
        int position=cursor;
        games=entries;
        Filter(Array.IndexOf(games,keep));
        if(keep!=null&&Array.IndexOf(games,keep)<0&&matches.Count>0){
            cursor=Math.Min(position,matches.Count-1);Render();
        }
    }
    void Choose(string action){
        if(!Active||Typing||Index<0||pick==null)return;
        pick(games[Index],action);
        if(action=="favorite")Refresh();
    }

    void Filter(int keep){
        matches.Clear();cursor=0;
        string term=query.Trim();
        for(int i=0;i<games.Length;i++){
            if(games[i]==null)continue;
            if(term.Length!=0&&CultureInfo.InvariantCulture.CompareInfo.IndexOf(games[i].name??"",term,
                CompareOptions.IgnoreCase|CompareOptions.IgnoreNonSpace)<0)continue;
            if(i==keep)cursor=matches.Count;
            matches.Add(i);
        }
        first=-1;
        queryText.Text=query.Length==0?"Buscar por título":query;
        typed.Text=queryText.Text+"    ·    "+matches.Count;
        total.Text=term.Length==0?matches.Count.ToString():matches.Count+" / "+games.Length;
        Render();
    }
    void MovePage(int direction){
        int target=cursor/Capacity+direction;
        if(!Typing&&target>=0&&target*Capacity<matches.Count)Move(direction*Capacity);
    }
    void Move(int delta){
        if(matches.Count==0)return;
        if(delta==Columns&&cursor/Columns==(matches.Count-1)/Columns)return;
        if(delta==-Columns&&cursor<Columns)return;
        int next=Math.Max(0,Math.Min(matches.Count-1,cursor+delta));
        if(cursor==next)return;
        cursor=next;Render();
    }
    void AddTile(int n){
        var card=new ClassicRail.Card(games[matches[n]]);
        // Late pointer or accessibility events from a replaced page must
        // never select a different game now occupying the same cell.
        Func<bool> current=()=>Active&&!Typing&&n>=first&&n<first+visible.Count&&
            n<matches.Count&&visible[n-first]==card&&games[matches[n]]==card.item;
        var paper=new ContentControl{DataContext=card,Focusable=false,Template=ClassicRail.Template("Paper")};
        var tile=new ClassicTile{Content=paper,MaxWidth=210,Template=ClassicRail.Template("Frame"),
            IsTabStop=false,Focusable=false,SnapsToDevicePixels=true,Cursor=Cursors.Hand,
            HorizontalContentAlignment=HorizontalAlignment.Stretch,VerticalContentAlignment=VerticalAlignment.Stretch};
        AutomationProperties.SetName(tile,card.DisplayName);
        tile.PreviewMouseMove+=delegate(object sender,MouseEventArgs e){
            if(n==cursor||!current()||e.LeftButton!=MouseButtonState.Released||e.RightButton!=MouseButtonState.Released)return;
            var window=Window.GetWindow(host);
            if(window==null||!window.IsActive)return;
            bool recent=navigated&&unchecked((uint)(Environment.TickCount-lastNavigation))<240;
            if((pointer-e.GetPosition(window)).LengthSquared<(recent?32*32:16))return;
            cursor=n;Render();
        };
        AutomationProperties.SetAutomationId(tile,"GridTile"+n);
        tile.Open=()=>{if(current()){cursor=n;Render();Choose("details");}};
        Click(tile,tile.Open);
        tiles.Children.Add(tile);visible.Add(card);
        paper.ApplyTemplate();
        var image=paper.Template.FindName("PART_ImageCover",paper) as Image;
        if(image!=null)image.Stretch=Stretch.Uniform;
    }
    void Render(){
        int start=cursor/Capacity*Capacity,count=matches.Count;
        bool changed=first!=start;
        if(changed){
            int prior=first;first=start;
            tiles.Children.Clear();visible.Clear();
            for(int n=start;n<Math.Min(start+Capacity,count);n++)AddTile(n);
            Refresh();
            if(prior>=0)Reveal(tiles,prior<first?42:-42,0,190);
            else Reveal(tiles,0,18,230);
        }
        for(int i=0;i<tiles.Children.Count;i++)((ListBoxItem)tiles.Children[i]).IsSelected=first+i==cursor;
        favorite.DataContext=count==0?null:visible[cursor-first];
        FavoriteStatus();
        favorite.Visibility=details.Visibility=count==0?Visibility.Collapsed:Visibility.Visible;
        title.Text=count==0?"":games[Index].name;
        position.Text=count==0?"SIN RESULTADOS":(cursor+1)+"  /  "+count;
        page.Text=count==0?"0 / 0":(first/Capacity+1)+"  /  "+((count+Capacity-1)/Capacity);
        progress.Width=count==0?0:1768.0*(cursor+1)/count;
        empty.Visibility=count==0?Visibility.Visible:Visibility.Collapsed;
        pointer=Mouse.GetPosition(Window.GetWindow(host));
        Reveal(title,0,5,130);
        var notify=PageChanged;if(changed&&notify!=null)notify();
        var select=SelectionChanged;if(select!=null)select();
    }
    internal void Refresh(){
        if(!Active)return;
        foreach(var card in visible)card.Refresh(cover,awards);
        FavoriteStatus();
    }
    void FavoriteStatus(){
        var selected=favorite.DataContext as ClassicRail.Card;
        favorite.IsEnabled=selected!=null&&!Typing;
        bool marked=selected!=null&&selected.Favorite;
        AutomationProperties.SetName(favorite,selected==null?"Favorito":
            (marked?"Quitar de favoritos · ":"Añadir a favoritos · ")+selected.DisplayName);
        AutomationProperties.SetItemStatus(favorite,selected==null?"":marked?"Favorito":"Sin marcar");
    }

    void UpdateHints(){
        Part<TextBlock>("LumaTypingHint131").Text=Skin62.Prompt("A   Escribir     X   Borrar     Y   Ver resultados     B   Volver");
        AutomationProperties.SetHelpText(favorite,Skin62.Prompt("X   Favorito")+"   ·   F8");
    }
    void ToggleKeys(){
        keyboard.Visibility=Typing?Visibility.Collapsed:Visibility.Visible;
        FavoriteStatus();
        if(Typing){UpdateHints();keyIndex=10;PaintKeys();Reveal(keys,0,10,150);}
        pointer=Mouse.GetPosition(Window.GetWindow(host));
    }
    void BuildKeyboard(){
        for(int i=0;i<Letters.Length;i++){
            int n=i;
            var cell=new Border{CornerRadius=new CornerRadius(18),Margin=new Thickness(6)};
            cell.Child=new TextBlock{Text=Letters[n]==' '?"Espacio":Letters[n].ToString(),FontSize=Letters[n]==' '?19:32,
                FontFamily=new FontFamily("Segoe UI Symbol, Segoe UI"),FontWeight=FontWeights.Bold,
                VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
            Click(cell,()=>{keyIndex=n;PaintKeys();Letter();});
            keys.Children.Add(cell);
        }
    }
    void PaintKeys(){
        var normal=new SolidColorBrush(Color.FromRgb(32,56,80));normal.Freeze();
        for(int i=0;i<keys.Children.Count;i++){
            var box=(Border)keys.Children[i];
            box.Background=i==keyIndex?Brushes.Aquamarine:normal;
            ((TextBlock)box.Child).Foreground=i==keyIndex?Brushes.MidnightBlue:Brushes.White;
        }
    }
    void Letter(){
        char c=Letters[keyIndex];
        if(c=='✓')ToggleKeys();
        else if(c=='⌫')Delete();
        else Append(c.ToString());
    }
    void Delete(){
        if(query.Length==0)return;
        query=query.Substring(0,query.Length-1);Filter(Index);
    }
    // Physical keyboard text comes through the shell's text event. Mixing it
    // with button IDs would make the letters X and Y impossible to search for.
    internal void Append(string text){
        if(!Active||String.IsNullOrEmpty(text)||query.Length+text.Length>64)return;
        foreach(char c in text)if(Char.IsControl(c)||Char.IsSurrogate(c))return;
        query+=text;Filter(Index);
    }
    internal void Input(Keys k){
        if(!Active)return;
        lastNavigation=Environment.TickCount;navigated=true;pointer=Mouse.GetPosition(Window.GetWindow(host));
        switch(k){
            case Keys.Escape:case Keys.B:Back();return;
            case Keys.A:case Keys.Enter:if(Typing)Letter();else Choose("details");return;
            case Keys.Tab:case Keys.Y:ToggleKeys();return;
            case Keys.Back:case Keys.Delete:Delete();return;
            case Keys.X:if(Typing)Delete();else Choose("favorite");return;
            case Keys.F8:Choose("favorite");return;
            case Keys.PageUp:case Keys.BrowserBack:MovePage(-1);return;
            case Keys.PageDown:case Keys.BrowserForward:MovePage(1);return;
        }
        if(Typing){
            int delta=k==Keys.Left?-1:k==Keys.Right?1:k==Keys.Down?10:k==Keys.Up?-10:0;
            keyIndex=(keyIndex+delta+Letters.Length)%Letters.Length;PaintKeys();return;
        }
        Move(k==Keys.Left?-1:k==Keys.Right?1:k==Keys.Up?-Columns:k==Keys.Down?Columns:
            k==Keys.Home?-cursor:k==Keys.End?matches.Count:0);
    }
}
