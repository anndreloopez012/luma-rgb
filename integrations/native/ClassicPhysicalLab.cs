using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Game=NativeLibrary159.Entry;
using Frame=Luz.Pads62;
using Seat=Luz.LivePad62;
using Keys=System.Windows.Forms.Keys;

// Materialize only the local store index in the private test process. Never
// open a second copy of the game, or ask it to change state.
internal static partial class NativeLibrary159 {
    internal static Entry[] PhysicalIndex177(){
        if(catalog.Length!=0)throw new InvalidOperationException("Expected an isolated catalog");
        catalog=StoreGames172();
        return catalog;
    }
}

// Explicit opt-in. Open the existing channel for reading only. Do not create
// a second bridge, publish a request, poll HID, change a profile, vibrate,
// claim the foreground or inject input into another process.
internal sealed partial class ClassicController {
    internal readonly int[] xEdges=new int[4];
    readonly int[] dpadBefore={-1,-1,-1,-1};
    internal int PassiveXInput(long now,bool allowInput,out Keys result,out int owner){
        result=Keys.None;owner=0;
        int count=0;
        try{
            for(int i=0;i<4;i++){
                if(XInputGetState((uint)i,data)!=0){Drop(i);dpadBefore[i]=-1;continue;}
                ++count;
                int dir=data[4]&15;
                if(dpadBefore[i]==0&&dir!=0)xEdges[i]++;
                dpadBefore[i]=dir;
                if(!allowInput){Drop(i);continue;}
                var k=Step(i,BitConverter.ToUInt16(data,4),BitConverter.ToInt16(data,8),
                    BitConverter.ToInt16(data,10),BitConverter.ToInt16(data,12),BitConverter.ToInt16(data,14),
                    data[6],data[7],now);
                if(result==Keys.None&&k!=Keys.None){result=k;owner=i+1;}
            }
        }catch(DllNotFoundException){return -1;}catch(EntryPointNotFoundException){return -1;}
        return count;
    }
}

