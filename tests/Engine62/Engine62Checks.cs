using System;
using System.Linq;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using System.Text;

// Build with src/Controller; never start the production message loop or call
// XboxPad.Connect. SDL virtual devices exist only in this test process.
public partial class Pad
{
    const string testSdl="SDL3.dll";
    [DllImport(testSdl)] static extern uint SDL_AttachVirtualJoystick(ref VirtualDevice desc);
    [DllImport(testSdl)] static extern byte SDL_DetachVirtualJoystick(uint index);
    [DllImport(testSdl)] static extern IntPtr SDL_GetGamepadJoystick(IntPtr dev);
    [DllImport(testSdl)] static extern byte SDL_SetJoystickVirtualAxis(IntPtr js,int axis,short value);
    [DllImport(testSdl)] static extern byte SDL_SetJoystickVirtualButton(IntPtr js,int index,byte down);
    [DllImport(testSdl)] static extern byte SDL_SendJoystickVirtualSensorData(IntPtr js,int type,ulong time,float[] data,int n);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate byte Feedback(IntPtr user,ushort low,ushort high);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate byte SensorEnabled(IntPtr user,byte enabled);
    static ushort strength;
    static int pulses;
    static readonly Feedback rumbleCall=delegate(IntPtr user,ushort low,ushort high){
        strength=low;
        if(low!=0)pulses++;
        return 1;
    };
    static readonly SensorEnabled sensorCall=delegate(IntPtr user,byte enabled){return 1;};

    [StructLayout(LayoutKind.Sequential)]
    struct VirtualDevice
    {
        public uint version;
        public ushort type,pad,vendor,product,axes,buttons,balls,hats,touch,sensors,pad2,pad3;
        public uint buttonMask,axisMask;
        public IntPtr name,touchpad,sensor,user,update,player,rumble,triggerRumble,led,effect,enableSensor,cleanup;
    }

    static uint Attach(ushort vid,ushort pid,bool rich)
    {
        var name=Marshal.StringToHGlobalAnsi("Luma Tests");
        var sensor=Marshal.AllocHGlobal(8);
        try{
            Marshal.WriteInt32(sensor,0,2);
            Marshal.WriteInt32(sensor,4,BitConverter.ToInt32(BitConverter.GetBytes(60f),0));
            var desc=new VirtualDevice{type=1,version=(uint)Marshal.SizeOf(typeof(VirtualDevice)),
                vendor=vid,product=pid,name=name,axes=6,buttons=16};
            if(rich){
                desc.sensors=1;
                desc.sensor=sensor;
                desc.rumble=Marshal.GetFunctionPointerForDelegate(rumbleCall);
                desc.enableSensor=Marshal.GetFunctionPointerForDelegate(sensorCall);
            }
            uint index=SDL_AttachVirtualJoystick(ref desc);
            Assert(index!=0,"SDL virtual pad");
            return index;
        }finally{Marshal.FreeHGlobal(name);Marshal.FreeHGlobal(sensor);}
    }

    static int count;
    static void Assert(bool ok,string reason){
        count++;
        if(!ok)throw new Exception(reason);
    }

    // No actual windows, input redirection or termination is allowed in this
    // harness. Target and notice are replaced before sampling any Home input.
    sealed class MockHome150:IHomeTarget150 {
        internal bool valid=true,failNotice;
        internal uint owner;
        internal int attempts,progress,disposed;
        public bool Current(){return valid;}
        public void Progress(uint pad,int elapsed){
            if(failNotice)throw new InvalidOperationException("No screen");
            owner=pad;progress=elapsed;
        }
        public string End(){attempts++;return "closed";}
        public void Dispose(){disposed++;}
    }
    static void CheckHome150(Pad[] players,IntPtr[] sticks){
        var factory=captureHome150;
        var mock=new MockHome150();
        int captures=0;
        captureHome150=()=>{captures++;return mock;};
        try{
            CheckPanels154();
            captures=0;mock=new MockHome150();
            foreach(var app in new[]{"Playnite.FullscreenApp","ManbaConsola","GameBar","LumaPanel",
                "OpenRGB","steamwebhelper","explorer","XboxPcApp","ApplicationFrameHost","Sunshine","dwm"})
                Assert(!HomeApp150(@"C:\Apps\"+app+".exe"),"protect "+app);
            Assert(!HomeApp150(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),@"System32\tool.exe"))&&
                !HomeApp150("")&&!HomeApp150("name.exe")&&HomeApp150(@"D:\Games\Game.exe")&&HomeApp150(@"C:\Apps\Eden\eden.exe"),
                "only end eligible desktop applications and emulators");
            var a=new Pad{id=100};
            var b=new Pad{id=101};
            for(int t=0;t<=3600;t+=100)a.StepHome150(t,true,false);
            Assert(captures==0&&!a.StepHome150(3620,false,false),"held across connection cannot start any action");
            a.StepHome150(3700,true,false);
            Assert(a.StepHome150(3820,false,false)&&mock.attempts==0&&mock.disposed==1,"short tap opens overlay once");
            a.StepHome150(4000,true,false);
            for(int t=4100;t<=4900;t+=100)a.StepHome150(t,true,false);
            Assert(!a.StepHome150(4950,false,false)&&mock.attempts==0&&mock.progress==900,"short hold cancelled after preview");
            a.StepHome150(5000,true,false);
            for(int t=5100;t<=8000;t+=100)a.StepHome150(t,true,false);
            Assert(mock.progress==3000&&mock.attempts==0,"exactly three seconds does not close");
            Assert(!a.StepHome150(8001,true,false)&&mock.attempts==1&&mock.disposed==3,"first tick past three seconds");
            for(int t=8100;t<=11400;t+=100)a.StepHome150(t,true,false);
            Assert(!a.StepHome150(11440,false,false)&&mock.attempts==1&&captures==3,"no repeat or Game Bar after firing");
            a.StepHome150(11500,true,false);
            a.StepHome150(14600,true,false);
            Assert(!a.StepHome150(14620,false,false)&&mock.attempts==1,"suspend or stale sample cancels");
            a.StepHome150(14700,true,false);
            mock.valid=false;a.StepHome150(14720,true,false);mock.valid=true;
            for(int t=14800;t<=18100;t+=100)a.StepHome150(t,true,false);
            Assert(!a.StepHome150(18120,false,false)&&mock.attempts==1,"focus loss never re-arms");
            a.StepHome150(18200,true,false);a.StepHome150(18300,true,true);
            Assert(!a.StepHome150(18400,false,false)&&activeHome150==null,"overlay interrupts any countdown");
            a.StepHome150(18500,true,true);
            Assert(a.StepHome150(18600,false,true),"tap to dismiss existing overlay");
            a.StepHome150(18700,true,false);
            a.RawHome150((IntPtr)1,true);a.RawHome150((IntPtr)1,false);a.RawHome150((IntPtr)1,true);
            Assert(activeHome150==null&&!a.StepHome150(18800,false,false),"release between samples invalidates the hold");
            b.StepHome150(18800,false,false);
            a.StepHome150(18900,true,false);b.StepHome150(18900,true,false);
            a.CancelHome150();
            for(int t=19000;t<=22300;t+=100)b.StepHome150(t,true,false);
            Assert(!b.StepHome150(22320,false,false)&&mock.attempts==1,"unplug does not hand over a hold");
            mock.failNotice=true;
            for(int t=22400;t<=25800;t+=100)b.StepHome150(t,true,false);
            Assert(mock.attempts==1&&activeHome150==null,"missing progress UI disarms the gesture");
            mock.failNotice=false;
            var raw=new Pad{id=102};
            raw.StepHome150(0,false,false);
            for(int t=10;t<=610;t+=100)raw.StepHome150(t,true,false);
            Assert(!raw.StepHome150(630,false,false),"releasing after the warning cancels without opening Game Bar");
            for(int t=700;t<=3700;t+=100)raw.StepHome150(t,true,false);
            raw.homeRawAt150=3699;
            raw.StepHome150(3702,true,false);
            Assert(mock.attempts==1&&activeHome150==raw,"a stale Switch report is never extended past 3 s");
            raw.homeRawAt150=3708;
            raw.StepHome150(3710,true,false);
            Assert(mock.attempts==2&&activeHome150==null,"fresh Switch packet confirms hold");
            mock=new MockHome150();
            // Exercise Guide through real SDL, even on players not selected for
            // desktop gyro. Never let test releases reach Windows Game Bar.
            // Boot can finish in less than 500 ms on a hosted runner. Avoid
            // negative synthetic timestamps, which mean "not yet opened".
            for(int i=0;i<players.Length;i++)SDL_SetJoystickVirtualButton(sticks[i],5,0);
            SDL_UpdateGamepads();
            foreach(var player in players)player.ReadHome150();
            System.Threading.Thread.Sleep(HomeGap150+30);
            for(int i=0;i<players.Length;i++){
                var p=players[i];
                p.ReadHome150();
                Assert(p.homeOpened150>=0&&!p.homeLatch150&&activeHome150==null,"Guide ready after neutral input");
                Assert(SDL_SetJoystickVirtualButton(sticks[i],5,1)!=0,"SDL Guide input");
                SDL_UpdateGamepads();p.ReadHome150();
                Assert(activeHome150==p&&(p.ButtonState()&32)==0,"each physical Home acts without feeding virtual output");
                long start=p.homeStart150;
                for(int delta=100;delta<=3100;delta+=100)p.StepHome150(start+delta,true,false);
                Assert(mock.owner==p.id&&mock.attempts==1+i&&activeHome150==null,"each seat can complete its own hold");
                SDL_SetJoystickVirtualButton(sticks[i],5,0);SDL_UpdateGamepads();
            }
        }finally{
            if(activeHome150!=null)activeHome150.CancelHome150();
            captureHome150=factory;
        }
    }

