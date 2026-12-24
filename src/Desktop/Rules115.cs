using System;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.IO;
using System.Drawing;

partial class Luz {
    const string stream115=@"Local\Luma.Games115";
    static string SmartFolder115 {get{return Path.Combine(PadFolder61,"Profiles");}}
    Smart115.Book book115;
    readonly Smart115.AudioSwitch switch115=new Smart115.AudioSwitch();
    Smart115.Lease ac115,dc115;
    string currentRule115="",deviceRule115="",smartPad115="",lastLight115="",heldExe115="";
    string issue115="",powerHint115="",loadError115="";
    volatile Scene smartLight115;
    long next115,scan115,audioScan115;
    volatile string foregroundExe115="";
    string[] games115=new string[0];
    string liveExe115="",previousAudio115="";
    bool started115;
    readonly Smart115.Temporary temporary128=new Smart115.Temporary();
    Smart115.Rule baseRule128;
    volatile string scope128="",sessionPath128="";
    static string ExeKey115(string path){
        if(String.IsNullOrEmpty(path)||!path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))return "";
        try{return "exe-"+GameCode62(Path.GetFullPath(path));}catch{return "";}
    }
    static string OutputKey115(string id){return "out-"+GameCode62(id);}
    static string Name115(string text){
        string name=new string((text??"").Where(c=>!Char.IsControl(c)).Take(190).ToArray()).Trim();
        return name.Length==0?"Mi juego":name;
    }
    void BeginRules115(){
        if(started115)return;
        try{
            book115=Smart115.Read(SmartFolder115);
            foreach(var r in book115.rules)if(r.light!="")Scene.Decode(r.light);
        }catch{book115=new Smart115.Book{enabled=false};loadError115="No se pudo leer la biblioteca de perfiles. Revisa su copia local.";}
        ac115=new Smart115.Lease(Path.Combine(SmartFolder115,"ac115.dat"),()=>Power110.Read(false),(a,b)=>Power110.Select(false,a,b));
        dc115=new Smart115.Lease(Path.Combine(SmartFolder115,"dc115.dat"),()=>Power110.Read(true),(a,b)=>Power110.Select(true,a,b));
        if(Handheld159.IsHandheld())wattLease159=new WattLease159(SmartFolder115,Handheld159.Read,Handheld159.TrySet,Handheld159.TryRestore);
        started115=true;
        RulesTick115();
    }
    bool SaveRules115(Smart115.Book replacement){
        if(loadError115!="")return false;
        try{
            Smart115.Store(SmartFolder115,replacement);
            book115=replacement;
            scan115=next115=0;
            RulesTick115();
            return true;
        }catch{return false;}
    }
    static bool Running115(string full){
        try{
            var matches=Process.GetProcessesByName(Path.GetFileNameWithoutExtension(full));
            try{
                foreach(var process in matches){
                    try{if(String.Equals(process.MainModule.FileName,full,StringComparison.OrdinalIgnoreCase))return true;}
                    catch(System.ComponentModel.Win32Exception){}catch(InvalidOperationException){}catch(NotSupportedException){}
                }
            }finally{foreach(var p in matches)p.Dispose();}
        }catch{}
        return false;
    }
    static bool PowerBattery115(){
        return SystemInformation.PowerStatus.PowerLineStatus==PowerLineStatus.Offline;
    }
    bool Recognized128(string path){
        return path!=""&&(Game(PadName61(path),path,false)||profiles.ContainsKey(path)||more.Contains(path,StringComparer.OrdinalIgnoreCase));
    }
    void RulesTick115(){
        if(!started115||rhythm.ElapsedMilliseconds<next115)return;
        next115=rhythm.ElapsedMilliseconds+850;
        try{
            var book=book115;
            var rules=book.rules;
            bool any=book.enabled&&rules.Length!=0;
            string path=currentPath;
            var key=any||gameTitle!=""?ExeKey115(path):"";
            bool general=any&&rules.Any(r=>r.enabled&&r.key=="all-games");
            if(key!=""&&(any&&rules.Any(r=>r.enabled&&r.key==key)||gameTitle!=""&&String.Equals(gameTitle,PadName61(path),StringComparison.OrdinalIgnoreCase)&&Recognized128(path)))heldExe115=path;
            if(rhythm.ElapsedMilliseconds>=scan115){
                scan115=rhythm.ElapsedMilliseconds+1600;
#if LUMA_PARITY
                games115=new string[0];
#else
                games115=edition110.Has("playnite")||any&&(general||rules.Any(r=>r.enabled&&r.key.StartsWith("pn")))?Smart115.ConsoleGames(stream115):new string[0];
#endif
                var nativeActive=RunningNative159();
#if LUMA_PARITY
                if(nativeActive.Length>0&&profileAlias161!=""&&profileAlias161!=nativeActive[0])
                    games115=new[]{nativeActive[0],profileAlias161};
                else games115=nativeActive;
#else
                if(nativeActive.Length>0)games115=nativeActive;
#endif
                if(heldExe115!=""&&!String.Equals(path,heldExe115,StringComparison.OrdinalIgnoreCase)&&!Running115(heldExe115))heldExe115="";
            }
            // An explicit Playnite rule distinguishes two titles in the same emulator.
            liveExe115=ExeKey115(heldExe115);
            var game=Smart115.Resolve(book,games115.Concat(new[]{liveExe115}));
            bool recognized=liveExe115!=""&&Recognized128(heldExe115);
            if(game==null&&general&&(games115.Length>0||recognized))game=Smart115.Resolve(book,new[]{"all-games"});
            sessionPath128=recognized?heldExe115:"";
            scope128=games115.FirstOrDefault()??(recognized?liveExe115:"");
            baseRule128=game;
            game=temporary128.Pick(scope128,book.enabled,game);
            currentRule115=game==null?"":game.key;
            smartPad115=game==null?"":game.face;
            foregroundExe115=game!=null&&game.key==liveExe115?heldExe115:"";
            string encoded=game==null?"":game.light;
            if(lastLight115!=encoded){
                smartLight115=encoded==""?null:Scene.Decode(encoded);
                lastLight115=encoded;wake.Set();
            }
            int ac=game==null?-1:game.ac,dc=game==null?-1:game.dc;
            bool battery=PowerBattery115();
            if(wattLease159!=null)wattLease159.Schedule(currentRule115,game==null?-1:battery?game.dcWatts:game.acWatts,battery);
#if LUMA_PARITY
            bool playingNative=nativePid159>0&&nativeGame159!="";
            var leaseKey=currentRule115!=""?currentRule115:nativeGame159;
            ac115.Step(leaseKey,battery?-1:FallbackPower161(ac,profilePower161,playingNative));
            dc115.Step(leaseKey,battery?FallbackPower161(dc,profilePower161,playingNative):-1);
#else
            ac115.Step(currentRule115,battery?-1:ac);
            dc115.Step(currentRule115,battery?dc:-1);
#endif
            powerHint115=ac115.status!=""?ac115.status:dc115.status;
            if(audioHub113==null||audioHub113.Busy)return;
            if(any&&rhythm.ElapsedMilliseconds>=audioScan115&&rules.Any(r=>r.Device&&r.enabled)){
                audioScan115=rhythm.ElapsedMilliseconds+2600;audioHub113.Refresh();
            }
            var snap=audioHub113.Snapshot;
            if(snap.profiles.Length==0)return;
            var devices=any?new HashSet<string>(snap.outputs.Select(o=>OutputKey115(o.Id))):new HashSet<string>();
            // Most recently saved, applicable device overrides the game for audio only.
            var device=rules.FirstOrDefault(r=>r.enabled&&r.Device&&devices.Contains(r.key));
            deviceRule115=device==null?"":device.key;
            var sound=device??game;
            if(sound!=null&&sound.audio=="")sound=null;
            string id=sound==null?"":sound.audio;
            previousAudio115=audioHub113.LastSelection;
            switch115.Step(sound==null?"":sound.key,id,previousAudio115,snap.active,audioHub113.ManualRevision,
                token=>snap.profiles.Any(p=>p.id==token&&(token=="system"||p.main==""||snap.outputs.Any(o=>o.Id==p.main))),
                token=>audioHub113.SelectAutomatic(token));
            issue115=switch115.status;
        }catch{issue115="No se pudo aplicar una de las preferencias.";}
    }
    void StopRules115(){
        performance128.Stop();
        temporary128.Clear();
        if(!started115)return;
        started115=false;
        if(wattLease159!=null)wattLease159.Stop();
        ac115.Step("",-1);dc115.Step("",-1);
        if(audioHub113!=null){
            var timer=Stopwatch.StartNew();
            while(audioHub113.Busy&&timer.ElapsedMilliseconds<1000)System.Threading.Thread.Sleep(20);
            var saved=audioHub113.LastSelection;
            if(!String.IsNullOrEmpty(saved)&&audioHub113.Snapshot.active!=saved){
                if(!audioHub113.SelectAutomatic(saved))audioHub113.SelectAutomatic("system");
                while(audioHub113.Busy&&timer.ElapsedMilliseconds<2100)System.Threading.Thread.Sleep(20);
            }
        }
        if(smartPad115!=""&&edition110.Has("controllers")){
            smartPad115="";
            try{PadTick61();}catch{}
        }
    }
    string RulesStatus115(){
        if(loadError115!="")return loadError115;
        if(book115==null||!book115.enabled)return "En pausa · Se conservan tus perfiles.";
        if(powerHint115!="")return powerHint115;
        if(wattLease159!=null&&wattLease159.status!="")return wattLease159.status;
        if(issue115!="")return issue115;
        if(temporary128.rule!=null)return "Solo esta partida · "+temporary128.label+(deviceRule115==""?"":" · Audio por dispositivo");
        var game=book115.rules.FirstOrDefault(r=>r.key==currentRule115);
        var device=book115.rules.FirstOrDefault(r=>r.key==deviceRule115);
        if(device!=null)return "Audio por dispositivo · "+device.title;
        if(game!=null)return "En uso · "+game.title;
        return "Listo · Se activa al abrir un juego o conectar una salida.";
    }
    string MakeLights115(int mode115){
        if(mode115==0)return "";
        int fx=mode115==1?-1:mode115==2?0:mode115==3?2:mode115==4?5:effect;
        return new Scene{Hue=normal,Level=Math.Max(1,brightness),Speed=speed,Effect=fx,Spatial=spatial,
            Tint=tint.ToArray(),Map=map.ToArray(),Gain=gain.ToArray(),Group=custom.ToArray()}.Encode();
    }
    async void OpenSmart115(){
        Reveal();
        if(ResumeEditor115<SmartPage115>())return;
        BeginAudio113();BeginRules115();
        try{
            using(var page=new SmartPage115(this)){
                page.Icon=Icon;
                if(standalone57)page.ShowDialog(this);else await Page57(page,116);
            }
        }catch(Exception){MessageBox.Show(this,"No se pudo abrir Perfiles. Comprueba la biblioteca de Luma.","Luma");}
    }
}
