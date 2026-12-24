using System;
using System.Runtime.Serialization;
using System.Windows;
using System.Windows.Threading;
using Playnite.SDK.Models;

public sealed partial class LumaCollections {
    static int n;
    static void Check(bool value,string title){
        ++n;if(!value)throw new Exception("Return145 "+title);
    }
    [STAThread] public static void Main(){
        var app=new Application();
        var id=Guid.NewGuid();
        var game=new Game("Solsticio"){Id=id,GameId="1234",PluginId=SteamLibraryId,IsInstalled=true,IsRunning=true};
        Func<bool> accepts=()=>Return145.Match(game,id,SteamLibraryId,"1234",1,1);
        Check(accepts(),"same live session");
        Check(!Return145.Match(game,id,SteamLibraryId,"1234",1,0),"profile switched");
        Check(!Return145.Match(game,Guid.NewGuid(),SteamLibraryId,"1234",1,1),"different GUID");
        Check(!Return145.Match(game,id,XboxPlugin,"1234",1,1),"store changed");
        Check(!Return145.Match(game,id,SteamLibraryId,"123",1,1),"product changed");
        game.Hidden=true;Check(!accepts(),"hidden");game.Hidden=false;
        game.IsRunning=false;Check(!accepts(),"exited");game.IsRunning=true;
        game.IsUninstalling=true;Check(!accepts(),"removing");game.IsUninstalling=false;
        long ticks=DateTime.UtcNow.Ticks;
        using(var marker=Return145.Presence155(444,ticks)){
            var name=@"Local\Luma.Playnite155.Game.444."+ticks;
            Check(marker!=null&&marker.WaitOne(0)&&IsSet154(name),"session-local marker for exact process lifetime");
            Check(!IsSet154(name+"0")&&Return145.Presence155(0,ticks)==null&&Return145.Presence155(444,ticks)==null,"no duplicate or reused PID");
            marker.Reset();Check(!IsSet154(name),"session revoke");
        }
        var state=new Return145.SleepCycle();
        Check(state.Resume()==0&&!state.Current(0),"wake without a game");
        state.Suspend(false);Check(state.Resume()==0,"unrelated foreground");
        state.Suspend(true);
        int first=state.Resume();
        Check(first!=0&&state.Current(first)&&state.Resume()==0,"resume only once");
        state.Suspend(true);Check(!state.Current(first),"off again during delay");
        int second=state.Resume();Check(second!=first&&state.Current(second),"new wake token");
        for(int i=0;i<32;i++){
            bool expected=i==23;
            bool result=Return145.MayWake((i&1)!=0,(i&2)!=0,(i&4)!=0,(i&8)!=0,(i&16)!=0);
            Check(result==expected,"focus gate "+i);
        }
        var plugin=(LumaCollections)FormatterServices.GetUninitializedObject(typeof(LumaCollections));
        plugin.dispatcher=Dispatcher.CurrentDispatcher;plugin.artActive=true;plugin.running=true;
        plugin.Track145(game,true);
        var ticket=plugin.active145;
        Check(ticket!=null&&ticket.IsGame(id)&&ticket.Current()==null&&!ticket.Focus(null),"unknown window is never activated");
        plugin.Track145(new Game("Other"),false);Check(plugin.active145==ticket,"other session");
        plugin.Track145(game,false);Check(plugin.active145==null&&ticket.Current()==null,"stop");
        game.Hidden=true;plugin.Track145(game,true);Check(plugin.active145==null,"hidden skipped");
        using(var target=new MenuTarget118(game,0))Check(!target.Pinned145(1)&&!target.Pinned145(0),"unverified pid");
        Console.WriteLine("PASS Resume145 · "+n+" isolated identity, lifecycle, sleep and focus checks");
    }
}
