using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Keys=System.Windows.Forms.Keys;
using Game=NativeLibrary159.Entry;
using Award=NativeCommunity160.Item;

// In-memory fixtures for --check. No Window, preferences, account, network,
// store client or installation is required to exercise the controller flow.
internal sealed partial class ClassicDetails {
    internal void PreviewGame(){
        if(!Preview||game==null||art==null)throw new InvalidOperationException("Offline only");
        cover=art(game,"cover");wall=art(game,"background");logo=art(game,"logo");
        meta=ClassicMetadata.Read(game);
        Redraw();
    }

    static ClassicReader.SteamGuide GuideSample(string id){
        const string picture="<img src='https://images.steamusercontent.com/ugc/123/demo/' alt='Ejemplo'>";
        return new ClassicReader.SteamGuide("321",id,"Mapa de la zona",picture+
            "<div data-appid=\"321\"><div class=\"subSectionTitle\">Mapa</div><div class=\"subSectionDesc\">"+
            picture+"<img src='https://other.invalid/ugc/123/demo/'>"+
            "<a href='https://other.invalid/'>Pista</a><script>alert(1)</script>"+new string('a',1800)+
            "</div><div class=\"subSectionTitle\">Coches</div><div class=\"subSectionDesc\">"+new string('b',1700)+"</div></div>");
    }
    internal static async System.Threading.Tasks.Task CheckGallery(Grid panel,ClassicReader.OfflinePage page){
        var game=new Game("steam_321","Prueba de galería","Steam","","",null){token="321"};
        var view=new ClassicDetails(panel,null,null,null){Preview=true};
        try{
            view.Open(game,"guides",new Luz.NativeOrder159());
            view.guideFixture=page;
            view.guides=Enumerable.Range(1,8).Select(i=>new Luz.Community156{id=i.ToString(),title="Guía "+i,author="Luma",summary="Local"}).ToArray();
            view.Draw(false);view.Input(Keys.Right);view.Input(Keys.A);
            bool stale=false;
            try{view.LoadGuide(GuideSample("1"));}catch(InvalidOperationException){stale=true;}
            if(!stale)throw new InvalidOperationException("Se aceptó una guía anterior");
            view.LoadGuide(GuideSample("6"));view.Redraw();panel.UpdateLayout();
            view.Input(Keys.Down);panel.UpdateLayout();
            var offset=view.scroll.VerticalOffset;
            if(offset<1||!view.HasGallery||view.guidePage.Pictures!=1||view.headline!="Guía 6")throw new InvalidOperationException("Guía de prueba");
            view.Input(Keys.X);
            if(view.gallery==null)throw new InvalidOperationException("Abrir la galería");
            await view.gallery.CheckGuide();
            view.Input(Keys.B);panel.UpdateLayout();
            if(view.gallery!=null||view.current.page!="article"||view.scroll.VerticalOffset!=offset)throw new InvalidOperationException("Volver al párrafo");
            view.Input(Keys.B);
            if(view.current.page!="guides"||view.current.at!=5||view.HasGallery)throw new InvalidOperationException("Volver a la misma guía");
            view.Input(Keys.B);
            if(view.Active)throw new InvalidOperationException("Cerrar la ficha");
        }finally{view.Close();}
    }

