// Offline fixtures only. No credentials, account, visible window or storefront action.
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Threading;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.Serialization;
using Playnite.SDK.Models;

public sealed partial class LumaCollections {
    internal sealed partial class GameCenter {
        enum Output{Off,PlayniteOnly,WindowsOnly}
        sealed class Preferences{
            public bool NotifyOnConnect{get;set;} public bool NotifyOnGameStart{get;set;}
            public Output NotificationOutputMode{get;set;}
        }
        static void AssertUi(bool ok,string name){if(!ok)throw new Exception("UI "+name);}
        static void WaitLayout(){
            var frame=new DispatcherFrame();
            var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(310)};
            timer.Tick+=delegate{timer.Stop();frame.Continue=false;};
            timer.Start();Dispatcher.PushFrame(frame);
        }
        void Render(string folder,string page){
            WaitLayout();
            host.Measure(new Size(1280,720));host.Arrange(new Rect(0,0,1280,720));host.UpdateLayout();
            AssertUi(host.Children.Contains(layer)&&stage.Children.Count==2&&actions.Count>0,page);
            AssertUi(feature.ActualHeight<=stage.ActualHeight+2,page+" height");
            if(folder==null)return;
            var render=new RenderTargetBitmap(1280,720,96,96,PixelFormats.Pbgra32);
            render.Render(host);
            var png=new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(render));
            using(var output=File.Create(Path.Combine(folder,page+".png")))png.Save(output);
        }
        void TestMusic118(Preferences prefs,string folder){
            string temp=Path.Combine(Path.GetTempPath(),"Luma-Center118-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);
            try{
                owner.musicDeck=new MusicDeck(prefs,prefs,new MusicPaths(temp,temp,temp));
                var deck=owner.musicDeck;
                game.IsInstalled=true;
                Application.Current.Resources["LumaMusicStatus"]="Sonando  ·  Overture (Obsession - Path of the Stars -…";
                Load(5);Render(folder,"music");
                AssertUi(actions.Count<=5,"music actions fit");
                Prepare118();Render(folder,"prepare");GoBack();
                AssertUi(!closed&&!musicSubpage&&!deck.clip.Armed(game.Id),"recording needs explicit confirmation");
                ShowAlbum118(new string[0],0);Render(folder,"missing-album");MusicPage();
                AssertUi(deck.BackgroundTrack118()==null,"initial shared theme");
                // File selection only. The fixture never starts playback.
                string shared=Path.Combine(temp,"Aurora.wav"),single=Path.Combine(temp,"Horizonte.wav");
                File.WriteAllBytes(shared,new byte[128]);File.WriteAllBytes(single,new byte[128]);
                Action<string> showFile=file=>{
                    musicFolders.Push(temp);
                    AudioFolderPage(temp,new List<FileSystemInfo>{new FileInfo(file)},0);
                };
                Invoke(actions.Count-2);Render(folder,"background118");
                AssertUi(BackgroundScope118&&musicSubpage&&!exploring,"shared background");
                Invoke(0);Render(folder,"background-picker118");
                AssertUi(BackgroundScope118&&exploring,"shared picker");
                showFile(shared);GoBack();
                AssertUi(BackgroundScope118&&exploring&&musicFolders.Count==0,"leave shared folder");
                GoBack();AssertUi(BackgroundScope118&&!exploring&&musicSubpage,"leave shared picker");
                GoBack();AssertUi(!BackgroundScope118&&!musicSubpage&&cursor==actions.Count-2,"shared back restores focus");
                Invoke(cursor);Invoke(0);showFile(shared);Invoke(0);
                AssertUi(BackgroundScope118&&deck.BackgroundTrack118()==shared&&deck.Personal(game.Id)==null,"background only");
                GoBack();Invoke(1);showFile(single);Invoke(0);
                AssertUi(!BackgroundScope118&&deck.BackgroundTrack118()==shared&&deck.Personal(game.Id)==single,"game only");
                Invoke(1);Invoke(0);
                AssertUi(deck.Personal(game.Id)==null&&deck.BackgroundTrack118()==shared,"restore game only");
                Invoke(actions.Count-2);Invoke(1);
                AssertUi(BackgroundScope118&&deck.BackgroundTrack118()==null,"restore shared automatic");
                Invoke(0);showFile(shared);var stale=actions[0].Item2;
                Load(1);AssertUi(!BackgroundScope118,"leave music tab");
                Load(5);Invoke(1);stale();
                AssertUi(!BackgroundScope118&&exploring&&deck.BackgroundTrack118()==null&&deck.Personal(game.Id)==null,"late callback ignored");
                Render(folder,"picker");GoBack();AssertUi(!closed&&!exploring,"music back");
            }finally{
                game.IsInstalled=false;
                if(owner.musicDeck!=null)owner.musicDeck.clip.Dispose();
                owner.musicDeck=null;
                if(Path.GetDirectoryName(temp)==Path.GetTempPath().TrimEnd(Path.DirectorySeparatorChar)&&
                    Path.GetFileName(temp).StartsWith("Luma-Center118-",StringComparison.Ordinal))Directory.Delete(temp,true);
            }
        }
        [STAThread]public static void Main(string[] args){
            var app=new Application();
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
            var plugin=(LumaCollections)FormatterServices.GetUninitializedObject(typeof(LumaCollections));
            plugin.market="GT";
            var game=new Game("Horizonte boreal"){GameId="128",PluginId=SteamLibraryId,CriticScore=87,CommunityScore=94,UserScore=91};
            var ui=new GameCenter(plugin,game);
            var folder=args.Length==1?args[0]:null;
            var parent=new Grid();
            var prefs=new Preferences();
            var pair=new InputPair();
            AssertUi(pair.Accept("Up",true,120)&&!pair.Accept("Up",false,132)&&pair.Accept("Up",true,210),"navigation pair");
            AssertUi(ShortcutTab("RightStickDown",true)==1&&ShortcutTab("RightStickDown",false)==-1&&ShortcutTab("RightStickRight",true)==2&&ShortcutTab("RightStickLeft",true)==5,"shortcuts");
            AssertUi(SectionTabs(1,true).Length==3&&SectionTabs(2,true).SequenceEqual(new[]{2,3,4,9})&&SectionTabs(9,true).Length==4,"sections");
            SetNoticeMode(prefs,true,false);
            AssertUi(prefs.NotifyOnConnect&&prefs.NotifyOnGameStart&&prefs.NotificationOutputMode==Output.PlayniteOnly,"active alerts");
            SetNoticeMode(prefs,true,true);AssertUi(prefs.NotificationOutputMode==Output.WindowsOnly,"background alerts");
            SetNoticeMode(prefs,false,true);AssertUi(!prefs.NotifyOnConnect&&!prefs.NotifyOnGameStart&&prefs.NotificationOutputMode==Output.Off,"muted");
            var events=new NoticeQueue();
            events.Reset(42);
            AssertUi(!events.Push(42,"Previo",false),"skip existing");
            AssertUi(events.Push(43,"Uno",false)&&events.Push(44,"Dos",false)&&!events.Push(44,"Dos",false),"no duplicate");
            AssertUi(events.MarkPreview(44)&&!events.Pop().Preview&&events.Pop().Preview&&events.Pop()==null,"ordered previews");
            for(int n=45;n<=52;n++)events.Push(n,"Aviso",false);
            AssertUi(events.Pop().Token==49,"limited queue");
            events.Clear();
            AssertUi(events.Pop()==null,"clear on focus loss");
            plugin.notices=true;
            ui.Show(parent,1);ui.Render(folder,"social");
            ui.Change(1);ui.Render(folder,"preferences");
            AssertUi(ui.tab==7,"friends settings");
            ui.Change(1);ui.Render(folder,"discord");
            AssertUi(ui.tab==8,"discord");
            ui.Change(1);AssertUi(ui.tab==1,"friends loop");
            var alert=BuildBanner("Alex está jugando a Portal 2",true);
            AssertUi(!alert.Focusable&&!alert.IsHitTestVisible,"toast focus");
            parent.Children.Add(alert);ui.Render(folder,"notice");parent.Children.Remove(alert);
            AssertUi(!PublicLink("file:///c:/test")&&!PublicLink("https://www.gog.com.invalid/path")&&
                !PublicLink("https://www.xbox.com@invalid.com/")&&PublicLink("https://store.steampowered.com/app/620/"),"host");
            ui.Load(0);WaitLayout();
            ui.awards=Enumerable.Range(1,31).Select(i=>new AchievementRow{
                Name=i==1?"El último faro":i==2?"Por encima de las nubes":i==3?"Todos a bordo":"Exploración "+i,
                Description="Cruza la cordillera y encuentra la estación del norte.",Unlocked=i<=7,UnlockDate=i<=7?"10 dic 2026":""
            }).ToList();
            ui.RenderAwards();ui.Render(folder,"achievements");
            ui.Invoke(0);ui.Cycle();AssertUi(ui.awardFilter==1,"filter");
            ui.Move(26);AssertUi(ui.cursor==ui.actions.Count-1,"clamp");
            var data=ui.store.Copy();
            data.Price="14,99 USD";data.Original="29,99 USD";data.Discount="-50%";data.Ends="22/12/2026 10:00";
            data.Reviews="96% positivas · 18 324";data.Players="13 825";data.Checked="13/12/2026 14:05";data.Expires=DateTime.UtcNow.AddMinutes(3);
            StoreWire.Cache[game.Id.ToString("N")+"|Steam|128|GT"]=data;
            ui.Load(2);ui.Render(folder,"price");
            ui.Invoke(2);ui.Render(folder,"pages");
            AssertUi(ui.tab==9&&ui.actions.Count==Sites.Length,"pages entry");
            AssertUi(Sites.All(s=>BrowseAllowed(s.Url,null)),"public catalogue");
            string allowedHost="store.steampowered.com";
            foreach(string blocked in new[]{"http://store.steampowered.com","file:///c:/foo","steam://run/123",
                "javascript:alert(1)","https://store.steampowered.com:999","https://www.xbox.com/",
                "https://store.steampowered.com@invalid.local","https://store.steampowered.com.invalid.test",
                "https://store.steampowered.com/%63heckout","https://store.steampowered.com/login/","https://store.steampowered.com/test.exe"})
                AssertUi(!BrowseAllowed(blocked,allowedHost),"blocked source "+blocked);
            for(int i=0;i<Sites.Length;i++){
                ui.Select(i);AssertUi(ui.cursor==i,"site cursor");
                if(folder!=null)ui.Render(folder,"site"+i);
                else{
                    ui.feature.Measure(new Size(425,Double.PositiveInfinity));
                    AssertUi(ui.feature.DesiredSize.Height<=ui.stage.ActualHeight,"source height");
                }
            }
            ui.NextSource();AssertUi(ui.visibleSites.All(x=>x.Type==1)&&ui.cursor==0,"gift filter");
            ui.NextSource();AssertUi(ui.visibleSites.Length==3&&ui.visibleSites[0].Title=="Humble Bundle","bundle filter");
            ui.Render(folder,"bundles");ui.NextSource();ui.NextSource();ui.NextSource();
            AssertUi(ui.sourceType==0&&ui.visibleSites.Length==Sites.Length,"filter loop");
            PromoCache.Items=new List<StoreInfo>{new StoreInfo{Title="Viaje al norte",Expires=data.Expires,Ends=data.Ends,Checked=data.Checked}};
            PromoCache.Market="GT";PromoCache.Refresh=data.Expires;
            ui.Load(3);ui.Render(folder,"free");
            var second=data.Copy();second.Store="GOG";second.Title="Bajo la luna";
            DealsCache.Items=new List<StoreInfo>{data,second};
            DealsCache.Market="GT";DealsCache.Refresh=data.Expires;
            ui.Load(4);ui.Render(folder,"deals");
            AssertUi(ui.shownDeals.Count==2,"all offers");
            ui.Invoke(0);ui.Render(folder,"offer");
            AssertUi(ui.activeDeal!=null,"native offer");ui.GoBack();
            AssertUi(ui.activeDeal==null&&!ui.closed&&ui.cursor==0,"native offer back");
            ui.Cycle();AssertUi(ui.shownDeals.Single().Store=="Steam","steam offers");
            ui.Cycle();AssertUi(ui.shownDeals.Single().Store=="GOG","gog offers");
            ui.TestMusic118(prefs,folder);
            ui.Load(6);
            AssertUi(ui.actions.Count==0,"no actions while checking");
            var disks=new[]{new InstallBackend.Disk{Letter="D:",Free=6L<<30,Total=10L<<30},new InstallBackend.Disk{Letter="E:",Free=1L<<30,Total=5L<<30}};
            ui.installStatus=new InstallBackend.Status("Sin transferencia","");
            ui.storage=disks;
            ui.clientFolders=Destinations.SteamLibraries(@"D:\Steam","\"path\" \"D:\\\\Steam\"\n\"path\" \"E:\\\\Games\"\n\"path\" \"E:\\\\..\\\\Games\"");
            ui.DrawInstall();ui.Render(folder,"install");
            AssertUi(ui.TabCount==15&&ui.actions.Count==3&&ui.clientFolders[1]==@"E:\Games\steamapps\common","library folders");
            ui.Invoke(0);AssertUi(!ui.closed,"no API, no installer");
            AssertUi(CanDelegate("Steam","128")&&!CanDelegate("Steam","00128")&&!CanDelegate("GOG","12?23")&&!CanDelegate("Epic","-y")&&!CanDelegate("Other","128"),"store scope");
            var paths=Destinations.EpicPaths("DefaultAppInstallLocation=D:/Juegos", @"{""InstallationList"":[{""InstallLocation"":""D:\\Juegos\\Demo""},{""InstallLocation"":""E:\\Epic\\Game""}]}");
            AssertUi(paths.SequenceEqual(new[]{@"D:\Juegos",@"E:\Epic"}),"Epic defaults");
            AssertUi(EpicTransfer.SafeTarget(@"D:\Juegos","Test",@"D:\Juegos\Test")&&!EpicTransfer.SafeTarget(@"D:\Juegos","Test",@"D:\Juegos\Otro"),"destination");
            foreach(string path in new[]{@"D:\",@"C:\Games",@"\\network\share",@"D:\Games\..",@"D:\Windows",@"D:\WindowsApps",@"D:\Games\CON",@"D:\PROGRA~1",@"D:\Game. ",@"D:\Games:stream","D:\\Game\" --hack"})
                AssertUi(!Destinations.Allowed(path,"D:"),"unsafe path "+path);
            AssertUi(!EpicTransfer.Enough(1L<<30,1)&&EpicTransfer.Enough((1L<<30)+1,1),"capacity");
            AssertUi(EpicTransfer.SafeId("Demo_42")&&!EpicTransfer.SafeId("-login")&&!EpicTransfer.SafeId("foo/bar")&&!EpicTransfer.SafeId("COM1"),"safe identifiers");
            AssertUi(EpicTransfer.Progress("Progress: 14.15%")==14&&EpicTransfer.Progress("Progress: 100%")==99&&EpicTransfer.Progress("debug")==-1,"progress");
            AssertUi(!InstallBackend.Arguments("9NKX70BBCDRN").Contains("accept")&&InstallBackend.Arguments("9NKX70BBCDRN").Contains("--disable-interactivity"),"no auto consent");
            var samplePlan=EpicTransfer.Parse(ShopJson(@"{""game"":{""title"":""Prueba"",""app_name"":""Test"",""is_dlc"":false},""manifest"":{""app_name"":""Test"",""disk_size"":12345,""download_size"":5000}}"),"Test");
            AssertUi(samplePlan!=null&&samplePlan.Transfer==5000,"manifest");
            samplePlan.Id="HorizonteBoreal";samplePlan.Title=game.Name;samplePlan.Size=4L<<30;samplePlan.Transfer=3L<<30;
            game.GameId=samplePlan.Id;game.PluginId=new Guid("00000002-dbd1-46c6-b5d0-b1ba559d10e4");
            ui.epic=samplePlan;ui.epicPath=@"D:\Epic Games";ui.DrawEpic();ui.Render(folder,"storage");
            AssertUi(ui.actions.Count==3,"one page");
            ui.Navigate("Right",true);AssertUi(ui.epicDrive==1&&ui.actions.Count==2,"insufficient capacity");
            ui.Navigate("Left",true);AssertUi(ui.epicDrive==0&&ui.actions.Count==3,"switch drive");
            ui.browseFolder=@"D:\Juegos";ui.DrawFolders(ui.browseFolder,new[]{@"D:\Juegos\Pruebas"});ui.Render(folder,"folder");
            ui.GoBack();AssertUi(!ui.closed&&ui.cursor==1&&ui.epicPath!=@"D:\Juegos","cancel folder");
            ui.browseFolder=@"D:\Juegos";ui.DrawFolders(ui.browseFolder,new string[0]);ui.Invoke(0);
            AssertUi(ui.epicPath==@"D:\Juegos"&&ui.cursor==1&&ui.browseFolder==null,"apply folder");
            ui.Invoke(2);AssertUi(plugin.epicJob==null,"no API, no job");
            game.PluginId=XboxPlugin;ui.offer=new InstallBackend.Product{Title="Horizonte boreal",Id="9NKX70BBCDRN"};
            ui.installStatus=new InstallBackend.Status("Disponible","Windows usará la unidad de aplicaciones. Puede requerir una licencia gratuita.");ui.DrawInstall();ui.Render(folder,"windows");
            AssertUi(ui.actions.Count==1,"windows only");
            game.PluginId=SteamLibraryId;
            game.GameId="128";game.IsInstalled=true;AssertUi(ui.TabCount==14&&!CanOfferInstall(game),"play");
            game.IsInstalled=false;game.IsInstalling=true;AssertUi(!CanOfferInstall(game),"busy");
            game.IsInstalling=false;game.PluginId=Guid.Empty;AssertUi(!CanOfferInstall(game),"unknown");
            AssertUi(CanDelegate("Xbox","9NKX70BBCDRN")&&CanDelegate("Xbox","9nkx70bbcdrn")&&!CanDelegate("Xbox","bad?key"),"Xbox product identifier");
            AssertUi(SectionTabs(10,false).SequenceEqual(new[]{10,14,11,12,13}),"console group");
            game.PluginId=SteamLibraryId;
            plugin.shelf70=new Shelf70();
            plugin.shelf70.games.Add(new Game70{id=game.Id.ToString("D"),source="Steam",name=game.Name,storeId="128",unlocked=9,total=17,seconds=8400,favorite=true,plays=8});
            plugin.shelf70.games.Add(new Game70{id=Guid.NewGuid().ToString("D"),source="Epic",name="Horizonte · El origen",storeId="Horizon",downloading=true});
            plugin.shelf70.games.Add(new Game70{id=Guid.NewGuid().ToString("D"),source="Playnite",name="El mar y las estrellas",platform="Nintendo Switch",emulation="Consola local",emulatorReady=true,installed=true,size=98200000});
            ui.Load(10);ui.Render(folder,"activity70");
            ui.Change(1);ui.Render(folder,"library90");
            AssertUi(ui.tab==14&&ui.actions.Count==1,"installed filter");
            ui.Invoke(0);ui.Render(folder,"detail90");AssertUi(ui.selected90!=null&&ui.actions.Count>=6,"library detail");ui.GoBack();
            AssertUi(ui.selected90==null&&ui.tab==14,"library back");
            ui.Cycle();ui.Cycle();ui.Cycle();ui.Render(folder,"finish90");
            AssertUi(ui.libraryFilter90==3&&ui.actions.Count==1,"progress filter");
            var originalShelf=plugin.shelf70;
            plugin.shelf70=new Shelf70();plugin.shelf70.games.AddRange(originalShelf.games);
            for(int i=0;i<21;i++)plugin.shelf70.games.Add(new Game70{id=Guid.NewGuid().ToString("D"),source="Steam",name="Tomo "+i,total=4,unlocked=3});
            ui.RefreshConsole70();
            AssertUi(ui.libraryPage90==18&&ui.libraryCards90[ui.cursor].id==game.Id.ToString("D"),"focus follows game across pages");
            ui.Invoke(ui.cursor);ui.GoBack();
            AssertUi(ui.libraryCards90[ui.cursor].id==game.Id.ToString("D"),"detail restores exact title");
            plugin.shelf70=originalShelf;ui.RefreshConsole70();AssertUi(ui.libraryPage90==0,"restore page");
            ui.Change(1);ui.Render(folder,"installs70");AssertUi(ui.tab==11,"installs page");
            ui.Invoke(2);ui.Render(folder,"byStore70");AssertUi(ui.storeFilter70=="Steam"&&ui.actions.Count==2,"store filter");
            ui.GoBack();AssertUi(ui.tab==11&&ui.storeFilter70==null,"store back");
            plugin.receipts90=new System.Collections.Generic.List<Receipt90>{new Receipt90{game=game.Id,provider=SteamLibraryId,key="128",source="Steam",name=game.Name,started=DateTime.UtcNow,stage=Stage90.Download,percent=33,detail="Disco D · 11 GB de 33 GB según Steam."}};
            ui.ConsolePage70();ui.Render(folder,"follow90");
            AssertUi(ui.actions.Count>1&&ui.tab==11,"tracking panel");plugin.receipts90.Clear();
            ui.Change(1);ui.Render(folder,"systems70");ui.Invoke(0);
            AssertUi(ui.emulatorFilter70=="Nintendo Switch"&&ui.actions.Count==2,"emulator filter");
            ui.GoBack();AssertUi(ui.emulatorFilter70==null&&ui.tab==12,"system reset");
            ui.stream70=new Stream70{host="Winpollo",active=true,port=47990};
            ui.Change(1);ui.Render(folder,"stream70");AssertUi(ui.tab==13&&ui.actions.Count==4,"streaming");
            plugin.modules110=new Module110.Options("handheld","stream,emulators,playnite");
            plugin.exists110=path=>true;
            plugin.shelf70.games.Add(new Game70{id=Guid.NewGuid().ToString("D"),source="Moonlight",name="Horizonte de mar",platform=Module110.Remote,remote110=true,managed110=true,installed=true});
            ui.Load(13);ui.Render(folder,"moonlight110");
            AssertUi(ui.tab==13&&ui.actions.Count==4,"Moonlight client");
            ui.Invoke(0);ui.Render(folder,"remote110");
            AssertUi(ui.tab==14&&ui.libraryFilter90==6&&ui.actions.Count==1,"remote category");
            ui.Invoke(0);ui.Render(folder,"remoteGame110");
            AssertUi(ui.tab==14&&ui.selected90!=null&&ui.actions.Count==6,"remote details include personal completion action");
            ui.GoBack();ui.NextList90();AssertUi(ui.libraryFilter90==0,"remote list wraps to installed");
            ui.Load(12);ui.Render(folder,"emulators110");
            AssertUi(ui.tab==12&&ui.actions.Count==3,"emulator setup links");
            ui.Load(13);ui.Change(1);AssertUi(ui.tab==10,"console loop");
            ui.Load(0);ui.Close();WaitLayout();
            AssertUi(parent.Children.Count==0&&!ui.timer.IsEnabled,"release");
            Console.WriteLine("PASS center · 15 tabs, music scopes, links, achievements, cancellation, navigation");
        }
    }
}
