using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Threading;
using System.Threading.Tasks;

partial class Luz {
    // The process can exit well before the library receives the stop event.
    // 'Home' doubles as Resume while playing, so never use it for this handoff.
    [StructLayout(LayoutKind.Sequential)]struct LastInput158 {internal uint size,stamp;}
    [DllImport("user32.dll")]static extern bool GetLastInputInfo(ref LastInput158 info);
    [DllImport("user32.dll")]static extern bool IsWindowEnabled(IntPtr hwnd);
    static uint InputTime158(){
        var info=new LastInput158{size=8};
        return GetLastInputInfo(ref info)?info.stamp:0;
    }
#if !LUMA_PARITY
    static bool Playing158(){
        try{
            EventWaitHandle active;
            if(!EventWaitHandle.TryOpenExisting(@"Local\Luma.Playnite154.Playing",EventWaitHandleRights.Synchronize,out active))return false;
            using(active)return active.WaitOne(0);
        }catch{return true;}
    }
#endif
    internal sealed class ExitRoute158 {
        readonly uint input;
        bool idle;
        long stableSince=-1;
        internal ExitRoute158(uint at){input=at;}
        internal enum Step { Wait,Cancel,Restore,Start,Classic,Complete }
        bool delivered;
        internal void Sent(){delivered=true;}
        internal Step Next(long elapsed,bool current,bool gameWindow,bool playing,bool launcher,bool front,bool allowed,uint recent){
            // Only follow this one explicit command. A new route, a newly
            // launched title or deliberate task switch wins immediately.
            if(!current||elapsed>=12000||idle&&playing||!front&&recent!=input&&recent!=0)return Step.Cancel;
            if(gameWindow||playing)return Step.Wait;
            idle=true;
            if(!launcher)return delivered?Step.Cancel:Step.Start;
            if(!allowed)return Step.Cancel;
            if(!front){stableSince=-1;return Step.Restore;}
            if(stableSince<0)stableSince=elapsed;
            if(!delivered&&elapsed-stableSince>=175)return Step.Classic;
            return delivered&&elapsed-stableSince>=1350?Step.Complete:Step.Wait;
        }
    }
    async void ReturnAfterExit158(Destination154 source){
        int ticket=++routeTicket154;
        var watch=Stopwatch.StartNew();
#if !LUMA_PARITY
        var state=new ExitRoute158(InputTime158());
#endif
        try{
#if LUMA_PARITY
            if(!stopSheet154){
#else
            if(HasNative159||!Playing158()){
#endif
                if(!HasNative159)OpenNative159();
                if(!HasNative159)return;
                var library=native159;
#if LUMA_PARITY
                uint input=InputTime158();
                // Focus once while the explicit confirmation still owns the
                // foreground. Release the modal sheet before checking again.
                Focus154(library.Handle);
                do{await Task.Delay(100);}
                while(source.Alive&&watch.ElapsedMilliseconds<3900&&ticket==routeTicket154&&InputTime158()==input);
                if(source.Alive||!HasNative159||native159!=library)return;
                await FollowLibrary189(library.Handle,watch.ElapsedMilliseconds,input,
                    ()=>ticket==routeTicket154&&!stopSheet154&&!changing156&&sheet154==null&&wide154==null&&
                        HasNative159&&native159==library&&library.Running179==null,
                    ()=>Focus154(library.Handle));
#else
                Focus154(library.Handle);
                while(source.Alive&&watch.ElapsedMilliseconds<10000&&ticket==routeTicket154)await Task.Delay(100);
                if(native159==library&&HasNative159&&ticket==routeTicket154&&GetForegroundWindow()==IntPtr.Zero)Focus154(library.Handle);
#endif
                return;
            }
#if !LUMA_PARITY
            if(!System.IO.File.Exists(PlaynitePath)){Hint154("Activa Playnite en los módulos de Luma.");return;}
            // Keep the fullscreen window underneath during the game's teardown.
            IntPtr host=LauncherWindow154();
            if(host!=IntPtr.Zero&&IsWindowEnabled(host))Focus154(host);
            long nextFocus=0;
            while(ticket==routeTicket154&&!stopSheet154&&!IsDisposed){
                await Task.Delay(110);
                if(ticket!=routeTicket154||stopSheet154||IsDisposed||sheet154!=null||wide154!=null)return;
                if(host!=IntPtr.Zero&&!Valid154(host))host=IntPtr.Zero;
                bool front=host!=IntPtr.Zero&&!Iconic154(host)&&GetForegroundWindow()==host;
                long elapsed=watch.ElapsedMilliseconds;
                switch(state.Next(elapsed,true,source.Alive,Playing158(),host!=IntPtr.Zero,front,
                    host!=IntPtr.Zero&&IsWindowEnabled(host),InputTime158())){
                    case ExitRoute158.Step.Restore:
                        if(elapsed>=nextFocus){
                            if(LauncherWindow154()!=host)return;
                            Focus154(host);nextFocus=elapsed+420;
                        }
                        break;
                    case ExitRoute158.Step.Start:
                        Route154("Classic");return;
                    case ExitRoute158.Step.Classic:
                        if(LauncherWindow154()!=host)return;
                        if(SendPanel154(@"Local\Luma.Playnite154.Classic"))state.Sent();
                        break;
                    case ExitRoute158.Step.Complete:return;
                    case ExitRoute158.Step.Cancel:
                        if(elapsed>=12000)Hint154("Playnite aún no está listo. Abre Biblioteca desde Luma.");
                        return;
                }
            }
#endif
        }catch{if(!IsDisposed&&ticket==routeTicket154)Hint154("Vuelve a abrir Biblioteca desde Luma.");}
    }
}
