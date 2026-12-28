using System;
using System.Linq;
using Game=NativeLibrary159.Entry;
using Keys=System.Windows.Forms.Keys;

internal static partial class ClassicRemote {
    internal static Game ProbeStream(){
        var profile=new Profile{address="10.4.3.2:50489",resolution="1280x800",fps=60,mbps=15,
            codec="auto",audio="stereo",multi=true,localAudio=false,hdr=false,overlay=false};
        return Cards(ParseList(profile,"Luma - Orbita [1234567890abcdef]",false),profile).Single();
    }
}

internal sealed partial class ClassicHost {
    internal void VerifyRemote(){
        if(!test)throw new InvalidOperationException();
        var remote=ClassicRemote.ProbeStream();
        var emu=new Game("emu_switch_"+new string('a',24),"Luna","Nintendo Switch","","",()=>{throw new InvalidOperationException();});
        var local=new Game("steam_42","Orbita","Steam","","",()=>{throw new InvalidOperationException();});
        Bind(new[]{remote,emu,local},ClassicRemote.Platform);
        Require(chosen==remote&&Platform(chosen)==ClassicRemote.Platform&&visible.Length==1,"Moonlight shelf");
        Require(Collection("Instalados").Length==2&&!Collection("Instalados").Contains(remote)&&
                !Collection("PC (Windows)").Contains(remote)&&!Collection("Por instalar").Contains(remote)&&
                Collection("Todos").Contains(remote),"stream is not a local install");
        Require(ClassicRemote.ConsoleGame(emu)&&Platform(emu)==emu.source,"console ribbon");
        Tools("modules");
        Require(toolOpen&&menu=="modules","open consoles and streaming");
        int status=tools.FindIndex(btn=>System.Windows.Automation.AutomationProperties.GetName(btn)=="Comprobar conexión de streaming");
        Require(status>=0,"streaming diagnostics control");
        MoveTool(status);Input(Keys.Enter);
        Require(menu=="modules"&&focus==status&&System.Windows.Automation.AutomationProperties.GetName(tools[status]).Contains("Sin conexión de red"),
            "local-only probe keeps controller focus in the modules menu");
        MoveTool(0);
        Input(Keys.Enter);
        Require(!toolOpen&&grid.Active&&grid.Current==remote&&grid.Scope==ClassicRemote.Platform,"streaming grid");
        Input(Keys.Escape);Input(Keys.Enter);
        Require(details.Active&&target==remote,"streaming details");
        Input(Keys.Escape);Input(Keys.X);
        Require(!pending&&!details.Active&&!installs.Active&&lastAction=="play","streaming action without installation");
        Tools("modules");MoveTool(3);Input(Keys.Enter);
        Require(menu=="modules"&&focus==3&&toolOpen&&labControllers[remote.id]==true,"separate controllers from streaming menu");
        Input(Keys.Escape);Tools("game");
        int pad=tools.FindIndex(btn=>System.Windows.Automation.AutomationProperties.GetName(btn).StartsWith("Mandos   ·   Independientes",StringComparison.Ordinal));
        Require(pad>=0,"stream preferences from game options");
        MoveTool(pad);Input(Keys.Enter);
        Require(menu=="game"&&focus==pad&&toolOpen&&labControllers[remote.id]==false,"guest can choose a single seat");
        Input(Keys.Enter);
        Require(labControllers[remote.id]==null&&labControllers.Count==1,"back to the Moonlight default");
        Input(Keys.Escape);Tools("modules");MoveTool(4);Input(Keys.Enter);
        Require(!toolOpen&&grid.Active&&grid.Current==emu&&grid.Scope==emu.source,"console grid");
        Tools("game");
        Require(tools.All(btn=>!System.Windows.Automation.AutomationProperties.GetName(btn).StartsWith("Mandos   ·",StringComparison.Ordinal)),
            "Moonlight settings absent for emulator");
        Input(Keys.Escape);
        Input(Keys.Escape);
        Require(!grid.Active&&chosen==remote,"return from console to streaming shelf");
    }
}
