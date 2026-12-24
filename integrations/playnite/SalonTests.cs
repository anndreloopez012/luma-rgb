// Isolated, synthetic rows. Do not query the real library, launch a game or write preferences.
using System;
using System.Linq;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Runtime.Serialization;
using System.Threading;
using Newtonsoft.Json;
using Playnite.SDK;
using Playnite.SDK.Models;

namespace Playnite.Input {
    internal sealed class GameControllerInputEventArgs : KeyEventArgs {
        public string Button {get;private set;}
        internal GameControllerInputEventArgs(UIElement target,string button)
            :base(Keyboard.PrimaryDevice,PresentationSource.FromVisual(target),Environment.TickCount,Key.None){
            Button=button;RoutedEvent=Keyboard.KeyDownEvent;
        }
    }
}

public sealed partial class LumaCollections {
    internal sealed partial class GameCenter {
        static int count160;
        static void Check160(bool pass,string label){if(!pass)throw new Exception("Inicio · "+label);count160++;}
        static int Mapped(string data){return Home160.Seats(Encoding.UTF8.GetBytes(data));}
        static void Unit160(){
            var prior=Guid.NewGuid();
            var games=new HashSet<Guid>{prior};
            int request=17;
            MarkSession158(games,prior,true,ref request);
            Check160(request==17&&!SafeInGame154("Classic")&&SafeInGame154("Home"),"Classic does not resume a launched game");
            Check160(WaitClassic158("Classic",true,false,0)&&WaitClassic158("Classic",false,true,0)&&
                WaitClassic158("Classic",false,false,games.Count)&&!WaitClassic158("Home",true,true,1),
                "wait independently for store, ticket and stop notification");
            MarkSession158(games,prior,false,ref request);
            Check160(request==17&&!WaitClassic158("Classic",false,false,games.Count),"ending the game releases the same request");
            MarkSession158(games,Guid.NewGuid(),true,ref request);
            Check160(request!=17,"a new launch cancels the pending return");
            string prefix=@"Local\Luma.Test."+Guid.NewGuid().ToString("N")+".";
            using(var arrived=new AutoResetEvent(false)){
                string inbox="";
                using(var receiver=new Receiver154(prefix,delegate(string route){inbox=route;arrived.Set();})){
                    Check160(!IsSet154(prefix+"Playing"),"no running game");
                    receiver.Playing(true);
                    Check160(IsSet154(prefix+"Playing")&&IsSet154(prefix+"Playing"),"playing while game active");
                    receiver.Playing(false);
                    Check160(!IsSet154(prefix+"Playing"),"game signal reset");
                    foreach(string route in Routes154)
                        Check160(Signal154(prefix+route)&&arrived.WaitOne(1500)&&inbox==route,"IPC "+route);
                    Check160(!Signal154(prefix+"Other"),"unknown route unavailable");
                }
                Check160(!Signal154(prefix+"Home"),"IPC close");
            }
            using(var visible=new EventWaitHandle(false,EventResetMode.ManualReset,prefix+"Visible")){
                Check160(!IsSet154(prefix+"Visible"),"input active");
                visible.Set();
                Check160(IsSet154(prefix+"Visible")&&IsSet154(prefix+"Visible"),"pause until dismissed");
                visible.Reset();
                Check160(!IsSet154(prefix+"Visible"),"input restored");
            }
            var defaults=JsonConvert.DeserializeObject<Roster120>("{'players':[{'avatar':2},{'avatar':4,'start160':false}],'active':1}",
                new JsonSerializerSettings{ObjectCreationHandling=ObjectCreationHandling.Replace});
            Check160(defaults.Valid()&&!defaults.Current.start160&&defaults.players[0].start160,"preserve opt-out and upgrade old profile");
            Check160(defaults.Switch(2)&&defaults.Current.start160&&!defaults.Current.summary160,"new player home on, summary opt-in");
            Check160(HomeRoute160(ApplicationMode.Fullscreen,new string[0])&&
                HomeRoute160(ApplicationMode.Fullscreen,new[]{"--startfullscreen","--hidesplashscreen"}),"normal and LumaInicio launch");
            Check160(!HomeRoute160(ApplicationMode.Desktop,new string[0]),"desktop unchanged");
            Check160(BackgroundHome162(true,false),"Xbox may hold focus while home prepares");
            Check160(!BackgroundHome162(false,false)&&!BackgroundHome162(true,true),"disabled host and dialogs block startup");
            foreach(string pad in new[]{"","None","LeftStickX","LeftStickY","RightStickX","RightStickY","Guide"})
                Check160(!NavigationKey163(System.Windows.Input.Key.None,pad),"neutral input "+pad);
            Check160(!NavigationKey163(System.Windows.Input.Key.LeftShift,"")&&
                NavigationKey163(System.Windows.Input.Key.None,"DPadRight")&&NavigationKey163(System.Windows.Input.Key.Right,""),"navigation intent");
            Check160(!CanCancelHome163(true,true,false,183)&&!CanCancelHome163(true,true,true,2000)&&
                !CanCancelHome163(true,false,false,2000)&&CanCancelHome163(true,true,false,2000),"guard initialization and skip intro");
            foreach(string route in new[]{"--safestartup","--startminimized","--startgame","--exec=playnite://playnite/start/1","PLAYNITE://playnite/showgame/1"})
                Check160(!HomeRoute160(ApplicationMode.Fullscreen,new[]{route}),"explicit action "+route);
            Check160(ShortcutTab("LeftStickUp",true)==15&&ShortcutTab("LeftStickUp",false)<0&&ShortcutTab("F2",true)==15&&
                ShortcutTab("DPadUp",true)<0&&ShortcutTab("RightStickUp",true)==0,"native rail shortcut preserves favorites and awards");
            Check160(Mapped("{'pads':[{'player132':1,'sdl':true,'outputStatus':'ready','outputNeutral':false},{'player132':1,'sdl':true},"+
                "{'player132':2,'sdl':true,'outputNeutral':true},{'player132':3,'sdl':false}]}")==2,"distinct seats, including muted");
            Check160(Mapped("{'pads':[{'player132':17,'sdl':true},{'player132':0,'sdl':true}]}")==0,"invalid seats");
            Check160(Tap160(0,false)==null&&Tap160(-1,true)==null&&Tap160(Double.NaN,true)==null,"mute");
            foreach(bool select in new[]{true,false}){
                var cue=Tap160(.4,select);
                int n=cue.Length,peak=0;
                for(int pos=44;pos<n;pos+=2)peak=Math.Max(peak,Math.Abs((int)BitConverter.ToInt16(cue,pos)));
                Check160(BitConverter.ToInt32(cue,4)==n-8&&BitConverter.ToInt32(cue,40)==n-44&&
                    BitConverter.ToInt16(cue,44)==0&&BitConverter.ToInt16(cue,n-2)==0&&peak>500&&peak<2300,"tap PCM");
            }
            Check160(Mapped("{}")==-1&&Mapped("{'pads':[]}")==0&&Mapped("invalid")==-1,"missing bridge");
            Check160(Home160.Seats(new byte[33000])<0,"size");
            Check160(HasEndpoint160("{'address':'192.168.1.5'}")&&!HasEndpoint160("{}")&&!HasEndpoint160("{'address': 20}")&&
                !HasEndpoint160(null)&&!HasEndpoint160("{'address':'  '}")&&!HasEndpoint160(new string('x',4097)),"streaming prompt");
            Check160(Metadata145.Capacity160("4 jugadores locales")==4&&Metadata145.Capacity160("Cooperativo local")==1&&
                Metadata145.Capacity160("Local 8")==8&&Metadata145.Capacity160("2 local players")==2,"known local");
            Check160(Metadata145.Capacity160("16 online multiplayer")==0&&Metadata145.Capacity160("Online co-op")==0&&
                Metadata145.Capacity160("2 jugadores")==0,"avoid online");
            var p=new Player120{shelf160="76540000",hidden160=255};
            Home160.Repair(p);
            Check160(p.shelf160==Home160.Default&&p.hidden160==0,"stale preferences");
            Check160(!Home160.Reorder(p,0,-1)&&!Home160.Reorder(p,7,1)&&Home160.Reorder(p,2,-1)&&p.shelf160=="02134567","move section");
            Check160(Home160.Toggle(p,5)&&p.hidden160==32,"hide section");
            var copy=JsonConvert.DeserializeObject<Player120>(JsonConvert.SerializeObject(p));
            Check160(copy.shelf160=="02134567"&&copy.hidden160==32,"round trip");
            for(int k=1;k<8;k++)if(k!=5)Home160.Toggle(p,k);
            Check160(!Home160.Toggle(p,0),"last section");
            var data=Demo160().games;
            var rows=Home160.Groups(data,copy,4,false,true);
            Check160(rows.Count==7&&rows[1].key==2&&rows.All(r=>r.key!=5),"visibility");
            var together=rows[1].games;
            Check160(together.Count>2&&together.First().couch160>=4&&together.Last().couch160==1&&together.All(g=>g.couch160!=2&&!g.remote110),"seat count and unknown limits");
            var guest=Home160.Groups(data,copy,2,true,true);
            Check160(guest.Count==2&&guest.All(r=>r.key==2||r.key==3)&&guest.SelectMany(r=>r.games).All(g=>g.installed&&!g.favorite&&!g.remote110&&
                g.seconds==0&&g.plays==0&&g.total==-1&&String.IsNullOrEmpty(g.last)),"guest projection");
            Check160(data[0].favorite&&data[0].seconds>0&&data[0].total>0,"source unmodified");
            Check160(Home160.Groups(data,new Player120(),-1,false,false).All(g=>g.key!=7&&g.games.All(t=>!t.remote110)),"no streaming module");
            Check160(Home160.Groups(new List<Game70>(),copy,2,false,true).Count==0,"empty");
            var test=new Result160{initial=2};
            Check160(test.NewAwards(null)==-1&&test.NewAwards(new Game70{total=8,unlocked=1})==-1&&test.NewAwards(new Game70{total=8,unlocked=4})==2,"award increase");
        }
        void Navigation161(string dir){
            // Playnite's event class runs locally on an invisible WPF surface.
            // No process launch, raw system input or controller is required.
            System.Reflection.ConstructorInfo ctor=null;
            if(Environment.GetEnvironmentVariable("LUMA_NATIVE_GALLERY")=="1"){
                var folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Playnite");
                var engine=System.Reflection.Assembly.LoadFrom(Path.Combine(folder,"Playnite.dll"));
                ctor=engine.GetType("Playnite.Input.GameControllerInputEventArgs",true).GetConstructors().Single(c=>c.GetParameters().Length==3);
            }
            Action<string> pad=button=>{
                KeyEventArgs e;
                if(ctor==null)e=new Playnite.Input.GameControllerInputEventArgs(layer,button);
                else{
                    var ps=ctor.GetParameters();
                    e=(KeyEventArgs)ctor.Invoke(new object[]{System.Windows.Input.Key.None,
                        Enum.Parse(ps[1].ParameterType,"Pressed"),Enum.Parse(ps[2].ParameterType,button)});
                }
                layer.RaiseEvent(e);Check160(e.Handled,"controller "+button);
            };
            var surface=new Window{WindowStyle=WindowStyle.None,ShowActivated=false,ShowInTaskbar=false,Left=-10000,Top=-10000,Width=1280,Height=720};
            try{
                var root=new Grid{Name="PART_MainHost"};
                var view=new Grid{Name="PART_ViewHost"};
                var list=new ListBox{Name="PART_ListGameItems"};
                view.Children.Add(list);root.Children.Add(view);
                surface.Content=root;surface.Show();
                Check160(!HomeSurface160(root),"other theme ignored");
                view.Children.Add(new Button{Name="LumaFriends"});
                Check160(HomeSurface160(root)&&!list.IsKeyboardFocusWithin&&list.Items.Count==0,"loaded empty library without tile focus");
                var overlay=new Grid{Name="PART_ElemGameDetails"};
                root.Children.Add(overlay);Check160(!HomeSurface160(root),"do not cover details");
                Check160(!Surface154(root,null,true),"active game cannot replace details");
                overlay.Visibility=Visibility.Collapsed;
                var status=new Grid{Name="PART_ElemGameStatus"};
                root.Children.Add(status);
                Check160(Surface154(root,null,true)&&!Surface154(root,null,false),"explicit game status only");
                Check160(!FocusRail158(root),"never focus through GameStatus");
                status.Visibility=Visibility.Collapsed;
                Check160(Surface154(root,null,false)&&FocusTarget158(list)==list,"empty library ready after status transition");
                list.Items.Add("A");list.Items.Add("B");list.SelectedIndex=1;list.UpdateLayout();
                Check160(FocusTarget158(list)==list.ItemContainerGenerator.ContainerFromIndex(1)&&
                    list.SelectedIndex==1,"return targets actual selection, never first tile");
                list.Items.Clear();status.Visibility=Visibility.Visible;
                overlay.Visibility=Visibility.Visible;
                Check160(!Surface154(root,null,true),"active game cannot cover modal");
                overlay.Visibility=Visibility.Collapsed;root.Children.Remove(status);list.IsEnabled=false;
                Check160(!HomeSurface160(root),"library still loading");
                list.IsEnabled=true;
                Check160(HomeSurface160(root),"library ready");
                var gallery=new Grid{Name="LumaGallery131"};view.Children.Add(gallery);
                Check160(!Surface154(root,null,false),"do not cover classic grid");
                gallery.Visibility=Visibility.Collapsed;
                var intro=new BootScene(owner);intro.Build();root.Children.Add(intro.layer);
                Check160(HomeSurface160(root,intro.layer)&&!HomeSurface160(root),"only the intro is transparent to startup");
                root.Children.Remove(intro.layer);
                surface.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(delegate{}));
                var background=new GameCenter(owner,null);
                bool activeBefore=surface.IsActive;
                background.Show(root,15);
                surface.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(delegate{}));
                Check160(background.closed&&surface.IsActive==activeBefore&&HomeSurface160(root),"retired home route leaves classic library visible");
                background.Close();
                Check160(surface.IsActive==activeBefore&&HomeSurface160(root),"background close leaves library and focus alone");
                surface.Content=host;
                surface.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(delegate{}));
                if(ctor!=null){
                    layer.Focus();
                    surface.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(delegate{}));
                }
                owner.intro160=new BootScene(owner);
                pad("LeftStickX");Check160(owner.intro160!=null,"neutral axis keeps intro");
                pad(cancelKey);Check160(owner.intro160==null&&!closed,"skip intro keeps home");
                pad(cancelKey);Check160(!closed,"paired skip does not leave home");
                owner.skipped163=false;
            pad("DPadUp");Check160(nav161==2,"bar focused");
            Shot160(dir,"accesos");
            pad(acceptKey);
            Check160(scene160==SalonPage160.Catalog&&catalog161.Count==21&&catalog161.Any(g=>!g.installed),"whole visible catalog");
            pad("RightShoulder");Check160(index161==16,"page 2");
            pad("LeftShoulder");Check160(index161==0,"page 1");
            Shot160(dir,"biblioteca");
            pad("Y");pad("DPadDown");pad(acceptKey);
            Check160(query161=="A"&&catalog161.Count>0&&catalog161.Count<21,"type with controller");
            pad("X");Check160(query161=="","delete");
            Append161("orion");Check160(Selected161.name=="Orión"&&catalog161.Count==1,"accent insensitive");
            Shot160(dir,"buscar",1280,800);
            pad("Y");pad("RightStick");
            Check160(salon160==null&&tab==14&&selected90!=null,"open search result");
            pad(cancelKey);Check160(scene160==SalonPage160.Catalog&&Selected161.name=="Orión"&&query161=="orion","return to search result");
            pad(cancelKey);Check160(scene160==SalonPage160.Browse&&Active160.name=="Horizonte orbital","return to home");
            pad("LeftStick");Check160(scene160==SalonPage160.Search,"quick search");
            pad(cancelKey);pad(cancelKey);
            Check160(Destination154("Console"),"console from companion");
            Check160(salon160==null&&tab==10,"console");
            pad(cancelKey);Check160(salon160!=null&&!resume161,"console returns once");
            pad("Start");Check160(tab==14&&selected90!=null,"start opens details");
            pad(cancelKey);Check160(salon160!=null&&!resume161&&Active160.name=="Horizonte orbital","details return once");
            pad("X");pad("RightShoulder");pad(acceptKey);
            Check160(!Profile160.start160,"opt out");
            pad(acceptKey);pad(cancelKey);Check160(Profile160.start160,"opt back in");
            pad("DPadUp");pad("DPadRight");pad("DPadRight");pad(acceptKey);
            Check160(tab==10&&panel120==Panel120.Profiles,"profile selector");
            pad(cancelKey);pad(cancelKey);Check160(salon160!=null&&!resume161,"profile returns once");
            pad("Back");Check160(fallback154==0&&!closed,"standalone menu");
            Shot160(dir,"menu");
            pad("DPadUp");pad(acceptKey);
            Check160(message160.Contains("menú")&&!closed,"unavailable menu is recoverable");
            pad("DPadUp");pad("DPadLeft");pad("DPadLeft");Check160(nav161==0,"left edge");
            pad("DPadLeft");Check160(nav161==5,"right edge");
            Shot160(dir,"rapido");
            pad(acceptKey);Check160(scene160==SalonPage160.Layout&&!Destination154("Native"),"standalone quick fallback");
            pad(cancelKey);Check160(scene160==SalonPage160.Browse&&!closed,"quick returns");
            Check160(Destination154("Search")&&scene160==SalonPage160.Search,"direct search");
            Check160(Destination154("Library")&&scene160==SalonPage160.Catalog,"direct library");
            Check160(Destination154("Home")&&scene160==SalonPage160.Browse&&!Destination154("unknown"),"direct home");
            Check160(Destination154("Profile")&&tab==10&&panel120==Panel120.Profiles,"direct profile");
            pad(cancelKey);pad(cancelKey);
            SetPlaying154(Guid.NewGuid());
            Check160(Destination154("Library")&&scene160==SalonPage160.Catalog,"library during play");
            pad(acceptKey);Check160(salon160==null&&tab==14&&actions.Count==1,"details without installation or launch");
            pad(cancelKey);pad(cancelKey);Check160(scene160==SalonPage160.Browse,"back from in-game library");
            Shot160(dir,"partida");
            foreach(var name in new[]{"Profile","Console","Native","Classic","Music"})
                Check160(!Destination154(name),"locked in game "+name);
            pad("Y");Check160(scene160==SalonPage160.Browse,"no guest during game");
            Check160(SafeInGame154("Friends")&&SafeInGame154("Search"),"live social and search");
            Check160(SafeInGame154("Store")&&Destination154("Store")&&tab==2&&actions.Count==4,"browse the store while playing");
            Change(-1);Check160(tab==9&&actions.Count>0,"LB to game sites while playing");
            Load(6);Check160(tab==9&&!CurrentInstall(),"cannot start an installation from the store");
            Change(1);Check160(tab==2,"RB restores the store");
            pad(cancelKey);Check160(scene160==SalonPage160.Browse&&!closed,"return after browsing while playing");
            SetPlaying154(Guid.Empty);
            owner.shelf70=null;RefreshSalon160();
            pad("DPadUp");pad(acceptKey);
            Check160(InCatalog161&&catalog161.Count==0,"catalog during startup");
            owner.shelf70=Demo160();RefreshSalon160();
            Check160(InCatalog161&&catalog161.Count==21&&rows160.Count==8,"import fills home and catalog");
            pad(cancelKey);
            }finally{surface.Content=null;surface.Close();}
        }
        static Shelf70 Demo160(){
            var shelf=new Shelf70();
            var titles=new[]{"Horizonte orbital","Estación Boreal","El faro azul","Circuito del alba","Deriva lunar","Casi medianoche","Marea alta","La isla de las estrellas","Plano infinito","Ecos de otra vida","Un último salto","El mar ausente","Viento solar","Destino polar","A contraluz","Orión","Atlántida","La senda de los cometas","Faro del norte","Entre dos mundos","La mirada de Ceres"};
            for(int i=0;i<titles.Length;i++)shelf.games.Add(new Game70{
                id=Guid.NewGuid().ToString("D"),name=titles[i],installed=i!=19,couch160=i%3==0?4:i%3==1?2:1,source=new[]{"Steam","Epic","Xbox","GOG"}[i%4],
                favorite=i%2==0,last=i<12?"2026-10-"+(28-i):"",seconds=i<12?1904+i*100:0,plays=i<12?2:0,total=21,unlocked=i+4,
                platform=i==14?"Nintendo Switch":"PC",emulation=i==14?"Eden":"",emulatorReady=true,remote110=i==20,
                installedAt160=i==19?"":"2026-10-04"});
            return shelf;
        }
        void Shot160(string dir,string name,int width=1280,int height=720){
            var live=Window.GetWindow(host);
            var holder=live==null?new Window{WindowStyle=WindowStyle.None,ShowActivated=false,ShowInTaskbar=false,
                Left=-10000,Top=-10000,ResizeMode=ResizeMode.NoResize,Width=width,Height=height,Content=host}:null;
            if(holder!=null)holder.Show();
            try{
            var frame=new DispatcherFrame();
            var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(250)};
            timer.Tick+=delegate{timer.Stop();frame.Continue=false;};
            timer.Start();Dispatcher.PushFrame(frame);
            host.Measure(new Size(width,height));host.Arrange(new Rect(0,0,width,height));host.UpdateLayout();
            Check160(salon160!=null&&screen160.ActualHeight<=height+1&&screen160.ActualWidth<=width+1,"fit "+name+" "+(screen160==null?"absent":screen160.ActualWidth+"x"+screen160.ActualHeight));
            foreach(FrameworkElement element in salon160.Children){
                Check160(element.Margin.Left+element.ActualWidth<=1921&&element.Margin.Top+element.ActualHeight<=1081,name+" bounds");
            }
            if(dir==null)return;
            var render=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
            render.Render(host);
            var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(render));
            using(var file=File.Create(Path.Combine(dir,"salon-"+name+".png")))png.Save(file);
            }finally{if(holder!=null){holder.Content=null;holder.Close();}}
        }
        [STAThread]public static void Main(string[] args){
            var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
            Unit160();
            var plugin=(LumaCollections)FormatterServices.GetUninitializedObject(typeof(LumaCollections));
            plugin.market="GT";plugin.shelf70=Demo160();plugin.modules110=new Module110.Options("handheld","stream,playnite");
            plugin.roster120=new Roster120();var ui=new GameCenter(plugin,null);
            plugin.skies120=new ImageSource[]{ReadCosmos(),null,null};
            plugin.ApplySky120();
            ui.posters160["sample"]=(BitmapSource)plugin.skies120[0];
            plugin.shelf70.games[0].cover="sample";
            var trial=new Game{Name="Prueba",IsInstalled=true,Id=Guid.NewGuid()};
            var testRow=new Game70{id=trial.Id.ToString("D"),name=trial.Name,installed=true,provider=trial.PluginId};
            Check160(ui.Problem160(testRow,trial)=="","preflight identity");
            trial.IsLaunching=true;
            Check160(ui.Problem160(testRow,trial)!="","preflight launch busy");
            trial.IsLaunching=false;trial.Hidden=true;
            Check160(ui.Problem160(testRow,trial)!="","preflight hidden");
            trial.Hidden=false;testRow.managed110=true;
            Check160(ui.Problem160(testRow,trial)!="","preflight emulator unavailable");
            plugin.checking160=true;Check160(plugin.SyncText160().StartsWith("Consultando"),"sync active");
            plugin.checking160=false;plugin.failed160=true;Check160(plugin.SyncText160().Contains("anterior"),"remote retention");
            plugin.failed160=false;plugin.catalogAt160=DateTime.UtcNow;Check160(plugin.SyncText160().Contains("consultado"),"sync date");
            plugin.catalogAt160=DateTime.MinValue;
            string dir=args.Length>0?args[0]:null;
            var root=new Grid();ui.pads160=4;ui.Show(root,17);ui.classic155=false;ui.StartSalon160(true,false);
            ui.Shot160(dir,"inicio");
            Check160(ui.rows160.Count==8&&ui.Active160.name=="Horizonte orbital","default rows");
            ui.Navigation161(dir);
            ui.Navigate("Right",true);Check160(ui.index160==1,"gamepad right");
            ui.Change(1);Check160(ui.index160==9,"shoulder paging");
            ui.Navigate("Down",true);ui.Navigate("Down",true);
            Check160(ui.rows160[ui.row160].key==2,"together selected");
            ui.Shot160(dir,"juntos",1280,800);
            ui.Navigate("Up",true);ui.Navigate("Up",true);Check160(ui.index160==9,"scroll restore");
            ui.Navigate("X",true);ui.Navigate("Down",true);ui.Navigate("Enter",true);ui.Navigate("Left",true);
            ui.Shot160(dir,"ajustes");
            Check160(ui.Profile160.shelf160[0]=='1'&&ui.Profile160.hidden160==2,"settings");
            ui.Change(1);ui.Navigate("Down",true);ui.Navigate("Enter",true);
            Check160(ui.Profile160.summary160,"summary enabled");
            ui.Navigate("Down",true);ui.Navigate("Enter",true);ui.Navigate("Down",true);ui.Navigate("Enter",true);
            ui.Navigate("Down",true);ui.Navigate("Enter",true);
            plugin.ApplySky120();
            Check160(plugin.LowPower160&&String.Equals(app.Resources["LumaScene120"],"still"),"pause backdrop");
            ui.Navigate("Enter",true);plugin.ApplySky120();
            Check160(!plugin.LowPower160&&String.Equals(app.Resources["LumaScene120"],"0"),"restore backdrop");
            ui.Navigate("Down",true);ui.Navigate("Enter",true);ui.Navigate("Down",true);ui.Navigate("Enter",true);
            Check160(ui.Profile160.taps160&&ui.Profile160.quietIntro160,"sound opt-ins");
            ui.Navigate("Back",true);ui.Shot160(dir,"oled",1024,768);
            Check160(ui.Big160&&ui.Deep160&&ui.rows160.Count==7,"living room size");
            ui.ExtraAction();ui.Shot160(dir,"aviso");
            ui.GoBack();Check160(!ui.inGuest160,"cancel guest");
            ui.ExtraAction();ui.Navigate("Enter",true);ui.Shot160(dir,"invitados");
            Check160(ui.GuestScreen160&&!ui.Destination154("Library")&&!ui.Destination154("Classic"),"guest safeguards");
            ui.Navigate("X",true);Check160(ui.inGuest160&&ui.scene160==SalonPage160.Browse,"guest ignores editor");
            ui.Navigate("Search",true);ui.Navigate("Bar",true);ui.Navigate("Details",true);
            Check160(ui.inGuest160&&ui.scene160==SalonPage160.Browse&&ui.nav161<0,"guest cannot expose profile or all library");
            ui.GoBack();ui.Navigate("Enter",true);Check160(!ui.inGuest160&&ui.rows160.Count==7,"leave guest");
            for(int attempt=0;attempt<2;attempt++){
                ui.returnRow160=2;ui.returnGame160=ui.rows160.First(r=>r.key==2).games[2].id;
                string saved=ui.returnGame160;
                ui.OpenShelf90(plugin.shelf70.games.First(g=>g.id==saved));
                Check160(ui.salon160==null&&ui.tab==14&&ui.selected90==saved,"open details from home");
                ui.GoBack();
                Check160(ui.Active160.id==saved&&ui.rows160[ui.row160].key==2&&ui.returnRow160<0,"return from details");
            }
            ui.pads160=4;plugin.shelf70=Demo160();ui.RefreshSalon160();
            Check160(ui.Active160!=null&&ui.rows160[ui.row160].key==2,"library hotplug");
            ui.EndSalon160();
            plugin.result160=new Result160{id=Guid.Parse(plugin.shelf70.games[0].id),seconds=4801,player=0,initial=2};
            ui.StartSalon160(true,true);ui.Shot160(dir,"resumen");
            Check160(ui.scene160==SalonPage160.Report,"recap");ui.Navigate("Enter",true);
            Check160(ui.closed&&root.Children.Count==0,"recap returns to the classic rail");
            ui=new GameCenter(plugin,null);ui.Show(root,17);ui.classic155=false;ui.StartSalon160(true,false);
            plugin.shelf70=new Shelf70();ui.RefreshSalon160();ui.Shot160(dir,"vacio");
            Check160(ui.Active160==null,"empty library");
            ui.GoBack();Check160(!ui.closed&&ui.fallback154==0,"B never drops to the native rail");
            ui.Navigate("Back",true);Check160(!ui.closed&&ui.fallback154<0,"dismiss fallback");
            Check160(ui.Destination154("Classic")&&ui.closed&&root.Children.Count==0,"explicit classic without overlay leak");
            plugin.shelf70=Demo160();
            var bridge=new GameCenter(plugin,null);bridge.Show(root,17);
            Check160(bridge.salon160==null&&bridge.classic155,"no replacement start page");
            Check160(bridge.Destination154("Search")&&bridge.scene160==SalonPage160.Search&&bridge.rows160.Count==0,"search without duplicate home");
            bridge.GoBack();
            Check160(bridge.scene160==SalonPage160.Catalog&&bridge.catalog161.Count==21,"back to results");
            bridge.Shot160(dir,"catalogo-clasico");bridge.GoBack();
            Check160(bridge.closed&&root.Children.Count==0,"catalog back to rail");
            bridge=new GameCenter(plugin,null);bridge.Show(root,17);
            Check160(bridge.Destination154("Library")&&bridge.scene160==SalonPage160.Catalog,"all games from left menu");
            Check160(bridge.Destination154("Home")&&bridge.closed&&root.Children.Count==0,"home returns directly to rail");
            bridge=new GameCenter(plugin,null);bridge.Show(root,17);
            Check160(bridge.Destination154("Profile")&&bridge.tab==10&&bridge.panel120==Panel120.Profiles,"profile routes without duplicate home");
            bridge.GoBack();bridge.GoBack();
            Check160(bridge.closed&&root.Children.Count==0,"profile back to rail");
            bridge=new GameCenter(plugin,null);bridge.Show(root,17);
            Check160(bridge.Destination154("Orbit")&&bridge.orbitPage120&&bridge.directOrbit155&&bridge.actions.Count==18,"direct scenery selector and 10 original scenes");
            bridge.Select(4);Check160(bridge.cursor==4&&bridge.orbitPage120,"D-pad selection previews without saving");
            bridge.GoBack();Check160(bridge.closed&&root.Children.Count==0,"direct scene selector back to rail");
            bridge=new GameCenter(plugin,null);bridge.Show(root,17);bridge.SetPlaying154(Guid.NewGuid());
            Check160(bridge.Destination154("Store")&&bridge.tab==2&&bridge.actions.Count==4,"classic in-game shop");
            Check160(SectionTabs(2,true).All(SafeSection156)&&!SafeSection156(6)&&!SafeSection156(11),"in-game shop has no installation sections");
            bridge.Change(-1);Check160(bridge.tab==9,"game sites in classic");
            bridge.GoBack();Check160(bridge.closed&&root.Children.Count==0,"leave the shop if the game has stopped");
            bridge=new GameCenter(plugin,null);bridge.Show(root,17);
            Check160(bridge.Destination154("Native")&&bridge.closed&&root.Children.Count==0,"missing native menu leaves rail available");
            Console.WriteLine("PASS Inicio Luma · "+count160+" checks, 14 renders. Startup, "+(Environment.GetEnvironmentVariable("LUMA_NATIVE_GALLERY")=="1"?
                "Playnite":"synthetic")+" controller events, search, sections, guests and recovery.");
        }
    }
}
