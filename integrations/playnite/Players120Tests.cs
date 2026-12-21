// Synthetic shelf and off-screen WPF. No Playnite account, games or launcher actions.
using System;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Playnite.SDK.Models;

public sealed partial class LumaCollections {
    internal sealed partial class GameCenter {
        static void Check120(bool ok,string name){if(!ok)throw new Exception("Players120 "+name);}
        void Measure120(string folder,string label){
            var frame=new DispatcherFrame();
            var pulse=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(310)};
            pulse.Tick+=delegate{pulse.Stop();frame.Continue=false;};
            pulse.Start();Dispatcher.PushFrame(frame);
            host.Measure(new Size(1280,720));host.Arrange(new Rect(0,0,1280,720));host.UpdateLayout();
            Check120(feature.ActualHeight<=stage.ActualHeight+2&&actions.Count>0,label+" fit");
            if(folder==null)return;
            var bitmap=new RenderTargetBitmap(1280,720,96,96,PixelFormats.Pbgra32);bitmap.Render(host);
            var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));
            using(var file=File.Create(Path.Combine(folder,label+".png")))png.Save(file);
        }
        [STAThread]public static void Main(string[] args){
            var app=new Application();
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
            string temp=Path.Combine(Path.GetTempPath(),"LumaPlayers120-"+Guid.NewGuid().ToString("N"));
            string folder=args.Length>0?args[0]:null;
            var host=(LumaCollections)FormatterServices.GetUninitializedObject(typeof(LumaCollections));
            host.libraryDir70=temp;
            host.StartPlayers120();
            try{
                var g=new Game("Horizonte boreal"){IsInstalled=true};
                var heart=new Button{DataContext=g};
                var native=new System.Windows.Data.Binding("Favorite");
                heart.SetBinding(FrameworkElement.TagProperty,native);
                Gallery131.Heart120(heart,native,true);
                heart.DataContext=new Game("Otro"){Favorite=false};
                Check120(Object.Equals(heart.Tag,true),"guest survives late account update");
                Gallery131.Heart120(heart,native,null);
                Check120(Object.Equals(heart.Tag,false),"principal binding restored");
                var shelf=host.shelf70=new Shelf70();
                var main=new Game70{id=g.Id.ToString("D"),installed=true,favorite=true,source="Steam",name=g.Name,
                    unlocked=9,total=17,seconds=8400,plays=8,last="2026-01-01T10:00:00.0000000Z"};
                shelf.games.Add(main);
                var other=new Game70{id=Guid.NewGuid().ToString("D"),installed=true,remote110=true,name="Cielo",source="Moonlight",last="2026-01-02T10:00:00.0000000Z"};
                shelf.games.Add(other);
                shelf.games.Add(new Game70{id=Guid.NewGuid().ToString("D"),installed=true,downloading=true,last=main.last,name="En descarga"});
                shelf.games.Add(new Game70{id=Guid.NewGuid().ToString("D"),installed=true,emulation="Consola",last=main.last,name="Sin configuración"});
                var ui=new GameCenter(host,g);ui.Show(new Grid(),10);
                ui.Measure120(folder,"activity120");
                ui.Invoke(0);
                Check120(ui.Resume120&&ui.continue120.Count==2&&ui.continue120[0].id==other.id,"eligible ordered sessions");
                ui.Select(1);ui.Measure120(folder,"resume120");Check120(ui.loadedPoster90==main.id,"card preview");
                ui.GoBack();ui.Invoke(1);ui.Measure120(folder,"players120");
                ui.Invoke(1);
                var team=host.roster120;
                Check120(team.active==1&&team.players.Count==2,"add");
                ui.Invoke(3);Check120(ui.panel120==Panel120.Avatar,"avatars");
                ui.Select(4);ui.Measure120(folder,"avatars120");ui.Invoke(4);
                ui.Invoke(4);ui.Invoke(5);
                Check120(team.Current.avatar==4&&team.Current.favoritesFirst&&team.Current.localOnly,"preferences");
                Check120(Roster120.Continue(shelf.games,team.Current).Single()==main,"local only");
                team.Current.localOnly=false;
                Check120(Roster120.Continue(shelf.games,team.Current).First()==main,"favorite first");
                team.Current.localOnly=true;
                ui.GoBack();ui.Invoke(0);Check120(ui.continue120.Count==0,"no inherited history");
                ui.Measure120(folder,"empty120");ui.GoBack();
                Check120(host.PersonalHeart120(g)==false&&host.TogglePersonal120(g)&&host.PersonalHeart120(g)==true&&!g.Favorite,"guest heart");
                host.PlayPlayer120(g);host.PlayPlayer120(g);team.Switch(0);
                host.StopPlayer120(g,300);host.StopPlayer120(g,300);
                var baseRow=host.Rows120(shelf.games)[0];
                Check120(host.PersonalHeart120(g)==null&&baseRow.favorite&&baseRow.plays==8&&baseRow.seconds==8400&&baseRow.last==main.last,"principal protected");
                team.Switch(1);
                var personal=host.Rows120(shelf.games)[0];
                Check120(personal.favorite&&personal.plays==1&&personal.seconds==300&&personal.total==17&&personal.unlocked==9,"session recorded once even after switching");
                Check120(main.plays==8&&main.seconds==8400,"shelf unchanged");
                host.SavePlayers120();host.FlushPlayers120();host.StartPlayers120();
                team=host.roster120;
                Check120(!host.readOnly120&&!host.saveError120&&team.active==1&&team.Current.avatar==4&&team.Current.localOnly&&
                    team.Current.favoritesFirst&&host.Rows120(shelf.games)[0].seconds==300,"round trip");
                ui.Load(10);ui.Invoke(2);
                Check120(ui.tab==14&&ui.libraryFilter90==2&&ui.actions.Count==1,"personal favorites route");
                ui.Close();
                for(int i=2;i<8;i++)Check120(team.Switch(i),"each slot");
                Check120(!team.Switch(8)&&!team.Switch(-1)&&team.active==7,"bounded slots");
                File.WriteAllText(host.path120,"{broken");
                host.StartPlayers120();host.SavePlayers120();host.FlushPlayers120();
                Check120(host.readOnly120&&File.ReadAllText(host.path120)=="{broken","damaged roster retained");
                Console.WriteLine("Players120 OK · 8 slots, isolated favorites, preferences, playtime, controller panels and recovery");
            }finally{
                host.FlushPlayers120();
                if(File.Exists(host.path120))File.Delete(host.path120);
                if(Directory.Exists(temp))Directory.Delete(temp);
            }
        }
    }
}
