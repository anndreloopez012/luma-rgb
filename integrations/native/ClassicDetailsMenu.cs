using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Keys=System.Windows.Forms.Keys;
using Item=NativeCommunity160.Item;
using Guide=Luz.Community156;

internal sealed partial class ClassicDetails {
    internal bool Preview{get;set;}
    sealed class Row {
        internal string title,note;
        internal int glyph;
        internal Item item;
        internal Action run;
    }
    readonly List<Row> rows=new List<Row>();
    NativeCommunity160.Result listFor;
    int appliedFilter;
    readonly Dictionary<Item,ImageSource> icons=new Dictionary<Item,ImageSource>();
    readonly HashSet<Item> loading=new HashSet<Item>();
    bool invoking;
    const int PageSize=5;
    void RowFor(int glyph,string title,string note,Action run,Item item=null){
        rows.Add(new Row{title=title,note=note,glyph=glyph,run=run,item=item});
    }
    void InstallOptions(){
        RowFor(0xe8b7,"Disco y ubicación","Bibliotecas, espacio libre y opciones de instalación",()=>Choose("install-options"));
    }
    void Commands(){
        var requested=current.page=="awards"?awards:current.page=="friends"?social:null;
        if(requested!=null&&requested==listFor&&appliedFilter==current.filter)return;
        listFor=requested;appliedFilter=current.filter;
        rows.Clear();
        switch(current.page){
            case "options":
                RowFor(Starred?0xeb52:0xeb51,Starred?"Quitar de Favoritos":"Añadir a Favoritos","Tu selección en la biblioteca",()=>{Choose("favorite");if(Active)Redraw();});
                RowFor(0xe7c1,"Logros","Consultar el progreso disponible",()=>Go("awards"));
                if(HasGuides)RowFor(0xe736,"Guías","Consultar Steam Community en español",()=>Go("guides"));
                RowFor(0xe716,"Amigos y Discord","Actividad, invitaciones y voz",()=>Go("friends"));
                RowFor(0xe7bf,"Tienda","Ver precio, ofertas y regalos",()=>Choose("store"));
                RowFor(0xe8d6,"Música","Personalizar el sonido de la portada",()=>Choose("music"));
                if(Installed)RowFor(0xe945,"Energía por juego","Ajustar el perfil para este título",()=>Choose("energy"));
                break;
            case "install":
                if(game.source=="Epic")InstallOptions();
                if(NativeStores160.CanInstall(game)){
                    RowFor(0xe896,"Continuar con "+game.source,installStatus==""?NativeStores160.Describe(game):installStatus,()=>Go("confirm"));
                    if(game.source=="Xbox")RowFor(0xe896,"Instalar desde Windows","Comprobar el paquete y la licencia en Microsoft Store",()=>Go("xbox"));
                }
                if(game.source!="Epic")InstallOptions();
                RowFor(0xe72b,"Volver","Salir sin descargar",Back);
                break;
            case "xbox":case "confirm":
                bool windows=current.page=="xbox";
                RowFor(0xe72b,"Cancelar","Volver sin enviar la solicitud",Back);
                RowFor(0xe896,windows?"Solicitar descarga":"Continuar con "+game.source,
                    windows?"Windows usará la unidad configurada para aplicaciones.":"Confirma en el cliente la ubicación y las opciones que ofrezca.",
                    ()=>Choose(windows?"xbox-confirmed":"install-confirmed"));
                break;
            case "guides":
                if(guides!=null)foreach(var guide in guides){
                    Guide local=guide;
                    RowFor(0xe736,local.title,local.author+"   ·   "+local.summary,()=>{
                        headline=local.title;article="";Go("article");
                    });
                }
                break;
            case "friends":case "awards":
                bool friends=current.page=="friends";
                var payload=friends?social:awards;
                if(payload==null)break;
                if(friends&&SocialRows188(payload))break;
                if(friends&&current.filter==3&&
                    (payload.items.Any(i=>i.action=="update.steam")||activity!=null&&activity.On)){
                    bool watching=activity!=null&&activity.On;
                    RowFor(0xe7ed,watching?"Desactivar avisos de Steam":"Avisarme cuando alguien se conecte",
                        watching?"Activos durante esta sesión de Luma.":"Consulta pública del ID de Steam cada 75 s en esta sesión.",ToggleActivity);
                }
                if(friends&&current.filter==4){
                    if(activity!=null)foreach(var recent in activity.History186(payload)){
                        var evt=recent;
                        RowFor(0xe823,evt.title,evt.detail,()=>Run(evt),evt);
                    }
                    break;
                }
                foreach(var row in payload.items){
                    var item=row;
                    bool registered=!String.IsNullOrEmpty(item.action);
                    bool command=registered&&item.perform!=null;
                    if(friends&&current.filter!=0){
                        bool chat=item.action=="steam.chat";
                        if(current.filter==1&&!(chat&&item.ingame)||current.filter==2&&!(chat&&item.online)||current.filter==3&&chat)continue;
                    }
                    if(!friends&&current.filter!=0&&(registered||item.unlocked!=(current.filter==2)))continue;
                    if(!command&&(friends||registered)){
                        RowFor(0xe946,item.title,item.detail,null);continue;
                    }
                    RowFor(friends?0xe77b:command?0xe8a7:item.unlocked?0xe7c1:0xe72e,item.title,item.detail,
                        command?(Action)(()=>Run(item)):()=>Go("medal"),item);
                    if(friends&&current.filter==3&&item.action=="discord"){
                        RowFor(0xe720,"Micrófono de Discord","Silenciar o activar el micrófono de tu llamada.",()=>VoiceConfirm188(1));
                        RowFor(0xe7f5,"Audio de voz de Discord","Silenciar o recuperar el audio de tu llamada.",()=>VoiceConfirm188(2));
                    }
                }
                break;
        }
        current.at=Math.Max(0,Math.Min(current.at,rows.Count-1));
    }
    void ExecuteRow(int index){
        if(invoking||index<0||index>=rows.Count)return;
        current.at=index;
        if(rows[index].run==null){notice=rows[index].note;Draw(false);return;}
        rows[index].run();
    }
    void MenuInput(Keys k){
        if(current.page=="medal"){
            if(k==Keys.Enter||k==Keys.Space)Back();
            return;
        }
        if(k==Keys.X&&InContact188)return;
        if(k==Keys.X&&(current.page=="awards"||current.page=="friends")){
            if(current.page=="friends"&&current.filter==3&&trail.Count>0&&trail.Peek().page=="friends"){
                Back();return;
            }
            current.filter=(current.filter+1)%(current.page=="awards"?3:5);
            current.at=0;notice="";Draw(false);return;
        }
        if(k==Keys.Enter||k==Keys.Space){ExecuteRow(current.at);return;}
        int step=k==Keys.Down?1:k==Keys.Up?-1:
            k==Keys.Left||k==Keys.PageUp||k==Keys.BrowserBack?-PageSize:
            k==Keys.Right||k==Keys.PageDown||k==Keys.BrowserForward?PageSize:0;
        if(step!=0&&rows.Count>0){
            int at=Math.Max(0,Math.Min(current.at+step,rows.Count-1));
            if(at!=current.at){current.at=at;notice="";Draw(false);}
        }
    }
    async void Run(Item item){
        if(Preview||invoking)return;
        int ticket=epoch;
        invoking=true;notice="Abriendo…";Draw(false);
        try{
            string result=await Task.Run(()=>NativeCommunity160.Activate(item));
            if(ticket!=epoch)return;
            notice=result??"";
            if(item.action=="update.steam"){
                var data=await Task.Run(()=>NativeCommunity160.Social());
                if(ticket==epoch)ReplaceFriends177(data);
            }else if(notice==""&&item.action.StartsWith("update.",StringComparison.Ordinal)){
                social=null;Show(current);
            }else Draw(false);
        }catch{if(ticket==epoch){notice="Comprueba que el cliente esté disponible.";Draw(false);}}
        finally{if(ticket==epoch)invoking=false;}
    }

