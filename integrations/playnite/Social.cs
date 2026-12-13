using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Playnite.SDK.Plugins;
using Playnite.SDK;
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
    static IntPtr VoiceWindow(){
        IntPtr match=IntPtr.Zero;
        foreach(var p in Process.GetProcessesByName("Discord"))using(p)try{
            if(p.MainWindowHandle==IntPtr.Zero)continue;
            string path=p.MainModule.FileName;
            if(!String.Equals(Path.GetDirectoryName(Path.GetDirectoryName(path)),DiscordRoot,StringComparison.OrdinalIgnoreCase)||
               !String.Equals(Path.GetFileName(path),"Discord.exe",StringComparison.OrdinalIgnoreCase))continue;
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
    async void Voice(string command){
        if(voiceBusy||!running)return;
        voiceBusy=true;
        try{
            await Task.Delay(160);
            if(!running)return;
            IntPtr before=GetForegroundWindow();
            using(var p=Process.GetCurrentProcess())if(before==IntPtr.Zero||before!=p.MainWindowHandle){
                api.Dialogs.ShowMessage("Vuelve a Playnite antes de usar este control.","Discord");return;
            }
            var selected=VoiceWindow();
            if(selected==IntPtr.Zero){
                if(command!=OpenVoice){api.Dialogs.ShowMessage("Abre Discord y deja una sola ventana disponible.","Discord");return;}
                string update=Path.Combine(DiscordRoot,"Update.exe");
                if(!File.Exists(update)){api.Dialogs.ShowMessage("No se encontró Discord para Windows.","Discord");return;}
                Process.Start(new ProcessStartInfo(update,"--processStart Discord.exe"){WorkingDirectory=DiscordRoot,UseShellExecute=false});
                return;
            }
            bool minimized=IsIconic(selected);
            if(minimized)ShowWindowAsync(selected,9);
            SetForegroundWindow(selected);
            if(command==OpenVoice)return;
            await Task.Delay(190);
            var shortcut=VoiceShortcut(command);
            if(!running||shortcut==null)return;
            IntPtr verified=VoiceWindow();
            if(!CanTarget(selected,GetForegroundWindow(),verified)||Forms.Control.ModifierKeys!=Forms.Keys.None){
                if(GetForegroundWindow()==before)api.Dialogs.ShowMessage("No se pudo enfocar Discord. El atajo no se envió.","Discord");
                return;
            }
            Forms.SendKeys.SendWait(shortcut);
            await Task.Delay(180);
            if(running&&GetForegroundWindow()==selected){
                if(minimized)ShowWindowAsync(selected,6);
                SetForegroundWindow(before);
            }
        }catch(Exception e){logger.Warn("Acción de voz no disponible: "+e.GetType().Name);}
        finally{voiceBusy=false;}
    }
    public override IEnumerable<MainMenuItem> GetMainMenuItems(GetMainMenuItemsArgs args){
        var items=new List<MainMenuItem>();
        if(artActive){
            items.Add(new MainMenuItem{Description="Amigos y plataformas",Action=_=>OpenCenter(null,1)});
            items.Add(new MainMenuItem{Description="Logros",Action=_=>OpenCenter(null,0)});
            items.Add(new MainMenuItem{Description="Tienda y ofertas",Action=_=>OpenCenter(null,2)});
            items.Add(new MainMenuItem{Description="Música",Action=_=>OpenCenter(null,5)});
        }
        if(Directory.Exists(DiscordRoot))items.AddRange(VoiceLabels.Select(label=>new MainMenuItem{MenuSection="Discord",Description=label,Action=_=>Voice(label)}));
        return items;
    }
    public override IEnumerable<GameMenuItem> GetGameMenuItems(GetGameMenuItemsArgs args){
        var items=new List<GameMenuItem>();
        if(artActive&&args!=null&&args.Games!=null&&args.Games.Count==1){
            var game=args.Games.First();
            if(CanOfferInstall(game))items.Add(new GameMenuItem{Description="Instalar con mando",Action=_=>OpenCenter(game,6)});
            items.Add(new GameMenuItem{Description="Logros",Action=_=>OpenCenter(game,0)});
            items.Add(new GameMenuItem{Description="Tienda y ofertas",Action=_=>OpenCenter(game,2)});
            items.Add(new GameMenuItem{Description="Música",Action=_=>OpenCenter(game,5)});
        }
        if(Directory.Exists(DiscordRoot))items.AddRange(VoiceLabels.Select(label=>new GameMenuItem{MenuSection="Discord",Description=label,Action=_=>Voice(label)}));
        return items;
    }
}
