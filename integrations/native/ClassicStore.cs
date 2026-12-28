using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Entry=NativeLibrary159.Entry;
using Keys=System.Windows.Forms.Keys;
using Offer=ClassicStoreData.StoreInfo;

// WPF port of Luma Deck's GameCenter, CenterShop, CenterDeals and Pages62.
// store.cjs compiles the existing validation and catalog sources. Untrusted
// catalog responses never supply an executable, a command or an install ID.
internal sealed partial class ClassicStore {
    const string White="#F4FAFF",Ink="#06101B",Mint="#65FFE0",Blue="#83D1FF",Gold="#FFD488",Soft="#B3C9DD";
    const string Market="GT";
    static readonly string[] Tabs={"Tienda","Ofertas","Gratis","Páginas","Por instalar"};
    static readonly string[] Symbols={"\uE719","\uE8EC","\uE7BF","\uE774","\uE896"};
    static readonly string[] ColorsByTab={Blue,"#FFB98C","#CFACFF","#77F4C7",Mint};
    static readonly string[] Stores={"Todas las tiendas","Steam","GOG","Epic","Xbox"};
    const int Rows=5;
    readonly Grid host;
    readonly Action<Entry,string> pick;
    readonly Action back;
    readonly bool test;
    readonly StackPanel tabs=new StackPanel{Orientation=Orientation.Horizontal};
    readonly StackPanel feature=new StackPanel();
    readonly StackPanel list=new StackPanel();
    readonly TextBlock heading=Text("",61,White,true),subtitle=Text("",32,White,true),count=Text("",23,Mint,true),hint=Text("",25,Soft,false);
    readonly TextBlock prev=Icon("\uE76B",21,Soft),next=Icon("\uE76C",21,Soft);
    readonly List<Option> options=new List<Option>();
    readonly List<Border> drawn=new List<Border>();
    readonly Grid stage=Columns(560,0);
    sealed class Option {
        internal string icon,title,note,badge,tint;
        internal Action invoke,preview;
    }
    Entry game;
    Entry[] library;
    int tab,cursor,first,filter,prior;
    Offer current,detail,selectedDeal;
    List<Offer> offers;
    string accent;
    Point? pointer;
    CancellationTokenSource pending;
    internal bool Active{get;private set;}

