using System;
using System.IO;
using System.Runtime.InteropServices;
using LaunchWatch=LumaCollections.LaunchWatch;
using Pointer=LumaCollections.InstallPointer;

// Pure routing tests. Never opens the pointer, queries a controller or sends input.
internal static class InstallPointerTests{
    static int count;
    static void Check(bool match,string label){if(!match)throw new Exception("Install pointer: "+label);count++;}
    public static void Main(){
        var selected=Guid.NewGuid();
        Check(LaunchWatch.InStatus(new{GameStatusVisible=true},selected,selected),"launch status");
        Check(!LaunchWatch.InStatus(new{GameStatusVisible=false},selected,selected),"closed with pad");
        Check(!LaunchWatch.InStatus(new{GameStatusVisible=true},selected,Guid.NewGuid()),"changed game");
        Check(!LaunchWatch.InStatus(null,selected,selected),"missing view model");
        if(!LaunchWatch.Eligible("Steam","Game","Steam","SDL_app",1024,768,true)||
           !LaunchWatch.Eligible("Steam","Game","Iniciando Game...","SDL_app",420,225,false)||
           LaunchWatch.Eligible("Steam","Game","Iniciando Other...","SDL_app",420,225,false)||
           LaunchWatch.Eligible("Steam","Game","Steam","SDL_app",500,320,true)||
           LaunchWatch.Eligible("Steam","Game","Steam","#32770",960,600,true)||
           LaunchWatch.Eligible("Steam","Game","Steam Guard","SDL_app",960,600,true)||
           LaunchWatch.Eligible("Steam","Game","Steam – conflicto en la nube","SDL_app",960,600,true)||
           LaunchWatch.Eligible("Steam","Game","Steam","SDL_app",960,600,false)||
           LaunchWatch.Eligible("Epic","Game","Steam","SDL_app",960,600,true)||
           !LaunchWatch.Eligible("Epic","Game","Epic Games Launcher","UnrealWindow",960,600,true)||
           !LaunchWatch.Eligible("GOG","Game","GOG GALAXY","QtWindow",960,600,true)||
           !LaunchWatch.Eligible("Xbox","Game","Xbox","Xbox",960,600,true))throw new Exception("Launch policy");
        Check(IntPtr.Size==4,"x86 client");
        Check(Pointer.Client(Guid.Empty)=="","unknown");
        Check(Pointer.Client(new Guid("cb91dfc9-b977-43bf-8e70-55f46e410fab"))=="Steam","steam");
        Check(Pointer.Client(new Guid("00000002-dbd1-46c6-b5d0-b1ba559d10e4"))=="Epic","epic");
        Check(Pointer.Client(new Guid("aebe8b7c-6dc3-4a66-af31-e7375c6b5e9e"))=="GOG","gog");
        Check(Pointer.Client(new Guid("7e4fbb5e-2ae3-48d4-8ba0-6b30e7a4e287"))=="Xbox","xbox");
        Check(Pointer.Caption("Steam","Instalar")&&Pointer.Caption("Steam","Install"),"dialog");
        Check(!Pointer.Caption("Steam","Steam")&&!Pointer.Caption("Steam","Steam Guard"),"no store or authentication");
        Check(!Pointer.Caption("Epic","Iniciar sesión")&&!Pointer.Caption("Xbox","Comprar"),"sensitive");
        Check(Pointer.Caption("Epic","Epic Games Launcher")&&Pointer.Caption("GOG","GOG Galaxy")&&Pointer.Caption("Xbox","Xbox"),"launcher");
        Check(!Pointer.ClientPath("Steam",@"C:\Elsewhere\steamwebhelper.exe"),"other folder");
        Check(!Pointer.ClientPath("Xbox",@"C:\XboxGames\test\XboxApp.exe"),"other xbox");
        Check(!Pointer.ClientPath("GOG",@"\\network\share\GalaxyClient.exe"),"network");
        string x86=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        Check(Pointer.ClientPath("Steam",Path.Combine(x86,@"Steam\bin\cef\cef.win64\steamwebhelper.exe")),"steam helper");
        Check(Pointer.ClientPath("Epic",Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Epic Games\Launcher\EpicGamesLauncher.exe")),"epic local");
        foreach(var title in new[]{"GOG GALAXY","Steam","Xbox","Epic Games","Instalar - comprar","Install payment","Install login","Install account","Instalar contraseña"})
            Check(!LumaCollections.DialogCursor.InstallerOnly("GOG",title),"restricted to installers");
        Check(LumaCollections.DialogCursor.InstallerOnly("Steam","Instalar Horizonte boreal"),"matched dialog");
        var test=new Pointer.Controls();
        var empty=new Pointer.PadSample();
        var chord=new Pointer.PadSample{chord=true,rt=true};
        var rt=new Pointer.PadSample{rt=true};
        Check(test.Step(rt,0)==Pointer.Intent.None,"no output before consent");
        Check(test.Step(chord,10)==Pointer.Intent.None&&test.Step(chord,709)==Pointer.Intent.None,"short");
        Check(test.Step(empty,710)==Pointer.Intent.None,"release");
        Check(test.Step(chord,1200)==Pointer.Intent.None&&test.Step(chord,1900)==Pointer.Intent.Enabled,"armed");
        Check(test.Step(chord,1901)==Pointer.Intent.None&&test.Step(rt,2000)==Pointer.Intent.None,"no automatic click");
        Check(test.Step(empty,2200)==Pointer.Intent.None&&test.Step(rt,2400)==Pointer.Intent.Click,"explicit trigger");
        Check(test.Step(rt,2600)==Pointer.Intent.None,"one trigger one action");
        Check(test.Step(empty,2800)==Pointer.Intent.None&&test.Step(new Pointer.PadSample{lt=true,rt=true},2801)==Pointer.Intent.None,"collision");
        Check(test.Step(empty,3000)==Pointer.Intent.None&&test.Step(new Pointer.PadSample{lt=true},3101)==Pointer.Intent.Back,"back");
        Check(test.Step(new Pointer.PadSample{x=8499},3200)==Pointer.Intent.None&&test.Step(new Pointer.PadSample{x=16000},3250)==Pointer.Intent.Move,"deadzone");
        Check(Pointer.Speed(-32768)==-25&&Pointer.Speed(8500)==0&&Pointer.Speed(17000)>0,"acceleration");
        Check(test.Step(new Pointer.PadSample{scroll=-32768},3300)==Pointer.Intent.ScrollUp&&test.Step(new Pointer.PadSample{scroll=-32768},3330)==Pointer.Intent.None&&test.Step(new Pointer.PadSample{scroll=32767},3400)==Pointer.Intent.ScrollDown,"scroll limit");
        Check(test.Step(chord,3700)==Pointer.Intent.None&&test.Step(chord,4400)==Pointer.Intent.Disabled,"off");
        Check(test.Step(rt,4700)==Pointer.Intent.None,"no action after closing");
        Console.WriteLine("PASS store controller · "+count+" checks, no real input");
    }
}