internal sealed partial class ClassicHost {
    static Frame PassiveBridge(){
        return ReadChannel188(@"Local\Luma.Pads62");
    }
    static Frame ReadChannel188(string channel){
        try{
            using(var file=MemoryMappedFile.OpenExisting(channel,MemoryMappedFileRights.Read))
            using(var reader=file.CreateViewAccessor(0,32768,MemoryMappedFileAccess.Read)){
                for(int n=0;n<3;n++){
                    long stamp=reader.ReadInt64(0);int size=reader.ReadInt32(8);
                    if(stamp==0)continue;
                    if(size<2||size>32756)return null;
                    var bytes=new byte[size];reader.ReadArray(12,bytes,0,size);
                    Thread.MemoryBarrier();
                    if(stamp!=reader.ReadInt64(0))continue;
                    long age=DateTime.UtcNow.Ticks-stamp;
                    if(age>TimeSpan.TicksPerSecond||age< -TimeSpan.TicksPerMillisecond*200)return null;
                    var frame=Luz.Decode62(bytes);
                    if(frame!=null)frame.sample68=stamp;
                    return frame;
                }
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
        return null;
    }
    static string PadKind(string value){
        switch(value){
            case "switch":case "xbox":case "ps":case "ns2pro":case "auto":case "native":
            case "generic":case "none":return value;
            default:return "other";
        }
    }
    sealed class PhysicalSeat {
        internal int player,steps,directions;
        internal string family,requested,output;
        internal bool active,hidden,gyro,ready,legacy,neutral;
        internal void Observe(Seat p){
            player=p.player132;family=PadKind(p.family);requested=PadKind(p.output);output=PadKind(p.activeOutput);
            active=p.virtualOn;hidden=p.hidden;gyro=p.gyro;ready=p.outputStatus=="ready";
            legacy=ClassicController.Legacy(p);neutral=p.outputNeutral;
        }
    }
    bool PhysicalMove(Keys key){
        if(key!=Keys.Up&&key!=Keys.Down&&key!=Keys.F2&&key!=Keys.Left&&key!=Keys.Right)return false;
        var old=grid.Current;
        Input(key);surface.UpdateLayout();
        if(grid.Current==old)return false;
        var active=FindVisible<ClassicTile>(Part<System.Windows.Controls.Grid>("Collection")).Single(c=>c.IsSelected);
        Require(System.Windows.Automation.AutomationProperties.GetName(active)==grid.Current.name,
            "live direction and selected WPF tile agree");
        return true;
    }
    void BuildPhysicalGrid(){
        var games=Enumerable.Range(1,24).Select(i=>new Game("local_"+i,"Orbit "+i.ToString("D2"),
            "Local","","",()=>{throw new InvalidOperationException("No launch");})).ToArray();
        Bind(games,"Instalados");OpenGrid(games,10,"Instalados",false);surface.UpdateLayout();
    }
    int ObservePads(int seconds){
        // Local probe only. Avoid archived launcher metadata and dispatch only
        // directions, including if another user presses X or A during the test.
        var entries=NativeLibrary159.PhysicalIndex177();
        int pid;long birth=0;
        string path="";
        Game running=null;
        if(Int32.TryParse(Environment.GetEnvironmentVariable("LUMA_LAB_GAMEPID"),out pid)&&pid>4){
            using(var p=Process.GetProcessById(pid)){
                birth=p.StartTime.ToUniversalTime().Ticks;path=p.MainModule.FileName;
            }
            running=ClassicRemote.Active(path,pid,birth);
            Require(running!=null&&entries.Contains(running)&&running.start!=null,"observed game matches local install");
            Require(ClassicRemote.Active(path,pid,birth-1)==null,"reject reused PID");
            Console.WriteLine("Private observer: store={0}, executable and birth verified, cover={1}, logo={2}",
                running.source,ClassicArt.Thumbnail(running)!=null,ClassicArt.Get(running,"logo")!=null);
        }
        var installed=entries.Where(g=>g.start!=null)
            .GroupBy(g=>g.id).Select(g=>g.First()).Take(24).ToArray();
        if(installed.Length>=12){
            Bind(installed,"Instalados");
            var shelf=Collection("Instalados");
            OpenGrid(shelf,10,"Instalados",false);
            surface.UpdateLayout();
            Console.WriteLine("Live window: {0} installed store titles, no launch allowed",shelf.Length);
        }else{
            BuildPhysicalGrid();
            Console.WriteLine("Fixture window: insufficient installed store titles");
        }
        var seats=new Dictionary<long,PhysicalSeat>();
        var bridgePad=new ClassicController{RepeatUp=true};
        var windowsPad=new ClassicController{RepeatUp=true};
        int usbStart=ClassicPadHealth179.UsbCount();
        var watch=Stopwatch.StartNew();
        var signal=new SeatPanel(new System.Windows.Controls.StackPanel(),()=>{});
        var pairCheck=new CoopEvidence184();
        int paired=0,both=0;
        var moved=new HashSet<long>();
        int samples=0,peak=0,peakX=0,latest=0,live=0,maxVerified=0,peakVirtual=0;
        long previous=0;
        bool collision=false,forced=false;
        while(watch.Elapsed.TotalSeconds<seconds){
            var frame=PassiveBridge();
            long now=watch.ElapsedMilliseconds;
            Keys action;long source;
            bool claimed=bridgePad.ReadBridge(frame,DateTime.UtcNow.Ticks,now,out action);
            source=bridgePad.LastSeat;
            int slot;Keys secondary;
            int channels=windowsPad.PassiveXInput(now,!claimed,out secondary,out slot);
            peakX=Math.Max(peakX,channels);
            pairCheck.Observe(frame,DateTime.UtcNow.Ticks,usbStart,channels);
            if(frame!=null&&frame.sample68!=previous){
                previous=frame.sample68;samples++;forced=frame.xboxForced;
                signal.Draw(frame,0,0,DateTime.UtcNow.Ticks);
                if(signal.conflict)collision=true;
                if(signal.connected>=2&&channels>=2){
                    paired++;
                    int moving=0;
                    foreach(var pad in frame.pads){
                        if(pad==null||pad.session81<=0||pad.player132<=0||pad.player132>8||
                            !ClassicController.Moving175(pad))continue;
                        if((signal.lit&(1<<(pad.player132-1)))!=0){moved.Add(pad.session81);moving++;}
                    }
                    if(moving>=2)both++;
                }
            }
            var present=frame==null?new Seat[0]:frame.pads;
            if(present.Length>0){
                var routes=present.Where(p=>p.virtualOn&&p.route81>0).Select(p=>p.route81).ToArray();
                var players=present.Where(p=>p.player132>0).Select(p=>p.player132).ToArray();
                var identities=present.Where(p=>p.session81>0).Select(p=>p.session81).ToArray();
                if(routes.Distinct().Count()!=routes.Length||players.Distinct().Count()!=players.Length||
                   identities.Distinct().Count()!=identities.Length)collision=true;
                peakVirtual=Math.Max(peakVirtual,routes.Distinct().Count());
                foreach(var p in present){
                    if(p.session81<=0)continue;
                    if(!seats.ContainsKey(p.session81))seats[p.session81]=new PhysicalSeat();
                    seats[p.session81].Observe(p);
                }
                peak=Math.Max(peak,identities.Distinct().Count());
            }
            if(!claimed&&channels>0&&slot>0){
                // Never match an XInput slot to a physical session by index.
                source=-slot;action=secondary;
                if(!seats.ContainsKey(source))seats[source]=new PhysicalSeat{player=slot,
                    family="XInput",output="xbox",requested="unknown",ready=true};
            }
            if(source!=0&&seats.ContainsKey(source)){
                if(action==Keys.Left||action==Keys.Right||action==Keys.Up||action==Keys.Down||action==Keys.F2)seats[source].directions++;
                if(PhysicalMove(action))seats[source].steps++;
            }
            latest=present.Length;
            live=present.Count(p=>p.session81>0&&seats[p.session81].steps>0);
            maxVerified=Math.Max(maxVerified,live);
            surface.Dispatcher.Invoke(DispatcherPriority.Background,(Action)(()=>{}));
            Thread.Sleep(18);
        }
        int usbEnd=ClassicPadHealth179.UsbCount();
        Console.WriteLine("Present Switch USB parents: start={0}, end={1} (not player assignments)",
            usbStart<0?"unknown":usbStart.ToString(),usbEnd<0?"unknown":usbEnd.ToString());
        Console.WriteLine("Pads read-only: samples={0}, bridge peak={1}, last={2}, XInput peak={3}, virtual routes peak={4}, Xbox forced={5}",
            samples,peak,latest,peakX,peakVirtual,forced);
        Console.WriteLine("XInput D-pad edges per slot, unassigned to physical seats: "+String.Join(", ",windowsPad.xEdges));
        foreach(var pair in seats.OrderBy(x=>x.Value.player)){
            var seat=pair.Value;
            Console.WriteLine("J{0}: {1}, profile={2}, output={3}, ready={4}, virtual={5}, hidden={6}, gyro={7}, input={8}, WPF moves={9}, neutralized={10}, directions={11}",
                seat.player,seat.family,seat.requested,seat.output,seat.ready,seat.active,seat.hidden,seat.gyro,
                pair.Key<0?"XInput":seat.legacy?"menu152":"mask161",seat.steps,pair.Key<0?"unknown":seat.neutral.ToString(),seat.directions);
        }
        Console.WriteLine("Distinct simultaneous seats with WPF navigation={0}, duplicate live routes={1}",maxVerified,collision);
        Console.WriteLine("Seat panel samples with 2+ pads and channels={0}, distinct moving sessions={1}, simultaneous physical activity={2}",paired,moved.Count,both);
        if(running!=null){
            bool same=ClassicRemote.Active(path,pid,birth)==running;
            Console.WriteLine("Observed game still matched at end={0}. No game or window control performed.",same);
            if(!same)return 4;
        }
        Console.WriteLine("Cooperative sample: seat mask={0}, solo mask={1}, overlap={2}, outputs available={3}",
            pairCheck.Seen,pairCheck.Solo,pairCheck.Together,pairCheck.Ready);
        Console.WriteLine((pairCheck.Complete?"INPUT: ":"PENDING pair: ")+pairCheck.Hint);
        if(collision)return 1;
        if(peak==0&&peakX==0){Console.WriteLine("PENDING: no active controller");return 3;}
        if(peak==0||maxVerified<peak||latest<peak||live!=latest){
            Console.WriteLine("PENDING: need a confirmed direction for each active physical seat");return 4;
        }
        if(peak>=2&&!pairCheck.Complete)return 4;
        Console.WriteLine("PASS live bridge navigation only. No in-game joining or vibration verified.");
        return 0;
    }
    static int PhysicalLab(){
        Require(LabDesktop(),"physical input requires a private desktop");
        int seconds;
        if(!Int32.TryParse(Environment.GetEnvironmentVariable("LUMA_LAB_SECONDS"),out seconds))seconds=10;
        seconds=Math.Max(1,Math.Min(120,seconds));
        using(var host=new ClassicHost(true)){
            var window=host.MakeWindow();
            window.WindowState=WindowState.Normal;window.WindowStartupLocation=WindowStartupLocation.Manual;
            window.Top=window.Left=-24000;window.Width=1280;window.Height=720;
            window.Opacity=0;window.ShowActivated=false;window.ShowInTaskbar=false;
            try{
                window.Show();window.UpdateLayout();
                Require(!window.IsActive&&host.MemoryProfiles,"passive window and memory profiles only");
                int code=host.ObservePads(seconds);
                Require(!window.IsActive&&!host.pending&&host.timed=="","no game launch or activation");
                return code;
            }finally{host.shuttingDown=true;window.Close();}
        }
    }
}
