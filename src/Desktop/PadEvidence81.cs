using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.IO.MemoryMappedFiles;

partial class Luz {
    // A lease enables the current sensor without changing the selected player,
    // trigger mapping, mouse ownership or saved per-game settings.
    long probeAt81,probeSession81;
    void ProbeLease81(LivePad62 target,long pulse){
        if(padFeed62!=null)return;
        long session=target==null?0:target.session81,utc=DateTime.UtcNow.Ticks;
        if(probeSession81==session&&pulse==0&&(session==0||(utc>=probeAt81&&utc-probeAt81<TimeSpan.TicksPerSecond*2)))return;
        try{
            using(var map=MemoryMappedFile.OpenExisting(@"Local\Luma.Probe81",MemoryMappedFileRights.ReadWrite))
            using(var view=map.CreateViewAccessor(0,24)){
                if(session==0&&probeAt81!=view.ReadInt64(0))return;
                probeSession81=session;probeAt81=session==0?0:pulse==0?utc:pulse;
                view.Write(0,0L);
                System.Threading.Thread.MemoryBarrier();
                view.Write(8,session);view.Write(16,pulse);
                System.Threading.Thread.MemoryBarrier();
                view.Write(0,probeAt81);
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
    }

    // All evidence is per physical connection, memory only. The report omits
    // identifiers, names and paths. No timer hook or input injection in a game.
    internal sealed class PadEvidence81 {
        internal readonly string id;
        internal LivePad62 live;
        internal int reconnects,physical,sent,peak;
        internal bool conflict,complete,armed;
        internal long pulse;
        internal int vibration; // 0 idle, 1 pending, 2 accepted, 3 felt, 4 not felt, 5 failed
        long session,route,first=-1;
        int baseline,outputBaseline,motion;
        readonly Dictionary<string,int> others=new Dictionary<string,int>();
        readonly Dictionary<string,long> otherTime=new Dictionary<string,long>();
        internal PadEvidence81(string key){id=key;}
        internal bool Supported {get{return live!=null&&live.session81>0;}}
        internal bool Emulator {get{return Supported&&live.virtualOn;}}
        internal bool Exposed {get{return Supported&&(live.outputStatus=="shared"||
            Emulator&&!live.hidden&&!live.outputNeutral);}}
        internal bool Reliable {get{return Supported&&live.outputStatus=="ready"&&!live.outputNeutral&&
            (Emulator?live.hidden&&live.route81>0:!live.hidden);}}
        internal bool One {get{return complete&&physical==1&&!conflict&&Reliable&&
            (!Emulator||sent==1);}}
        internal bool Risk {get{return Exposed||conflict||complete&&(physical>1||sent>physical);}}
        internal void Reset(Pads62 frame){
            first=-1;armed=complete=conflict=false;physical=sent=0;others.Clear();otherTime.Clear();
            if(!Supported)return;
            route=live.route81;baseline=live.downEdges81;outputBaseline=live.sentEdges81;
            foreach(var p in frame.pads)if(p.id!=id)others[p.id]=p.downEdges81;
            armed=Reliable&&!live.down81&&live.hasDown81;
        }
        internal void Read(Pads62 frame,long ms,long utc,bool observe){
            var p=frame.pads.FirstOrDefault(q=>q.id==id);
            live=p;
            if(!Supported){armed=false;return;}
            if(session!=p.session81){
                if(session!=0)reconnects++;
                session=p.session81;motion=p.motion81;peak=0;pulse=0;vibration=0;
                Reset(frame);
            }
            if(vibration==2&&pulse==frame.pulseAck81&&!frame.pulseAccepted81)vibration=5;
            if(vibration==1){
                if(pulse==frame.pulseAck81)vibration=frame.pulseAccepted81?2:5;
                else if(utc-pulse>TimeSpan.TicksPerSecond*4)vibration=5;
            }
            if(!observe)return;
            if(p.motion81!=motion){
                motion=p.motion81;
                int rate=Math.Max(Math.Abs(p.gx),Math.Max(Math.Abs(p.gy),Math.Abs(p.gz81)));
                peak=Math.Max(peak,Math.Min(100,rate));
            }
            if(route!=p.route81||!Reliable||!armed){Reset(frame);return;}
            if(complete)return;
            physical=Math.Max(0,p.downEdges81-baseline);
            sent=Math.Max(0,p.sentEdges81-outputBaseline);
            foreach(var other in frame.pads){
                int old;
                if(other.id==id)continue;
                if(others.TryGetValue(other.id,out old)&&other.downEdges81>old&&other.edgeAt81>=0)
                    otherTime[other.id]=other.edgeAt81;
                others[other.id]=other.downEdges81;
            }
            if(physical>0&&p.edgeAt81>=0&&otherTime.Values.Any(t=>Math.Abs(t-p.edgeAt81)<=120))conflict=true;
            if(first<0&&(physical>0||sent>0))first=ms;
            if(first>=0&&ms-first>=550&&!p.down81)complete=true;
        }
        internal string Reading {
            get {
                if(live==null)return "Esperando el mismo mando";
                if(!Supported)return "Actualiza el puente de mandos";
                if(Exposed)return "Riesgo de dos entradas";
                if(live.outputStatus=="fallback")return "Solo físico por seguridad";
                if(!Reliable)return Input65(live);
                if(!live.hasDown81)return "Sin cruceta reconocida";
                if(!armed||live.down81&&!complete)return "Suelta la cruceta";
                if(!complete)return first<0?"Pulsa ↓ una sola vez":"Midiendo la respuesta…";
                if(conflict)return "Dos mandos respondieron";
                if(sent>physical)return "Salidas adicionales";
                if(physical>1)return "Varios toques registrados";
                if(Emulator&&sent==0)return "Falta la salida virtual";
                return One?"Un toque registrado":"Repite la medición";
            }
        }
        internal string Detail {
            get {
                if(!Supported)return "Enciéndelo o revisa el puente de Luma.";
                if(Exposed)return "Revisa HidHide antes de abrir el juego.";
                if(!Reliable)return Hint65(live,"waiting");
                if(conflict)return "Repite sin tocar los otros mandos.";
                if(Risk)return "Repite y revisa las capas de emulación.";
                if(One)return Emulator?"Un envío aceptado por el controlador.":"Entrada directa desde el mando físico.";
                if(complete)return "Comprueba la salida en Windows.";
                return "Usa la cruceta del jugador de esta pantalla.";
            }
        }
        internal string PulseText {
            get {
                if(!Supported)return "Sin conexión";
                if(!live.rumble)return "No disponible";
                switch(vibration){
                    case 1:return "Esperando al mando…";
                    case 2:return "Dos pulsos. ¿Los sentiste?";
                    case 3:return "Confirmada por ti";
                    case 4:return "No sentiste el pulso";
                    case 5:return "Pulso sin confirmar";
                    default:return "Dos pulsos separados";
                }
            }
        }
        internal string MotorPath {
            get {
                if(!Supported||!live.rumble)return "El dispositivo no anuncia motores de vibración.";
                switch(live.rumbleLink81){
                    case "native":return "Salida directa · el juego controla la vibración del mando físico.";
                    case "muted":return "Vibración desactivada en el perfil. La prueba manual sigue disponible.";
                    case "unavailable":return "El controlador virtual no ofrece retorno de vibración. Prueba otra salida.";
                    case "paused":return "Retorno en pausa · suelta los botones o espera a que termine la prueba.";
                    case "error":return "El mando rechazó una orden de vibración. Comprueba el receptor.";
                    case "active":case "ready":
                        return "Retorno del juego  ·  "+live.feedback81+" señales    /    "+live.motor81+" envíos    /    "+
                            live.motorStops81+" paradas    /    "+live.motorErrors81+" errores";
                    default:return "Esperando el canal de vibración del mando.";
                }
            }
        }
        internal string Mode {
            get {
                if(!Supported)return "Sin datos";
                if(Emulator)return live.activeOutput=="ps"?"DualShock 4 virtual":live.activeOutput=="xbox"?"Xbox virtual":
                    live.activeOutput=="ns2pro"&&live.provider=="viiper"?"Switch 2 Pro virtual":"Verificando salida";
                return live.family=="switch"?"Nintendo físico":live.family=="ps"?"PlayStation físico":live.family=="xbox"?"Xbox físico":"Mando físico";
            }
        }
        internal string Report(int slot){
            return "J"+slot+" · "+Mode+" · "+Input65(live)+" · "+Reading+
                " · pulsaciones "+physical+(Emulator?" · envíos "+sent:"")+
                " · giro "+(!Supported||!live.gyro?"N/D":peak+" °/s")+
                " · vibración "+PulseText+" · reconexiones "+reconnects+" · "+MotorPath;
        }
    }
}
