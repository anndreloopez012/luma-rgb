using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Newtonsoft.Json;
using Playnite.SDK.Models;

public sealed partial class LumaCollections {
    internal sealed partial class GameCenter {
        static int checks;
        static void Verify(bool ok,string which){checks++;if(!ok)throw new Exception("Collection "+which);}
        void Frame145(string name,string folder){
            var frame=new DispatcherFrame();
            var pulse=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(295)};
            pulse.Tick+=delegate{pulse.Stop();frame.Continue=false;};
            pulse.Start();Dispatcher.PushFrame(frame);
            host.Measure(new Size(1280,720));host.Arrange(new Rect(0,0,1280,720));host.UpdateLayout();
            Verify(feature.ActualHeight<=stage.ActualHeight+1&&actions.Count>0&&headline.ActualWidth>0,name+" layout");
            if(folder==null)return;
            var b=new RenderTargetBitmap(1280,720,96,96,PixelFormats.Pbgra32);b.Render(host);
            var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(b));
            using(var file=File.Create(Path.Combine(folder,name+".png")))png.Save(file);
        }
        [STAThread] public static void Main(string[] args){
            var app=new Application();
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
            var folder=args.FirstOrDefault();
            var plugin=(LumaCollections)FormatterServices.GetUninitializedObject(typeof(LumaCollections));
            var data=plugin.roster120=new Roster120();
            var shelf=plugin.shelf70=new Shelf70();
            var mode=Guid.NewGuid();var status=Guid.NewGuid();
            var g=new Game("Planeta azul"){FeatureIds=new List<Guid>{mode},CompletionStatusId=status,IsInstalled=true};
            var local=new Game70{id=g.Id.ToString("D"),name=g.Name,source="Steam",installed=true,seconds=80,plays=1};
            new Metadata145(mode,"Shared/Split Screen Co-op",status,"Finalizado").Apply(g,local);
            Verify(local.mode145==Mode145.Couch&&local.state145==Progress145.Finished,"SDK metadata");
            Verify(Metadata145.Classify("Cooperativo local")==Mode145.Couch,"spanish");
            Verify(Metadata145.Classify("Cooperativo en línea")==Mode145.Multi,"online");
            Verify(Metadata145.Classify("Co-op")==Mode145.Multi,"generic is not local");
            Verify(Metadata145.Classify("Single Player")==Mode145.None,"solo");
            var online=new Game70{id=Guid.NewGuid().ToString("D"),name="Anillos",mode145=Mode145.Multi,source="GOG"};
            var abandoned=new Game70{id=Guid.NewGuid().ToString("D"),name="Planeta",state145=Metadata145.State("Abandoned")};
            var newcomer=new Game70{id=Guid.NewGuid().ToString("D"),name="Multiplayer Co-op",total=3,unlocked=3,last="2026-01-01"};
            shelf.games.AddRange(new[]{local,online,abandoned,newcomer});
            Verify(Filter90(shelf.games,7).Single()==local,"no title inference");
            Verify(Filter90(shelf.games,8).SequenceEqual(new[]{local,online}),"all multiplayer");
            Verify(Filter90(shelf.games,9).Single()==online,"unplayed excluding abandoned");
            Verify(Filter90(shelf.games,10).Single()==local,"never infer from trophies");
            Verify(!JsonConvert.SerializeObject(shelf).Contains("145\""+":"),"phone stays separate");
            var ui=new GameCenter(plugin,g);ui.Show(new Grid(),10);ui.Invoke(3);
            Verify(ui.panel120==Panel120.Smart&&ui.actions.Count==4,"overview");
            ui.Frame145("smart145",folder);ui.Invoke(0);
            Verify(ui.libraryFilter90==7&&ui.actions.Count==1,"selection");
            ui.Invoke(0);ui.Frame145("smart-card145",folder);
            ui.Mark145(local,Progress145.Pending);
            Verify(data.Valid()&&data.Current.pending145.Contains(local.id)&&data.Project(shelf.games)[0].plays==1,"personal override");
            Verify(local.state145==Progress145.Finished&&Filter90(data.Project(shelf.games),10).Count==0,"account unchanged");
            ui.GoBack();ui.GoBack();Verify(ui.panel120==Panel120.Smart&&ui.cursor==0,"back to exact group");
            ui.Invoke(3);ui.Frame145("smart-empty145",folder);
            Verify(ui.actions.Count==1&&ui.libraryCards90.Count==0,"empty");
            ui.NextList90();Verify(ui.libraryFilter90==0,"desktop wraps");
            ui.GoBack();ui.GoBack();Verify(ui.tab==10&&ui.cursor==3,"back to entry");
            ui.Close();
            var settings=new JsonSerializerSettings{ObjectCreationHandling=ObjectCreationHandling.Replace};
            var saved=JsonConvert.DeserializeObject<Roster120>(JsonConvert.SerializeObject(data),settings);
            Verify(saved.Valid()&&saved.Current.pending145.Contains(local.id),"round trip");
            saved.Switch(1);
            Verify(Filter90(saved.Project(shelf.games),10).Count==0,"guest data isolated");
            saved.Current.finished145.Add(local.id);
            Verify(Filter90(saved.Project(shelf.games),10).Count==1,"guest mark");
            saved.Current.pending145.Add(local.id);
            Verify(!saved.Valid(),"contradictory marks");
            Verify(JsonConvert.DeserializeObject<Roster120>("{\"players\":[{\"avatar\":1}]}",settings).Valid(),"previous roster");
            Console.WriteLine("PASS Smart145 · "+checks+" collection, metadata, controller flow, profile and WPF checks");
        }
    }
}
