using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

// Same private game token and staging rules as the unattended smoke run.
// Only this explicit interactive suite can display the staged game. The
// production launcher, the bridge, and the desktop ACL are left untouched.
internal sealed partial class ClassicController {
    readonly int[] before173={-1,-1,-1,-1};
    internal readonly int[] confirm173=new int[4], motion173=new int[4], join173=new int[4];
    internal int motionEdges;
    internal void ForgetTrialInputs(){
        for(int i=0;i<4;i++)before173[i]=-1;
    }
    internal int ReadTrial(){
        int mask=0;motionEdges=0;
        for(int i=0;i<4;++i){
            if(XInputGetState((uint)i,data)!=0){before173[i]=-1;continue;}
            mask|=1<<i;
            int bits=BitConverter.ToUInt16(data,4);
            if(Math.Abs((int)BitConverter.ToInt16(data,8))>19000||Math.Abs((int)BitConverter.ToInt16(data,10))>19000)bits|=65536;
            if(before173[i]>=0){
                int edge=bits&~before173[i];
                if((edge&4096)!=0)confirm173[i]++;
                if((edge&(15|65536))!=0){motion173[i]++;motionEdges|=1<<i;}
                if((edge&(8192|16|16384|32768))!=0)join173[i]++;
            }
            before173[i]=bits;
        }
        return mask;
    }
}

internal sealed partial class ClassicHost {
    static void CheckTrialRoot(){
        var root=new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
        Guid key;
        if(!root.Name.StartsWith("luma-test-",StringComparison.Ordinal)||!Guid.TryParseExact(root.Name.Substring(10),"N",out key)||
            root.Parent==null||root.Parent.Name!="laboratorio"||root.Parent.Parent==null||root.Parent.Parent.Name!="build"||
            !String.Equals(Environment.GetEnvironmentVariable("LUMA_LAB_COOP"),root.Name,StringComparison.Ordinal)||
            !Environment.UserInteractive)throw new InvalidOperationException("Use the opt-in interactive lab");
        foreach(var name in new[]{"USERPROFILE","TMP","TEMP","APPDATA","LOCALAPPDATA"}){
            if(!String.Equals(Environment.GetEnvironmentVariable(name),Path.Combine(root.FullName,"scratch",name),StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Unexpected profile");
        }
    }
    static string TrialPath(string name){return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,name);}
    static void TrialReport(string text){
        File.AppendAllText(TrialPath("trial.log"),text+Environment.NewLine);
    }
    bool coopEvidence;
    async Task ObserveCoop(Process game,PrivateGameBox box){
        int seconds;
        if(!int.TryParse(Environment.GetEnvironmentVariable("LUMA_LAB_SECONDS"),out seconds))seconds=180;
        seconds=Math.Max(20,Math.Min(300,seconds));
        var meter=new ClassicController();
        var keep=Stopwatch.StartNew();
        long next=0;int pairs=0,inside=await Task.Run(()=>box.AvailableChannels());
        long active=0,prior=0;
        int pairMask=0,independent=0;
        bool observed=false;
        TrialReport("Window ready. Isolated XInput channels="+inside+". No automatic join verdict.");
        while(!game.HasExited&&keep.Elapsed.TotalSeconds<seconds&&!File.Exists(TrialPath("finish.request"))){
            await Task.Delay(16);
            long now=keep.ElapsedMilliseconds;
            var hwnd=OwnedWindow(game);
            bool focused=hwnd!=IntPtr.Zero&&GetForegroundWindow()==hwnd;
            if(focused){
                int mask=meter.ReadTrial();
                if(mask!=pairMask){pairMask=mask;independent=0;}
                if(mask!=0&&(mask&(mask-1))!=0){
                    ++pairs;
                    // Do not count the same action mirrored to both slots,
                    // or a single pad moving before and after reassignment.
                    int edge=meter.motionEdges;
                    if(edge!=0&&(edge&(edge-1))==0)independent|=edge;
                    if((independent&(independent-1))!=0)observed=true;
                }
                active+=Math.Min(80,now-prior);
            }else{
                meter.ForgetTrialInputs();pairMask=independent=0;
            }
            prior=now;
            if(next<=now){
                var frame=PassiveBridge();
                int players=0,routes=0;
                if(frame!=null&&frame.pads!=null){
                    var sessions=frame.pads.Where(s=>s!=null&&s.session81>0).Select(s=>s.session81).ToArray();
                    var channels=frame.pads.Where(s=>s!=null&&s.virtualOn&&s.route81>0).Select(s=>s.route81).ToArray();
                    Require(sessions.Distinct().Count()==sessions.Length&&channels.Distinct().Count()==channels.Length,"independent controller sessions");
                    players=sessions.Length;routes=channels.Length;
                }
                TrialReport(String.Format("t={0} focus={1} active_ms={2} seats={3} routes={4} pair_samples={5} A={6} directions={7} other_face_or_start={8}",
                    now/1000,focused,active,players,routes,pairs,String.Join(",",meter.confirm173),String.Join(",",meter.motion173),String.Join(",",meter.join173)));
                next=now+2500;
            }
        }
        int moving=meter.motion173.Count(x=>x>0);
        TrialReport("End. Moving XInput slots="+moving+"; pair samples="+pairs+"; separate movements="+observed+". Joining players requires in-game observation.");
        Console.WriteLine("Interactive game: paired samples="+pairs+", moving slots="+moving+", focus ms="+active);
        coopEvidence=inside>=2&&pairs>0&&moving>=2&&observed;
        if(!coopEvidence)Console.WriteLine("PENDING two simultaneous controllers with individual motion in focused game.");
        else Console.WriteLine("Input sample complete. Confirm distinct chefs visually before accepting multiplayer.");
    }
}
