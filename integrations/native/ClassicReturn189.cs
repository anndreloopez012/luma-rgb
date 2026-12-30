using System;
using System.Diagnostics;
using System.Threading.Tasks;

partial class Luz {
    // A store may surface a second time after the game's last window closes.
    // Keep one short lease across this handoff. An unrelated window, any new
    // desktop input, a new game, or a different panel cancels the entire lease.
    internal sealed class LibraryFocus189 {
        internal enum Step { Stop,Wait,Restore }
        readonly long age;
        readonly uint input;
        long stable=-1,retry;
        int attempts;
        internal LibraryFocus189(long age,uint input){this.age=age;this.input=input;}
        internal Step Next(long elapsed,uint recent,bool valid,bool front,bool recoverable){
            if(!valid||age<0||age>3900||elapsed<0||elapsed>3900-age||elapsed>2200||
                recent!=input||!front&&!recoverable)return Step.Stop;
            if(front){
                if(stable<0)stable=elapsed;
                return elapsed-stable>=1250?Step.Stop:Step.Wait;
            }
            stable=-1;
            if(attempts>=4)return Step.Stop;
            if(elapsed<retry)return Step.Wait;
            retry=elapsed+360;attempts++;
            return Step.Restore;
        }
    }
    internal static uint InputStamp189(){return InputTime158();}
    internal static async Task FollowLibrary189(IntPtr target,long age,uint input,Func<bool> current,Action focus){
        if(target==IntPtr.Zero||age<0||age>3900)return;
        var lease=new LibraryFocus189(age,input);
        var watch=Stopwatch.StartNew();
        while(true){
            if(!current()||!Valid154(target)||!IsWindowEnabled(target))return;
            var actual=GetForegroundWindow();
            bool front=actual==target&&!Iconic154(target);
            bool recoverable=!front&&ClassicHost.ShouldRestore(age,actual);
            var next=lease.Next(watch.ElapsedMilliseconds,InputTime158(),actual==GetForegroundWindow(),front,recoverable);
            if(next==LibraryFocus189.Step.Stop)return;
            if(next==LibraryFocus189.Step.Restore){
                // The first call is synchronous, even when a game overlapped a
                // minimized library. A failed activation cannot spin forever.
                focus();
                if(input==0)return;
            }
            await Task.Delay(115);
        }
    }
}
