using System;
using System.IO;
using System.Windows.Forms;

static class ContainerCheck {
    [System.Runtime.InteropServices.DllImport("xinput1_4.dll")]
    static extern int XInputGetState(uint slot,[System.Runtime.InteropServices.Out]byte[] data);
    [STAThread] static int Main(string[] args){
        if(args.Length==1&&args[0]=="--channels"){
            var data=new byte[16];
            int count=0;
            for(uint i=0;i<4;i++)if(XInputGetState(i,data)==0)++count;
            return 40+count;
        }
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
