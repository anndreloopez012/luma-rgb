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
    // Add inert copies of this probe through the real encrypted local index.
    // No games, vendor clients or user account are needed for this fixture.
    static void AddGames(string app){
        var method=System.Reflection.Assembly.LoadFrom(app).GetType("NativeLibrary159",true)
            .GetMethod("AddLocal",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
        var root=Directory.CreateDirectory(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Fixtures")).FullName;
        for(int i=1;i<=12;i++){
            var path=Path.Combine(root,"Orbit"+i.ToString("D2")+".exe");
            File.Copy(typeof(HostedLibrary).Assembly.Location,path,false);
            string result=(string)method.Invoke(null,new object[]{path});
            if(!String.IsNullOrEmpty(result))throw new InvalidOperationException("Local index: "+result);
        }
        Console.WriteLine("PASS local catalogue seeded with 12 inert fixtures");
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
                Click(Wait(app,"ten titles + all games",()=>byId("ShelfAll")));
                var last=Wait(app,"all games, including game 12",()=>byId("GridTile11"));
                Thread.Sleep(600);
                Click(last);
                var back=Wait(app,"details from last tile",()=>byId("DetailsBack"));
                Thread.Sleep(600);
                Click(back);
                Wait(app,"back to same grid",()=>byId("DetailsBack")==null?byId("GridTile11"):null);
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
