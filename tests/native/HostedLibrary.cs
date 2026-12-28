// Black-box probe for the disposable GitHub-hosted machine only.
// UI Automation rooted at the HWND of the binary spawned by lab.ps1.
using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Windows.Automation;
using System.Runtime.InteropServices;
using System.Text;

static class HostedLibrary {
    delegate bool Filter(IntPtr h,IntPtr unused);
    [DllImport("user32")] static extern bool EnumWindows(Filter visit,IntPtr unused);
    [DllImport("user32")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
    [DllImport("user32")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h,StringBuilder title,int limit);
    static AutomationElement Window(Process app){
        IntPtr found=IntPtr.Zero;
        EnumWindows(delegate(IntPtr h,IntPtr unused){
            int pid;GetWindowThreadProcessId(h,out pid);
            if(pid==app.Id&&IsWindowVisible(h)){
                var title=new StringBuilder(100);
                GetWindowText(h,title,title.Capacity);
                if(title.ToString()=="Luma · Biblioteca")found=h;
            }
            return true;
        },IntPtr.Zero);
        return found==IntPtr.Zero?null:AutomationElement.FromHandle(found);
    }
    static AutomationElement Button(AutomationElement owner,AutomationProperty key,string value){
        return owner.FindFirst(TreeScope.Descendants,new AndCondition(
            new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button),
            new PropertyCondition(key,value)));
    }
    static AutomationElement Wait(Process app,string description,Func<AutomationElement> query){
        var timer=Stopwatch.StartNew();
        while(timer.Elapsed.TotalSeconds<45){
            if(app.HasExited)throw new Exception("Desktop exited: "+app.ExitCode);
            try{var target=query();if(target!=null){Console.WriteLine("PASS "+description);return target;}}
            catch(ElementNotAvailableException){}
            Thread.Sleep(350);
        }
        throw new TimeoutException(description);
    }
    static void Click(AutomationElement target){
        if(!target.Current.IsEnabled||target.Current.IsOffscreen||target.Current.BoundingRectangle.IsEmpty)
            throw new InvalidOperationException("Button unavailable");
        ((InvokePattern)target.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
    }
    // Add the self-closing GUI fixture through the encrypted local index.
    // No games, vendor clients or user account are needed for this fixture.
    static void AddGames(string app){
        var method=System.Reflection.Assembly.LoadFrom(app).GetType("NativeLibrary159",true)
            .GetMethod("AddLocal",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
        var root=Directory.CreateDirectory(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Fixtures")).FullName;
        for(int i=1;i<=12;i++){
            var path=Path.Combine(root,"Orbit"+i.ToString("D2")+".exe");
            File.Copy(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"HostedGame.exe"),path,false);
            string result=(string)method.Invoke(null,new object[]{path});
            if(!String.IsNullOrEmpty(result))throw new InvalidOperationException("Local index: "+result);
        }
        Console.WriteLine("PASS local catalogue seeded with 12 fixture titles");
    }
    [DllImport("user32")] static extern IntPtr GetForegroundWindow();
    // Exercise the same input ABI as the controller bridge in this fresh
    // hosted VM. CreateNew must fail if a real bridge owns the channel.
    // Room152 publishes the last edge even on neutral frames. Without these
    // counters a UI stall covering the down frames can drop a whole tap.
    internal sealed class PadEdges {
        int last,press,accept;
        bool armed;
        internal int Sequence {get;private set;}
        internal string Sample(int current){
            if(current==0)armed=true;
            else if(armed&&(current&1)!=0){armed=false;accept++;}
            int edge=current&~last&2046;
            if(edge!=0&&(edge&(edge-1))==0){press=edge;Sequence++;}
            last=current;
            return @",""menu152"":"+current+@",""press152"":"+press+
                @",""sequence152"":"+Sequence+@",""accept152"":"+accept;
        }
    }
    static readonly PadEdges labPad=new PadEdges(),guestPad=new PadEdges();
    static void Frame(System.IO.MemoryMappedFiles.MemoryMappedViewAccessor bus,int button,int guest=0){
        byte[] data=Encoding.UTF8.GetBytes(@"{""pads"":[{""id"":""00112233445566778899aabb"",""name"":""Lab"",""player132"":1,""session81"":81,""mask161"":0"+labPad.Sample(button)+
            @"},{""id"":""112233445566778899aabbcc"",""name"":""Guest"",""player132"":2,""session81"":82,""mask161"":0"+guestPad.Sample(guest)+"}]}");
        bus.Write(0,0L);bus.Write(8,data.Length);bus.WriteArray(12,data,0,data.Length);
        bus.Write(0,DateTime.UtcNow.Ticks);
    }
    static bool Above(Process app,Process game,string label){
        bool found=false;
        // The controller can navigate a passive panel while the game
        // retains foreground. Require the named sheet above the actual game.
        EnumWindows(delegate(IntPtr h,IntPtr unused){
            if(!IsWindowVisible(h))return true;
            int pid;GetWindowThreadProcessId(h,out pid);
            if(pid==game.Id&&h==game.MainWindowHandle)return false;
            if(pid!=app.Id)return true;
            var text=new StringBuilder(120);GetWindowText(h,text,text.Capacity);
            found=text.ToString()==label||label=="Luma · Cerrar juego"&&text.ToString().StartsWith(label+" · ",StringComparison.Ordinal);
            return !found;
        },IntPtr.Zero);
        return found;
    }
    static void Panel(Process app,Process game,string channel,string label){
        using(var map=System.IO.MemoryMappedFiles.MemoryMappedFile.CreateNew(@"Local\Luma.Pads62",32768))
        using(var bus=map.CreateViewAccessor()){
            Frame(bus,0);Thread.Sleep(140);
            CheckSheet(app,game,channel,label,bus);
        }
    }
    static void CheckSheet(Process app,Process game,string channel,string label,System.IO.MemoryMappedFiles.MemoryMappedViewAccessor bus){
        using(var signal=EventWaitHandle.OpenExisting(@"Local\Luma.Panels154."+channel))
        using(var visible=EventWaitHandle.OpenExisting(@"Local\Luma.Panels154.Visible")){
            if(visible.WaitOne(0)||!signal.Set()||!visible.WaitOne(3200))throw new Exception("Panel did not open: "+channel);
            var watch=Stopwatch.StartNew();
            bool seen=false;
            while(!seen&&watch.ElapsedMilliseconds<2500){
                Frame(bus,0);
                seen=Above(app,game,label);
                Thread.Sleep(80);
            }
            if(!seen)throw new Exception("Panel Z-order: "+channel+", visible="+visible.WaitOne(0));
            for(int i=0;i<10;i++){Frame(bus,0);Thread.Sleep(90);}
            Frame(bus,32);Thread.Sleep(180);Frame(bus,0);Thread.Sleep(300);
            if(!visible.WaitOne(0)||!Above(app,game,label))throw new Exception("Down dismissed "+channel);
            Frame(bus,2);Thread.Sleep(160);Frame(bus,0);
            while(watch.ElapsedMilliseconds<4500){
                int pid;GetWindowThreadProcessId(GetForegroundWindow(),out pid);
                if(!visible.WaitOne(0)&&!game.HasExited&&pid==game.Id){
                    Console.WriteLine("PASS "+channel+" above fixture, synthetic Down + B, returned to same process");
                    return;
                }
                Thread.Sleep(80);
            }
            throw new Exception("Panel return: "+channel);
        }
    }
    // Use only the throwaway signed-in runner desktop and the exact fixture
    // started from this catalogue. No input is sent to Windows or another app.
    static void ExitFromQuick(Process app,Process game){
        using(var map=System.IO.MemoryMappedFiles.MemoryMappedFile.CreateNew(@"Local\Luma.Pads62",32768))
        using(var bus=map.CreateViewAccessor())
        using(var signal=EventWaitHandle.OpenExisting(@"Local\Luma.Panels154.Quick"))
        using(var visible=EventWaitHandle.OpenExisting(@"Local\Luma.Panels154.Visible")){
            Action<int> tap=button=>{
                for(int i=0;i<9;i++){Frame(bus,i<3?button:0);Thread.Sleep(67);}
                if(game.HasExited)return;
                int fg;GetWindowThreadProcessId(GetForegroundWindow(),out fg);
                var state="no panel";
                EnumWindows(delegate(IntPtr h,IntPtr unused){
                    int owner;GetWindowThreadProcessId(h,out owner);
                    if(owner!=app.Id||!IsWindowVisible(h))return true;
                    var title=new StringBuilder(100);GetWindowText(h,title,100);
                    if(!title.ToString().StartsWith("Luma · ")||title.ToString()=="Luma · Biblioteca")return true;
                    state=title.ToString();
                    try{state+=" ["+AutomationElement.FromHandle(h).Current.HelpText+"]";}catch{}
                    return false;
                },IntPtr.Zero);
                Console.WriteLine("J1 input "+button+" sequence="+labPad.Sequence+" panel="+state+" game front="+(fg==game.Id)+" app front="+(fg==app.Id));
            };
            Frame(bus,0);
            if(visible.WaitOne(0)||!signal.Set()||!visible.WaitOne(4000))throw new Exception("Exit sheet missing");
            for(int n=0;n<12;n++){Frame(bus,0);Thread.Sleep(100);}
            if(!Above(app,game,"Luma · Ajustes rápidos"))throw new Exception("Quick panel changed");
            tap(16);tap(1);
            if(!Above(app,game,"Luma · Cerrar juego"))throw new Exception("Exit confirmation unavailable");
            tap(1);
            if(game.HasExited||!Above(app,game,"Luma · Menú de juego"))throw new Exception("Safe cancel failed");
            Console.WriteLine("PASS exit at top of Quick and A defaults to Cancel, game remains open");
            // A on Cancel resets the gesture. Let the panel sample neutral
            // before pressing X, then wait for the actual sheet, never retry X.
            for(int n=0;n<6;n++){Frame(bus,0);Thread.Sleep(65);}
            if(game.HasExited||!visible.WaitOne(0)||!Above(app,game,"Luma · Menú de juego"))
                throw new Exception("Game menu lost before X");
            int prior=labPad.Sequence;
            tap(4);
            var watch=Stopwatch.StartNew();
            int stable=0;
            while(watch.ElapsedMilliseconds<2000&&stable<5){
                Frame(bus,0);
                if(game.HasExited||!visible.WaitOne(0))throw new Exception("Game or panel closed on X");
                if(Above(app,game,"Luma · Cerrar juego · Cancelar"))stable++;
                else if(stable>0)
                    throw new Exception("Unexpected selection after X");
                Thread.Sleep(60);
            }
            if(labPad.Sequence!=prior+1||stable<5||!Above(app,game,"Luma · Cerrar juego · Cancelar"))
                throw new Exception("X confirmation unavailable");
            Console.WriteLine("PASS one J1 X edge, confirmation stable on Cancel");
            tap(32);
            if(!Above(app,game,"Luma · Cerrar juego · Confirmar")&&!Above(app,game,"Luma · Cerrar juego · Finalizar ahora"))throw new Exception("No confirmed selection");
            // J1 chose the action. A separate controller cannot accept it.
            for(int n=0;n<10;n++){Frame(bus,0,n<4?1:0);Thread.Sleep(65);}
            if(game.HasExited||!Above(app,game,"Luma · Cerrar juego · Confirmar")&&
                !Above(app,game,"Luma · Cerrar juego · Finalizar ahora"))throw new Exception("Cross-player confirmation");
            Console.WriteLine("PASS second controller could not close another player's game");
            tap(1);
            if(!game.WaitForExit(7000)||game.ExitCode!=0&&game.ExitCode!=1){
                int pid;GetWindowThreadProcessId(GetForegroundWindow(),out pid);
                throw new Exception("Controller did not close the fixture. Game front="+(pid==game.Id)+
                    ", sheet front="+(pid==app.Id)+", confirming="+Above(app,game,"Luma · Cerrar juego")+
                    ", menu="+Above(app,game,"Luma · Menú de juego")+", shown="+visible.WaitOne(0));
            }
            Console.WriteLine("PASS X, Down, fresh A and confirmed exit from the same player, code="+game.ExitCode);
        }
    }
    static void CheckReturn(Process app,AutomationElement window,bool background=false){
        string folder=AppDomain.CurrentDomain.BaseDirectory;
        string file=Path.Combine(folder,"Fixtures","Orbit01.exe");
        var play=Button(window,AutomationElement.AutomationIdProperty,"PART_ButtonPlay");
        if(play==null||!File.Exists(file))throw new InvalidOperationException("Missing Play button or fixture");
        Click(play);
        int pid=0;
        Wait(app,"real foreground handoff to test game",()=>{
            int current;GetWindowThreadProcessId(GetForegroundWindow(),out current);
            if(current<=4||current==app.Id)return null;
            try{
                using(var candidate=Process.GetProcessById(current)){
                    if(!String.Equals(candidate.MainModule.FileName,file,StringComparison.OrdinalIgnoreCase))return null;
                    pid=current;return window;
                }
            }catch(ArgumentException){return null;}
        });
        using(var game=Process.GetProcessById(pid)){
            // Keep an open process handle while the child is alive. A lookup
            // by PID after exit does not expose an exit code on .NET Framework.
            if(game.Handle==IntPtr.Zero)throw new InvalidOperationException("No child handle");
            Thread.Sleep(1800);
            if(background){
                var orbit=AutomationElement.FromHandle(game.MainWindowHandle);
                var state=(WindowPattern)orbit.GetCurrentPattern(WindowPattern.Pattern);
                for(int round=0;round<2;round++){
                    state.SetWindowVisualState(WindowVisualState.Minimized);
                    Wait(app,"background fixture with library in front",()=>
                        !game.HasExited&&state.Current.WindowVisualState==WindowVisualState.Minimized&&
                        GetForegroundWindow()==new IntPtr(window.Current.NativeWindowHandle)?window:null);
                    Thread.Sleep(600);
                    if(play.Current.Name!="Reanudar"||play.Current.ItemStatus!="En partida")throw new Exception("Active game not identified");
                    if(round!=0)break;
                    Click(play);
                    Wait(app,"resume same window and PID from the selected tile",()=>
                        !game.HasExited&&GetForegroundWindow()==game.MainWindowHandle&&
                        state.Current.WindowVisualState!=WindowVisualState.Minimized?window:null);
                    Thread.Sleep(650);
                    if(Process.GetProcessesByName("Orbit01").Length!=1)throw new Exception("Duplicate launch");
                }
            }else{
                Panel(app,game,"Quick","Luma · Ajustes rápidos");
                Thread.Sleep(550);
                Panel(app,game,"Menu","Luma · Menú de juego");
                Thread.Sleep(550);
            }
            ExitFromQuick(app,game);
        }
        Wait(app,"foreground returned to library",()=>GetForegroundWindow()==new IntPtr(window.Current.NativeWindowHandle)?window:null);
        Wait(app,"button returned to Play",()=>play.Current.Name=="Jugar"?play:null);
        var history=Path.Combine(folder,"Preview","player-1.json");
        Wait(app,"play time saved on exit",()=>{
            if(!File.Exists(history))return null;
            return System.Text.RegularExpressions.Regex.IsMatch(File.ReadAllText(history),
                @"""played160""\s*:\s*\{\s*""local_[0-9a-f]+""\s*:\s*[1-9]")?window:null;
        });
    }
    static int Main(string[] args){
        if(Environment.GetEnvironmentVariable("RUNNER_ENVIRONMENT")!="github-hosted"||
            Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true")return 2;
        try{
            using(var app=Process.GetProcessById(Int32.Parse(args[0]))){
                if(!String.Equals(app.MainModule.FileName,Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Luma.exe"),StringComparison.OrdinalIgnoreCase))return 3;
                var root=Wait(app,"real Luma.exe WPF library",()=>Window(app));
                var bounds=root.Current.BoundingRectangle;
                Console.WriteLine("Visible library dimensions "+bounds.Width+" x "+bounds.Height);
                if(bounds.Width<640||bounds.Height<360)throw new InvalidDataException("Window dimensions");
                Func<AutomationElement> shelf=()=>{
                    var node=Button(root,AutomationElement.AutomationIdProperty,"Downloads");
                    return node!=null&&node.Current.ItemStatus.StartsWith("Juegos disponibles: ",StringComparison.Ordinal)?node:null;
                };
                var downloads=Wait(app,"first inventory completed",shelf);
                Console.WriteLine(downloads.Current.ItemStatus);
                Thread.Sleep(4500);
                Click(downloads);
                Func<AutomationElement> refresh=()=>Button(root,AutomationElement.NameProperty,"Comprobar instalaciones");
                var action=Wait(app,"open downloads",refresh);
                int before=Int32.Parse(downloads.Current.ItemStatus.Split(':')[1].Trim());
                if(before!=0)throw new Exception("Expected a blank machine before creating fixtures");
                AddGames(app.MainModule.FileName);
                Thread.Sleep(450);
                Click(action);
                Wait(app,"returned and refreshed +12",()=>{
                    var current=shelf();
                    var previous=refresh();
                    return current!=null&&current.Current.ItemStatus=="Juegos disponibles: "+(before+12)&&
                        (previous==null||previous.Current.IsOffscreen)?current:null;
                });
                Func<string,AutomationElement> byId=key=>Button(root,AutomationElement.AutomationIdProperty,key);
                var heart=Wait(app,"selected title accessible",()=>byId("LumaFavorite118"));
                Click(heart);
                Wait(app,"favorite switched on",()=>heart.Current.ItemStatus=="Favorito"?heart:null);
                Click(heart);
                Wait(app,"favorite switched off",()=>heart.Current.ItemStatus=="Sin marcar"?heart:null);
                Thread.Sleep(700);
                CheckReturn(app,root);
                Thread.Sleep(1000);
                CheckReturn(app,root,true);
                Click(Wait(app,"ten titles + all games",()=>byId("ShelfAll")));
                var last=Wait(app,"all games, including game 12",()=>byId("GridTile11"));
                Thread.Sleep(600);
                string finalTitle=last.Current.Name;
                if(String.IsNullOrWhiteSpace(finalTitle))throw new InvalidDataException("Empty grid tile");
                Click(last);
                var back=Wait(app,"details from last tile",()=>byId("DetailsBack"));
                Thread.Sleep(600);
                Click(back);
                Wait(app,"back to same grid",()=>byId("DetailsBack")==null?byId("GridTile11"):null);
                Func<string,AutomationElement> selected=status=>{
                    var button=byId("GridFavorite");
                    return button!=null&&button.Current.IsEnabled&&button.Current.ItemStatus==status&&
                        button.Current.Name.EndsWith(" · "+finalTitle,StringComparison.Ordinal)?button:null;
                };
                Click(Wait(app,"grid kept focus on game 12",()=>selected("Sin marcar")));
                Click(Wait(app,"favorite from grid for game 12",()=>selected("Favorito")));
                Wait(app,"unfavorite without leaving grid",()=>selected("Sin marcar"));
                Click(byId("LumaExit131Action"));
                Wait(app,"return to the shelf",()=>byId("GridTile11")==null?byId("ShelfAll"):null);
                Click(byId("Filters"));
                Wait(app,"collection selector",()=>Button(root,AutomationElement.NameProperty,"Instalados   ·   "+(before+12)));
                foreach(ProcessModule module in app.Modules){
                    if(module.ModuleName.StartsWith("Playnite",StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("Unexpected Playnite module");
                }
                Console.WriteLine("PASS integrated native library, no Playnite module");
                return 0;
            }
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