    static void CheckSocial188(ClassicDetails view,Luz.NativeOrder159 order,Action layout,Action<bool,string> verify){
        uint account=1;
        string first=NativeCommunity160.FriendId("52",account),next=NativeCommunity160.FriendId("77",account);
        string key=NativeCommunity160.SocialKey186(account,next);
        var known=new[]{new NativeCommunity160.Friend{id=first},new NativeCommunity160.Friend{id=next}};
        verify(NativeCommunity160.ResolveContact188(account,key,known)==next&&
            NativeCommunity160.ResolveContact188(2,key,known)==""&&
            NativeCommunity160.ResolveContact188(account,key,known.Take(1).ToArray())==""&&
            NativeCommunity160.ResolveContact188(account,key,known.Concat(known).ToArray())==""&&
            NativeCommunity160.ResolveContact188(account,NativeCommunity160.SocialKey186(account,"bad"),new[]{new NativeCommunity160.Friend{id="bad"}})=="",
            "disponibilidad de contacto por cuenta, pertenencia e identidad");
        Func<string> never=()=>{throw new InvalidOperationException("La prueba no debe activar clientes");};
        var one=new Award{title="Mismo alias",id=NativeCommunity160.SocialKey186(account,first),action="steam.chat",perform=never};
        var two=new Award{title="Mismo alias",id=key,action="steam.chat",online=true,ingame=true,
            detail="Steam   ·   Jugando a Prueba   ·   Abrir chat",perform=never};
        var panel=new Award{title="Invitar o unirse en Steam",action="steam.friends",perform=never};
        var refresh=new Award{title="Consultar estados públicos",action="update.steam",perform=never};
        var original=new NativeCommunity160.Result{socialOwner=account,items=new[]{panel,refresh,one,two}};
        view.Open(null,"friends",order);
        view.social=original;view.Draw(false);layout();
        verify(view.rows[0].item==one&&view.rows[1].item==two&&!view.rows[1].note.Contains("Abrir chat"),
            "amigos antes de los ajustes");
        view.Input(Keys.Down);view.Input(Keys.A);layout();
        verify(view.InContact188&&view.SelectedContact188()==two&&view.rows.Count==5&&
            view.rows[0].title=="Abrir chat"&&view.rows[1].title=="Jugar juntos"&&view.rows[2].title=="Ver perfil público",
            "actividad, chat, invitaciones y perfil sin salir al cliente");
        view.Input(Keys.Down);view.Input(Keys.Y);layout();
        verify(view.current.filter==3&&view.rows.Any(r=>r.item==panel)&&view.rows.All(r=>r.item!=two),"grupos separados");
        view.Input(Keys.B);
        verify(view.InContact188&&view.current.at==1,"regreso desde grupos");
        view.ReplaceFriends177(new NativeCommunity160.Result{socialOwner=account,items=original.items.Reverse().ToArray()});
        view.Input(Keys.B);layout();
        verify(!view.InContact188&&view.rows[view.current.at].item==two&&view.current.at==0,"volver al mismo amigo tras cambio de orden");
        view.Input(Keys.A);
        view.ReplaceFriends177(new NativeCommunity160.Result{socialOwner=account,items=new[]{one}});
        verify(view.SelectedContact188()==null&&view.rows.Count==1&&view.rows[0].title=="Volver a Amigos",
            "retirar acciones si desaparece el contacto");
        view.Input(Keys.B);view.Input(Keys.A);
        view.ReplaceFriends177(new NativeCommunity160.Result{socialOwner=2,items=new[]{one}});
        verify(view.SelectedContact188()==null&&view.rows.Count==1,"retirar acciones al cambiar de cuenta");
        view.Input(Keys.B);view.Close();
        view.Open(null,"friends",order,false);view.social=original;view.Draw(false);layout();
        view.Input(Keys.Y);
        verify(view.rows.Count==1&&view.rows[0].item==null&&view.current.filter==0,"invitado sin contactos ni cambios de cuenta");
        view.Input(Keys.A);verify(!view.Active,"regreso del invitado");
        Console.WriteLine("PASS social card, account-bound friend selection, invitation routes, back, reordered contacts and guests. No external actions.");
    }

