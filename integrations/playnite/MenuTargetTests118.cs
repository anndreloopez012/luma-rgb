using System;

public sealed partial class LumaCollections {
    static void TestTarget118(){
        const string root=@"D:\SteamLibrary\steamapps\common\My Game";
        const string eden=@"C:\Apps\LumaPC\Modules\EmuData\Engines\eden\eden.exe";
        CheckMusic(MenuTarget118.Eligible(root,null,root+@"\Game\Binaries\Win64\Game-Win64-Shipping.exe"),"Steam game binary");
        CheckMusic(MenuTarget118.Eligible(@"D:\Epic\Example",null,@"D:\EPIC\Example\Game.exe"),"Epic local game");
        CheckMusic(MenuTarget118.Eligible(null,eden,eden),"managed Eden");
        CheckMusic(!MenuTarget118.Eligible(null,eden,@"D:\Other\eden.exe"),"unrelated Eden");
        foreach(string bad in new[]{null,"",root+@"2\Game.exe",root+@"\..\App\Other.exe",root+@"\Game.exe:ads.exe",
            root+@"\BrowserHost.exe",root+@"\Steam.exe",root+@"\Playnite.FullscreenApp.exe",root+@"\GameLauncher.exe",
            root+@"\EpicGamesLauncher.exe",root+@"\Helper\chrome.exe",root+@"\msedgewebview2.exe",
            root+@"\explorer.exe",root+@"\powershell.exe",root+@"\cmd.exe",root+@"\Discord.exe",
            root+@"\Launch.cmd",root+@"\Game.exe.lnk",@"\\network\share\app.exe"})
            CheckMusic(!MenuTarget118.Eligible(root,null,bad),"unrelated process");
        foreach(string bad in new[]{@"D:\",@"C:\Windows",@"D:\Epic",@"D:\Games",@"D:\SteamLibrary\steamapps\common"})
            CheckMusic(!MenuTarget118.Eligible(bad,null,bad+@"\Other.exe"),"broad install folder");
        long now=DateTime.UtcNow.ToFileTimeUtc(),old=now-TimeSpan.FromHours(1).Ticks;
        CheckMusic(MenuTarget118.Related(20,20,false,true,true,now,now),"game process");
        CheckMusic(MenuTarget118.Related(20,21,true,false,true,now,now),"Eden child of Luma");
        CheckMusic(!MenuTarget118.Related(20,21,false,true,false,now,now),"unrelated live image");
        CheckMusic(!MenuTarget118.Related(20,20,false,true,false,now,now),"stale PID");
        CheckMusic(!MenuTarget118.Related(20,0,false,true,true,now,now),"no global target");
        CheckMusic(!MenuTarget118.Related(0,21,true,false,false,now,now),"untracked emulator");
        CheckMusic(MenuTarget118.Related(0,21,false,true,false,now,now),"store with no launch PID");
        CheckMusic(!MenuTarget118.Related(0,21,false,true,false,now,old),"untracked older process");
        CheckMusic(!MenuTarget118.Related(0,21,false,false,false,now,now),"no unidentified fallback");
    }
}
