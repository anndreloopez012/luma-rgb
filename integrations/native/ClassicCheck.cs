using System;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Keys=System.Windows.Forms.Keys;
using Modifiers=System.Windows.Input.ModifierKeys;
using Game=NativeLibrary159.Entry;

internal sealed partial class ClassicHost {
    static int checkedCases;
    static void Require(bool ok,string why){
        if(!ok)throw new InvalidOperationException("Native validation: "+why);
        ++checkedCases;
    }
    static RenderTargetBitmap Capture(FrameworkElement view,string name,int w=1920,int h=1080){
        view.Measure(new Size(w,h));view.Arrange(new Rect(0,0,w,h));view.UpdateLayout();
        var frame=new DispatcherFrame();
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(520)};
        timer.Tick+=delegate{timer.Stop();frame.Continue=false;};
        timer.Start();Dispatcher.PushFrame(frame);
        view.UpdateLayout();
        var render=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        render.Render(view);
        var encoder=new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(render));
        using(var output=File.Create(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,name+".png")))encoder.Save(output);
        return render;
    }
    static byte[] Pixels(BitmapSource image){
        var data=new byte[4*image.PixelWidth*image.PixelHeight];
        var source=new FormatConvertedBitmap(image,PixelFormats.Bgra32,null,0);
        source.CopyPixels(data,4*image.PixelWidth,0);
        return data;
    }
    // Local evidence, never a source of artwork. The comparison intentionally
    // includes animation phase, system overlays, clock and other differences.
    static void Compare(BitmapSource render,string reference){
        var target=BitmapFrame.Create(new Uri(Path.GetFullPath(reference)),BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.OnLoad);
        int w=Math.Min(render.PixelWidth,target.PixelWidth),h=Math.Min(render.PixelHeight,target.PixelHeight);
        if(w<1916||h<1076||target.PixelWidth>1920||target.PixelHeight>1080)throw new InvalidDataException("Use a 1920x1080 reference without scaling.");
        var a=Pixels(render);var b=Pixels(target);
        bool equal=w==render.PixelWidth&&h==render.PixelHeight;
        Console.WriteLine("Native 1920x1080 vs {0}x{1}, mean absolute error RGB per channel (0..255)",target.PixelWidth,target.PixelHeight);
        Action<string,int,int,int,int> area=(label,x,y,right,bottom)=>{
            long sum=0,match=0,within4=0,beyond32=0;
            for(int j=y;j<bottom;++j)for(int i=x;i<right;++i){
                int u=4*(i+j*render.PixelWidth),v=4*(i+j*target.PixelWidth);
                int worst=0;
                for(int k=0;k<3;++k){int d=Math.Abs(a[u+k]-b[v+k]);sum+=d;worst=Math.Max(worst,d);}
                if(worst==0)++match;else equal=false;
                if(worst<=4)++within4;
                if(worst>32)++beyond32;
            }
            double count=(right-x)*(bottom-y);
            Console.WriteLine("{0}: {1:F3} / identical {2:F2}% / within 4 levels {3:F2}% / >32 levels {4} pixels",label,sum/(3*count),100*match/count,100*within4/count,beyond32);
        };
        area("Full",0,0,w,h);area("Header",0,0,w,108);area("Hero",50,156,735,465);
        area("Wordmark",50,236,430,412);
        area("Sky",980,108,w,470);area("Actions",62,475,1240,568);area("Categories",0,638,w,720);
        area("Shelf",20,740,1895,968);area("Footer",0,994,w,h);
        // Measure local integer displacement separately. No resampling,
        // fitting or exclusions enter the full-frame comparison above.
        var windows=new[]{new Rect(64,19,470,75),new Rect(1050,13,837,82),
            new Rect(66,161,550,63),new Rect(61,227,380,185),new Rect(63,408,540,60),
            new Rect(66,471,279,99),new Rect(349,471,267,99),new Rect(623,471,357,99),
            new Rect(982,471,263,99),new Rect(581,639,761,87),new Rect(188,998,946,73),
            new Rect(1452,998,437,73)};
        int fixedBlocks=0;
        foreach(var box in windows.Concat(Enumerable.Range(0,11).Select(i=>new Rect(26+170*i,743,166,221)))){
            long lowest=Int64.MaxValue;int bestX=0,bestY=0,ties=0;
            for(int dy=-2;dy<=2;dy++)for(int dx=-2;dx<=2;dx++){
                long difference=0;
                for(int y=(int)box.Top;y<(int)box.Bottom;y++){
                    int i=4*((int)box.Left+dx+(y+dy)*render.PixelWidth);
                    int j=4*((int)box.Left+y*target.PixelWidth);
                    for(int x=0;x<(int)box.Width;x++,i+=4,j+=4)
                        difference+=Math.Abs(a[i]-b[j])+Math.Abs(a[i+1]-b[j+1])+Math.Abs(a[i+2]-b[j+2]);
                }
                if(difference==lowest){ties++;continue;}
                if(difference>lowest)continue;
                lowest=difference;bestX=dx;bestY=dy;ties=0;
            }
            if(bestX==0&&bestY==0&&ties==0)fixedBlocks++;
            else Console.WriteLine("Check alignment at {0},{1}: dx={2} dy={3} ties={4}",box.Left,box.Top,bestX,bestY,ties);
        }
        Console.WriteLine("Best local registration at (0,0) within +/-2 px: {0}/{1} regions",fixedBlocks,windows.Length+11);
        Console.WriteLine(equal?"Visual comparison: identical":"Visual comparison: DIFFERENCES. Do not replace the installed launcher.");
    }
    void ReferenceCheck(string file,FrameworkElement view){
        sky.Reference();
        LoadPlayer();
        Bind(Read(),"Steam");
        var item=visible.FirstOrDefault(g=>g.token=="226840"||g.name=="Age of Wonders III");
        var index=Array.IndexOf(visible,item);
        Console.WriteLine("Steam {0}, selected index {1}, library {2}, categories {3}",visible.Length,index,all.Length,string.Join(" / ",groups));
        Console.WriteLine(string.Join(" | ",visible.Take(12).Select(g=>g.name)));
        Require(item!=null&&index>=0&&index<10,"target is not on the first shelf");
        Select(index);
        foreach(var game in visible.Take(10))covers[game.id]=ClassicArt.Thumbnail(game);
        Cards();
        ShowIdentity(item,ClassicArt.Get(item,"logo"),null,ClassicMetadata.Header(item));
        Part<TextBlock>("Clock").Text="12:14";
        Part<Button>("Notifications").Tag=true; // Unread notice in the supplied reference.
        Compare(Capture(view,"reference"),file);
        var ticket=launch.Show(item,Cover(item),ClassicArt.Get(item,"logo"),null);
        Capture(view,"launch");
        launch.Success(ticket);
        Gallery(false);
        var page=grid.VisibleEntries.ToArray();
        foreach(var g in page)covers[g.id]=ClassicArt.Thumbnail(g);
        grid.Refresh();
        Console.WriteLine("Grid: {0} / {1} covers",page.Count(g=>Cover(g)!=null),page.Length);
        Capture(view,"catalogue");
        Input(Keys.Enter);details.PreviewGame();Capture(view,"details");Input(Keys.Escape);
        Input(Keys.Escape);
        Input(Keys.F12);Capture(view,"quick",1280,720);Input(Keys.Escape);
        Tools("players");Capture(view,"players",1280,720);Input(Keys.Escape);
        int pages=0,entries=0;
        foreach(var name in groups.Concat(new[]{"Todos","Por instalar"})){
            var rows=Collection(name);
            OpenGrid(rows,0,name,false);
            int offset=0;
            do{
                var tiles=grid.VisibleEntries.ToArray();
                Require(tiles.SequenceEqual(rows.Skip(offset).Take(24)),"page "+name+" "+offset);
                entries+=tiles.Length;pages++;
                if(offset+24>=rows.Length)break;
                Input(Keys.BrowserForward);offset+=24;
            }while(offset<rows.Length);
            if(rows.Length>0){
                Input(Keys.End);Require(grid.Current==rows.Last(),"last "+name);
                Input(Keys.Right);Require(grid.Current==rows.Last(),"no overrun "+name);
                for(;offset>0;offset-=24)Input(Keys.PageUp);
                Require(grid.VisibleEntries.First()==rows.First(),"return to first page "+name);
            }
            Input(Keys.Escape);Require(!grid.Active,"exit "+name);
        }
        Console.WriteLine("Checked {0} pages across {1} collections ({2} entries including overlaps)",pages,groups.Length+2,entries);
    }
    void CheckFavoriteGap179(Game[] games,Action<int> press){
        Require(MemoryProfiles&&groups[group]=="Favoritos"&&order.favorites.Count==0,"isolated empty favorites");
        foreach(bool gallery in new[]{false,true}){
            foreach(int shoulder in new[]{256,512}){
                // Keep an unrelated game between the visible gallery matches.
                order.Star(games[2].id);
                if(gallery)order.Star(games[11].id);
                order.Star(games[1].id);order.Star(games[0].id);
                Category(group);Select(1);
                if(gallery){
                    Gallery(true);grid.Append("Orbita 0");press(32768);
                    Require(grid.Active&&!grid.Typing&&grid.Current==games[1],"filtered favorite anchor");
                }
                press(4096);press(16384);
                Require(details.Active&&target==games[1]&&!order.favorites.Contains(games[1].id),"X removes the open favorite");
                press(shoulder);
                var adjacent=shoulder==256?games[0]:games[2];
                Require(details.Active&&target==adjacent&&(gallery?grid.Current:chosen)==adjacent,"LB/RB across a removed favorite");
                // Remove the first/last visible result as well. Both directions
                // must wrap to the last remaining match, never a hidden card.
                press(16384);press(shoulder);
                Require(target==(shoulder==256?games[2]:games[0]),"favorite removal at collection boundary");
                press(16384);
                Require(!details.Active&&target==null&&(gallery?grid.Current==null:chosen==null),"last favorite returns to empty results");
                if(gallery){
                    press(8192);
                    Require(grid.Current==games[11]&&order.favorites.SequenceEqual(new[]{games[11].id}),"clear search keeps hidden favorite");
                    press(16384);press(8192);
                }
                Require(!grid.Active&&!details.Active&&order.favorites.Count==0,"favorites cleared");
            }
            order.Star(games[1].id);order.Star(games[0].id);
            Category(group);Select(1);
            if(gallery)Gallery(false);
            press(4096);press(16384);press(16384);press(8192);
            Require(!details.Active&&(gallery?grid.Current:chosen)==games[1]&&order.favorites.Count==2,
                "restore the same selection after removing and re-adding a favorite");
            if(gallery)press(8192);
            order.favorites.Clear();Category(group);
        }
    }
    void VerifyPad(FrameworkElement view){
        var games=Enumerable.Range(1,60).Select(i=>new Game("steam_"+i,"Orbita "+i.ToString("D2"),"Steam","","",
            ()=>{throw new InvalidOperationException("Unexpected launch");}){token=i.ToString()}).ToArray();
        Bind(games,"Steam");
        var pad=new ClassicController();long now=0;
        int ticket=launch.Show(games[0]);Input(Keys.Escape);
        Require(!launch.Active,"dismiss splash without game side effects");
        int next=launch.Show(games[1]);launch.Success(ticket);
        Require(launch.Active,"ignore late launch");
        launch.Fail(next,"Sin conexión");Input(Keys.Enter);Require(!launch.Active,"dismiss failed launch");
        Func<int,Keys> step=mask=>pad.Step(0,mask,0,0,0,0,0,0,now+=80);
        Action<int> press=mask=>{step(0);Input(step(mask));};
        Require(step(4096)==Keys.None,"focus requires neutral");
        for(int i=1;i<=10;++i){press(8);Require(at==i,"right "+i);}
        Require(more,"Ver todos");
        press(4096);Require(grid.Active,"grid");
        now+=1500;Require(step(4096)==Keys.None,"held A");
        press(2);Require(grid.Current==games[8],"grid second row");
        Require(KeyboardInput(Keys.Up,Modifiers.None,false)&&grid.Current==games[0],"keyboard Up navigates the grid");
        press(2);press(1);
        Require(grid.Current==games[0]&&order.favorites.Count==0,"D-pad Up navigates the grid");
        var first=grid.VisibleEntries.First();press(512);
        var second=grid.VisibleEntries.First();Require(first!=second,"page down");
        press(4096);Require(details.Active,"grid to details");
        press(512);Require(grid.Current!=second&&target==grid.Current,"next game in details");
        press(256);Require(target==second&&grid.Current==second,"previous game in details");
        press(8192);Require(grid.Active&&!details.Active&&grid.VisibleEntries.First()==second,"return to page");
        press(16);Require(toolOpen&&menu=="game","grid game options");
        press(8192);Require(grid.Active&&!toolOpen,"back from options");
        press(32768);Require(grid.Typing,"keyboard");grid.Append("42");
        Require(grid.VisibleEntries.Count()==1,"keyboard query");
        Require(!KeyboardInput(Keys.X,Modifiers.None,false)&&KeyboardInput(Keys.F8,Modifiers.None,false)&&order.favorites.Count==0,
            "typing X is text and F8 cannot alter hidden favorites");
        press(16384);Require(grid.VisibleEntries.Count()>1&&order.favorites.Count==0,"controller X deletes during search");
        grid.Append("2");
        press(8192);Require(grid.Active&&!grid.Typing,"back from keys");
        for(int i=0;grid.Active&&i<2;i++)press(8192);
        Require(!grid.Active&&more,"back to shelf");
        press(4);Require(at==9&&chosen!=null,"return from More");
        press(1);Require(order.favorites.Contains(chosen.id),"favorite");
        Require(KeyboardInput(Keys.Up,Modifiers.None,false)&&KeyboardInput(Keys.Up,Modifiers.None,true)&&
                order.favorites.Contains(chosen.id),"virtual Up cannot undo a D-pad favorite");
        now+=1500;Require(step(1)==Keys.None,"held favorite");
        press(1);Require(order.favorites.Count==0,"second D-pad tap removes favorite");
        Require(!KeyboardInput(Keys.Up,Modifiers.Control,false)&&!KeyboardInput(Keys.F8,Modifiers.Alt,false)&&
                !KeyboardInput(Keys.X,Modifiers.Control,false)&&order.favorites.Count==0,"modified shortcuts ignored");
        Require(KeyboardInput(Keys.F8,Modifiers.None,false)&&KeyboardInput(Keys.F8,Modifiers.None,true)&&
                order.favorites.Contains(chosen.id),"F8 toggles once without autorepeat");
        press(16384);Require(lastAction=="play","play");
        press(4096);Require(details.Active,"details");
        press(8192);Require(!details.Active,"back from details");
        Input(Keys.F7);Require(details.Active,"achievements");press(8192);
        press(8192);Require(toolOpen,"left menu");Capture(view,"menu",1280,720);press(8192);
        Require(!anyPanel,"close menu");
        Input(Keys.F10);Require(store.Active,"store");Input(Keys.Escape);
        Require(!store.Active,"close store");
        Input(Keys.F11);Require(music.Active,"music");Input(Keys.Escape);
        Require(!music.Active,"close music");
        Input(Keys.F12);Require(toolOpen&&menu=="quick","quick panel");Input(Keys.Escape);
        press(256);Require(groups[group]=="Favoritos"&&visible.Length==1,"favorite collection");
        Gallery(false);Input(Keys.F8);Require(!grid.VisibleEntries.Any(),"empty grid after unstar");
        press(8192);Require(visible.Length==0&&chosen==null,"empty state");
        CheckFavoriteGap179(games,press);
        Capture(view,"empty",1280,800);
        press(512);Require(at==9,"restore focus by category");
        var migration=new SavedPlayer{favorites=new[]{"known","unknown"}};
        migration.sessions["known"]=new SavedSession{seconds=42,last="2025-01-02T12:30:00Z"};
        var guest=ConvertPlayer(migration,new System.Collections.Generic.Dictionary<string,string>{{"known","steam_1"}},null);
        Require(guest.favorites.SequenceEqual(new[]{"steam_1"})&&guest.recent.SequenceEqual(guest.favorites)&&
            guest.history["steam_1"].seconds==42,"guest import accepts only matched IDs");
        var old=chosen;
        Favorite(old);
        Tools("players");Require(tools.Count==12,"eight profiles, avatar and resume controls");
        MoveTool(7);press(4096);Require(player==7&&order.favorites.Count==0,"guest has separate favorites");
        Tools("players");MoveTool(8);press(4096);Require(menu=="avatars","avatar page");
        press(4096);Require(prefs.avatars[7]==0&&menu=="players","choose avatar");
        MoveTool(0);press(4096);
        Require(player==0&&order.favorites.Contains(old.id),"restore first profile");
        Action<string> click=id=>Part<Button>(id).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        click("LumaRailHome");Require(toolOpen&&menu=="menu","header menu");press(8192);
        click("LumaRailQuick");Require(toolOpen&&menu=="quick","header quick");press(8192);
        click("PART_ButtonDetails");Require(details.Active,"details button");press(8192);
        click("LumaAwards");Require(details.Active&&lastAction=="awards","awards button");press(8192);
        click("LumaFriends");Require(details.Active&&lastAction=="friends","friends button");press(8192);
        click("Downloads");Require(installs.Active,"downloads button");
        press(2);step(0);
        Input(pad.Step(0,0,0,25000,0,0,0,0,now+=80));press(4096);
        Require(!installs.Active&&grid.Active&&grid.Scope=="Por instalar","left stick up in Downloads");
        press(8192);Require(!grid.Active&&!anyPanel,"back from download browser");
        Notice("Biblioteca lista");Require(Equals(Part<Button>("Notifications").Tag,true),"unread indicator");
        click("Notifications");Require(toolOpen&&menu=="alerts","notifications button");
        Require(Equals(Part<Button>("Notifications").Tag,false),"clear unread indicator");press(8192);
        click("PART_ButtonSearch");Require(grid.Typing,"search button");press(8192);press(8192);
        click("Filters");Require(toolOpen&&menu=="filter","filter button");press(8192);
        var remote=new Game("steam_87","Orbita externa","Steam","","",null){token="87"};
        Bind(new[]{remote},"Steam");press(16384);
        Require(details.Active&&lastAction=="play","X sends uninstalled game to review");press(8192);
        Require(!details.Active,"cancel install");
        bool blocked=false;
        try{NativeStores160.Read(games,true);}catch(InvalidOperationException){blocked=true;}
        Require(blocked,"installed database import disabled");
        for(int i=0;i<4;i++){
            pad.Step(i,0,0,0,0,0,0,0,now++);
            Require(pad.Step(i,4096,0,0,0,0,0,0,now++)==Keys.Enter,"player "+i);
        }
    }
    static int Check(string reference){
        Require(!typeof(ClassicHost).Assembly.GetReferencedAssemblies().Any(x=>x.Name.StartsWith("Playnite",StringComparison.OrdinalIgnoreCase)),"Playnite assembly");
        if(reference==null){Require(ClassicArt.ContrastCheck(),"classic title contrast");CheckLibraryPads();ClassicSaves.Check();Require(NativeStores160.OwnershipCheck(),"isolated ownership");CheckIntro();VerifyOverlay();CheckSmart();ClassicDetails.Check();ClassicCommunity.Check();Require(ClassicRemote.Check(),"Moonlight");Require(ClassicInstall.Check(),"installations");Require(ClassicStore.Check(),"store");Require(ClassicReader.Check(),"reader");}
        using(var h=new ClassicHost(true)){
            var view=h.Canvas();
            if(reference==null){h.VerifyClassicGrid();h.VerifyPad(view);h.VerifyDesktop(view);h.VerifyRemote();h.VerifyContinue(view);h.VerifyLayout(view);}
            else h.ReferenceCheck(reference,view);
        }
        Require(!AppDomain.CurrentDomain.GetAssemblies().Any(a=>a.GetName().Name.StartsWith("Playnite",StringComparison.OrdinalIgnoreCase)),"Playnite runtime");
        Console.WriteLine("Host checks passed: "+checkedCases);return 0;
    }
}