    static void CheckHero179(Grid grid,Action layout,Action<bool,string> verify){
        var order=new Luz.NativeOrder159();
        string name=String.Join(" · ",Enumerable.Repeat("Una odisea <Luma> & {Orbit} más allá del horizonte",4));
        var game=new Game("steam_321",name,"Steam","","",null){token="321"};
        int taps=0,back=0;
        var view=new ClassicDetails(grid,null,(item,action)=>{
            verify(item==game&&action=="favorite","favorito de la ficha actual");
            taps++;order.Star(item.id);
        },()=>back++){Preview=true};
        Func<Grid> hero=()=>(Grid)((StackPanel)view.scroll.Content).Children[0];
        try{
            view.Open(game,"game",order);layout();
            var frame=hero();
            var header=(Button)frame.FindName("DetailsBack");
            var block=(Grid)frame.FindName("headline");
            var title=(TextBlock)frame.FindName("title");
            var bounds=title.TransformToAncestor(block).TransformBounds(new Rect(title.RenderSize));
            verify(frame.ActualHeight==440&&header.ActualHeight==106&&block.ActualHeight==291&&
                   block.ActualWidth==1720&&block.Margin==new Thickness(88,4,112,39),"medidas originales de la cabecera");
            var icon=(Image)frame.FindName("storeIcon");
            verify(icon.Source is System.Windows.Media.DrawingImage&&icon.ActualHeight==31&&icon.ActualWidth>0,
                   "icono de biblioteca integrado");
            verify(((TextBlock)frame.FindName("statusLabel")).Text=="Sin instalar"&&
                   ((TextBlock)frame.FindName("genre")).Text=="Juego"&&
                   ((TextBlock)frame.FindName("year")).Visibility==Visibility.Collapsed,"estado sin género ni año");
            verify(title.Visibility==Visibility.Visible&&title.Text==name&&title.FontSize==94&&title.LineHeight==110&&
                   title.Effect is System.Windows.Media.Effects.DropShadowEffect&&
                   ((Image)frame.FindName("logoArt")).Visibility==Visibility.Collapsed&&
                   bounds.Width>0&&bounds.Right<=1320.01&&bounds.Top>=-.01&&bounds.Bottom<=block.ActualHeight+.01,
                   "título largo sin logotipo, escalado y sin recortar");
            verify(((TextBlock)frame.FindName("heart")).Visibility==Visibility.Collapsed,"favorito inicialmente oculto");
            view.meta=new ClassicMetadata{genre="Aventura",year="2026"};
            view.logo=System.Windows.Media.Imaging.BitmapSource.Create(16,8,96,96,
                System.Windows.Media.PixelFormats.Bgra32,null,new byte[16*8*4],16*4);
            view.Input(Keys.X);layout();frame=hero();
            var heart=(TextBlock)frame.FindName("heart");
            var logo=(Image)frame.FindName("logoArt");
            verify(taps==1&&view.Starred&&heart.Visibility==Visibility.Visible&&
                   ((TextBlock)frame.FindName("genre")).Text=="Aventura"&&
                   ((TextBlock)frame.FindName("year")).Text.Trim()=="·    2026","metadatos y corazón al marcar con X");
            verify(logo.Source==view.logo&&logo.Visibility==Visibility.Visible&&logo.ActualWidth>0&&
                   logo.MaxWidth==780&&logo.MaxHeight==232&&((TextBlock)frame.FindName("title")).Visibility==Visibility.Collapsed,
                   "logotipo tardío sustituye al título");
            heart.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice,0,
                System.Windows.Input.MouseButton.Left){RoutedEvent=UIElement.MouseLeftButtonUpEvent});
            layout();
            verify(taps==2&&!view.Starred&&((TextBlock)hero().FindName("heart")).Visibility==Visibility.Collapsed,"toque en el corazón");
            ((Button)hero().FindName("DetailsBack")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            verify(!view.Active&&back==1,"volver tocando la cabecera");
        }finally{view.Close();}
    }
    internal static void Check(){
        var marks=new[]{"Steam","GOG","Epic","Xbox","Nintendo Switch","Local"}.Select(s=>ClassicRail.Brand(s)).ToArray();
        if(marks.Distinct().Count()!=marks.Length||marks.Any(m=>m==null||m.Bounds.IsEmpty)||ClassicRail.Brand("unknown")!=marks.Last())
            throw new InvalidOperationException("Store icons in details");
        var grid=new Grid{Width=1920,Height=1080};
        var order=new Luz.NativeOrder159();
        int calls=0,exits=0;
        string last="";
        var game=new Game("steam_321","Luma · Un viaje alrededor de la estrella azul","Steam","","",
            ()=>{throw new InvalidOperationException("Preview launched a game");}){token="321"};
        var remote=new Game(game.id,game.name,game.source,"","",null){token=game.token};
        var view=new ClassicDetails(grid,null,(entry,kind)=>{
            calls++;last=kind;
            if(kind=="favorite")order.Star(entry.id);
        },()=>exits++){Preview=true};
        Action<bool,string> verify=(ok,label)=>{if(!ok)throw new InvalidOperationException("Ficha WPF · "+label);};
        Action layout=()=>{
            grid.Measure(new Size(1920,1080));grid.Arrange(new Rect(0,0,1920,1080));grid.UpdateLayout();
        };
        CheckHero179(grid,layout,verify);
        view.Open(game,"game",order);
        var playable=(System.Windows.Media.LinearGradientBrush)view.dockButtons[0].Background;
        verify(playable.GradientStops.Count==3&&playable.GradientStops[0].Color.ToString()=="#FF59F8DC","acción Jugar turquesa");
        view.meta=new ClassicMetadata{description=String.Join("\n\n",Enumerable.Repeat("Una descripción larga para comprobar la lectura con el mando.",28))};
        view.awards=new NativeCommunity160.Result{summary="Prueba local",total=6,unlocked=2,items=Enumerable.Range(0,6)
            .Select(i=>new Award{title="Explorador "+i,detail="Objetivo "+i,unlocked=i<2}).ToArray()};
        view.Draw(false);layout();
        var hero=(Grid)((StackPanel)view.scroll.Content).Children[0];
        verify(((TextBlock)hero.FindName("statusLabel")).Text=="Instalado","estado de juego instalado");
        view.SelectBadge177(new Award());verify(view.current.page=="game","medalla anterior ignorada");
        view.SelectBadge177(view.awards.items[4]);layout();
        verify(view.current.page=="awards"&&view.current.at==4&&view.rows[4].item==view.awards.items[4],"mantener medalla elegida");
        view.Input(Keys.Enter);verify(view.current.page=="medal","abrir la misma medalla");
        view.Input(Keys.Escape);view.Input(Keys.Escape);layout();
        verify(view.current.page=="game","volver a la ficha inicial");
        view.Input(Keys.Down);layout();
        verify(view.scroll.VerticalOffset==92,"cruceta, 92 unidades por pulso");
        var offset=view.scroll.VerticalOffset;
        view.Input(Keys.F9);layout();
        verify(view.scroll.VerticalOffset==offset+72,"palanca derecha, 72 unidades por pulso");
        view.Input(Keys.F7);layout();
        verify(view.scroll.VerticalOffset==offset,"palanca derecha hacia arriba");
        view.Input(Keys.BrowserForward);layout();
        verify(Math.Abs(view.scroll.VerticalOffset-Math.Min(view.scroll.ScrollableHeight,offset+.82*view.scroll.ViewportHeight))<1,
            "gatillo avanza un 82 % del área de lectura");
        view.Input(Keys.BrowserBack);layout();
        verify(Math.Abs(view.scroll.VerticalOffset-offset)<1,"gatillo vuelve al párrafo");
        view.Input(Keys.End);layout();
        verify(view.scroll.VerticalOffset==view.scroll.ScrollableHeight,"fin de la ficha");
        view.MoveScroll(-view.scroll.ScrollableHeight);layout();view.Input(Keys.Down);layout();
        view.Input(Keys.Right);layout();
        verify(view.current.at==1&&(string)view.dockButtons[1].Tag=="Current"&&view.scroll.VerticalOffset==offset,"foco sin perder la lectura");
        view.Input(Keys.Y);view.Input(Keys.X);
        verify(view.rows.Count==4,"solo pendientes");
        view.Input(Keys.Enter);
        verify(view.current.page=="medal","insignia ampliada");
        view.Input(Keys.Escape);
        verify(view.rows.Count==4,"mantener filtro al volver");
        view.Input(Keys.Escape);layout();
        verify(view.current.page=="game"&&view.scroll.VerticalOffset>0,"conservar la posición de lectura");
        view.Input(Keys.PageUp);verify(last=="previous","cambiar de juego");
        view.Input(Keys.X);verify(view.Starred,"marcar favorito");
        view.Input(Keys.Escape);verify(!view.Active&&exits==1,"volver a biblioteca");
        view.Open(remote,"install",order);view.Input(Keys.Enter);
        verify(view.current.page=="confirm","confirmación de instalación");
        view.Input(Keys.Enter);
        verify(view.current.page=="install"&&calls==2,"seleccionar Cancelar de entrada");
        view.Input(Keys.Enter);view.Input(Keys.Down);view.Input(Keys.Enter);
        verify(!view.Active&&last=="install-confirmed"&&calls==3,"una sola solicitud tras confirmar");
        view.Open(game,"guides",order);
        view.guides=new[]{new Luz.Community156{title="Ejemplo",id="1",author="Luma",summary="Prueba"}};
        view.Draw(false);view.Input(Keys.Enter);
        verify(view.current.page=="article","abrir guía");
        view.article="Pistas\r\n"+new string('a',1800)+"\r\n\r\nCoches\r\n"+new string('b',1600);
        view.Redraw();layout();
        verify(view.guideHeadings.Count==2,"secciones");
        view.Input(Keys.PageDown);layout();verify(view.scroll.VerticalOffset>0,"siguiente sección");
        view.Input(Keys.PageUp);layout();verify(view.scroll.VerticalOffset<1,"sección anterior");
        var sample=GuideSample("1");
        verify(sample.Pictures==1&&sample.Text.Contains("Pista"),"ilustración dentro de la guía");
        verify(!ClassicReader.Allowed(sample.Url(false),null),"sin ampliar la tienda");
        foreach(string address in new[]{"http://images.steamusercontent.com/ugc/123/demo/",
            "https://images.steamusercontent.com.bad.invalid/ugc/123/demo/","https://images.steamusercontent.com/account",
            "https://evil@images.steamusercontent.com/ugc/123/demo/","https://images.steamusercontent.com:444/ugc/123/demo/"})
            verify(!ClassicReader.SteamGuide.Asset(address),"rechazar imagen ajena a Steam");
        bool blocked=false;
        try{GuideSample("1&other=2");}catch(System.IO.InvalidDataException){blocked=true;}
        verify(blocked,"ID de guía validado");
        view.Input(Keys.B);view.Input(Keys.B);
        view.Open(null,"friends",order);
        view.social=new NativeCommunity160.Result{items=new[]{new Award{title="Discord",detail="Sin configurar"}}};
        view.Draw(false);layout();view.Input(Keys.Enter);
        verify(view.current.page=="friends"&&view.rows[0].run==null&&view.notice=="Sin configurar","Discord sin acción disponible");
        view.social=new NativeCommunity160.Result{items=new[]{
            new Award{title="J1",id="one",online=true,ingame=true,detail="Steam   ·   Jugando a Demo",action="steam.chat",perform=()=>""},
            new Award{title="J2",id="two",online=true,detail="Steam   ·   En línea",action="steam.chat",perform=()=>""},
            new Award{title="J3",detail="Steam   ·   Contacto local · En línea antes · En partida ayer",action="steam.chat",perform=()=>""},
            new Award{title="Discord",detail="Voz",action="discord",perform=()=>""}}};
        view.Draw(false);view.Input(Keys.X);verify(view.rows.Count==1&&view.rows[0].title=="J1","solo en partida");
        view.Input(Keys.X);verify(view.rows.Count==2,"en línea");
        view.Input(Keys.Down);
        var savedContacts=view.social;
        view.ReplaceFriends177(new NativeCommunity160.Result{items=savedContacts.items.Reverse().ToArray()});
        verify(view.current.at==0&&view.rows[0].item.id=="two","la selección sigue al contacto al cambiar de orden");
        view.ReplaceFriends177(new NativeCommunity160.Result{items=savedContacts.items.Where(c=>c.id!="two").ToArray()});
        verify(view.notice.Contains("filtro")&&view.rows.Count==1,"contacto ausente al actualizar");
        view.ReplaceFriends177(new NativeCommunity160.Result());
        verify(view.rows.Count==0&&view.current.filter==2,"sin actividad al cambiar de cuenta");
        view.ReplaceFriends177(savedContacts);
        verify(view.rows.Count==2&&view.current.filter==2,"retomar filtro con contactos");
        verify(NativeCommunity160.MissingPresence177("This profile is private").Contains("privada")&&
            NativeCommunity160.MissingPresence177(null).Contains("respondió"),"privacidad y falta de respuesta son estados distintos");
        view.Input(Keys.X);verify(view.rows.Count==3&&view.rows[0].title=="Discord"&&view.rows[2].title.Contains("voz"),"ajustes, voz e invitaciones");
        view.Input(Keys.Down);view.Input(Keys.A);layout();
        verify(view.current.voice188==1&&view.current.at==0&&view.rows[0].title=="Cancelar","micrófono con cancelación inicial");
        view.Input(Keys.A);verify(view.current.voice188==0&&view.current.at==1,"cancelación conserva la fila de Discord");
        view.Input(Keys.Down);view.Input(Keys.A);layout();
        verify(view.current.voice188==2&&view.current.at==0&&view.rows[0].title=="Cancelar","voz con cancelación inicial");
        view.Input(Keys.Down);view.Input(Keys.B);
        var target188=new IntPtr(1);var other188=new IntPtr(2);
        verify(NativeCommunity160.VoiceShortcut188(1,target188,target188,target188,false)=="^+m"&&
            NativeCommunity160.VoiceShortcut188(2,target188,target188,target188,false)=="^+d"&&
            NativeCommunity160.VoiceShortcut188(1,target188,other188,target188,false)==""&&
            NativeCommunity160.VoiceShortcut188(1,target188,target188,other188,false)==""&&
            NativeCommunity160.VoiceShortcut188(2,target188,target188,target188,true)==""&&
            NativeCommunity160.VoiceShortcut188(0,target188,target188,target188,false)=="",
            "atajos de voz solo al destino correcto y con foco");
        view.Input(Keys.X);verify(view.current.filter==4&&view.rows.Count==0&&view.Subtitle.Contains("Actividad"),"actividad privada sin activar avisos");
        view.Input(Keys.X);verify(view.current.filter==0&&view.rows.Count==4,"volver a todos los contactos");
        view.invoking=true;view.Input(Keys.Escape);
        verify(!view.Active&&!view.invoking,"abrir y cerrar Amigos sin dejar bloqueadas las acciones");
        view.Open(null,"friends",order);view.Input(Keys.Y);
        verify(view.current.filter==3,"acceso a invitaciones");
        view.Input(Keys.Escape);
        CheckSocial188(view,order,layout,verify);
        var tool=new Game("utility_431960","Herramienta","Steam","","",null){token="431960"};
        var strip181=Enumerable.Range(0,40*20*4).Select(i=>(byte)(i%4==3?255:i%251)).ToArray();
        var banner181=System.Windows.Media.Imaging.BitmapSource.Create(40,20,96,96,System.Windows.Media.PixelFormats.Bgra32,null,strip181,160);
        banner181.Freeze();
        var poster181=ClassicArt.UtilityPoster181(banner181);
        var same181=new byte[strip181.Length];
        poster181.CopyPixels(new System.Windows.Int32Rect(0,16,40,20),same181,160,0);
        verify(new ClassicRail.Card(tool).InformationOnly&&!new ClassicRail.Card(game).InformationOnly,"distintivos solo en tarjetas de juego");
        verify(poster181.IsFrozen&&poster181.PixelHeight==52&&same181.SequenceEqual(strip181)&&
            poster181==ClassicArt.UtilityPoster181(banner181)&&poster181==ClassicArt.UtilityPoster181(poster181)&&
            ClassicArchive.UtilityCover181("../otro")=="","cabecera de utilidad completa y sin recorte");
        view.Open(tool,"install",order);view.Input(Keys.Enter);layout();
        verify(view.current.page=="options"&&calls==3,"herramienta sin instalación");
        view.Input(Keys.Escape);view.Input(Keys.Escape);
        view.Open(game,"game",order);view.Input(Keys.PageDown);
        verify(last=="next","RB");
        view.Open(remote,"game",order);layout();
        var install=(System.Windows.Media.LinearGradientBrush)view.dockButtons[0].Background;
        verify(install.GradientStops.Count==2&&install.GradientStops[0].Color.ToString()=="#FF79EAFF"&&
            install.GradientStops[1].Color.ToString()=="#FF76B8FF","acción Instalar azul");
        var layer=(Grid)grid.Children[0];
        verify(!layer.HasAnimatedProperties&&!(layer.RenderTransform is System.Windows.Media.TranslateTransform),"fondo de ficha fijo");
        if(SystemParameters.ClientAreaAnimation&&!SystemParameters.HighContrast){
            var deck=(Grid)view.dockButtons[0].Parent;
            verify(deck.RenderTransform is System.Windows.Media.TranslateTransform,"botonera con animación independiente");
        }
        verify(view.current.at==0&&view.scroll.VerticalOffset==0&&view.trail.Count==0,"nueva ficha sin estado residual");
        view.Input(Keys.Escape);
        string id189="emu_switch_"+new string('1',24);
        var archived189=new ClassicArchive.Record{id=id189,name="Juego de prueba",source189="Nintendo Switch",
            previous=NativeLibrary159.EmulatorGuid159(id189).ToString("D")};
        var records189=new[]{archived189,archived189,null,
            new ClassicArchive.Record{id=id189+"x",name="Otro",previous=archived189.previous},
            new ClassicArchive.Record{id="emu_switch_"+new string('2',24),name="Sin validar",previous=archived189.previous}};
        var offline189=ClassicHost.KeepConsoleCards189(new Game[0],records189).Single();
        verify(offline189.id==id189&&offline189.source=="Nintendo Switch"&&offline189.guid==archived189.previous&&
            ClassicHost.OfflineConsole189(offline189)&&ClassicArchive.Info(offline189)&&new ClassicRail.Card(offline189).InformationOnly,
            "consola sin unidad · conserva identidad, sin descarga ni ejecución");
        view.Open(offline189,"install",order);layout();
        verify(view.current.page=="game"&&view.dockButtons[0].Content.ToString()=="Reintentar","consola desconectada con reintento");
        view.Input(Keys.Enter);verify(last=="rescan-console","reintento con mando sin instalación");
        view.Close();
        var live189=new Game(id189,offline189.name,offline189.source,"","",()=>{throw new InvalidOperationException("launch");});
        var after189=ClassicHost.KeepConsoleCards189(new[]{live189},records189).Single();
        verify(after189==live189&&!ClassicArchive.Info(after189),"consola reconectada · una ficha jugable");
        view.Open(after189,"game",order);layout();
        verify(view.dockButtons[0].Content.ToString()=="Jugar","consola disponible");
        view.Close();
        verify(ClassicMetadata.Plain("Texto<br/> &amp; <i>ejemplo</i>").Contains("& ejemplo"),"texto de tienda sin HTML");
    }
}
