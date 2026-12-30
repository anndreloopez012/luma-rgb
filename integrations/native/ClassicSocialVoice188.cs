using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using Forms=System.Windows.Forms;

// Only after a local confirmation. The shortcuts are the same two fixed
// commands used by the classic Luma voice panel. No chat text is accessed.
internal static partial class NativeCommunity160 {
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out int process);
    static IntPtr DiscordWindow188(string path,out int pid){
        pid=0;
        var found=IntPtr.Zero;
        using(var own=Process.GetCurrentProcess()){
            foreach(var p in Process.GetProcessesByName("Discord"))using(p)try{
                var handle=p.MainWindowHandle;
                if(handle==IntPtr.Zero||p.SessionId!=own.SessionId||
                   !String.Equals(p.MainModule.FileName,path,StringComparison.OrdinalIgnoreCase))continue;
                if(found!=IntPtr.Zero){pid=-1;continue;}
                if(pid!=-1){found=handle;pid=p.Id;}
            }catch{}
        }
        return pid>0?found:IntPtr.Zero;
    }
    internal static string VoiceShortcut188(int mode,IntPtr selected,IntPtr focused,IntPtr verified,bool blocked){
        if(blocked||selected==IntPtr.Zero||focused!=selected||verified!=selected)return "";
        return mode==1?"^+m":mode==2?"^+d":"";
    }
    internal static async Task<string> Voice188(IntPtr origin,int mode,CancellationToken cancel){
        const string cannot="No se envió el atajo. Vuelve a Luma y suelta las teclas modificadoras.";
        if(mode<1||mode>2||origin==IntPtr.Zero||GetForegroundWindow()!=origin)return cannot;
        var client=await Task.Run(()=>{
            var file=DiscordFile();
            return file!=""&&NativeLibrary159.ValidDiscord160(file)?file:"";
        },cancel);
        cancel.ThrowIfCancellationRequested();
        if(client=="")return "No se pudo comprobar la firma de Discord para Windows.";
        int pid;
        var selected=DiscordWindow188(client,out pid);
        if(selected==IntPtr.Zero)return "Abre una sola ventana de Discord para Windows y vuelve a Luma.";
        if(GetForegroundWindow()!=origin||Forms.Control.ModifierKeys!=Forms.Keys.None)return cannot;
        bool minimized=IsIconic(selected);
        try{
            if(minimized)ShowWindowAsync(selected,9);
            SetForegroundWindow(selected);
            await Task.Delay(180,cancel);
            int live,owner;
            var verified=DiscordWindow188(client,out live);
            GetWindowThreadProcessId(selected,out owner);
            string shortcut=VoiceShortcut188(mode,selected,GetForegroundWindow(),verified,
                live!=pid||owner!=pid||cancel.IsCancellationRequested||Forms.Control.ModifierKeys!=Forms.Keys.None);
            if(shortcut=="")return cannot;
            Forms.SendKeys.SendWait(shortcut);
            await Task.Delay(140,cancel);
            return "Atajo enviado. Comprueba tu estado en Discord.";
        }finally{
            int owner;
            if(GetForegroundWindow()==selected&&GetWindowThreadProcessId(selected,out owner)!=0&&owner==pid){
                if(minimized)ShowWindowAsync(selected,6);
                SetForegroundWindow(origin);
            }
        }
    }
}

internal sealed partial class ClassicDetails {
    void VoiceConfirm188(int mode){
        if(invoking||!storeProgress177||current.page!="friends"||current.filter!=3||current.voice188!=0)return;
        trail.Push(current);listFor=null;
        Show(new Place{page="friends",filter=3,voice188=mode});
    }
    async void VoiceSend188(){
        if(Preview||invoking||!storeProgress177||current.voice188==0)return;
        int ticket=epoch;
        var window=Window.GetWindow(host);
        if(window==null||!window.IsActive)return;
        invoking=true;notice="Comprobando Discord…";Draw(false);
        string feedback;
        try{
            feedback=await NativeCommunity160.Voice188(new WindowInteropHelper(window).Handle,current.voice188,pending.Token);
        }catch(OperationCanceledException){return;}
        catch{feedback="No se pudo completar la acción de voz.";}
        finally{if(ticket==epoch)invoking=false;}
        if(ticket!=epoch||!Active)return;
        Back();notice=feedback;Draw(false);
    }
}
