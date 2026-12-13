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
            ui.Load(5);ui.Render(folder,"music");
            ui.ChooseMusic();ui.Render(folder,"picker");ui.GoBack();AssertUi(!ui.closed&&!ui.exploring,"music back");
            ui.Load(6);ui.Render(folder,"install");
            AssertUi(ui.TabCount==10&&ui.actions.Count==3,"steam local progress");
            ui.Invoke(1);ui.Render(folder,"storage");ui.GoBack();AssertUi(!ui.closed,"storage back");
            AssertUi(EpicTransfer.SafeId("Demo_42")&&!EpicTransfer.SafeId("-login")&&!EpicTransfer.SafeId("foo/bar")&&!EpicTransfer.SafeId("COM1"),"safe identifiers");
            AssertUi(EpicTransfer.Progress("Progress: 14.15%")==14&&EpicTransfer.Progress("Progress: 100%")==99&&EpicTransfer.Progress("debug")==-1,"progress");
            AssertUi(!InstallBackend.Arguments("9NKX70BBCDRN").Contains("accept")&&InstallBackend.Arguments("9NKX70BBCDRN").Contains("--disable-interactivity"),"no auto consent");
            var samplePlan=EpicTransfer.Parse(ShopJson(@"{""game"":{""title"":""Prueba"",""app_name"":""Test"",""is_dlc"":false},""manifest"":{""app_name"":""Test"",""disk_size"":12345,""download_size"":5000}}"),"Test");
            AssertUi(samplePlan!=null&&samplePlan.Transfer==5000,"manifest");
            game.GameId="128";game.IsInstalled=true;AssertUi(ui.TabCount==9&&!CanOfferInstall(game),"play");
            game.IsInstalled=false;game.IsInstalling=true;AssertUi(!CanOfferInstall(game),"busy");
            game.IsInstalling=false;game.PluginId=Guid.Empty;AssertUi(!CanOfferInstall(game),"unknown");
            ui.Load(0);ui.Close();WaitLayout();
            AssertUi(parent.Children.Count==0&&!ui.timer.IsEnabled,"release");
            Console.WriteLine("PASS center · 10 screens, links, achievements, cancellation, navigation");
        }
    }
}