    // Pure process identities. Never attempt to open or terminate a real process.
    static void CheckExit155(){
        string folder=@"D:\SteamLibrary\steamapps\common\NARUTO X BORUTO\bin\";
        string image=folder+"NSUNSC.exe";
        var saved=new GameExit155.Stamp{window=new IntPtr(65),thread=140,pid=222,born=123456789,image=image};
        var live=saved;
        int ended=0;
        Action<bool,bool> confirm=(trusted,focus)=>{
            if(GameExit155.Authorize(saved,live,trusted,focus))ended++;
        };
        confirm(false,true);confirm(true,false);
        Assert(ended==0,"a stale title, untrusted handle or inactive Luma panel never closes anything");
        live.window=new IntPtr(86);confirm(true,true);
        live=saved;live.pid++;confirm(true,true);
        live=saved;live.born++;confirm(true,true);
        live=saved;live.thread++;confirm(true,true);
        live=saved;live.image=folder+"Other.exe";confirm(true,true);
        Assert(ended==0,"match original HWND, thread, PID, start time and executable together");
        live=saved;confirm(true,true);
        Assert(ended==1,"a confirmed game can close after all checks");
        foreach(string name in new[]{"steam","Playnite.FullscreenApp","GameBarFTServer","Luma","LumaPanel","XboxPcApp",
            "explorer","EpicGamesLauncher","SteamService","BotHelper","EAapp","upc","Battle.net","GalaxyClient","discord",
            "cmd","setup","crashsender","EasyAntiCheat","HubOverlay","Chrome","OpenRGB","PowerShell","RTSS","ManbaConsola"}){
            live.image=folder+name+".exe";saved=live;
            confirm(true,true);
            Assert(ended==1,"menu refuses "+name+" even with a matching PID and name");
        }
        string manifest="\"AppState\"\n{\n\t\"appid\"\t\"1020790\"\n\t\"installdir\"\t\"Naruto X Boruto\"\n}\n";
        Assert(GameExit155.MatchSteam(image,"1020790",manifest)&&
            !GameExit155.MatchSteam(image,"5",manifest)&&
            !GameExit155.MatchSteam(image.Replace("BORUTO","other"),"1020790",manifest)&&
            !GameExit155.MatchSteam(@"D:\Download\NARUTO X BORUTO\bin\NSUNSC.exe","1020790",manifest),
            "Steam fallback requires the matching live app id and the correct library folder");
        Assert(GameExit155.Emulator(Path.Combine(enginesRoot133,@"eden\eden.exe"))&&
            !GameExit155.Emulator(@"D:\Downloads\eden.exe"),"emulator shortcut tied to the installed engine");
        Assert(!GameExit155.Eligible(@"D:\SteamLibrary\steamapps\common\wallpaper_engine\wallpaper64.exe")&&
            !GameExit155.Eligible(@"D:\Games\..\Other\app.exe")&&!GameExit155.Eligible(@"\\host\share\app.exe"),
            "do not trust ambiguous paths or background tools");
    }
    // Use private event names only. No fixture may signal the desktop bridge.
    static void CheckPanels154(){
        CheckExit155();
        string channel=@"Local\Luma.EngineFixture."+Guid.NewGuid().ToString("N");
        Assert(!SignalPanel154(channel)&&!ReadPanel154(channel),"a missing tray event is not created");
        using(var ev=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,channel)){
            Assert(SignalPanel154(channel)&&ReadPanel154(channel)&&!ReadPanel154(channel),
                "one panel request consumes exactly one AutoReset signal");
        }
        using(var ev=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.ManualReset,channel)){
            ev.Set();
            Assert(ReadPanel154(channel)&&ReadPanel154(channel),"visibility remains set for the host");
            ev.Reset();
            Assert(!ReadPanel154(channel),"visibility resets when the host closes");
        }
        var lease=new PanelLease154();
        lease.Opening(0);
        Assert(lease.Muted(0)&&!lease.Muted(451),"missing tray cannot trap input");
        Assert(lease.Update(500,true,false)&&lease.Muted(500),"fresh visibility suppresses output immediately");
        Assert(!lease.Update(2450,true,true)&&lease.visible,"UI heartbeat renews ownership");
        Assert(lease.Update(4450,true,false)&&!lease.Muted(4540)&&!lease.Update(4600,true,false),
            "hung host releases output even with stale visible flag");
        Assert(lease.Update(4700,true,true)&&lease.visible&&lease.Update(4750,false,false)&&!lease.Muted(4840),
            "resumption requires a fresh pulse and normal exit leaves no mute");

        var p=new Pad{id=901};
        var q=new Pad{id=902};
        p.HomePanel154(0,false,false,false);
        q.HomePanel154(0,false,false,false);
        Assert(p.HomePanel154(40,true,false,false)==PanelAction154.None&&
               q.HomePanel154(60,false,true,false)==PanelAction154.None&&
               p.HomePanel154(90,false,false,false)==PanelAction154.Quick,
               "short Home opens quick unaffected by another player's RB");
        p.HomePanel154(140,true,false,false);
        Assert(p.HomePanel154(160,true,true,false)==PanelAction154.Quick&&
               p.HomePanel154(200,true,true,false)==PanelAction154.None&&
               p.HomePanel154(250,false,true,false)==PanelAction154.None&&activeHome150==null,
               "Home then RB opens quick once without long-press or tap");
        p.HomePanel154(290,true,true,false);
        Assert(p.HomePanel154(320,false,false,false)==PanelAction154.Quick,
               "gameplay RB held before Home retains normal short press");
        p.HomePanel154(321,true,false,false);
        p.menu152=256;
        Assert(p.HomePanel154(325,true,false,false)==PanelAction154.Menu&&
            p.HomePanel154(329,false,false,false)==PanelAction154.None&&activeHome150==null,
            "Home followed by LB opens left once");
        p.HomePanel154(333,true,false,false);
        p.menu152=0;
        Assert(p.HomePanel154(334,false,false,false)==PanelAction154.Quick,
            "LB already held before Home does not trigger a false chord");
        p.menu152=256;
        Assert(p.HomePanel154(335,true,false,false)==PanelAction154.Menu&&
            p.HomePanel154(336,false,false,false)==PanelAction154.None&&activeHome150==null,
            "simultaneous Home and LB does not emit a second event on release");
        p.menu152=0;p.HomePanel154(340,false,false,false);
        panels154.Update(350,true,true);
        try{
            p.HomePanel154(355,true,false,false);
            p.menu152=512;
            Assert(p.HomePanel154(360,true,true,false)==PanelAction154.None&&
                p.HomePanel154(365,false,true,false)==PanelAction154.None&&p.menu152==512&&activeHome150==null,
                "visible panel takes RB through telemetry, no duplicate command or Home release");
            p.menu152=0;p.HomePanel154(366,false,false,false);
            p.menu152=256;
            Assert(p.HomePanel154(368,true,false,false)==PanelAction154.None&&
                p.HomePanel154(370,false,false,false)==PanelAction154.None&&p.menu152==256&&activeHome150==null,
                "visible panel takes LB when returning to menu, no trailing close");
            p.menu152=0;p.HomePanel154(372,true,false,false);
            Assert(p.HomePanel154(375,false,true,false)==PanelAction154.None&&activeHome150==null,
                "shoulder edge sampled with Home release suppresses trailing close");
            p.HomePanel154(380,true,false,false);
            Assert(p.homeTarget150==null&&p.HomePanel154(400,false,false,false)==PanelAction154.Menu,
                "visible panel closes with Home, never a force-close target");
            for(int t=420;t<=3650;t+=100)p.HomePanel154(t,true,false,false);
            Assert(p.HomePanel154(3680,false,false,false)==PanelAction154.None&&activeHome150==null,
                "holding Home over the panel cannot force-close the underlying app");
        }finally{panels154.Update(0,false,false);}
        p.HomePanel154(3750,true,false,true);
        Assert(p.HomePanel154(3800,false,false,true)==PanelAction154.None,
            "manual Win+G is independent of Luma menu");
        for(int t=3900;t<=6900;t+=100)p.HomePanel154(t,true,false,false);
        var target=(MockHome150)p.homeTarget150;
        Assert(p.homeNotice150&&target!=null&&p.HomePanel154(6901,true,true,false)==PanelAction154.Quick&&
            target.attempts==0&&target.disposed>0&&activeHome150==null,
            "a late Home + RB cancels the warning before the force-close deadline");
        p.HomePanel154(6950,false,false,false);
        Assert(p.HomePanel154(6970,true,true,false)==PanelAction154.Quick&&
            p.HomePanel154(7000,false,false,false)==PanelAction154.None,
            "simultaneous Home + RB is one chord, not another Home on release");
    }

    static void Algorithms()
    {
        Assert(Target133("GameLauncherHomeButton","",true)==BarTarget.Home,"Xbox Home button");
        Assert(Target133("GameLauncherLibraryButton","",true)==BarTarget.Library,"Xbox Library button");
        Assert(Target133("","Biblioteca",true)==BarTarget.Library&&Target133("","Inicio",true)==BarTarget.Home,"Spanish bar");
        Assert(Target133("HomeMenuButton","Inicio",true)==BarTarget.Other&&Target133("","Home",false)==BarTarget.Unknown,"untrusted and widget actions");
        Assert(TargetApp133("eden",System.IO.Path.Combine(enginesRoot133,@"eden\eden.exe"))&&!TargetApp133("eden",@"C:\Downloads\eden.exe"),"canonical portable Eden");
        Assert(!TargetApp133("XboxPcApp",@"C:\XboxGames\XboxPcApp.exe")&&!TargetApp133("Playnite.FullscreenApp",@"C:\Epic\Playnite.FullscreenApp.exe"),"exclude host apps");
        var bar=new OverlayKeys();
        Assert(bar.Step(BarCommand.Accept,0)==BarCommand.None,"entry ignores held A");
        bar.Step(BarCommand.None,15);
        Assert(bar.Step(BarCommand.Accept,30)==BarCommand.Accept&&bar.Step(BarCommand.Accept,880)==BarCommand.None,"no held confirmation");
        bar.Reset();
        Assert(bar.Step(BarCommand.Accept,940)==BarCommand.None,"release on transition");
        bar.Step(BarCommand.None,955);
        Assert(bar.Step(BarCommand.Down,1000)==BarCommand.Down&&bar.Step(BarCommand.Down,1290)==BarCommand.None&&bar.Step(BarCommand.Down,1420)==BarCommand.Down,"direction repeat");
        Assert(OverlayKeys.Convert(1<<14,0,0)==BarCommand.Right&&OverlayKeys.Convert(0,0,-18900)==BarCommand.Up&&OverlayKeys.Convert(0,12700,0)==BarCommand.None,"D-pad and stick");
        Assert(OverlayKeys.Convert(4,0,0)==BarCommand.Home&&OverlayKeys.Convert(8,0,0)==BarCommand.Library,"bar fallback keys");
        var heldBar=new OverlayKeys();
        Assert(heldBar.Step(BarCommand.Left,0)==BarCommand.None&&heldBar.Step(BarCommand.Left,250)==BarCommand.Left&&heldBar.Step(BarCommand.Accept,350)==BarCommand.None,"held direction only until release");
        byte[] hidBar={0x30,0,0,0,0,0,0,8,128,0,8,128};
        int hb,hx,hy;
        SwitchBar133(hidBar,0,out hb,out hx,out hy);
        Assert(OverlayKeys.Convert(hb,hx,hy)==BarCommand.None,"switch neutral");
        for(int j=0;j<4;j++){
            hidBar[5]=(byte)(1<<j);
            SwitchBar133(hidBar,0,out hb,out hx,out hy);
            Assert(OverlayKeys.Convert(hb,hx,hy)==new[]{BarCommand.Down,BarCommand.Up,BarCommand.Right,BarCommand.Left}[j],"switch D pad");
            hidBar[5]=0;hidBar[3]=(byte)(1<<j);
            SwitchBar133(hidBar,0,out hb,out hx,out hy);
            Assert(hb==new[]{4,8,1,2}[j],"switch physical face position");
            hidBar[3]=0;
        }
        hidBar[7]=12;SwitchBar133(hidBar,0,out hb,out hx,out hy);
        Assert(OverlayKeys.Convert(hb,hx,hy)==BarCommand.Right,"left stick right");
        hidBar[7]=8;hidBar[11]=178;SwitchBar133(hidBar,0,out hb,out hx,out hy);
        Assert(OverlayKeys.Convert(hb,hx,hy)==BarCommand.Up,"right stick up");
        hidBar[10]=hidBar[11]=0;SwitchBar133(hidBar,0,out hb,out hx,out hy);
        Assert(OverlayKeys.Convert(hb,hx,hy)==BarCommand.None,"no phantom right stick");
        Assert(XboxMask133(BarCommand.Up)==1&&XboxMask133(BarCommand.Down)==2&&XboxMask133(BarCommand.Right)==8&&XboxMask133(BarCommand.Left)==4,"Game Bar native D-pad");
        Assert(XboxMask133(BarCommand.Home)==0&&XboxMask133(BarCommand.Library)==0&&XboxMask133(BarCommand.Accept)==4096,"reserve shortcuts");
        Assert(RecoverLibrary133(370,true,true)&&RecoverLibrary133(0,true,true),"after A and closing the overlay");
        Assert(DeckReturn133.Allowed(false,false,1280,720)&&!DeckReturn133.Allowed(true,false,1920,1080)&&!DeckReturn133.Allowed(false,true,1920,1080),"accessible return transition");
        using(var art=new System.Drawing.Bitmap(960,540))
        using(var g=System.Drawing.Graphics.FromImage(art)){
            DeckReturn133.Draw(g,960,540);
            Assert(art.GetPixel(480,270).ToArgb()!=art.GetPixel(0,0).ToArgb(),"render return transition");
            var preview=Environment.GetEnvironmentVariable("LUMA_TEST_RETURN133");
            if(!String.IsNullOrEmpty(preview)&&System.IO.Directory.Exists(preview))
                art.Save(System.IO.Path.Combine(preview,"return133.png"),System.Drawing.Imaging.ImageFormat.Png);
        }
        Assert(!RecoverLibrary133(40,false,true)&&!RecoverLibrary133(1810,true,true)&&!RecoverLibrary133(100,true,false),"handoff scope");
        Assert(FocusFallback133(BarCommand.Up,false)==BarCommand.Up&&FocusFallback133(BarCommand.Down,true)==BarCommand.FocusNext&&FocusFallback133(BarCommand.Up,true)==BarCommand.FocusPrevious,"right stick moves focus");
        string path=@"\\?\hid#vid_057e&pid_2009#7&abc&0&0000#{4d1e55b2-f16f-11cf-88cb-001111000030}";
        Assert(Collection65(path)==@"HID\VID_057E&PID_2009\7&ABC&0&0000","exact collection identity");
        Assert(Collection65(path.Replace("hid#","usb#"))==""&&Collection65("XInput#1")==""&&
            Collection65(path+"extra")==""&&Collection65(path.Replace("abc","a\"foo"))=="","reject non-HID or malformed path");
        Assert(GameCollection65(new[]{"HID_DEVICE_UP:0001_U:0004"})&&
            GameCollection65(new[]{"HID_DEVICE_SYSTEM_GAME","HID_DEVICE_UP:0001_U:0005"}),"game usage only");
        foreach(var item in new[]{"HID_DEVICE_SYSTEM_MOUSE","HID_DEVICE_SYSTEM_KEYBOARD","HID_DEVICE_SYSTEM_CONSUMER",
            "HID_DEVICE_UP:0001_U:0006","HID_DEVICE_UP:0001_U:0002","HID_DEVICE_UP:000C_U:0001"}){
            Assert(!GameCollection65(new[]{item,"HID_DEVICE_SYSTEM_GAME"}),"exclude mixed input "+item);
        }
        Assert(!GameCollection65(new[]{"HID_DEVICE",@"HID\VID_057E&PID_2009"}),"no model-only match");
        Assert(Family(1)=="generic"&&Family(2)=="xbox"&&Family(3)=="xbox"&&
            Family(5)=="ps"&&Family(6)=="ps"&&Family(7)=="switch"&&Family(10)=="switch","families");
        Assert(FromVirtualBus(@"ROOT\VIBESHINEVIRTUALGAMEPAD\001"),"feedback exclusion");
        string bad="ZZZZ";
        Assert(Tuning.Parse(null)==null&&Tuning.Parse("{")==null&&Tuning.Parse("{\"map\":\""+bad+"\"}")==null&&
            Tuning.Parse("{\"id\":\"hello\"}")==null&&Tuning.Parse("{\"game\":\"..\\\\abc\"}")==null,"invalid input");
        Assert(Tuning.Parse("{\"left\":99999999999999999}")==null,"no overflow");
        var parsed=Tuning.Parse("{\"id\":\"0123456789abcdef01234567\",\"map\":\"BAYX\",\"left\":125,\"deadL\":22,\"useGyro\":true,\"game\":\"Test App\",\"test\":639328570963620000}");
        Assert(parsed!=null&&parsed.test==639328570963620000&&parsed.game=="Test App"&&parsed.id.Length==24&&
            parsed.useGyro==true&&parsed.left==125&&parsed.right==100&&parsed.deadL==22,"desktop schema");
        var limit=Tuning.Parse("{\"left\":-500,\"deadL\":800,\"triggerR\":150,\"maxR\":0,\"gyro\":900,\"rumble\":-2}");
        Assert(limit.left==25&&limit.deadL==45&&limit.triggerR==90&&limit.maxR>=91&&limit.gyro==200&&limit.rumble==0,"limits");
        int x,y;
        Stick(32767,-32768,0,100,out x,out y);Assert(x==32767&&y==-32768,"neutral profile");
        Stick(3200,3200,20,100,out x,out y);Assert(x==0&&y==0,"circle dead zone");
        Stick(5000,5000,20,100,out x,out y);Assert(x>0&&x==y,"angle preserved outside dead zone");
        Stick(8192,-16384,0,150,out x,out y);Assert(x==12288&&y==-24576,"stick sensitivity");
        Stick(32000,31000,45,200,out x,out y);Assert(x==32767&&y==32767,"saturation");
        Assert(Trigger62(300,20,70)==0&&Trigger62(32767,20,70)==255&&Trigger62(16383,20,80)==127,"trigger range");
        int prev=-1;
        for(int i=0;i<=32767;i++){
            int t=Trigger62(i,20,80);
            if(t<prev||t>255||Trigger62(i,0,100)!=i*255/32767)throw new Exception("trigger monotonicity");
            prev=t;
        }
        Assert(prev==255,"32768 trigger values");
        Assert(Map61(1,"BAYX")==2&&Map61(2,"BAYX")==1&&Map61(4,"BAYX")==8&&Map61(8,"BAYX")==4,"Nintendo");
        Assert(ButtonMask(Map61(1,"ABXY"))==4096&&ButtonMask(Map61(8,"ABXY"))==32768,"Xbox pass-through");
        var gesture=new SquareGesture();
        gesture.Step(0,false,false);gesture.Step(10,true,false);gesture.Step(55,false,false);
        Assert(gesture.Step(490,false,false)==ActionKey.TaskView,"single");
        gesture.Step(510,true,false);gesture.Step(560,false,false);
        Assert(gesture.Step(600,true,false)==ActionKey.PreviousApp,"double");
        gesture.Step(610,false,false);gesture.Step(640,true,false);
        gesture.Step(1320,true,false);gesture.Step(1900,true,false);gesture.Step(2360,true,false);
        Assert(gesture.Step(2710,true,false)==ActionKey.Desktop,"long");
        bool serial;
        string a=DeviceKey("vendor","m1234","path1",out serial);
        Assert(a.Length==24&&serial&&a==DeviceKey("vendor","m1234","path2",out serial),"serial remains stable after changing port");
        string pathKey=DeviceKey("vendor","00:00:00:00","path1",out serial);
        Assert(!serial&&pathKey!=DeviceKey("vendor","","path2",out serial),"distinct receiver ports");
        pads.Add(17,new Pad{key=a});
        string alias;
        try{alias=DeviceKey("vendor","m1234","path2",out serial);}
        finally{pads.Remove(17);}
        Assert(!serial&&alias!=a&&DeviceKey("vendor","m1234","path2",out serial)==alias&&
            DeviceKey("vendor","m1234","path1",out serial)==a,"duplicate serial keeps receiver aliases after reverse-order reconnect");
        Assert(Enumerable.Range(1,8).Select(i=>XboxPad.Slot132(16,i,0)).Distinct().Count()==8,
            "simultaneous VHF workers prefer distinct slots");
        Assert(Enumerable.Range(0,16).Select(i=>XboxPad.Slot132(16,5,i)).Distinct().Count()==16,
            "a busy VHF slot does not prevent another free slot");
        long stamp=DateTime.UtcNow.Ticks;
        Assert(Fresh(stamp,0,stamp)&&!Fresh(stamp,stamp,stamp)&&!Fresh(stamp,0,stamp+70000000),"replay and age");
    }

    static void OutputRoutes()
    {
        Assert(NintendoUsage100(new[]{"HID_DEVICE_SYSTEM_GAME","HID_DEVICE_UP:0001_U:0005"},new string[0]),"Windows USBIP hardware ID");
        Assert(NintendoUsage100(new string[0],new[]{"HID_DEVICE_UP:0001_U:0005"}),"Windows USBIP compatible ID");
        Assert(!NintendoUsage100(new[]{"HID_DEVICE_SYSTEM_GAME"},new[]{"HID_DEVICE_UP:0001_U:0006"}),"Never mix keyboard and gamepad");
        NintendoRoutes81();
        Assert(Marshal.SizeOf(typeof(Xusb))==12&&Marshal.SizeOf(typeof(Ds4))==63,"native report lengths");
        Assert(Marshal.OffsetOf(typeof(Ds4),"gx").ToInt32()==12&&Marshal.OffsetOf(typeof(Ds4),"timestamp").ToInt32()==9&&
            Marshal.OffsetOf(typeof(Ds4),"touches").ToInt32()==32,"packed DS4 ABI");
        var idle=ToDs4(new InputFrame(),0,0);
        Assert(idle.keys==8&&idle.lx==128&&idle.ry==128&&idle.gx==0&&idle.lt==0,"neutral overlay");
        var input=new InputFrame{buttons=new Output{keys=0x1000|0x200|0x20|9,lx=32767,ly=-32768,rx=-32768,ry=32767,l=255,r=121},
            motion=true,gx=Math.PI/2,gy=-Math.PI,gz=1000,accel=true,ay=9.80665};
        var ps=ToDs4(input,16000,13);
        Assert(ps.lx==255&&ps.ly==255&&ps.rx==0&&ps.ry==0&&ps.lt==255&&ps.rt==121,"DS4 axes");
        Assert(ps.keys==0x1e21&&ps.timestamp==3000&&ps.special==52,"DS4 shoulders triggers dpad face and clock");
        Assert(ps.gx==1440&&ps.gy==-2880&&ps.gz==32767&&ps.ay==8192,"DS4 sensor units");
        var xb=ToXbox(input.buttons);
        Assert(xb.keys==input.buttons.keys&&xb.ly==-32768&&xb.ry==32767&&xb.r==121,"XUSB axes");
        int[] arrows={1,9,8,10,2,6,4,5,0};
        for(int i=0;i<arrows.Length;i++)Assert(Hat(arrows[i])==i,"hat "+i);
        int[] faces={32,64,16,128};
        for(int i=0;i<4;i++){
            var p=ToDs4(new InputFrame{buttons=new Output{keys=ButtonMask(1<<i)}},0,0);
            Assert(p.keys==8+faces[i],"PlayStation face "+i);
        }
        Assert(XboxPad.Milli(Math.PI/2,180000/Math.PI)==90000&&XboxPad.Milli(-9.80665,1000)==-9807,"VHF motion units");
        Assert(Tuning.Parse("{\"output\":\"ds3\"}")==null&&Tuning.Parse("{\"output\":\"native\"}").output=="switch","output validation");
        foreach(var mode in new[]{"ps","xbox","switch","auto"}){
            foreach(bool shared in new[]{true,false}){
                var request=new Tuning{output=mode,allowShared=shared};
                Assert(DesiredOutput(request,true,false,false)=="xbox","Xbox foreground override");
                Assert(DesiredOutput(request,true,true,false)=="switch","physical Xbox stays native");
                Assert(DesiredOutput(request,false,false,false)==mode,"restore requested mode on focus loss");
                Assert(DesiredOutput(request,false,false,true)==(mode=="auto"?"xbox":mode),"automatic per game override");
                Assert(request.output==mode,"saved mode never overwritten");
            }
        }
        Assert(FromVirtualBus(@"ROOT\VIGEMBUS\0000"),"no virtual feedback loop");
        Assert(!NativeBus.Verified("not-a-client.dll"),"missing DLL");
    }

    static void NintendoRoutes81()
    {
        Assert(Family(10)=="switch"&&Family(11)!="switch","GameCube is not a Switch Pro");
        Assert(FromVirtualBus(@"ROOT\USBIP_WIN2\UDE"),"ignore USB/IP virtual targets");
        Assert(Tuning.Parse("{\"output\":\"ns2pro\"}").output=="ns2pro","new output is explicit");
        var wire=new byte[24];
        NintendoPacket81(new InputFrame(),wire);
        Assert(BitConverter.ToInt32(wire,0)==0&&BitConverter.ToUInt16(wire,4)==2048&&
            BitConverter.ToUInt16(wire,10)==2048&&BitConverter.ToInt16(wire,22)==0,"neutral Switch 2 packet");
        var input=new InputFrame{buttons=new Output{keys=0x1002,lx=-32768,ly=32767,rx=0,ry=-32768,l=255,r=29},
            motion=true,gx=3.48,gy=34.8,gz=-34.8,accel=true,ay=9.80665};
        NintendoPacket81(input,wire);
        Assert(BitConverter.ToInt32(wire,0)==0x2102&&BitConverter.ToUInt16(wire,4)==0&&
               BitConverter.ToUInt16(wire,6)==4095&&BitConverter.ToUInt16(wire,8)==2048&&
               BitConverter.ToUInt16(wire,10)==0,"Nintendo buttons and sticks");
        Assert(BitConverter.ToInt16(wire,16)==4096&&BitConverter.ToInt16(wire,18)==3277&&
               BitConverter.ToInt16(wire,20)==32767&&BitConverter.ToInt16(wire,22)==32767,"SI to raw Switch sensor coordinates");
        var legends=new[]{1,2,4,8};
        for(int n=0;n<4;n++){
            NintendoPacket81(new InputFrame{buttons=new Output{keys=ButtonMask(Map61(1<<n,"BAYX"))}},wire);
            Assert(wire[0]==legends[n],"Nintendo face "+n);
        }
        var feedback=new byte[34];
        feedback[0]=0x51;feedback[32]=2;
        Assert(NintendoFeedback81(feedback)==-1,"LED updates do not change rumble");
        feedback[32]=1;
        Assert(NintendoFeedback81(feedback)==0,"motor stop");
        feedback[5]=56;
        Assert(NintendoFeedback81(feedback)==126,"SDL rumble amplitude");
        var log=new System.Collections.Generic.List<string>();
        string reply="";
        const string ping="{\"server\":\"VIIPER\",\"version\":\"v0.10.0\"}";
        bool found=false,removed=false;
        using(var provider=new NintendoBus81(()=>false)){
            provider.present=(suffix,verify)=>verify?found&&suffix=="A1":suffix=="A0";
            provider.request=command=>{
                log.Add(command);
                if(command=="ping")return ping;
                if(command=="bus/create")return "{\"busId\":4}";
                if(command.StartsWith("bus/4/add ")){
                    reply="{\"busId\":4,\"devId\":\"8\","+command.Substring(command.IndexOf('{')+1);
                    return reply;
                }
                if(command=="bus/4/list")return "{\"devices\":["+(removed?"":reply)+"]}";
                if(command=="bus/4/remove 8")removed=true;
                return "{}";
            };
            Assert(provider.Create()&&!provider.Enumerated(),"positive API response alone cannot attest a device");
            found=true;
            Assert(provider.Enumerated(),"Windows must identify the reserved slot and virtual parent");
        }
        Assert(removed&&log.Last()=="bus/remove 4","clean up own session only");
        using(var provider=new NintendoBus81(()=>false)){
            provider.present=(slot,verify)=>false;
            provider.request=command=>{
                if(command=="ping")return ping;
                if(command=="bus/create")return "{\"busId\":7}";
                if(command.StartsWith("bus/7/add "))return "{\"busId\":7,\"devId\":3,"+command.Substring(command.IndexOf('{')+1);
                if(command=="bus/7/list")return "{\"devices\":[{\"busId\":7,\"devId\":3,\"type\":\"ns2pro\",\"deviceSpecific\":{\"serial_number\":\"different\"}}]}";
                log.Add(command);return "{}";
            };
            Assert(provider.Create(),"independent session");
        }
        Assert(log.Last()=="bus/remove 4","do not remove a reused device or occupied bus");
        using(var provider=new NintendoBus81(()=>false)){
            provider.present=(slot,verify)=>false;
            provider.request=command=>command=="ping"?ping:"{\"busId\":\"1/remove 5\"}";
            bool rejected=false;
            try{provider.Create();}catch(System.IO.InvalidDataException){rejected=true;}
            Assert(rejected,"reject malformed identifiers");
        }
        using(var provider=new NintendoBus81(()=>false)){
            provider.request=command=>{
                if(command!="ping")throw new Exception("No bus command expected");
                return "{\"server\":\"VIIPER\",\"version\":\"v0.9.0\"}";
            };
            Assert(!provider.Create(),"no USB routes for an unknown protocol version");
        }
    }

    // In-memory transport, but real worker threads and SDL hardware abstraction.
    // Nothing in this test opens a bus or publishes input to Windows.
    sealed class TestSink : IBus
    {
        public static int active;
        public volatile int keys,axis,trigger;
        bool sony;
        public bool Connect(bool ps){sony=ps;System.Threading.Interlocked.Increment(ref active);return true;}
        public void Dispose(){System.Threading.Interlocked.Decrement(ref active);}
        public int Feedback(){return -1;}
        public string Provider {get{return "memory";}}
        public bool MotionSupported {get{return sony;}}
        public bool Send(InputFrame frame){axis=frame.buttons.lx;keys=frame.buttons.keys;trigger=frame.buttons.r;return true;}
    }

    static void Until(Func<bool> success,string message)
    {
        long end=clock.ElapsedMilliseconds+2000;
        while(clock.ElapsedMilliseconds<end){
            SDL_UpdateGamepads();
            foreach(var pad in pads.Values)pad.Sample(pad.TuningFor());
            OutputTick(clock.ElapsedMilliseconds);
            if(success()){Assert(true,message);return;}
            System.Threading.Thread.Sleep(5);
        }
        throw new Exception("Timeout "+message+" "+StateJson());
    }

    static void Multiplayer(Pad first,Pad second,Pad xboxDevice,Pad sonyDevice)
    {
        string firstId=first.key;
        var config=new Tuning{id=firstId,allowShared=true,output="ps",devices=pads.Values.Select(
            p=>new Tuning{id=p.key,output="ps",map=p==second?"BAYX":"ABXY",left=p==second?50:125}).ToArray()};
        var parsed=Tuning.Parse(serializer.Serialize(config));
        Assert(parsed!=null&&parsed.devices.Length==5&&parsed.devices.All(t=>t.allowShared),"per-device schema");
        var duplicate=new Tuning{devices=new[]{config.devices[0],config.devices[0]}};
        Assert(Tuning.Parse(serializer.Serialize(duplicate))==null,"reject repeated device");
        var tooMany=Enumerable.Range(0,17).Select(i=>new Tuning{id=i.ToString("x24")}).ToArray();
        Assert(Tuning.Parse(serializer.Serialize(new Tuning{devices=tooMany}))==null,"reject too many");
        Assert(Tuning.Parse(serializer.Serialize(new Tuning{devices=tooMany.Take(16).ToArray()}))!=null,"support 16 rows");
        Assert(Tuning.Parse(serializer.Serialize(new Tuning{devices=new[]{config}}))==null,"reject recursive settings");
        var busFactory=makeBus;
        var nintendoFactory=makeNintendo81;
        var outputs=new System.Collections.Generic.List<TestSink>();
        makeBus=delegate{var sink=new TestSink();outputs.Add(sink);return sink;};
        string[] requested=new string[0],confirmed=new string[0];
        bool canRead=true,closed=false,appActive=true;
        lumaActive65=()=>appActive;
        submitFilter65=ids=>requested=ids;
        filterHidden65=id=>confirmed.Contains(id);
        filterPlaynite65=()=>canRead;
        closeFilter65=()=>closed=true;
        try{
            settings=parsed;
            xboxDevice.family="xbox";sonyDevice.family="ps";
            first.collection65="private-A";
            second.collection65="private-B";
            xboxDevice.collection65="private-C";
            sonyDevice.collection65="private-D";
            SelectDevice(first);
            busPresent=true;
            var a=SDL_GetGamepadJoystick(first.dev);
            var b=SDL_GetGamepadJoystick(second.dev);
            SDL_SetJoystickVirtualButton(a,0,0);
            SDL_SetJoystickVirtualButton(b,0,0);
            foreach(var pad in pads.Values){
                var stick=SDL_GetGamepadJoystick(pad.dev);
                SDL_SetJoystickVirtualAxis(stick,4,-32768);
                SDL_SetJoystickVirtualAxis(stick,5,-32768);
            }
            SDL_SetJoystickVirtualAxis(a,0,8192);
            SDL_SetJoystickVirtualAxis(b,0,8192);
            Until(()=>pads.Values.Count(p=>p.Live)==3&&TestSink.active==3,"one DS4 per identifiable non-PS device");
            var ambiguous=pads.Values.Single(p=>p.collection65=="");
            Assert(!ambiguous.Live&&ambiguous.currentStatus=="fallback","unknown HID keeps physical input");
            Until(()=>requested.SequenceEqual(new[]{"private-A","private-B","private-C"}),"submit physical devices with ready outputs only");
            Assert(first.currentStatus=="waiting"&&!first.hidden65&&first.isNeutral&&outputs.All(p=>p.keys==0&&p.axis==0),"unverified physical collection stays neutral");
            confirmed=requested;
            Until(()=>first.currentStatus=="ready"&&second.hidden65&&xboxDevice.hidden65,"acknowledge complete group");
            Assert(first.hasDown81&&second.hasDown81&&first.session81!=second.session81,"D-pad and device sessions");
            SDL_SetJoystickVirtualButton(a,12,1);
            Until(()=>first.downEdges81==1&&first.worker.sentEdges81==1&&first.down81,"one physical edge and one accepted D-pad report");
            for(int i=0;i<5;i++){first.Sample(first.TuningFor());OutputTick(clock.ElapsedMilliseconds);}
            Assert(first.downEdges81==1&&first.worker.sentEdges81==1&&second.downEdges81==0,"held button is not a second press");
            SDL_SetJoystickVirtualButton(a,12,0);
            Until(()=>!first.down81&&outputs.All(t=>t.keys==0),"release before repeating a guided tap");
            SDL_SetJoystickVirtualButton(a,12,1);
            Until(()=>first.downEdges81==2&&first.worker.sentEdges81==2,"a second tap is distinct");
            SDL_SetJoystickVirtualButton(a,12,0);
            Until(()=>!first.down81&&outputs.All(t=>t.keys==0),"neutral report confirmed");
            Assert(!StateJson().Contains("private-")&&StateJson().Contains("\"compatibleHide\":true")&&
                StateJson().Contains("\"hidden\":true"),"hide status without paths");
            playnite=true;
            Until(()=>first.isNeutral&&second.isNeutral&&xboxDevice.isNeutral,"authorized Playnite keeps physical input");
            canRead=false;
            Until(()=>!first.isNeutral&&!second.isNeutral&&!xboxDevice.isNeutral,"unprivileged Playnite gets virtual input");
            playnite=false;overlay=true;
            Until(()=>!first.isNeutral&&!second.isNeutral,"overlay uses hidden players' virtual inputs");
            overlay=false;confirmed=new string[0];
            Until(()=>first.currentStatus=="waiting"&&first.isNeutral&&second.isNeutral&&outputs.All(p=>p.keys==0&&p.axis==0),"neutralize on protection loss");
            Assert(!sonyDevice.Live&&first.Live&&second.Live&&xboxDevice.Live,"no cloned physical PS");
            Assert(first.buttonMap=="ABXY"&&second.buttonMap=="BAYX","calibration per player");
            SDL_SetJoystickVirtualButton(a,0,1);
            SDL_SetJoystickVirtualButton(b,0,1);
            confirmed=requested;
            Until(()=>first.currentStatus=="release"&&second.currentStatus=="release"&&outputs.All(p=>p.keys==0),"do not replay held button when protection resumes");
            SDL_SetJoystickVirtualButton(a,0,0);
            SDL_SetJoystickVirtualButton(b,0,0);
            Until(()=>first.currentStatus=="ready"&&second.currentStatus=="ready","rearm after release");
            SDL_SetJoystickVirtualButton(a,0,1);
            SDL_SetJoystickVirtualButton(b,0,1);
            Until(()=>outputs.Count(p=>p.keys==4096&&p.axis==10240)==1&&
                outputs.Count(p=>p.keys==8192&&p.axis==4096)==1,"independent simultaneous reports");
            Assert(StateJson().Split(new[]{"\"provider\":\"memory\""},StringSplitOptions.None).Length==5,
                "selected plus three active providers in telemetry");
            var source=first.worker;
            var next=second.worker;
            SelectDevice(second);
            OutputTick(clock.ElapsedMilliseconds);
            Assert(first.worker==source&&second.worker==next&&outputs.Count==3,"selection preserves other players");
            overlay=true;confirmed=new string[0];
            Until(()=>outputs.All(p=>p.keys==0&&p.axis==0),"neutralize every unverified player during overlay");
            SDL_SetJoystickVirtualButton(a,0,0);
            SDL_SetJoystickVirtualButton(b,0,0);
            overlay=false;xboxForced=true;
            Until(()=>pads.Values.Count(p=>p.Live&&p.worker.kind=="xbox")==3&&TestSink.active==3,
                "Xbox prioritizes every player");
            Until(()=>requested.SequenceEqual(new[]{"private-A","private-B","private-D"}),"exclude physical Xbox on forced Xbox");
            Assert(!xboxDevice.Live&&sonyDevice.Live&&settings.devices.All(t=>t.output=="ps"),"Xbox original and saved modes");
            xboxForced=false;
            Until(()=>pads.Values.Count(p=>p.Live&&p.worker.kind=="ps")==3&&TestSink.active==3,"restore all modes");
            var old=second.worker;
            first.ReleaseTarget();
            pads.Remove(first.id);
            try{
                SelectDevice(Choose(settings.id)??Choose(""));
                Until(()=>TestSink.active==2&&retiring.Count==0,"detach only the sleeping player");
                Assert(requested.SequenceEqual(new[]{"private-B","private-C"}),"drop one sleeping player's filter");
                Assert(second.worker==old&&second.Live,"remaining players keep their worker");
            }finally{pads.Add(first.id,first);}
            Until(()=>TestSink.active==3&&first.Live,"reattach one player");
            Until(()=>requested.Length==3,"rejoin filter");
            confirmed=requested;
            Until(()=>first.currentStatus=="ready","restored physical filter");
            confirmed=requested.Where(id=>id!="private-A").ToArray();
            Until(()=>first.currentStatus=="waiting"&&second.currentStatus=="ready","one missing acknowledgement");
            OutputTick(clock.ElapsedMilliseconds+VerifyTimeout68+1);
            Until(()=>first.currentStatus=="fallback"&&!first.Live&&TestSink.active==2&&requested.Length==2,"timeout returns only that player to the physical route");
            Assert(second.worker==old&&second.Live&&second.currentStatus=="ready","isolated players stay active");
            int before=outputs.Count;
            for(int i=0;i<12;i++)OutputTick(clock.ElapsedMilliseconds);
            Assert(outputs.Count==before,"no fallback reconnect loop");
            foreach(var p in settings.devices)p.output="switch";
            Until(()=>TestSink.active==0&&pads.Values.All(p=>p.currentOutput=="switch"),"native devices only");
            Assert(requested.Length==0&&second.currentStatus=="waiting","wait for native access before reporting ready");
            confirmed=requested;
            Until(()=>second.currentStatus=="ready"&&!second.hidden65&&first.currentStatus=="ready","native input restored");
            xboxForced=true;
            Until(()=>TestSink.active==3&&requested.Length==3,"forced Xbox before app closes");
            appActive=false;
            Until(()=>TestSink.active==0&&requested.Length==0&&!AnyVirtual(),"stop emulation when Luma exits");
            Assert(first.currentOutput=="switch"&&settings.devices.All(p=>p.output=="switch"),"native mode while Luma sleeps");
            appActive=true;
            Until(()=>TestSink.active==3&&requested.Length==3,"resume emulation when Luma returns");
            for(int n=0;n<6;n++){
                xboxForced=n%2==0;
                OutputTick(clock.ElapsedMilliseconds);
            }
            Until(()=>TestSink.active==0&&!AnyVirtual(),"rapid focus updates leave no duplicate targets");
            makeNintendo81=cancel=>new TestSink();
            foreach(var item in settings.devices)item.output="ns2pro";
            settings.exclusive=false;confirmed=new string[0];
            Until(()=>xboxDevice.currentStatus=="fallback"&&TestSink.active==0,"no Switch 2 output without isolation consent");
            foreach(var item in settings.devices)item.output="switch";
            OutputTick(clock.ElapsedMilliseconds);
            settings.exclusive=true;busPresent=false;
            foreach(var item in settings.devices)item.output="ns2pro";
            Until(()=>TestSink.active==2&&requested.SequenceEqual(new[]{"private-C","private-D"}),"virtualize only identified non-Switch controllers");
            Assert(!first.Live&&!second.Live&&xboxDevice.isNeutral&&sonyDevice.isNeutral,"Switch stays physical and unverified targets neutral");
            confirmed=requested;
            Until(()=>xboxDevice.currentStatus=="ready"&&sonyDevice.currentStatus=="ready"&&xboxDevice.currentOutput=="ns2pro","two independent Switch 2 routes");
            busPresent=true;xboxForced=true;
            Until(()=>TestSink.active==3&&requested.SequenceEqual(new[]{"private-A","private-B","private-D"})&&
                pads.Values.All(p=>!p.Live||p.worker.kind=="xbox"),"Xbox overrides Switch 2 without overlap");
            xboxForced=false;
            Until(()=>TestSink.active==2&&requested.SequenceEqual(new[]{"private-C","private-D"})&&
                sonyDevice.currentOutput=="ns2pro"&&!first.Live,"restore Nintendo routes after Xbox");
            foreach(var item in settings.devices)item.output="switch";
            Until(()=>TestSink.active==0&&!AnyVirtual(),"remove Nintendo output before fallback");
            makeNintendo81=cancel=>new Unavailable81();
            confirmed=new string[0];
            foreach(var item in settings.devices)item.output="ns2pro";
            Until(()=>xboxDevice.currentStatus=="fallback"&&sonyDevice.currentStatus=="fallback"&&
                !AnyVirtual()&&requested.Length==0,"missing VIIPER keeps original devices visible");
        }finally{
            makeNintendo81=nintendoFactory;
            CloseFilter65();
            CloseVirtual();
            makeBus=busFactory;busPresent=overlay=xboxForced=false;
            SelectDevice(null);settings=defaults;
        }
        Assert(closed&&requested.Length==0,"restore on exit");
    }
    sealed class Unavailable81:IBus
    {
        public bool Connect(bool ps){return false;}
        public void Dispose(){}
        public int Feedback(){return -1;}
        public string Provider {get{return "none";}}
        public bool MotionSupported {get{return false;}}
        public bool Send(InputFrame frame){return false;}
    }

    // Same VID/PID, same mapping and simultaneous activity. Each real SDL
    // instance talks to its own in-memory output. Never open a Windows bus.
    static void EightPlayers132()
    {
        Assert(SDL_Init(0x2000)!=0,"eight-player SDL initialization");
        var factory=makeBus;
        var outputs=new System.Collections.Generic.List<TestSink>();
        var players=new Pad[8];
        var sticks=new IntPtr[8];
        var requested=new string[0];
        makeBus=()=>{var sink=new TestSink();outputs.Add(sink);return sink;};
        Array.Clear(previousPlayers132,0,previousPlayers132.Length);
        submitFilter65=ids=>requested=ids;
        filterHidden65=id=>requested.Contains(id);
        lumaActive65=()=>true;
        busPresent=true;
        try{
            for(int i=0;i<8;i++){
                uint id=Attach(0x057e,0x2009,false);
                var p=players[i]=OpenPad(id);
                pads.Add(id,p);
                p.collection65="fixture"+i;
                sticks[i]=SDL_GetGamepadJoystick(p.dev);
                SDL_SetJoystickVirtualAxis(sticks[i],4,-32768);
                SDL_SetJoystickVirtualAxis(sticks[i],5,-32768);
            }
            settings=new Tuning{exclusive=true,output="xbox",map="ABXY",
                devices=players.Select(p=>new Tuning{id=p.key,output="xbox",map="ABXY"}).ToArray()};
            SelectDevice(players[7]);
            CheckHome150(players,sticks);
            Until(()=>requested.Length==8&&players.All(p=>p.Live&&p.currentStatus=="ready"&&!p.isNeutral),
                "eight active, isolated players with a common mapping");
            Assert(players.Select(p=>p.key).Distinct().Count()==8&&players.Select(p=>p.worker.session81).Distinct().Count()==8,
                "eight physical identities and separate virtual sessions");
            Assert(players.Select(p=>p.player132).SequenceEqual(Enumerable.Range(1,8))&&
                players.Take(4).All(p=>p.currentOutput=="xbox")&&players.Skip(4).All(p=>p.currentOutput=="ps"),
                "first four Xbox, then four independent HID controllers");
            string json=StateJson();
            Assert(json.IndexOf("\"player132\":1",StringComparison.Ordinal)<json.IndexOf("\"player132\":8",StringComparison.Ordinal)&&
                !json.Contains("fixture"),"selection does not reorder or expose HID identifiers");
            var routes=players.Select(p=>p.worker).ToArray();
            panels154.Update(clock.ElapsedMilliseconds,true,true);
            try{
                SDL_SetJoystickVirtualAxis(sticks[4],0,26666);
                SDL_SetJoystickVirtualAxis(sticks[2],5,32767);
                SDL_SetJoystickVirtualButton(sticks[0],1,1);
                SDL_SetJoystickVirtualButton(sticks[1],13,1);
                Until(()=>players.All(p=>p.isNeutral)&&players[0].menu152==2&&players[1].menu152==64&&
                    players[4].menu152==128&&players[2].rtOut==255&&outputs.All(s=>s.keys==0&&s.axis==0&&s.trigger==0),
                    "panel sees physical B, D-pad and stick while all eight virtual players are silent");
                Assert(players.Select(p=>p.worker).SequenceEqual(routes)&&requested.Length==8&&
                    StateJson().Contains("\"menu152\":128"),"panel keeps filters, sessions and physical menu telemetry intact");
            }finally{panels154.Update(clock.ElapsedMilliseconds,false,false);}
            Until(()=>!players[7].isNeutral&&players[0].isNeutral&&players[1].isNeutral&&
                players[2].isNeutral&&players[4].isNeutral,"only held controls wait to re-arm on exit");
            SDL_SetJoystickVirtualAxis(sticks[4],0,0);
            SDL_SetJoystickVirtualAxis(sticks[2],5,-32768);
            SDL_SetJoystickVirtualButton(sticks[0],1,0);
            SDL_SetJoystickVirtualButton(sticks[1],13,0);
            Until(()=>players.All(p=>!p.isNeutral),"eight independent players resume on release");
            SDL_SetJoystickVirtualAxis(sticks[2],5,32767);
            Until(()=>outputs[2].trigger==255,"trigger active after closing Luma");
            SDL_SetJoystickVirtualAxis(sticks[2],5,-32768);
            Until(()=>outputs[2].trigger==0,"trigger released after closing Luma");
            int pressed=players[6].accept152;
            SDL_SetJoystickVirtualButton(sticks[6],0,1);
            Until(()=>players[6].accept152==pressed+1,"only J7 confirms with A");
            SDL_SetJoystickVirtualButton(sticks[6],0,0);
            Until(()=>players[6].menu152==0,"J7 releases A");
            int stamp152=players[6].sequence152;
            SDL_SetJoystickVirtualButton(sticks[6],6,1);
            Until(()=>players[6].sequence152==stamp152+1&&players[6].press152==1024,"J7 Start edge");
            SDL_SetJoystickVirtualButton(sticks[6],6,0);
            Until(()=>players[6].menu152==0&&players[6].accept152==pressed+1,"A was acknowledged once through the whole gesture");
            for(int i=0;i<8;i++){
                SDL_SetJoystickVirtualAxis(sticks[i],0,(short)(2048*(i+1)));
                for(int bit=0;bit<4;bit++)
                    SDL_SetJoystickVirtualButton(sticks[i],bit,(byte)(((i+1)>>bit)&1));
            }
            Until(()=>outputs.Count==8&&Enumerable.Range(0,8).All(i=>outputs[i].keys==ButtonMask(i+1)&&
                outputs[i].axis==2048*(i+1)),"eight distinct simultaneous button and axis reports");
            SelectDevice(players[2]);
            SDL_SetJoystickVirtualButton(sticks[5],12,1);
            Until(()=>players[5].worker.sentEdges81==1,"one D-pad transition reaches its own sink");
            Assert(players.Select(p=>p.worker).SequenceEqual(routes)&&players.Sum(p=>p.worker.sentEdges81)==1&&
                players.All(p=>p.buttonMap=="ABXY"),"changing editor keeps eight independent routes and mappings");
            SDL_SetJoystickVirtualButton(sticks[5],12,0);
            for(int i=0;i<8;i++)for(int bit=0;bit<4;bit++)SDL_SetJoystickVirtualButton(sticks[i],bit,0);
            Until(()=>outputs.All(s=>s.keys==0),"independent releases");
            faceMap=settings.map="BAYX";
            foreach(var row in settings.devices)row.map="";
            settings.devices[2].map="ABXY";
            Until(()=>players.All(p=>p.buttonMap==(p==players[2]?"ABXY":"BAYX")),
                "common fallback layout on all eight seats except the explicitly calibrated row");
            SelectDevice(players[6]);
            for(int i=0;i<8;i++)SDL_SetJoystickVirtualButton(sticks[i],0,1);
            Until(()=>Enumerable.Range(0,8).All(i=>outputs[i].keys==(i==2?4096:8192)),
                "selecting another player preserves common mapping on Xbox and HID reports");
            for(int i=0;i<8;i++)SDL_SetJoystickVirtualButton(sticks[i],0,0);
            Until(()=>outputs.All(s=>s.keys==0),"release after team profile test");
            players[0].ReleaseTarget();
            pads.Remove(players[0].id);
            try{
                Until(()=>TestSink.active==7&&retiring.Count==0&&requested.Length==7,"single player sleep");
                Assert(players.Skip(1).Select(p=>p.worker).SequenceEqual(routes.Skip(1))&&
                    Player132(players[0].key)==1,"sleep preserves seven live slots and reserves the returning player's number");
            }finally{pads.Add(players[0].id,players[0]);}
            Until(()=>TestSink.active==8&&players[0].currentStatus=="ready"&&players[0].Live,"one player rejoins");
            xboxForced=true;
            Until(()=>players.All(p=>p.Live&&p.currentOutput=="xbox"),"forced Xbox keeps XInput family");
            xboxForced=false;
            Until(()=>players.Skip(4).All(p=>p.Live&&p.currentOutput=="ps"),"HID extras after leaving Xbox");
            foreach(var row in settings.devices)row.output="switch";
            Until(()=>!AnyVirtual()&&requested.Length==0&&players.All(p=>p.currentOutput=="switch"),
                "eight native Switch controllers with zero synthetic duplicates");
        }finally{
            SelectDevice(null);
            CloseFilter65();
            CloseVirtual();
            makeBus=factory;settings=defaults;busPresent=xboxForced=false;faceMap="ABXY";
            foreach(var p in pads.Values){SDL_CloseGamepad(p.dev);SDL_DetachVirtualJoystick(p.id);}
            pads.Clear();
            SDL_Quit();
        }
    }

    static void VirtualSDL()
    {
        SDL_SetHint("SDL_JOYSTICK_HIDAPI","0");
        SDL_SetHint("SDL_JOYSTICK_RAWINPUT","0");
        SDL_SetHint("SDL_XINPUT_ENABLED","0");
        Assert(SDL_Init(0x2000)!=0,"SDL initialization");
        try{
            var a=Attach(0x057e,0x2009,true);
            var b=Attach(0x057e,0x2009,false);
            var c=Attach(0x1100,0x6600,false);
            var d=Attach(0x045e,0x02ea,false);
            var e=Attach(0x054c,0x0ce6,false);
            foreach(uint index in new uint[]{a,b,c,d,e}){
                var p=OpenPad(index);
                Assert(p!=null,"open virtual controller");
                pads.Add(index,p);
            }
            var primary=pads[a];
            var child=pads[c];
            Assert(pads.Count==5&&pads.Values.Select(p=>p.key).Distinct().Count()==5,"no duplicates");
            Assert(primary.guid.Length==32&&primary.manba&&primary.family=="switch"&&primary.left&&primary.right&&primary.hasLt&&primary.hasRt,"capabilities");
            Assert(primary.rumble&&!child.rumble&&primary.hasSensor&&!child.hasSensor,"real rumble and sensor flags");
            Assert(Choose("")==primary&&Choose(child.key)==child&&Choose("absent")==null,"selection");
            SelectDevice(primary);
            Assert(selected==primary&&primary.sensor&&!child.sensor,"one active sensor");
            var js=SDL_GetGamepadJoystick(primary.dev);
            Assert(SDL_SetJoystickVirtualAxis(js,0,8192)!=0&&SDL_SetJoystickVirtualAxis(js,1,-8192)!=0&&
                SDL_SetJoystickVirtualAxis(js,2,220)!=0&&SDL_SetJoystickVirtualAxis(js,4,0)!=0&&SDL_SetJoystickVirtualAxis(js,5,32767)!=0,"axes in");
            Assert(SDL_SetJoystickVirtualButton(js,0,1)!=0,"button in");
            SDL_UpdateGamepads();
            settings=new Tuning{left=200,deadR=20,triggerL=30,maxL=70,rumble=50,id=primary.key,game="Game"};
            primary.Sample(settings);
            Assert(primary.bits==1&&primary.axOut==16384&&primary.ayOut==-16384&&primary.cxOut==0,"axes in bridge");
            Assert(primary.ltOut>=126&&primary.ltOut<=128&&primary.rtOut==255,"trigger output");
            var gameFrame=primary.VirtualFrame(false,70);
            Assert(gameFrame.buttons.keys==4096&&gameFrame.buttons.lx==16384&&gameFrame.buttons.r==255,"SDL to virtual button and axes");
            var gameReport=ToDs4(gameFrame,70000,1);
            Assert((gameReport.keys&32)!=0&&gameReport.lx==192&&gameReport.rt==255,"SDL to DS4");
            Assert(!StateJson().Contains("interfacePath"),"no raw device path");
            var report=primary.Report(primary.bits,"BAYX");
            Assert(report.keys==8192&&report.lx==16384&&report.ly==16384&&report.r==255&&report.rx==0,"translated outgoing report");
            Assert(GyroGame("Game")&&!GyroGame("explorer"),"gyro only in game");
            Assert(SDL_SendJoystickVirtualSensorData(js,2,1000000,new float[]{0.5f,-0.7f,0.0f},3)!=0,"gyro in");
            SDL_UpdateGamepads();
            Assert(SDL_GetGamepadSensorData(primary.dev,2,primary.data,3)!=0&&Math.Abs(primary.data[0]-0.5)<0.01,"sensor sample");
            settings.test=DateTime.UtcNow.Ticks;
            settings.center=settings.test;
            Requests(100);
            Assert(rumbleResult&&strength==32767&&pulses==1&&tested==settings.test,"rumble feedback");
            Requests(110);
            Assert(pulses==1,"no rumble replay");
            for(int i=0;i<30;i++)primary.Measure(0.01,0.01,0.01);
            primary.Measure(0.8,0.7,0.6);
            Assert(primary.samples==0&&primary.pendingCenter!=0,"motion resets calibration");
            for(int i=0;i<60;i++)primary.Measure(0.01,0.02,0.015);
            Assert(centerResult&&centered==settings.center&&Math.Abs(primary.by-0.02)<0.00001&&primary.stable==60,"stationary calibration");
            primary.Measure(0.51,-0.48,0);
            Assert(primary.rawGx==29&&primary.rawGy==-29,"degrees per second");
            int dx,dy;
            primary.GyroStep(new Tuning(),0.51,-0.48,0.02,out dx,out dy);
            Assert(dx==6&&dy==-6,"gyro response");
            primary.rx=primary.ry=0;
            primary.GyroStep(new Tuning{gyro=200,invertX=true,invertY=true},0.51,-0.48,0.02,out dx,out dy);
            Assert(dx==-12&&dy==12,"gyro gain and inversion");
            stateMap=MemoryMappedFile.CreateNew(null,32768);
            stateView=stateMap.CreateViewAccessor(0,32768);
            Publish(150);
            var bytes=new byte[stateView.ReadInt32(8)];stateView.ReadArray(12,bytes,0,bytes.Length);
            string json=Encoding.UTF8.GetString(bytes);
            Assert(stateView.ReadInt64(0)>0&&json.Contains("\"centerOk\":true")&&json.Contains("\"id\":\""+primary.key+"\"")&&
                json.Contains("\"tx\":50")&&json.Contains("\"lx\":25")&&!json.Contains("path"),"memory protocol");
            settings.center=DateTime.UtcNow.Ticks;
            Requests(200);
            Requests(4450);
            Assert(!centerResult&&centered==settings.center&&primary.stable==60,"timed out retains previous calibration");
            SelectDevice(child);
            Assert(!primary.sensor&&!child.sensor&&!GyroGame("Game"),"generic not armed by default");
            int before=pulses;
            probeMap81=MemoryMappedFile.CreateNew(null,24);
            probeView81=probeMap81.CreateViewAccessor(0,24);
            long pulse81=DateTime.UtcNow.Ticks;
            probeView81.Write(8,primary.session81+1000);
            probeView81.Write(16,pulse81);probeView81.Write(0,pulse81);
            Requests(4500);
            Assert(probing81==null&&pulses==before,"reject pulse from stale connection");
            probeView81.Write(8,primary.session81);
            Requests(4510);
            Assert(probing81==primary&&selected==child&&pulseAccepted81&&pulses==before+1&&strength==54000,"pulse for a different player without changing the selected pad");
            Assert(primary.pulseUntil>=5070,"diagnostic protected from virtual feedback until both motors finish");
            Requests(4520);
            Assert(pulses==before+1&&pulseAck81==pulse81,"a diagnostic pulse is not replayed");
            Requests(5310);Requests(5311);
            Assert(pulses==before+2&&strength==60000,"two bounded bursts for one session");
            var vibration101=new Movement101();
            vibration101.Add(1,0,9.8,0);vibration101.Add(1,0,9.8,0);vibration101.Add(2,0,9.8,0);
            Assert(vibration101.Read()==-1,"no repeated timestamps as independent observations");
            for(ulong i=3;i<9;i++)vibration101.Add(i,0,9.8,0);
            Assert(vibration101.Read()==0,"stationary gravity removed");
            for(ulong i=9;i<15;i++)vibration101.Add(i,i%2==0?-1:1,9.8,0);
            Assert(vibration101.Read()==1000,"accelerometer RMS in mm/s²");
            probeView81.Write(0,DateTime.UtcNow.AddSeconds(-9).Ticks);
            Requests(6000);
            Assert(probing81==null,"short-lived diagnostic lease");
            probeView81.Write(0,0L);
            settings.test=DateTime.UtcNow.Ticks;settings.center=settings.test;
            Requests(4650);
            Assert(!rumbleResult&&!centerResult&&centered==settings.center&&tested==settings.test,"negative acknowledgements");
            SelectDevice(null);
            Multiplayer(primary,pads[b],pads[d],pads[e]);
        }finally{
            EndTelemetry();
            foreach(var p in pads.Values){
                SDL_CloseGamepad(p.dev);
                SDL_DetachVirtualJoystick(p.id);
            }
            pads.Clear();
            SDL_Quit();
        }
    }

    static void CheckRoom152(){
        string root=Path.Combine(Path.GetTempPath(),"Room152-"+Guid.NewGuid().ToString("N"));
        string path=Path.Combine(root,"Players152.txt");
        bool reliable;
        try{
            LoadRoom152(path);
            string a=DeviceKey("receiver","LumaTest999","port-1",out reliable);
            var p=new Pad{key=a,id=1,path="port-1",remember152=true};
            p.player132=Player132(a);pads[p.id]=p;
            string b=DeviceKey("receiver","LumaTest999","port-2",out reliable);
            var q=new Pad{key=b,id=2,path="port-2",remember152=true};
            q.player132=Player132(b);pads[q.id]=q;
            Assert(!reliable&&a!=b&&p.player132==1&&q.player132==2,"two identical receivers remain distinct");
            Assert(SaveRoom152()&&!File.ReadAllText(path).Contains("port-")&&!File.ReadAllText(path).Contains("LumaTest"),
                "persisted room has neither serials nor paths");
            pads.Clear();LoadRoom152(path);
            Assert(DeviceKey("receiver","LumaTest999","port-2",out reliable)==b&&Player132(b)==2,
                "first receiver after a cold restart can still be player two");
            Assert(DeviceKey("receiver","LumaTest999","port-1",out reliable)==a&&Player132(a)==1,
                "original receiver keeps player one");
            var c=DeviceKey("receiver","LumaTest999","port-3",out reliable);
            Assert(!reliable&&c!=a&&c!=b&&Player132(c)==3,"unknown duplicate path inherits neither calibration");
            pads[q.id]=q;pads[p.id]=p;
            Assert(!StoreOrder152(new[]{p.session81,p.session81})&&!StoreOrder152(new[]{p.session81})&&
                !StoreOrder152(new[]{p.session81,-1L}),"reject duplicates, stale sessions and incomplete rosters");
            q.remember152=false;
            Assert(!StoreOrder152(new[]{q.session81,p.session81}),"reject unidentifiable input");
            q.remember152=true;
            Assert(StoreOrder152(new[]{q.session81,p.session81})&&p.player132==1&&q.player132==2&&
                p.Preferred152==2&&q.Preferred152==1,"order saved without changing live players");
            pads.Clear();LoadRoom152(path);
            Assert(Player132(a)==2&&Player132(b)==1&&Player132(c)==3,"explicit order survives restart and keeps sleeping players");
            File.WriteAllText(path,"LUMA152\n"+String.Join("\n",Enumerable.Repeat(a,16)));
            LoadRoom152(path);
            Assert(roomReadOnly152&&previousPlayers132.All(x=>x==null)&&!SaveRoom152(),"never overwrite a malformed player file");
        }finally{
            pads.Clear();
            if(File.Exists(path))File.Delete(path);
            if(Directory.Exists(root))Directory.Delete(root);
            LoadRoom152(path);roomFile152=null;
        }
    }

    public static int TestEngine()
    {
        try{
            Assert(ReadEmulator112()=="","isolated emulator channel");
            using(var signal=new System.Threading.EventWaitHandle(true,System.Threading.EventResetMode.ManualReset,emulatorEvent112+"switch")){
                Assert(ReadEmulator112()=="switch","isolated event activation");
                signal.Reset();Assert(ReadEmulator112()=="","isolated event release");
            }
            Assert(EmulatedFamily112("ps","switch","xbox",true,false,true)=="ps","Sony session");
            Assert(EmulatedFamily112("switch","switch","xbox",true,false,true)=="switch","native Nintendo");
            Assert(EmulatedFamily112("switch","xbox","auto",true,false,true)=="ns2pro","virtual Nintendo");
            Assert(EmulatedFamily112("ps","xbox","auto",true,false,false)=="switch","native without isolation");
            Assert(EmulatedFamily112("ps","switch","xbox",true,true,true)=="xbox","Xbox foreground priority");
            Assert(EmulatedFamily112("","switch","ps",true,false,true)=="ps","restore player preference");
            Assert(EmulatedFamily112("xbox","ps","switch",false,false,true)=="switch","bridge offline");
            // Never instantiate the production filter or call its CLI in tests.
            filterStatus65=()=>"off";
            filterHidden65=id=>false;
            filterPlaynite65=()=>false;
            lumaActive65=()=>true;
            submitFilter65=ids=>{};
            closeFilter65=()=>{};
            CheckFeedback81(Assert);
            Algorithms();
            CheckRoom152();
            OutputRoutes();
            VirtualSDL();
            EightPlayers132();
            Console.WriteLine("PASS Engine 13.2 | {0} checks, 32768 trigger values, 8 simultaneous process-local SDL devices, XUSB + DS4 + strict isolation and guided taps",count);
            return 0;
        }catch(Exception error){Console.WriteLine("FAIL #{0}: {1}",count,error);return 1;}
    }
}

class EngineCheck62
{
    public static int Main(string[] args){return Pad.TestEngine();}
}
