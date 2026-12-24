using System;
using System.IO;
using System.Windows.Forms;

static class ContainerCheck {
    [STAThread] static int Main(){
        var home=AppDomain.CurrentDomain.BaseDirectory;
        try{
            using(File.OpenRead(Path.Combine(home,"..","canary.txt")))return 11;
        }catch(UnauthorizedAccessException){}
        try{
            using(File.Open(Path.Combine(home,"readonly.txt"),FileMode.Open,FileAccess.Write))return 12;
        }catch(UnauthorizedAccessException){}
        if(File.ReadAllText(Path.Combine(home,"readonly.txt"))!="probe")return 13;
        using(var window=new Form()){if(window.Handle==IntPtr.Zero)return 14;}
        return 0;
    }
}