    internal ClassicStore(Grid host,Action<Entry,string> pick,Action back,bool test){
        this.host=host;this.pick=pick;this.back=back;this.test=test;
        host.Visibility=Visibility.Collapsed;host.Cursor=Cursors.Arrow;
        var canvas=new Grid{Width=1920,Height=1080,ClipToBounds=true,Background=Blend("#0F2034","#050A11",66)};
        host.Children.Add(new Viewbox{Child=canvas,Stretch=Stretch.Uniform});
        var hero=host.TryFindResource("LumaHero") as ImageSource;
        if(hero!=null){
            canvas.Children.Add(new Image{Source=hero,Stretch=Stretch.UniformToFill,Height=705,Opacity=.29,VerticalAlignment=VerticalAlignment.Top});
            canvas.Children.Add(new Border{Background=Blend("#2F07111C","#FF070E18",90),VerticalAlignment=VerticalAlignment.Top,Height=706});
        }
        canvas.Children.Add(new Border{Background=new RadialGradientBrush(Tone("#3321D6CB"),Colors.Transparent){
            Center=new Point(.12,.39),GradientOrigin=new Point(.12,.39),RadiusX=.52,RadiusY=.71}});
        var layout=new Grid{Margin=new Thickness(90,35,90,26)};
        foreach(int h in new[]{74,112,110,0,94})layout.RowDefinitions.Add(new RowDefinition{
            Height=h==0?new GridLength(1,GridUnitType.Star):new GridLength(h)});
        canvas.Children.Add(layout);
        var top=Columns(232,0,210);
        var logo=new StackPanel{Orientation=Orientation.Horizontal};
        logo.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse("M0,35 L15,0 26,0 11,35 Z M17,35 L32,0 43,0 28,35 Z M34,35 L49,0 60,0 45,35 Z"),
            Fill=Blend(Mint,Blue,0),VerticalAlignment=VerticalAlignment.Center});
        var brand=Text("L U M A",31,White,true);brand.Margin=new Thickness(14,0,0,0);logo.Children.Add(brand);
        Put(top,logo,0,0);Put(top,Text("Tienda     /     Guatemala · GT",28,Soft,true),1,0);
        var exit=Box(Text("B    Volver",25,White,true),Brush("#A9203040"),32,26,10);
        exit.HorizontalAlignment=HorizontalAlignment.Right;exit.VerticalAlignment=VerticalAlignment.Center;
        Click(exit,Back);Put(top,exit,2,0);Put(layout,top,0,0);
        Put(layout,Fit(heading,100),0,1);
        var nav=Columns(78,0,76);nav.Margin=new Thickness(0,0,0,24);
        var lb=Text("LB",24,Soft,true);var rb=Text("RB",24,Soft,true);rb.HorizontalAlignment=HorizontalAlignment.Right;
        Click(lb,()=>Change(-1));Click(rb,()=>Change(1));
        Put(nav,lb,0,0);Put(nav,Fit(tabs,80),1,0);Put(nav,rb,2,0);Put(layout,nav,0,2);
        Put(layout,stage,0,3);
        var card=new Grid{ClipToBounds=true};
        var horizon=new Canvas{IsHitTestVisible=false,Width=508,Height=255,VerticalAlignment=VerticalAlignment.Bottom};
        var sun=new System.Windows.Shapes.Ellipse{Width=420,Height=320,Fill=new RadialGradientBrush(Tone(Mint),Colors.Transparent),Opacity=.19};
        Canvas.SetLeft(sun,113);Canvas.SetTop(sun,5);horizon.Children.Add(sun);
        for(int i=0;i<4;i++){
            int radius=61+i*24;
            var ring=new System.Windows.Shapes.Ellipse{Width=radius*2,Height=radius*2,Stroke=Brush(Mint),StrokeThickness=i==0?2.5:1.2,Opacity=.28-i*.047};
            Canvas.SetLeft(ring,325-radius);Canvas.SetTop(ring,165-radius);horizon.Children.Add(ring);
        }
        foreach(var path in new[]{
            "M0 161 L83 137 133 171 211 141 246 158 332 194 459 113 508 136 508 258 0 258 Z",
            "M0 204 L161 154 264 196 319 168 409 203 508 175 508 258 0 258 Z",
            "M0 211 L73 194 125 213 227 178 313 213 429 185 508 210 508 258 0 258 Z"}){
            horizon.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse(path),Fill=Blend(Mint,"#041121",90),Stroke=Brush(Mint),StrokeThickness=1,Opacity=.13});
        }
        card.Children.Add(horizon);feature.Width=430;
        var safe=Fit(feature,554);safe.Margin=new Thickness(37);safe.VerticalAlignment=VerticalAlignment.Top;card.Children.Add(safe);
        var tile=Box(card,Blend("#E421394D","#F00D1726",60),30,2,2);
        tile.BorderBrush=Brush("#423F8197");tile.BorderThickness=new Thickness(1.5);tile.Margin=new Thickness(0,0,46,0);Put(stage,tile,0,0);
        var right=new Grid();right.RowDefinitions.Add(new RowDefinition{Height=new GridLength(72)});right.RowDefinitions.Add(new RowDefinition());
        var header=Columns(0,365);count.HorizontalAlignment=HorizontalAlignment.Center;
        var paging=Columns(48,134,48);paging.HorizontalAlignment=HorizontalAlignment.Right;
        prev.HorizontalAlignment=next.HorizontalAlignment=HorizontalAlignment.Center;
        AutomationProperties.SetName(prev,"Página anterior");AutomationProperties.SetName(next,"Página siguiente");
        Click(prev,()=>Select(cursor-Rows));Click(next,()=>Select(cursor+Rows));
        Put(paging,prev,0,0);Put(paging,Fit(count,36),1,0);Put(paging,next,2,0);
        Put(header,subtitle,0,0);Put(header,paging,1,0);Put(right,header,0,0);Put(right,list,0,1);Put(stage,right,1,0);
        Put(layout,Fit(hint,70),0,4);
        host.PreviewMouseWheel+=delegate(object sender,MouseWheelEventArgs e){
            if(!Active||e.Delta==0)return;e.Handled=true;Select(cursor+(e.Delta<0?1:-1));
        };
    }

    static Color Tone(string value){return (Color)ColorConverter.ConvertFromString(value);}
    static SolidColorBrush Brush(string value){var b=new SolidColorBrush(Tone(value));b.Freeze();return b;}
    static LinearGradientBrush Blend(string from,string to,double angle){return new LinearGradientBrush(Tone(from),Tone(to),angle);}
    static Border Box(UIElement child,Brush fill,double radius,double x,double y){
        return new Border{Child=child,Background=fill,CornerRadius=new CornerRadius(radius),Padding=new Thickness(x,y,x,y)};
    }
    static TextBlock Text(string value,double size,string color,bool bold){
        return new TextBlock{Text=value,FontFamily=new FontFamily("Segoe UI"),FontSize=size,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
            VerticalAlignment=VerticalAlignment.Center,Foreground=Brush(color),TextTrimming=TextTrimming.CharacterEllipsis};
    }
    static FrameworkElement Fit(UIElement child,int height){
        return new Viewbox{Child=child,MaxHeight=height,HorizontalAlignment=HorizontalAlignment.Left,
            VerticalAlignment=VerticalAlignment.Center,StretchDirection=StretchDirection.DownOnly};
    }
    static TextBlock Icon(string glyph,double size,string color){
        var t=Text(glyph,size,color,false);t.FontFamily=new FontFamily("Segoe MDL2 Assets");return t;
    }
    static Grid Columns(params int[] widths){
        var grid=new Grid();
        foreach(int w in widths)grid.ColumnDefinitions.Add(new ColumnDefinition{Width=w==0?new GridLength(1,GridUnitType.Star):new GridLength(w)});
        return grid;
    }
    static void Put(Grid grid,UIElement child,int column,int row){
        Grid.SetColumn(child,column);Grid.SetRow(child,row);grid.Children.Add(child);
    }
    static void Click(FrameworkElement item,Action action){
        item.Cursor=Cursors.Hand;
        item.PreviewMouseLeftButtonDown+=delegate(object s,MouseButtonEventArgs e){e.Handled=true;if(e.ClickCount==1)action();};
    }
    void Animate(){
        if(!SystemParameters.ClientAreaAnimation||SystemParameters.HighContrast||Equals(host.TryFindResource("LumaScene120"),"still"))return;
        var offset=new TranslateTransform();stage.RenderTransform=offset;
        var ease=new CubicEase{EasingMode=EasingMode.EaseOut};
        offset.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(16,0,TimeSpan.FromMilliseconds(220)){EasingFunction=ease,FillBehavior=FillBehavior.Stop});
        stage.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.08,1,TimeSpan.FromMilliseconds(200)){FillBehavior=FillBehavior.Stop});
    }
    void Info(string lead,string value,string more,string glyph=null,string tint=null){
        feature.Children.Clear();
        var bar=new StackPanel{Orientation=Orientation.Horizontal};
        bar.Children.Add(Icon(glyph??Symbols[tab],33,tint??accent));
        var label=Text(lead,24,tint??accent,true);label.Margin=new Thickness(18,0,0,0);bar.Children.Add(label);
        feature.Children.Add(Fit(bar,44));
        var main=Text(value,58,White,true);main.Margin=new Thickness(0,19,0,9);
        main.TextWrapping=TextWrapping.Wrap;main.MaxWidth=430;
        feature.Children.Add(Fit(main,204));Note(more);
    }
    void Note(string value,string color=Soft){
        if(String.IsNullOrWhiteSpace(value))return;
        var t=Text(value,25,color,false);t.TextWrapping=TextWrapping.Wrap;t.LineHeight=34;t.Margin=new Thickness(0,11,0,0);
        feature.Children.Add(t);
    }
    void Clear(string text,string status=""){
        subtitle.Text=text;options.Clear();list.Children.Clear();drawn.Clear();first=-1;cursor=0;
        count.Text="";prev.Visibility=next.Visibility=Visibility.Hidden;
        hint.Text=status==""?"↑ ↓    Elegir      ·      A    Abrir      ·      LB / RB    Cambiar sección      ·      B    Volver":status;
    }
    void Add(string symbol,string title,string desc,string badge,Action invoke,Action preview=null,string tint=null){
        options.Add(new Option{icon=symbol,title=title,note=desc,badge=badge,invoke=invoke,preview=preview,tint=tint??accent});
    }
    void Draw(int index){
        var option=options[index];
        var row=Columns(78,0,215);
        var badge=Box(Icon(option.icon,32,option.tint),Brush("#331B6381"),17,14,10);
        badge.HorizontalAlignment=HorizontalAlignment.Left;badge.VerticalAlignment=VerticalAlignment.Center;Put(row,badge,0,0);
        var text=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        text.Children.Add(Text(option.title,28,White,true));
        if(!String.IsNullOrEmpty(option.note)){
            var line=Text(option.note,22,Soft,false);line.Margin=new Thickness(0,3,0,0);text.Children.Add(line);
        }
        Put(row,text,1,0);
        var tag=Text(option.badge,22,option.tint,true);tag.HorizontalAlignment=HorizontalAlignment.Right;
        var wrap=Fit(tag,55);wrap.HorizontalAlignment=HorizontalAlignment.Right;Put(row,wrap,2,0);
        var box=Box(row,Brush("#B3101C2C"),20,24,9);
        box.Height=99;box.Margin=new Thickness(0,0,8,10);box.BorderThickness=new Thickness(2.5);
        AutomationProperties.SetName(box,option.title);
        box.MouseMove+=delegate(object s,MouseEventArgs e){
            var p=e.GetPosition(host);
            if(pointer.HasValue&&(p-pointer.Value).LengthSquared<16)return;
            pointer=p;
            if(index!=cursor&&index<options.Count&&options[index]==option)Select(index);
        };
        Click(box,()=>{if(Active&&index<options.Count&&options[index]==option){Select(index);Invoke();}});
        list.Children.Add(box);drawn.Add(box);
    }
    void Select(int index){
        if(options.Count==0){count.Text="";return;}
        cursor=Math.Max(0,Math.Min(index,options.Count-1));
        int start=cursor/Rows*Rows;
        if(first!=start){
            list.Children.Clear();drawn.Clear();first=start;
            for(int i=start;i<Math.Min(start+Rows,options.Count);i++)Draw(i);
        }
        for(int i=0;i<drawn.Count;i++){
            bool active=first+i==cursor;
            drawn[i].BorderBrush=Brush(active?accent:"#28476681");
            drawn[i].Background=active?(Brush)Blend("#254555","#18273D",35):Brush("#B3101C2C");
        }
        count.Text=(cursor+1)+"  /  "+options.Count;
        prev.Visibility=first>0?Visibility.Visible:Visibility.Hidden;
        next.Visibility=first+Rows<options.Count?Visibility.Visible:Visibility.Hidden;
        if(options[cursor].preview!=null)options[cursor].preview();
        pointer=Mouse.GetPosition(host);
    }
    void Invoke(){
        if(cursor<0||cursor>=options.Count)return;
        var action=options[cursor].invoke;if(action!=null)action();
    }

    internal void Open(Entry game,Entry[] library){
        this.game=game;this.library=library??new Entry[0];
        host.Visibility=Visibility.Visible;Active=true;Load(0,false);
    }
    internal void Close(){
        if(reader!=null){reader.Dispose();reader=null;}
        Active=false;Stop();host.Visibility=Visibility.Collapsed;
        options.Clear();list.Children.Clear();drawn.Clear();feature.Children.Clear();
        offers=null;current=detail=selectedDeal=null;game=null;library=null;
    }
    void Stop(){
        var old=pending;pending=null;
        if(old!=null){old.Cancel();old.Dispose();}
    }
    CancellationToken Begin(){
        Stop();pending=new CancellationTokenSource();return pending.Token;
    }
    void Back(){
        if(selectedDeal!=null){
            Stop();selectedDeal=detail=null;ShowOffers(prior);return;
        }
        Close();if(back!=null)back();
    }
    void Change(int delta){Load((tab+Tabs.Length+delta)%Tabs.Length,false);}
    void Navigation(){
        tabs.Children.Clear();accent=ColorsByTab[tab];count.Foreground=Brush(accent);
        heading.Text=tab==0&&game!=null?game.name:Tabs[tab];
        for(int i=0;i<Tabs.Length;i++){
            int n=i;
            var strip=new StackPanel{Orientation=Orientation.Horizontal};
            strip.Children.Add(Icon(Symbols[i],29,i==tab?Ink:ColorsByTab[i]));
            var label=Text(Tabs[i],29,i==tab?Ink:White,true);label.Margin=new Thickness(16,0,0,0);
            strip.Children.Add(label);
            var t=Box(strip,i==tab?(Brush)Blend(accent,"#A5F5FF",0):Brush("#AE1B2A3D"),17,30,17);
            t.Margin=new Thickness(0,0,20,0);Click(t,()=>Load(n,false));tabs.Children.Add(t);
        }
        Animate();
    }
    ClassicReader reader;
    void OpenUrl(string url,Offer offer=null){
        if(!Active||test)return;
        if(offer!=null&&offer.Expires!=default(DateTime)&&offer.Expires<=DateTime.UtcNow){Load(tab,true);return;}
        if(!ClassicStoreData.BrowseAllowed(url,null)){hint.Text="Enlace no disponible. Actualiza el catálogo.";return;}
        try{
            if(reader==null)reader=new ClassicReader(host,url,()=>{reader=null;});
        }catch(Exception){hint.Text="No se pudo abrir el visor de Luma.";}
    }
    void Send(Entry item,string action){
        if(test||!Active||pick==null||item==null)return;
        pick(item,action);
    }
    async void Load(int target,bool force){
        if(!Active)return;
        var token=Begin();
        tab=target;filter=0;selectedDeal=detail=current=null;offers=null;Navigation();
        try{
            if(tab==3){Pages();return;}
            if(tab==4){PendingGames();return;}
            if(tab==0){
                posterAvailable181=posterBusy181=posterSaved181=false;
                current=ClassicStoreData.StoreFor(game,Market);
                Overview();
                if(current==null||test||String.IsNullOrEmpty(current.Key))return;
                var data=await ClassicStoreData.FetchStoreAsync(current,token,force);
                if(token.IsCancellationRequested||!Active||data==null)return;
                var entry=game;
                if(ClassicStoreData.PosterRequest181(entry,data)!=""){
                    bool missing=await System.Threading.Tasks.Task.Run(()=>ClassicArt.Thumbnail(entry)==null,token);
                    if(token.IsCancellationRequested||!Active)return;
                    posterAvailable181=missing;
                }
                int selected=cursor;current=data;Overview();Select(selected);return;
            }
            Clear("Consultando catálogo");
            Info("GUATEMALA    /    GT","Buscando…",tab==1?"Ofertas para PC en Steam y GOG.":"Promociones activas de Epic Games.");
            if(!test){
                var result=tab==1?await ClassicStoreData.FetchDealsAsync(Market,token,force):
                    await ClassicStoreData.FetchEpicPromosAsync(Market,token,force);
                if(token.IsCancellationRequested||!Active)return;
                offers=result;
            }
            ShowOffers(0);
        }catch(OperationCanceledException){}
        catch(Exception){
            if(token.IsCancellationRequested||!Active)return;
            if(tab==0)hint.Text="No se pudo consultar esta edición. Pulsa Y para reintentar.";
            else{offers=null;ShowOffers(0);}
        }
    }
    void XboxMarketNote(){
        string market=NativeStores160.WindowsMarket();
        if(market!=Market)Note(market==""?"Comprueba la región de Windows antes de instalar.":
            "Precios de "+Market+" · Instalación según Windows ("+market+").",Gold);
    }
    void Price(Offer data,Offer extra){
        var price=data.Price==""?data.Store:data.Price;
        Info(data.Store.ToUpperInvariant()+"   /   "+Market,price,data.Price==""?data.Status:data.Title);
        if(data.Original!="")Note("Antes "+data.Original+"   "+data.Discount,accent);
        if(data.Ends!="")Note("Hasta el "+data.Ends+" · hora local");
        if(extra!=null){
            if(extra.Price!=""&&extra.Price!=data.Price)Note("Precio en la ficha   "+extra.Price);
            Note(extra.Reviews,Gold);
            if(extra.Players!="")Note(extra.Players+" jugando en Steam");
            if(extra.Release!="")Note("Lanzamiento   "+extra.Release);
        }
        if(data.Checked!="")Note("Consulta   "+data.Checked);
        if(data.Store=="Xbox")XboxMarketNote();
    }
    void OverviewInfo(){
        if(current!=null)Price(current,current);
        else Info("GUATEMALA   /   GT","Explorar","Consulta ofertas para PC, regalos temporales y paquetes de juegos.");
    }
    void Overview(){
        Clear("Explorar","↑ ↓    Elegir      ·      A    Abrir      ·      Y    Actualizar      ·      Los precios pueden variar por edición y cuenta.");
        OverviewInfo();
        Add(Symbols[1],"Ofertas para PC","Descuentos, fechas y reseñas de Steam y GOG.","Ver ofertas",()=>Load(1,false),null,ColorsByTab[1]);
        Add(Symbols[2],"Regalos de Epic","Promociones disponibles para Guatemala.","Ver gratis",()=>Load(2,false),null,ColorsByTab[2]);
        Add(Symbols[3],"Páginas","Regalos, títulos gratuitos y bundles.","Explorar",()=>Load(3,false),null,ColorsByTab[3]);
        if(current!=null&&current.Url!=""){
            bool search=current.Url.Contains("?q=")||current.Url.Contains("?query=")||current.Url.Contains("?term=");
            Add("\uE8A7",(search?"Buscar en ":"Abrir en ")+current.Store,
                search?"Comparte el título al abrir la búsqueda.":"Comprueba el precio y la edición antes de comprar.","Abrir aquí",()=>OpenUrl(current.Url,current));
        }
        if(game!=null){
            bool install=game.start==null&&current!=null;
            Add(install?Symbols[4]:"\uE8A5",install?"Revisar instalación":"Ver ficha",game.name,"Luma",()=>Send(game,install?"install":"details"),null,Mint);
        }
        if(posterAvailable181){
            if(posterSaved181)Add("\uE73E","Portada guardada","Disponible en tu biblioteca sin conexión.","En esta PC",null,null,Mint);
            else Add("\uEB9F","Guardar portada de Xbox","Microsoft recibirá tu IP y el código de imagen.","Descargar",SavePoster181,null,Mint);
        }
        Select(0);
    }
    void ShowOffers(int at){
        bool sale=tab==1;
        Clear(sale?"Destacados   /   "+Stores[filter]:"Regalos de Epic",
            sale?"X    Filtrar por tienda      ·      A    Ver oferta      ·      Y    Actualizar      ·      B    Volver":
            "A    Ver promoción      ·      Y    Actualizar      ·      Disponibilidad sujeta a tu cuenta.");
        if(offers!=null)foreach(var entry in offers.Where(o=>o.Expires>DateTime.UtcNow&&(filter==0||Stores[filter]==o.Store))){
            var candidate=entry;
            Add(sale?"\uE719":Symbols[2],entry.Title,entry.Store+"   ·   "+(sale?entry.Price+"   /   Antes "+entry.Original:"Hasta el "+entry.Ends),
                sale?entry.Discount:"Gratis",()=>OfferDetail(candidate),()=>Price(candidate,null),entry.Store=="Steam"?Blue:"#D9AEFF");
        }
        if(options.Count==0){
            string message=test?"Pruebas sin conexión":offers==null?"Sin conexión":"Sin resultados";
            string note=test?"En la vista de prueba se omiten las consultas externas.":offers==null?
                "No se pudo leer el catálogo de la tienda.":"No hay promociones verificadas para esta selección.";
            Add("\uE72C","Consultar de nuevo",note,"Reintentar",()=>Load(tab,true),()=>Info("GUATEMALA   /   GT",message,note));
        }
        if(sale){
            Add("\uE8A7","Especiales de Epic","Promociones en la tienda oficial.","Abrir aquí",
                ()=>OpenUrl("https://store.epicgames.com/sales-and-specials?lang=es-MX"),()=>Info("EPIC   /   GT","Especiales","Compara las ediciones disponibles en la tienda oficial."),Blue);
            Add(Symbols[2],"Regalos de Epic","Juegos gratis por tiempo limitado.","Ver gratis",()=>Load(2,false),
                ()=>Info("EPIC   /   GT","Gratis","Consulta qué títulos se pueden reclamar esta semana."),ColorsByTab[2]);
        }else{
            Add("\uE8A7","Catálogo de Epic Games","Consulta las próximas promociones.","Abrir aquí",
                ()=>OpenUrl("https://store.epicgames.com/es-MX/free-games"),()=>Info("EPIC   /   GT","Regalos","Comprueba en Epic las condiciones y fechas de canje."));
        }
        Select(at);Animate();
    }
    async void OfferDetail(Offer entry){
        if(entry.Expires<=DateTime.UtcNow){Load(tab,true);return;}
        var token=Begin();prior=cursor;selectedDeal=entry;
        Clear("Ficha de la oferta","A    Elegir     ·     B    Volver a la lista     ·     Comprueba el precio final en la tienda.");
        Price(entry,null);
        Add("\uE72B","Volver a la lista","Mantener el filtro y la selección.","B",Back,null,Mint);
        Add("\uE8A7","Ver en "+entry.Store,"Consultar la edición en la tienda oficial.","Abrir aquí",()=>OpenUrl(entry.Url,entry));
        // An identical title isn't evidence of ownership. Only match one
        // existing library record with the same validated store and app ID.
        if(!String.IsNullOrEmpty(entry.Key)){
            var known=library.Where(g=>g!=null&&g.source==entry.Store&&g.token==entry.Key).Take(2).ToArray();
            if(known.Length==1){
                var gameInLibrary=known[0];
                bool install=gameInLibrary.start==null;
                Add(install?Symbols[4]:"\uE8A5",install?"Revisar instalación":"Ver ficha",gameInLibrary.name,"Luma",
                    ()=>Send(gameInLibrary,install?"install":"details"),null,Mint);
            }
        }
        Select(0);Animate();
        if(test||entry.Store=="Epic")return;
        try{
            var extra=await ClassicStoreData.FetchStoreAsync(entry,token);
            if(!token.IsCancellationRequested&&Active&&selectedDeal==entry){detail=extra;Price(entry,detail);}
        }catch(OperationCanceledException){}
        catch(Exception){if(!token.IsCancellationRequested)hint.Text="No se pudieron actualizar las reseñas de esta oferta.";}
    }
    void Pages(){
        Clear("Páginas   /   "+ClassicStoreData.SourceTypes[filter],"X    Filtrar por tipo      ·      A    Abrir en el navegador      ·      B    Volver");
        foreach(var item in ClassicStoreData.Sites){
            if(filter!=0&&filter!=item.Type)continue;
            var site=item;
            Add(item.Glyph,item.Title,item.Summary,ClassicStoreData.SourceTypes[item.Type],()=>OpenUrl(site.Url),()=>{
                Info(ClassicStoreData.SourceTypes[site.Type].ToUpperInvariant(),site.Title,site.Notes,site.Glyph,site.Color);
                Note(new Uri(site.Url).Host,site.Color);Note("A    Abrir en el navegador");
            },item.Color);
        }
        Select(0);
    }
    void PendingGames(){
        Clear("Por instalar   /   "+Stores[filter],"X    Filtrar por tienda      ·      A    Revisar instalación      ·      La tienda comprueba la licencia.");
        foreach(var entry in library){
            if(entry==null||entry.start!=null||!Stores.Skip(1).Contains(entry.source)||(filter>0&&Stores[filter]!=entry.source))continue;
            var pendingGame=entry;
            Add(Symbols[4],entry.name,entry.source,"Revisar",()=>Send(pendingGame,"install"),()=>{
                Info(pendingGame.source.ToUpperInvariant()+"   /   PC",pendingGame.name,
                    pendingGame.source=="Xbox"?"Windows administra la ubicación de las aplicaciones.":"El cliente de "+pendingGame.source+" confirma la ubicación y la licencia.");
                if(pendingGame.source=="Xbox")XboxMarketNote();
                Note("Revisa la solicitud en Luma antes de comenzar la descarga.");
            });
        }
        if(options.Count==0)Add("\uE72B","Volver a la tienda","Sin títulos pendientes en esta selección.","Tienda",()=>Load(0,false),
            ()=>Info("BIBLIOTECA","Sin pendientes","Prueba otro filtro o actualiza el catálogo de la biblioteca."));
        Select(0);
    }
    internal void Input(Keys key){
        if(!Active)return;
        if(reader!=null){reader.Input(key);return;}
        switch(key){
            case Keys.Enter:case Keys.A:Invoke();break;
            case Keys.B:case Keys.Back:case Keys.Escape:Back();break;
            case Keys.Up:Select(cursor-1);break;
            case Keys.Down:Select(cursor+1);break;
            case Keys.Left:case Keys.PageUp:Change(-1);break;
            case Keys.Right:case Keys.PageDown:Change(1);break;
            case Keys.BrowserBack:Select(cursor-Rows);break;
            case Keys.BrowserForward:Select(cursor+Rows);break;
            case Keys.Home:Select(0);break;
            case Keys.End:Select(options.Count-1);break;
            case Keys.Y:case Keys.F5:Load(tab,true);break;
            case Keys.X:
                if(selectedDeal!=null)break;
                if(tab==1&&offers!=null){filter=(filter+1)%3;ShowOffers(0);}
                else if(tab==3){filter=(filter+1)%ClassicStoreData.SourceTypes.Length;Pages();}
                else if(tab==4){filter=(filter+1)%Stores.Length;PendingGames();}
                break;
        }
    }
}