    // Only visible rows can request artwork. A summary card uses local
    // thumbnails only. Secret achievements stay hidden in every view.
    Border TileImage(Item item,int size,bool online){
        ImageSource image;
        bool found=icons.TryGetValue(item,out image);
        var b=Tag(image==null?(UIElement)Glyph(item.hidden?0xe72e:item.action!=""?0xe77b:0xe7c1,size*.40,item.unlocked?Gold:Ice):
            Photo(image,Stretch.Uniform),ColorOf(0x183448),size*.19);
        b.Width=b.Height=size;
        if(!found&&!Preview&&!item.hidden&&(item.image!=""||online&&item.icon!="")&&loading.Count<12&&loading.Add(item)){
            int ticket=epoch;
            var token=pending.Token;
            host.Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>ReadIcon(item,online,ticket,token)));
        }
        return b;
    }
    async void ReadIcon(Item item,bool online,int ticket,CancellationToken token){
        ImageSource image=null;
        try{
            token.ThrowIfCancellationRequested();
            image=await Task.Run(()=>{
                token.ThrowIfCancellationRequested();
                return ClassicArt.Read(online?NativeCommunity160.Picture(item):item.image,"cover");
            },token);
        }catch{}
        finally{loading.Remove(item);}
        if(!Active)return;
        if(ticket==epoch){
            if(icons.Count>100)icons.Clear();
            icons[item]=image;
        }
        Redraw();
    }
    string Heading{
        get{
            switch(current.page){
                case "awards":return "Logros";
                case "guides":return "Guías";
                case "friends":return current.voice188!=0?"Voz de Discord":InContact188?"Actividad de tu amigo":current.filter==3?"Invitaciones y grupos":"Amigos y Discord";
                case "install":return "Instalar";
                case "confirm":case "xbox":return "Confirmar instalación";
                default:return "Opciones del juego";
            }
        }
    }
    string Subtitle{
        get{
            if(notice!="")return notice;
            switch(current.page){
                case "friends":return SocialSubtitle188();
                case "awards":return awards==null?"Consultando el progreso local…":awards.summary+"    /    "+new[]{"Todos","Pendientes","Conseguidos"}[current.filter];
                case "guides":return guides==null?"Consultando Steam Community…":"Steam Community   ·   "+guides.Length+" guías";
                case "options":return game.name;
                default:return NativeStores160.Describe(game);
            }
        }
    }
    void Menu(Grid parent){
        var page=current.page;
        HeroImage(parent,wall);
        parent.Children.Add(new Border{Background=ColorOf(0x060b12,197)});
        if(page=="medal"){Medal(parent);return;}
        Commands();
        int first=Math.Min(Math.Max(0,current.at-2),Math.Max(0,rows.Count-PageSize));
        At(parent,Tag(null,ColorOf(0x0d1927,246),34,ColorOf(0x335168)),88,64,1744,952);
        var inner=At(parent,new Grid{ClipToBounds=true},112,88,643,904);
        HeroImage(inner,wall??cover);
        inner.Children.Add(new Border{Background=Fade(0x091320,92,240,90)});
        bool personal=page=="friends";
        var selected=rows.Count>0?rows[current.at]:null;
        var item=selected==null?null:selected.item;
        if(personal){
            ContactHero188(inner,InContact188?SelectedContact188():item);
        }else if(item!=null&&item.action==""){
            At(inner,TileImage(item,185,true),67,102,185,185);
            At(inner,Label(item.hidden?"LOGRO OCULTO":item.unlocked?"CONSEGUIDO":"LOGRO",22,item.unlocked?Gold:Ice,true),65,340,520,40);
            var title=Label(item.title,41,Paper,true,true);title.MaxWidth=522;
            At(inner,new Viewbox{Child=title,StretchDirection=StretchDirection.DownOnly},64,384,519,140);
            var note=Label(item.detail,27,Muted,false,true);note.MaxWidth=521;
            At(inner,new Viewbox{Child=note,StretchDirection=StretchDirection.DownOnly},63,546,519,276);
        }else{
            if(cover!=null)At(inner,Photo(cover,Stretch.Uniform),127,66,390,450);
            else if(logo!=null)At(inner,Photo(logo,Stretch.Uniform),73,99,495,352);
            else At(inner,Glyph(0xe7fc,122,Ice),123,140,390,279);
            At(inner,Label(game.source.ToUpperInvariant(),24,Mint,true),61,558,519,42);
            var label=Label(game.name,40,Paper,true,true);label.MaxWidth=516;
            At(inner,new Viewbox{Child=label,StretchDirection=StretchDirection.DownOnly},59,615,518,128);
            var msg=page=="guides"?"Lee las guías sin salir de la biblioteca.":Installed?"Instalado":"Sin instalar";
            At(inner,Label(msg,23,Muted,false,true),61,751,516,100);
        }
        At(parent,Label(Heading,48,Paper,true),821,107,835,73);
        var close=At(parent,Tag(Glyph(0xe72b,25,Paper),ColorOf(0x213a51),21),1706,115,68,59);
        Tap(close,"Volver",Back);
        var hint=Label(Subtitle,25,notice==""?Muted:Gold,false,true);hint.MaxWidth=950;
        At(parent,new Viewbox{Child=hint,StretchDirection=StretchDirection.DownOnly},824,187,947,76);
        if(page=="awards"&&awards!=null&&awards.total>0&&awards.unlocked>=0)
            At(parent,new Grid{Children={Meter(awards.unlocked,awards.total)}},826,255,937,30);
        for(int i=first;i<Math.Min(rows.Count,first+PageSize);i++){
            int n=i;
            bool selectedRow=n==current.at;
            var option=rows[i];
            var grid=new Grid();
            var row=At(parent,Tag(grid,selectedRow?ColorOf(0x153d4b):ColorOf(0x142638),20,
                selectedRow?Mint:ColorOf(0x23384c)),820,297+122*(n-first),948,109);
            if(option.item!=null&&(option.item.action==""||option.item.image!=""))
                At(grid,TileImage(option.item,76,true),17,14,76,76);
            else At(grid,Glyph(option.glyph,34,selectedRow?Mint:Ice),17,15,76,76);
            var text=At(grid,Label(option.title,26,Paper,true),113,7,754,36);
            var note=At(grid,Label(option.note,20,selectedRow?ColorOf(0xcfefef):Muted,false,true),113,42,761,56);
            note.LineHeight=25;
            text.ToolTip=option.title;note.ToolTip=option.note;
            if(option.run!=null){
                At(grid,Glyph(0xe76c,22,selectedRow?Mint:Muted),881,23,48,57);
                Tap(row,option.title,()=>ExecuteRow(n));
            }
        }
        if(rows.Count==0&&notice==""){
            string msg=page=="guides"&&guides!=null?"No hay guías legibles para este juego.":
                page=="awards"&&awards!=null?"No hay logros en esta selección.":
                page=="friends"&&current.filter==4?(activity!=null&&activity.On?"Aquí verás las próximas conexiones y partidas.":"Activa los avisos en Grupos con Y para ver la actividad."):
                page=="friends"&&social!=null?"Sin contactos con este estado. Usa X para cambiar de vista.":"Preparando la lista…";
            At(parent,Label(msg,29,Muted,true,true),827,432,890,133);
        }
        bool feed=page=="awards"||page=="friends";
        bool filter=feed&&!InContact188&&(!personal||storeProgress177)&&!(personal&&current.filter==3&&trail.Count>0&&trail.Peek().page=="friends");
        var keys=Hints(filter?"X":"","Filtrar",feed&&current.voice188==0&&(!personal||storeProgress177)||page=="guides"?"Y":"",personal&&current.filter!=3?"Grupos":"Actualizar",selected!=null&&selected.run!=null?"A":"","Elegir","B","Volver");
        At(parent,keys,824,916,716,60);
        if(rows.Count>0){
            var count=At(parent,Label((current.at+1)+"   /   "+rows.Count,22,Muted,true),1530,917,230,58);
            count.TextAlignment=TextAlignment.Right;
        }
    }
    void Medal(Grid parent){
        var item=rows[trail.Peek().at].item;
        var box=new Grid();
        At(parent,Tag(box,ColorOf(0x0c1b2b,249),32,ColorOf(0x3a586f)),200,218,1520,644);
        At(box,TileImage(item,260,true),89,159,260,260);
        At(box,Label(item.hidden?"LOGRO OCULTO":item.unlocked?"CONSEGUIDO":"LOGRO",24,Gold,true),440,68,900,47);
        var title=Label(item.title,48,Paper,true,true);title.MaxWidth=958;
        At(box,new Viewbox{Child=title,StretchDirection=StretchDirection.DownOnly},438,122,970,123);
        var text=Label(item.detail,31,Muted,false,true);text.MaxWidth=957;
        At(box,new Viewbox{Child=text,StretchDirection=StretchDirection.DownOnly},438,248,972,248);
        var close=At(box,Chip("B    Volver",Mint),435,531,190,62);Tap(close,"Volver",Back);
    }
    readonly List<FrameworkElement> guideHeadings=new List<FrameworkElement>();
    void JumpSection(int direction){
        if(scroll==null||guideHeadings.Count==0)return;
        var offsets=guideHeadings.Select(x=>x.TranslatePoint(new Point(),scroll).Y+scroll.VerticalOffset).ToArray();
        double top=scroll.VerticalOffset;
        double target=direction>0?offsets.FirstOrDefault(y=>y>top+6):offsets.LastOrDefault(y=>y<top-6);
        if(direction>0&&target==0)target=scroll.ScrollableHeight;
        MoveScroll(target-top);
    }
    StackPanel GuideBody(){
        var body=new StackPanel{Margin=new Thickness(0,0,52,40)};
        guideHeadings.Clear();
        string content=notice!=""?notice:article==""?"Abriendo la guía…":article;
        // Community156.Read emits CRLF between sections. Preserve paragraphs
        // inside a section. No markup, URLs or controls come from guide text.
        foreach(var block in content.Split(new[]{"\r\n\r\n"},StringSplitOptions.RemoveEmptyEntries)){
            string section=block;int split=section.IndexOf("\r\n",StringComparison.Ordinal);
            if(split>0&&split<=242&&guideHeadings.Count<150){
                var title=Label(section.Substring(0,split),32,Mint,true,true);
                title.Margin=new Thickness(0,0,0,16);guideHeadings.Add(title);body.Children.Add(title);
                section=section.Substring(split+2);
            }
            var text=Label(section,29,ColorOf(0xd3dfec),false,true);
            text.Margin=new Thickness(0,0,0,35);text.LineHeight=45;body.Children.Add(text);
        }
        return body;
    }
    void Article(Grid layer){
        string author=guides!=null&&trail.Count>0&&trail.Peek().at<guides.Length?guides[trail.Peek().at].author:"";
        At(layer,Label("STEAM COMMUNITY    /    GUÍAS"+(String.IsNullOrWhiteSpace(author)?"":"     ·     "+author),24,Mint,true),198,57,1480,43);
        var text=Label(headline,45,Paper,true,true);text.MaxWidth=1490;
        At(layer,new Viewbox{Child=text,StretchDirection=StretchDirection.DownOnly},196,105,1495,120);
        var body=GuideBody();
        scroll=At(layer,new ScrollViewer{Content=body,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility=ScrollBarVisibility.Hidden,CanContentScroll=false,Focusable=false},202,266,1498,652);
        ScrollPosition(layer,1700,266,652);
        var hints=Label(Skin62.Prompt("↑ ↓   Leer       LT / RT   Página"+(guideHeadings.Count>1?"       LB / RB   Sección":"")+"       Y   Actualizar"),24,Muted,true);
        At(layer,new Viewbox{Child=hints,StretchDirection=StretchDirection.DownOnly},202,969,HasGallery?920:1160,53);
        if(HasGallery){
            var show=At(layer,Chip(Skin62.Button("X")+"    Guía visual",Ice),1180,960,278,63);
            Tap(show,"Ver la guía ilustrada",Illustrations);
        }
        var close=At(layer,Chip("B    Volver",Mint),1489,960,198,63);Tap(close,"Volver",Back);
    }
}
