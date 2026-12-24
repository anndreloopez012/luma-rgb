using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Playnite.SDK.Plugins;
using Forms=System.Windows.Forms;

public sealed partial class LumaCollections {
    // Use the existing Discord client and Playnite's native game presence.
    // No bot, sign-in, input hooks or access to Discord's user data.
    const string OpenVoice="Abrir Discord";
    const string MicVoice="Silenciar o activar mi micrófono";
    const string EarVoice="Desactivar o activar el audio de voz";
    static readonly string[] VoiceLabels={OpenVoice,MicVoice,EarVoice};
    [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr handle);
    [DllImport("user32.dll")]static extern bool ShowWindowAsync(IntPtr handle,int cmd);
    [DllImport("user32.dll")]static extern bool IsIconic(IntPtr handle);
    [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();

    static string DiscordRoot {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Discord");}}
    // Playnite runs as x86. Process.MainModule can fail for 64-bit Discord.
    // Verify the executable before targeting a window or a render session.
    static class DiscordProcess {
        [DllImport("kernel32.dll")]static extern IntPtr OpenProcess(uint access,bool inherit,uint pid);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern bool QueryFullProcessImageName(IntPtr h,uint flags,StringBuilder path,ref int size);
        [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr h);
        internal static bool Matches(string path,string root){
            if(String.IsNullOrEmpty(path)||String.IsNullOrEmpty(root))return false;
            var dir=Path.GetDirectoryName(path);
            Version version;
            return !String.IsNullOrEmpty(dir)&&String.Equals(Path.GetFileName(path),"Discord.exe",StringComparison.OrdinalIgnoreCase)&&
                String.Equals(Path.GetDirectoryName(dir),root,StringComparison.OrdinalIgnoreCase)&&
                Path.GetFileName(dir).StartsWith("app-",StringComparison.OrdinalIgnoreCase)&&Version.TryParse(Path.GetFileName(dir).Substring(4),out version);
        }
        internal static bool Verified(uint pid){
            if(pid==0)return false;
            var h=OpenProcess(0x1000,false,pid);
            if(h==IntPtr.Zero)return false;
            try{
                var path=new StringBuilder(2048);int size=path.Capacity;
                return QueryFullProcessImageName(h,0,path,ref size)&&Matches(path.ToString(),DiscordRoot);
            }finally{CloseHandle(h);}
        }
    }
    static IntPtr VoiceWindow(){
        IntPtr match=IntPtr.Zero;
        foreach(var p in Process.GetProcessesByName("Discord"))using(p)try{
            if(p.MainWindowHandle==IntPtr.Zero||!DiscordProcess.Verified((uint)p.Id))continue;
            if(match!=IntPtr.Zero)return IntPtr.Zero;
            match=p.MainWindowHandle;
        }catch{}
        return match;
    }
    public static string VoiceShortcut(string label){
        if(label==MicVoice)return "^+m";
        if(label==EarVoice)return "^+d";
        return null;
    }
    public static bool CanTarget(IntPtr selected,IntPtr active,IntPtr verified){
        return selected!=IntPtr.Zero&&selected==active&&selected==verified;
    }
    bool voiceBusy;
    async void Voice(string command,Func<bool> current=null,Action<string> feedback=null){
        if(voiceBusy||!running)return;
        voiceBusy=true;
        IntPtr before=IntPtr.Zero,selected=IntPtr.Zero;
        bool minimized=false;
        Action<string> show=text=>{
            if(!running||current!=null&&!current())return;
            if(feedback!=null)feedback(text);else api.Dialogs.ShowMessage(text,"Discord");
        };
        try{
            await Task.Delay(160);
            if(!running||current!=null&&!current())return;
            before=GetForegroundWindow();
            using(var p=Process.GetCurrentProcess())if(before==IntPtr.Zero||before!=p.MainWindowHandle){
                show("Vuelve a Playnite antes de usar este control.");return;
            }
            selected=VoiceWindow();
            if(selected==IntPtr.Zero){
                if(command!=OpenVoice){show("Abre Discord y deja una sola ventana disponible.");return;}
                string update=Path.Combine(DiscordRoot,"Update.exe");
                if(!File.Exists(update)){show("No se encontró Discord para Windows.");return;}
                using(Process.Start(new ProcessStartInfo(update,"--processStart Discord.exe"){WorkingDirectory=DiscordRoot,UseShellExecute=false})){}
                return;
            }
            minimized=IsIconic(selected);
            if(minimized)ShowWindowAsync(selected,9);
            SetForegroundWindow(selected);
            if(command==OpenVoice)return;
            await Task.Delay(190);
            var shortcut=VoiceShortcut(command);
            if(!running||shortcut==null||current!=null&&!current())return;
            IntPtr verified=VoiceWindow();
            if(!CanTarget(selected,GetForegroundWindow(),verified)||Forms.Control.ModifierKeys!=Forms.Keys.None){
                if(feedback!=null||GetForegroundWindow()==before)show("No se pudo enfocar Discord. El atajo no se envió.");
                return;
            }
            Forms.SendKeys.SendWait(shortcut);
            await Task.Delay(180);
            if(feedback!=null)show("Atajo enviado. Comprueba el estado en Discord.");
        }catch(Exception e){logger.Warn("Acción de voz no disponible "+e.GetType().Name);show("No se pudo controlar Discord.");}
        finally{
            voiceBusy=false;
            if(running&&command!=OpenVoice&&before!=IntPtr.Zero&&selected!=IntPtr.Zero&&GetForegroundWindow()==selected){
                if(minimized)ShowWindowAsync(selected,6);
                SetForegroundWindow(before);
            }
        }
    }
    public override IEnumerable<MainMenuItem> GetMainMenuItems(GetMainMenuItemsArgs args){
        var items=new List<MainMenuItem>();
        if(artActive){
            items.Add(new MainMenuItem{Description="Menú de Luma",Action=_=>ClassicPanel155(false)});
            items.Add(new MainMenuItem{Description="Colección y partidas",Action=_=>OpenCenter(null,14)});
            items.Add(new MainMenuItem{Description="Mi consola",Action=_=>OpenCenter(null,10)});
            items.Add(new MainMenuItem{Description="Amigos",Action=_=>OpenCenter(null,1)});
            items.Add(new MainMenuItem{Description="Discord",Action=_=>OpenCenter(null,8)});
            items.Add(new MainMenuItem{Description="Logros",Action=_=>OpenCenter(null,0)});
            items.Add(new MainMenuItem{Description="Tienda y ofertas",Action=_=>OpenCenter(null,2)});
            items.Add(new MainMenuItem{Description="Música",Action=_=>OpenCenter(null,5)});
        }
        if(!artActive&&Directory.Exists(DiscordRoot))items.AddRange(VoiceLabels.Select(label=>new MainMenuItem{MenuSection="Discord",Description=label,Action=_=>Voice(label)}));
        return items;
    }
    public override IEnumerable<GameMenuItem> GetGameMenuItems(GetGameMenuItemsArgs args){
        var items=new List<GameMenuItem>();
        if(artActive&&args!=null&&args.Games!=null&&args.Games.Count==1){
            var game=args.Games.First();
            if(CanOfferInstall(game))items.Add(new GameMenuItem{Description="Instalar con mando",Action=_=>OpenCenter(game,6)});
            items.Add(new GameMenuItem{Description="Logros",Action=_=>OpenCenter(game,0)});
            items.Add(new GameMenuItem{Description="Tienda y ofertas",Action=_=>OpenCenter(game,2)});
            items.Add(new GameMenuItem{Description="Mi consola",Action=_=>OpenCenter(game,10)});
            items.Add(new GameMenuItem{Description="Música",Action=_=>OpenCenter(game,5)});
            items.Add(new GameMenuItem{Description="Discord",Action=_=>OpenCenter(game,8)});
        }
        if(!artActive&&Directory.Exists(DiscordRoot))items.AddRange(VoiceLabels.Select(label=>new GameMenuItem{MenuSection="Discord",Description=label,Action=_=>Voice(label)}));
        return items;
    }
}
