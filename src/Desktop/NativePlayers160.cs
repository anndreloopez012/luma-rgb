using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

partial class Luz {
    string currentTitle160="";
    long foregroundAt160;
    long trackedAt160;
    long trayRetry160;
    bool trayRecent160;
    int presenceEpoch160;
    readonly object presenceLock160=new object();
    void Presence160(string name){
        int stamp=++presenceEpoch160;
        Task.Run(()=>{try{lock(presenceLock160)if(stamp==presenceEpoch160)NativeCommunity160.Session(name);}catch{}});
    }
    void NativeStarted160(NativeLibrary159.Entry game){
        currentTitle160=game.id;
        trackedAt160=foregroundAt160=rhythm.ElapsedMilliseconds;
        trayRetry160=0;
        Disposed+=FlushTray160;
        Presence160(game.name);
        trayRecent160=!HasNative159;
        if(HasNative159)native159.Played159(game.id);
        else TrayTime160(false);
    }
    void FlushTray160(object sender,EventArgs args){
        if(!HasNative159)TrayTime160(true);
    }
    // Called on the UI thread, like Store(). Only the current owner of the
    // session writes. Re-read the whole player profile before merging a delta.
    void TrayTime160(bool finish){
        if(currentTitle160==""||(!finish&&rhythm.ElapsedMilliseconds<trayRetry160))return;
        long seconds=(rhythm.ElapsedMilliseconds-trackedAt160)/1000;
        if(!trayRecent160&&seconds<(finish?1:60))return;
        try{
            var state=NativeView159.SaveTray160(currentTitle160,seconds,trayRecent160);
            trackedAt160+=seconds*1000;
            trayRecent160=false;
            var source=nativeShelf160;
            if(source!=null)nativeShelf160=Shelf160(source.items.Values.Select(e=>e.native160),state);
        }catch(Exception){
            // An unreadable profile is not a game exit. Retry later instead of
            // recreating the player's file or interrupting session tracking.
            trayRetry160=rhythm.ElapsedMilliseconds+60000;
            Trace.WriteLine("Luma: no se pudo guardar el tiempo de juego en bandeja.");
        }
    }
    void ObserveSession160(){
        int pid;
        if(GetWindowThreadProcessId(GetForegroundWindow(),out pid)!=0&&pid==nativePid159)foregroundAt160=rhythm.ElapsedMilliseconds;
        if(HasNative159)native159.Time160(false);
        else TrayTime160(false);
    }
    void NativeStopped160(){
        if(currentTitle160=="")return;
        Disposed-=FlushTray160;
        if(HasNative159)native159.Time160(true);else TrayTime160(true);
        currentTitle160="";Presence160("");
        if(!HasNative159)return;
        var w=GetForegroundWindow();
        int pid;
        if(sheet154!=null||stopSheet154||rhythm.ElapsedMilliseconds-foregroundAt160>3900||w==native159.Handle)return;
        // Return from the desktop or the game's store. A foreground application
        // explicitly chosen by the player always retains focus.
        if(w!=IntPtr.Zero){
            if(GetWindowThreadProcessId(w,out pid)==0)return;
            try{using(var p=Process.GetProcessById(pid)){
                if(!new[]{"steam","steamwebhelper","epicgameslauncher","galaxyclient","gamingapp"}.Contains(p.ProcessName.ToLowerInvariant())&&
                    !(p.ProcessName.Equals("explorer",StringComparison.OrdinalIgnoreCase)&&p.MainWindowHandle!=w))return;
            }}catch{return;}
        }
        Focus154(native159.Handle);
    }
    sealed partial class NativeView159 {
        int member160;
        string timedGame160="";
        long tick160;
        string PlayerName160{get{return "Jugador "+(member160+1);}}
        static string PlayerFile160(int p){
            if(p<0||p>3)throw new ArgumentOutOfRangeException();
            return p==0?NativePrefs159:Path.Combine(DataDir,"jugador-"+(p+1)+"-160.json");
        }
        static string Slot160{get{return Path.Combine(DataDir,"jugador-activo160.txt");}}
        static int ActiveSlot160(){
            int n;
            if(!File.Exists(Slot160))return 0;
            if(new FileInfo(Slot160).Length>12||!int.TryParse(File.ReadAllText(Slot160),out n)||n<0||n>3)
                throw new InvalidDataException();
            return n;
        }
        internal static NativeOrder159 ActiveOrder160(){
            return NativeOrder159.Read(PlayerFile160(ActiveSlot160()));
        }
        internal static NativeOrder159 SaveTray160(string id,long seconds,bool recent){
            string path=PlayerFile160(ActiveSlot160());
            var state=NativeOrder159.Read(path);
            if(recent)state.Push(id);
            if(seconds>0){
                long prior;state.played160.TryGetValue(id,out prior);
                state.played160[id]=Math.Min(3155760000L,prior+seconds);
            }
            string json=new JavaScriptSerializer().Serialize(state);
            if(System.Text.Encoding.UTF8.GetByteCount(json)>1048576)throw new InvalidDataException();
            Smart115.Atomic(path,json);
            return state;
        }
        void ReadPlayer160(){
            app.trayScan160++;
            try{
                member160=ActiveSlot160();
                order=NativeOrder159.Read(PlayerFile160(member160));
                if(app.currentTitle160!=""){
                    timedGame160=app.currentTitle160;
                    tick160=watch.ElapsedMilliseconds-(app.rhythm.ElapsedMilliseconds-app.trackedAt160);
                    if(app.trayRecent160){order.Push(timedGame160);app.trayRecent160=false;}
                }
            }catch{invalidPrefs=true;Say("No se pudo leer tu lista. Se conserva la copia local.");}
        }
        static string Duration160(long sec){
            if(sec<60)return "menos de 1 min";
            if(sec<3600)return sec/60+" min";
            return sec/3600+" h "+sec%3600/60+" min";
        }
        long Elapsed160(string id){
            long n;return order.played160.TryGetValue(id,out n)?n:0;
        }
        internal void Time160(bool finish){
            if(timedGame160=="")return;
            long seconds=(watch.ElapsedMilliseconds-tick160)/1000;
            if(!finish&&seconds<60)return;
            if(seconds>0){
                order.played160[timedGame160]=Math.Min(3155760000L,Elapsed160(timedGame160)+seconds);
                tick160+=seconds*1000;Store();
            }
            // Closing the desktop library does not end an active game.
            // Carry sub-second progress over to the tray clock.
            if(finish){
                if(!preview&&app.currentTitle160==timedGame160)
                    app.trackedAt160=app.rhythm.ElapsedMilliseconds-(watch.ElapsedMilliseconds-tick160);
                timedGame160="";
            }
        }
        void SwitchPlayer160(int p){
            if(p==member160){Dismiss160();return;}
            if(!preview&&(app.nativePid159>0||app.nativeRequest159!=""&&DateTime.UtcNow<app.nativeDeadline159)){
                hint160="Cierra la partida antes de cambiar de jugador.";Invalidate();return;
            }
            try{
                var next=preview?new NativeOrder159():NativeOrder159.Read(PlayerFile160(p));
                if(!preview)Smart115.Atomic(Slot160,p.ToString());
                order=next;member160=p;invalidPrefs=false;AnnounceShelf160();
                stats160.Clear();
                offerImport159=!preview&&p==0&&(!order.migrated||!order.catalog160)&&File.Exists(ConsoleLibrary80.FileName);
                Dismiss160();grid=false;term="";Tab(0);Say(PlayerName160+" activo");
            }catch{hint160="No se pudo leer ese perfil. Conservas la selección anterior.";Invalidate();}
        }
        void Players160(){
            caption160="Jugadores locales";
            hint160="Cada jugador conserva sus favoritos, recientes y tiempo. Las tiendas y las partidas guardadas se comparten.";
            for(int i=0;i<4;i++){
                int p=i;
                Row160(i==member160?0xe73e:0xe77b,"Jugador "+(i+1),i==member160?"Perfil activo":"Usar esta biblioteca personal",()=>SwitchPlayer160(p));
            }
            Choose160(member160);
        }
    }
}
