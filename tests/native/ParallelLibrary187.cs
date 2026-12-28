// Wrapper for an opt-in, separate preview. The supplied hashes come from
// a caller-pinned manifest. The shell entry point (including tray) is unused.
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Reflection;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Threading;
internal static class ParallelLibrary187 {
    static bool success;
    static int ticks;
    static void Inspect(object sender,EventArgs args){
        var timer=(DispatcherTimer)sender;
        var app=Application.Current;
        var window=app==null?null:app.MainWindow;
        var canvas=window==null?null:window.Content as Viewbox;
        var root=canvas==null?null:canvas.Child as FrameworkElement;
        var button=root==null?null:root.FindName("Downloads") as Button;
        var state=button==null?"":AutomationProperties.GetItemStatus(button);
        const string prefix="Juegos disponibles: ";
        int n=0;
        if(window!=null&&window.IsVisible&&window.IsLoaded&&window.ActualWidth>0&&window.ActualHeight>0&&
           state.StartsWith(prefix,StringComparison.Ordinal)&&Int32.TryParse(state.Substring(prefix.Length),out n)&&n>0){
            success=!AppDomain.CurrentDomain.GetAssemblies().Any(a=>a.GetName().Name.StartsWith("Playnite",StringComparison.OrdinalIgnoreCase));
            File.WriteAllText("observed187.txt",n.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }else if(++ticks<300)return;
        timer.Stop();
        if(window!=null)window.Close();else if(app!=null)app.Shutdown(10);
    }
    [STAThread] static int Main(string[] args){
        bool probe=args.Length==1&&args[0]=="--lab-parallel"&&Environment.GetEnvironmentVariable("LUMA_LAB_SUITE")=="parallel";
        if(!probe&&args.Length!=0)return 2;
        try{
            var root=AppDomain.CurrentDomain.BaseDirectory;
            Environment.CurrentDirectory=root;
            bool owner;
            using(var guard=new Mutex(true,@"Local\Luma.Native.Parallel187",out owner)){
                if(!owner){
                    if(!probe)MessageBox.Show("La biblioteca de prueba ya está abierta. Puedes volver con Alt + Tab.","Luma");
                    return 3;
                }
                using(var sha=SHA256.Create()){
                    foreach(var line in Expected187.Files){
                        var parts=line.Split('|');
                        var file=Path.Combine(root,parts[0]);
                        if((File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)throw new IOException();
                        using(var f=File.OpenRead(file)){
                            var actual=BitConverter.ToString(sha.ComputeHash(f)).Replace("-","");
                            if(!String.Equals(actual,parts[1],StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
                        }
                    }
                }
                var engine=Assembly.LoadFrom(Path.Combine(root,"Motor187.dll"));
                var main=engine.GetType("ClassicHost",true).GetMethod("Main",BindingFlags.NonPublic|BindingFlags.Static);
                var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(200)};
                if(probe){timer.Tick+=Inspect;timer.Start();}
                int result=(int)main.Invoke(null,new object[]{new[]{"--preview"}});
                timer.Stop();
                return probe&&!success?9:result;
            }
        }catch(Exception error){
            if(!probe)MessageBox.Show("No se pudo abrir la copia de prueba. Comprueba los archivos del motor y la cuenta de Windows.","Luma");
            else Console.Error.WriteLine(error.GetBaseException().GetType().Name);
            return 1;
        }
    }
}
