using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using System.Threading;
using System.Threading.Tasks;
using Playnite.SDK;
using Playnite.SDK.Events;
using Playnite.SDK.Models;
using Playnite.SDK.Plugins;

public sealed partial class LumaCollections {
    // Attach only to Luma's template. Preserve the native host, controller stack and focus.
    private GameCenter center;
    private string market;
    private void StartCenter(){
        if(!artActive || Application.Current==null) return;
        try {
            var file=Path.Combine(GetPluginUserDataPath(),"market.txt");
            if(File.Exists(file) && new FileInfo(file).Length<=8)market=MarketCode(File.ReadAllText(file).Trim());
        } catch { market=null; }
        if(String.IsNullOrEmpty(market))market=MarketCode(null);
        // Fullscreen templates can be created lazily, after startup and after a theme reload.
        // Routed clicks and focus reliably reach us even when Loaded has already run.
        EventManager.RegisterClassHandler(typeof(ButtonBase),ButtonBase.ClickEvent,
            new RoutedEventHandler(HandleLumaClick),true);
        EventManager.RegisterClassHandler(typeof(Control),Keyboard.GotKeyboardFocusEvent,
            new KeyboardFocusChangedEventHandler(HandleLumaFocus),true);
        StartCategories();
        BindDetails();
        if(!skipHome160&&HomeRoute160(api.ApplicationInfo.Mode,Environment.GetCommandLineArgs().Skip(1))){
            StartBootScene();
            logger.Info("Luma · Biblioteca clásica | carril nativo");
        }else if(logger!=null)logger.Info("Luma · Inicio omitido por solicitud directa");
        StartManba();
    }
    private Grid rootGrid;
    private Grid ConsoleRoot(){
        if(rootGrid!=null&&rootGrid.IsLoaded&&rootGrid.IsVisible&&Window.GetWindow(rootGrid)!=null)return rootGrid;
        var app=Application.Current;
        if(app==null)return null;
        foreach(Window w in app.Windows){
            var grid=FindElement(w,"PART_MainHost") as Grid;
            if(grid!=null&&grid.IsVisible){rootGrid=grid;return grid;}
        }
        return null;
    }
    private void HandleLumaClick(object sender,RoutedEventArgs e){
        var button=sender as ButtonBase;
        if(!running||!artActive||button==null)return;
        if(button.Name=="LumaCategorySwitch"){e.Handled=true;ToggleCategory();return;}
        int section;
        switch(button.Name.Replace("LumaRail","Luma")){
            case "LumaCenter":case "LumaAwards":section=0;break;
            case "LumaHome":case "LumaQuick":
                e.Handled=true;ClassicPanel155(button.Name=="LumaRailQuick");
                return;
            case "LumaDiscord":section=8;break;
            case "LumaFriends":section=1;break;
            case "LumaStore":section=2;break;
            case "LumaSongs":section=5;break;
            default:return;
        }
        e.Handled=true;
        var win=Window.GetWindow(button);
        if(win!=null&&win.GetType().Name=="MainMenuWindow")win.Close();
        OpenCenter(null,section);
    }
    private void HandleLumaFocus(object sender,KeyboardFocusChangedEventArgs e){
        if(!running||!artActive)return;
        var c=sender as Control;
        if(c!=null&&c.Name=="PART_ElemGameDetails")Wire(c);
        if(c!=null&&c.Name=="PART_ListGameItems")WireLibrary(c as ListBox);
    }
    void WireLibrary(ListBox list){
        if(list==null)return;
        ConnectLibrary(list);
        ConnectGallery131(list);
        list.KeyDown-=CenterShortcut;
        list.KeyDown+=CenterShortcut;
    }
    private void BindDetails(){
        var root=ConsoleRoot();
        WireLibrary(FindElement(root,"PART_ListGameItems") as ListBox);
        ConnectInstallButton(FindElement(root,"PART_ButtonInstall") as ButtonBase);
        var view=FindElement(root,"PART_ElemGameDetails") as Control;
        if(view!=null)Wire(view);
    }
    internal static FrameworkElement FindElement(DependencyObject root,string name){
        if(root==null||!(root is Visual))return null;
        var fe=root as FrameworkElement;
        if(fe!=null && fe.Name==name)return fe;
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++){
            var child=FindElement(VisualTreeHelper.GetChild(root,i),name);
            if(child!=null)return child;
        }
        return null;
    }
    private Control currentDetail;
    private void Wire(Control details){
        try{
            if(details.Template==null||details.Template.FindName("LumaCenter",details)==null)return;
            LumaDetailInput.Attach(details);
            ConnectInstallButton(details.Template.FindName("PART_ButtonContext",details) as ButtonBase);
            if(currentDetail==details)return;
            currentDetail=details;
            details.KeyDown-=CenterShortcut;
            details.KeyDown+=CenterShortcut;
            logger.Debug("Luma · ficha conectada");
        }catch(Exception ex){logger.Warn("Luma · ficha "+ex.GetType().Name);}
    }
    static string Pad(KeyEventArgs e){
        if(e.Key!=System.Windows.Input.Key.None||e.GetType().FullName!="Playnite.Input.GameControllerInputEventArgs")return "";
        var p=e.GetType().GetProperty("Button");
        return p==null?"":Convert.ToString(p.GetValue(e,null));
    }
    bool waitingForStick;
    int lastStickInput;
    bool stickReturning;
    internal static int ShortcutTab(string input,bool library){
        switch(input){
            case "LeftStickUp":case "F2":return library?15:-1;
            case "RightStickUp":return library?0:-1;
            case "RightStickDown":return library?1:-1;
            case "RightStickRight":return 2;
            case "RightStickLeft":return 5;
            case "Y":return library?-1:0;
            default:return -1;
        }
    }
    private void CenterShortcut(object sender,KeyEventArgs e){
        if(Paused154){e.Handled=true;return;}
        if(e.Handled||center!=null||!running||!artActive||Keyboard.Modifiers!=ModifierKeys.None)return;
        string input=e.Key==System.Windows.Input.Key.Y?"Y":e.Key==System.Windows.Input.Key.F2?"F2":Pad(e);
        int page=ShortcutTab(input,sender is ListBox);
        if(page<0)return;
        e.Handled=true;
        if(e.IsRepeat||waitingForStick)return;
        if(input!="Y"&&page!=15){
            int now=Environment.TickCount;
            if(stickReturning&&unchecked((uint)(now-lastStickInput))<800){
                lastStickInput=now;return;
            }
            stickReturning=false;
            waitingForStick=true;
        }
        if(page==15){ClassicPanel155(false);return;}
        OpenCenter(null,page);
    }
    bool ClassicPanel155(bool quick){
        if(!running||!artActive||center!=null||dispatcher.HasShutdownStarted)return false;
        if(Signal154(Panels154+(quick?"Quick":"Menu"),true))return true;
        // A standalone copy of the theme may run without the Luma desktop.
        // Offer Playnite's own menu, never a second launcher.
        if(quick)OpenCenter(null,10);
        else {
            var button=FindElement(ConsoleRoot(),"PART_ButtonMainMenu") as ButtonBase;
            if(button==null||!button.IsVisible||!button.IsEnabled)return false;
            var cmd=button.Command;
            if(cmd==null)button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            else if(cmd.CanExecute(button.CommandParameter))cmd.Execute(button.CommandParameter);
            else return false;
        }
        return true;
    }
    private void OpenCenter(Game target,int tab){
        if(!running||!artActive||center!=null||dispatcher.HasShutdownStarted)return;
        skipHome160=true;
        dispatcher.BeginInvoke(new Action(()=>ShowCenter(target,tab)),DispatcherPriority.ContextIdle);
    }
    private void ShowCenter(Game target,int tab){
        try{
            if(!running||!artActive||center!=null||dispatcher.HasShutdownStarted||tab==16&&!IsHome160())return;
            var game=target??(api.MainView.SelectedGames??new List<Game>()).FirstOrDefault();
            var host=ConsoleRoot();
            if(host==null){api.Dialogs.ShowMessage("Para abrir esta vista selecciona el tema Luma Deck en pantalla completa.");return;}
            center=new GameCenter(this,game);
            center.Show(host,tab);
        }catch(Exception ex){
            if(center!=null)center.Close();
            logger.Warn("Luma · centro no disponible "+ex.GetType().Name);
        }finally{waitingForStick=false;}
    }

    internal sealed partial class GameCenter {
        const string White="#F4FAFF",Ink="#06101B",Mint="#65FFE0",Blue="#83D1FF",Gold="#FFD488",Soft="#B3C9DD",Muted="#819FB5";
        static readonly string[] Titles={"Logros","Conectados","Tienda","Gratis","Ofertas","Música","Instalar","Configuración","Discord","Páginas","Actividad","Instalaciones","Emuladores","Transmitir","Colección"};
        static readonly string[] Symbols={"\uE735","\uE716","\uE719","\uE7BF","\uE8EC","\uE8D6","\uE896","\uE713","\uE720","\uE774","\uE9D2","\uE896","\uE7FC","\uEC15","\uE8F1"};
        static readonly string[] Accents={Gold,Mint,Blue,"#CFACFF","#FFB98C","#F7AADB",Mint,Gold,"#B5B8FF","#77F4C7",Mint,Blue,"#C7ACFF","#FFB98C","#7AE7FF"};
        readonly LumaCollections owner;
        Game game;
        StoreInfo store;
        readonly string region;
        readonly Grid layer = new Grid{Focusable=true, ClipToBounds=true};
        internal bool OwnLayer163(FrameworkElement item){return item==layer;}
        Grid host, stage;
        StackPanel feature, items, tabs;
        ScrollViewer scroller;
        TextBlock headline, hint, count, pageTitle, section, prev, nextButton, controls;
        string acceptKey="A",cancelKey="B";
        bool stickHeld;
        IInputElement previousFocus;
        readonly List<Tuple<Border,Action>> actions = new List<Tuple<Border,Action>>();
        int tab, cursor, version;
        bool closed;
        CancellationTokenSource pending;
        readonly DispatcherTimer timer = new DispatcherTimer();
        string accent {get{return Accents[tab];}}
        internal GameCenter(LumaCollections plugin,Game selected){
            owner=plugin;game=selected;
            region=owner.market??MarketCode(null);
            store=StoreFor(game,region);
        }
        static Color ColorOf(string hex){return (Color)ColorConverter.ConvertFromString(Skin62.Tone(hex));}
        static Brush B(string hex){var b=new SolidColorBrush(ColorOf(hex));b.Freeze();return b;}
        static Brush Blend(string a,string b,double angle=20){
            var fill=new LinearGradientBrush(ColorOf(a),ColorOf(b),angle);fill.Freeze();return fill;
        }
        static TextBlock T(string s,double size,string color=White,bool bold=false){
            return Register62(new TextBlock{Text=Skin62.Prompt(s)??"",FontFamily=new FontFamily("Segoe UI"),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
                FontSize=size,Foreground=B(color),TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center},s,color);
        }
        static TextBlock Icon(string glyph,int size,string color){var i=T(glyph,size,color);i.FontFamily=new FontFamily("Segoe MDL2 Assets");return i;}
        static StackPanel Row(){return new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};}
        static Grid Columns(params double[] widths){
            var g=new Grid();
            foreach(var w in widths)g.ColumnDefinitions.Add(new ColumnDefinition{Width=w==0?new GridLength(1,GridUnitType.Star):new GridLength(w)});
            return g;
        }
        static void Put(Grid g,UIElement c,int col,int row=0){Grid.SetColumn(c,col);Grid.SetRow(c,row);g.Children.Add(c);}
        static Border Box(UIElement child,Brush brush,double radius,double padX,double padY){
            return new Border{Child=child,Background=brush,CornerRadius=new CornerRadius(radius),Padding=new Thickness(padX,padY,padX,padY)};
        }
        static void Click(FrameworkElement el,Action action){
            el.Cursor=Cursors.Hand;
            el.MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){e.Handled=true;action();};
        }
        internal void Show(Grid parent,int initial){
            host=parent;previousFocus=Keyboard.FocusedElement;
            Panel.SetZIndex(layer,3000);Grid.SetRowSpan(layer,128);Grid.SetColumnSpan(layer,128);
            layer.Background=B("#FE070E18");
            var canvas=new Grid{Width=1920,Height=1080,ClipToBounds=true,Background=Blend("#0F2034","#050A11",66)};
            canvas160=canvas;
            var hero=Application.Current.TryFindResource("LumaHero") as ImageSource;
            if(hero!=null){
                canvas.Children.Add(new Image{Source=hero,Stretch=Stretch.UniformToFill,Height=705,Opacity=.29,VerticalAlignment=VerticalAlignment.Top});
                canvas.Children.Add(new Border{Background=Blend("#2F07111C","#FF070E18",90),VerticalAlignment=VerticalAlignment.Top,Height=706});
            }
            var glow=new RadialGradientBrush(ColorOf("#3321D6CB"),Colors.Transparent){Center=new Point(.12,.39),GradientOrigin=new Point(.12,.39),RadiusX=.52,RadiusY=.71};
            canvas.Children.Add(new Border{Background=glow});
            var layout=new Grid{Margin=new Thickness(90,35,90,26)};
            ApplyCanvas160();
            foreach(var h in new[]{74,112,110,0,94})layout.RowDefinitions.Add(new RowDefinition{Height=h==0?new GridLength(1,GridUnitType.Star):new GridLength(h)});
            canvas.Children.Add(layout);
            var top=Columns(198,0,210);
            var logo=Row();
            logo.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse("M0,35 L15,0 26,0 11,35 Z M17,35 L32,0 43,0 28,35 Z M34,35 L49,0 60,0 45,35 Z"),Fill=Blend(Mint,Blue),VerticalAlignment=VerticalAlignment.Center});
            logo.Children.Add(new TextBlock{Text="L U M A",Margin=new Thickness(14,0,0,0),FontSize=31,FontWeight=FontWeights.Bold,Foreground=B(White),VerticalAlignment=VerticalAlignment.Center});
            Put(top,logo,0);
            section=T("",28,Soft,true);Put(top,section,1);
            var gestures=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("Playnite.Input.GameControllerGesture")).FirstOrDefault(t=>t!=null);
            var confirm=gestures==null?null:gestures.GetProperty("ConfirmationBinding");
            if(confirm!=null&&Convert.ToString(confirm.GetValue(null,null))=="B"){acceptKey="B";cancelKey="A";}
            var back=Box(T("  "+cancelKey+"    Volver",25,White,true),B("#A9203040"),32,26,10);
            back.HorizontalAlignment=HorizontalAlignment.Right;back.VerticalAlignment=VerticalAlignment.Center;Click(back,GoBack);Put(top,back,2);
            Put(layout,top,0);
            pageTitle=T(game==null?"Tu comunidad":game.Name,61,White,true);
            Put(layout,pageTitle,0,1);
            var nav=Columns(78,0,76);
            nav.Margin=new Thickness(0,0,0,24);
            tabs=Row(); Put(nav,tabs,1);
            prev=T("LB",24,Soft,true);Click(prev,()=>Change(-1));Put(nav,prev,0);
            nextButton=T("RB",24,Soft,true);nextButton.HorizontalAlignment=HorizontalAlignment.Right;Click(nextButton,()=>Change(1));Put(nav,nextButton,2);
            Put(layout,nav,0,2);
            stage=Columns(560,0);
            Put(layout,stage,0,3);
            hint=T("",25,Soft,true);
            var footer=Columns(0,825);footer.Margin=new Thickness(0,20,0,0);
            Put(footer,hint,0);
            controls=T("",24,White,true);
            controls.HorizontalAlignment=HorizontalAlignment.Right;Put(footer,controls,1);
            Put(layout,footer,0,4);
            layer.Children.Add(new Viewbox{Stretch=Stretch.Uniform,Child=canvas});
            layer.PreviewKeyDown+=KeyboardNav;
            layer.PreviewTextInput+=Type161;
            stickHeld=owner.waitingForStick;
            layer.AddHandler(Keyboard.KeyDownEvent,new KeyEventHandler(ControllerNav),true);
            layer.KeyUp+=ReleaseStick;
            KeyboardNavigation.SetTabNavigation(layer,KeyboardNavigationMode.None);
            KeyboardNavigation.SetDirectionalNavigation(layer,KeyboardNavigationMode.None);
            layer.PreviewMouseWheel+=delegate(object sender,MouseWheelEventArgs e){
                if(viewer!=null)return;
                if(e.Delta!=0){Move(e.Delta>0?-1:1);e.Handled=true;}
            };
            host.Children.Add(layer);
            var window=Window.GetWindow(host);
            // Xbox may still own the foreground. Build the screen in place
            // and let Activated restore its input only when Playnite returns.
            if(window!=null&&window.IsActive&&window.IsEnabled){layer.Focus();Keyboard.Focus(layer);}
            layer.Loaded+=delegate{SavePointer();FocusLayer();};
            host.PreviewGotKeyboardFocus+=KeepFocus;
            if(window!=null)window.Activated+=FocusLayer;
            timer.Interval=TimeSpan.FromSeconds(2);
            timer.Tick+=Tick;
            classic155=true;
            if(initial==15||initial==16&&(owner.result160==null||owner.result160.guest)){Close();return;}
            if(initial==17)return; // The route will draw its own destination synchronously.
            if(initial==16)StartSalon160(true,true);
            else Load(initial);
            if(owner.logger!=null)owner.logger.Info("Luma · centro abierto");
        }
        internal void Close(){
            if(closed)return;
            closed=true;version++;EndManbaCapture();EndViewer();
            EndSalon160();
            ReleaseAudio160();
            if(pending!=null){pending.Cancel();pending.Dispose();}
            timer.Stop();timer.Tick-=Tick;
            if(host!=null){
                host.PreviewGotKeyboardFocus-=KeepFocus;
                var window=Window.GetWindow(host);
                if(window!=null)window.Activated-=FocusLayer;
                host.Children.Remove(layer);
            }
            owner.center=null;
            owner.stickReturning=stickHeld;
            owner.lastStickInput=stickTime;
            RestoreFocus();
            if(owner.logger!=null)owner.logger.Info("Luma · centro cerrado");
        }
        void RestoreFocus(){
            if(host==null||!host.IsVisible)return;
            var window=Window.GetWindow(host);
            if(window==null||!window.IsActive||!window.IsEnabled)return;
            var original=previousFocus as UIElement;
            if(original!=null&&original.IsVisible&&original.IsEnabled&&host.IsAncestorOf(original)&&original.Focus())return;
            // A modal main menu can disappear before the overlay records focus.
            // Restore the native details action or the selected tile in that case.
            var details=FindElement(host,"PART_ElemGameDetails") as Control;
            if(details!=null&&details.IsVisible){
                var action=FindElement(details,"PART_ButtonContext") as ButtonBase;
                if(action!=null&&action.IsVisible&&action.IsEnabled&&action.Focus())return;
            }
            var library=FindElement(host,"PART_ListGameItems") as ListBox;
            if(library==null||!library.IsVisible)return;
            var entry=library.SelectedIndex<0?null:library.ItemContainerGenerator.ContainerFromIndex(library.SelectedIndex) as UIElement;
            if(entry==null||!entry.Focus())library.Focus();
        }
        void Animate(FrameworkElement target){
            if(!SystemParameters.ClientAreaAnimation||SystemParameters.HighContrast||owner.LowPower160)return;
            var length=TimeSpan.FromMilliseconds(220);
            var offset=new TranslateTransform(0,0);target.RenderTransform=offset;
            offset.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(21,0,length){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
            target.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.35,1,length));
        }
        void FocusLayer(object sender=null,EventArgs args=null){
            if(sender!=null)stickHeld=false;
            layer.Dispatcher.BeginInvoke(new Action(delegate{
                if(!closed&&layer.IsVisible&&!layer.IsKeyboardFocusWithin&&Window.GetWindow(layer)!=null&&Window.GetWindow(layer).IsActive)
                    Keyboard.Focus(layer);
            }),DispatcherPriority.Input);
        }
        void KeepFocus(object sender,KeyboardFocusChangedEventArgs e){
            // Keep Playnite's deferred selection restore from giving the covered
            // library the controller. Only the main host participates, never dialogs.
            if(closed||!layer.IsVisible||e.NewFocus==layer)return;
            var child=e.NewFocus as Visual;
            if(child!=null&&host.IsAncestorOf(child)&&!layer.IsAncestorOf(child)){
                e.Handled=true;
                if(!layer.IsKeyboardFocusWithin)FocusLayer();
            }
        }
        internal static int[] SectionTabs(int page,bool install){
            if(page>=10)return new[]{10,14,11,12,13};
            if(page==1||page==7||page==8)return new[]{1,7,8};
            if((page>=2&&page<=4)||page==9)return new[]{2,3,4,9};
            return install?new[]{0,5,6}:new[]{0,5};
        }
        void Change(int by){
            if(directOrbit155)return;
            if(salon160!=null){SalonInput160(by<0?"PageUp":"PageDown");return;}
            var pages=InGame154&&tab==14?new[]{14}:SectionTabs(tab,CanOfferInstall(game));
            if(pages.Length>1)Load(pages[(Array.IndexOf(pages,tab)+by+pages.Length)%pages.Length]);
        }
        void GoBack(){
            if(salon160!=null){SalonInput160("Back");return;}
            if(BackPlayers120()||BackOrbit120()||(tab==1&&BackSocial120()))return;
            if(tab==11&&storeFilter70!=null){storeFilter70=null;ConsolePage70();return;}
            if(tab==12&&emulatorFilter70!=null){emulatorFilter70=null;ConsolePage70();return;}
            if(viewer!=null){EndViewer();return;}
            if(tab==6&&BackFromInstall())return;
            if(tab==4&&BackFromOffer())return;
            if(tab==5&&BackFromMusic())return;
            if(tab==0&&LeaveAwardDetail())return;
            if(!BackLibrary90()&&!Resume161()){
                if(InGame154&&((tab>=2&&tab<=4)||tab==9))ExitStore156();else Close();
            }
        }
        void ExtraAction(){
            if(salon160!=null){SalonInput160("Y");return;}
            try{if(orbitPage120)return;if(tab==14){owner.Queue70();Hint62="Actualizando la colección…";}else if(tab>=10){owner.Queue70();Load(tab);}else if(tab==1)SocialAction120();else if(tab==7)ToggleSocial();else if(tab==8)DiscordShortcut();else if(tab==0)RefreshAwards();}
            catch(Exception ex){Error(ex);}
        }
        Point? lastPointer;
        void SavePointer(){
            if(layer.IsVisible)lastPointer=Mouse.GetPosition(layer);
        }
        // Playnite 10.67 emits both the controller event and the matching
        // virtual navigation key. Coalesce only opposite sources in the same
        // input frame. Repeated directions from a held stick still scroll.
        internal sealed class InputPair {
            string previous;
            bool raw;
            int stamp;
            internal bool Accept(string key,bool pad,int now){
                if(previous==key&&raw!=pad&&unchecked((uint)(now-stamp))<80){
                    previous=null;return false;
                }
                previous=key;raw=pad;stamp=now;return true;
            }
        }
        readonly InputPair inputPair=new InputPair();
        int stickTime=Environment.TickCount;
        void ReleaseStick(object sender,KeyEventArgs e){
            if(Pad(e).StartsWith("RightStick",StringComparison.Ordinal))stickHeld=false;
        }
        void Navigate(string input,bool raw){
            if(closed||!inputPair.Accept(input,raw,Environment.TickCount))return;
            if(salon160!=null){SalonInput160(input);return;}
            if(viewer!=null){ViewerInput(input);return;}
            Sound160(input);
            switch(input){
                case "Left":if(!ChangeDisk(-1))Change(-1);break;
                case "Right":if(!ChangeDisk(1))Change(1);break;
                case "Up":Move(-1);break;
                case "Down":Move(1);break;
                case "PageUp":Move(-4);break;
                case "PageDown":Move(4);break;
                case "Enter":Invoke(cursor);break;
                case "Back":GoBack();break;
            }
        }
        void ControllerNav(object sender,KeyEventArgs e){
            if(owner.Paused154){e.Handled=true;return;}
            string input=Pad(e);
            if(closed||input=="")return;
            SavePointer();
            e.Handled=true;
            if(salon160!=null&&NavigationKey163(e.Key,input)&&owner.SkipIntro163())return;
            if(ManbaCapture(input))return;
            if(input.StartsWith("RightStick",StringComparison.Ordinal)){
                int now=Environment.TickCount;
                if(unchecked((uint)(now-stickTime))>800)stickHeld=false;
                stickTime=now;
                if(stickHeld)return;
            }
            if(input==acceptKey){Navigate("Enter",true);return;}
            if(input==cancelKey){Navigate("Back",true);return;}
            if(viewer!=null&&ViewerButton(input))return;
            if(salon160!=null){
                switch(input){
                    case "Back":Navigate("Menu",true);return;
                    case "Start":case "RightStick":Navigate("Details",true);return;
                    case "LeftStick":Navigate("Search",true);return;
                    case "LeftShoulder":Navigate("PageUp",true);return;
                    case "RightShoulder":Navigate("PageDown",true);return;
                }
            }
            switch(input){
                case "LeftShoulder":case "RightStickLeft":Change(-1);break;
                case "RightShoulder":case "RightStickRight":Change(1);break;
                case "RightStickUp":Move(-1);break;
                case "RightStickDown":Move(1);break;
                case "DPadUp":case "LeftStickUp":Navigate("Up",true);break;
                case "DPadDown":case "LeftStickDown":Navigate("Down",true);break;
                case "DPadLeft":case "LeftStickLeft":Navigate("Left",true);break;
                case "DPadRight":case "LeftStickRight":Navigate("Right",true);break;
                case "TriggerLeft":Navigate("PageUp",true);break;
                case "TriggerRight":Navigate("PageDown",true);break;
                case "X":if(salon160!=null)Navigate("X",true);else if(tab==9)NextSource();else Cycle();break;
                case "Y":if(salon160!=null)Navigate("Y",true);else ExtraAction();break;
                case "Back":Navigate("Back",true);break;
            }
        }
        void KeyboardNav(object sender,KeyEventArgs e){
            if(owner.Paused154){e.Handled=true;return;}
            SavePointer();
            if(e.Key==System.Windows.Input.Key.None||Keyboard.Modifiers!=ModifierKeys.None)return;
            if(salon160!=null&&NavigationKey163(e.Key,"")&&owner.SkipIntro163()){e.Handled=true;return;}
            if(salon160!=null&&Keyboard161(e))return;
            e.Handled=true;
            if(ManbaKeysBlocked())return;
            if(viewer!=null&&ViewerKey(e))return;
            switch(e.Key){
                case System.Windows.Input.Key.Left:Navigate("Left",false);break;
                case System.Windows.Input.Key.Right:Navigate("Right",false);break;
                case System.Windows.Input.Key.Up:Navigate("Up",false);break;
                case System.Windows.Input.Key.Down:Navigate("Down",false);break;
                case System.Windows.Input.Key.PageUp:Navigate("PageUp",false);break;
                case System.Windows.Input.Key.PageDown:Navigate("PageDown",false);break;
                case System.Windows.Input.Key.Home: Move(-actions.Count);break;
                case System.Windows.Input.Key.End: Move(actions.Count);break;
                case System.Windows.Input.Key.Y:if(!e.IsRepeat){if(salon160!=null)Navigate("Y",false);else ExtraAction();}break;
                case System.Windows.Input.Key.X:if(!e.IsRepeat){if(salon160!=null)Navigate("X",false);else if(tab==9)NextSource();else Cycle();}break;
                case System.Windows.Input.Key.Escape:case System.Windows.Input.Key.Back:if(!e.IsRepeat)Navigate("Back",false);break;
                case System.Windows.Input.Key.Enter:case System.Windows.Input.Key.Space:if(!e.IsRepeat)Navigate("Enter",false);break;
            }
        }
        void Invoke(int index){
            if(closed||index<0||index>=actions.Count)return;
            Select(index);
            try{actions[index].Item2();}catch(Exception ex){Error(ex);}
        }
        void Error(Exception ex){if(owner.logger!=null)owner.logger.Warn("Luma · acción no disponible "+ex.GetType().Name+" / "+ex.GetBaseException().GetType().Name);Hint62="No se pudo completar. Vuelve a intentarlo.";}
        void Select(int index){
            if(actions.Count==0)return;
            cursor=Math.Max(0,Math.Min(index,actions.Count-1));
            if(orbitPage120)PreviewOrbit155(cursor);
            for(int i=0;i<actions.Count;i++){
                var b=actions[i].Item1;
                b.BorderBrush=B(i==cursor?accent:"#28476681");
                b.Background=i==cursor?Blend("#254555","#18273D"):B("#B3101C2C");
            }
            if(tab==0)DescribeAward();
            if(tab==4)DescribeDeal();
            if(tab==9)DescribeSource();
            if(tab==6)DescribeInstall();
            if(tab==14)Preview90();
            if(tab==10)PreviewPlayer120();
            actions[cursor].Item1.BringIntoView();
        }
        void Move(int delta){
            if(salon160!=null){SalonInput160(delta<0?"Up":"Down");return;}
            Select(cursor+delta);
        }
        void Item(string icon,string title,string sub,string meta,Action action,string color=null){
            var line=Columns(78,0,215);
            var badge=Box(Icon(icon,32,color??accent),B("#331B6381"),17,14,10);
            badge.VerticalAlignment=VerticalAlignment.Center;badge.HorizontalAlignment=HorizontalAlignment.Left;
            Put(line,badge,0);
            var text=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            var label=T(title,28,White,true);label.TextWrapping=TextWrapping.Wrap;
            text.Children.Add(label);
            if(!String.IsNullOrEmpty(sub)){
                var subtitle=T(sub,22,Soft);subtitle.TextWrapping=TextWrapping.Wrap;subtitle.Margin=new Thickness(0,3,0,0);text.Children.Add(subtitle);
            }
            Put(line,text,1);
            var tag=T(meta,22,color??accent,true);tag.HorizontalAlignment=HorizontalAlignment.Right;tag.TextWrapping=TextWrapping.Wrap;tag.Margin=new Thickness(14,0,0,0);Put(line,tag,2);
            var box=Box(line,B("#B3101C2C"),20,24,9);
            box.Margin=new Thickness(0,0,8,10);box.BorderThickness=new Thickness(2.5);
            int at=actions.Count;
            // WPF also raises MouseMove while an animated row passes under a
            // stationary pointer. Only physical movement should take over from a pad.
            box.MouseMove+=(sender,args)=>{
                var p=args.GetPosition(layer);
                if(lastPointer.HasValue&&(p-lastPointer.Value).LengthSquared<9)return;
                lastPointer=p;
                if(at!=cursor&&!closed&&at<actions.Count&&actions[at].Item1==box)Select(at);
            };
            Click(box,()=>Invoke(at));
            actions.Add(Tuple.Create(box,action));items.Children.Add(box);
        }
        // A local illustration behind each section. Keep the text and the page focus unobstructed.
        Grid Panorama(){
            var card=new Grid{ClipToBounds=true,Clip=new RectangleGeometry(new Rect(0,0,507,622),26,26)};
            var horizon=new Canvas{IsHitTestVisible=false,Width=508,Height=255,VerticalAlignment=VerticalAlignment.Bottom};
            var light=new RadialGradientBrush(ColorOf(accent),Colors.Transparent);
            var sun=new System.Windows.Shapes.Ellipse{Width=420,Height=320,Fill=light,Opacity=.19};
            Canvas.SetLeft(sun,113); Canvas.SetTop(sun,5);horizon.Children.Add(sun);
            for(int i=0;i<4;i++){
                var radius=61+i*24;
                var ring=new System.Windows.Shapes.Ellipse{Width=radius*2,Height=radius*2,Stroke=B(accent),StrokeThickness=i==0?2.5:1.2,Opacity=.28-i*.047};
                Canvas.SetLeft(ring,325-radius); Canvas.SetTop(ring,165-radius);horizon.Children.Add(ring);
            }
            foreach(var path in new[]{
                "M0 161 L83 137 133 171 211 141 246 158 332 194 459 113 508 136 508 258 0 258 Z",
                "M0 204 L161 154 264 196 319 168 409 203 508 175 508 258 0 258 Z",
                "M0 211 L73 194 125 213 227 178 313 213 429 185 508 210 508 258 0 258 Z"}){
                horizon.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse(path),
                    Fill=Blend(accent,"#041121",90),Stroke=B(accent),StrokeThickness=1,Opacity=.13});
            }
            card.Children.Add(horizon);
            card.Children.Add(feature);
            return card;
        }
        void Info(string title,string value,string text,string glyph=null){
            feature.Children.Clear();
            var top=Row();
            top.Children.Add(Icon(glyph??Symbols[tab],33,accent));
            var lead=T(title,24,accent,true);lead.Margin=new Thickness(18,0,0,0);top.Children.Add(lead);
            feature.Children.Add(top);
            var number=T(value,62,White,true);number.Margin=new Thickness(0,19,0,9);
            feature.Children.Add(new Viewbox{Child=number,StretchDirection=StretchDirection.DownOnly,HorizontalAlignment=HorizontalAlignment.Left});
            Note(text);
        }
        void Note(string text){
            var body=T(text,26,Soft);body.TextWrapping=TextWrapping.Wrap;body.LineHeight=37;body.Margin=new Thickness(0,12,0,0);
            feature.Children.Add(body);
        }
        void AddList(Grid right){
            items=new StackPanel();
            scroller=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Hidden,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Content=items,Focusable=false,CanContentScroll=false};
            var view=scroller;
            var grid=Columns(0,14);Put(grid,view,0);Put(right,grid,0,1);
            var rail=new Grid{Background=Brushes.Transparent,Cursor=Cursors.Hand,Visibility=Visibility.Hidden};
            var line=Box(null,B("#52315063"),3,0,0);line.Width=5;rail.Children.Add(line);
            var thumb=Box(null,B(accent),4,0,0);thumb.Width=7;thumb.VerticalAlignment=VerticalAlignment.Top;rail.Children.Add(thumb);
            Put(grid,rail,1);
            view.ScrollChanged+=delegate {
                var range=view.ScrollableHeight;
                rail.Visibility=range>1?Visibility.Visible:Visibility.Hidden;
                if(range<=1)return;
                thumb.Height=Math.Max(36,view.ViewportHeight*view.ViewportHeight/view.ExtentHeight);
                thumb.Margin=new Thickness(0,(view.ViewportHeight-thumb.Height)*view.VerticalOffset/range,0,0);
            };
            Action<Point> seek=p=>{
                double ratio=(p.Y-thumb.Height*.5)/Math.Max(1,view.ViewportHeight-thumb.Height);
                view.ScrollToVerticalOffset(Math.Max(0,Math.Min(1,ratio))*view.ScrollableHeight);
            };
            rail.MouseLeftButtonDown+=(o,e)=>{rail.CaptureMouse();seek(e.GetPosition(rail));e.Handled=true;};
            rail.MouseMove+=(o,e)=>{if(rail.IsMouseCaptured)seek(e.GetPosition(rail));};
            rail.MouseLeftButtonUp+=(o,e)=>{rail.ReleaseMouseCapture();};
        }
        void ClearList(string title,string aside=""){
            cursor=0;items.Children.Clear();actions.Clear();headline.Text=title;count.Text=aside;scroller.ScrollToTop();
        }
        async void Load(int next){
            if(InGame154&&!SafeSection156(next))return;
            EndSalon160();
            if(next!=14&&!fromLibrary90)returnRow160=-1;
            ApplyCanvas160();
            if(next!=14&&!fromLibrary90)fromSmart145=false;
            ResetPlayers120();
            orbitPage120=false;
            EndViewer();
            SavePointer();
            if(next==6&&!CanOfferInstall(game))next=0;
            if(tab!=next){ResetSocial120();playingOnly=false;activeDeal=null;emulatorFilter70=storeFilter70=null;}
            directOrbit155=directOrbit155&&next==7;
            pageTitle.Text=directOrbit155?"Fondos y ambiente":next>=10?new[]{"Tu actividad","Instalaciones","Tus consolas","Juego a distancia","Colección"}[next-10]:next==9?"Descubre dónde jugar":next==8?"Discord":next==1||next==7?"Amigos":next==4?"Ofertas para PC":next==3?"Regalos de Epic":game==null?(next==2?"Tienda":"Tu comunidad"):game.Name;
            tab=next; int request=++version; timer.Stop();
            if(pending!=null){pending.Cancel();pending.Dispose();}
            pending=new CancellationTokenSource();var ct=pending.Token;
            stage.Children.Clear();tabs.Children.Clear();actions.Clear();
            var pages=directOrbit155?new int[0]:InGame154&&tab==14?new[]{14}:SectionTabs(tab,CanOfferInstall(game));
            section.Text=directOrbit155?"  /    Personalización":tab>=10?"  /    Mi consola":tab==1||tab==7||tab==8?"  /    Comunidad":(tab>=2&&tab<=4)||tab==9?"  /    Tienda":"  /    Centro del juego";
            prev.Visibility=nextButton.Visibility=pages.Length>1?Visibility.Visible:Visibility.Hidden;
            SetControls62("↑ ↓    Recorrer      "+(pages.Length>1?"LB / RB    Sección      ":"")+acceptKey+"    Elegir      "+cancelKey+"    Volver");
            foreach(int i in pages){
                var r=Row();r.Children.Add(Icon(Symbols[i],28,tab==i?Ink:Soft));
                var txt=T(Titles[i],29,tab==i?Ink:White,true);txt.Margin=new Thickness(16,0,0,0);r.Children.Add(txt);
                var t=Box(r,tab==i?Blend(accent,"#A5F5FF"):B("#AE1B2A3D"),17,pages.Length>=5?23:37,17);
                t.Margin=new Thickness(0,0,20,0);int page=i;Click(t,()=>Load(page));tabs.Children.Add(t);
            }
            feature=new StackPanel{Margin=new Thickness(40)};
            var tile=Box(Panorama(),Blend("#E421394D","#F00D1726",60),30,2,2);
            tile.BorderBrush=B("#423F8197");tile.BorderThickness=new Thickness(1.5);tile.Margin=new Thickness(0,0,46,0);
            Put(stage,tile,0);
            var right=new Grid();right.RowDefinitions.Add(new RowDefinition{Height=new GridLength(72)});right.RowDefinitions.Add(new RowDefinition());
            var heading=Columns(0,345);headline=T("",32,White,true);count=T("",23,accent,true);count.HorizontalAlignment=HorizontalAlignment.Right;
            Put(heading,headline,0);Put(heading,count,1);Put(right,heading,0);
            AddList(right);Put(stage,right,1);
            Hint62="";Info("L U M A",Titles[tab],"Cargando…");Animate(stage);
            try {
                if(tab>=10)ConsolePage70();
                else if(tab==0)await AchievementsPage(request);
                else if(directOrbit155)OrbitPage120(0);
                else if(tab==1||tab==7)FriendsPage();
                else if(tab==8)DiscordPage();
                else if(tab==9)SourcesPage();
                else if(tab==2)await PricesPage(request,ct);
                else if(tab==3)await FreePage(request,ct);
                else if(tab==4)await DealsPage(request,ct);
                else if(tab==5)MusicPage();
                else InstallationPage();
                if(!closed&&request==version&&tab!=14)Select(0);
            }catch(OperationCanceledException){}catch(Exception ex){
                if(!closed&&request==version){
                    if(tab>=2&&tab<=4){
                        Info("TIENDA","Sin datos","No se pudo actualizar esta sección.");
                        ClearList("Conexión");
                        Item("\uE72C","Volver a consultar","Reintentar sin abandonar Playnite.","A",()=>Load(tab),Gold);
                        Select(0);
                    }
                    Error(ex);
                }
            }
        }
    }
}
